using System;
using System.Collections;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class RestTransition : MonoBehaviour
    {
        private GameObject curtain;
        private CanvasGroup opacity;
        private GameSaveSession session;
        private Coroutine routine;
        public bool IsPlaying => routine != null;
        public float Opacity => opacity != null ? opacity.alpha : 0f;

        public static bool TryBegin(MonoBehaviour owner, Func<string> recovery)
        {
            if (!Application.isPlaying || owner == null || !owner.isActiveAndEnabled || !PlayerInputReader.CanReadGameplayInput) return false;
            var transition = owner.GetComponent<RestTransition>() ?? owner.gameObject.AddComponent<RestTransition>();
            if (transition.IsPlaying) return false;
            transition.routine = transition.StartCoroutine(transition.Play(recovery));
            return true;
        }

        private IEnumerator Play(Func<string> recovery)
        {
            session = FindFirstObjectByType<GameSaveSession>();
            curtain = new GameObject("Riposo - dissolvenza", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
            curtain.transform.SetParent(transform, false);
            var canvas = curtain.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 500;
            opacity = curtain.GetComponent<CanvasGroup>(); opacity.alpha = 0;
            var image = new GameObject("Nero", typeof(RectTransform), typeof(Image)); image.transform.SetParent(curtain.transform, false);
            var rect = (RectTransform)image.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            image.GetComponent<Image>().color = Color.black;
            Lock();
            string message = string.Empty;
            try
            {
                yield return Fade(1);
                // Release only for the atomic recovery, without yielding or exposing gameplay.
                Unlock();
                try { message = recovery(); }
                finally { Lock(); }
                yield return new WaitForSecondsRealtime(.3f);
                yield return Fade(0);
            }
            finally { Cleanup(); }
            FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(message, 6);
        }

        private IEnumerator Fade(float target)
        {
            float start = opacity.alpha;
            float duration = GameSettingsStore.ReduceMotion ? .12f : .3f;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            { opacity.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, time / duration)); yield return null; }
            opacity.alpha = target;
        }
        private void Lock() { session?.SuspendSaving(this); GameplayTimeCoordinator.Pause(this); }
        private void Unlock() { session?.ResumeSaving(this); GameplayTimeCoordinator.Resume(this); }
        private void Cleanup()
        {
            Unlock(); routine = null;
            if (curtain != null) { curtain.SetActive(false); Destroy(curtain); }
            curtain = null; opacity = null;
        }
        private void OnDisable()
        {
            if (routine != null) StopCoroutine(routine);
            Cleanup();
        }
    }
}
