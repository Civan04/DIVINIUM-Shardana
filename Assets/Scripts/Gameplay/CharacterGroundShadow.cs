using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.Gameplay
{
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class CharacterGroundShadow : MonoBehaviour
    {
        [SerializeField] private PlayerSpritePresenter presenter;
        [SerializeField] private MeshRenderer shadowRenderer;
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Min(.05f)] private float width = .85f;
        [SerializeField, Min(.05f)] private float depth = .5f;
        [SerializeField, Min(.1f)] private float maximumDrop = 1.5f;
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private Vector3 previousFeet = Vector3.positiveInfinity;
        private Quaternion previousBillboard;
        private float nextProbe;

        public MeshRenderer ShadowRenderer => shadowRenderer;

        public void Configure(PlayerSpritePresenter owner, MeshRenderer renderer)
        {
            presenter = owner; shadowRenderer = renderer;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void OnEnable() { previousFeet = Vector3.positiveInfinity; nextProbe = 0; }
        private void OnDisable() { if (shadowRenderer != null) shadowRenderer.enabled = false; }

        private void LateUpdate()
        {
            if (presenter == null || shadowRenderer == null) return;
            if (!presenter.isActiveAndEnabled || presenter.Renderer == null || !presenter.Renderer.enabled ||
                QualitySettings.shadows == UnityEngine.ShadowQuality.Disable)
            { shadowRenderer.enabled = false; previousFeet = Vector3.positiveInfinity; return; }
            Vector3 feet = presenter.Renderer.transform.position;
            Quaternion billboard = presenter.Renderer.transform.rotation;
            if ((feet - previousFeet).sqrMagnitude < .000001f && billboard == previousBillboard && Time.unscaledTime < nextProbe) return;
            previousFeet = feet; previousBillboard = billboard; nextProbe = Time.unscaledTime + .2f;
            int count = Physics.RaycastNonAlloc(feet + Vector3.up * .5f, Vector3.down, hits,
                maximumDrop + .5f, groundLayers, QueryTriggerInteraction.Ignore);
            int best = -1;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.transform.IsChildOf(presenter.MotionRoot) || presenter.transform.IsChildOf(hit.collider.transform) || hit.normal.y < .5f ||
                    hit.point.y > feet.y + .08f || hit.distance >= distance) continue;
                best = i; distance = hit.distance;
            }
            shadowRenderer.enabled = best >= 0;
            if (best < 0) return;
            var ground = hits[best];
            var visual = shadowRenderer.transform;
            visual.SetPositionAndRotation(ground.point + ground.normal * .015f,
                Quaternion.LookRotation(ground.normal, Vector3.forward));
            // The billboard can rotate or inherit a scaled carrier; the footprint stays on the ground.
            visual.localScale = Vector3.one;
            Vector3 inherited = visual.lossyScale;
            visual.localScale = new Vector3(width / Mathf.Max(.001f, Mathf.Abs(inherited.x)),
                depth / Mathf.Max(.001f, Mathf.Abs(inherited.y)), 1f / Mathf.Max(.001f, Mathf.Abs(inherited.z)));
        }
    }
}
