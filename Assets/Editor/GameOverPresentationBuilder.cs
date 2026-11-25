using System;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class GameOverPresentationBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/GameOverView.prefab";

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

        [MenuItem("DIVINIUM/UI/Update Game Over Presentation")]
        public static void Apply()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view = root.GetComponent<GameOverView>();
                foreach (var shadow in view.root.GetComponentsInChildren<Shadow>(true)) Object.DestroyImmediate(shadow);
                foreach (string name in new[] { "Gold Rule", "Cyan Rule" })
                    if (view.root.transform.Find(name) is Transform old) old.gameObject.SetActive(false);
                view.root.GetComponent<Image>().color = new Color(0.015f, 0.02f, 0.03f, 1f);
                var panel = view.root.transform.Find("Recovery Panel") as RectTransform;
                if (panel == null) panel = Node("Recovery Panel", view.root.transform, typeof(Image), typeof(VerticalLayoutGroup));
                panel.anchorMin = new Vector2(.23f, .06f); panel.anchorMax = new Vector2(.77f, .94f);
                panel.offsetMin = panel.offsetMax = Vector2.zero;
                panel.GetComponent<Image>().color = DiviniumUiPalette.Abyss(view);
                var frame = CellsPresentationBuilder.Border(panel.GetComponent<Image>());
                (frame.GetComponent<LayoutElement>() ?? frame.AddComponent<LayoutElement>()).ignoreLayout = true;
                var layout = panel.GetComponent<VerticalLayoutGroup>(); Configure(layout);
                layout.padding = new RectOffset(40,40,32,32); layout.spacing = 14;
                var theme = root.GetComponent<DiviniumUiThemeContext>().Theme;
                view.titleText.transform.SetParent(panel,false);
                Style(view.titleText,theme.MenuFont,42,DiviniumUiPalette.PrimaryText(view),TextAnchor.MiddleCenter);
                Natural(view.titleText.gameObject,76);
                var checkpoint = Group("Checkpoint Summary",panel);
                view.checkpointLabelText.transform.SetParent(checkpoint,false);
                view.checkpointNameText.transform.SetParent(checkpoint,false);
                Style(view.checkpointLabelText,theme.MenuFont,24,DiviniumUiPalette.MutedGold(view),TextAnchor.MiddleCenter);
                Style(view.checkpointNameText,theme.BodyFont,30,DiviniumUiPalette.PrimaryText(view),TextAnchor.MiddleCenter);
                Natural(view.checkpointLabelText.gameObject,36); Natural(view.checkpointNameText.gameObject,50);
                var saved = Group("Save Summary",panel);
                if (view.lastSaveLabelText == null)
                {
                    view.lastSaveLabelText = Object.Instantiate(view.checkpointLabelText,saved,false); view.lastSaveLabelText.name="Last Save Label";
                    view.lastSaveNameText = Object.Instantiate(view.checkpointNameText,saved,false); view.lastSaveNameText.name="Last Save Name";
                }
                Natural(view.lastSaveNameText.gameObject,84);
                view.bodyText.transform.SetParent(panel,false);
                Style(view.bodyText,theme.BodyFont,26,DiviniumUiPalette.Parchment(view),TextAnchor.MiddleCenter);
                Natural(view.bodyText.gameObject,0); view.bodyText.gameObject.SetActive(false);
                var actions = Group("Recovery Actions",panel);
                actions.GetComponent<VerticalLayoutGroup>().spacing = 12;
                foreach (var button in new[] { view.retryCheckpointButton,view.loadLastSaveButton,view.mainMenuButton })
                {
                    button.transform.SetParent(actions,false); FixedHeight(button.gameObject,68);
                    var label = button.GetComponentInChildren<Text>(true);
                    Style(label,theme.MenuFont,28,DiviniumUiPalette.PrimaryText(view),TextAnchor.MiddleLeft);
                    label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
                    label.rectTransform.offsetMin=new Vector2(24,0);label.rectTransform.offsetMax=new Vector2(-64,0);
                    var obsolete = button.transform.Find("Accent");if(obsolete!=null)obsolete.gameObject.SetActive(false);
                    button.GetComponent<Image>().color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Slate(view),.38f);
                    button.targetGraphic=label;
                    var colors=button.colors;colors.normalColor=colors.highlightedColor=colors.selectedColor=colors.pressedColor=Color.white;button.colors=colors;
                    var selection=button.GetComponent<MenuSelectionVisual>();selection.Configure(theme,button,label,selection.Accent,null);
                    var glyph=button.GetComponent<UICommandGlyph>();glyph.Configure(button,glyph.Glyph,label,"UI/Submit",true);
                }
                view.SetVisibleImmediate(false);
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AddTranslations(); AssetDatabase.SaveAssets();
            Debug.Log("GAME OVER PRESENTATION UPDATED: framed recovery window, uniform command glyphs and independent checkpoint/save summaries; no scenes or recovery snapshots rebuilt.");
        }

        private static void AddTranslations()
        {
            var collection=LocalizationEditorSettings.GetStringTableCollection("UI_GameOver");
            string[][] rows={
                new[]{"last_save_label","Last save","Ultimo salvataggio"},
                new[]{"save_unavailable","No save available","Nessun salvataggio disponibile"},
                new[]{"recovery_unavailable","No recovery point is available.","Nessun punto di ripresa disponibile."},
                new[]{"recovery_failed","Recovery failed. Your saved data has not been overwritten.","Ripresa non riuscita. I dati salvati non sono stati sovrascritti."},
                new[]{"recovery_scene_unavailable","This scene is unavailable. Choose another recovery option.","Questa scena non \u00e8 disponibile. Scegli un'altra opzione di ripresa."}};
            for(int i=1;i<=2;i++)
            {
                var table=(StringTable)collection.GetTable(i==1?"en":"it");
                foreach(var row in rows)if(table.GetEntry(row[0])==null)
                { table.AddEntry(row[0],row[i]);EditorUtility.SetDirty(table);EditorUtility.SetDirty(table.SharedData); }
            }
        }
        private static RectTransform Group(string name,Transform parent)
        {
            var rect=parent.Find(name) as RectTransform ?? Node(name,parent,typeof(VerticalLayoutGroup),typeof(LayoutElement));
            Configure(rect.GetComponent<VerticalLayoutGroup>());rect.GetComponent<VerticalLayoutGroup>().spacing=2;
            Natural(rect.gameObject,0);return rect;
        }
        private static RectTransform Node(string name,Transform parent,params Type[] types)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
            foreach(var type in types)go.AddComponent(type);return (RectTransform)go.transform;
        }
        private static void Configure(VerticalLayoutGroup layout)
        { layout.childControlWidth=layout.childControlHeight=layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;layout.childAlignment=TextAnchor.MiddleCenter; }
        private static void Natural(GameObject go,float min)
        { var e=go.GetComponent<LayoutElement>()??go.AddComponent<LayoutElement>();e.minHeight=min;e.preferredHeight=-1;e.flexibleHeight=0; }
        private static void FixedHeight(GameObject go,float value)
        { Natural(go,value);go.GetComponent<LayoutElement>().preferredHeight=value; }
        private static void Style(Text text,Font font,int size,Color color,TextAnchor alignment)
        { text.font=font;text.fontSize=text.resizeTextMaxSize=size;text.resizeTextMinSize=22;text.resizeTextForBestFit=true;text.color=color;text.alignment=alignment; }
    }
}
