using System.Collections;
using UnityEngine;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class StorySequenceAutoStarter : MonoBehaviour
    {
        [SerializeField] private string sequenceId;
        [SerializeField] private StoryFlowController storyFlow;
        [SerializeField, Min(0f)] private float initialDelay = 0.1f;
        [SerializeField, Min(0f)] private float retryDuration = 2f;

        public string SequenceId => sequenceId;
        private bool startupFinished;
        public bool IsStartupPending => isActiveAndEnabled && !startupFinished;

        public void Configure(
            string configuredSequenceId,
            StoryFlowController configuredStoryFlow,
            float configuredInitialDelay = 0.1f,
            float configuredRetryDuration = 2f)
        {
            sequenceId = NormalizeId(configuredSequenceId);
            storyFlow = configuredStoryFlow;
            initialDelay = Mathf.Max(0f, configuredInitialDelay);
            retryDuration = Mathf.Max(0f, configuredRetryDuration);
        }

        private IEnumerator Start()
        {
            try
            {
                while (!GameSaveSession.IsGameplayReady || LoadingScreen.BlocksScenePresentation) yield return null;
                if (initialDelay > 0f) yield return new WaitForSecondsRealtime(initialDelay);
                else yield return null;

                float deadline = Time.unscaledTime + retryDuration;
                do
                {
                    StoryFlowController flow = ResolveStoryFlow();
                    if (flow?.State?.IsSequenceCompleted(sequenceId) == true ||
                        flow?.State?.ActiveSequenceId == sequenceId) yield break;
                    if (flow != null && flow.TryBeginSequence(sequenceId)) yield break;
                    yield return null;
                }
                while (Time.unscaledTime <= deadline);

                Debug.LogWarning("Could not automatically start story sequence '" + sequenceId + "'.", this);
            }
            finally { startupFinished = true; }
        }

        private StoryFlowController ResolveStoryFlow()
        {
            if (storyFlow == null)
            {
                storyFlow = FindFirstObjectByType<StoryFlowController>(
                    FindObjectsInactive.Include);
            }
            return storyFlow;
        }

        private void OnValidate()
        {
            sequenceId = NormalizeId(sequenceId);
            initialDelay = Mathf.Max(0f, initialDelay);
            retryDuration = Mathf.Max(0f, retryDuration);
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }
}
