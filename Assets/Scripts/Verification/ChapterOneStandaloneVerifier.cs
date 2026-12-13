#if UNITY_STANDALONE_LINUX || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Audio;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Verification
{
    // Explicit opt-in verifier for the exact shipping binary. It never writes campaign outcomes.
    public sealed class ChapterOneStandaloneVerifier : MonoBehaviour
    {
        private readonly Stack<IEnumerator> work = new Stack<IEnumerator>();
        private Keyboard keyboard;
        private string folder, exception;
        private double deadline;
        private bool reload, finished;
        private PlayerMotor Player => FindFirstObjectByType<PlayerMotor>();
        private GameSaveSession Save => FindFirstObjectByType<GameSaveSession>();
        private static double Now => Time.realtimeSinceStartupAsDouble;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("--verify-chapter-one") && !args.Contains("--verify-chapter-one-load")) return;
            string path = Environment.GetEnvironmentVariable("DIVINIUM_VERIFICATION_ROOT");
            if (string.IsNullOrEmpty(path) || !File.Exists(Path.Combine(path, "AllowNativeVerification")) ||
                !Application.persistentDataPath.StartsWith(Path.Combine(path, "Home"), StringComparison.Ordinal))
            { Debug.LogError("Native verifier requires its dedicated, explicit storage/profile."); Application.Quit(2); return; }
            var storage = typeof(GameSaveManager).GetField("storageOverride", BindingFlags.Static | BindingFlags.NonPublic);
            storage.SetValue(null, new GameSaveStorage(Path.Combine(path, "Saves")));
            GameSaveManager.ActiveSlotIndex = -1;
            var root = new GameObject("Explicit standalone verification"); DontDestroyOnLoad(root);
            var runner = root.AddComponent<ChapterOneStandaloneVerifier>(); runner.folder = path;
            runner.reload = args.Contains("--verify-chapter-one-load");
        }

        private void Start()
        {
            Application.runInBackground = true; Application.targetFrameRate = 60;
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>(); deadline = Now + 3000;
            Application.logMessageReceived += Observe;
            Application.quitting += Interrupted;
            work.Push(Flow());
        }
        private void Observe(string message, string trace, LogType type)
        { if (type == LogType.Exception) exception = message + "\n" + trace; }
        private void Update()
        {
            try
            {
                Require(Now < deadline, "Standalone route exceeded its deadline.");
                Require(exception == null, exception);
                while (work.Count > 0)
                {
                    var current = work.Peek();
                    if (!current.MoveNext()) { (work.Pop() as IDisposable)?.Dispose(); continue; }
                    if (current.Current is IEnumerator child) { work.Push(child); continue; }
                    return;
                }
                File.WriteAllText(Path.Combine(folder, reload ? "StandaloneReload.txt" : "StandaloneIntegral.txt"), "PASS\n");
                finished = true;
                Debug.Log(reload ? "C1 NATIVE RELOAD PASSED" : "C1 NATIVE INTEGRAL PASSED: actual menu New Game, earned campaign, credits and Main Menu.");
                StopMovement(); Application.Quit(0); enabled = false;
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                File.WriteAllText(Path.Combine(folder, reload ? "StandaloneReload.txt" : "StandaloneIntegral.txt"), error.ToString());
                finished = true;
                StopMovement(); Application.Quit(1); enabled = false;
            }
        }
        private void OnDestroy()
        { Application.logMessageReceived -= Observe; Application.quitting -= Interrupted; if (keyboard != null) InputSystem.RemoveDevice(keyboard); }
        private void Interrupted()
        {
            if(finished)return;
            string message="Standalone verification interrupted before completion in "+SceneManager.GetActiveScene().name+
                "; player="+(Player!=null?Player.transform.position.ToString():"none");
            Debug.LogWarning(message);File.WriteAllText(Path.Combine(folder,"StandaloneInterrupted.txt"),message+"\n");
        }

        private IEnumerator Flow()
        {
            yield return Wait(() => FindFirstObjectByType<MainMenuView>() != null, "Missing native main menu.", 90);
            yield return Wait(() => LocalizationSettings.InitializationOperation.IsDone, "Localization unavailable.");
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("it");
            var settings = GameSettingsStore.Load(); settings.autoAdvanceDialogues = false;
            var modes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct().ToList();
            settings.resolutionIndex = modes.IndexOf(new Vector2Int(1280, 720));
            Require(settings.resolutionIndex >= 0, "The verification viewport is unavailable on this display.");
            settings.screenModeIndex = 3;
            settings.autoAdvanceNarrativeSequences = false; settings.rememberPreviousCombatCommands = false;
            settings.muteAudioWhenUnfocused = false;
            settings.rememberLastCombatTarget = false; GameSettingsStore.Save(settings);
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            yield return Wait(() => Screen.width == 1280 && Screen.height == 720, "Verification viewport did not settle.");
            yield return KeyPress(Key.Enter);
            var menu = FindFirstObjectByType<MainMenuView>();
            yield return Wait(() => menu.mainMenuGroup.alpha > .95f && menu.mainMenuGroup.interactable, "Native menu did not open.");
            yield return Shot("Menu"); Submit(reload ? menu.loadGameButton : menu.newGameButton);
            yield return Wait(() => menu.loadGameGroup.alpha > .99f && menu.loadGameGroup.interactable &&
                menu.saveSlots[0].button.IsInteractable(), "Native save-slot panel did not finish opening.");
            Submit(menu.saveSlots[0].button);
            if (!reload)
            {
                yield return Wait(() => menu.confirmationDialogGroup.alpha > .99f && menu.confirmationDialogGroup.interactable &&
                    menu.confirmationConfirmButton.IsInteractable(), "Native new-game confirmation did not finish opening.");
                Submit(menu.confirmationConfirmButton);
            }
            if (reload)
            {
                yield return Wait(() => FindFirstObjectByType<ChapterOneEndingDirector>()?.IsShowing == true, "Finished save did not load safely.", 90);
                Require(FindFirstObjectByType<ChapterOneEndingDirector>().IsCommitted && !DialogueController.IsDialogueActive && !CombatController.IsCombatActive, "Finished save replayed content.");
                var before = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(Path.Combine(folder, "Completed.json")));
                var after = GameSaveManager.Load(0);
                Require(before.saveId == after.saveId && before.bronze == after.bronze && JsonUtility.ToJson(before.party) == JsonUtility.ToJson(after.party) &&
                    before.quests.Select(q=>JsonUtility.ToJson(q)).SequenceEqual(after.quests.Select(q=>JsonUtility.ToJson(q))), "Reload changed earned chapter state.");
                yield return Shot("Caricamento_Finale"); yield break;
            }
            yield return Wait(() => SceneManager.GetActiveScene().name == "Chapter01_Cells", "New Game did not reach Cells.", 90);
            yield return Activities(); yield return Wait(() => PlayerInputReader.CanReadGameplayInput, "Cells did not unlock.", 90);
            yield return Shot("Celle");
            yield return Walk(new Vector3(0, 0, -2.7f));
            yield return Interact(FindFirstObjectByType<StoryObjectInspectionInteractable>());
            yield return Walk(new Vector3(0, 0, -2));
            FindObjectsByType<StorySequenceInteractable>(FindObjectsSortMode.None).Single(s => s.Sequence.SequenceId == "gf01_cells_to_arena").Interact(Player.gameObject);
            yield return Wait(()=>DialogueController.IsDialogueActive,"Missing departure dialogue.");yield return Dialogue();
            yield return Ready("Chapter01_Arena");yield return Wait(()=>DialogueController.IsDialogueActive,"Missing Cleito introduction.");yield return Dialogue();
            yield return Wait(() => CombatController.IsCombatActive, "Ordalia did not start.", 90);
            yield return Battle(true);yield return Wait(()=>DialogueController.IsDialogueActive,"Missing fall dialogue.");yield return Dialogue();
            yield return Ready("Chapter01_Veins");yield return Wait(()=>DialogueController.IsDialogueActive,"Missing Jonah introduction.");yield return Dialogue();
            yield return Shot("Vene"); yield return Veins();
            yield return Ready("Chapter01_Territory"); yield return Wait(() => DialogueController.IsDialogueActive, "Missing shore dialogue.", 60); yield return Dialogue();
            yield return Wait(() => NarrativeSlideshowController.IsPlaying, "Missing title.");
            yield return Wait(() => FindFirstObjectByType<ChapterOneTerritoryStage>().TitleElapsed > 10.3f, "Missing title on black."); yield return Shot("Logo_Su_Nero");
            yield return Wait(() => DialogueController.IsDialogueActive && !FindFirstObjectByType<ChapterOneTerritoryStage>().IsShore, "Village did not start.", 90); yield return Dialogue();
            yield return Wait(() => PlayerInputReader.CanReadGameplayInput, "Village did not unlock."); yield return Shot("Mari_Ermi");
            yield return Walk(new Vector3(23, 0, 3)); yield return Walk(new Vector3(18.52f, 0, -14.86f));
            FindFirstObjectByType<StorySceneExitInteractable>().Interact(Player.gameObject); yield return Ready("Chapter01_SaDomu");
            yield return Walk(new Vector3(3, 0, -1.5f)); yield return Activities(); yield return Shot("Casa_Interna");
            yield return Walk(new Vector3(2.4f, 0, -.2f)); FindFirstObjectByType<WorldPreparationInteractable>().Interact(Player.gameObject);
            yield return Activities(); yield return Walk(new Vector3(6, 0, -.2f)); yield return Walk(new Vector3(6, 0, .8f));
            FindFirstObjectByType<WorldRestSiteInteractable>().Interact(Player.gameObject);
            yield return Wait(() => DialogueController.IsDialogueActive, "Missing evening."); yield return Shot("Casa_Sera");
            yield return Dialogue(); yield return Slideshow("gf01_first_evening");
            yield return Wait(() => DialogueController.IsDialogueActive, "Missing morning dialogue.", 90); yield return Dialogue();
            yield return Wait(() => PlayerInputReader.CanReadGameplayInput &&
                FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.SalinasRouteOpen), "Morning did not unlock.", 90);
            yield return Shot("Casa_Mattino");
            Require(FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.SalinasRouteOpen), "Morning did not open the route.");
            yield return Walk(new Vector3(3, 0, -.2f)); yield return Walk(new Vector3(3, 0, -5.6f));
            FindFirstObjectByType<StorySceneExitInteractable>().Interact(Player.gameObject); yield return Ready("Chapter01_Territory");
            yield return Walk(new Vector3(18.52f, 0, -14.86f)); yield return Walk(new Vector3(23, 0, 3));
            foreach (var p in new[] { new Vector2(24.875f,1.125f),new Vector2(27.5625f,.4375f),new Vector2(30.1875f,-.1875f),new Vector2(32.75f,-.75f),new Vector2(35.25f,-1.25f),new Vector2(38,-1.5f),new Vector2(41,-1.5f),new Vector2(44.25f,-1.25f),new Vector2(47.75f,-.75f),new Vector2(51.2f,-.153f),new Vector2(54.6f,.54f),new Vector2(57.95f,1.33f),new Vector2(61.25f,2.22f),new Vector2(64.34f,2.85f),new Vector2(67.21f,3.23f),new Vector2(69.87f,3.34f),new Vector2(72.32f,3.21f),new Vector2(76,3) })
                yield return Walk(new Vector3(p.x,0,p.y));
            yield return Walk(new Vector3(145.37f,0,-.97f)); var fork=new Vector3(401.1614f,0,-35.9764f);yield return Walk(fork);
            var maimoni=new Vector3(434.2157f,0,-202.6894f);var direction=(maimoni-fork).normalized;
            yield return Walk(maimoni-direction*5);yield return Shot("Cancello_Maimoni");
            double push=Now+1.5;while(Now<push){MoveTowards(maimoni+direction*4);yield return null;}StopMovement();
            Require(Vector3.Dot(Player.transform.position-maimoni,direction)<1,"Maimoni gate was bypassed.");yield return Walk(fork);
            var flock=new Vector3(538.9069f,0,129.6024f);yield return Walk(flock-(flock-fork).normalized*10);
            yield return Activities();yield return Wait(()=>FindFirstObjectByType<ChapterOneEndingDirector>()?.IsShowing==true,"Missing credits.",45);
            yield return Delay(2.3f);yield return Shot("Titoli");
            Submit(FindFirstObjectByType<ChapterOneEndingDirector>().MenuButton);yield return ReadyMenu();
            var completed=GameSaveManager.Load(0);Require(completed.quests.Single(q=>q.questId=="gf01_escape_from_atlantis").state==QuestSaveState.Completed,"Chapter quest did not complete.");
            Require(completed.customData.Any(d=>d.key=="story.flow.completed."+ChapterOneEndingDirector.CompletionId),"No ending receipt.");
            File.WriteAllText(Path.Combine(folder,"Completed.json"),JsonUtility.ToJson(completed,true));
        }

        private IEnumerator Veins()
        {
            yield return Plan(new[]{new Vector2(9,178),new Vector2(11.2f,178),new Vector2(11.2f,104),new Vector2(16.5f,104),new Vector2(16.5f,135.5f),new Vector2(23,135.5f),new Vector2(28.5f,135.5f)});
            yield return Ability(0);yield return Ability(1);yield return Plan(new[]{new Vector2(28.5f,126),new Vector2(28.5f,125)});yield return Command("pz_c1_ven_01");
            yield return Plan(new[]{new Vector2(28.5f,135.5f),new Vector2(40,135.5f),new Vector2(49,135.5f),new Vector2(49,141),new Vector2(60,141),new Vector2(68,141),new Vector2(68,126),new Vector2(89,126),new Vector2(89,135.5f),new Vector2(102,135.5f),new Vector2(102,133.5f),new Vector2(122.5f,133.5f),new Vector2(122.5f,135.5f),new Vector2(129.5f,135.5f),new Vector2(129.5f,132)});
            yield return Command("pz_c1_ven_02");yield return Plan(new[]{new Vector2(129.5f,102.5f),new Vector2(119,102.5f),new Vector2(112,103),new Vector2(109.5f,103),new Vector2(109.5f,90),new Vector2(112,90)});
            yield return Ability(0);yield return Plan(new[]{new Vector2(99.2f,90)});yield return Ability(1);yield return Plan(new[]{new Vector2(94,90),new Vector2(94,62),new Vector2(96.8f,62)});yield return Ability(1);
            yield return Plan(new[]{new Vector2(104,62),new Vector2(118,62)});yield return Command("gf01_veins_flow");
            yield return Plan(new[]{new Vector2(114.5f,62),new Vector2(114.5f,50),new Vector2(114.5f,43),new Vector2(112,41)});yield return Command("pz_c1_ven_04");
            foreach(var p in new[]{new Vector2(114.5f,41),new Vector2(114.5f,38.6f),new Vector2(112,38.6f),new Vector2(112,37.5f),new Vector2(111.1f,37.4f),new Vector2(111.1f,33.95f),new Vector2(112.9f,33.95f),new Vector2(112.9f,37.45f),new Vector2(111.1f,37.45f),new Vector2(111.1f,33.95f),new Vector2(112.9f,33.95f),new Vector2(112.9f,37.45f),new Vector2(114,37.45f)})yield return Stair(Point(p));
            yield return Plan(new[]{new Vector2(114.5f,24),new Vector2(112,24)});
            while(SceneManager.GetActiveScene().name=="Chapter01_Veins"&&!LoadingScreen.IsLoading){MoveTowards(Point(new Vector2(112,16)));yield return null;}StopMovement();
        }
        private Vector3 Point(Vector2 p)=>new Vector3(p.x-45.5f,0,133.5f-p.y);
        private IEnumerator Plan(Vector2[] points){foreach(var p in points)yield return Walk(Point(p));}
        private IEnumerator Command(string id)
        {
            var command=FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(c=>c.InteractionId==id);
            Require(command.CanInteract(Player.gameObject),"Unavailable command "+id);command.Interact(Player.gameObject);yield return Activities();
        }
        private IEnumerator Ability(int index)
        {var wheel=Player.GetComponent<WorldAbilityWheel>();Require(wheel.TryOpen(),"Wheel did not open.");wheel.Activate(index);yield return Activities();}
        private IEnumerator Interact(IInteractable target)
        {Require(target.CanInteract(Player.gameObject),"Unavailable interaction.");target.Interact(Player.gameObject);yield return Activities();}
        private IEnumerator Activities()
        {
            yield return Delay(.5f);double until=Now+120;
            while(true)
            {
                Require(Now<until,"Activity did not complete.");
                if(FindFirstObjectByType<ChapterOneEndingDirector>()?.IsShowing==true)yield break;
                if(DialogueController.IsDialogueActive){yield return Dialogue();continue;}
                if(CombatController.IsCombatActive){yield return Battle(false);continue;}
                if(NarrativeSlideshowController.IsPlaying)
                {var s=FindFirstObjectByType<NarrativeSlideshowController>();if(s.ActiveSlideshow.SlideshowId!="gf01_bocche_logo"&&!s.IsTransitioning&&s.View.continueButton.interactable)Submit(s.View.continueButton);yield return null;continue;}
                if(PlayerInputReader.CanReadGameplayInput&&!LoadingScreen.IsLoading)yield break;
                yield return null;
            }
        }
        private IEnumerator Dialogue()
        {
            double until=Now+90;StopMovement();
            while(DialogueController.IsDialogueActive)
            {
                Require(Now<until,"Native dialogue stuck.");var d=DialogueController.Instance;
                if(d.IsWaitingForChoice)d.SelectChoice(0);
                else if(d.View.IsPresentationContentVisible&&d.View.TransitionOpacity<=0&&d.View.AdvanceButton.isActiveAndEnabled&&d.View.AdvanceButton.interactable)Submit(d.View.AdvanceButton);
                yield return Delay(.15f);
            }
            yield return Delay(.25f);
        }
        private IEnumerator Slideshow(string id)
        {
            yield return Wait(() => NarrativeSlideshowController.IsPlaying, "Missing slideshow " + id);
            double until = Now + 90;
            while (NarrativeSlideshowController.IsPlaying)
            {
                Require(Now < until, "Native slideshow stuck: " + id);
                var slides = FindFirstObjectByType<NarrativeSlideshowController>();
                Require(slides.ActiveSlideshow.SlideshowId == id, "Unexpected native slideshow.");
                if (!slides.IsTransitioning && slides.View.continueButton.interactable) Submit(slides.View.continueButton);
                yield return Delay(.15f);
            }
        }
        private IEnumerator Battle(bool ordeal)
        {
            StopMovement();double until=Now+300;bool captured=false;
            while(CombatController.IsCombatActive)
            {
                Require(Now<until,"Native battle stuck.");var combat=FindFirstObjectByType<CombatController>();Require(combat.Session.Outcome!=CombatOutcome.Defeat,"Native party defeated.");
                if(DialogueController.IsDialogueActive){yield return Dialogue();continue;}
                if(combat.View.presentationPlayer.IsPresenting||combat.View.presentationPlayer.IsOpening||combat.View.presentationPlayer.IsClosing||combat.View.panels.IsTransitioning){yield return null;continue;}
                var options=combat.View.root.GetComponentsInChildren<CombatOptionButtonView>().Where(o=>o.isActiveAndEnabled&&o.Button.interactable).ToArray();
                string mode=combat.CurrentSelectionMode;
                if(!captured&&mode=="Commands")
                {
                    var actors=combat.Session.Party.Concat(combat.Session.Enemies).ToArray();
                    var slots=combat.View.ActiveStageSlots.Where(s=>s.IsWorldFighter&&s.gameObject.activeSelf).ToArray();
                    Require(slots.Length==actors.Length,"Native formation is missing a fighter slot.");
                    foreach(var slot in slots)
                    {
                        var actor=actors.SingleOrDefault(a=>a.RuntimeId==slot.RuntimeId);
                        Require(actor!=null,"Unbound native fighter slot: "+slot.name);
                        var visual=combat.View.fighterVisuals.SingleOrDefault(v=>v.characterId==actor.DefinitionId);
                        Require(visual!=null&&visual.sprites!=null,"Missing native fighter art: "+actor.DefinitionId);
                        Require(slot.worldPresenter.AnimationProfile==visual.sprites,"Wrong native fighter sprite: "+actor.DefinitionId);
                        Require(slot.worldPresenter.Renderer.enabled&&!slot.worldPresenter.Renderer.forceRenderingOff&&
                            slot.worldPresenter.Renderer.gameObject.activeInHierarchy,"Native fighter is hidden: "+actor.DefinitionId);
                    }
                    string ids=string.Join("_",combat.Session.Enemies.Select(e=>e.DefinitionId).Distinct());
                    yield return Shot("Native_Battle_"+ids);captured=true;
                }
                if(mode=="Commands")
                {
                    if(!combat.IsActionMenuOpen)Submit(options.Single(o=>o.Title=="Azione"||o.Title=="Action").Button);
                    else
                    {
                        var actor=combat.Session.GetNextUnplannedPartyCombatant();int round=combat.Session.RoundNumber-1;
                        string name=ordeal&&round<4?new[]{"Difendi","Schiva","Attacca","Cura"}[round]:"Attacca";
                        var heal=options.FirstOrDefault(o=>o.Title=="Cura"||o.Title=="Heal");
                        Submit((!ordeal&&actor.CurrentHealth<actor.MaximumHealth*.55f&&heal!=null?heal:options.Single(o=>o.Title==name)).Button);
                    }
                }
                else if(mode=="Techniques")Submit(options.Single(o=>o.Title=="Occhio dell'Abisso").Button);
                else if(mode=="Targets")Submit((options.FirstOrDefault(o=>o.Title.Contains("asta"))??options.FirstOrDefault(o=>o.Title.Contains("Pulsatore"))??options.First()).Button);
                else if(mode=="Result"){Require(combat.LastOutcomeResult?.CommitSucceeded==true,"Battle reward did not save.");Submit(combat.View.resultContinueButton);}
                yield return null;
            }
        }
        private IEnumerator Walk(Vector3 target)
        {
            var from=Player.transform.position;var direction=Vector3.ProjectOnPlane(target-from,Vector3.up).normalized;float length=Vector3.ProjectOnPlane(target-from,Vector3.up).magnitude;
            double until=Now+length/2+40;Debug.Log("NATIVE WALK "+target);
            while(Vector3.ProjectOnPlane(target-Player.transform.position,Vector3.up).magnitude>.22f)
            {
                Require(Now<until,"Native path blocked at "+Player.transform.position+" toward "+target);
                if(DialogueController.IsDialogueActive||CombatController.IsCombatActive){StopMovement();yield return Activities();if(ChapterOneEndingDirector.IsOpen)yield break;continue;}
                if(!PlayerInputReader.CanReadGameplayInput){StopMovement();yield return null;continue;}
                float progress=Mathf.Clamp(Vector3.Dot(Player.transform.position-from,direction),0,length);
                MoveTowards(from+direction*Mathf.Min(length,progress+1.5f));yield return null;
            }
            StopMovement();yield return Activities();
        }
        private IEnumerator Stair(Vector3 target)
        {
            StopMovement();var pad=InputSystem.AddDevice<Gamepad>();double until=Now+35;
            try
            {
                while(Vector3.ProjectOnPlane(target-Player.transform.position,Vector3.up).magnitude>.06f)
                {
                    Require(Now<until,"Native stair blocked.");var delta=Vector3.ProjectOnPlane(target-Player.transform.position,Vector3.up);
                    var stick=new Vector2(Vector3.Dot(delta.normalized,Player.MovementInputRight),Vector3.Dot(delta.normalized,Player.MovementInputForward))*Mathf.Lerp(.3f,1,Mathf.Clamp01(delta.magnitude*1.25f));
                    InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=stick});yield return null;
                }
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return Delay(.2f);
            }
            finally{InputSystem.RemoveDevice(pad);}
        }
        private void MoveTowards(Vector3 target)
        {
            var direction=Vector3.ProjectOnPlane(target-Player.transform.position,Vector3.up).normalized;var keys=new List<Key>{Key.LeftShift};
            float x=Vector3.Dot(direction,Player.MovementInputRight),z=Vector3.Dot(direction,Player.MovementInputForward);
            if(x>.35f)keys.Add(Key.D);if(x<-.35f)keys.Add(Key.A);if(z>.35f)keys.Add(Key.W);if(z<-.35f)keys.Add(Key.S);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));
        }
        private void StopMovement(){if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,new KeyboardState());}
        private IEnumerator KeyPress(Key key){InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return null;yield return null;StopMovement();yield return Delay(.25f);}
        private void Submit(Button button)
        {Require(button!=null&&button.isActiveAndEnabled&&button.IsInteractable(),"Native UI command unavailable: "+(button!=null?button.name:"null")+" in "+SceneManager.GetActiveScene().name);EventSystem.current.SetSelectedGameObject(button.gameObject);ExecuteEvents.Execute(button.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);}
        private IEnumerator Shot(string name)
        {
            var music=FindFirstObjectByType<ChapterOneFinalMusic>();
            if(music!=null && music.HasAssignedCues)
            {
                var preparation=FindFirstObjectByType<WorldPreparationInteractable>();
                var ending=FindFirstObjectByType<ChapterOneEndingDirector>();
                bool silence=preparation!=null&&(!preparation.IsPreparedVisually||preparation.IsPreparing)||
                    ending!=null&&ChapterOneEndingDirector.IsOpen&&(ending.IsCommitted||ending.IsWaitingForSave);
                if(silence)
                {
                    yield return Wait(()=>music.CurrentCue==null&&!music.IsPlaying,"Expected narrative silence retained music.");
                    Debug.Log("C1 NATIVE MUSIC: "+name+" -> intentional silence");
                }
                else
                {
                    yield return Wait(()=>music.CurrentCue!=null&&music.IsPlaying,"Dedicated finale cue is not playing.");
                    Debug.Log("C1 NATIVE MUSIC: "+name+" -> "+music.CurrentCue.name);
                }
            }
            string path=Path.Combine(folder,"Native_"+name+".png");if(File.Exists(path))File.Delete(path);
            yield return Delay(.15f);ScreenCapture.CaptureScreenshot(path);yield return Wait(()=>File.Exists(path),"Screenshot not written.");
        }
        private IEnumerator Ready(string scene)=>Wait(()=>SceneManager.GetActiveScene().name==scene&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Travel failed: "+scene,90);
        private IEnumerator ReadyMenu()=>Wait(()=>SceneManager.GetActiveScene().name=="MainMenu"&&!LoadingScreen.IsLoading,"Return to menu failed.",90);
        private IEnumerator Wait(Func<bool> condition,string message,double seconds=30){double until=Now+seconds;while(!condition()){Require(Now<until,message);yield return null;}}
        private IEnumerator Delay(float seconds){double until=Now+seconds;while(Now<until)yield return null;}
        private void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}
#endif
