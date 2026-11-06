using System;
using System.Collections;
using DiviniumShardana.Settings;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    public enum CombatPanelPage { Hidden, Commands, List, Inspection, Targets, Actions, Techniques }

    [DisallowMultipleComponent]
    public sealed class CombatPanelDeck : MonoBehaviour
    {
        public RectTransform commands;
        public RectTransform inspection;
        public RectTransform targets;
        public RectTransform information;
        public GameObject inputShield;
        [Min(0)] public float slideDuration = .16f;
        [Range(.5f, .9f)] public float listHeight = .72f;
        public CombatInspectionView inspectionView;
        public UnityEngine.UI.Text targetText;
        public UnityEngine.UI.Button targetBack;
        public UnityEngine.UI.Text targetConfirmLabel;
        public bool IsTransitioning { get; private set; }
        public CombatPanelPage Page { get; private set; }
        private Coroutine transition;
        private RectTransform active;
        private Vector2 restingPosition;
        private Vector2 informationRest;
        public bool HasCoreReferences => information != null && commands != null && inspection != null && targets != null && inputShield != null &&
            inspectionView != null && inspectionView.HasCoreReferences && targetText != null && targetBack != null;

        public void Switch(CombatPanelPage page, Action populate, Action shown = null)
        {
            if (IsTransitioning) return;
            if (slideDuration <= 0 || GameSettingsStore.ReduceMotion || !isActiveAndEnabled)
            {
                HideImmediate(); Page = page; active = Panel(page);
                if (active != null) { restingPosition = active.anchoredPosition; active.gameObject.SetActive(true); }
                information.gameObject.SetActive(UsesInformation(page));
                informationRest = information.anchoredPosition;
                populate?.Invoke(); shown?.Invoke(); return;
            }
            IsTransitioning = true; inputShield.SetActive(true);
            transition = StartCoroutine(Change(page, populate, shown));
        }

        private IEnumerator Change(CombatPanelPage page, Action populate, Action shown)
        {
            try
            {
                if (active != null && active.gameObject.activeSelf)
                {
                    yield return Slide(active, restingPosition, true);
                    active.gameObject.SetActive(false); active.anchoredPosition = restingPosition;
                    information.gameObject.SetActive(false); information.anchoredPosition = informationRest;
                }
                Page = page; active = Panel(page);
                if (active != null) { restingPosition = active.anchoredPosition; active.gameObject.SetActive(true); }
                information.gameObject.SetActive(UsesInformation(page)); informationRest = information.anchoredPosition;
                populate?.Invoke();
                if (active != null) yield return Slide(active, active.anchoredPosition, false);
            }
            finally { IsTransitioning = false; inputShield.SetActive(false); transition = null; }
            shown?.Invoke();
        }

        private IEnumerator Slide(RectTransform panel, Vector2 rest, bool leaving)
        {
            Canvas.ForceUpdateCanvases();
            Vector2 below = rest + Vector2.down * (panel.rect.height + 12);
            float elapsed = 0;
            while (elapsed < slideDuration)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / slideDuration);
                panel.anchoredPosition = Vector2.Lerp(leaving ? rest : below, leaving ? below : rest, t);
                if (information.gameObject.activeSelf)
                {
                    var hidden = informationRest + Vector2.down * ((RectTransform)information.parent).rect.height;
                    information.anchoredPosition = Vector2.Lerp(leaving ? informationRest : hidden, leaving ? hidden : informationRest, t);
                }
                elapsed += Time.unscaledDeltaTime; yield return null;
            }
            panel.anchoredPosition = leaving ? below : rest;
            if (information.gameObject.activeSelf && !leaving) information.anchoredPosition = informationRest;
        }

        private static bool UsesInformation(CombatPanelPage page) => page == CombatPanelPage.Commands || page == CombatPanelPage.List ||
            page == CombatPanelPage.Actions || page == CombatPanelPage.Techniques;
        private RectTransform Panel(CombatPanelPage page) => UsesInformation(page)
            ? commands : page == CombatPanelPage.Inspection ? inspection : page == CombatPanelPage.Targets ? targets : null;

        public void HideImmediate()
        {
            if (transition != null) StopCoroutine(transition);
            transition = null;
            if (active != null) active.anchoredPosition = restingPosition;
            information.anchoredPosition = informationRest; information.gameObject.SetActive(false);
            commands.gameObject.SetActive(false); inspection.gameObject.SetActive(false); targets.gameObject.SetActive(false);
            inputShield.SetActive(false); IsTransitioning = false; active = null; Page = CombatPanelPage.Hidden;
        }

        public void RefreshTargetLayout()
        {
            if (Page != CombatPanelPage.Targets) return;
            Canvas.ForceUpdateCanvases();
            targets.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(76, targetText.preferredHeight + 20));
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(targets);
        }

        private void OnDisable() { if (HasCoreReferences) HideImmediate(); }
    }
}
