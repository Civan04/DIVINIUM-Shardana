using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.UI;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Settings;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatPresentationPlayer : MonoBehaviour
    {
        [Header("Scene-Driven References")]
        [SerializeField] private CanvasGroup combatCanvasGroup;
        [SerializeField] private CanvasGroup openingCurtain;
        [SerializeField] private CombatTransitionMask openingMask;
        [SerializeField] private RectTransform feedbackLayer;
        [SerializeField] private CombatFloatingTextView floatingTextTemplate;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float openingDuration = 0.65f;
        [SerializeField, Min(0f)] private float coveredHoldDuration = .22f;
        [SerializeField, Min(0.1f)] private float floatingTextDuration = 0.52f;
        [SerializeField, Min(0f)] private float floatingTextRise = 52f;
        [SerializeField, Min(.1f)] private float knockoutDuration = .65f;

        [Header("Motion")]
        [SerializeField, Range(1f, 1.15f)] private float actorFocusScale = 1.035f;
        [SerializeField, Range(0f, 4f)] private float impactRotation = 0.9f;
        [SerializeField, Range(0f, 5f)] private float dodgeRotation = 1.6f;
        [SerializeField, Min(0)] private float maximumApproachDistance = 3;
        [SerializeField, Min(0)] private float approachStopDistance = 1;
        [SerializeField, Range(0, 1)] private float uiApproachFraction = .7f;

        [Header("Palette")]
        [SerializeField] private Color actionColor =
            new Color32(243, 232, 206, 255);
        [SerializeField] private Color damageColor =
            new Color(0.85f, 0.28f, 0.25f, 1f);
        [SerializeField] private Color criticalColor =
            new Color32(199, 161, 91, 255);
        [SerializeField] private Color recoveryColor =
            new Color32(88, 117, 109, 255);
        [SerializeField] private Color energyColor =
            new Color32(70, 101, 166, 255);
        [SerializeField] private Color guardColor =
            new Color32(169, 120, 60, 255);
        [SerializeField] private Color neutralColor =
            new Color32(184, 170, 140, 255);

        [Header("Optional Combat Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip actionClip;
        [SerializeField] private AudioClip damageClip;
        [SerializeField] private AudioClip criticalClip;
        [SerializeField] private AudioClip recoveryClip;
        [SerializeField] private AudioClip guardClip;
        [SerializeField] private AudioClip dodgeClip;
        [SerializeField] private AudioClip knockoutClip;
        [SerializeField] private AudioClip failedClip;

        private readonly List<CombatFloatingTextView> floatingTexts =
            new List<CombatFloatingTextView>();
        private int presentedCueCount;
        private int spawnedFloatingTextCount;
        private CombatEncounterEntrance encounterEntrance;

        public bool HasCoreReferences =>
            combatCanvasGroup != null &&
            openingCurtain != null &&
            openingMask != null &&
            feedbackLayer != null &&
            floatingTextTemplate != null &&
            floatingTextTemplate.HasCoreReferences;

        public bool IsPresenting { get; private set; }
        public bool IsOpening { get; private set; }
        public bool IsClosing { get; private set; }
        public bool UsesPixelatedOpening => !GameSettingsStore.ReduceMotion && !GameSettingsStore.ReduceFlashes;
        public CombatTransitionMask OpeningMask => openingMask;
        public CanvasGroup CombatCanvasGroup => combatCanvasGroup;
        public int ActiveFloatingTextCount => floatingTexts.Count;
        public int PresentedCueCount => presentedCueCount;
        public int SpawnedFloatingTextCount => spawnedFloatingTextCount;
        public CombatEventKind LastPresentedKind { get; private set; }
        public float CombatCanvasAlpha =>
            combatCanvasGroup != null ? combatCanvasGroup.alpha : 0f;
        public float OpeningCurtainAlpha =>
            openingCurtain != null ? openingCurtain.alpha : 0f;
        public float PresentationSpeedMultiplier =>
            GameSettingsStore.CombatPresentationSpeedMultiplier;

        public float GetEffectiveDuration(float configuredDuration)
        {
            return Mathf.Max(0f, configuredDuration) /
                Mathf.Max(0.01f, PresentationSpeedMultiplier);
        }

        public void Configure(
            CanvasGroup configuredCanvasGroup,
            CanvasGroup configuredOpeningCurtain,
            RectTransform configuredFeedbackLayer,
            CombatFloatingTextView configuredFloatingTextTemplate,
            AudioSource configuredAudioSource = null)
        {
            combatCanvasGroup = configuredCanvasGroup;
            openingCurtain = configuredOpeningCurtain;
            openingMask = configuredOpeningCurtain != null ? configuredOpeningCurtain.GetComponent<CombatTransitionMask>() : null;
            feedbackLayer = configuredFeedbackLayer;
            floatingTextTemplate = configuredFloatingTextTemplate;
            audioSource = configuredAudioSource;
        }

        public void PrepareForEncounter(
            IReadOnlyList<CombatantCardView> cards,
            bool immediateOpening,
            Action coveredTransition = null,
            CombatEncounterEntrance entrance = null)
        {
            ResetImmediate(cards);
            encounterEntrance=entrance;
            openingMask?.SetStyle(entrance!=null?entrance.Style:EncounterEntranceStyle.Default);
            presentedCueCount = 0;
            spawnedFloatingTextCount = 0;
            gameObject.SetActive(true);

            bool immediate = immediateOpening;
            combatCanvasGroup.interactable = immediate;
            combatCanvasGroup.blocksRaycasts = immediate;
            combatCanvasGroup.alpha = immediate ? 1f : 0f;
            IsOpening = !immediate;
            IsClosing = false;
            openingCurtain.gameObject.SetActive(!immediate);
            openingCurtain.ignoreParentGroups = !immediate;
            openingCurtain.blocksRaycasts = !immediate;
            openingCurtain.alpha = 0f;
            if (!immediate)
            {
                StartCoroutine(AnimateOpening(coveredTransition));
            }
            else {encounterEntrance?.Restore();encounterEntrance=null;coveredTransition?.Invoke();}
        }

        public IEnumerator PlayClosing(Action coveredTransition = null)
        {
            if (openingDuration <= 0f)
            {
                coveredTransition?.Invoke();
                yield break;
            }

            StopAllCoroutines();
            encounterEntrance?.Restore();encounterEntrance=null;
            IsOpening = false;
            IsPresenting = false;
            IsClosing = true;
            combatCanvasGroup.interactable = false;
            combatCanvasGroup.blocksRaycasts = false;
            combatCanvasGroup.alpha = 1f;
            openingCurtain.ignoreParentGroups = true;
            openingCurtain.blocksRaycasts = true;
            openingCurtain.gameObject.SetActive(true);
            openingCurtain.alpha = 0f;

            yield return AnimateCurtain(0f, 1f);
            coveredTransition?.Invoke();
            combatCanvasGroup.alpha = 0f;
            yield return AnimateCurtain(1f, 0f);

            openingCurtain.ignoreParentGroups = false;
            openingCurtain.blocksRaycasts = false;
            openingCurtain.gameObject.SetActive(false);
            IsClosing = false;
        }

        public IEnumerator PlayAction(
            CombatActionSelection action,
            IReadOnlyList<CombatEvent> events,
            IReadOnlyList<CombatantCardView> cards,
            string actionLabel,
            Func<CombatEvent, string> feedbackTextResolver,
            float duration)
        {
            IsPresenting = true;
            Canvas.ForceUpdateCanvases();
            CombatantCardView actor = FindCard(
                cards,
                action?.ActorRuntimeId);
            float safeDuration = GetEffectiveDuration(duration);
            Vector3 approach = CalculateApproach(actor, events, cards);
            bool moves = !ReduceMotionEnabled && safeDuration > .02f && approach.sqrMagnitude > .0001f;
            float travelTime = moves ? safeDuration * .22f : 0;
            int eventCount = CountPresentableEvents(events);
            int stepCount = Mathf.Max(1, eventCount + 1);
            float stepDuration = (safeDuration - 2 * travelTime) / stepCount;

            try
            {
                if (moves) yield return MoveAttacker(actor.StageActor, approach, travelTime, false);
                if (actor != null)
                {
                    actor.SetPresentationFocus(true, actor.SideColor, actorFocusScale);
                    SpawnFloatingText(actor, actionLabel, actionColor);
                    PlayClip(actionClip);
                    LastPresentedKind = CombatEventKind.Action;
                    presentedCueCount++;
                    yield return AnimateCue(actor, CombatEventKind.Action, actionColor, false, stepDuration);
                }
                yield return PresentEvents(events, cards, actor, feedbackTextResolver, stepDuration);
                if (moves) yield return MoveAttacker(actor.StageActor, approach, travelTime, true);
            }
            finally
            {
                if (actor != null) { actor.ResetApproach(); actor.SetPresentationFocus(false, actor.SideColor, actorFocusScale); }
                IsPresenting = false;
            }
        }

        private Vector3 CalculateApproach(CombatantCardView actor, IReadOnlyList<CombatEvent> events, IReadOnlyList<CombatantCardView> cards)
        {
            if (actor?.StageActor == null || events == null) return Vector3.zero;
            var targets = events.Where(value => value.ActorRuntimeId == actor.RuntimeId &&
                (value.Kind == CombatEventKind.Damage || value.Kind == CombatEventKind.Miss || value.Kind == CombatEventKind.Dodge || value.Kind == CombatEventKind.Barrier))
                .Select(value => FindCard(cards, value.TargetRuntimeId))
                .Where(value => value != null && value.Side != actor.Side && value.StageActor != null).Distinct().ToArray();
            if (targets.Length == 0) return Vector3.zero;
            Vector3 destination = targets.Aggregate(Vector3.zero, (sum, value) => sum + value.StageActor.MotionPosition) / targets.Length;
            Vector3 delta = destination - actor.StageActor.MotionPosition;
            if (actor.StageActor.IsWorldFighter)
            {
                delta.y = 0;
                return delta.normalized * Mathf.Min(maximumApproachDistance, Mathf.Max(0, delta.magnitude - approachStopDistance));
            }
            return actor.StageActor.ToMotionVector(delta) * uiApproachFraction;
        }

        private static IEnumerator MoveAttacker(CombatStageActorView actor, Vector3 offset, float duration, bool returning)
        {
            float elapsed = 0;
            while (elapsed < duration)
            {
                float value = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / duration));
                actor.SetApproachOffset(offset * (returning ? 1 - value : value));
                elapsed += Time.unscaledDeltaTime; yield return null;
            }
            actor.SetApproachOffset(returning ? Vector3.zero : offset);
        }

        public IEnumerator PlayEvents(
            IReadOnlyList<CombatEvent> events,
            IReadOnlyList<CombatantCardView> cards,
            Func<CombatEvent, string> feedbackTextResolver,
            float duration)
        {
            IsPresenting = true;
            Canvas.ForceUpdateCanvases();
            int count = CountPresentableEvents(events);
            float stepDuration = count > 0
                ? GetEffectiveDuration(duration) / count
                : 0f;
            yield return PresentEvents(
                events,
                cards,
                null,
                feedbackTextResolver,
                stepDuration);
            IsPresenting = false;
        }

        public void ResetImmediate(IReadOnlyList<CombatantCardView> cards)
        {
            if (cards != null) foreach (var card in cards) card?.ResetApproach();
            StopAllCoroutines();
            encounterEntrance?.Restore();encounterEntrance=null;
            openingMask?.SetStyle(EncounterEntranceStyle.Default);
            IsPresenting = false;
            IsOpening = false;
            IsClosing = false;
            if (combatCanvasGroup != null)
            {
                combatCanvasGroup.alpha = 1f;
                combatCanvasGroup.interactable = true;
                combatCanvasGroup.blocksRaycasts = true;
            }
            if (openingCurtain != null)
            {
                openingMask?.SetCoverage(0);
                openingCurtain.alpha = 0f;
                openingCurtain.ignoreParentGroups = false;
                openingCurtain.blocksRaycasts = false;
                openingCurtain.gameObject.SetActive(false);
            }

            for (int i = floatingTexts.Count - 1; i >= 0; i--)
            {
                if (floatingTexts[i] != null)
                {
                    Destroy(floatingTexts[i].gameObject);
                }
            }
            floatingTexts.Clear();

            if (cards == null)
            {
                return;
            }
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i]?.StageActor?.SetKnockoutProgress(1);
                cards[i]?.ResetPresentationState();
            }
        }

        private IEnumerator PresentEvents(
            IReadOnlyList<CombatEvent> events,
            IReadOnlyList<CombatantCardView> cards,
            CombatantCardView fallbackActor,
            Func<CombatEvent, string> feedbackTextResolver,
            float stepDuration)
        {
            if (events == null)
            {
                yield break;
            }

            for (int i = 0; i < events.Count; i++)
            {
                CombatEvent combatEvent = events[i];
                if (combatEvent == null ||
                    combatEvent.Kind == CombatEventKind.Action)
                {
                    continue;
                }

                CombatantCardView card = FindCard(
                    cards,
                    combatEvent.TargetRuntimeId);
                if (card == null)
                {
                    card = FindCard(cards, combatEvent.ActorRuntimeId);
                }
                if (card == null)
                {
                    card = fallbackActor;
                }
                string feedbackText =
                    feedbackTextResolver?.Invoke(combatEvent);
                Color cueColor = ResolveCueColor(combatEvent);

                if (card != null &&
                    !string.IsNullOrWhiteSpace(feedbackText))
                {
                    SpawnFloatingText(card, feedbackText, cueColor);
                }
                else if (!string.IsNullOrWhiteSpace(feedbackText))
                {
                    SpawnCenteredText(feedbackText, cueColor);
                }

                PlayEventClip(combatEvent);
                LastPresentedKind = combatEvent.Kind;
                presentedCueCount++;
                if (IsOutcomeEvent(combatEvent.Kind))
                {
                    yield return AnimateOutcome(
                        cards,
                        combatEvent.Kind,
                        cueColor,
                        stepDuration);
                }
                else
                {
                    yield return AnimateCue(
                        card,
                        combatEvent.Kind,
                        cueColor,
                        combatEvent.Critical,
                        stepDuration);
                }
            }
        }

        private IEnumerator AnimateOpening(Action coveredTransition)
        {
            if(encounterEntrance!=null)yield return encounterEntrance.Play();
            yield return AnimateCurtain(0f, 1f, UsesPixelatedOpening);
            yield return null;
            encounterEntrance?.Restore();encounterEntrance=null;
            coveredTransition?.Invoke();
            float coveredUntil = Time.unscaledTime + coveredHoldDuration;
            while (Time.unscaledTime < coveredUntil) yield return null;
            combatCanvasGroup.alpha = 1f;
            yield return AnimateCurtain(1f, 0f);

            openingCurtain.ignoreParentGroups = false;
            openingCurtain.blocksRaycasts = false;
            openingCurtain.gameObject.SetActive(false);
            combatCanvasGroup.interactable = true;
            combatCanvasGroup.blocksRaycasts = true;
            IsOpening = false;
        }

        private void OnDisable()
        {
            encounterEntrance?.Restore();encounterEntrance=null;
        }

        private IEnumerator AnimateCurtain(float from, float to, bool pixelated = false)
        {
            // Scene handoffs keep their own pace, independently of action playback speed.
            float duration = Mathf.Max(0, openingDuration);
            float elapsed = 0f;
            openingMask.SetCoverage(pixelated ? from : 1f);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = duration > 0f
                    ? Mathf.Clamp01(elapsed / duration)
                    : 1f;
                float eased =
                    progress * progress * (3f - 2f * progress);
                float value = Mathf.Lerp(from, to, eased);
                openingMask.SetCoverage(pixelated ? value : 1f);
                openingCurtain.alpha = pixelated ? 1f : value;
                yield return null;
            }
            openingMask.SetCoverage(pixelated ? to : 1f);
            openingCurtain.alpha = pixelated ? 1f : to;
        }

        private IEnumerator AnimateCue(
            CombatantCardView card,
            CombatEventKind kind,
            Color color,
            bool critical,
            float duration)
        {
            if (card == null)
            {
                if (duration > 0f)
                {
                    yield return new WaitForSecondsRealtime(duration);
                }
                yield break;
            }

            if (kind == CombatEventKind.Knockout && card.StageActor != null)
            {
                var fighter = card.StageActor;
                if (!fighter.BeginKnockout()) yield break;
                float knockoutTime = ReduceMotionEnabled ? 0 : GetEffectiveDuration(knockoutDuration);
                float elapsedKnockout = 0;
                try
                {
                    while (elapsedKnockout < knockoutTime)
                    {
                        fighter.SetKnockoutProgress(Mathf.SmoothStep(0, 1, elapsedKnockout / knockoutTime));
                        elapsedKnockout += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
                finally
                {
                    fighter.SetKnockoutProgress(1);
                    card.ResetPresentationState();
                }
                yield break;
            }

            if (duration <= 0.02f || ReduceMotionEnabled)
            {
                card.ApplyPresentationFrame(
                    color,
                    AdjustFlashAlpha(0.34f),
                    1f,
                    0f,
                    card.RestingAlpha);
                yield return null;
                card.ResetPresentationState();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float wave = Mathf.Sin(progress * Mathf.PI);
                float scale = 1f;
                float rotation = 0f;
                float overlayAlpha = 0.2f * wave;
                float canvasAlpha = card.RestingAlpha;

                switch (kind)
                {
                    case CombatEventKind.Damage:
                        scale = 1f - (critical ? 0.045f : 0.025f) * wave;
                        rotation =
                            Mathf.Sin(progress * Mathf.PI * 4f) *
                            impactRotation *
                            (critical ? 1.65f : 1f) *
                            wave;
                        overlayAlpha =
                            (critical ? 0.4f : 0.3f) * wave;
                        break;
                    case CombatEventKind.Healing:
                    case CombatEventKind.Energy:
                    case CombatEventKind.Modifier:
                    case CombatEventKind.Item:
                    case CombatEventKind.StatusApplied:
                    case CombatEventKind.StatusRemoved:
                    case CombatEventKind.Barrier:
                        scale = 1f + 0.035f * wave;
                        overlayAlpha = 0.22f * wave;
                        break;
                    case CombatEventKind.Miss:
                    case CombatEventKind.Dodge:
                        scale = 1f + 0.018f * wave;
                        rotation =
                            Mathf.Sin(progress * Mathf.PI * 2f) *
                            dodgeRotation;
                        overlayAlpha = 0.16f * wave;
                        break;
                    case CombatEventKind.Guard:
                        scale = 1f + 0.025f * wave;
                        overlayAlpha = 0.14f * wave;
                        break;
                    case CombatEventKind.Knockout:
                        scale = Mathf.Lerp(1f, 0.96f, progress);
                        canvasAlpha = Mathf.Lerp(
                            1f,
                            card.RestingAlpha,
                            progress);
                        overlayAlpha = 0.3f * wave;
                        break;
                    case CombatEventKind.Failed:
                    case CombatEventKind.StatusResisted:
                        rotation =
                            Mathf.Sin(progress * Mathf.PI * 4f) *
                            impactRotation *
                            wave;
                        overlayAlpha = 0.26f * wave;
                        break;
                    case CombatEventKind.Action:
                        scale = 1f + 0.022f * wave;
                        overlayAlpha = 0.16f * wave;
                        break;
                }

                card.ApplyPresentationFrame(
                    color,
                    AdjustFlashAlpha(overlayAlpha),
                    scale,
                    rotation,
                    canvasAlpha);
                yield return null;
            }
            card.ResetPresentationState();
        }

        private IEnumerator AnimateOutcome(
            IReadOnlyList<CombatantCardView> cards,
            CombatEventKind kind,
            Color color,
            float duration)
        {
            if (cards == null || cards.Count == 0)
            {
                if (duration > 0f)
                {
                    yield return new WaitForSecondsRealtime(duration);
                }
                yield break;
            }

            CombatSide highlightedSide =
                kind == CombatEventKind.Defeat
                    ? CombatSide.Enemy
                    : CombatSide.Party;
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null &&
                    cards[i].Side == highlightedSide)
                {
                    cards[i].SetPresentationFocus(
                        true,
                        color,
                        actorFocusScale);
                }
            }

            if (duration > 0f)
            {
                yield return new WaitForSecondsRealtime(duration);
            }
            else
            {
                yield return null;
            }

            for (int i = 0; i < cards.Count; i++)
            {
                cards[i]?.SetPresentationFocus(
                    false,
                    color,
                    actorFocusScale);
            }
        }

        private void SpawnFloatingText(
            CombatantCardView card,
            string value,
            Color color)
        {
            if (card == null || string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            Vector2 localPosition = WorldToFeedbackPosition(
                card.FeedbackWorldPosition, card.FeedbackCamera);
            SpawnText(value, color, localPosition);
        }

        private void SpawnCenteredText(string value, Color color)
        {
            SpawnText(value, color, Vector2.zero);
        }

        private void SpawnText(
            string value,
            Color color,
            Vector2 localPosition)
        {
            if (!HasCoreReferences || string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            CombatFloatingTextView floating = Instantiate(
                floatingTextTemplate,
                feedbackLayer);
            floating.name = "Combat Feedback " + spawnedFloatingTextCount;
            floating.Prepare(value, color, localPosition);
            floatingTexts.Add(floating);
            spawnedFloatingTextCount++;
            StartCoroutine(AnimateFloatingText(floating, localPosition));
        }

        private IEnumerator AnimateFloatingText(
            CombatFloatingTextView floating,
            Vector2 origin)
        {
            float duration = GetEffectiveDuration(
                Mathf.Max(0.1f, floatingTextDuration));
            bool reduceMotion = ReduceMotionEnabled;
            float elapsed = 0f;
            while (floating != null && elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float fadeIn = Mathf.Clamp01(progress / 0.08f);
                float fadeOut = 1f - Mathf.Clamp01(
                    (progress - 0.58f) / 0.42f);
                float alpha = Mathf.Min(fadeIn, fadeOut);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                Vector2 position = reduceMotion
                    ? origin
                    : origin + Vector2.up * floatingTextRise * eased;
                float scale = reduceMotion
                    ? 1f
                    : Mathf.Lerp(0.84f, 1.06f, fadeIn);
                floating.ApplyFrame(position, alpha, scale);
                yield return null;
            }

            if (floating != null)
            {
                floatingTexts.Remove(floating);
                Destroy(floating.gameObject);
            }
        }

        private Vector2 WorldToFeedbackPosition(Vector3 worldPosition, Camera sourceCamera = null)
        {
            Canvas canvas = feedbackLayer.GetComponentInParent<Canvas>();
            Camera camera = canvas != null &&
                canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? canvas.worldCamera
                    : null;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(
                sourceCamera != null ? sourceCamera : camera,
                worldPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                feedbackLayer,
                screen,
                camera,
                out Vector2 local);
            return local;
        }

        private Color ResolveCueColor(CombatEvent combatEvent)
        {
            switch (combatEvent.Kind)
            {
                case CombatEventKind.Damage:
                    return combatEvent.Critical
                        ? criticalColor
                        : damageColor;
                case CombatEventKind.Healing:
                    return recoveryColor;
                case CombatEventKind.Energy:
                    return energyColor;
                case CombatEventKind.Guard:
                    return guardColor;
                case CombatEventKind.Dodge:
                    return energyColor;
                case CombatEventKind.Knockout:
                case CombatEventKind.Failed:
                case CombatEventKind.Defeat:
                case CombatEventKind.StatusResisted:
                    return damageColor;
                case CombatEventKind.Victory:
                    return guardColor;
                case CombatEventKind.Escaped:
                case CombatEventKind.Modifier:
                case CombatEventKind.Item:
                case CombatEventKind.StatusApplied:
                case CombatEventKind.StatusRemoved:
                case CombatEventKind.Barrier:
                    return actionColor;
                default:
                    return neutralColor;
            }
        }

        private void PlayEventClip(CombatEvent combatEvent)
        {
            switch (combatEvent.Kind)
            {
                case CombatEventKind.Damage:
                    PlayClip(combatEvent.Critical
                        ? criticalClip
                        : damageClip);
                    ControllerVibration.Pulse(
                        combatEvent.Critical ? 0.72f : 0.42f,
                        combatEvent.Critical ? 0.95f : 0.62f,
                        combatEvent.Critical ? 0.18f : 0.11f);
                    ZoneCameraController.RequestMainCameraShake(
                        combatEvent.Critical ? 0.16f : 0.08f,
                        combatEvent.Critical ? 0.18f : 0.11f,
                        combatEvent.Critical ? 34f : 28f);
                    break;
                case CombatEventKind.Healing:
                case CombatEventKind.Energy:
                    PlayClip(recoveryClip);
                    break;
                case CombatEventKind.Guard:
                    PlayClip(guardClip);
                    ControllerVibration.Pulse(0.24f, 0.12f, 0.08f);
                    break;
                case CombatEventKind.Dodge:
                case CombatEventKind.Miss:
                    PlayClip(dodgeClip);
                    break;
                case CombatEventKind.Knockout:
                    PlayClip(knockoutClip);
                    ControllerVibration.Pulse(0.85f, 1f, 0.24f);
                    ZoneCameraController.RequestMainCameraShake(
                        0.2f,
                        0.24f,
                        32f);
                    break;
                case CombatEventKind.Failed:
                case CombatEventKind.Defeat:
                    PlayClip(failedClip);
                    break;
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private static int CountPresentableEvents(
            IReadOnlyList<CombatEvent> events)
        {
            if (events == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] != null &&
                    events[i].Kind != CombatEventKind.Action)
                {
                    count++;
                }
            }
            return count;
        }

        private static CombatantCardView FindCard(
            IReadOnlyList<CombatantCardView> cards,
            string runtimeId)
        {
            if (cards == null || string.IsNullOrWhiteSpace(runtimeId))
            {
                return null;
            }
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null &&
                    string.Equals(
                        cards[i].RuntimeId,
                        runtimeId,
                        StringComparison.Ordinal))
                {
                    return cards[i];
                }
            }
            return null;
        }

        private static bool IsOutcomeEvent(CombatEventKind kind)
        {
            return kind == CombatEventKind.Victory ||
                kind == CombatEventKind.Defeat ||
                kind == CombatEventKind.Escaped;
        }

        private static bool ReduceMotionEnabled =>
            GameSettingsStore.ReduceMotion;

        private static float AdjustFlashAlpha(float alpha)
        {
            return GameSettingsStore.ReduceFlashes
                ? alpha * 0.25f
                : alpha;
        }
    }
}
