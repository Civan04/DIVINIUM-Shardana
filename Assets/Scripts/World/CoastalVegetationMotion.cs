using DiviniumShardana.Settings;
using UnityEngine;

namespace DiviniumShardana.World
{
    public sealed class CoastalVegetationMotion : MonoBehaviour
    {
        [SerializeField] private Transform interactor;
        [SerializeField] private Renderer[] grass = System.Array.Empty<Renderer>();
        [SerializeField] private Renderer[] leaves = System.Array.Empty<Renderer>();
        private MaterialPropertyBlock block;
        private bool? leafAnimation;
        public void Configure(Transform actor, Renderer[] grassRenderers, Renderer[] leafRenderers)
        { interactor = actor;grass = grassRenderers;leaves = leafRenderers;leafAnimation = null; }
        private void LateUpdate()
        {
            block ??= new MaterialPropertyBlock();
            bool animated = !GameSettingsStore.ReduceMotion && Time.timeScale > 0f;
            foreach (var renderer in grass)
            {
                if (renderer == null) continue;
                block.Clear();block.SetVector("_InteractorPosition", interactor != null ? interactor.position : Vector3.one * 10000f);
                block.SetFloat("_Wind_Strength", animated ? .08f : 0f);renderer.SetPropertyBlock(block);
            }
            if (leafAnimation == animated) return;
            leafAnimation = animated;
            foreach (var renderer in leaves)
            {
                if (renderer == null) continue;
                block.Clear();block.SetFloat("_Wind_Strength", animated ? .035f : 0f);renderer.SetPropertyBlock(block);
            }
        }
        private void OnDisable()
        {
            leafAnimation = null;
            foreach (var renderer in grass) if (renderer != null) renderer.SetPropertyBlock(null);
            foreach (var renderer in leaves) if (renderer != null) renderer.SetPropertyBlock(null);
        }
    }
}
