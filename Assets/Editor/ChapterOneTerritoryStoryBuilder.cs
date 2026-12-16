using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class ChapterOneTerritoryBuilder
    {
        public const string SceneName = "Chapter01_Territory";
        public const string ScenePath = "Assets/Scenes/Story/Chapter01/" + SceneName + ".unity";
        public const string Data = "Assets/GameData/Story/Chapter01/Territory";
        public const string VillageArrival = "mari_ermi_arrival";
        private const string Veins = "Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity";

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Data); AssetDatabase.Refresh();
                var scene = EditorSceneManager.OpenScene(Veins);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Cannot create campaign territory scene.");
                var nodes = Nodes(scene);
                var player = One<PlayerMotor>(nodes); var party = One<PartyRosterComponent>(nodes);
                var progress = One<GameProgressSaveComponent>(nodes); var session = One<GameSaveSession>(nodes);
                var camera = nodes.Select(n => n.GetComponent<Camera>()).Single(c => c != null && c.CompareTag("MainCamera"));
                var rig = camera.GetComponent<ZoneCameraController>(); var environment = One<WorldEnvironmentController>(nodes);
                var generated = nodes.Single(n => n.name == "Chapter 01 - Generated Content");
                foreach (Transform child in generated.Cast<Transform>().ToArray())
                    if (child.GetComponent<StoryFlowController>() == null) Object.DestroyImmediate(child.gameObject);
                foreach (string name in new[] { "Combat Stage - Vene (editable)", "Veins Music", "Chapter One World Audio" })
                    foreach (var old in scene.GetRootGameObjects().Where(r => r.name == name)) Object.DestroyImmediate(old);
                foreach (var old in nodes.Where(n => n != null).SelectMany(n => n.GetComponents<ChapterOneLegacyExteriorTransfer>())) Object.DestroyImmediate(old);
                foreach (var old in nodes.Where(n => n != null).SelectMany(n => n.GetComponents<ApprovedVeinsLayoutSaveMigration>())) Object.DestroyImmediate(old);

                var study = EditorSceneManager.OpenScene(TerritoryScaleStudyBuilder.ScenePath, OpenSceneMode.Additive);
                var terrain = study.GetRootGameObjects().Single(r => r.GetComponent<TerritoryScaleStudy>() != null);
                var sourcePlayer = terrain.GetComponentInChildren<PlayerMotor>(true);
                var sourceFollower = terrain.GetComponentInChildren<CompanionFollower>(true);
                var sourceParty = terrain.GetComponentInChildren<PartyRosterComponent>(true);
                Object.DestroyImmediate(sourcePlayer.gameObject); Object.DestroyImmediate(sourceFollower.gameObject);
                Object.DestroyImmediate(sourceParty.gameObject); Object.DestroyImmediate(terrain.GetComponent<TerritoryScaleStudy>());
                SceneManager.MoveGameObjectToScene(terrain, scene); terrain.name = "Territorio esterno C1 - geografia e villaggio approvati";
                var sourceCamera = study.GetRootGameObjects().Select(r => r.GetComponent<Camera>()).Single(c => c != null && c.CompareTag("MainCamera"));
                var far = sourceCamera.GetComponentsInChildren<Camera>(true).Single(c => c != sourceCamera);
                far.transform.SetParent(null); SceneManager.MoveGameObjectToScene(far.gameObject, scene); far.transform.SetParent(camera.transform, false);
                var studySun = study.GetRootGameObjects().Select(r => r.GetComponent<Light>()).Single(l => l != null && l.type == LightType.Directional);
                SceneManager.MoveGameObjectToScene(studySun.gameObject, scene);
                EditorSceneManager.CloseScene(study, true); SceneManager.SetActiveScene(scene);
                foreach (var light in Nodes(scene).Select(n => n.GetComponent<Light>()).Where(l => l != null && l.type == LightType.Directional && l != studySun)) Object.DestroyImmediate(light.gameObject);
                RenderSettings.skybox = Load<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/StudySky.mat"); RenderSettings.sun = studySun;
                SetReference(environment, "sunLight", studySun); SetReference(environment, "environmentCamera", camera);
                ConfigureDawn(environment);

                foreach (var grass in terrain.GetComponentsInChildren<TerritoryGrassRenderer>(true)) SetReference(grass, "interactor", player.transform);
                foreach (var motion in terrain.GetComponentsInChildren<CoastalVegetationMotion>(true)) SetReference(motion, "interactor", player.transform);
                var profile = Load<CameraProfile>(TerritoryScaleStudyBuilder.Art + "/Unity/VillageCamera.asset");
                rig.Configure(player.transform, profile); rig.ConfigureStability(.2f, 0, .2f);
                rig.ConfigureOcclusionAvoidance(true, Physics.DefaultRaycastLayers, .24f, .12f, 1.1f); rig.ConfigureCameraVolumes(true); rig.ConfigureCloseFraming(4.5f, 80);
                var input = Load<UnityEngine.InputSystem.InputActionAsset>(TerritoryScaleStudyBuilder.Art + "/Unity/StudyControls.asset");
                camera.gameObject.AddComponent<OpenZoneCameraOrbit>().Configure(profile, input);
                camera.nearClipPlane = .15f; camera.farClipPlane = 120; camera.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
                far.GetUniversalAdditionalCameraData().cameraStack.Clear(); far.GetUniversalAdditionalCameraData().cameraStack.Add(camera);
                player.SetMovementCamera(camera.transform);
                var companionRoot = Child(generated, "Jonah - compagno unico", Vector3.zero);
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Prefabs/Gameplay/JonahOverworld.prefab"));
                visual.transform.SetParent(companionRoot, false);
                var follower = companionRoot.gameObject.AddComponent<CompanionFollower>(); follower.Configure("jonah", party, player, visual, progress);

                var layout = TerritoryScaleStudyBuilder.Read();
                var story = Child(generated, "Riva isolata e arrivo nel villaggio", Vector3.zero);
                var shoreArrival = Arrival(story, ChapterOneVeinsContentBuilder.ExteriorArrivalId,
                    layout.shore.actors.Single(a => a.id == "K").position, layout.shore.cameraYaw, "Outside the Veins", "Fuori dalle Bocche");
                var entrances = LoadVillageEntrances(); var door = entrances.Single(e => e.id == "H1");
                var heights = TerritoryScaleStudyBuilder.ReadDressing();
                var villagePosition = new Vector3(0, TerritoryScaleStudyBuilder.GroundHeight(layout, heights, 0, 0) + .025f, 0);
                Arrival(story, VillageArrival, villagePosition, -90, "Mari Ermi", "Mari Ermi");
                door.door = AtGround(door.points[0]); door.approach = AtGround(door.points[1]);
                var outward = door.approach - door.door; door.yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
                Vector3 AtGround(TerritoryScaleStudyBuilder.Point p) => new Vector3(p.x, TerritoryScaleStudyBuilder.GroundHeight(layout, heights, p.x, p.z) + .025f, p.z);
                var returnPoint = Arrival(story, ChapterOneCrossroadsContentBuilder.ReturnArrival, door.approach, door.yaw, "Mari Ermi", "Mari Ermi");
                var coordinator = One<SceneArrivalCoordinator>(Nodes(scene)); coordinator.Configure(player.transform, progress, One<MapSystemController>(Nodes(scene)), session);
                player.transform.SetPositionAndRotation(shoreArrival.position, shoreArrival.rotation);
                var logo = CreateWorldLogo(story, layout, out var from, out var to);
                terrain.AddComponent<ChapterOneTerritoryStage>().Configure(player, follower, camera, far, layout.shore.camera,
                    layout.shore.actors.Single(a => a.id == "J").position, layout.shore.cameraYaw, layout.shore.horizontalFov,
                    terrain.GetComponent<TerritoryLandscapeAtmosphere>(), logo, from, to,
                    returnPoint.position, door.yaw + 180,
                    Text("TXT_ND_C1_016_UI_02", "Outside the Veins - Kaelo: +122 EXP. Jonah: +122 EXP.", "Uscita dalle Vene - Kaelo: +122 EXP. Jonah: +122 EXP."));
                story.gameObject.AddComponent<WorldStoryPresentation>().Configure(GameProgressFlags.VeinsCleared, GameProgressFlags.LogoShown,
                    Load<DialogueAsset>(ChapterOnePanoramaContentBuilder.DialoguePath), Load<StorySequenceDefinition>(ChapterOnePanoramaContentBuilder.LogoPath), null,
                    Nodes(scene).Select(n => n.GetComponent<MapView>()).Where(v => v != null && v.PresentationMode == MapPresentationMode.Minimap)
                        .Select(v => v.GetComponentInParent<Canvas>().gameObject).Distinct().ToArray());
                ConfigureMap(One<MapSystemController>(Nodes(scene)), layout);
                var discovery = Load<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + ChapterOneCrossroadsContentBuilder.SightId + ".asset");
                var sight = Child(story, "Avvistamento della casa nel villaggio", villagePosition);
                var opening = sight.gameObject.AddComponent<WorldDialogueTrigger>();
                opening.Configure(discovery, Conditions(Flag(GameProgressFlags.LogoShown), Flag(GameProgressFlags.SaDomuFound, true)));
                opening.ConfigureSceneOpening(true);
                var entrance = Child(story, "Ingresso alla casa scelta nella narrazione", door.door);
                entrance.gameObject.AddComponent<BoxCollider>().size = new Vector3(.35f, 2, .35f);
                entrance.gameObject.AddComponent<StorySceneExitInteractable>().Configure("gf01_to_sa_domu",
                    Text("gf01.house.destination", "Sa domu de Mari Ermi", "Sa domu de Mari Ermi"), null,
                    Conditions(Flag(GameProgressFlags.LogoShown)), ChapterOneContentBuilder.SaDomuSceneName,
                    "sa_domu_entry", true, entrance, session);
                entrance.rotation = Quaternion.Euler(0, door.yaw, 0);
                ConfigureRouteTriggers(story, layout);
                var sessionData = new SerializedObject(session); sessionData.FindProperty("fallbackLocationName").stringValue = "Mari Ermi"; sessionData.ApplyModifiedPropertiesWithoutUndo();
                TerritoryOptimizationBuilder.ConfigureScene(scene);
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save campaign territory.");

                RegisterScene(); ConfigureSequences(); ConfigureHouseReturn(); ConfigureLegacyTransfer();
                AssetDatabase.SaveAssets(); Debug.Log("C1 TERRITORY BUILT: same landscape, isolated dawn shore, committed black-fade ellipsis, village and shelter return.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [Serializable] private sealed class Entrance { public string id; public TerritoryScaleStudyBuilder.Point[] points; [NonSerialized] public Vector3 door, approach; [NonSerialized] public float yaw; }
        [Serializable] private sealed class Village { public Entrance[] entrances; }
        private static Entrance[] LoadVillageEntrances() => JsonUtility.FromJson<Village>(File.ReadAllText(TerritoryScaleStudyBuilder.Art + "/VillageAssembly.json")).entrances;
        private static Transform[] Nodes(Scene scene) => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
        private static T One<T>(Transform[] nodes) where T : Component => nodes.Select(n => n.GetComponent<T>()).Single(c => c != null);
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidDataException("Missing " + path);
        private static Transform Child(Transform parent, string name, Vector3 position)
        { var go = new GameObject(name).transform; go.SetParent(parent, false); go.position = position; return go; }
        private static void SetReference(Object target, string field, Object value)
        { var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo(); }
        private static LocalizedGameText Text(string key, string en, string it)
        { var text = new LocalizedGameText(); text.Configure(key, en, it, "UI_Story"); return text; }
        private static StoryCondition Flag(string id, bool negate = false) => ChapterOneCrossroadsContentBuilder.Flag(id, negate);
        private static StoryConditionSet Conditions(params StoryCondition[] values) => ChapterOneCrossroadsContentBuilder.Conditions(values);
        private static Transform Arrival(Transform parent, string id, Vector3 position, float yaw, string en, string it)
        { var node = Child(parent, "Arrivo - " + id, position); node.rotation = Quaternion.Euler(0, yaw, 0); node.gameObject.AddComponent<SceneArrivalPoint>().Configure(id, Text("territory." + id, en, it)); return node; }

        private static void ConfigureSequences()
        {
            foreach (var item in new[] { ("Assets/GameData/Story/Chapter01/Sequences/VeinsExit.asset", ChapterOneVeinsContentBuilder.ExteriorArrivalId),
                (ChapterOnePanoramaContentBuilder.LogoPath, VillageArrival) })
            {
                var sequence = Load<StorySequenceDefinition>(item.Item1); var data = new SerializedObject(sequence);
                data.FindProperty("destinationSceneName").stringValue = SceneName; data.FindProperty("destinationArrivalId").stringValue = item.Item2;
                data.FindProperty("transitionStyle").enumValueIndex = (int)LoadingTransitionStyle.Cinematic; data.ApplyModifiedPropertiesWithoutUndo();
            }
            var slides = Load<NarrativeSlideshowDefinition>(ChapterOnePanoramaContentBuilder.SlideshowPath);
            var slideData = new SerializedObject(slides); slideData.FindProperty("slides").GetArrayElementAtIndex(0).FindPropertyRelative("minimumDuration").floatValue = 6f;
            slideData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RegisterScene()
        {
            if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
        }

        private static void ConfigureHouseReturn()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity");
            var exit = One<StorySceneExitInteractable>(Nodes(scene)); var data = new SerializedObject(exit);
            data.FindProperty("destinationSceneName").stringValue = SceneName; data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save house return.");
        }

        private static void ConfigureLegacyTransfer()
        {
            var scene = EditorSceneManager.OpenScene(Veins);
            var owner = One<GameSaveSession>(Nodes(scene));
            if (owner.GetComponent<ChapterOneLegacyExteriorTransfer>() == null) owner.gameObject.AddComponent<ChapterOneLegacyExteriorTransfer>();
            EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save legacy exterior bridge.");
        }

        private static void ConfigureMap(MapSystemController map, TerritoryScaleStudyBuilder.Layout layout)
        {
            string path = Data + "/MariErmiMap.asset";
            var area = AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(path);
            if (area == null) { area = ScriptableObject.CreateInstance<MapAreaDefinition>(); AssetDatabase.CreateAsset(area, path); }
            area.Configure("chapter01_mari_ermi", new Bounds(new Vector3(100, 25, 100), new Vector3(1800, 100, 1900)), 28, 180, 22, 256, new Color(.15f,.2f,.19f));
            area.ConfigurePresentation("territory.mari_ermi", "Mari Ermi", "Mari Ermi", "territory.mari_ermi.description", "Abandoned village and nearby paths.", "Villaggio abbandonato e sentieri vicini.");
            area.SetMarkers(Array.Empty<MapMarkerDefinition>()); EditorUtility.SetDirty(area);
            SetReference(map, "areaDefinition", area);
            var world = Load<WorldMapDefinition>("Assets/Mapping/WorldMap.asset");
            var home = world.Find("ft_sa_domu").Position;
            float eastScale = 1f / (.626f * 111320 * Mathf.Cos(39.9678f * Mathf.Deg2Rad)), northScale = 1f / (.27f * 111320);
            var bounds = area.WorldBounds;
            var region = new Rect(home.x + bounds.min.x * eastScale, home.y + bounds.min.z * northScale,
                bounds.size.x * eastScale, bounds.size.z * northScale);
            world.ConfigureAreaPlacements(world.AreaPlacements.Where(p => p.Area != area).Concat(new[] { new WorldMapAreaPlacement(area, region) }));
            EditorUtility.SetDirty(world);
        }

        private static void ConfigureDawn(WorldEnvironmentController environment)
        {
            var data = new SerializedObject(environment); var profiles = data.FindProperty("timeOfDayProfiles");
            for (int i = 0; i < profiles.arraySize; i++)
            {
                var source = profiles.GetArrayElementAtIndex(i).objectReferenceValue as TimeOfDayProfile;
                if (source == null || source.Phase != TimeOfDayPhase.Dawn) continue;
                string path = Data + "/TerritoryDawn.asset"; var dawn = AssetDatabase.LoadAssetAtPath<TimeOfDayProfile>(path);
                if (dawn == null) { dawn = Object.Instantiate(source); AssetDatabase.CreateAsset(dawn, path); }
                var label = new LocalizedWorldText(); label.Configure("time.dawn", "Dawn", "Alba");
                dawn.Configure("territory_dawn", TimeOfDayPhase.Dawn, label, source.SolarTime01, new Vector3(3,260,0),
                    new Color(1,.86f,.65f), 1.1f, 1, new Color(.71f,.76f,.79f), new Color(.52f,.54f,.48f),
                    new Color(.29f,.31f,.25f), 1, false, new Color(.67f,.73f,.75f), 0, new Color(.65f,.74f,.78f));
                EditorUtility.SetDirty(dawn); profiles.GetArrayElementAtIndex(i).objectReferenceValue = dawn;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SpriteRenderer CreateWorldLogo(Transform parent, TerritoryScaleStudyBuilder.Layout layout, out Vector3 from, out Vector3 to)
        {
            var direction = Vector3.ProjectOnPlane(layout.cityCentre - layout.shore.camera, Vector3.up).normalized;
            var at = layout.cityCentre + direction * 3600;
            from = new Vector3(at.x, 100, at.z); to = new Vector3(at.x, 6000, at.z);
            var node = Child(parent, "Titolo dietro Atlantide", from);
            node.rotation = Quaternion.LookRotation(direction, Vector3.up);
            var sprite = node.gameObject.AddComponent<SpriteRenderer>(); sprite.sprite = Load<Sprite>("Assets/Images/Logos/Divinium Shardana Text Logo.png");
            node.localScale = Vector3.one * (4000 / sprite.sprite.bounds.size.x);
            sprite.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; node.gameObject.SetActive(false); return sprite;
        }

        private static void ConfigureRouteTriggers(Transform parent, TerritoryScaleStudyBuilder.Layout layout)
        {
            var flock = layout.blocks.Single(b => b.id == "E").position;
            var cross = layout.blocks.Single(b => b.id == "C").position;
            var forward = (flock-cross).normalized;
            Add(ChapterOneCrossroadsContentBuilder.FlockId, flock-forward*4, Conditions(Flag(GameProgressFlags.LogoShown),Flag(GameProgressFlags.SaDomuFound,true),Flag(GameProgressFlags.SalinasRouteOpen,true)));
            Add(ChapterOneMorningContentBuilder.CrossroadsDialogueId, cross, Conditions(Flag(GameProgressFlags.SalinasRouteOpen)));
            Add(ChapterOneMorningContentBuilder.BoundaryDialogueId, flock+forward, Conditions(Flag(GameProgressFlags.SalinasRouteOpen)));
            void Add(string id, Vector3 position, StoryConditionSet conditions)
            {
                var node = Child(parent, id, position); var trigger = node.gameObject.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.center = Vector3.up; trigger.size = new Vector3(12,4,12);
                node.gameObject.AddComponent<WorldDialogueTrigger>().Configure(Load<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder+id+".asset"),conditions);
            }
        }
    }
}
