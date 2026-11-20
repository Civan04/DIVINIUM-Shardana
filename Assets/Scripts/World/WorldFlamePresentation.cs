using DiviniumShardana.Combat;
using DiviniumShardana.Settings;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class WorldFlamePresentation : MonoBehaviour
    {
        private static readonly int Motion = Shader.PropertyToID("_MotionScale");
        private MeshRenderer surface;
        private MaterialPropertyBlock properties;
        private bool combatSet;
        private bool originallyEnabled;
        private Bounds originalBounds;
        public float MotionScale { get; private set; }

        private void OnEnable()
        {
            surface = GetComponent<MeshRenderer>();
            originallyEnabled = surface.enabled;
            originalBounds = surface.localBounds;
            var animatedBounds = originalBounds;
            animatedBounds.Expand(new Vector3(.4f, .08f, .2f));
            surface.localBounds = animatedBounds;
            combatSet = GetComponentInParent<CombatWorldStage>() != null;
            properties ??= new MaterialPropertyBlock();
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (surface == null) return;
            surface.enabled = originallyEnabled && (!CombatController.IsCombatActive || combatSet);
            MotionScale = GameSettingsStore.ReduceMotion ? 0 : 1;
            surface.GetPropertyBlock(properties);
            properties.SetFloat(Motion, MotionScale);
            surface.SetPropertyBlock(properties);
        }

        private void OnDisable()
        {
            if (surface == null) return;
            surface.enabled = originallyEnabled;
            surface.localBounds = originalBounds;
            surface.SetPropertyBlock(null);
        }
    }
}
