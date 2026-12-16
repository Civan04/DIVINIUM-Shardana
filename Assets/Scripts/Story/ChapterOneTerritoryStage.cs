using System.Collections;
using DiviniumShardana.Gameplay;
using DiviniumShardana.GameData;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.World;
using DiviniumShardana.UI;
using DiviniumShardana.Dialogue;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Presentation, 200)]
    public sealed class ChapterOneTerritoryStage : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private CompanionFollower companion;
        [SerializeField] private Camera nearCamera;
        [SerializeField] private Camera distantCamera;
        [SerializeField] private Vector3 shoreCamera, shoreCompanion;
        [SerializeField] private float shoreYaw, horizontalFov;
        [SerializeField] private TerritoryLandscapeAtmosphere atmosphere;
        [SerializeField] private SpriteRenderer worldLogo;
        [SerializeField] private Vector3 logoHidden, logoRaised;
        [SerializeField] private Vector3 houseReturn;
        [SerializeField] private float returnCameraYaw;
        [SerializeField] private LocalizedGameText exitRewardNotice;
        private ZoneCameraController rig;
        private OpenZoneCameraOrbit orbit;
        private bool initialized, shore;
        private float logoStarted = -1;
        private bool rewardNoticeShown;
        [SerializeField] private Image cinematicTitle;
        [SerializeField] private CanvasGroup openingBlack;
        [SerializeField] private Vector3 titleCityPeak;
        private float revealStarted = -1;
        private bool titleAdvanceRequested;
        private const string RewardNoticeKey = "c1.presentation.veins_reward_notice";
        private float rewardRetryAt;
        [SerializeField] private DialogueAsset villageDialogue;
        [SerializeField] private Vector3 villageDetailCamera, villageDetailLook, villageWideCamera, villageWideLook;
        [SerializeField] private GameObject[] villageHiddenHud;
        private bool needsVillageIntro, villageIntroRunning, villageHold;
        private GameSaveSession villageSession;
        private bool[] villageHudDefaults;
        private MaterialPropertyBlock logoProperties;
        [SerializeField] private Vector3 dryShorePlayer, shoreLookAt;
        [SerializeField] private bool dryShore;
        public Vector3 ShoreLookAt => shoreLookAt;
        public void ConfigureDryShore(Vector3 actor, Vector3 friend, Vector3 camera, Vector3 lookAt)
        { dryShore = true; dryShorePlayer = actor; shoreCompanion = friend; shoreCamera = camera; shoreLookAt = lookAt;
            shoreYaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(lookAt - camera, Vector3.up)).eulerAngles.y; }
        public bool IsVillageIntroRunning => villageIntroRunning;
        public float TitleElapsed => logoStarted < 0 ? 0 : Time.unscaledTime - logoStarted;

        public void ConfigureVillageIntroduction(DialogueAsset dialogue, Vector3 detailCamera, Vector3 detailLook,
            Vector3 wideCamera, Vector3 wideLook, GameObject[] hud)
        {
            villageDialogue = dialogue; villageDetailCamera = detailCamera; villageDetailLook = detailLook;
            villageWideCamera = wideCamera; villageWideLook = wideLook; villageHiddenHud = hud;
        }

        public Image CinematicTitle => cinematicTitle;
        public void ConfigureFinalPresentation(Image title, CanvasGroup black, Vector3 peak)
        { cinematicTitle = title; openingBlack = black; titleCityPeak = peak; }

        public bool IsShore => initialized && shore;
        public SpriteRenderer WorldLogo => worldLogo;
        public Camera DistantCamera => distantCamera;

        public void Configure(PlayerMotor actor, CompanionFollower friend, Camera close, Camera far,
            Vector3 cameraPosition, Vector3 companionPosition, float yaw, float fov,
            TerritoryLandscapeAtmosphere air, SpriteRenderer logo, Vector3 from, Vector3 to,
            Vector3 houseArrival, float houseCameraHeading, LocalizedGameText rewardNotice)
        {
            player = actor; companion = friend; nearCamera = close; distantCamera = far;
            shoreCamera = cameraPosition; shoreCompanion = companionPosition;
            shoreYaw = yaw; horizontalFov = fov; atmosphere = air;
            worldLogo = logo; logoHidden = from; logoRaised = to;
            houseReturn = houseArrival; returnCameraYaw = houseCameraHeading; exitRewardNotice = rewardNotice;
        }

        private void Awake()
        {
            rig = nearCamera.GetComponent<ZoneCameraController>();
            orbit = nearCamera.GetComponent<OpenZoneCameraOrbit>();
        }

        public void CaptureSave(GameSaveData data)
        {
            data.customData.RemoveAll(item => item.key == RewardNoticeKey);
            if (rewardNoticeShown) data.customData.Add(new SaveKeyValue { key = RewardNoticeKey, value = "1" });
        }

        public void RestoreSave(GameSaveData data)
        {
            // Latch the view for this scene load. The logo commit must not expose the village before the fade.
            shore = data?.unlockedFlags?.Contains(GameProgressFlags.VeinsCleared.ToLowerInvariant()) == true &&
                data.unlockedFlags.Contains(GameProgressFlags.LogoShown.ToLowerInvariant()) != true;
            initialized = true;
            revealStarted = -1;
            titleAdvanceRequested = false;
            rewardNoticeShown = data?.customData?.Exists(item => item.key == RewardNoticeKey && item.value == "1") == true;
            needsVillageIntro = !shore && villageDialogue != null &&
                data?.unlockedFlags?.Contains(GameProgressFlags.LogoShown.ToLowerInvariant()) == true &&
                FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(villageDialogue.ConversationId) != true;
            rig ??= nearCamera.GetComponent<ZoneCameraController>();
            orbit ??= nearCamera.GetComponent<OpenZoneCameraOrbit>();
            // The motor remains an active save service; disabling only its body freezes this staged scene.
            player.StopMotion(); player.enabled = true;
            var body = player.GetComponent<CharacterController>();
            if (body != null) body.enabled = !shore;
            companion.enabled = !shore;
            if (shore)
            {
                if (dryShore) player.transform.SetPositionAndRotation(dryShorePlayer,
                    Quaternion.LookRotation(Vector3.ProjectOnPlane(shoreLookAt - dryShorePlayer, Vector3.up)));
                companion.transform.SetPositionAndRotation(shoreCompanion, Quaternion.Euler(0, shoreYaw, 0));
                if (dryShore) companion.Presenter?.FaceTowards(shoreLookAt);
                rig.enabled = false; if (orbit != null) orbit.enabled = false;
                nearCamera.transform.SetPositionAndRotation(shoreCamera, Quaternion.Euler(dryShore ? 0 : -12, shoreYaw, 0));
                ApplyLens();
            }
            else
            {
                rig.enabled = true; if (orbit != null) orbit.enabled = true;
                if (orbit != null && Vector3.Distance(player.transform.position, houseReturn) < 10)
                    orbit.ResetOrientation(returnCameraYaw);
                nearCamera.fieldOfView = rig.ActiveProfile.FieldOfView;
                rig.SnapToActiveProfile();
                if (needsVillageIntro)
                {
                    rig.enabled = false; if (orbit != null) orbit.enabled = false;
                    SetVillageCamera(villageDetailCamera, villageDetailLook, 58);
                }
            }
            atmosphere?.ApplyView(shore ? 1 : 2);
            SyncCamera();
        }

        private void ApplyLens() => nearCamera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(
            horizontalFov, Mathf.Max(.1f, nearCamera.aspect));

        private void LateUpdate()
        {
            if (!initialized) return;
            atmosphere?.ApplyView(shore ? 1 : 2);
            if (shore)
            {
                ApplyLens();
                if (dryShore)
                {
                    player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(shoreLookAt - player.transform.position, Vector3.up));
                    companion.Presenter?.FaceTowards(shoreLookAt);
                }
            }
            SyncCamera();
            if (!shore)
            {
                if (cinematicTitle != null) cinematicTitle.gameObject.SetActive(false);
                if (openingBlack != null) openingBlack.alpha = 0;
                if (worldLogo != null) worldLogo.gameObject.SetActive(false);
                if (needsVillageIntro && !villageIntroRunning && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading)
                    StartCoroutine(EstablishVillage());
                if (!rewardNoticeShown && Time.unscaledTime >= rewardRetryAt && !villageIntroRunning && PlayerInputReader.CanReadGameplayInput && !LoadingScreen.IsLoading &&
                    FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted("gf01_house_sighted") == true &&
                    FindFirstObjectByType<GameSaveSession>()?.HasCommittedEffect("story.complete.gf01_veins_exit") == true &&
                    FindFirstObjectByType<GameProgressSaveComponent>()?.HasFlag(GameProgressFlags.SaDomuFound) != true)
                {
                    rewardNoticeShown = true;
                    if (FindFirstObjectByType<GameSaveSession>()?.SaveNow() == true)
                        FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(exitRewardNotice?.Resolve(), 6);
                    else { rewardNoticeShown = false; rewardRetryAt = Time.unscaledTime + 5; }
                }
                return;
            }
            var slideshow = FindFirstObjectByType<NarrativeSlideshowController>();
            bool title = shore && slideshow != null && NarrativeSlideshowController.IsPlaying &&
                slideshow.ActiveSlideshow?.SlideshowId == "gf01_bocche_logo";
            if (cinematicTitle != null)
            {
                if (revealStarted < 0 && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading)
                    revealStarted = Time.unscaledTime;
                if (openingBlack != null) openingBlack.alpha = revealStarted < 0 ? 1 :
                    1 - Mathf.SmoothStep(0, 1, (Time.unscaledTime - revealStarted - 1.2f) / 1.4f);
                if (!title)
                {
                    logoStarted = -1;
                    cinematicTitle.gameObject.SetActive(false);
                    nearCamera.transform.SetPositionAndRotation(shoreCamera, Quaternion.Euler(dryShore ? 0 : -12, shoreYaw, 0));
                    if (worldLogo != null) worldLogo.gameObject.SetActive(false);
                }
                else
                {
                    if (logoStarted < 0) logoStarted = Time.unscaledTime;
                    float elapsed = Time.unscaledTime - logoStarted;
                    // The city disappears first. The title alone then holds on black before the ellipsis.
                    if (openingBlack != null) openingBlack.alpha = Mathf.SmoothStep(0, 1, (elapsed - 8) / 2);
                    float move = GameSettingsStore.ReduceMotion ? 1 : Mathf.SmoothStep(0, 1, elapsed / 6);
                    nearCamera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(Mathf.Lerp(horizontalFov, 86, move), Mathf.Max(.1f, nearCamera.aspect));
                    var end = shoreCamera + Quaternion.Euler(0, shoreYaw, 0) * Vector3.forward * 7;
                    float tilt = Mathf.Atan(.38f * Mathf.Tan(nearCamera.fieldOfView * Mathf.Deg2Rad / 2)) * Mathf.Rad2Deg;
                    var look = Quaternion.LookRotation(titleCityPeak - end) * Quaternion.Euler(-tilt, 0, 0);
                    nearCamera.transform.SetPositionAndRotation(Vector3.Lerp(shoreCamera, end, move),
                        Quaternion.Slerp(Quaternion.Euler(dryShore ? 0 : -12, shoreYaw, 0), look, move));
                    var rect = cinematicTitle.rectTransform;
                    float aspect = Mathf.Max(.1f, nearCamera.aspect);
                    float logoAspect = cinematicTitle.sprite.rect.width / cinematicTitle.sprite.rect.height;
                    float width = Mathf.Min(.56f, .30f * logoAspect / aspect);
                    float height = width * aspect / logoAspect;
                    float show = 1 - Mathf.SmoothStep(0, 1, (elapsed - 13) / 1.3f);
                    rect.anchorMin = new Vector2(.5f - width / 2, .5f - height / 2);
                    rect.anchorMax = rect.anchorMin + new Vector2(width, height);
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                    cinematicTitle.color = new Color(1, 1, 1, show);
                    cinematicTitle.gameObject.SetActive(elapsed >= 8);
                    if (worldLogo != null)
                    {
                        worldLogo.gameObject.SetActive(elapsed < 8);
                        float rise = GameSettingsStore.ReduceMotion ? 1 : Mathf.SmoothStep(0, 1, (elapsed - 1.5f) / 5.5f);
                        float depth = Vector3.Distance(shoreCamera, titleCityPeak) + 3600;
                        worldLogo.transform.position = nearCamera.ViewportToWorldPoint(new Vector3(.5f, Mathf.Lerp(-.3f, .5f, rise), depth));
                        worldLogo.transform.rotation = nearCamera.transform.rotation;
                        float worldWidth = width * 2 * depth * Mathf.Tan(nearCamera.fieldOfView * Mathf.Deg2Rad / 2) * aspect;
                        worldLogo.transform.localScale = Vector3.one * (worldWidth / worldLogo.sprite.bounds.size.x);
                        worldLogo.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (elapsed - 1.5f) / .7f));
                        logoProperties ??= new MaterialPropertyBlock();
                        logoProperties.SetColor("_Tint", worldLogo.color); worldLogo.SetPropertyBlock(logoProperties);
                    }
                    if (slideshow.View?.overlayLogo != null) slideshow.View.overlayLogo.gameObject.SetActive(false);
                    if (slideshow.HasCompletionError)
                    {
                        // Keep the existing, actionable save error above our cinematic curtain.
                        slideshow.View.canvas.sortingOrder = 460;
                    }
                    else if (elapsed >= 14.5f && !titleAdvanceRequested)
                    {
                        titleAdvanceRequested = true;
                        slideshow.AdvanceAutomatically();
                    }
                }
                SyncCamera();
                return;
            }
            if (worldLogo == null) return;
            worldLogo.gameObject.SetActive(title);
            if (!title) { logoStarted = -1; return; }
            if (logoStarted < 0) logoStarted = Time.unscaledTime;
            float t = GameSettingsStore.ReduceMotion ? 1 : Mathf.SmoothStep(0, 1, (Time.unscaledTime - logoStarted) / 4f);
            worldLogo.transform.position = Vector3.Lerp(logoHidden, logoRaised, t);
            worldLogo.color = new Color(1, 1, 1, GameSettingsStore.ReduceMotion ? 1 : Mathf.Clamp01((Time.unscaledTime - logoStarted) / .8f));
            // This title is depth-tested in the world, behind the city, rather than duplicated on the HUD.
            if (slideshow.View?.overlayLogo != null) slideshow.View.overlayLogo.gameObject.SetActive(false);
        }

        private void SetVillageCamera(Vector3 position, Vector3 look, float fov)
        {
            nearCamera.ResetProjectionMatrix(); nearCamera.fieldOfView = fov;
            nearCamera.transform.position = position; nearCamera.transform.LookAt(look); SyncCamera();
        }

        private IEnumerator EstablishVillage()
        {
            villageIntroRunning = true; needsVillageIntro = false;
            if (DialogueController.IsDialogueActive) { villageIntroRunning = false; yield break; }
            villageSession = FindFirstObjectByType<GameSaveSession>();
            villageSession?.SuspendSaving(this); GameplayTimeCoordinator.Pause(this); villageHold = true;
            villageHudDefaults = new bool[villageHiddenHud?.Length ?? 0];
            for (int i = 0; i < villageHudDefaults.Length; i++)
                if (villageHiddenHud[i] != null) { villageHudDefaults[i] = villageHiddenHud[i].activeSelf; villageHiddenHud[i].SetActive(false); }
            bool action = companion != null && companion.TryBeginAction(this);
            if (action)
            {
                var at = player.transform.position + Vector3.right * 1.45f + Vector3.forward * .35f;
                companion.MoveForAction(this, at, 2);
                companion.GetComponentInChildren<PlayerSpritePresenter>()?.FaceTowards(player.transform.position);
            }
            rig.enabled = false; if (orbit != null) orbit.enabled = false;
            SetVillageCamera(villageDetailCamera, villageDetailLook, 58);
            for (float time = 0; time < 5.2f; time += Time.unscaledDeltaTime)
            {
                float t = GameSettingsStore.ReduceMotion ? 1 : Mathf.SmoothStep(0, 1, time / 5.2f);
                SetVillageCamera(Vector3.Lerp(villageDetailCamera, villageWideCamera, t),
                    Vector3.Lerp(villageDetailLook, villageWideLook, t), 65);
                yield return null;
            }
            rig.enabled = true; if (orbit != null) orbit.enabled = true;
            nearCamera.fieldOfView = rig.ActiveProfile.FieldOfView; rig.SnapToActiveProfile(); SyncCamera();
            DialogueController.TryStartSceneDialogue(villageDialogue, gameObject);
            if (action) companion.EndAction(this);
            ReleaseVillageHold(); villageIntroRunning = false;
        }

        private void ReleaseVillageHold()
        {
            if (!villageHold) return;
            villageHold = false; villageSession?.ResumeSaving(this); GameplayTimeCoordinator.Resume(this);
            for (int i = 0; i < (villageHudDefaults?.Length ?? 0); i++)
                if (villageHiddenHud[i] != null) villageHiddenHud[i].SetActive(villageHudDefaults[i]);
            companion?.EndAction(this);
        }

        private void OnDisable() => ReleaseVillageHold();

        private void SyncCamera()
        {
            if (distantCamera == null || nearCamera == null) return;
            distantCamera.transform.SetPositionAndRotation(nearCamera.transform.position, nearCamera.transform.rotation);
            distantCamera.fieldOfView = nearCamera.fieldOfView; distantCamera.aspect = nearCamera.aspect;
            distantCamera.nearClipPlane = Mathf.Max(nearCamera.nearClipPlane,nearCamera.farClipPlane-2); distantCamera.farClipPlane = 150000;
        }
    }
}
