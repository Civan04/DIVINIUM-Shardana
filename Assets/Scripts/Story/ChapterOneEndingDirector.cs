using System.Collections;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Story
{
    // Presentation only; the existing story transaction owns the completion receipt.
    [DisallowMultipleComponent]
    public sealed class ChapterOneEndingDirector : MonoBehaviour
    {
        private static ChapterOneEndingDirector instance;
        public static bool IsOpen => instance != null && (instance.showing || instance.presenting);
        public const string CompletionId = "gf01_c1_build_credits";
        [SerializeField] private CanvasGroup view;
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private Text title, body, status, buttonLabel;
        [SerializeField] private Button menuButton;
        [SerializeField] private ScrollRect scroll;
        private GameSaveSession session;
        private PlayerMotor player;
        private Coroutine routine;
        private bool holding, showing, committed, presenting;
        private float openedAt, retryAfter;
        private Vector3 safePosition;
        private bool bodyEnabled;
        private float typographyScale = -1;
        private bool waitingForSave;
        private CompanionFollower companion;
        private PlayerSpritePresenter playerPresenter, companionPresenter;
        private Vector3 companionStart;
        [SerializeField] private Vector3 departureDirection = Vector3.forward;

        public bool IsWaitingForSave => waitingForSave;
        public void ConfigureDeparture(Vector3 direction) => departureDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;

        public bool IsShowing => showing;
        public bool IsCommitted => committed;
        public Button MenuButton => menuButton;
        public void Configure(CanvasGroup panel, CanvasGroup black, Text heading, Text credits, Text error,
            Text label, Button button, ScrollRect scrolling)
        { view = panel; fade = black; title = heading; body = credits; status = error;
            buttonLabel = label; menuButton = button; scroll = scrolling; }

        private void Awake()
        {
            instance = this;
            view.alpha = fade.alpha = 0; view.blocksRaycasts = fade.blocksRaycasts = false;
            menuButton.onClick.AddListener(ReturnToMenu);
        }
        private void OnEnable() { instance = this; LocalizationSettings.SelectedLocaleChanged += LocaleChanged; }
        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            if (routine != null) StopCoroutine(routine);
            routine = null; Release(); showing = presenting = false;
            if (instance == this) instance = null;
        }
        private void Update()
        {
            if (!GameSaveSession.IsGameplayReady || LoadingScreen.IsLoading) return;
            if (!showing && !presenting && Time.unscaledTime >= retryAfter && !DialogueController.IsDialogueActive && PlayerInputReader.CanReadGameplayInput &&
                FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted("gf01_crossroads_open") == true)
            { presenting = true; routine = StartCoroutine(Present()); }
            if (!showing) return;
            bool ready = Time.unscaledTime - openedAt >= 2;
            menuButton.interactable = ready;
            if (ready && !committed && !waitingForSave)
            {
                float movement = UIInputHints.FindAction("UI/Navigate")?.ReadValue<Vector2>().y ?? 0;
                float overflow = Mathf.Max(1, scroll.content.rect.height - scroll.viewport.rect.height);
                float speed = Mathf.Abs(movement) > .2f ? movement * 240 : -25;
                if (UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed != true)
                    scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + speed * Time.unscaledDeltaTime / overflow);
            }
            if (ready && UIInputHints.CancelPressedThisFrame)
            { UIInputHints.ConsumeBackInput(); ReturnToMenu(); }
        }
        private void LateUpdate()
        {
            if (!showing) return;
            float scale = Mathf.Max(.1f, view.GetComponentInParent<Canvas>().scaleFactor);
            if (!Mathf.Approximately(scale, typographyScale))
            {
                typographyScale = scale;
                title.fontSize = Mathf.Max(36, Mathf.CeilToInt(18 / scale));
                body.fontSize = Mathf.Max(24, Mathf.CeilToInt(14 / scale));
                buttonLabel.fontSize = Mathf.Max(25, Mathf.CeilToInt(14 / scale));
                status.fontSize = Mathf.Max(21, Mathf.CeilToInt(12 / scale));
            }
            var glyph = menuButton.GetComponentInChildren<InputGlyphDisplay>();
            if (glyph?.IconImage?.sprite != null)
            {
                float height = Mathf.Max(36, 18 / scale);
                glyph.IconImage.rectTransform.sizeDelta = new Vector2(height * glyph.IconImage.sprite.rect.width / glyph.IconImage.sprite.rect.height, height);
            }
        }
        private IEnumerator Present()
        {
            session = FindFirstObjectByType<GameSaveSession>(); player = FindFirstObjectByType<PlayerMotor>();
            committed = StoryFlowController.Instance.State.IsSequenceCompleted(CompletionId);
            safePosition = player.transform.position;
            var controller = player.GetComponent<CharacterController>(); bodyEnabled = controller.enabled;
            if (!committed && !session.SaveNow())
            {
                session.SuspendSaving(this); GameplayTimeCoordinator.Pause(this); holding = true;
                CursorStateCoordinator.RequestVisible(this);
                waitingForSave = showing = true; presenting = false; routine = null;
                openedAt = Time.unscaledTime - 2; RefreshText();
                view.alpha = 1; view.blocksRaycasts = view.interactable = true;
                menuButton.interactable = true; EventSystem.current?.SetSelectedGameObject(menuButton.gameObject);
                yield break;
            }
            session.SuspendSaving(this); GameplayTimeCoordinator.Pause(this); holding = true;
            CursorStateCoordinator.RequestVisible(this);
            player.StopMotion();
            float elapsed = 0;
            var direction = departureDirection.sqrMagnitude > .1f ? departureDirection : player.transform.forward;
            companion = FindFirstObjectByType<CompanionFollower>();
            if (companion != null) companionStart = companion.transform.position;
            playerPresenter = player.GetComponentInChildren<PlayerSpritePresenter>();
            companionPresenter = companion != null ? companion.GetComponentInChildren<PlayerSpritePresenter>() : null;
            playerPresenter?.BeginNarrativeMotion(this); companionPresenter?.BeginNarrativeMotion(this);
            bool companionAction = companion != null && companion.TryBeginAction(this);
            while (elapsed < 3 && !committed)
            {
                elapsed += Time.unscaledDeltaTime;
                if (!GameSettingsStore.ReduceMotion && controller.enabled)
                {
                    float delta = Mathf.Max(.0001f, Time.unscaledDeltaTime);
                    var before = player.transform.position;
                    player.transform.rotation = Quaternion.LookRotation(direction);
                    controller.Move((direction * .65f + Vector3.down * .5f) * delta);
                    playerPresenter?.SetNarrativeVelocity(this, (player.transform.position - before) / delta);
                    if (companionAction)
                    {
                        before = companion.transform.position;
                        companion.MoveForAction(this, before + direction * (.65f * delta), delta);
                        companionPresenter?.SetNarrativeVelocity(this, (companion.transform.position - before) / delta);
                    }
                }
                fade.alpha = Mathf.SmoothStep(0, 1, (elapsed - 1.5f) / 1.5f);
                yield return null;
            }
            fade.alpha = 1; fade.blocksRaycasts = true;
            // Credits never move the saved arrival toward an unavailable chapter.
            controller.enabled = false; player.transform.position = safePosition; controller.enabled = bodyEnabled;
            if (companionAction) { companion.transform.position = companionStart; companion.EndAction(this); }
            playerPresenter?.EndNarrativeMotion(this); companionPresenter?.EndNarrativeMotion(this);
            showing = true; openedAt = Time.unscaledTime; RefreshText();
            view.alpha = 1; view.blocksRaycasts = true; view.interactable = true;
            scroll.verticalNormalizedPosition = 1;
            menuButton.interactable = false;
            EventSystem.current?.SetSelectedGameObject(menuButton.gameObject);
            presenting = false; routine = null;
        }
        private void LocaleChanged(UnityEngine.Localization.Locale locale) { if (showing) RefreshText(); }
        private static string Text(string key, string en, string it, string table = "UI_Story")
        {
            var value = new DiviniumShardana.GameData.LocalizedGameText(); value.Configure(key, en, it, table); return value.Resolve();
        }
        private void RefreshText()
        {
            title.text = Text("c1.ending.title", "Chapter I completed", "Capitolo I completato");
            body.text = committed || waitingForSave ? "" : Text("credits.body", "DIVINIUM: SHARDANA", "DIVINIUM: SHARDANA", "UI_Credits")
                .Replace("{version}", Application.version).Replace("{unityVersion}", Application.unityVersion);
            buttonLabel.text = Text("c1.ending.menu", "Main Menu", "Menu principale"); status.text = "";
            if (waitingForSave)
            {
                title.text = Text("c1.ending.save_error_title", "Save unsuccessful", "Salvataggio non riuscito");
                buttonLabel.text = Text("c1.ending.retry", "Retry", "Riprova");
                status.text = Text("c1.ending.save_pending", "Your current progress is still open. Retry to continue.", "La partita resta aperta. Riprova per proseguire.");
            }
        }
        public void ReturnToMenu()
        {
            if (!showing || Time.unscaledTime - openedAt < 2 || LoadingScreen.IsLoading) return;
            if (waitingForSave)
            {
                waitingForSave = showing = false; view.alpha = 0; view.blocksRaycasts = false;
                Release(); retryAfter = Time.unscaledTime;
                return;
            }
            session.ResumeSaving(this);
            if (!committed && !StoryFlowController.Instance.TryBeginImmediateSequence(CompletionId))
            {
                session.SuspendSaving(this);
                status.text = Text("c1.ending.save_error", "Could not save completion. Please try again.",
                    "Impossibile salvare il completamento. Riprova."); return;
            }
            committed = true; Release();
            LoadingScreen.LoadScene("MainMenu", LoadingTransitionStyle.Cinematic);
        }
        private void Release()
        {
            if (!holding) return; holding = false;
            playerPresenter?.EndNarrativeMotion(this); companionPresenter?.EndNarrativeMotion(this); companion?.EndAction(this);
            session?.ResumeSaving(this); GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
        }
    }
}
