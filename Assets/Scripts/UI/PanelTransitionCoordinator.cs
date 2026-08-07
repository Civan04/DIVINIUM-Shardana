using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    public sealed class PanelTransitionCoordinator : IDisposable
    {
        private sealed class TransitionState
        {
            public Coroutine routine;
            public bool targetVisible;
        }

        private readonly MonoBehaviour coroutineHost;
        private readonly Func<bool> transitionsEnabled;
        private readonly Func<float> transitionDuration;
        private readonly Func<bool> reduceMotion;
        private readonly Dictionary<CanvasGroup, TransitionState> transitions =
            new Dictionary<CanvasGroup, TransitionState>();

        public PanelTransitionCoordinator(
            MonoBehaviour coroutineHost,
            Func<bool> transitionsEnabled,
            Func<float> transitionDuration,
            Func<bool> reduceMotion)
        {
            this.coroutineHost = coroutineHost != null
                ? coroutineHost
                : throw new ArgumentNullException(nameof(coroutineHost));
            this.transitionsEnabled = transitionsEnabled ??
                throw new ArgumentNullException(nameof(transitionsEnabled));
            this.transitionDuration = transitionDuration ??
                throw new ArgumentNullException(nameof(transitionDuration));
            this.reduceMotion = reduceMotion ??
                throw new ArgumentNullException(nameof(reduceMotion));
        }

        public void SetVisible(CanvasGroup group, bool visible)
        {
            if (group == null)
            {
                return;
            }

            StopTransition(group);

            float duration = Mathf.Max(0f, transitionDuration());
            bool animate = Application.isPlaying &&
                coroutineHost != null &&
                coroutineHost.isActiveAndEnabled &&
                transitionsEnabled() &&
                !reduceMotion() &&
                duration > 0f;
            if (!animate)
            {
                SetVisibleImmediate(group, visible);
                return;
            }

            if (visible && IsFullyVisible(group))
            {
                return;
            }

            if (!visible &&
                (!group.gameObject.activeSelf ||
                !group.gameObject.activeInHierarchy ||
                group.alpha <= 0.001f))
            {
                SetVisibleImmediate(group, false);
                return;
            }

            if (visible)
            {
                bool wasActive = group.gameObject.activeSelf;
                group.gameObject.SetActive(true);
                if (!wasActive)
                {
                    group.alpha = 0f;
                }
            }

            // Panels never accept input while they overlap during a cross-fade.
            group.interactable = false;
            group.blocksRaycasts = false;

            var state = new TransitionState { targetVisible = visible };
            state.routine = coroutineHost.StartCoroutine(
                FadeRoutine(group, state, duration));
            transitions[group] = state;
        }

        public void Dispose()
        {
            if (transitions.Count == 0)
            {
                return;
            }

            var activeTransitions = new List<KeyValuePair<CanvasGroup,
                TransitionState>>(transitions);
            transitions.Clear();
            for (int i = 0; i < activeTransitions.Count; i++)
            {
                TransitionState state = activeTransitions[i].Value;
                if (state.routine != null && coroutineHost != null)
                {
                    coroutineHost.StopCoroutine(state.routine);
                }

                CanvasGroup group = activeTransitions[i].Key;
                if (group != null)
                {
                    SetVisibleImmediate(group, state.targetVisible);
                }
            }
        }

        public static void SetVisibleImmediate(
            CanvasGroup group,
            bool visible)
        {
            if (group == null)
            {
                return;
            }

            if (visible)
            {
                group.gameObject.SetActive(true);
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;
                return;
            }

            group.interactable = false;
            group.blocksRaycasts = false;
            group.gameObject.SetActive(false);

            // Hidden panels are inactive, not active objects masked by alpha.
            // Keeping alpha normalized also makes the Inspector state truthful.
            group.alpha = 1f;
        }

        private IEnumerator FadeRoutine(
            CanvasGroup group,
            TransitionState state,
            float duration)
        {
            float startAlpha = group.alpha;
            float targetAlpha = state.targetVisible ? 1f : 0f;
            float elapsed = 0f;
            float maximumFrameStep = duration * 0.25f;

            while (group != null && elapsed < duration)
            {
                elapsed += Mathf.Min(
                    Time.unscaledDeltaTime,
                    maximumFrameStep);
                float progress = Mathf.Clamp01(elapsed / duration);
                progress = progress * progress * (3f - 2f * progress);
                group.alpha = Mathf.Lerp(startAlpha, targetAlpha, progress);
                if (elapsed < duration)
                {
                    yield return null;
                }
            }

            if (group != null)
            {
                SetVisibleImmediate(group, state.targetVisible);
            }

            if (group != null &&
                transitions.TryGetValue(group, out TransitionState current) &&
                ReferenceEquals(current, state))
            {
                transitions.Remove(group);
            }
        }

        private void StopTransition(CanvasGroup group)
        {
            if (!transitions.TryGetValue(group, out TransitionState state))
            {
                return;
            }

            if (state.routine != null && coroutineHost != null)
            {
                coroutineHost.StopCoroutine(state.routine);
            }

            transitions.Remove(group);
        }

        private static bool IsFullyVisible(CanvasGroup group)
        {
            return group.gameObject.activeSelf &&
                Mathf.Approximately(group.alpha, 1f) &&
                group.interactable &&
                group.blocksRaycasts;
        }
    }
}
