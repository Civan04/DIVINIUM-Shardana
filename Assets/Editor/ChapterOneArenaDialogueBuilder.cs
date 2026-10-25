using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneArenaDialogueBuilder
    {
        public const string Folder = "Assets/Dialogue/Chapter01/Data/";
        public const string StoryFolder = "Assets/GameData/Story/Chapter01/";
        public const string BackgroundPath = "Assets/Art/Story/Chapter01/Pact/PactUnderwater.png";
        public static readonly string[] Introduction = {
            "Cittadini di Atlantide, vi do il benvenuto alla duecentoquarantasettesima Ordalia della Concordia.",
            "Ancora una volta, la nostra citt\u00e0 si riunisce per custodire la pace che ci \u00e8 stata affidata.",
            "Il tributo \u00e8 pronto. Che affronti la prova con fermezza, per il bene di Atlantide.",
            "Che la Concordia continui a proteggerci. La prova abbia inizio."
        };
        public static readonly string[] Pact = {
            "Questa arena non deve essere la tua tomba.", "Chi parla?",
            "Non cercarmi sugli spalti. Esiste una vista oltre gli occhi. Posso concedertela.",
            "Pu\u00f2 farmi uscire da qui?", "Pu\u00f2 mostrarti ci\u00f2 che ora ti \u00e8 nascosto. Ma la via dovrai aprirla tu.",
            "Che cosa devo fare?", "Accetta il patto, e ti dar\u00f2 il potere di tentare.", "Accetto."
        };
        public static readonly string[] Court = {
            "Guardie, riprendete il fuggitivo. Lo voglio vivo.",
            "Forse potremmo invitarlo a risalire. Spiegargli che c'\u00e8 stato un malinteso\u2026",
            "Si \u00e8 gettato sotto l'arena, Chamuel. Le sue intenzioni mi sembrano piuttosto chiare."
        };

        public static void ApplyFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var importer = (TextureImporter)AssetImporter.GetAtPath(BackgroundPath);
            if (importer == null) throw new InvalidOperationException("Missing generated Pact proposal.");
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            var cleito = Profile("Cleito", "cleito", "Cleito");
            var caliel = Profile("Caliel", "caliel", "Caliel");
            var chamuel = Profile("Chamuel", "chamuel", "Chamuel");
            var voice = Profile("UnknownVoice", "unknown_voice", "Voce sconosciuta");
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset");
            var intro = Load<StorySequenceDefinition>(StoryFolder + "Sequences/ArenaIntroduction.asset");
            if (string.IsNullOrEmpty(intro.SequenceId)) intro.Configure(ArenaOpeningDirector.IntroductionId,
                Text("arena.introduction.title", "L'Ordalia della Concordia"), new StoryConditionSet(), false, null,
                Array.Empty<string>(), Array.Empty<StoryQuestStateEffect>(), "", false, TimeOfDayPhase.Night,
                StoryWeatherEffect.NoChange, "", "", true);
            Conversation("ArenaIntroduction", "arena.introduction", Introduction, _ => cleito, _ => DialogueEmotion.Neutral, null, null, intro);
            Conversation("ArenaPact", "arena.pact", Pact, i => i % 2 == 0 ? voice : kaelo,
                i => i == 1 ? DialogueEmotion.Surprised : DialogueEmotion.Neutral, kaelo,
                AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath), Load<StorySequenceDefinition>(StoryFolder + "Sequences/ArenaPact.asset"));
            var fall = Load<StorySequenceDefinition>(StoryFolder + "Sequences/ArenaPactAndFall.asset");
            var court = Conversation("ArenaCourt", "arena.court", Court, i => i == 0 ? cleito : i == 1 ? chamuel : caliel,
                i => i == 0 ? DialogueEmotion.Angry : i == 1 ? DialogueEmotion.Surprised : DialogueEmotion.Neutral, null, null, fall);
            court.ConfigureBlackBackdrop(true); fall.ConfigureTransitionStyle(LoadingTransitionStyle.Cinematic);
            EditorUtility.SetDirty(court); EditorUtility.SetDirty(fall);
            var chapter = Load<StoryChapterDefinition>(StoryFolder + "Chapter01_EscapeFromAtlantis.asset");
            if (!chapter.Sequences.Contains(intro))
            {
                var serialized = new SerializedObject(chapter); var entries = serialized.FindProperty("sequences");
                entries.InsertArrayElementAtIndex(entries.arraySize); entries.GetArrayElementAtIndex(entries.arraySize - 1).objectReferenceValue = intro;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            PatchDialogueView(); PatchScene(); AssetDatabase.SaveAssets();
            Debug.Log("ARENA DIALOGUES PATCHED: anonymous tribute, eight Pact lines, three Court voices, emotions, automatic approach and cinematic Veins handoff; existing combat rules and full recovery preserved.");
            EditorApplication.Exit(0);
        }

        private static DialogueAsset Conversation(string name, string key, string[] lines, Func<int, DialogueSpeakerProfile> speaker,
            Func<int, DialogueEmotion> emotion, DialogueSpeakerProfile protagonist, Sprite background, StorySequenceDefinition sequence)
        {
            var conversation = Load<DialogueAsset>(Folder + name + ".asset");
            var nodes = new List<DialogueNodeData>();
            for (int i = 0; i < lines.Length; i++)
            {
                string entry = key + "." + (i + 1).ToString("00");
                var text = new LocalizedDialogueText(); text.Configure(entry, lines[i], lines[i], "UI_Story");
                ChapterOneOpeningContentBuilder.AddText("UI_Story", entry, lines[i], lines[i]);
                nodes.Add(new DialogueNodeData { nodeId = "line_" + i, type = DialogueNodeType.Line, speaker = speaker(i),
                    speakerEmotion = emotion(i), protagonistEmotion = i == 0 ? DialogueEmotion.Surprised : DialogueEmotion.Neutral,
                    innerThought = speaker(i).SpeakerId == "unknown_voice", text = text,
                    nextNodeId = i == lines.Length - 1 ? "end" : "line_" + (i + 1), minimumAdvanceDelay = .12f, autoAdvanceDelay = 2.5f });
            }
            nodes.Add(new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End });
            conversation.Configure(sequence.SequenceId, DialoguePresentationMode.VisualNovel, protagonist, background, "line_0", nodes);
            sequence.ConfigureDialogue(conversation); EditorUtility.SetDirty(sequence); EditorUtility.SetDirty(conversation);
            return conversation;
        }

        private static DialogueSpeakerProfile Profile(string filename, string id, string name)
        {
            var profile = Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/" + filename + ".asset");
            var text = new LocalizedDialogueText(); text.Configure("arena.speaker." + id, name, name, "UI_Story");
            profile.Configure(id, false, text, profile.GetPortrait(DialogueEmotion.Neutral));
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "arena.speaker." + id, name, name);
            EditorUtility.SetDirty(profile); return profile;
        }

        private static void PatchDialogueView()
        {
            const string path = "Assets/Prefabs/UI/DialogueSystem.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponentInChildren<DialogueView>(true);
                var parent = view.Canvas.transform;
                var content = parent.Find("Presentation Content") as RectTransform;
                if (content == null)
                {
                    content = new GameObject("Presentation Content", typeof(RectTransform)).GetComponent<RectTransform>();
                    content.SetParent(parent, false); content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one;
                    content.offsetMin = content.offsetMax = Vector2.zero;
                    foreach (var child in parent.Cast<Transform>().ToArray())
                        if (child != content && child != view.VisualNovelRoot.transform) child.SetParent(content, false);
                }
                var data = new SerializedObject(view); data.FindProperty("presentationContent").objectReferenceValue = content.gameObject;
                data.FindProperty("sceneShade").objectReferenceValue = view.VisualNovelRoot.transform.Find("Scene Shade").gameObject;
                data.ApplyModifiedPropertiesWithoutUndo();
                var fit = view.BackgroundImage.GetComponent<AspectRatioFitter>() ?? view.BackgroundImage.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void PatchScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var flow = nodes.Select(n => n.GetComponent<StoryFlowController>()).First(c => c != null);
            var player = nodes.Select(n => n.GetComponent<PlayerMotor>()).First(c => c != null);
            const string cameraPath = "Assets/Gameplay/Prototype/Camera_ArenaIntroduction.asset";
            var cameraProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(cameraPath);
            if (cameraProfile == null)
            {
                cameraProfile = ScriptableObject.CreateInstance<CameraProfile>();
                cameraProfile.Configure(new Vector3(5.5f, 4.5f, -6.5f), new Vector3(0, 1.1f, 1f), 55f);
                AssetDatabase.CreateAsset(cameraProfile, cameraPath);
                var camera = nodes.Select(n => n.GetComponent<ZoneCameraController>()).First(c => c != null);
                var cameraData = new SerializedObject(camera);
                cameraData.FindProperty("defaultProfile").objectReferenceValue = cameraProfile;
                cameraData.ApplyModifiedPropertiesWithoutUndo();
            }
            var actor = nodes.Select(n => n.GetComponent<WorldEncounterActor>()).First(c => c != null);
            var root = nodes.FirstOrDefault(n => n.name == "Arena Opening") ?? new GameObject("Arena Opening").transform;
            var destination = root.Find("Warrior At Kaelo") ?? new GameObject("Warrior At Kaelo").transform;
            if (destination.parent == null) { destination.SetParent(root, false); destination.position = player.transform.position + Vector3.forward * 1.8f; }
            var approach = root.GetComponent<StoryActorApproach>() ?? root.gameObject.AddComponent<StoryActorApproach>();
            approach.Configure(actor.transform, destination);
            var data = new SerializedObject(actor);
            var entries = data.FindProperty("activationConditions").FindPropertyRelative("conditions");
            if (!Enumerable.Range(0, entries.arraySize).Any(i => entries.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue == ArenaOpeningDirector.IntroductionId))
            {
                entries.InsertArrayElementAtIndex(entries.arraySize);
                var entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("kind").enumValueIndex = (int)StoryConditionKind.StorySequenceCompleted;
                entry.FindPropertyRelative("key").stringValue = ArenaOpeningDirector.IntroductionId;
                entry.FindPropertyRelative("negate").boolValue = false; data.ApplyModifiedPropertiesWithoutUndo();
            }
            var presenter = actor.GetComponentInChildren<PlayerSpritePresenter>();
            if (presenter != null)
            {
                data = new SerializedObject(presenter); data.FindProperty("sceneMotionSource").objectReferenceValue = actor.transform;
                data.FindProperty("useUnscaledSceneTime").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
            }
            var stone = nodes.First(n => n.name == "Ritual Stone");
            var edge = root.Find("Jump Edge") ?? new GameObject("Jump Edge").transform;
            if (edge.parent == null) { edge.SetParent(root, false); edge.position = stone.position + Vector3.left * 1.3f; edge.rotation = Quaternion.LookRotation(Vector3.right); }
            var director = root.GetComponent<ArenaOpeningDirector>() ?? root.gameObject.AddComponent<ArenaOpeningDirector>();
            director.Configure(flow, player, actor, approach, edge, stone.gameObject, null);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Arena staging.");
        }

        private static LocalizedGameText Text(string key, string value)
        { var text = new LocalizedGameText(); text.Configure(key, value, value, "UI_Story"); return text; }
        private static T Load<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
    }
}
