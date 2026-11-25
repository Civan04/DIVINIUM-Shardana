using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.GameData;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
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
    public static class CheckpointGameOverPrototypeBuilder
    {
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string PrefabPath =
            "Assets/Prefabs/UI/GameOverView.prefab";
        private const string MaterialFolder =
            "Assets/Materials";
        private const string CheckpointMaterialPath =
            MaterialFolder + "/PrototypeCheckpoint.mat";
        private const string HeadingFontPath =
            "Assets/Fonts/Alegreya/static/Alegreya-Medium.ttf";
        private const string BodyFontPath =
            "Assets/Fonts/Alegraya_Sans_SC/AlegreyaSansSC-Medium.ttf";

        private static readonly Color Background =
            new Color(0.004f, 0.006f, 0.009f, 0.992f);
        private static readonly Color Surface =
            new Color(0.026f, 0.032f, 0.04f, 1f);
        private static readonly Color Gold =
            new Color(0.76f, 0.53f, 0.16f, 1f);
        private static readonly Color Cyan =
            new Color(0.04f, 0.66f, 0.68f, 1f);
        private static readonly Color PrimaryText =
            new Color(0.9137f, 0.8667f, 0.7608f, 1f);
        private static readonly Color SecondaryText =
            new Color(0.66f, 0.65f, 0.61f, 1f);

        private static Font headingFont;
        private static Font bodyFont;

        [MenuItem(
            "DIVINIUM/Gameplay/Rebuild Checkpoint and Game Over Prototype")]
        public static void Rebuild()
        {
            headingFont =
                AssetDatabase.LoadAssetAtPath<Font>(HeadingFontPath);
            bodyFont =
                AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath);
            if (headingFont == null || bodyFont == null)
            {
                throw new MissingReferenceException(
                    "Game Over fonts are missing.");
            }

            CreateOrUpdateLocalization();
            GameObject prefab = BuildPrefab();
            Material checkpointMaterial =
                CreateOrUpdateCheckpointMaterial();
            InstallInGameplay(prefab, checkpointMaterial);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Checkpoint and Game Over prototype rebuilt in Gameplay.");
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

        private static GameObject BuildPrefab()
        {
            GameObject root = new GameObject(
                "Game Over UI",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(GameOverView),
                typeof(GameOverController));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 480;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameOverView view = root.GetComponent<GameOverView>();
            GameObject overlay = CreatePanel(
                root.transform,
                "Game Over Screen",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                Background);
            view.root = overlay;
            view.canvas = canvas;
            view.rootGroup = overlay.AddComponent<CanvasGroup>();

            CreatePanel(
                overlay.transform,
                "Gold Rule",
                new Vector2(0.18f, 0.765f),
                new Vector2(0.49f, 0.77f),
                Vector2.zero,
                Vector2.zero,
                Gold);
            CreatePanel(
                overlay.transform,
                "Cyan Rule",
                new Vector2(0.51f, 0.765f),
                new Vector2(0.82f, 0.77f),
                Vector2.zero,
                Vector2.zero,
                Cyan);

            view.titleText = CreateText(
                overlay.transform,
                "Title",
                "The journey ends here",
                headingFont,
                58,
                PrimaryText,
                TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.66f),
                new Vector2(0.82f, 0.76f));
            view.bodyText = CreateText(
                overlay.transform,
                "Body",
                "The party can return to the last checkpoint or reload the most recent save.",
                bodyFont,
                22,
                SecondaryText,
                TextAnchor.UpperCenter,
                new Vector2(0.27f, 0.545f),
                new Vector2(0.73f, 0.65f));

            view.checkpointLabelText = CreateText(
                overlay.transform,
                "Checkpoint Label",
                "Last checkpoint",
                bodyFont,
                16,
                Gold,
                TextAnchor.LowerCenter,
                new Vector2(0.28f, 0.475f),
                new Vector2(0.72f, 0.52f));
            view.checkpointNameText = CreateText(
                overlay.transform,
                "Checkpoint Name",
                "Cheat Room Threshold",
                headingFont,
                27,
                PrimaryText,
                TextAnchor.UpperCenter,
                new Vector2(0.28f, 0.415f),
                new Vector2(0.72f, 0.475f));

            view.retryCheckpointButton = CreateButton(
                overlay.transform,
                "Retry Checkpoint",
                "Retry from checkpoint",
                new Vector2(0.37f, 0.315f),
                new Vector2(0.63f, 0.375f),
                out Text retryLabel);
            view.retryCheckpointLabel = retryLabel;
            view.loadLastSaveButton = CreateButton(
                overlay.transform,
                "Load Last Save",
                "Load last save",
                new Vector2(0.37f, 0.235f),
                new Vector2(0.63f, 0.295f),
                out Text loadLabel);
            view.loadLastSaveLabel = loadLabel;
            view.mainMenuButton = CreateButton(
                overlay.transform,
                "Main Menu",
                "Return to main menu",
                new Vector2(0.37f, 0.155f),
                new Vector2(0.63f, 0.215f),
                out Text menuLabel);
            view.mainMenuLabel = menuLabel;

            GameOverController controller =
                root.GetComponent<GameOverController>();
            controller.Configure(view);
            overlay.SetActive(false);

            GameObject prefab =
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "Could not save the Game Over prefab.");
            }
            return prefab;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            out Text labelText)
        {
            GameObject buttonObject = CreatePanel(
                parent,
                name,
                anchorMin,
                anchorMax,
                Vector2.zero,
                Vector2.zero,
                Surface);
            Button button = buttonObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor =
                new Color(1.45f, 1.45f, 1.45f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor =
                new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.disabledColor =
                new Color(0.35f, 0.35f, 0.35f, 0.65f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            CreatePanel(
                buttonObject.transform,
                "Accent",
                Vector2.zero,
                new Vector2(0.012f, 1f),
                Vector2.zero,
                Vector2.zero,
                Cyan);
            labelText = CreateText(
                buttonObject.transform,
                "Label",
                label,
                bodyFont,
                20,
                PrimaryText,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one);
            return button;
        }

        private static GameObject CreatePanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject panel = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            panel.GetComponent<Image>().color = color;
            return panel;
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
            textObject.transform.SetParent(parent, false);
            RectTransform rect =
                textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Text text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, fontSize - 6);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        private static Material CreateOrUpdateCheckpointMaterial()
        {
            EnsureFolder("Assets", "Materials");
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(
                    CheckpointMaterialPath);
            if (material == null)
            {
                Shader shader =
                    Shader.Find("Universal Render Pipeline/Lit") ??
                    Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(
                    material,
                    CheckpointMaterialPath);
            }

            Color color = new Color(0.04f, 0.58f, 0.61f, 1f);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor(
                    "_EmissionColor",
                    color * 1.8f);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void InstallInGameplay(
            GameObject prefab,
            Material checkpointMaterial)
        {
            Scene scene = EditorSceneManager.OpenScene(
                CheatRoomScenePath,
                OpenSceneMode.Single);
            GameSaveSession saveSession =
                Object.FindFirstObjectByType<GameSaveSession>(
                    FindObjectsInactive.Include);
            CombatController combat =
                Object.FindFirstObjectByType<CombatController>(
                    FindObjectsInactive.Include);
            if (saveSession == null || combat == null)
            {
                throw new MissingReferenceException(
                    "Gameplay requires GameSaveSession and CombatController.");
            }

            CheckpointService service =
                saveSession.GetComponent<CheckpointService>();
            service ??=
                saveSession.gameObject.AddComponent<CheckpointService>();
            service.Configure(saveSession);
            EditorUtility.SetDirty(service);

            GameOverController gameOver =
                Object.FindFirstObjectByType<GameOverController>(
                    FindObjectsInactive.Include);
            if (gameOver == null)
            {
                GameObject instance =
                    (GameObject)PrefabUtility.InstantiatePrefab(
                        prefab,
                        scene);
                instance.name = "Game Over UI";
                gameOver =
                    instance.GetComponent<GameOverController>();
            }
            GameOverView view =
                gameOver.GetComponent<GameOverView>() ??
                gameOver.GetComponentInChildren<GameOverView>(true);
            if (view == null || !view.HasCoreReferences)
            {
                throw new MissingReferenceException(
                    "Game Over prefab references are incomplete.");
            }
            gameOver.Configure(view, saveSession, service);
            combat.ConfigureGameOver(gameOver);
            EditorUtility.SetDirty(gameOver);
            EditorUtility.SetDirty(combat);

            CheckpointInteractable checkpoint =
                FindOrCreateCheckpoint(service, checkpointMaterial);
            EditorUtility.SetDirty(checkpoint);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static CheckpointInteractable FindOrCreateCheckpoint(
            CheckpointService service,
            Material material)
        {
            GameObject root =
                GameObject.Find("Prototype Checkpoint");
            if (root == null)
            {
                root = new GameObject("Prototype Checkpoint");
                root.transform.position = new Vector3(0f, 0f, -5f);
                BoxCollider collider =
                    root.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.center = new Vector3(0f, 0.65f, 0f);
                collider.size = new Vector3(1.6f, 1.5f, 1.6f);
            }

            Transform pad = root.transform.Find("Checkpoint Pad");
            if (pad == null)
            {
                GameObject padObject =
                    GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                padObject.name = "Checkpoint Pad";
                Object.DestroyImmediate(
                    padObject.GetComponent<Collider>());
                padObject.transform.SetParent(root.transform, false);
                padObject.transform.localPosition =
                    new Vector3(0f, 0.08f, 0f);
                padObject.transform.localScale =
                    new Vector3(0.75f, 0.08f, 0.75f);
                pad = padObject.transform;
            }
            pad.GetComponent<Renderer>().sharedMaterial = material;

            Transform beacon = root.transform.Find("Checkpoint Beacon");
            if (beacon == null)
            {
                GameObject beaconObject =
                    GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beaconObject.name = "Checkpoint Beacon";
                Object.DestroyImmediate(
                    beaconObject.GetComponent<Collider>());
                beaconObject.transform.SetParent(root.transform, false);
                beaconObject.transform.localPosition =
                    new Vector3(0f, 0.7f, 0f);
                beaconObject.transform.localScale =
                    new Vector3(0.16f, 0.62f, 0.16f);
                beacon = beaconObject.transform;
            }
            beacon.GetComponent<Renderer>().sharedMaterial = material;

            Transform arrival = root.transform.Find("Arrival Point");
            if (arrival == null)
            {
                GameObject arrivalObject =
                    new GameObject("Arrival Point");
                arrivalObject.transform.SetParent(root.transform, false);
                arrival = arrivalObject.transform;
            }
            arrival.localPosition = new Vector3(0f, 0f, 1.7f);
            arrival.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var name = new LocalizedGameText();
            name.Configure(
                "checkpoint.cheat_room_entry.name",
                "Cheat Room Threshold",
                "Soglia della Cheat Room",
                "GameData");

            CheckpointInteractable interactable =
                root.GetComponent<CheckpointInteractable>();
            interactable ??=
                root.AddComponent<CheckpointInteractable>();
            interactable.Configure(
                service,
                "cheat_room_entry",
                name,
                root.transform,
                arrival);
            return interactable;
        }

        private static void CreateOrUpdateLocalization()
        {
            SetStringTableEntries(
                "UI_GameOver",
                new Dictionary<string, LocalizedPair>
                {
                    ["title"] = Pair(
                        "The journey ends here",
                        "Il viaggio termina qui"),
                    ["body"] = Pair(
                        "The party can return to the last checkpoint or reload the most recent save.",
                        "Il party pu\u00f2 tornare all'ultimo checkpoint o ricaricare il salvataggio pi\u00f9 recente."),
                    ["checkpoint_label"] = Pair(
                        "Last checkpoint",
                        "Ultimo checkpoint"),
                    ["checkpoint_unavailable"] = Pair(
                        "No checkpoint available",
                        "Nessun checkpoint disponibile"),
                    ["retry_checkpoint"] = Pair(
                        "Retry from checkpoint",
                        "Riprova dal checkpoint"),
                    ["load_last_save"] = Pair(
                        "Load last save",
                        "Carica ultimo salvataggio"),
                    ["main_menu"] = Pair(
                        "Return to main menu",
                        "Torna al menu principale")
                });
            SetStringTableEntries(
                "UI_Checkpoint",
                new Dictionary<string, LocalizedPair>
                {
                    ["prompt.activate"] = Pair(
                        "Activate checkpoint",
                        "Attiva checkpoint"),
                    ["feedback.failed"] = Pair(
                        "The checkpoint could not be activated.",
                        "Impossibile attivare il checkpoint."),
                    ["feedback.saved"] = Pair(
                        "{0} activated. Progress saved.",
                        "{0} attivato. Progressi salvati."),
                    ["feedback.session"] = Pair(
                        "{0} activated for this session.",
                        "{0} attivato per questa sessione.")
                });
            SetStringTableEntries(
                "GameData",
                new Dictionary<string, LocalizedPair>
                {
                    ["checkpoint.cheat_room_entry.name"] = Pair(
                        "Cheat Room Threshold",
                        "Soglia della Cheat Room")
                });
            SetStringTableEntries(
                "UI_Combat",
                new Dictionary<string, LocalizedPair>
                {
                    ["result.defeat_body"] = Pair(
                        "The party has fallen. Continue to choose where the journey will resume.",
                        "Il party \u00e8 caduto. Continua per scegliere da dove riprendere il viaggio.")
                });
        }

        private static void SetStringTableEntries(
            string collectionName,
            IReadOnlyDictionary<string, LocalizedPair> entries)
        {
            StringTableCollection collection =
                LocalizationEditorSettings.GetStringTableCollection(
                    collectionName);
            if (collection == null)
            {
                string directory =
                    "Assets/Localization/Tables/" + collectionName;
                EnsureFolder(
                    "Assets/Localization/Tables",
                    collectionName);
                collection =
                    LocalizationEditorSettings
                        .CreateStringTableCollection(
                            collectionName,
                            directory);
            }

            SetTableEntries(
                collection.GetTable("en") as StringTable,
                entries,
                false);
            SetTableEntries(
                collection.GetTable("it") as StringTable,
                entries,
                true);
        }

        private static void SetTableEntries(
            StringTable table,
            IReadOnlyDictionary<string, LocalizedPair> entries,
            bool italian)
        {
            if (table == null)
            {
                throw new MissingReferenceException(
                    "Localization table is missing.");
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

        private static LocalizedPair Pair(
            string english,
            string italian)
        {
            return new LocalizedPair(english, italian);
        }

        private static void EnsureFolder(
            string parent,
            string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private readonly struct LocalizedPair
        {
            public LocalizedPair(string english, string italian)
            {
                English = english;
                Italian = italian;
            }

            public string English { get; }
            public string Italian { get; }
        }
    }
}
