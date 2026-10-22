using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class ChapterOnePanoramaContentBuilder
    {
        public const string DialogueId = "gf01_bocche_dawn";
        public const string LogoSequenceId = "gf01_bocche_logo";
        public const string DialoguePath = "Assets/Dialogue/Chapter01/Data/BoccheDawn.asset";
        public const string LogoPath = "Assets/GameData/Story/Chapter01/Sequences/BoccheLogo.asset";
        public const string SlideshowPath = "Assets/GameData/Story/Chapter01/Slideshows/BoccheLogo.asset";
        public const string CameraPath = "Assets/GameData/Story/Chapter01/BocchePanoramaCamera.asset";
        public static readonly string[] Lines = {
            "È già mattina?", "Sta sorgendo il sole.", "Pensavo che non sarei più uscito.", "E invece eccoci."
        };

        public static void ApplyInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            if (nodes.Any(node => node.GetComponent<WorldStoryPresentation>() != null))
                throw new InvalidOperationException("Inspect the existing panorama instead of rebuilding it.");
            var flow = nodes.Select(node => node.GetComponent<StoryFlowController>()).Single(value => value != null);
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Jonah.asset");
            var logo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Logos/Divinium Shardana Text Logo.png");
            if (logo == null || kaelo == null || jonah == null) throw new InvalidOperationException("Missing existing logo or speakers.");
            var slide = new NarrativeSlide();
            slide.Configure(logo, StoryText("gf01.logo.title", "DIVINIUM: SHARDANA"), new LocalizedGameText(), 0.6f);
            var slideshow = Create<NarrativeSlideshowDefinition>(SlideshowPath);
            slideshow.Configure(LogoSequenceId, true, new[] { slide }); slideshow.ConfigureWorldOverlay(true);
            var sequence = Create<StorySequenceDefinition>(LogoPath);
            var requirements = new StoryConditionSet();
            requirements.Configure(StoryConditionMatchMode.All, new[] {
                Condition(StoryConditionKind.ProgressFlag, GameProgressFlags.VeinsCleared),
                Condition(StoryConditionKind.DialogueCompleted, DialogueId)
            });
            sequence.Configure(LogoSequenceId, StoryText("gf01.logo.title", "DIVINIUM: SHARDANA"), requirements, false,
                slideshow, new[] { GameProgressFlags.LogoShown }, Array.Empty<StoryQuestStateEffect>(), "", false,
                DiviniumShardana.World.TimeOfDayPhase.Dawn, StoryWeatherEffect.NoChange, "", "", true);
            var dialogue = Create<DialogueAsset>(DialoguePath);
            var dialogueNodes = new List<DialogueNodeData> {
                new DialogueNodeData { nodeId = "TXT_ND_C1_016_DESC_01", type = DialogueNodeType.Line,
                    text = DialogueText("TXT_ND_C1_016_DESC_01", "All'alba, Kaelo e Jonah sono fuori dalle Bocche. Atlantide si staglia in lontananza."),
                    nextNodeId = "TXT_ND_C1_016_01", autoAdvanceDelay = 3f }
            };
            for (int i = 0; i < Lines.Length; i++)
            {
                string id = "TXT_ND_C1_016_" + (i + 1).ToString("00");
                dialogueNodes.Add(new DialogueNodeData { nodeId = id, type = DialogueNodeType.Line,
                    speaker = i % 2 == 0 ? kaelo : jonah, text = DialogueText(id, Lines[i]),
                    nextNodeId = i == Lines.Length - 1 ? "end" : "TXT_ND_C1_016_" + (i + 2).ToString("00"),
                    autoAdvanceDelay = i == 1 ? 3.2f : 2.2f,
                    minimumAdvanceDelay = i == 1 ? 0.6f : 0f });
            }
            dialogueNodes.Add(new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End });
            dialogue.Configure(DialogueId, DialoguePresentationMode.Standard, kaelo, null, dialogueNodes[0].nodeId, dialogueNodes);
            var chapter = flow.Chapters.Single(value => value.FindSequence(ChapterOneContentBuilder.VeinsExitSequenceId) != null);
            chapter.Configure(chapter.ChapterId, chapter.ChapterNumber, chapter.DisplayName, chapter.Description,
                chapter.Sequences.Concat(new[] { sequence }).ToArray());
            foreach (var asset in new UnityEngine.Object[] { slideshow, sequence, dialogue, chapter }) EditorUtility.SetDirty(asset);

            ConfigureOverlayPrefab();
            var world = nodes.Single(node => node.name == "Veins Greybox");
            var root = new GameObject("Panorama delle Bocche - ND_C1_016"); root.transform.SetParent(world, false);
            var companion = new GameObject("Jonah - sprite provvisorio della scena"); companion.transform.SetParent(root.transform, false);
            companion.transform.localPosition = new Vector3(1.5f, 1.1f, 38.8f);
            var renderer = companion.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Kaelo/kaelo_idle_fronte.png");
            renderer.color = new Color(0.75f, 0.62f, 0.48f, 1f);
            companion.AddComponent<PlayerSpritePresenter>().Configure(null, renderer, companion.transform);
            companion.SetActive(false);
            root.AddComponent<WorldStoryPresentation>().Configure(GameProgressFlags.VeinsCleared, GameProgressFlags.LogoShown,
                dialogue, sequence, companion, HudRoots(nodes));
            var profile = Create<CameraProfile>(CameraPath);
            profile.Configure(new Vector3(0f, 2.8f, -2.4f), new Vector3(0f, 0f, 6.6f), 80f, 2f, 2f);
            EditorUtility.SetDirty(profile);
            var zoneRoot = new GameObject("Camera panoramica esterna"); zoneRoot.transform.SetParent(root.transform, false);
            zoneRoot.transform.localPosition = new Vector3(0f, 1f, 37.7f);
            var collider = zoneRoot.AddComponent<BoxCollider>(); collider.isTrigger = true; collider.size = new Vector3(14f, 4f, 4.2f);
            zoneRoot.AddComponent<CameraZone>().Configure(profile,
                nodes.Select(node => node.GetComponent<ZoneCameraController>()).Single(value => value != null), 100);
            ConfigureExteriorStaging(nodes);
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter01/AtlantisStone.mat");
            var water = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter01/VeinsWater.mat");
            Box(root.transform, "Mare distante - fondale provvisorio", new Vector3(0f, -0.45f, 83f), new Vector3(170f, 0.15f, 80f), water);
            Box(root.transform, "Atlantide lontana - mura provvisorie", new Vector3(0f, 2f, 110f), new Vector3(110f, 5f, 3f), stone);
            for (int i = 0; i < 9; i++)
                Box(root.transform, "Atlantide - volume " + (i + 1), new Vector3((i - 4) * 10f, 6f + i % 3 * 2f, 119f + i % 2 * 7f),
                    new Vector3(6f, 12f + i % 3 * 4f, 6f), stone);
            var threshold = nodes.Select(node => node.GetComponent<WorldStoryThreshold>()).Single(value => value != null);
            var thresholdData = new SerializedObject(threshold);
            thresholdData.FindProperty("rewardNoticeHandledFlag").stringValue = GameProgressFlags.SaDomuFound;
            thresholdData.FindProperty("rewardNoticeRequiredFlag").stringValue = GameProgressFlags.LogoShown;
            thresholdData.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save panorama patch.");
            Debug.Log("ND_C1_016 panorama/dialogue/logo installed; no reward, heal, chapter close or scene travel added.");
        }

        public static void ApplyStagingFixInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var presentation = nodes.Select(node => node.GetComponent<WorldStoryPresentation>()).Single(value => value != null);
            presentation.CompanionVisual.transform.localPosition = new Vector3(1.5f, 1.1f, 38.8f);
            presentation.Configure(GameProgressFlags.VeinsCleared, GameProgressFlags.LogoShown, presentation.Dialogue,
                AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(LogoPath), presentation.CompanionVisual, HudRoots(nodes));
            ConfigureExteriorStaging(nodes);
            var profile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraPath);
            profile.Configure(new Vector3(0f, 2.8f, -2.4f), new Vector3(0f, 0f, 6.6f), 80f, 2f, 2f);
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save staging correction.");
        }

        private static GameObject[] HudRoots(Transform[] nodes) => nodes
            .Select(node => node.GetComponent<DiviniumShardana.Mapping.MapView>())
            .Where(view => view != null && view.PresentationMode == DiviniumShardana.Mapping.MapPresentationMode.Minimap)
            .Select(view => view.GetComponentInParent<Canvas>().gameObject).Distinct().ToArray();

        private static void ConfigureExteriorStaging(Transform[] nodes)
        {
            nodes.Single(node => node.GetComponent<SceneArrivalPoint>()?.ArrivalId == ChapterOneVeinsContentBuilder.ExteriorArrivalId)
                .localPosition = new Vector3(0f, 0f, 38.4f);
            // Collision-only limit until the next route package; it must not cover the city or pull the camera forward.
            var boundary = nodes.Single(node => node.name == "Limite del primo spazio esterno");
            boundary.gameObject.layer = 2;
            boundary.GetComponent<Renderer>().enabled = false;
        }

        private static void ConfigureOverlayPrefab()
        {
            const string path = "Assets/Resources/UI/NarrativeSlideshow.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponentInChildren<NarrativeSlideshowView>(true);
                if (view.overlayLogo != null) throw new InvalidOperationException("An overlay is already configured.");
                var image = new GameObject("World Overlay Logo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                image.transform.SetParent(view.slideGroup.transform, false);
                var rect = (RectTransform)image.transform;
                rect.anchorMin = new Vector2(0.2f, 0.72f); rect.anchorMax = new Vector2(0.8f, 0.98f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                view.overlayLogo = image.GetComponent<Image>();
                view.overlayLogo.preserveAspect = true; view.overlayLogo.raycastTarget = false;
                image.SetActive(false);
                view.overlayHiddenGraphics = view.root.GetComponentsInChildren<Graphic>(true).Where(graphic =>
                    graphic != view.overlayLogo && graphic != view.bodyText && graphic != view.subtitleBackground &&
                    !graphic.transform.IsChildOf(view.continueButton.transform) && !graphic.transform.IsChildOf(view.skipButton.transform)).ToArray();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static StoryCondition Condition(StoryConditionKind kind, string id)
        {
            var condition = new StoryCondition(); condition.Configure(kind, id); return condition;
        }
        private static LocalizedGameText StoryText(string key, string line)
        {
            ChapterOneOpeningContentBuilder.AddText("UI_Story", key, line, line);
            var text = new LocalizedGameText(); text.Configure(key, line, line, "UI_Story"); return text;
        }
        private static LocalizedDialogueText DialogueText(string key, string line)
        {
            ChapterOneOpeningContentBuilder.AddText("Dialogue", key, line, line);
            var text = new LocalizedDialogueText(); text.Configure(key, line, line); return text;
        }
        private static T Create<T>(string path) where T : ScriptableObject
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException("Asset already exists: " + path);
            var asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        private static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name;
            box.transform.SetParent(parent, false); box.transform.localPosition = position; box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material; UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
        }
    }
}
