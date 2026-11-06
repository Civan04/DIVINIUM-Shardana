using System;
using System.IO;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class MapControlsBuilder
    {
        public static readonly string GeographicEnglish = "Geographic data\n\u00a9 OpenStreetMap contributors - Open Database License (ODbL) 1.0\n" +
            "https://www.openstreetmap.org/copyright\nhttps://opendatacommons.org/licenses/odbl/1-0/\n" +
            "Natural Earth - public domain\nhttps://www.naturalearthdata.com/about/terms-of-use/";
        public static readonly string GeographicItalian = "Dati geografici\n\u00a9 OpenStreetMap contributors - Open Database License (ODbL) 1.0\n" +
            "https://www.openstreetmap.org/copyright\nhttps://opendatacommons.org/licenses/odbl/1-0/\n" +
            "Natural Earth - pubblico dominio\nhttps://www.naturalearthdata.com/about/terms-of-use/";

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Apply(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Map/Update Map Controls And Existing Credits")]
        public static void Apply()
        {
            var root = PrefabUtility.LoadPrefabContents(GameMenuHeaderBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<GameMenuView>();
                MenuCommandGlyphBuilder.Patch(root);
                Pin((RectTransform)view.mapZoomSlider.transform.parent, Vector2.one, new Vector2(-16, -16), new Vector2(488, 60));
                var popup = (RectTransform)view.mapDestinationsPopup.transform;
                Pin(popup, new Vector2(1, 0), new Vector2(-16, 16), new Vector2(488, 440));
                view.mapDestinationsPinned = true;
                view.mapDestinationsBackdropButton.enabled = false;
                view.mapDestinationsBackdropButton.GetComponent<Image>().raycastTarget = false;
                view.mapDestinationsCloseButton.gameObject.SetActive(false);
                var listPanel = (RectTransform)view.mapDestinationsCloseButton.transform.parent;
                listPanel.anchorMin = Vector2.zero; listPanel.anchorMax = Vector2.one;
                listPanel.offsetMin = listPanel.offsetMax = Vector2.zero;
                view.mapDestinationsButton.transform.SetParent(listPanel, false);
                var header = (RectTransform)view.mapDestinationsButton.transform;
                header.anchorMin = new Vector2(0, 1); header.anchorMax = Vector2.one; header.pivot = new Vector2(.5f, 1);
                header.offsetMin = new Vector2(12, -68); header.offsetMax = new Vector2(-12, -12);
                var hint = view.mapDestinationsButton.GetComponent<UICommandGlyph>();
                if (hint != null)
                {
                    if (hint.Glyph != null) UnityEngine.Object.DestroyImmediate(hint.Glyph.gameObject);
                    UnityEngine.Object.DestroyImmediate(hint);
                }
                view.mapDestinationsLabel.rectTransform.offsetMax = new Vector2(-24, -8);
                var empty = view.knownLocationsTitleText.rectTransform;
                empty.anchorMin = new Vector2(0, 1); empty.anchorMax = Vector2.one; empty.pivot = new Vector2(.5f, 1);
                empty.offsetMin = new Vector2(20, -160); empty.offsetMax = new Vector2(-20, -84);
                var scroll = view.markerListContent.GetComponentInParent<ScrollRect>(true);
                ((RectTransform)scroll.transform).offsetMax = new Vector2(-12, -80);
                var arrow = view.mapDestinationsButton.transform.Find("Expand");
                if (arrow != null) arrow.gameObject.SetActive(false);
                ZoomButton(view.mapZoomOutButton, false); ZoomButton(view.mapZoomInButton, true);
                Pin((RectTransform)view.mapZoomSlider.transform, new Vector2(.5f, .5f), new Vector2(-28, 0), new Vector2(200, 40));
                Pin(view.mapZoomValueText.rectTransform, new Vector2(1, .5f), new Vector2(-88, 0), new Vector2(72, 40));
                var nav = view.mapDestinationsButton.navigation;
                nav.selectOnUp = view.mapZoomSlider; view.mapDestinationsButton.navigation = nav;
                nav = view.mapZoomSlider.navigation; nav.selectOnDown = view.mapDestinationsButton;
                view.mapZoomSlider.navigation = nav;
                var accent = view.mapTabButton.transform.parent.parent.Find("Accent Line/Gold Accent") as RectTransform;
                if (accent == null) throw new InvalidOperationException("Existing journal accent is missing.");
                view.tabUnderline = accent;
                accent.anchorMin = new Vector2(0, 0); accent.anchorMax = new Vector2(0, 1);
                accent.pivot = new Vector2(0, .5f); accent.anchoredPosition = Vector2.zero;
                accent.sizeDelta = new Vector2(432, 0);
                accent.parent.GetComponent<Image>().raycastTarget = false;
                var credit = view.worldMapView.transform.Find("Geographic Attribution");
                if (credit != null) UnityEngine.Object.DestroyImmediate(credit.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI_Credits");
            foreach (string language in new[] { "en", "it" })
            {
                var table = (StringTable)collection.GetTable(language);
                var entry = table.GetEntry("credits.body");
                if (entry == null) throw new InvalidOperationException("Existing credits.body is missing.");
                if (entry.LocalizedValue.Contains("openstreetmap.org/copyright")) continue;
                string block = "\n\n" + (language == "it" ? GeographicItalian : GeographicEnglish);
                int end = entry.LocalizedValue.IndexOf(language == "it" ? "\n\nVersione {version}" : "\n\nVersion {version}", StringComparison.Ordinal);
                entry.Value = end < 0 ? entry.LocalizedValue + block : entry.LocalizedValue.Insert(end, block);
                EditorUtility.SetDirty(table);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("MAP CONTROLS UPDATED: top-right zoom and equal-width pinned bottom-right destinations without F shortcut, active-tab underline; geographic attribution moved into existing Credits. No new settings page.");
        }

        private static void ZoomButton(Button button, bool right)
        {
            Pin((RectTransform)button.transform, new Vector2(right ? 1 : 0, .5f), new Vector2(right ? -8 : 8, 0), new Vector2(72, 44));
            var label = button.GetComponentInChildren<Text>(true);
            Pin(label.rectTransform, new Vector2(0, .5f), new Vector2(8, 0), new Vector2(18, 40));
            label.fontSize = 26; label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = 26;
        }

        private static void Pin(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        { rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; }
    }
}
