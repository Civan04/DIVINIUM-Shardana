using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class ShelterLampController : MonoBehaviour
    {
        [SerializeField] private Light[] lamps;
        private StoryFlowStateSaveComponent state;
        public void Configure(Light[] sources) => lamps = sources;
        private void LateUpdate()
        {
            state ??= FindFirstObjectByType<StoryFlowStateSaveComponent>();
            bool lit = state != null && state.IsSequenceCompleted("gf01_sa_domu_habitable") ||
                FindFirstObjectByType<WorldPreparationInteractable>()?.IsPreparedVisually == true;
            foreach (var lamp in lamps) if (lamp != null) lamp.enabled = lit;
        }
    }
}
