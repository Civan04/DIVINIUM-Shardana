using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent, DefaultExecutionOrder(150)]
    public sealed class CombatWorldStage : MonoBehaviour
    {
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private ZoneCameraController explorationCamera;
        [SerializeField] private Transform cameraShot;
        [SerializeField, Range(25, 65)] private float fieldOfView = 50;
        [SerializeField, Min(1)] private float minimumDistance = 10;
        [SerializeField, Min(0)] private float framingPadding = .25f;
        [SerializeField] private CombatStageActorView[] partySlots;
        [SerializeField] private CombatStageActorView[] enemySlots;
        [SerializeField] private PlayerSpriteAnimationProfile fallbackProfile;
        [SerializeField] private Renderer[] explorationVisuals;
        private readonly Dictionary<Renderer, bool> hidden = new Dictionary<Renderer, bool>();
        private Vector3 previousCameraPosition;
        private Quaternion previousCameraRotation;
        private float previousFieldOfView;
        private bool previousFollowEnabled;
        private CombatView view;
        private Vector2 previousCanvasSize;
        private Vector4 previousFrame;
        private Quaternion previousShotRotation;
        public bool IsActive { get; private set; }
        public Camera Camera => sceneCamera;
        public IReadOnlyList<CombatStageActorView> PartySlots => partySlots;
        public IReadOnlyList<CombatStageActorView> EnemySlots => enemySlots;
        public bool HasCoreReferences => sceneCamera != null && cameraShot != null && fallbackProfile != null &&
            partySlots != null && enemySlots != null && partySlots.Length == 4 && enemySlots.Length == 4 &&
            partySlots.Concat(enemySlots).All(slot => slot != null && slot.IsWorldFighter && slot.HasCoreReferences);

        public bool Begin(CombatSession session, CombatView combatView)
        {
            if (IsActive || !HasCoreReferences || combatView == null || combatView.worldFrame == null) return false;
            view = combatView;
            previousFollowEnabled = explorationCamera != null && explorationCamera.enabled;
            if (explorationCamera != null) explorationCamera.enabled = false;
            previousCameraPosition = sceneCamera.transform.position;
            previousCameraRotation = sceneCamera.transform.rotation;
            previousFieldOfView = sceneCamera.fieldOfView;
            foreach (var renderer in explorationVisuals)
                if (renderer != null && !hidden.ContainsKey(renderer))
                { hidden.Add(renderer, renderer.forceRenderingOff); renderer.forceRenderingOff = true; }
            IsActive = true;
            previousCanvasSize = Vector2.zero;
            sceneCamera.fieldOfView = fieldOfView;
            sceneCamera.transform.rotation = cameraShot.rotation;
            ConfigureSide(session.Party, partySlots, Vector3.right);
            ConfigureSide(session.Enemies, enemySlots, Vector3.left);
            FrameFighters();
            return true;
        }

        private void ConfigureSide(IReadOnlyList<CombatantState> actors, CombatStageActorView[] slots, Vector3 facing)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].gameObject.SetActive(i < actors.Count);
                if (i >= actors.Count) continue;
                var profile = view.fighterVisuals.FirstOrDefault(v => v.characterId == actors[i].DefinitionId)?.sprites ?? fallbackProfile;
                slots[i].ConfigureWorld(actors[i], profile, facing, sceneCamera);
            }
        }

        public void RefreshFormation(CombatSession session)
        {
            if (!IsActive || session == null) return;
            ConfigureSide(session.Party, partySlots, Vector3.right);
            ConfigureSide(session.Enemies, enemySlots, Vector3.left);
            previousCanvasSize = Vector2.zero;
            FrameFighters();
        }

        public void End()
        {
            if (!IsActive) return;
            IsActive = false;
            foreach (var slot in partySlots.Concat(enemySlots)) if (slot != null) slot.gameObject.SetActive(false);
            foreach (var entry in hidden) if (entry.Key != null) entry.Key.forceRenderingOff = entry.Value;
            hidden.Clear();
            if (sceneCamera != null)
            {
                sceneCamera.transform.SetPositionAndRotation(previousCameraPosition, previousCameraRotation);
                sceneCamera.fieldOfView = previousFieldOfView;
            }
            if (explorationCamera != null) explorationCamera.enabled = previousFollowEnabled;
            view = null;
        }

        private void LateUpdate() { if (IsActive) FrameFighters(); }
        private void OnDisable() { End(); }

        private void FrameFighters()
        {
            var canvas = view.GetComponent<Canvas>();
            Rect pixels = canvas.pixelRect;
            if (pixels.width <= 0 || pixels.height <= 0) return;
            // Canvas-local bounds avoid a camera/ScreenSpaceCamera feedback loop during reframing.
            Rect root = ((RectTransform)canvas.transform).rect;
            var panel = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, view.worldFrame);
            Vector2 low = ((Vector2)panel.min - root.min) / root.size * pixels.size + pixels.position;
            Vector2 high = ((Vector2)panel.max - root.min) / root.size * pixels.size + pixels.position;
            var frame = new Vector4(low.x, low.y, high.x, high.y);
            if (previousCanvasSize == pixels.size && Vector4.Distance(previousFrame, frame) < .5f &&
                Quaternion.Angle(previousShotRotation, cameraShot.rotation) < .01f) return;
            previousCanvasSize = pixels.size; previousFrame = frame; previousShotRotation = cameraShot.rotation;
            var slots = partySlots.Concat(enemySlots).Where(s => s.gameObject.activeSelf).ToArray();
            if (slots.Length == 0) return;
            Quaternion rotation = cameraShot.rotation;
            Quaternion inverse = Quaternion.Inverse(rotation);
            var bounds = new Bounds(inverse * slots[0].FramingBounds.center, Vector3.zero);
            foreach (var slot in slots)
            {
                var b = slot.FramingBounds;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                            bounds.Encapsulate(inverse * (b.center + Vector3.Scale(b.extents, new Vector3(x, y, z))));
            }
            float width = Mathf.Max(.15f, (high.x - low.x) / pixels.width);
            float height = Mathf.Max(.15f, (high.y - low.y) / pixels.height);
            Vector2 center = ((low + high) * .5f - pixels.position) / pixels.size;
            float aspect = pixels.width / pixels.height;
            float tangent = Mathf.Tan(fieldOfView * .5f * Mathf.Deg2Rad);
            float authoredDistance = Mathf.Abs(Vector3.Dot(cameraShot.position - rotation * bounds.center, -cameraShot.forward));
            float distance = Mathf.Max(minimumDistance, authoredDistance, bounds.extents.z +
                Mathf.Max((bounds.extents.x + framingPadding) / (tangent * aspect * width),
                    (bounds.extents.y + framingPadding) / (tangent * height)));
            Vector3 target = rotation * bounds.center - rotation * new Vector3(
                (center.x * 2 - 1) * distance * tangent * aspect, (center.y * 2 - 1) * distance * tangent, 0);
            sceneCamera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        }
    }
}
