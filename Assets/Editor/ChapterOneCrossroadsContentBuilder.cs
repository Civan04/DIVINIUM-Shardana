using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneCrossroadsContentBuilder
    {
        public const string FlockId = "gf01_crossroads_flock";
        public const string SightId = "gf01_house_sighted";
        public const string DiscoveryId = "gf01_sa_domu_discovery";
        public const string ObjectiveId = "gf01_find_shelter";
        public const string Folder = "Assets/Dialogue/Chapter01/Data/";
        public const string ReturnArrival = "crossroads_from_house";
        public const string RootName = "Crocevia e Sentiero degli Stagni - ND_C1_017";
        public const string CameraPath = "Assets/GameData/Story/Chapter01/CrossroadsCamera.asset";
        public static readonly string[] Lines = {
            "È tutta occupata?", "La strada, sì. E non credo che il gregge abbia fretta.",
            "Nemmeno io, se troviamo dove sederci.", "C'è una casa, verso lo stagno.", "Andiamo a vedere.",
            "C'è qualcuno?", "Non sembra abitata.", "Sai di chi è?", "No.", "Fermiamoci. Senza spostare più del necessario."
        };

        public static void ApplyInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Jonah.asset");
            if (kaelo == null || jonah == null) throw new InvalidOperationException("Missing existing speakers.");
            var flock = Conversation(FlockId, 1, 3, new[] { kaelo, jonah, kaelo });
            var sight = Conversation(SightId, 4, 2, new[] { jonah, kaelo });
            var discovery = Conversation(DiscoveryId, 6, 5, new[] { kaelo, jonah, kaelo, jonah, kaelo });
            discovery.Nodes.Single(node => node.type == DialogueNodeType.Line && node.nodeId == "TXT_ND_C1_017_06").minimumAdvanceDelay = 0.7f;
            discovery.Nodes.Single(node => node.type == DialogueNodeType.End).events.Add(new DialogueEventData {
                eventId = "gf01.sa_domu.discovery", type = DialogueEventType.UnlockFlag, key = GameProgressFlags.SaDomuFound
            });
            discovery.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_017_UI_04", "Sa domu de Mari Ermi") });
            var objective = Description(ObjectiveId, "TXT_ND_C1_017_UI_03", "Cerca un riparo presso lo stagno.");
            var closed = Description("gf01_maimoni_closed", "TXT_ND_C1_017_UI_02", "La strada per Maimoni è chiusa. Da qui non si può proseguire.");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter01/AtlantisStone.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter01/WeatheredWood.mat");
            var water = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter01/VeinsWater.mat");
            var wool = new Material(stone) { name = "Gregge provvisorio", color = new Color(0.87f, 0.85f, 0.76f) };
            const string woolPath = "Assets/Materials/Chapter01/FlockPrototype.mat";
            if (AssetDatabase.LoadMainAssetAtPath(woolPath) != null) throw new InvalidOperationException("Inspect existing flock material.");
            AssetDatabase.CreateAsset(wool, woolPath);

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = Nodes(scene);
            if (nodes.Any(node => node.name == RootName)) throw new InvalidOperationException("Inspect the existing route instead of rebuilding it.");
            var world = nodes.Single(node => node.name == "Veins Greybox");
            var root = Child(world, RootName, Vector3.zero);
            // Extend the existing exterior without touching the irreversible rear boundary or panorama.
            var oldLimit = nodes.Single(node => node.name == "Limite del primo spazio esterno");
            UnityEngine.Object.DestroyImmediate(oldLimit.gameObject);
            nodes = nodes.Where(node => node != null).ToArray();
            Box(root, "Sentiero dopo le Bocche", new Vector3(0f, -0.25f, 43f), new Vector3(13f, 0.5f, 6f), stone);
            Box(root, "Sentiero degli Stagni", new Vector3(-16f, -0.25f, 46f), new Vector3(54f, 0.5f, 6f), stone);
            Box(root, "Diramazione Salinas", new Vector3(-18f, -0.25f, 52f), new Vector3(6f, 0.5f, 12f), stone);
            Boundary(root, "Margine sud occidentale", new Vector3(-24f, 1f, 42.9f), new Vector3(38f, 2f, 0.25f));
            Boundary(root, "Margine sud orientale", new Vector3(8f, 1f, 42.9f), new Vector3(6f, 2f, 0.25f));
            Boundary(root, "Margine nord occidentale", new Vector3(-32f, 1f, 49.1f), new Vector3(22f, 2f, 0.25f));
            Boundary(root, "Margine nord orientale", new Vector3(-2f, 1f, 49.1f), new Vector3(26f, 2f, 0.25f));
            Boundary(root, "Margine ovest Salinas", new Vector3(-21.1f, 1f, 53.5f), new Vector3(0.25f, 2f, 9f));
            Boundary(root, "Margine est Salinas", new Vector3(-14.9f, 1f, 53.5f), new Vector3(0.25f, 2f, 9f));
            Boundary(root, "Confine futuro raccordo C2", new Vector3(-18f, 1f, 57.9f), new Vector3(6.2f, 2f, 0.25f));
            Boundary(root, "Margine ovest stagno", new Vector3(-43f, 1f, 46f), new Vector3(0.25f, 2f, 6.2f));
            Boundary(root, "Margine est Maimoni", new Vector3(10.9f, 1f, 46f), new Vector3(0.25f, 2f, 6.2f));
            var logoGate = Child(root, "Passaggio dopo il titolo", new Vector3(0f, 0f, 40.1f));
            Gate(logoGate, "gf01_after_logo", "Sentiero degli Stagni", "", Conditions(Flag(GameProgressFlags.LogoShown)), new Vector3(13f, 3f, 0.2f));
            Trigger(root, "Obiettivo riparo", new Vector3(0f, 0f, 41.7f), new Vector3(13f, 2f, 1f), objective, BeforeHouse());
            var flockRoot = Child(root, "Gregge sulla strada per Salinas", new Vector3(-18f, 0f, 54f));
            var flockVisual = Child(flockRoot, "Pecore - prototipo visibile", Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                var sheep = Child(flockVisual, "Pecora " + (i + 1), new Vector3((i - 2) * 1.1f, 0f, i % 2 * 0.4f));
                Box(sheep, "Corpo", new Vector3(0f, 0.65f, 0f), new Vector3(0.75f, 0.7f, 0.9f), wool, false);
                Box(sheep, "Testa", new Vector3(0f, 0.8f, -0.5f), new Vector3(0.35f, 0.4f, 0.35f), wood, false);
                for (int leg = 0; leg < 4; leg++) Box(sheep, "Zampa " + leg,
                    new Vector3(leg % 2 == 0 ? -0.25f : 0.25f, 0.2f, leg < 2 ? -0.3f : 0.3f), new Vector3(0.12f, 0.4f, 0.12f), wood, false);
            }
            Gate(flockRoot, "gf01_salinas_flock", "Strada per Salinas", "Il gregge occupa il passaggio per Salinas. Per ora non si passa.",
                Conditions(Flag(GameProgressFlags.SalinasRouteOpen)), new Vector3(6.2f, 3f, 0.5f), flockVisual.gameObject);
            Trigger(root, "Dialogo davanti al gregge", new Vector3(-18f, 0f, 52f), new Vector3(6f, 2f, 0.8f), flock,
                Conditions(Flag(GameProgressFlags.LogoShown), Flag(GameProgressFlags.SaDomuFound, true), Flag(GameProgressFlags.SalinasRouteOpen, true)), true);
            var maimoni = Child(root, "Strada per Maimoni chiusa", new Vector3(8f, 0f, 46f));
            Box(maimoni, "Chiusura del passaggio", new Vector3(0f, 0.55f, 0f), new Vector3(0.35f, 1.1f, 6.2f), wood);
            maimoni.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.4f, 2.5f, 6.2f);
            maimoni.gameObject.AddComponent<NpcDialogueInteractable>().Configure(closed, maimoni, Text("gf01.maimoni.inspect", "Esamina strada per Maimoni"));
            Trigger(root, "Casa avvistata", new Vector3(-29f, 0f, 46f), new Vector3(0.8f, 2f, 6f), sight, BeforeHouse(), true);
            var house = Child(root, "Casa sullo stagno - esterno provvisorio", new Vector3(-40f, 0f, 46f));
            Box(house, "Parete di fondo", new Vector3(-2f, 1.3f, 0f), new Vector3(0.35f, 2.6f, 5f), stone);
            Box(house, "Parete laterale sud", new Vector3(0f, 1.3f, -2.5f), new Vector3(4f, 2.6f, 0.35f), stone);
            Box(house, "Parete laterale nord", new Vector3(0f, 1.3f, 2.5f), new Vector3(4f, 2.6f, 0.35f), stone);
            Box(root, "Stagno presso il sentiero", new Vector3(-34f, -0.4f, 39f), new Vector3(18f, 0.1f, 7f), water, false);
            var entry = Child(root, "Ingresso a Sa domu", new Vector3(-38f, 0f, 46f));
            entry.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.4f, 2f, 2f);
            entry.gameObject.AddComponent<StorySceneExitInteractable>().Configure("gf01_to_sa_domu", GameText("gf01.house.destination", "Casa presso lo stagno"),
                new LocalizedGameText(), Conditions(Flag(GameProgressFlags.LogoShown)), ChapterOneContentBuilder.SaDomuSceneName,
                "sa_domu_entry", true, entry, nodes.Select(node => node.GetComponent<GameSaveSession>()).Single(value => value != null));
            var returnPoint = Child(root, "Arrivo dal rifugio", new Vector3(-36f, 0f, 46f));
            returnPoint.gameObject.AddComponent<SceneArrivalPoint>().Configure(ReturnArrival, GameText("gf01.crossroads.location", "Sentiero degli Stagni"));
            var area = AssetDatabase.LoadAssetAtPath<MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Veins.asset");
            var areaData = new SerializedObject(area);
            areaData.FindProperty("worldBounds").boundsValue = new Bounds(new Vector3(-16f, 0f, 17f), new Vector3(56f, 8f, 84f));
            areaData.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(area);
            ConfigureCamera(root, nodes);
            Save(scene);

            scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity");
            nodes = Nodes(scene); world = nodes.Single(node => node.name == "Sa Domu Greybox");
            if (nodes.Any(node => node.GetComponent<WorldDialogueTrigger>()?.Dialogue?.ConversationId == DiscoveryId))
                throw new InvalidOperationException("Inspect existing house discovery.");
            // Legacy evening/rest must not run before the separate habitation package.
            foreach (var node in nodes)
            {
                var npc = node.GetComponent<NpcDialogueInteractable>();
                if (npc?.DefaultDialogue?.ConversationId == ChapterOneContentBuilder.SaDomuEveningDialogueId)
                {
                    npc.enabled = false;
                    npc.gameObject.SetActive(false);
                }
                var rest = node.GetComponent<WorldRestSiteInteractable>();
                if (rest?.RestSiteId == "gf01_sa_domu_rest") rest.enabled = false;
                var poi = node.GetComponent<WorldPointOfInterestInteractable>();
                if (poi?.PointOfInterestId == "gf01_sa_domu_house") poi.enabled = false;
            }
            nodes.Single(node => node.GetComponent<SceneArrivalPoint>()?.ArrivalId == "sa_domu_entry").position = new Vector3(3f, 0f, -4f);
            Trigger(world, "Soglia della casa - scoperta", new Vector3(3f, 0f, -1.5f), new Vector3(8f, 2f, 1f), discovery, BeforeHouse(), true);
            var exit = Child(world, "Ritorno al Sentiero degli Stagni", new Vector3(3f, 0f, -7f));
            exit.gameObject.AddComponent<BoxCollider>().size = new Vector3(2f, 2f, 0.3f);
            exit.gameObject.AddComponent<StorySceneExitInteractable>().Configure("gf01_house_to_crossroads", GameText("gf01.crossroads.location", "Sentiero degli Stagni"),
                new LocalizedGameText(), Conditions(Flag(GameProgressFlags.LogoShown)), ChapterOneContentBuilder.VeinsSceneName,
                ReturnArrival, true, exit, nodes.Select(node => node.GetComponent<GameSaveSession>()).Single(value => value != null));
            Save(scene);
            Debug.Log("ND_C1_017 route, independent inspections and durable house discovery installed; no heal, reward, evening or C2 travel.");
        }

        public static void ApplyCameraInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = Nodes(scene); ConfigureCamera(nodes.Single(node => node.name == RootName), nodes); Save(scene);
        }

        private static void ConfigureCamera(Transform root, Transform[] nodes)
        {
            if (AssetDatabase.LoadMainAssetAtPath(CameraPath) != null) throw new InvalidOperationException("Inspect existing crossroads camera.");
            var profile = ScriptableObject.CreateInstance<CameraProfile>(); AssetDatabase.CreateAsset(profile, CameraPath);
            profile.Configure(new Vector3(6f, 6f, -7f), new Vector3(-2f, 1.1f, 0f), 65f, 3f, 3f); EditorUtility.SetDirty(profile);
            var zone = Child(root, "Camera del Sentiero degli Stagni", new Vector3(-16f, 1f, 46f));
            var collider = zone.gameObject.AddComponent<BoxCollider>(); collider.isTrigger = true; collider.size = new Vector3(54f, 4f, 8f);
            zone.gameObject.AddComponent<CameraZone>().Configure(profile, nodes.Select(node => node.GetComponent<ZoneCameraController>()).Single(value => value != null), 80);
        }

        private static Transform[] Nodes(UnityEngine.SceneManagement.Scene scene) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        private static void Save(UnityEngine.SceneManagement.Scene scene)
        {
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save crossroads patch.");
        }
        public static StoryCondition Flag(string key, bool negate = false)
        {
            var value = new StoryCondition(); value.Configure(StoryConditionKind.ProgressFlag, key, configuredNegate: negate); return value;
        }
        public static StoryConditionSet Conditions(params StoryCondition[] values)
        {
            var result = new StoryConditionSet(); result.Configure(StoryConditionMatchMode.All, values); return result;
        }
        private static StoryConditionSet BeforeHouse() => Conditions(Flag(GameProgressFlags.LogoShown), Flag(GameProgressFlags.SaDomuFound, true));
        private static DialogueAsset Conversation(string id, int first, int count, DialogueSpeakerProfile[] speakers)
        {
            var nodes = new List<DialogueNodeData>();
            for (int i = 0; i < count; i++) nodes.Add(new DialogueNodeData {
                nodeId = "TXT_ND_C1_017_" + (first + i).ToString("00"), type = DialogueNodeType.Line,
                speaker = speakers[i], text = Text("TXT_ND_C1_017_" + (first + i).ToString("00"), Lines[first + i - 1]),
                nextNodeId = i == count - 1 ? "end" : "TXT_ND_C1_017_" + (first + i + 1).ToString("00"), autoAdvanceDelay = 2.5f
            });
            nodes.Add(new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End });
            var path = Folder + id + ".asset";
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException("Asset already exists: " + path);
            var asset = ScriptableObject.CreateInstance<DialogueAsset>(); AssetDatabase.CreateAsset(asset, path);
            asset.Configure(id, DialoguePresentationMode.Standard,
                AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset"), null, nodes[0].nodeId, nodes);
            EditorUtility.SetDirty(asset); return asset;
        }
        private static DialogueAsset Description(string id, string key, string line)
        {
            var asset = Conversation(id, 1, 1, new DialogueSpeakerProfile[] { null });
            asset.Nodes[0].nodeId = key; asset.Nodes[0].text = Text(key, line);
            asset.Configure(id, DialoguePresentationMode.Standard, null, null, key, asset.Nodes.ToList()); return asset;
        }
        private static LocalizedDialogueText Text(string key, string line)
        {
            ChapterOneOpeningContentBuilder.AddText("Dialogue", key, line, line);
            var value = new LocalizedDialogueText(); value.Configure(key, line, line); return value;
        }
        private static LocalizedGameText GameText(string key, string line)
        {
            ChapterOneOpeningContentBuilder.AddText("UI_Story", key, line, line);
            var value = new LocalizedGameText(); value.Configure(key, line, line, "UI_Story"); return value;
        }
        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform; node.SetParent(parent, false); node.localPosition = position; return node;
        }
        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool collision = true)
        {
            var node = GameObject.CreatePrimitive(PrimitiveType.Cube); node.name = name; node.transform.SetParent(parent, false);
            node.transform.localPosition = position; node.transform.localScale = size; node.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) UnityEngine.Object.DestroyImmediate(node.GetComponent<Collider>()); return node;
        }
        private static void Boundary(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var node = Child(parent, name, position); node.gameObject.layer = 2; node.gameObject.AddComponent<BoxCollider>().size = size;
        }
        private static void Gate(Transform root, string id, string label, string locked, StoryConditionSet conditions,
            Vector3 size, GameObject visual = null)
        {
            var collider = root.gameObject.AddComponent<BoxCollider>(); collider.center = Vector3.up; collider.size = size;
            root.gameObject.AddComponent<StoryRouteGateInteractable>().Configure(id, GameText(id + ".name", label),
                GameText(id == "gf01_salinas_flock" ? "TXT_ND_C1_017_UI_01" : id + ".locked", locked), conditions,
                root, visual, null, new Collider[] { collider }, Array.Empty<Collider>());
        }
        private static void Trigger(Transform parent, string name, Vector3 position, Vector3 size,
            DialogueAsset dialogue, StoryConditionSet conditions, bool companion = false)
        {
            var root = Child(parent, name, position); var collider = root.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger = true; collider.center = Vector3.up; collider.size = size;
            GameObject visual = null;
            if (companion)
            {
                visual = new GameObject("Jonah - presenza di scena provvisoria"); visual.transform.SetParent(root, false);
                visual.transform.localPosition = new Vector3(1.2f, 1.1f, 0.5f);
                var renderer = visual.AddComponent<SpriteRenderer>(); renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Kaelo/kaelo_idle_fronte.png");
                renderer.color = new Color(0.75f, 0.62f, 0.48f);
                visual.AddComponent<PlayerSpritePresenter>().Configure(null, renderer, visual.transform); visual.SetActive(false);
            }
            root.gameObject.AddComponent<WorldDialogueTrigger>().Configure(dialogue, conditions, visual);
        }
    }
}
