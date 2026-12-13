using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneCellsOpeningTests
    {
        [Test]
        public void ProtectedWeightIsVisibleFromLegacyOwnershipWithoutCreatingOrChangingBagData()
        {
            var root = new GameObject("Protected story inventory fixture"); root.SetActive(false);
            try
            {
                var inventory = root.AddComponent<InventorySaveComponent>();
                inventory.Configure(AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"));
                var world = root.AddComponent<ExplorationStateSaveComponent>();
                var menu = root.AddComponent<GameMenuController>();
                typeof(GameMenuController).GetField("inventory", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(menu, inventory);
                typeof(GameMenuController).GetField("inventoryExploration", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(menu, world);
                var find = typeof(GameMenuController).GetMethod("FindInventorySaveItem", BindingFlags.NonPublic | BindingFlags.Instance);
                var key = inventory.FindDefinition(CellsOpeningDirector.WeightId) as KeyItemDefinition;
                Assert.That(key, Is.Not.Null); Assert.That(key.IsProtectedStoryObject, Is.True);
                Assert.That(key.IsSellable || key.IsPurchasable, Is.False);
                Assert.That(find.Invoke(menu, new object[] { key.ItemId }), Is.Null);
                var legacy = new GameSaveData();
                legacy.customData.Add(new SaveKeyValue { key = "world.exploration.pickup." + key.ItemId, value = "1" });
                world.RestoreSave(legacy); inventory.RestoreSave(legacy);
                string before = JsonUtility.ToJson(legacy);
                for (int i = 0; i < 3; i++)
                {
                    var owned = (InventoryItemSaveData)find.Invoke(menu, new object[] { key.ItemId });
                    Assert.That(owned.quantity, Is.EqualTo(1)); Assert.That(owned.itemId, Is.EqualTo(key.ItemId));
                }
                Assert.That(JsonUtility.ToJson(legacy), Is.EqualTo(before));
                Assert.That(inventory.Items.Any(item => item.itemId == key.ItemId), Is.False);
                world.RestoreSave(new GameSaveData());
                Assert.That(find.Invoke(menu, new object[] { key.ItemId }), Is.Null);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CellsKeepOnlyDepositAndGrateInteractionsAndPreserveDecorativeObjects()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(ChapterOneCellsOpeningBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var interactions = nodes.SelectMany(node => node.GetComponents<MonoBehaviour>()).OfType<IInteractable>().ToArray();
                Assert.That(interactions.Length, Is.EqualTo(2));
                Assert.That(interactions.OfType<StoryObjectInspectionInteractable>().Single().ObjectId, Is.EqualTo(CellsOpeningDirector.WeightId));
                Assert.That(interactions.OfType<StorySequenceInteractable>().Single().Sequence.SequenceId, Is.EqualTo(CellsOpeningDirector.DepartureId));
                foreach (string name in new[] { "Interrupted Names", "Worn Bowl", "Floor Chains", "Neighboring Cell" })
                {
                    var decoration = nodes.Single(node => node.name == name);
                    Assert.That(decoration.GetComponent<WorldPointOfInterestInteractable>(), Is.Null);
                    Assert.That(decoration.GetComponent<DiviniumShardana.Quests.QuestObjectiveProgressOnInteraction>(), Is.Null);
                    Assert.That(decoration.GetComponents<Collider>().Any(collider => collider.isTrigger), Is.False);
                }
            }
            finally { RestoreScenes(setup); }
        }

        [Test]
        public void CellsClosureMigrationIsIdempotent()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            string[] paths = { ChapterOneCellsOpeningBuilder.ScenePath, CellsClosureBuilder.WeightPath, "Assets/GameData/Items/ItemCatalog.asset" };
            var before = paths.ToDictionary(path => path, File.ReadAllText);
            try
            {
                CellsClosureBuilder.Build();
                foreach (var pair in before) Assert.That(File.ReadAllText(pair.Key), Is.EqualTo(pair.Value), pair.Key);
            }
            finally { RestoreScenes(setup); }
        }

        private static void RestoreScenes(SceneSetup[] setup)
        {
            if (setup.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path)))
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void NativeCleanupKeepsStrippedPrefabRecordsAndUnrelatedDefaultsVerbatim()
        {
            const string header = "%YAML 1.1\n";
            const string owner = "--- !u!1 &1\nGameObject:\n  m_Component: [{component: {fileID: 3}}]\n";
            const string changed = "--- !u!1 &1\nGameObject:\n  m_Component: []\n";
            const string stripped = "--- !u!4 &2 stripped\nTransform:\n  m_PrefabInstance: {fileID: 9}\n";
            const string collider = "--- !u!135 &3\nSphereCollider:\n  m_IsTrigger: 1\n";
            const string untouched = "--- !u!114 &4\nMonoBehaviour:\n  originalValue: 5\n";
            string result = CellsClosureBuilder.MergeSceneRecords(header + owner + stripped + collider + untouched,
                header + changed + stripped + untouched + "  newSerializedDefault: 9\n",
                new HashSet<string> { "1" }, new HashSet<string> { "3" });
            Assert.That(result, Is.EqualTo(header + changed + stripped + untouched));
        }

        [Test]
        public void WakeupHasTheApprovedPrivateThoughtsAndDurableNewGameHandoff()
        {
            const string folder = "Assets/GameData/Story/Chapter01/Sequences/";
            var prologue = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(folder + "Prologue.asset");
            var wake = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(folder + "CellsWakeup.asset");
            Assert.That(prologue.UnlockFlags, Does.Contain(CellsOpeningDirector.OpeningFlag.ToLowerInvariant()));
            Assert.That(prologue.NextSequenceId, Is.EqualTo(wake.SequenceId));
            Assert.That(wake.Slideshow, Is.Null);
            Assert.That(wake.Dialogue.PresentationMode, Is.EqualTo(DialoguePresentationMode.Standard));
            var lines = wake.Dialogue.Nodes.Where(n => n.type == DialogueNodeType.Line).ToArray();
            Assert.That(lines.Select(s => s.text.ItalianFallback), Is.EqualTo(ChapterOneCellsOpeningBuilder.Thoughts));
            Assert.That(lines.All(s => s.innerThought && s.speaker.DisplayName.ItalianFallback == "Kaelo" && s.backgroundOverride == null), Is.True);
            Assert.That(wake.Dialogue.VisualNovelBackground, Is.Null);
            Assert.That(wake.FixedExperience, Is.Zero);
            Assert.That(wake.HasSceneTransition, Is.False);
            Assert.That(wake.Prerequisites.Conditions.Any(c => c.Kind == StoryConditionKind.ProgressFlag &&
                c.Key == CellsOpeningDirector.OpeningFlag.ToLowerInvariant()), Is.True);
        }

        [Test]
        public void EverySeatedDirectionUsesExistingAuthorFramesAndThoughtStyleDoesNotLeak()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CurrentCharacterSpriteBuilder.ProfilePath("Kaelo"));
            foreach (PlayerSpriteDirection direction in System.Enum.GetValues(typeof(PlayerSpriteDirection)))
                for (int frame = 0; frame < 4; frame++)
                {
                    var sprite = profile.SamplePose(direction, PlayerSpritePose.Seated, frame / 4f);
                    Assert.That(sprite, Is.Not.Null);
                    Assert.That(AssetDatabase.GetAssetPath(sprite), Does.Contain("/Kaelo/Narrative/seduto_rialzato/"));
                }
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab"));
            try
            {
                var view = root.GetComponent<NarrativeSlideshowView>();
                FontStyle original = view.bodyText.fontStyle;
                view.SetContent("Kaelo", "Pensiero", true);
                Assert.That(view.bodyText.fontStyle, Is.EqualTo(FontStyle.Italic));
                view.SetContent("Guardia", "Parole pronunciate");
                Assert.That(view.bodyText.fontStyle, Is.EqualTo(original));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(PlayerSpriteDirection.Front)] [TestCase(PlayerSpriteDirection.Back)]
        [TestCase(PlayerSpriteDirection.Right)] [TestCase(PlayerSpriteDirection.Left)]
        [TestCase(PlayerSpriteDirection.FrontRight)] [TestCase(PlayerSpriteDirection.FrontLeft)]
        [TestCase(PlayerSpriteDirection.BackRight)] [TestCase(PlayerSpriteDirection.BackLeft)]
        public void SeatedPoseHoldsFrame03AndStandUpEndsWithoutLooping(PlayerSpriteDirection direction)
        {
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CurrentCharacterSpriteBuilder.ProfilePath("Kaelo"));
            var seated = profile.SamplePose(direction, PlayerSpritePose.Seated, 0);
            Assert.That(seated.name, Does.EndWith("_03_64x64"));
            foreach (float cycle in new[] { 0f, .25f, .5f, .99f, 1f, 2.5f, 30f })
                Assert.That(profile.SamplePose(direction, PlayerSpritePose.Seated, cycle), Is.SameAs(seated));
            Assert.That(profile.SamplePose(direction, PlayerSpritePose.StandUp, 0), Is.SameAs(seated));
            Assert.That(profile.SamplePose(direction, PlayerSpritePose.StandUp, .5f).name, Does.EndWith("_04_64x64"));
            foreach (float cycle in new[] { 1f, 2f, 20f })
                Assert.That(profile.SamplePose(direction, PlayerSpritePose.StandUp, cycle).name, Does.EndWith("_01_64x64"));
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(640, 480)]
        [TestCase(2560, 1080)]
        public void TutorialFitsAndUsesReboundKeyboardAndControllerGlyphs(int width, int height)
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneCellsOpeningBuilder.HudPath));
            var inputRoot = new GameObject("Tutorial bindings fixture"); inputRoot.SetActive(false);
            var input = inputRoot.AddComponent<PlayerInputReader>();
            var actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"));
            var move = actions.FindAction("Player/Move", true);
            var interact = actions.FindAction("Player/Interact", true);
            typeof(PlayerInputReader).GetField("moveAction", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(input, move);
            typeof(PlayerInputReader).GetField("interactAction", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(input, interact);
            foreach (var pair in new[] { ("sprintAction", "Sprint"), ("openGameMenuAction", "OpenGameMenu"), ("pauseAction", "Pause") })
            {
                var action = actions.FindAction("Player/" + pair.Item2, true);
                typeof(PlayerInputReader).GetField(pair.Item1, BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(input, action);
                int index = action.bindings.ToList().FindIndex(binding => binding.groups.Contains("Keyboard&Mouse"));
                action.ApplyBindingOverride(index, "<Keyboard>/" + (pair.Item2 == "Sprint" ? "r" : pair.Item2 == "Pause" ? "p" : "m"));
                index = action.bindings.ToList().FindIndex(binding => binding.groups.Contains("Gamepad"));
                action.ApplyBindingOverride(index, "<Gamepad>/" + (pair.Item2 == "Sprint" ? "rightStickPress" : pair.Item2 == "Pause" ? "rightShoulder" : "leftShoulder"));
            }
            var cameraObject = new GameObject("Tutorial layout camera", typeof(Camera));
            var target = new RenderTexture(width, height, 24);
            try
            {
                var camera = cameraObject.GetComponent<Camera>(); camera.targetTexture = target;
                var view = root.GetComponent<CellsOpeningView>();
                Assert.That(view.HasCoreReferences, Is.True);
                var canvas = view.canvas; var scaler = canvas.GetComponent<CanvasScaler>(); scaler.enabled = false;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
                canvas.scaleFactor = Mathf.Sqrt((float)width / 1920 * height / 1080);
                for (int i = 0; i < move.bindings.Count; i++)
                    if (move.bindings[i].name == "up" && move.bindings[i].effectivePath == "<Keyboard>/w")
                    { move.ApplyBindingOverride(i, "<Keyboard>/i"); break; }
                for (int i = 0; i < interact.bindings.Count; i++)
                    if (interact.bindings[i].effectivePath == "<Keyboard>/e")
                    { interact.ApplyBindingOverride(i, "<Keyboard>/f"); break; }
                var paths = new List<string>(); var labels = new List<string>();
                input.GetMoveBindingHints(paths, labels);
                Assert.That(paths, Does.Contain("<Keyboard>/i").And.Not.Contain("<Keyboard>/w"));
                Assert.That(paths, Is.EqualTo(new[] { "<Keyboard>/i", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d" }));
                Assert.That(input.GetInteractBindingPath(), Is.EqualTo("<Keyboard>/f"));
                Assert.That(input.GetInteractBindingDisplayString().ToLowerInvariant(), Is.EqualTo("f"));
                input.GetUtilityBindingHints(paths, labels);
                Assert.That(paths, Is.EqualTo(new[] { "<Keyboard>/f", "<Keyboard>/r", "<Keyboard>/m", "<Keyboard>/p" }));
                foreach (bool controller in new[] { false, true })
                {
                    typeof(PlayerInputReader).GetField("lastInputWasGamepad", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(input, controller);
                    input.GetUtilityBindingHints(paths, labels);
                    Assert.That(paths, Is.EqualTo(controller
                        ? new[] { "<Gamepad>/buttonNorth", "<Gamepad>/rightStickPress", "<Gamepad>/leftShoulder", "<Gamepad>/rightShoulder" }
                        : new[] { "<Keyboard>/f", "<Keyboard>/r", "<Keyboard>/m", "<Keyboard>/p" }));
                    foreach (bool movement in new[] { true, false })
                    {
                        Canvas.ForceUpdateCanvases();
                        view.ShowTutorial(movement
                            ? "Usa {MOVIMENTO} per muoverti."
                            : "Premi {INTERAZIONE} vicino a persone e oggetti per interagire o raccogliere ci\u00f2 che trovi.", movement, input);
                        Canvas.ForceUpdateCanvases();
                        Assert.That(view.tutorialText.text, Does.Not.Contain("{MOVIMENTO}").And.Not.Contain("{INTERAZIONE}"));
                        Assert.That(view.glyphs.Count(g => g.gameObject.activeSelf), Is.EqualTo(movement && controller ? 1 : 4));
                        if (movement && !controller)
                            Assert.That(view.directionLabels.Select(t => t.text), Is.EqualTo(new[] {
                                DialogueLocalization.Resolve("UI_Story", "cells.tutorial.forward", "to move forward", "per andare avanti"),
                                DialogueLocalization.Resolve("UI_Story", "cells.tutorial.left", "to move left", "per andare a sinistra"),
                                DialogueLocalization.Resolve("UI_Story", "cells.tutorial.back", "to move backward", "per andare indietro"),
                                DialogueLocalization.Resolve("UI_Story", "cells.tutorial.right", "to move right", "per andare a destra") }));
                        foreach (var text in new[] { view.titleText, view.tutorialText }.Concat(view.directionLabels.Where(t => t.isActiveAndEnabled)))
                        {
                            Assert.That(text.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(text.text.TrimEnd().Length), text.name);
                            Assert.That(text.fontSize * canvas.scaleFactor, Is.GreaterThanOrEqualTo(14f));
                        }
                        UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(view, "Cells tutorial");
                        view.ShowTutorial(null, false, input);
                        view.ShowMissionNotice("Missione aggiornata", "Raggiungi la grata e interagisci.");
                        Canvas.ForceUpdateCanvases();
                        foreach (var text in new[] { view.noticeCaption, view.noticeTitle })
                            Assert.That(text.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(text.text.Length));
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root); Object.DestroyImmediate(inputRoot); Object.DestroyImmediate(actions);
                Object.DestroyImmediate(cameraObject); target.Release(); Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void IntroductoryQuestIsSequentialAndHasNoRewardsOrOptionalInspections()
        {
            var quest = AssetDatabase.LoadAssetAtPath<DiviniumShardana.Quests.QuestDefinition>(CellsPresentationBuilder.QuestPath);
            Assert.That(quest.SequentialObjectives, Is.True);
            Assert.That(quest.Objectives.Select(o => o.TargetId), Is.EqualTo(new[] { CellsOpeningDirector.WeightId, CellsOpeningDirector.DepartureId }));
            Assert.That(quest.Rewards.Bronze + quest.Rewards.FixedExperience, Is.Zero);
            Assert.That(quest.Rewards.Items, Is.Empty);
            Assert.That(quest.Rewards.ExpectedLevelExperienceFraction, Is.Zero);
        }

        [Test]
        public void DialogueShortcutsHaveBothDeviceBindingsAndSharedSettingsRows()
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            foreach (string name in new[] { "DialogueAuto", "DialogueFastForward", "DialogueLog" })
            {
                var action = actions.FindAction("Player/" + name, true);
                Assert.That(action.bindings.Count, Is.EqualTo(2));
                Assert.That(action.bindings.Any(b => b.groups == "Keyboard&Mouse"), Is.True);
                Assert.That(action.bindings.Any(b => b.groups == "Gamepad"), Is.True);
            }
            var settings = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/SettingsMenuView.prefab").GetComponent<SettingsMenuView>());
            foreach (bool gamepad in new[] { false, true })
            {
                var rows = settings.FindProperty("references").FindPropertyRelative(gamepad ? "controllerBindingRows" : "keyboardBindingRows");
                Assert.That(rows.arraySize, Is.EqualTo(gamepad ? 11 : 15));
                for (int i = rows.arraySize - 4; i < rows.arraySize; i++)
                {
                    var row = rows.GetArrayElementAtIndex(i);
                    Assert.That(row.FindPropertyRelative("rebindButton").objectReferenceValue, Is.Not.Null);
                    Assert.That(row.FindPropertyRelative("valueText").objectReferenceValue, Is.Not.Null);
                }
            }
        }

        [Test]
        public void DialogueUsesUnframedGlyphShortcutsAndThoughtStyleDoesNotLeak()
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/DialogueSystem.prefab"));
            var actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"));
            try
            {
                var view = root.GetComponentInChildren<DialogueView>(true);
                var auto = actions.FindAction("Player/DialogueAuto", true);
                auto.ApplyBindingOverride(0, "<Mouse>/rightButton");
                view.SetToolBindings(auto, actions.FindAction("Player/DialogueFastForward", true), actions.FindAction("Player/DialogueLog", true), false);
                var glyph = view.AutoPlayButton.GetComponentInChildren<InputGlyphDisplay>(true);
                Assert.That(glyph.IconImage.sprite.name, Is.EqualTo(InputGlyphCatalog.GetGlyphNameForControlPath("<Mouse>/rightButton")));
                view.SetToolBindings(auto, null, null, true);
                Assert.That(glyph.IconImage.sprite.name, Is.EqualTo(InputGlyphCatalog.GetGlyphNameForControlPath("<Gamepad>/rightShoulder")));
                foreach (var button in new[] { view.AdvanceButton, view.AutoPlayButton, view.FastForwardButton, view.LogButton })
                {
                    Assert.That(button.GetComponent<Image>().color.a, Is.Zero);
                    Assert.That(button.GetComponent<MenuSelectionVisual>(), Is.Null);
                    Assert.That(button.transition, Is.EqualTo(Selectable.Transition.None));
                }
                FontStyle normal = view.LineText.fontStyle;
                view.SetInnerThought(true); Assert.That(view.LineText.fontStyle, Is.EqualTo(FontStyle.Italic));
                view.SetInnerThought(false); Assert.That(view.LineText.fontStyle, Is.EqualTo(normal));
                Assert.That(view.AdvanceButton.GetComponentInChildren<Text>().text, Is.EqualTo(">"));
                var refresh = typeof(DialogueView).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                var arrow = view.AdvanceButton.GetComponentInChildren<Text>(true);
                view.SetAdvanceReady(true, true); refresh.Invoke(view, null);
                Assert.That(arrow.enabled, Is.True, "Reduced motion should keep the ready indicator steady.");
                view.SetAdvanceReady(false, true); refresh.Invoke(view, null);
                Assert.That(arrow.enabled, Is.False, "The indicator must disappear while typing, choosing or reading the log.");
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(actions); }
        }
    }
}
