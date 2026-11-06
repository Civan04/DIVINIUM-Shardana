using System;
using System.IO;
using System.Linq;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    // Explicit prefab migration; never reapplies layout when a scene or the game starts.
    public static class GameMenuHeaderBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/GameMenuView.prefab";

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Build(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Game Menu/Install Compact Journal Header")]
        public static void Build()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view = root.GetComponent<GameMenuView>();
                bool changed = false;
                foreach (var text in view.titleText.transform.parent.GetComponentsInChildren<Text>(true)
                    .Where(text => text == view.titleText || text.gameObject.name == "Brand"))
                {
                    if (text.text != string.Empty) { text.text = string.Empty; changed = true; }
                    if (text.gameObject.activeSelf) { text.gameObject.SetActive(false); changed = true; }
                }
                var tabs = (RectTransform)view.mapTabButton.transform.parent;
                var min = new Vector2(0, 0); var max = new Vector2(1, 1);
                if (tabs.anchorMin != min || tabs.anchorMax != max || tabs.offsetMin != new Vector2(32, 24) || tabs.offsetMax != new Vector2(-112, -24))
                {
                    tabs.anchorMin = min; tabs.anchorMax = max;
                    tabs.offsetMin = new Vector2(32, 24); tabs.offsetMax = new Vector2(-112, -24); changed = true;
                }
                var group = tabs.GetComponent<HorizontalLayoutGroup>();
                if (!Mathf.Approximately(group.spacing, 16)) { group.spacing = 16; changed = true; }
                foreach (var button in new[] { view.mapTabButton, view.missionsTabButton, view.inventoryTabButton, view.partyTabButton })
                {
                    var layout = button.GetComponent<LayoutElement>();
                    if (layout == null) { layout = button.gameObject.AddComponent<LayoutElement>(); changed = true; }
                    if (layout.minWidth != 0 || layout.preferredWidth != 0 || layout.flexibleWidth != 1 ||
                        layout.minHeight != 64 || layout.preferredHeight != 64 || layout.flexibleHeight != 1)
                    {
                        layout.minWidth = layout.preferredWidth = 0; layout.flexibleWidth = 1;
                        layout.minHeight = layout.preferredHeight = 64; layout.flexibleHeight = 1; changed = true;
                    }
                }
                foreach (var label in new[] { view.mapTabLabel, view.missionsTabLabel, view.inventoryTabLabel, view.partyTabLabel })
                {
                    if (label.fontSize != 32 || label.resizeTextMaxSize != 32)
                    { label.fontSize = label.resizeTextMaxSize = 32; changed = true; }
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
