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
        private readonly HashSet<CanvasGroup> pendingShows =
            new HashSet<CanvasGroup>();

        public bool IsTransitioning =>
            transitions.Count > 0 || pendingShows.Count > 0;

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

            float duration = Mathf.Max(0f, transitionDuration());
            bool animate = Application.isPlaying &&
                coroutineHost != null &&
                coroutineHost.isActiveAndEnabled &&
                transitionsEnabled() &&
                !reduceMotion() &&
                duration > 0f;
            if (!animate)
            {
                pendingShows.Remove(group);
                StopTransition(group);
                SetVisibleImmediate(group, visible);
                StartPendingShowsIfReady();
                return;
            }

            if (visible)
            {
                if (IsFullyVisible(group))
                {
                    pendingShows.Remove(group);
                    return;
                }

                if (transitions.TryGetValue(
                    group,
                    out TransitionState currentTransition))
                {
                    if (currentTransition.targetVisible)
                    {
                        return;
                    }

                    // Finish the current fade-out before showing the same panel
                    // again. This keeps rapid back input sequential as well.
                    pendingShows.Add(group);
                    return;
                }

                if (HasActiveFadeOut())
                {
                    pendingShows.Add(group);
                    if (group.gameObject.activeSelf)
                    {
                        SetVisibleImmediate(group, false);
                    }
                    return;
                }

                StartTransition(group, true, duration);
                return;
            }

            pendingShows.Remove(group);
            if (transitions.TryGetValue(
                group,
                out TransitionState activeTransition))
            {
                if (!activeTransition.targetVisible)
                {
                    return;
                }

                StopTransition(group);
            }

            if (
                (!group.gameObject.activeSelf ||
                !group.gameObject.activeInHierarchy ||
                group.alpha <= 0.001f))
            {
                SetVisibleImmediate(group, false);
                StartPendingShowsIfReady();
                return;
            }

            StartTransition(group, false, duration);
        }

        private void StartTransition(
            CanvasGroup group,
            bool visible,
            float duration)
        {
            if (visible)
            {
                bool wasActive = group.gameObject.activeSelf;
                group.gameObject.SetActive(true);
                if (!wasActive)
                {
                    group.alpha = 0f;
                }
            }

            group.interactable = false;
            group.blocksRaycasts = false;

            var state = new TransitionState { targetVisible = visible };
            state.routine = coroutineHost.StartCoroutine(
                FadeRoutine(group, state, duration));
            transitions[group] = state;
        }

        public void Dispose()
        {
            if (transitions.Count == 0 && pendingShows.Count == 0)
            {
                return;
            }

            var activeTransitions = new List<KeyValuePair<CanvasGroup,
                TransitionState>>(transitions);
            var finalVisibility = new Dictionary<CanvasGroup, bool>();
            for (int i = 0; i < activeTransitions.Count; i++)
            {
                CanvasGroup group = activeTransitions[i].Key;
                finalVisibility[group] =
                    activeTransitions[i].Value.targetVisible ||
                    pendingShows.Contains(group);
            }
            foreach (CanvasGroup pendingGroup in pendingShows)
            {
                if (pendingGroup != null)
                {
                    finalVisibility[pendingGroup] = true;
                }
            }

            transitions.Clear();
            pendingShows.Clear();
            for (int i = 0; i < activeTransitions.Count; i++)
            {
                TransitionState state = activeTransitions[i].Value;
                if (state.routine != null && coroutineHost != null)
                {
                    coroutineHost.StopCoroutine(state.routine);
                }

            }

            foreach (KeyValuePair<CanvasGroup, bool> finalState in
                finalVisibility)
            {
                if (finalState.Key != null)
                {
                    SetVisibleImmediate(finalState.Key, finalState.Value);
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

            if (group != null &&
                transitions.TryGetValue(group, out TransitionState current) &&
                ReferenceEquals(current, state))
            {
                transitions.Remove(group);
            }

            if (group != null)
            {
                SetVisibleImmediate(group, state.targetVisible);
            }

            if (!state.targetVisible)
            {
                StartPendingShowsIfReady();
            }
        }

        private bool HasActiveFadeOut()
        {
            foreach (TransitionState state in transitions.Values)
            {
                if (!state.targetVisible)
                {
                    return true;
                }
            }

            return false;
        }

        private void StartPendingShowsIfReady()
        {
            if (pendingShows.Count == 0 || HasActiveFadeOut())
            {
                return;
            }

            var groupsToShow = new List<CanvasGroup>(pendingShows);
            pendingShows.Clear();
            for (int i = 0; i < groupsToShow.Count; i++)
            {
                CanvasGroup group = groupsToShow[i];
                if (group != null)
                {
                    SetVisible(group, true);
                }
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
