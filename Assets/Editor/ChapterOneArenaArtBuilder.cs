using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneArenaArtBuilder
    {
        public const string ArtFolder = "Assets/Art/Environment/Chapter01/Arena";
        public const string PrefabFolder = "Assets/Prefabs/Environment/Chapter01/Arena";
        public const string ScenePath = "Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity";
        public const string RootName = "Concordia - Blockbench Environment";
        public static readonly Vector3 Center = new Vector3(0, 0, 5.2f);
        public const float EntranceRadius = 28.65f;
        public const float EntranceHeight = 4.5f;
        public const float ThroneSeatHeight = .65f;
        public const float CourtGuardOffsetX = 2.25f;
        public const float CourtGuardZ = 24.65f;
        // Existing frame 03: lower robe / upper-leg contact line, measured from the canvas bottom.
        public const float CleitoSeatPixelY = 14;
        public static readonly string[] Modules = { "ArenaFloorSector", "ArenaSeatingSector", "ArenaAisle", "ArenaUpperWallSector",
            "ArenaGateway", "ArenaRib", "ArenaOculusSector", "ArenaRoyalPlatform", "ArenaThrone", "ArenaTributeStone", "ArenaBreach",
            "ArenaEntranceWallSector", "ArenaRoofSector" };

        public static void ApplyFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Art/Import Concordia Arena Kit")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before importing the Arena kit.");
            foreach (string name in Modules)
                if (!File.Exists(ArtFolder + "/Exports/" + name + ".obj")) throw new FileNotFoundException("Export the native Blockbench kit first: " + name);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureFolder(PrefabFolder); EnsureFolder(ArtFolder + "/Meshes");
            var material = CreateMaterial();
            foreach (string name in Modules) CreatePrefab(name, material);
            ConfigureCleitoSeatedFrames();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            bool sceneChanged;
            if (!scene.GetRootGameObjects().Any(n => n.name == RootName))
            {
                Stage(scene);
                sceneChanged = true;
            }
            else sceneChanged = UpgradeShell(scene);
            sceneChanged |= AlignCleitoWithThrone(scene);
            sceneChanged |= ChapterOneArenaLightingBuilder.Install(scene);
            var map = AssetDatabase.LoadAssetAtPath<DiviniumShardana.Mapping.MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Arena.asset");
            if (map != null) { ConfigureMap(map); EditorUtility.SetDirty(map); }
            if (sceneChanged && !EditorSceneManager.SaveScene(scene)) throw new IOException("Arena scene could not be saved.");
            AssetDatabase.SaveAssets();
            Debug.Log("ARENA ART READY: " + Modules.Length + " canonical Blockbench modules; closed vault and upper-ring entrances. Existing Court, shots and scene systems retained.");
        }

        private static Material CreateMaterial()
        {
            string path = ArtFolder + "/ArenaStoneBronze.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var importer = (TextureImporter)AssetImporter.GetAtPath(ArtFolder + "/Textures/ArenaPalette.png");
            importer.textureType = TextureImporterType.Default; importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 256; importer.SaveAndReimport();
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Concordia stone bronze and cyan inlays" };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/Textures/ArenaPalette.png"));
            material.SetColor("_BaseColor", Color.white); material.SetFloat("_Smoothness", .12f);
            AssetDatabase.CreateAsset(material, path); return material;
        }
        internal static void ConfigureMap(DiviniumShardana.Mapping.MapAreaDefinition map)
        {
            map.Configure(map.AreaId,DiviniumShardana.Mapping.ArenaMapDiscoveryMigration.CurrentBounds,map.MinimapOrthographicSize,map.MapCameraHeight,map.RevealRadius,map.FogResolution,map.CameraBackground);
            map.ConfigureIndoorCutaway(true,5.5f,false);
        }

        private static void CreatePrefab(string name, Material material)
        {
            string source = ArtFolder + "/Exports/" + name + ".obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(source);
            importer.globalScale = 1; importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false; importer.importCameras = false; importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import; importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = true; importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            var combined = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            combined.CombineMeshes(model.GetComponentsInChildren<MeshFilter>().Select(f => new CombineInstance {
                mesh = f.sharedMesh, transform = f.transform.localToWorldMatrix }).ToArray(), true, true);
            combined.RecalculateBounds();
            string meshPath = ArtFolder + "/Meshes/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null) { AssetDatabase.CreateAsset(combined, meshPath); mesh = combined; }
            else { EditorUtility.CopySerialized(combined, mesh); Object.DestroyImmediate(combined); }
            string prefabPath = PrefabFolder + "/" + name + ".prefab";
            if (File.Exists(prefabPath)) return;
            var root = new GameObject(name) { isStatic = true };
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                root.AddComponent<MeshRenderer>().sharedMaterial = material;
                if (name != "ArenaRib" && name != "ArenaOculusSector" && name != "ArenaBreach" && name != "ArenaRoofSector")
                    root.AddComponent<MeshCollider>().sharedMesh = mesh;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void ConfigureCleitoSeatedFrames()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>("Assets/GameData/Characters/CleitoExplorationAnimations.asset");
            if (profile == null) throw new MissingReferenceException("Cleito exploration sprites are required.");
            var data = new SerializedObject(profile);
            string[] fields = { "front", "back", "right", "left" }, directions = { "fronte", "retro", "destra", "sinistra" };
            for (int d = 0; d < fields.Length; d++)
            {
                var frames = data.FindProperty(fields[d]).FindPropertyRelative("seated");
                if (frames.arraySize != 0) continue;
                frames.arraySize = 4;
                for (int i = 0; i < 4; i++)
                {
                    string path = "Assets/Art/Characters/Cleito/Narrative/seduto_rialzato/cleito_seduto_rialzato_" + directions[d] + "_" + (i + 1).ToString("00") + "_64x64.png";
                    frames.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(path)
                        ?? throw new FileNotFoundException("Missing Cleito seated frame: " + path);
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Stage(Scene scene)
        {
            var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var root = new GameObject(RootName).transform;
            var architecture = Group(root, "Architecture");
            var audience = Group(root, "Audience - mannequin placeholders");
            var court = Group(root, "Royal Court");
            var shots = Group(root, "Camera Shots - editable");
            foreach (var node in nodes.Where(n => n != null && (n.name == "Arena Floor" || n.name == "Ritual Line" || n.name.StartsWith("Arena Pillar "))))
                Object.DestroyImmediate(node.gameObject);
            nodes = nodes.Where(n => n != null).ToArray();
            for (int sector = 0; sector < 24; sector++)
            {
                float angle = sector * 15;
                Place("ArenaFloorSector", architecture, Center, angle);
                Place(IsEntranceAngle(angle) ? "ArenaEntranceWallSector" : "ArenaUpperWallSector", architecture, Center, angle);
                Place("ArenaOculusSector", architecture, Center, angle);
                if (sector % 2 == 0)
                {
                    Place("ArenaRib", architecture, Center, angle);
                    Place("ArenaRoofSector", architecture, Center, angle);
                }
                if (sector == 0 || sector == 1 || sector == 23) continue;
                Place("ArenaSeatingSector", architecture, Center, angle);
                Place("ArenaAisle", architecture, Center, angle + 7.5f);
                for (int row = 1; row <= 7; row += 3)
                    foreach (float offset in new[] { -3f, 3f })
                    {
                        var position = Center + Quaternion.Euler(0, angle + offset, 0) * Vector3.forward * (17.2f + row * 1.06f);
                        position.y = .63f + row * .45f;
                        CreateActor("Spectator - MANNEQUIN " + sector + "-" + row + "-" + offset, audience, position, false);
                    }
            }
            foreach (int angle in new[] { 45, 90, 135, 180, 225, 270, 315 })
                Place("ArenaGateway", architecture, Center + Quaternion.Euler(0, angle, 0) * Vector3.forward * EntranceRadius + Vector3.up * EntranceHeight, angle);
            Place("ArenaRoyalPlatform", court, new Vector3(0, 0, 25.5f));
            Place("ArenaThrone", court, new Vector3(0, 3.75f, 29));
            var cleito = CreateActor("Cleito - seated on throne", court, new Vector3(0, 3.75f, 28.35f), true);
            cleito.AddComponent<StorySeatedActor>();
            var seated = cleito.GetComponent<PlayerSpritePresenter>();
            seated.Renderer.sprite = seated.AnimationProfile.SamplePose(PlayerSpriteDirection.Front, PlayerSpritePose.Seated, 0);
            CreateActor("Caliel - MANNEQUIN", court, new Vector3(-2.2f, 3.75f, 27.5f), false);
            CreateActor("Chamuel - MANNEQUIN", court, new Vector3(2.2f, 3.75f, 27.5f), false);
            foreach (float x in new[] { -CourtGuardOffsetX, CourtGuardOffsetX }) CreateActor("Court guard - MANNEQUIN", court, new Vector3(x, 3.75f, CourtGuardZ), false);
            var stone = nodes.First(n => n.name == "Ritual Stone");
            foreach (var renderer in stone.GetComponents<Renderer>()) renderer.enabled = false;
            foreach (var collider in stone.GetComponents<Collider>()) collider.enabled = false;
            stone.localScale = Vector3.one;
            stone.position = Center;
            var monument = Place("ArenaTributeStone", stone, Center);
            monument.name = "Pietra del Tributo - Blockbench";
            var breach = Place("ArenaBreach", architecture, Center); breach.gameObject.SetActive(false);
            var edge = nodes.First(n => n.name == "Jump Edge");
            edge.position = Center + Vector3.left * 2.25f + Vector3.up * .01f;
            var flow = nodes.Select(n => n.GetComponent<StoryFlowController>()).First(c => c != null);
            var warrior = nodes.Select(n => n.GetComponent<WorldEncounterActor>()).First(c => c != null);
            var camera = nodes.Select(n => n.GetComponent<ZoneCameraController>()).First(c => c != null);
            var wide = Shot(shots, "01 - Arena and public", new Vector3(9, 11, -15), new Vector3(0, 3, 9));
            var close = Shot(shots, "02 - Cleito addresses the arena", new Vector3(0, 7.1f, 20), new Vector3(0, 4.8f, 28.35f));
            var cinematic = shots.gameObject.AddComponent<ArenaCinematicCamera>();
            cinematic.Configure(flow, warrior, camera, wide, close, cleito.transform);
            var director = nodes.Select(n => n.GetComponent<ArenaOpeningDirector>()).First(c => c != null);
            var data = new SerializedObject(director);
            data.FindProperty("cinematicCamera").objectReferenceValue = cinematic;
            data.FindProperty("breach").objectReferenceValue = breach.gameObject; data.ApplyModifiedPropertiesWithoutUndo();
            CreateLight(root, "Concordia open-sky key", new Vector3(48, -25, 0), new Color(.84f, .9f, 1), 1.15f, true);
            CreateLight(root, "Concordia warm Court fill", new Vector3(28, 160, 0), new Color(1, .88f, .68f), .55f, false);
            CreateLight(root, "Concordia vault bounce", new Vector3(-90, 0, 0), new Color(.7f, .82f, .92f), .45f, false);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static bool IsEntranceAngle(float angle)
        {
            float wrapped = Mathf.Repeat(angle, 360);
            return wrapped > .1f && Mathf.Abs(Mathf.DeltaAngle(wrapped, Mathf.Round(wrapped / 45) * 45)) < .1f;
        }

        private static bool AlignCleitoWithThrone(Scene scene)
        {
            var court = scene.GetRootGameObjects().Single(g => g.name == RootName).transform.Find("Royal Court");
            var cleito = court.GetComponentInChildren<StorySeatedActor>().GetComponent<PlayerSpritePresenter>();
            var throne = court.GetComponentsInChildren<MeshFilter>().Single(f => f.sharedMesh != null && f.sharedMesh.name == "ArenaThrone").transform;
            var sprite = cleito.AnimationProfile.SamplePose(PlayerSpriteDirection.Front, PlayerSpritePose.Seated, 0);
            float legContact = (CleitoSeatPixelY - sprite.pivot.y) / sprite.pixelsPerUnit;
            float current = cleito.Renderer.transform.TransformPoint(Vector3.up * legContact).y;
            float target = throne.TransformPoint(Vector3.up * ThroneSeatHeight).y;
            if (Mathf.Abs(target - current) < .0001f) return false;
            // Keep the actor's physical body on the Court floor; lift only its seated visual.
            cleito.transform.position += Vector3.up * (target - current);
            EditorSceneManager.MarkSceneDirty(scene);
            return true;
        }

        private static bool UpgradeShell(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(g => g.name == RootName).transform;
            var architecture = root.Find("Architecture");
            bool changed = false;
            if (root.Find("Concordia vault bounce") == null)
            {
                CreateLight(root, "Concordia vault bounce", new Vector3(-90, 0, 0), new Color(.7f, .82f, .92f), .45f, false);
                changed = true;
                EditorSceneManager.MarkSceneDirty(scene);
            }
            if (architecture.GetComponentsInChildren<MeshFilter>(true).Any(f => f.sharedMesh != null && f.sharedMesh.name == "ArenaRoofSector"))
                return changed;
            // This is a one-time geometry migration, not a restaging of cast, cameras or story.
            foreach (var node in architecture.Cast<Transform>().ToArray())
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(node.gameObject);
                if (source == null) continue;
                if (source.name == "ArenaGateway")
                    node.position = Center + node.rotation * Vector3.forward * EntranceRadius + Vector3.up * EntranceHeight;
                else if (source.name == "ArenaUpperWallSector" && IsEntranceAngle(node.eulerAngles.y))
                {
                    var replacement = Place("ArenaEntranceWallSector", architecture, node.position, node.eulerAngles.y);
                    replacement.rotation = node.rotation; replacement.localScale = node.localScale;
                    replacement.SetSiblingIndex(node.GetSiblingIndex());
                    replacement.gameObject.layer = node.gameObject.layer;
                    var oldRenderer = node.GetComponent<MeshRenderer>(); var renderer = replacement.GetComponent<MeshRenderer>();
                    renderer.sharedMaterials = oldRenderer.sharedMaterials; renderer.enabled = oldRenderer.enabled;
                    renderer.shadowCastingMode = oldRenderer.shadowCastingMode; renderer.receiveShadows = oldRenderer.receiveShadows;
                    replacement.GetComponent<MeshCollider>().enabled = node.GetComponent<MeshCollider>().enabled;
                    replacement.gameObject.SetActive(node.gameObject.activeSelf);
                    Object.DestroyImmediate(node.gameObject);
                }
            }
            for (int angle = 0; angle < 360; angle += 30) Place("ArenaRoofSector", architecture, Center, angle);
            EditorSceneManager.MarkSceneDirty(scene);
            return true;
        }

        private static GameObject CreateActor(string name, Transform parent, Vector3 position, bool cleito)
        {
            string path = cleito ? "Assets/GameData/Characters/CleitoExplorationAnimations.asset" : CharacterPlaceholderBuilder.MannequinProfile;
            var actor = Group(parent, name); actor.position = position;
            Vector3 facing = name.StartsWith("Spectator") ? Vector3.ProjectOnPlane(Center - position, Vector3.up).normalized : Vector3.back;
            var visual = JonahSpriteBuilder.CreateVisual(cleito ? "Cleito Overworld" : CharacterPlaceholderBuilder.VisualPrefix + name,
                AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(path), actor, facing, true);
            visual.transform.SetParent(actor, false);
            var body = actor.gameObject.AddComponent<CapsuleCollider>(); body.center = Vector3.up * .75f; body.height = 1.5f; body.radius = .28f;
            return visual;
        }

        private static Transform Group(Transform parent, string name)
        { var group = new GameObject(name).transform; group.SetParent(parent, false); return group; }
        private static Transform Place(string name, Transform parent, Vector3 position, float angle = 0)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + name + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0, angle, 0)); return instance.transform;
        }
        private static Transform Shot(Transform parent, string name, Vector3 position, Vector3 target)
        { var shot = Group(parent, name); shot.position = position; shot.LookAt(target); return shot; }
        private static void CreateLight(Transform root, string name, Vector3 rotation, Color color, float intensity, bool shadows)
        {
            var light = Group(root, name).gameObject.AddComponent<Light>(); light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(rotation); light.color = color; light.intensity = intensity;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }
        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/'); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
