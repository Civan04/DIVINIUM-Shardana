using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DefaultExecutionOrder(-30)]
    public sealed class ChapterOneLegacyExteriorTransfer : MonoBehaviour
    {
        private float retryAt;
        private void Update()
        {
            if (!GameSaveSession.IsGameplayReady || LoadingScreen.IsLoading || Time.unscaledTime < retryAt) return;
            var progress = FindFirstObjectByType<GameProgressSaveComponent>();
            if (progress?.HasFlag(GameProgressFlags.VeinsCleared) != true) return;
            retryAt = Time.unscaledTime + 1;
            StorySceneTransitionService.TryTravel("Chapter01_Territory",
                progress.HasFlag(GameProgressFlags.LogoShown) ? "mari_ermi_arrival" : "veins_exterior",
                FindFirstObjectByType<GameSaveSession>(), true, LoadingTransitionStyle.Standard);
        }
    }
}
