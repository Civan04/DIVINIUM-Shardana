using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    public sealed class CombatRewardsView : MonoBehaviour
    {
        public ScrollRect scroll;
        public GameObject experienceSection, bronzeSection, itemsSection, questsSection;
        public RectTransform experienceContent, itemsContent;
        public Text experienceTitle, bronzeTitle, bronzeValue, itemsTitle, emptyItemsText, questsTitle, questsText;
        public CombatRewardRowView rowTemplate;
        public Button continueButton;
        private readonly List<CombatRewardRowView> rows = new List<CombatRewardRowView>();
        private Vector2 lastSize;
        public IReadOnlyList<CombatRewardRowView> Rows => rows;
        public bool HasCoreReferences => scroll != null && scroll.viewport != null && scroll.content != null && scroll.verticalScrollbar != null &&
            experienceSection != null && bronzeSection != null && itemsSection != null && questsSection != null &&
            experienceContent != null && itemsContent != null && experienceTitle != null && bronzeTitle != null && bronzeValue != null &&
            itemsTitle != null && emptyItemsText != null && questsTitle != null && questsText != null &&
            rowTemplate != null && rowTemplate.HasCoreReferences && continueButton != null;

        public void Clear()
        {
            foreach (var row in rows)
                if (row != null)
                {
                    row.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(row.gameObject); else DestroyImmediate(row.gameObject);
                }
            rows.Clear();
            experienceSection.SetActive(false); bronzeSection.SetActive(false);
            itemsSection.SetActive(false); questsSection.SetActive(false);
            questsText.text = string.Empty; bronzeValue.text = string.Empty;
            emptyItemsText.gameObject.SetActive(false);
            scroll.gameObject.SetActive(false);
        }

        public void AddExperience(string name, string levels, string amount, Sprite sprite)
        {
            experienceSection.SetActive(true);
            AddRow(experienceContent, name, levels, amount, sprite);
        }

        public void AddItem(string name, string delivery, string amount, Sprite sprite)
        {
            itemsSection.SetActive(true); emptyItemsText.gameObject.SetActive(false);
            AddRow(itemsContent, name, delivery, amount, sprite);
        }

        private void AddRow(RectTransform parent, string title, string detail, string amount, Sprite sprite)
        {
            var row = Instantiate(rowTemplate, parent);
            row.name = "Reward - " + title;
            row.Bind(title, detail, amount, sprite);
            rows.Add(row);
        }

        public void SetBronze(string title, string value)
        { bronzeTitle.text = title; bronzeValue.text = value; bronzeSection.SetActive(true); }

        public void SetEmptyItems(string text)
        { itemsSection.SetActive(true); emptyItemsText.text = text; emptyItemsText.gameObject.SetActive(true); }

        public void SetQuests(string text)
        { questsText.text = text; questsSection.SetActive(!string.IsNullOrWhiteSpace(text)); }

        public void RefreshLayout(bool resetScroll = false)
        {
            lastSize = ((RectTransform)transform).rect.size;
            bool hasContent = experienceSection.activeSelf || itemsSection.activeSelf || questsSection.activeSelf;
            scroll.gameObject.SetActive(hasContent);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
            if (hasContent)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                Canvas.ForceUpdateCanvases();
                if (resetScroll) scroll.verticalNormalizedPosition = 1;
            }
            RefreshNavigation();
        }

        private void RefreshNavigation()
        {
            bool hasContent = scroll.gameObject.activeSelf;
            var navigation = continueButton.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = hasContent && scroll.verticalScrollbar.IsActive() ? scroll.verticalScrollbar : null;
            continueButton.navigation = navigation;
            navigation = scroll.verticalScrollbar.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = navigation.selectOnDown = null;
            navigation.selectOnLeft = navigation.selectOnRight = continueButton;
            scroll.verticalScrollbar.navigation = navigation;
        }

        private void LateUpdate()
        {
            if (!HasCoreReferences) return;
            if (((RectTransform)transform).rect.size != lastSize) RefreshLayout();
            else RefreshNavigation();
        }
    }
}
