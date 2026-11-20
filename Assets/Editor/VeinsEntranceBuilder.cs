using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsEntranceBuilder
    {
        public const string ScenePath = "Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity";
        public const string ArtPath = "Assets/Art/Environment/Chapter01/Veins";
        public const string Prefabs = "Assets/Prefabs/Environment/Chapter01/Veins";
        public const string RootName = "Ingresso modulare delle Vene";
        public const string SupportId = "gf01_veins_entrance_support";
        public static readonly string[] Models = { "VeinsChannel4", "VeinsSupportBeam", "VeinsBeamCradle" };
        private static readonly List<Object> touched = new List<Object>();

        [Serializable] private sealed class PatchReport { public List<long> allowedOriginalIds = new List<long>(); }

        public static void BuildInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Use the isolated verification project.");
            touched.Clear();
            AssetDatabase.Refresh();
            var stone = AssetDatabase.LoadAssetAtPath<Material>(ChapterOneCellsArtBuilder.Folder + "/VeinsMossStone.mat");
            if (stone == null) throw new InvalidOperationException("Existing shared moss stone is missing.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = nodes.Single(n => n.name == "Veins Greybox");
            if (world.Find(RootName) != null) { Debug.Log("VEINS ENTRANCE: preserving existing Inspector edits."); return; }
            EnsureFolder(Prefabs);
            foreach (string name in Models) Import(name, stone);
            touched.Add(world);
            var root = new GameObject(RootName).transform; root.SetParent(world, false);
            var floor = world.Find("Channel Floor"); touched.Add(floor);
            floor.localPosition = new Vector3(0, -.25f, 5f); floor.localScale = new Vector3(14, .5f, 38f);

            foreach (float x in new[] { 0f, 4f })
                foreach (float z in new[] { -22f, -18f }) Cell("CellsFloor4", root, new Vector3(x, 0, z), stone);
            foreach (float x in new[] { -4f, 0f, 4f }) Cell("CellsFloor4x2", root, new Vector3(x, 0, -15f), stone);
            foreach (float z in new[] { -22f, -18f }) Place("VeinsChannel4", root, new Vector3(-4f, 0, z));
            foreach (float x in new[] { -4f, 0f, 4f }) Cell("CellsWall4", root, new Vector3(x, 0, -24f), stone);
            foreach (float x in new[] { -6.4f, 6.4f })
            {
                foreach (float z in new[] { -22f, -18f }) Cell("CellsWall4", root, new Vector3(x, 0, z), stone, 90);
                Cell("CellsWall2", root, new Vector3(x, 0, -15f), stone, 90);
            }
            foreach (float x in new[] { -4f, 4f }) Cell("CellsWall4", root, new Vector3(x, 0, -16f), stone);
            Cell("CellsPortal4", root, new Vector3(0, 0, -16f), stone);
            ColliderBox(root, "Bordo sicuro del canale", new Vector3(-2.08f, .3f, -20f), new Vector3(.24f, .6f, 8f));
            ColliderBox(root, "Fondo del canale", new Vector3(-4, -.75f, -20), new Vector3(3.4f, .2f, 8));
            var water = GameObject.CreatePrimitive(PrimitiveType.Quad); water.name = "Acqua del bacino";
            water.transform.SetParent(root, false); water.transform.localPosition = new Vector3(-4, -.35f, -20);
            water.transform.localRotation = Quaternion.Euler(90, 0, 0); water.transform.localScale = new Vector3(3.2f, 8f, 1);
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter01/VeinsWater.mat");
            var membrane = world.Find("Water Membrane -18"); if (membrane != null) { touched.Add(membrane.gameObject); membrane.gameObject.SetActive(false); }
            var guide = world.Find("Light Channel -18"); if (guide != null) { touched.Add(guide.gameObject); guide.gameObject.SetActive(false); }
            var partition = nodes.Single(n => n.name == "Rivestimento discontinuo"); touched.Add(partition);
            partition.position = new Vector3(-3.6f, 1.1f, -13.2f);
            partition.localScale = new Vector3(.4f, 2.2f, 2f);
            Light(root, "Riflesso del bacino", new Vector3(-3, 2.3f, -21), new Color(.42f, .68f, .58f), 18f, 10f);
            Light(root, "Luce del varco", new Vector3(2.8f, 2.6f, -17.5f), new Color(.79f, .76f, .59f), 14f, 9f);

            var npc = nodes.Select(n => n.GetComponent<NpcDialogueInteractable>()).Single(n => n != null &&
                n.DefaultDialogue?.ConversationId == ChapterOneContentBuilder.JonahIntroductionDialogueId);
            var presenter = npc.GetComponentInChildren<PlayerSpritePresenter>(true);
            Transform visual = presenter.transform; while (visual.parent != npc.transform) visual = visual.parent;
            touched.Add(npc.gameObject); touched.Add(presenter);
            var handle = PrefabUtility.GetPrefabInstanceHandle(presenter.gameObject); if (handle != null) touched.Add(handle);
            var presenterData = new SerializedObject(presenter);
            presenterData.FindProperty("sceneMotionSource").objectReferenceValue = npc.transform;
            presenterData.FindProperty("useUnscaledSceneTime").boolValue = true;
            presenterData.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.RecordPrefabInstancePropertyModifications(presenter);
            var party = nodes.Select(n => n.GetComponent<PartyRosterComponent>()).Single(n => n != null);
            var leader = nodes.Select(n => n.GetComponent<PlayerMotor>()).Single(n => n != null);
            var progress = nodes.Select(n => n.GetComponent<GameProgressSaveComponent>()).Single(n => n != null);
            var state = nodes.Select(n => n.GetComponent<ExplorationStateSaveComponent>()).Single(n => n != null);
            var follower = npc.gameObject.AddComponent<CompanionFollower>();
            follower.Configure("jonah", party, leader, visual.gameObject, progress, GameProgressFlags.VeinsCleared);

            // Retire only the intermediate static doubles; exterior staging remains outside this package.
            foreach (var proxy in nodes.Where(n => n.position.z < 35f &&
                n.name.StartsWith("Jonah - presenza di scena", StringComparison.Ordinal)))
            {
                touched.Add(proxy.gameObject); proxy.gameObject.SetActive(false);
                foreach (var motion in nodes.Select(n => n.GetComponent<WorldMechanismPresentation>()).Where(m => m != null))
                {
                    var serialized = new SerializedObject(motion); bool changed = false;
                    foreach (string field in new[] { "closedVisuals", "openVisuals" })
                    {
                        var array = serialized.FindProperty(field);
                        for (int i = array.arraySize - 1; i >= 0; i--)
                        {
                            var obj = array.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                            if (obj == null || !obj.transform.IsChildOf(proxy)) continue;
                            array.GetArrayElementAtIndex(i).objectReferenceValue = null; array.DeleteArrayElementAtIndex(i); changed = true;
                        }
                    }
                    if (changed) { touched.Add(motion); serialized.ApplyModifiedPropertiesWithoutUndo(); }
                }
            }

            foreach (float x in new[] { -1.88f, 1.88f }) Place("VeinsBeamCradle", root, new Vector3(x, 0, -16));
            var beam = Place("VeinsSupportBeam", root, new Vector3(0, .9f, -16));
            var blocker = ColliderBox(root, "Blocco della trave", new Vector3(0, 1.25f, -16), new Vector3(3.2f, 2.5f, .6f));
            var condition = new StoryCondition(); condition.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, SupportId);
            var set = new StoryConditionSet(); set.Configure(StoryConditionMatchMode.All, new[] { condition });
            var presentation = root.gameObject.AddComponent<WorldMechanismPresentation>();
            presentation.Configure(set, state, new[] { new MovingMechanismPart { transform = beam,
                closedPosition = beam.localPosition, openPosition = new Vector3(0, 2.7f, -16), blocker = blocker } }, .9f, blockDuringAnimation: true);
            var point = new GameObject("Posizione di Jonah per Sostenere").transform; point.SetParent(root, false); point.localPosition = new Vector3(-1.1f, 0, -17.1f);
            var action = new GameObject("Sostenere la trave"); action.transform.SetParent(root, false); action.transform.localPosition = new Vector3(0, 0, -16.8f);
            var trigger = action.AddComponent<SphereCollider>(); trigger.isTrigger = true; trigger.radius = .45f;
            action.AddComponent<CompanionSupportInteractable>().Configure(follower, state, presentation, point,
                Text("veins.support.prompt", "Sostenere la trave"), Text("veins.support.done", "Trave sostenuta. Il passaggio e libero."),
                Text("veins.support.unavailable", "Serve aiuto e spazio libero accanto alla trave."),
                Text("veins.support.save_failed", "Salvataggio non riuscito. La trave resta sugli appoggi: interagisci di nuovo per riprovare."));

            string profilePath = ArtPath + "/VeinsEntranceCamera.asset";
            var profile = ScriptableObject.CreateInstance<CameraProfile>(); profile.Configure(new Vector3(3.2f, 5.6f, -6.8f), new Vector3(0, 1f, .3f), 55);
            AssetDatabase.CreateAsset(profile, profilePath);
            var zone = new GameObject("Camera ingresso Vene"); zone.transform.SetParent(root, false); zone.transform.localPosition = new Vector3(0, 1.5f, -20f);
            var zoneBox = zone.AddComponent<BoxCollider>(); zoneBox.size = new Vector3(13, 5, 11f); zoneBox.isTrigger = true;
            zone.AddComponent<CameraZone>().Configure(profile, Camera.main.GetComponent<ZoneCameraController>(), 20);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the isolated entrance.");
            var report = new PatchReport();
            foreach (var obj in touched.Where(o => o != null))
            { long id = (long)GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId; if (id != 0 && !report.allowedOriginalIds.Contains(id)) report.allowedOriginalIds.Add(id); }
            File.WriteAllText(Path.GetFullPath("VeinsEntrancePatch.json"), JsonUtility.ToJson(report, true));
            Debug.Log("VEINS ENTRANCE READY: modular basin, same Jonah actor following, stable persisted support; other encounters and story assets retained.");
        }

        private static LocalizedWorldText Text(string key, string line)
        {
            ChapterOneOpeningContentBuilder.AddText("UI_Exploration", key, line, line);
            var text = new LocalizedWorldText(); text.Configure(key, line, line, "UI_Exploration"); return text;
        }
        private static void EnsureFolder(string path)
        { string current = "Assets"; foreach (string p in path.Split('/').Skip(1)) { string next = current + "/" + p; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, p); current = next; } }
        private static void Import(string name, Material material)
        {
            string path = ArtPath + "/Exports/" + name + ".obj";
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path); importer.globalScale = 1;
            importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importAnimation = false;
            importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
            var root = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)); model.transform.SetParent(root.transform, false);
                foreach (var renderer in model.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + name + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }
        private static Transform Place(string name, Transform parent, Vector3 position)
        { var node = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + name + ".prefab")); node.transform.SetParent(parent, false); node.transform.localPosition = position; return node.transform; }
        private static void Cell(string name, Transform parent, Vector3 position, Material material, float yaw = 0)
        {
            var node = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneCellsArtBuilder.Prefabs + "/" + name + ".prefab"));
            node.transform.SetParent(parent, false); node.transform.localPosition = position; node.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var renderer in node.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
        }
        private static BoxCollider ColliderBox(Transform parent, string name, Vector3 center, Vector3 size)
        { var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = center; var c = obj.AddComponent<BoxCollider>(); c.size = size; return c; }
        private static void Light(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        { var node = new GameObject(name); node.transform.SetParent(parent, false); node.transform.localPosition = position; var light = node.AddComponent<Light>(); light.type = LightType.Point; light.color = color; light.intensity = intensity; light.range = range; light.shadows = LightShadows.None; }
    }
}
