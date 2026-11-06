using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class FastTravelPrototypeBuilder
    {
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string GameMenuPrefabPath =
            "Assets/Prefabs/UI/GameMenuView.prefab";
        private const string MapAreaPath =
            "Assets/Mapping/Prototype/MapArea_GameplayCheatRoom.asset";
        private const string LocalizationTable = "UI_GameMenu";

        private static readonly Color ButtonBackground =
            new Color(0.08f, 0.095f, 0.12f, 0.98f);
        private static readonly Color PrimaryText =
            new Color(0.9137255f, 0.8666667f, 0.7607843f, 1f);
        private static readonly Color SecondaryText =
            new Color(0.58f, 0.59f, 0.56f, 1f);

        [MenuItem("DIVINIUM/Map/Rebuild Fast Travel Prototype")]
        public static void Rebuild()
        {
            ConfigurePrototypeDestinations();
            ConfigureLocalization();
            ConfigureGameMenuPrefab();
            InstallInGameplay();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Fast travel prototype rebuilt and installed in Gameplay.");
        }

        public static void RebuildFromCommandLine()
        {
            try
            {
                Rebuild();
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw;
            }
        }

        private static void ConfigurePrototypeDestinations()
        {
            MapAreaDefinition area =
                AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(
                    MapAreaPath);
            if (area == null)
            {
                throw new MissingReferenceException(
                    "Prototype map area is missing.");
            }

            ConfigureDestination(
                area,
                "central_hall",
                CheatRoomSceneOrganizer.HubCenter,
                0f);
            ConfigureDestination(
                area,
                "shard_console",
                CheatRoomSceneOrganizer.DialogueRoomCenter +
                    new Vector3(0f, 0f, -1.5f),
                0f);
            ConfigureDestination(
                area,
                "weather_terminal",
                CheatRoomSceneOrganizer.DialogueRoomCenter +
                    new Vector3(5f, 0f, -1.5f),
                0f);
            EditorUtility.SetDirty(area);
        }

        private static void ConfigureDestination(
            MapAreaDefinition area,
            string markerId,
            Vector3 arrivalPosition,
            float arrivalYaw)
        {
            IReadOnlyList<MapMarkerDefinition> markers = area.Markers;
            for (int i = 0; i < markers.Count; i++)
            {
                MapMarkerDefinition marker = markers[i];
                if (marker != null &&
                    string.Equals(
                        marker.MarkerId,
                        markerId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    marker.ConfigureFastTravelArrival(
                        false,
                        arrivalPosition,
                        arrivalYaw);
                    return;
                }
            }

            throw new InvalidOperationException(
                "Fast travel marker '" + markerId +
                "' is missing from the prototype map.");
        }

        private static void ConfigureLocalization()
        {
            var entries =
                new Dictionary<string, LocalizedPair>
                {
                    ["map.fast_travel.travel"] = Pair(
                        "Travel",
                        "Viaggia"),
                    ["map.fast_travel.available"] = Pair(
                        "Fast travel is available.",
                        "Il viaggio rapido \u00e8 disponibile."),
                    ["map.fast_travel.locked"] = Pair(
                        "Fast travel unlocks after Donig\u00e0la.",
                        "Il viaggio rapido si sblocca dopo Donig\u00e0la."),
                    ["map.fast_travel.not_visited"] = Pair(
                        "Reach this destination on foot first.",
                        "Raggiungi prima questa destinazione a piedi."),
                    ["map.fast_travel.current"] = Pair(
                        "You are already at this destination.",
                        "Sei gi\u00e0 in questa destinazione."),
                    ["map.fast_travel.unavailable"] = Pair(
                        "Fast travel is currently unavailable.",
                        "Il viaggio rapido non \u00e8 disponibile.")
                };

            StringTableCollection collection =
                LocalizationEditorSettings.GetStringTableCollection(
                    LocalizationTable);
            if (collection == null)
            {
                throw new MissingReferenceException(
                    "UI_GameMenu localization collection is missing.");
            }

            SetTableEntries(
                collection.GetTable("en") as StringTable,
                entries,
                false);
            SetTableEntries(
                collection.GetTable("it") as StringTable,
                entries,
                true);
            EditorUtility.SetDirty(collection.SharedData);
        }

        private static void SetTableEntries(
            StringTable table,
            IReadOnlyDictionary<string, LocalizedPair> entries,
            bool italian)
        {
            if (table == null)
            {
                throw new MissingReferenceException(
                    "Fast travel localization table is missing.");
            }

            foreach (KeyValuePair<string, LocalizedPair> pair in entries)
            {
                StringTableEntry entry = table.GetEntry(pair.Key);
                string value = italian
                    ? pair.Value.Italian
                    : pair.Value.English;
                if (entry == null)
                {
                    table.AddEntry(pair.Key, value);
                }
                else
                {
                    entry.Value = value;
                }
            }
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(table.SharedData);
        }

        private static void ConfigureGameMenuPrefab()
        {
            GameObject root =
                PrefabUtility.LoadPrefabContents(
                    GameMenuPrefabPath);
            try
            {
                GameMenuView view =
                    root.GetComponentInChildren<GameMenuView>(true);
                Transform information =
                    FindDescendant(root.transform, "Map Information");
                if (view == null || information == null)
                {
                    throw new MissingReferenceException(
                        "Game Menu map information panel is incomplete.");
                }

                Font headingFont =
                    view.selectedMarkerNameText != null
                        ? view.selectedMarkerNameText.font
                        : null;
                Font bodyFont =
                    view.selectedMarkerDescriptionText != null
                        ? view.selectedMarkerDescriptionText.font
                        : null;
                if (headingFont == null || bodyFont == null)
                {
                    throw new MissingReferenceException(
                        "Game Menu map fonts are missing.");
                }

                ReflowMapInformation(view);

                Transform statusTransform =
                    information.Find("Fast Travel Status");
                view.mapFastTravelStatusText =
                    statusTransform != null
                        ? statusTransform.GetComponent<Text>()
                        : CreateText(
                            information,
                            "Fast Travel Status",
                            "Fast travel is available.",
                            bodyFont,
                            15,
                            SecondaryText,
                            TextAnchor.MiddleLeft,
                            new Vector2(0.07f, 0.178f),
                            new Vector2(0.93f, 0.225f));
                ConfigureText(
                    view.mapFastTravelStatusText,
                    "Fast travel is available.",
                    bodyFont,
                    15,
                    SecondaryText,
                    TextAnchor.MiddleLeft,
                    new Vector2(0.07f, 0.178f),
                    new Vector2(0.93f, 0.225f));

                Transform buttonTransform =
                    information.Find("Fast Travel");
                Text buttonLabel;
                if (buttonTransform == null)
                {
                    view.mapFastTravelButton = CreateButton(
                        information,
                        "Fast Travel",
                        "Travel",
                        headingFont,
                        out buttonLabel,
                        new Vector2(0.07f, 0.105f),
                        new Vector2(0.93f, 0.172f));
                }
                else
                {
                    view.mapFastTravelButton =
                        buttonTransform.GetComponent<Button>();
                    buttonLabel =
                        buttonTransform.Find("Label")
                            ?.GetComponent<Text>();
                    if (view.mapFastTravelButton == null ||
                        buttonLabel == null)
                    {
                        throw new MissingReferenceException(
                            "Existing Fast Travel button is incomplete.");
                    }
                    ConfigureButton(
                        view.mapFastTravelButton,
                        new Vector2(0.07f, 0.105f),
                        new Vector2(0.93f, 0.172f));
                    ConfigureText(
                        buttonLabel,
                        "Travel",
                        headingFont,
                        17,
                        PrimaryText,
                        TextAnchor.MiddleCenter,
                        Vector2.zero,
                        Vector2.one);
                    buttonLabel.fontStyle = FontStyle.Bold;
                }
                view.mapFastTravelButtonLabel = buttonLabel;

                EditorUtility.SetDirty(view);
                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    GameMenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ReflowMapInformation(
            GameMenuView view)
        {
            SetAnchors(
                view.selectedMarkerCategoryText.rectTransform,
                new Vector2(0.07f, 0.375f),
                new Vector2(0.93f, 0.42f));
            SetAnchors(
                view.selectedMarkerNameText.rectTransform,
                new Vector2(0.07f, 0.31f),
                new Vector2(0.93f, 0.375f));
            SetAnchors(
                view.selectedMarkerDescriptionText.rectTransform,
                new Vector2(0.07f, 0.225f),
                new Vector2(0.93f, 0.31f));
            SetAnchors(
                view.mapZoomLabel.rectTransform,
                new Vector2(0.07f, 0.025f),
                new Vector2(0.24f, 0.09f));
            SetAnchors(
                view.mapZoomSlider.GetComponent<RectTransform>(),
                new Vector2(0.25f, 0.025f),
                new Vector2(0.78f, 0.09f));
            SetAnchors(
                view.mapZoomValueText.rectTransform,
                new Vector2(0.79f, 0.025f),
                new Vector2(0.93f, 0.09f));
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Font font,
            out Text labelText,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject buttonObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            buttonObject.layer = 5;
            buttonObject.transform.SetParent(parent, false);
            SetAnchors(
                buttonObject.GetComponent<RectTransform>(),
                anchorMin,
                anchorMax);

            Image image = buttonObject.GetComponent<Image>();
            Button button = buttonObject.GetComponent<Button>();
            ConfigureButton(button, anchorMin, anchorMax);
            image.color = ButtonBackground;
            button.targetGraphic = image;

            labelText = CreateText(
                buttonObject.transform,
                "Label",
                label,
                font,
                17,
                PrimaryText,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one);
            labelText.fontStyle = FontStyle.Bold;
            return button;
        }

        private static void ConfigureButton(
            Button button,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            Image image = button.GetComponent<Image>();
            if (image == null)
            {
                throw new MissingReferenceException(
                    "Fast Travel button image is missing.");
            }

            SetAnchors(
                button.GetComponent<RectTransform>(),
                anchorMin,
                anchorMax);
            image.color = ButtonBackground;
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonBackground;
            colors.highlightedColor =
                new Color(0.14f, 0.17f, 0.2f, 1f);
            colors.pressedColor =
                new Color(0.54f, 0.41f, 0.19f, 1f);
            colors.selectedColor =
                new Color(0.18f, 0.22f, 0.24f, 1f);
            colors.disabledColor =
                new Color(0.08f, 0.08f, 0.08f, 0.5f);
            colors.fadeDuration = 0.1f;
            button.colors = colors;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string value,
            Font font,
            int fontSize,
            Color color,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject textObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Text));
            textObject.layer = 5;
            textObject.transform.SetParent(parent, false);
            SetAnchors(
                textObject.GetComponent<RectTransform>(),
                anchorMin,
                anchorMax);

            Text text = textObject.GetComponent<Text>();
            ConfigureText(
                text,
                value,
                font,
                fontSize,
                color,
                alignment,
                anchorMin,
                anchorMax);
            return text;
        }

        private static void ConfigureText(
            Text text,
            string value,
            Font font,
            int fontSize,
            Color color,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            if (text == null)
            {
                throw new MissingReferenceException(
                    "Fast travel text reference is missing.");
            }

            SetAnchors(
                text.GetComponent<RectTransform>(),
                anchorMin,
                anchorMax);
            text.text = value;
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = fontSize;
        }

        private static void SetAnchors(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static void InstallInGameplay()
        {
            Scene scene = EditorSceneManager.OpenScene(
                CheatRoomScenePath,
                OpenSceneMode.Single);
            MapSystemController mapSystem =
                Object.FindFirstObjectByType<MapSystemController>(
                    FindObjectsInactive.Include);
            GameProgressSaveComponent progress =
                Object.FindFirstObjectByType<GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
            GameSaveSession saveSession =
                Object.FindFirstObjectByType<GameSaveSession>(
                    FindObjectsInactive.Include);
            GameMenuController menu =
                Object.FindFirstObjectByType<GameMenuController>(
                    FindObjectsInactive.Include);
            Transform player = mapSystem?.Player;
            if (player == null)
            {
                player =
                    Object.FindFirstObjectByType<PlayerMotor>(
                        FindObjectsInactive.Include)?.transform;
            }

            if (mapSystem == null ||
                progress == null ||
                saveSession == null ||
                menu == null ||
                player == null)
            {
                throw new MissingReferenceException(
                    "Gameplay references required by fast travel are incomplete.");
            }

            FastTravelService service =
                mapSystem.GetComponent<FastTravelService>();
            if (service == null)
            {
                service =
                    mapSystem.gameObject.AddComponent<FastTravelService>();
            }
            service.Configure(
                mapSystem,
                progress,
                saveSession,
                player);
            menu.ConfigureFastTravelService(service);
            EditorUtility.SetDirty(service);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Transform FindDescendant(
            Transform root,
            string name)
        {
            Transform[] descendants =
                root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < descendants.Length; i++)
            {
                if (descendants[i].name == name)
                {
                    return descendants[i];
                }
            }
            return null;
        }

        private static LocalizedPair Pair(
            string english,
            string italian)
        {
            return new LocalizedPair(english, italian);
        }

        private readonly struct LocalizedPair
        {
            public LocalizedPair(
                string english,
                string italian)
            {
                English = english;
                Italian = italian;
            }

            public string English { get; }
            public string Italian { get; }
        }
    }
}
