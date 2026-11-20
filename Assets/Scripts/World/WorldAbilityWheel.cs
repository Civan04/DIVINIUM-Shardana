using System;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Economy;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DiviniumShardana.World
{
    [DefaultExecutionOrder(-60)]
    public sealed class WorldAbilityWheel : MonoBehaviour
    {
        private static WorldAbilityWheel active;
        public static bool IsOpen => active != null && active.open;
        public static bool IsAbilityInvocation { get; private set; }
        private PlayerInputReader input;
        private GameSaveSession session;
        private AbyssalVisionEffect vision;
        private GameObject panel;
        private GameObject tutorial;
        [SerializeField] private string tutorialCompletionId;
        private Button[] choices;
        private bool open;
        private int openedFrame;
        private GameObject previousSelection;
        private CursorLockMode cursorLock;
        private bool cursorVisible;
        public void ConfigureTutorial(string completionId) => tutorialCompletionId = completionId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() { active = null; IsAbilityInvocation = false; }

        private void Start()
        {
            input = GetComponent<PlayerInputReader>();
            session = FindFirstObjectByType<GameSaveSession>();
            vision = GetComponent<AbyssalVisionEffect>() ?? gameObject.AddComponent<AbyssalVisionEffect>();
            BuildView();
        }

        private void Update()
        {
            if(tutorial!=null)tutorial.SetActive(PlayerInputReader.CanReadGameplayInput&&!open&&
                !string.IsNullOrEmpty(tutorialCompletionId)&&FindFirstObjectByType<ExplorationStateSaveComponent>()?.IsInteractionCompleted(tutorialCompletionId)!=true);
            bool toggle = input?.WorldAbilityAction?.WasPressedThisFrame() == true;
            if (!open) { if (toggle) TryOpen(); return; }
            if (!GameSaveSession.IsGameplayReady || CombatController.IsCombatActive || DialogueController.IsDialogueActive)
            { Close(); return; }
            if (Time.frameCount == openedFrame) return;
            if (toggle || UIInputHints.CancelPressedThisFrame || input.PausePressedThisFrame)
            { UIInputHints.ConsumeBackInput(); Close(); return; }
            Vector2 direction = UIInputHints.FindAction("UI/Navigate")?.ReadValue<Vector2>() ?? Vector2.zero;
            if (direction.sqrMagnitude > .3f)
            {
                int index = direction.x > 0 ? 1 : 0;
                if (choices[index].interactable && EventSystem.current?.currentSelectedGameObject != choices[index].gameObject)
                    choices[index].Select();
            }
        }

        public bool TryOpen()
        {
            if (open || panel == null || !PlayerInputReader.CanReadGameplayInput || !DialogueController.CanStartFromInteraction ||
                CombatController.IsCombatActive || GameMenuController.IsAnyOpen || ShopController.IsOpen ||
                NarrativeSlideshowController.IsPlaying || GameOverController.IsOpen) return false;
            active = this; open = true; openedFrame = Time.frameCount;
            previousSelection = EventSystem.current?.currentSelectedGameObject;
            cursorLock = Cursor.lockState; cursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            session?.SuspendSaving(this); GameplayTimeCoordinator.Pause(this);
            var progress = FindFirstObjectByType<GameProgressSaveComponent>();
            choices[0].interactable = progress?.HasFlag(GameProgressFlags.PactActive) == true;
            choices[1].interactable = FindFirstObjectByType<CompanionFollower>()?.IsAvailable == true;
            panel.SetActive(true);
            choices.FirstOrDefault(c => c.interactable)?.Select();
            return true;
        }

        public void Close()
        {
            if (!open) return;
            open = false; if (active == this) active = null;
            panel.SetActive(false); GameplayTimeCoordinator.Resume(this); session?.ResumeSaving(this);
            Cursor.lockState = cursorLock; Cursor.visible = cursorVisible;
            EventSystem.current?.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
        }

        // Only the wheel can invoke ability-only interactables; ordinary E prompts cannot consume them.
        public static T Invoke<T>(Func<T> action)
        {
            bool previous = IsAbilityInvocation; IsAbilityInvocation = true;
            try { return action(); } finally { IsAbilityInvocation = previous; }
        }

        public void Activate(int index)
        {
            if (!open || index < 0 || index >= choices.Length || !choices[index].interactable) return;
            Close();
            if (!PlayerInputReader.CanReadGameplayInput) return;
            Invoke(() =>
            {
                if (index == 0)
                {
                    vision.Pulse();
                    var target = FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None)
                        .Where(t => t.IsPerception && Vector3.Distance(transform.position, t.transform.position) <= 16 && t.CanInteract(gameObject))
                        .OrderBy(t => Vector3.Distance(transform.position, t.transform.position)).FirstOrDefault();
                    if (target != null) Show(target.Interact(gameObject));
                }
                else
                {
                    var target = FindObjectsByType<CompanionSupportInteractable>(FindObjectsSortMode.None)
                        .Where(t => (!t.IsCompleted || t.LastSaveError != null) && Vector3.Distance(transform.position, t.transform.position) <= 2.8f && t.CanInteract(gameObject))
                        .OrderBy(t => Vector3.Distance(transform.position, t.transform.position)).FirstOrDefault();
                    Show(target != null ? target.Interact(gameObject) : ExplorationLocalization.Get("ability.support.missing",
                        "No nearby obstacle needs support.", "Nessun ostacolo vicino richiede Sostenere."));
                }
                return true;
            });
        }

        private void Show(string message)
        { if (!string.IsNullOrWhiteSpace(message)) FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(message, 4); }

        private void BuildView()
        {
            var root = new GameObject("Ruota delle abilita", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false); panel = root;
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
            var scale = root.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 720); scale.matchWidthOrHeight = 1;
            var backdrop = new GameObject("Velo", typeof(RectTransform), typeof(Image)); backdrop.transform.SetParent(root.transform, false);
            var rect = (RectTransform)backdrop.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0, 0, 0, .4f);
            choices = new Button[2];
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                var go = new GameObject(i == 0 ? "Vista Abissale" : "Sostenere", typeof(RectTransform), typeof(CanvasRenderer), typeof(AbilityWheelSector), typeof(Button));
                go.transform.SetParent(root.transform, false); var r = (RectTransform)go.transform; r.sizeDelta = new Vector2(380, 380); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
                go.GetComponent<AbilityWheelSector>().RightSide = i == 1;
                var button = go.GetComponent<Button>(); choices[i] = button;
                button.targetGraphic = go.GetComponent<AbilityWheelSector>();
                var colors = button.colors; colors.normalColor = DiviniumUiPalette.Abyss(this); colors.highlightedColor = colors.selectedColor = DiviniumUiPalette.Bronze(this); colors.pressedColor = DiviniumUiPalette.MutedGold(this); button.colors = colors;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Activate(index));
                Label(go.transform, i == 0 ? "Kaelo\nVista Abissale" : "Jonah\nSostenere", new Vector2(i == 0 ? -112 : 112, 0), new Vector2(150, 90), 21);
            }
            Label(root.transform, ExplorationLocalization.Get("ability.title", "Abilities", "Abilita"), new Vector2(0, 240), new Vector2(400, 45), 28);
            Hint(root.transform, "UI/Submit", ExplorationLocalization.Get("ability.confirm", "Confirm", "Conferma"), -100);
            Hint(root.transform, "UI/Cancel", ExplorationLocalization.Get("ability.back", "Back", "Indietro"), 100);
            panel.SetActive(false);
            tutorial=new GameObject("Richiamo abilita",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));tutorial.transform.SetParent(transform,false);
            var hintCanvas=tutorial.GetComponent<Canvas>();hintCanvas.renderMode=RenderMode.ScreenSpaceOverlay;hintCanvas.sortingOrder=20;
            var hintScale=tutorial.GetComponent<CanvasScaler>();hintScale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;hintScale.referenceResolution=new Vector2(1280,720);hintScale.matchWidthOrHeight=1;
            var hint=Label(tutorial.transform,ExplorationLocalization.Get("ability.title","Abilities","Abilita"),Vector2.zero,new Vector2(160,42),21);
            hint.rectTransform.anchorMin=hint.rectTransform.anchorMax=Vector2.zero;hint.rectTransform.anchoredPosition=new Vector2(148,48);
            var fallback=Label(hint.transform,"",new Vector2(-90,0),new Vector2(42,36),18);
            var image=new GameObject("Binding",typeof(RectTransform),typeof(Image));image.transform.SetParent(fallback.transform,false);((RectTransform)image.transform).sizeDelta=new Vector2(32,32);
            var glyph=fallback.gameObject.AddComponent<InputGlyphDisplay>();glyph.Configure(null,image.GetComponent<Image>(),fallback);
            hint.gameObject.AddComponent<AbilityWheelHint>().Configure(glyph,"Player/WorldAbilityWheel");tutorial.SetActive(false);
        }

        private Text Label(Transform parent, string text, Vector2 position, Vector2 size, int fontSize)
        {
            var go = new GameObject(text.Replace('\n', ' '), typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = position; r.sizeDelta = size;
            var label = go.GetComponent<Text>(); label.font = DiviniumUiThemeContext.Resolve(this)?.BodyFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = text; label.fontSize = fontSize; label.alignment = TextAnchor.MiddleCenter; label.color = DiviniumUiPalette.PrimaryText(this); label.raycastTarget = false;
            return label;
        }

        private void Hint(Transform parent, string actionPath, string caption, float x)
        {
            var label = Label(parent, caption, new Vector2(x + 20, -240), new Vector2(125, 40), 19);
            var fallback = Label(parent, "", new Vector2(x - 65, -240), new Vector2(54, 36), 18);
            var icon = new GameObject("Binding", typeof(RectTransform), typeof(Image)); icon.transform.SetParent(fallback.transform, false);
            ((RectTransform)icon.transform).sizeDelta = new Vector2(36, 36);
            var glyph = fallback.gameObject.AddComponent<InputGlyphDisplay>(); glyph.Configure(null, icon.GetComponent<Image>(), fallback);
            var updater = label.gameObject.AddComponent<AbilityWheelHint>(); updater.Configure(glyph, actionPath);
        }

        private void OnDisable() { Close(); if (panel != null) panel.SetActive(false);if(tutorial!=null)tutorial.SetActive(false); }
        private void OnDestroy() { if (panel != null) Destroy(panel);if(tutorial!=null)Destroy(tutorial); }
    }
}
