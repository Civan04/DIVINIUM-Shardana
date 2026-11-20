using DiviniumShardana.Gameplay;
using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DiviniumShardana.World
{
    public sealed class AbyssalVisionEffect : MonoBehaviour
    {
        public const int OutlineLayer = 30;
        private Camera worldCamera, outlineCamera;
        private Volume volume;
        private VolumeProfile profile;
        private float remaining;
        private int originalMask;
        public bool IsActive => remaining > 0;

        public void Pulse(float seconds = 4)
        {
            if (worldCamera == null) Initialize();
            remaining = Mathf.Max(.1f, seconds); volume.weight = 1; outlineCamera.enabled = true;
        }

        private void Initialize()
        {
            worldCamera = Camera.main;
            originalMask = worldCamera.cullingMask; worldCamera.cullingMask &= ~(1 << OutlineLayer);
            var visual = new GameObject("Vista Abissale - composizione"); visual.transform.SetParent(transform, false);
            visual.layer = 31; volume = visual.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 11000; volume.weight = 0;
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile = profile;
            profile.Add<ColorAdjustments>(false).saturation.Override(-100);
            var cameraData = worldCamera.GetUniversalAdditionalCameraData(); cameraData.volumeLayerMask |= 1 << 31;
            var overlay = new GameObject("Vista Abissale - contorni blu"); overlay.transform.SetParent(visual.transform, false);
            outlineCamera = overlay.AddComponent<Camera>(); outlineCamera.CopyFrom(worldCamera); outlineCamera.cullingMask = 1 << OutlineLayer;
            outlineCamera.enabled = false; outlineCamera.clearFlags = CameraClearFlags.Depth;
            var data = outlineCamera.GetUniversalAdditionalCameraData(); data.renderType = CameraRenderType.Overlay;
            data.renderPostProcessing = false; data.volumeLayerMask = 0;
            cameraData.cameraStack.Add(outlineCamera);
        }

        private void LateUpdate()
        {
            if (worldCamera == null) return;
            if(CombatController.IsCombatActive||GameSaveSession.IsRestoring||LoadingScreen.IsLoading||GameOverController.IsOpen)remaining=0;
            outlineCamera.transform.SetPositionAndRotation(worldCamera.transform.position, worldCamera.transform.rotation);
            outlineCamera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            outlineCamera.fieldOfView = worldCamera.fieldOfView; outlineCamera.orthographic = worldCamera.orthographic;
            outlineCamera.orthographicSize = worldCamera.orthographicSize; outlineCamera.rect = worldCamera.rect;
            if (remaining > 0 && PlayerInputReader.CanReadGameplayInput) remaining = Mathf.Max(0, remaining - Time.unscaledDeltaTime);
            volume.weight = Mathf.Clamp01(remaining / .25f); outlineCamera.enabled = remaining > 0;
        }

        private void OnDisable() { remaining = 0; if (volume != null) volume.weight = 0; if (outlineCamera != null) outlineCamera.enabled = false; }
        private void OnDestroy()
        {
            if (worldCamera != null) { worldCamera.GetUniversalAdditionalCameraData().cameraStack.Remove(outlineCamera); worldCamera.cullingMask = originalMask; }
            if (volume != null) Destroy(volume.gameObject); if (profile != null) Destroy(profile);
        }
    }
}
