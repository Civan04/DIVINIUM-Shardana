using DiviniumShardana.Gameplay;
using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.Linq;

namespace DiviniumShardana.World
{
    public sealed class AbyssalVisionEffect : MonoBehaviour
    {
        public const int OutlineLayer = 30;
        private Camera worldCamera, outlineCamera;
        private Volume volume;
        private VolumeProfile profile;
        private float remaining;
        private bool ownedWorldLayer, ownedVolumeLayer;
        private readonly List<GameObject> highlights = new List<GameObject>();
        private readonly Dictionary<LineRenderer, bool> legacyLines = new Dictionary<LineRenderer, bool>();
        private Material highlightMaterial;
        private ExplorationStateSaveComponent exploration;
        public bool IsActive => remaining > 0;
        public int HighlightCount => highlights.Count;

        public void Pulse(float seconds = 4)
        {
            ClearHighlights();
            if (worldCamera == null && !Initialize()) return;
            remaining = Mathf.Max(.1f, seconds); volume.weight = 1; outlineCamera.enabled = true;
        }

        public void PulseSupport(IEnumerable<CompanionSupportInteractable> targets, float seconds = 4)
        {
            Pulse(seconds);
            if (!IsActive) return;
            foreach (var mesh in targets.Where(t => t != null && t.AbilityPresentation != null)
                .SelectMany(t => t.AbilityPresentation.AbilityMeshes).Distinct().ToArray())
                AddHighlight(mesh.transform, mesh.sharedMesh, WorldAbilityWheelView.SupportColor);
        }

        public void HighlightPerception(GameObject preview)
        {
            if (!IsActive || preview == null) return;
            var lines = preview.GetComponentsInChildren<LineRenderer>(true);
            var surfaces = FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
                .Where(m => m.gameObject.layer != OutlineLayer && m.sharedMesh != null && m.TryGetComponent<MeshRenderer>(out var r)
                    && r.enabled && !r.forceRenderingOff && r.sharedMaterial != null && r.sharedMaterial.renderQueue < 3000).ToArray();
            // Existing saves/scenes contain twelve edges per authored reveal volume.
            // Clip the real nearby surfaces to that footprint, not a solid box in front of the room.
            for (int start = 0; start + 11 < lines.Length; start += 12)
            {
                var bounds = new Bounds(WorldPosition(lines[start], 0), Vector3.zero);
                for (int i = start; i < start + 12; i++)
                    for (int p = 0; p < lines[i].positionCount; p++) bounds.Encapsulate(WorldPosition(lines[i], p));
                foreach (var surface in surfaces.Where(m => m.GetComponent<Renderer>().bounds.Intersects(bounds)))
                {
                    var visual = AddHighlight(surface.transform, surface.sharedMesh, WorldAbilityWheelView.VisionColor);
                    if (visual == null) continue;
                    var renderer = visual.GetComponent<MeshRenderer>(); var properties = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(properties); properties.SetFloat("_UseClip", 1);
                    properties.SetVector("_ClipMin", bounds.min); properties.SetVector("_ClipMax", bounds.max);
                    renderer.SetPropertyBlock(properties);
                }
            }
        }

        private static Vector3 WorldPosition(LineRenderer line, int index) => line.useWorldSpace ? line.GetPosition(index) : line.transform.TransformPoint(line.GetPosition(index));

        private GameObject AddHighlight(Transform parent, Mesh mesh, Color color)
        {
            if (highlightMaterial == null) return null;
            var node = new GameObject("Risonanza temporanea", typeof(MeshFilter), typeof(MeshRenderer));
            node.layer = OutlineLayer; node.transform.SetParent(parent, false);
            node.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.GetComponent<MeshRenderer>(); renderer.sharedMaterials = Enumerable.Repeat(highlightMaterial, mesh.subMeshCount).ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            var properties = new MaterialPropertyBlock(); color.a = .32f; properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties); highlights.Add(node); return node;
        }

        private bool Initialize()
        {
            worldCamera = Camera.main;
            if (worldCamera == null) return false;
            exploration = FindFirstObjectByType<ExplorationStateSaveComponent>();
            if (exploration != null) exploration.Restored += ClearPulse;
            highlightMaterial = Resources.Load<Material>("UI/WorldAbilityHighlight");
            ownedWorldLayer = (worldCamera.cullingMask & (1 << OutlineLayer)) != 0;
            worldCamera.cullingMask &= ~(1 << OutlineLayer);
            foreach (var line in FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.gameObject.layer == OutlineLayer))
            { legacyLines[line] = line.enabled; line.enabled = false; }
            var visual = new GameObject("Vista Abissale - composizione"); visual.transform.SetParent(transform, false);
            visual.layer = 31; volume = visual.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 11000; volume.weight = 0;
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile = profile;
            profile.Add<ColorAdjustments>(false).saturation.Override(-100);
            var cameraData = worldCamera.GetUniversalAdditionalCameraData();
            ownedVolumeLayer = (cameraData.volumeLayerMask.value & (1 << 31)) == 0; cameraData.volumeLayerMask |= 1 << 31;
            var overlay = new GameObject("Risonanze - colori dopo il mondo"); overlay.transform.SetParent(visual.transform, false);
            outlineCamera = overlay.AddComponent<Camera>(); outlineCamera.CopyFrom(worldCamera); outlineCamera.cullingMask = 1 << OutlineLayer;
            outlineCamera.enabled = false; outlineCamera.clearFlags = CameraClearFlags.Depth;
            var data = outlineCamera.GetUniversalAdditionalCameraData(); data.renderType = CameraRenderType.Overlay;
            data.renderPostProcessing = false; data.volumeLayerMask = 0;
            cameraData.cameraStack.Add(outlineCamera);
            return true;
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
            if (remaining <= 0 && highlights.Count > 0) ClearHighlights();
        }

        private void ClearHighlights()
        {
            foreach (var node in highlights) if (node != null) { node.SetActive(false); Destroy(node); }
            highlights.Clear();
        }

        private void ClearPulse() { remaining = 0; ClearHighlights(); if (volume != null) volume.weight = 0; if (outlineCamera != null) outlineCamera.enabled = false; }
        private void OnDisable() => ClearPulse();
        private void OnDestroy()
        {
            ClearHighlights();
            if (exploration != null) exploration.Restored -= ClearPulse;
            foreach (var line in legacyLines) if (line.Key != null) line.Key.enabled = line.Value;
            if (worldCamera != null)
            {
                var data = worldCamera.GetUniversalAdditionalCameraData(); data.cameraStack.Remove(outlineCamera);
                if (ownedWorldLayer) worldCamera.cullingMask |= 1 << OutlineLayer;
                if (ownedVolumeLayer) data.volumeLayerMask &= ~(1 << 31);
            }
            if (volume != null) Destroy(volume.gameObject); if (profile != null) Destroy(profile);
        }
    }
}
