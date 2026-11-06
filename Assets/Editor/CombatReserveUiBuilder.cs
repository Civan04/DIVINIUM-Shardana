using DiviniumShardana.Combat;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CombatReserveUiBuilder
    {
        [MenuItem("DIVINIUM/Combat/Install Reserve Command")]
        public static void Build()
        {
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var combat = root.GetComponent<CombatView>();
                bool changed = InstallIdentityRow(combat.optionTemplate);
                var view = combat.panels.inspectionView;
                if (view.switchButton != null)
                {
                    if (changed) PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
                    return;
                }
                var footer = new GameObject("Inspection commands", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                footer.transform.SetParent(view.closeButton.transform.parent, false);
                var layout = footer.GetComponent<HorizontalLayoutGroup>(); layout.spacing = 12;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
                var size = footer.GetComponent<LayoutElement>(); size.minHeight = size.preferredHeight = 48;
                view.closeButton.transform.SetParent(footer.transform, false);
                view.switchButton = Object.Instantiate(view.closeButton, footer.transform, false);
                view.switchButton.name = "Switch active combatant";
                var label = view.switchButton.GetComponentInChildren<Text>(true); label.text = "Cambio";
                var hint = view.switchButton.GetComponent<UICommandGlyph>();
                if (hint != null) hint.Configure(view.switchButton, hint.Glyph, label, "UI/Submit", false);
                foreach (var button in new[] { view.closeButton, view.switchButton })
                {
                    var element = button.GetComponent<LayoutElement>();
                    element.minWidth = 100; element.preferredWidth = 160; element.flexibleWidth = 1;
                    element.minHeight = element.preferredHeight = 48; element.flexibleHeight = 0;
                    button.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                        selectOnUp = view.scroll.verticalScrollbar,
                        selectOnLeft = button == view.closeButton ? view.switchButton : view.closeButton,
                        selectOnRight = button == view.closeButton ? view.switchButton : view.closeButton };
                }
                PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void ApplyFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new System.InvalidOperationException("Use the isolated verification project.");
            try { Build(); EditorApplication.Exit(0); }
            catch (System.Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static bool InstallIdentityRow(CombatOptionButtonView option)
        {
            var data = new SerializedObject(option);
            if (data.FindProperty("identityIcons").objectReferenceValue != null) return false;
            var source = (Text)data.FindProperty("titleText").objectReferenceValue;
            var catalog = AssetDatabase.LoadAssetAtPath<GameIconCatalog>(GameIconsBuilder.CatalogPath);
            if (source == null || catalog == null)
                throw new System.InvalidOperationException("Reserve identity row needs the existing title and icon catalog.");
            var node = new GameObject("Reserve name and identity", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            node.layer = option.gameObject.layer;
            var rect = (RectTransform)node.transform; rect.SetParent(option.transform, false);
            rect.anchorMin = new Vector2(source.rectTransform.anchorMin.x, 0);
            rect.anchorMax = new Vector2(source.rectTransform.anchorMax.x, 1);
            rect.offsetMin = new Vector2(source.rectTransform.offsetMin.x, 0);
            rect.offsetMax = new Vector2(source.rectTransform.offsetMax.x, 0);
            var layout = node.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft; layout.spacing = 10;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var label = Object.Instantiate(source, rect, false); label.name = "Reserve name";
            label.raycastTarget = false;
            var size = label.GetComponent<LayoutElement>() ?? label.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0; size.flexibleWidth = 0;
            size.minHeight = size.preferredHeight = 40; size.flexibleHeight = 0;
            var nature = IdentityImage("Nature - respects revealed knowledge", rect);
            var element = IdentityImage("Element", rect);
            var icons = node.AddComponent<CombatIdentityIconView>(); icons.Configure(catalog, nature, element);
            data.FindProperty("identityIcons").objectReferenceValue = icons;
            data.FindProperty("identityTitleText").objectReferenceValue = label;
            data.ApplyModifiedPropertiesWithoutUndo();
            node.SetActive(false);
            return true;
        }

        private static Image IdentityImage(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            node.layer = parent.gameObject.layer; node.transform.SetParent(parent, false);
            var image = node.GetComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false;
            image.rectTransform.sizeDelta = Vector2.one * 32;
            var size = node.GetComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = 32;
            size.flexibleWidth = size.flexibleHeight = 0;
            return image;
        }
    }
}
