using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyBuilder
    {
        public const string ScenePath = "Assets/Scenes/Studies/TerritoryScaleStudy.unity";
        public const string Art = "Assets/Art/Environment/TerritoryStudy";
        public const string DataPath = Art + "/ScaleStudy.json";
        private const string Generated = Art + "/Unity";
        [Serializable] public sealed class Point { public float x, z; public Vector3 Position => new Vector3(x, 0, z); }
        [Serializable] public sealed class Ring { public Point[] points; }
        [Serializable] public sealed class SurfaceData { public string id, kind; public Vector3[] vertices; public int[] triangles; public Ring[] rings; }
        [Serializable] public sealed class Tile { public string id; public float x, z, step; public int side; public float[] heights; public bool collision; }
        [Serializable] public sealed class House { public string id, condition; public Vector3 position; public float doorBearing; }
        [Serializable] public sealed class Tree { public Vector3 position; public float height, yaw; }
        [Serializable] public sealed class Wood { public string id; public Tree[] trees; }
        [Serializable] public sealed class Actor { public string id; public Vector3 position; public float yaw; }
        [Serializable] public sealed class Shore { public string outletPlacement; public Vector3 origin, camera; public float cameraYaw, horizontalFov; public Actor[] actors, outlets; }
        [Serializable] public sealed class Spire { public string id; public Vector3 position; public float radius, height; }
        [Serializable] public sealed class Layout
        {
            public string schema, projection; public bool studyOnly; public float horizontalMetresPerUnit, platformHeight, mainSpireHeight;
            public float[] bounds; public Tile[] tiles; public SurfaceData[] water, city, paths, outletBand; public Vector3 cityCentre, villageArrival;
            public Shore shore; public House[] houses; public Wood[] woods; public Spire[] spires; public Actor[] blocks;
        }
        public static Layout Read() => JsonUtility.FromJson<Layout>(File.ReadAllText(DataPath));
        private static Transform root;
        private static Layout layout;
        private static Material terrainMaterial, stone, bronze, waterMaterial;

        [MenuItem("DIVINIUM/Studies/Open 1 to 1 Territory Scale Study")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); layout = Read(); dressing = ReadDressing();
                if (!layout.studyOnly || layout.horizontalMetresPerUnit != 1 || layout.projection != "EPSG:32632")
                    throw new InvalidDataException("This builder requires the isolated metric r10 input.");
                Directory.CreateDirectory(Generated); AssetDatabase.Refresh();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                root = new GameObject("Territorio 1:1 - allestimento C1 separato dalla campagna").transform;
                terrainMaterial = GroundMaterial();
                stone = LandmarkMaterial("Pietra Atlantide - volume", new Color(.78f, .81f, .77f));
                bronze = LandmarkMaterial("Bronzo Atlantide - volume", new Color(.42f, .32f, .14f));
                waterMaterial = Save(new Material(AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data + "/ChannelWater.mat")), "StudyWater.mat");
                waterMaterial.SetFloat("_InteractionRippleCutoff", 1.1f); waterMaterial.SetFloat("_WaveAmplitude", .007f);
                waterMaterial.SetFloat("_WaveFrequency", .13f); waterMaterial.SetFloat("_NormalStrength", .009f);
                waterMaterial.SetColor("_ShallowWater", new Color(.18f, .42f, .43f, .9f));
                waterMaterial.SetColor("_DeepWater", new Color(.06f, .22f, .28f, .95f));
                BuildTerrain(); BuildWater(); var towers = BuildCity(); BuildApprovedVillage(); BuildVillageLife(); BuildVillageFurnishing(); BuildWoods(); BuildDenseForest(); BuildOutlets();
                var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Player.prefab"));
                player.transform.SetParent(root, false);
                var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); cameraObject.tag = "MainCamera";
                var camera = cameraObject.GetComponent<Camera>();
                camera.nearClipPlane = .15f; camera.farClipPlane = 120; camera.backgroundColor = new Color(.65f, .74f, .78f);
                camera.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
                var cameraData = new SerializedObject(camera.GetUniversalAdditionalCameraData());
                cameraData.FindProperty("m_ClearDepth").boolValue = true; cameraData.ApplyModifiedPropertiesWithoutUndo();
                var farCamera = new GameObject("Paesaggio distante - profondita separata").AddComponent<Camera>();
                farCamera.transform.SetParent(cameraObject.transform, false);
                farCamera.nearClipPlane = 120; farCamera.farClipPlane = 150000;
                farCamera.GetUniversalAdditionalCameraData().requiresDepthTexture = true;
                farCamera.GetUniversalAdditionalCameraData().requiresColorTexture = true;
                camera.GetUniversalAdditionalCameraData().requiresDepthTexture = true;
                camera.GetUniversalAdditionalCameraData().requiresColorTexture = true;
                farCamera.GetUniversalAdditionalCameraData().cameraStack.Add(camera);
                var profile = Save(Object.Instantiate(AssetDatabase.LoadAssetAtPath<CameraProfile>(CrossroadsStudyBuilder.Data + "/CoastalCamera.asset")), "VillageCamera.asset");
                profile.Configure(new Vector3(8, 3.1f, 0), Vector3.up * 1.15f, 64, 9, 11);
                var controls = Save(Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>(CrossroadsStudyBuilder.Data + "/StudyControls.asset")), "StudyControls.asset");
                var rig = cameraObject.AddComponent<ZoneCameraController>(); rig.Configure(player.transform, profile);
                rig.ConfigureStability(.2f, 0, .2f); rig.ConfigureOcclusionAvoidance(true, Physics.DefaultRaycastLayers, .24f, .12f, 1.1f);
                rig.ConfigureCameraVolumes(true);
                rig.ConfigureCloseFraming(4.5f, 80);
                cameraObject.AddComponent<OpenZoneCameraOrbit>().Configure(profile, controls);
                var reader = new SerializedObject(player.GetComponent<PlayerInputReader>());
                reader.FindProperty("inputActions").objectReferenceValue = controls; reader.ApplyModifiedPropertiesWithoutUndo();
                var motor = player.GetComponent<PlayerMotor>(); motor.SetMovementCamera(cameraObject.transform);
                var follower = BuildCompanion(motor);
                BuildDressing(motor.transform);
                BuildCoastDressing();
                Lighting();
                root.gameObject.AddComponent<TerritoryLandscapeAtmosphere>();
                var review = root.gameObject.AddComponent<TerritoryScaleStudy>();
                review.Configure(motor, follower, camera, layout.shore.camera, layout.shore.actors.Single(a => a.id == "K").position,
                    layout.shore.actors.Single(a => a.id == "J").position, layout.villageArrival, layout.cityCentre,
                    layout.shore.cameraYaw, layout.shore.horizontalFov, towers, layout.spires.Select(s => s.height).ToArray(), farCamera);
                review.ShowShore(); Audit(scene);
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Study save failed.");
                BuildShrubProposalScene();
                Debug.Log("TERRITORY SCALE STUDY BUILT: UTM32N, 1 unit/metre, r8 geometry preserved; approved village has twelve houses and three public structures.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static T Save<T>(T value, string name) where T : Object
        {
            string path = Generated + "/" + name; var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }
        private static Material Lit(string name, Color color)
        {
            var value = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            value.SetColor("_BaseColor", color); value.SetFloat("_Smoothness", .12f); return Save(value, name + ".mat");
        }
        private static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name).transform; go.SetParent(parent == null ? root : parent, false); return go;
        }
        private static Mesh Mesh(Vector3[] vertices, int[] triangles, string id)
        {
            var valid = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
                if (Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]).sqrMagnitude > 1e-10f)
                    valid.AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
            var mesh = new Mesh { name = id, indexFormat = IndexFormat.UInt32, vertices = vertices, triangles = valid.ToArray() };
            mesh.uv = vertices.Select(v => new Vector2(v.x * .1f, v.z * .1f)).ToArray();
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return Save(mesh, id + ".asset");
        }
        private static Transform Surface(string name, Mesh mesh, Material material, Transform parent, bool collision = false)
        {
            var go = Group(name, parent); go.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.gameObject.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            if (collision) go.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }
        private static void BuildTerrain()
        {
            var group = Group("Terreno DSM - piastrelle metriche e fondale regionale");
            foreach (var tile in layout.tiles)
                BuildTerrainTile(tile, group);
            BuildGroundPatches(group);
        }
        private static void BuildTerrainTile(Tile tile, Transform group)
        {
                var vertices = new Vector3[tile.side * tile.side]; var indices = new List<int>();
                for (int r = 0; r < tile.side; r++) for (int c = 0; c < tile.side; c++)
                {
                    int i = r * tile.side + c; vertices[i] = new Vector3(c * tile.step, tile.heights[i], r * tile.step);
                    if (c < tile.side - 1 && r < tile.side - 1 && !InsidePatch(tile.x + (c + .5f) * tile.step, tile.z + (r + .5f) * tile.step))
                        indices.AddRange(new[] { i, i + tile.side, i + 1, i + 1, i + tile.side, i + tile.side + 1 });
                }
                var mesh = Mesh(vertices, indices.ToArray(), tile.id);
                mesh.colors32 = vertices.Select(v => new Color32((byte)(255 * Mathf.Clamp01(1 - (v.y - .05f) / 1.4f)), 0, 0, 255)).ToArray(); EditorUtility.SetDirty(mesh);
                var part = Surface(tile.id, mesh, terrainMaterial, group, tile.collision);
                part.position = new Vector3(tile.x, 0, tile.z);
        }
        private static void BuildWater()
        {
            var group = Group("Acque r8 - superfici di studio, stesso asset condiviso");
            foreach (var s in layout.water)
            {
                var part = Surface(s.id, Mesh(s.vertices, s.triangles, s.id), waterMaterial, group);
                part.gameObject.layer = 4; part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static Mesh Extrusion(SurfaceData s, float bottom, float top, string id)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c) { int n = vertices.Count; vertices.AddRange(new[] { a, b, c }); triangles.AddRange(new[] { n, n + 1, n + 2 }); }
            for (int i = 0; i < s.triangles.Length; i += 3)
            {
                var a = s.vertices[s.triangles[i]]; var b = s.vertices[s.triangles[i + 1]]; var c = s.vertices[s.triangles[i + 2]];
                a.y = b.y = c.y = top; Tri(a, b, c); a.y = b.y = c.y = bottom; Tri(c, b, a);
            }
            foreach (var ring in s.rings)
            {
                float area = 0; var p = ring.points;
                for (int i = 0; i < p.Length; i++) area += p[i].x * p[(i + 1) % p.Length].z - p[(i + 1) % p.Length].x * p[i].z;
                for (int i = 0; i < p.Length; i++)
                {
                    var a = p[i].Position; var b = p[(i + 1) % p.Length].Position;
                    a.y = b.y = bottom; var c = b; var d = a; c.y = d.y = top;
                    if (area > 0) { Tri(a, c, b); Tri(a, d, c); } else { Tri(a, b, c); Tri(a, c, d); }
                }
            }
            return Mesh(vertices.ToArray(), triangles.ToArray(), id);
        }
        private static void Box(string name, Vector3 at, Vector3 size, Material material, Transform parent, bool collision = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = at; go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        private static void RadialShell(string name, Vector3 centre, float radius, float inner, float y0, float y1, Transform parent, Material material)
        {
            const int sides = 96; var vertices = new List<Vector3>(); var triangles = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            { int n = vertices.Count; vertices.AddRange(new[] { a, b, c, d }); triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); }
            Vector3 P(float a, float r, float y) => new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r) + centre;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = ((i + 1) % sides) * Mathf.PI * 2 / sides;
                Quad(P(a, radius, y0), P(b, radius, y0), P(b, radius, y1), P(a, radius, y1));
                Quad(P(b, inner, y0), P(a, inner, y0), P(a, inner, y1), P(b, inner, y1));
                Quad(P(a, radius, y1), P(b, radius, y1), P(b, inner, y1), P(a, inner, y1));
                Quad(P(b, radius, y0), P(a, radius, y0), P(a, inner, y0), P(b, inner, y0));
            }
            Surface(name, Mesh(vertices.ToArray(), triangles.ToArray(), name), material, parent);
        }
        private static Transform[] BuildCity()
        {
            var group = Group("Atlantide 8 km - volumi da valutare, non asset definitivo");
            foreach (var s in layout.city)
            {
                if (s.kind == "city_platform")
                {
                    if (s.id == "A")
                    {
                        Surface("Plinto A sotto gli scarichi", Extrusion(s, -2, .15f, "PlatformA_Bottom"), stone, group);
                        foreach (var band in layout.outletBand)
                            Surface("Plinto A - tre cavita degli scarichi", Extrusion(band, .15f, 3.15f, "PlatformA_OutletBand"), stone, group);
                        Surface("Piattaforma A sopra gli scarichi", Extrusion(s, 3.15f, layout.platformHeight, "PlatformA_Top"), stone, group);
                        AssetDatabase.DeleteAsset(Generated + "/PlatformA.asset");
                    }
                    else Surface("Piattaforma " + s.id, Extrusion(s, -2, layout.platformHeight, "Platform" + s.id), stone, group);
                    var centre = new Vector3(s.vertices.Average(p => p.x), 0, s.vertices.Average(p => p.z));
                    float radius = s.vertices.Average(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(centre.x, centre.z)));
                    float top = s.id == "A" ? 140 : s.id == "C" ? 85 : s.id == "D" ? 180 : 110;
                    RadialShell("Recinto " + s.id, centre, radius, radius - 28, layout.platformHeight, top, group, stone);
                    RadialShell("Cornice " + s.id, centre, radius + 2, radius - 31, top, top + 5, group, bronze);
                    if (s.id != "A" && s.id != "D")
                        Surface("Copertura chiusa " + s.id, Extrusion(s, top - 4, top, "Roof" + s.id), stone, group);
                    if (s.id == "D")
                    {
                        var aperture = layout.city.Single(p => p.kind == "roof_opening_not_ground_water");
                        float hole = aperture.vertices.Average(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(centre.x, centre.z)));
                        RadialShell("Copertura arena - foro solo superiore", centre, radius - 28, hole, top - 8, top, group, stone);
                    }
                }
                if (s.kind == "internal_zone_boundary")
                {
                    var centre = layout.cityCentre; centre.y = 0;
                    float radius = s.vertices.Average(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(centre.x, centre.z)));
                    RadialShell("B - anello interno concentrico", centre, radius, radius - 22, layout.platformHeight, 100, group, stone);
                }
                if (s.kind == "proposed_bridge")
                    Surface("Ponte " + s.id, Extrusion(s, layout.platformHeight - 7, layout.platformHeight, "Bridge" + s.id), stone, group);
            }
            var result = new List<Transform>();
            foreach (var spire in layout.spires)
            {
                var tower = Group(spire.id + " - altezza proposta", group); tower.position = spire.position;
                var verts = new List<Vector3>(); var tris = new List<int>(); const int sides = 16;
                var radii = new[] { spire.radius, spire.radius * .78f, spire.radius * .53f, spire.radius * .42f, 0f };
                var heights = new[] { 0f, .10f, .57f, .76f, 1f };
                for (int level = 0; level < heights.Length - 1; level++) for (int i = 0; i < sides; i++)
                {
                    Vector3 P(int j, int l) { float a = (j % sides) * Mathf.PI * 2 / sides; return new Vector3(Mathf.Sin(a) * radii[l], heights[l] * spire.height, Mathf.Cos(a) * radii[l]); }
                    int n = verts.Count; verts.AddRange(new[] { P(i, level), P(i + 1, level), P(i + 1, level + 1), P(i, level + 1) });
                    tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, b = ((i + 1) % sides) * Mathf.PI * 2 / sides;
                    int n = verts.Count; verts.AddRange(new[] { Vector3.zero, new Vector3(Mathf.Sin(b) * spire.radius, 0, Mathf.Cos(b) * spire.radius), new Vector3(Mathf.Sin(a) * spire.radius, 0, Mathf.Cos(a) * spire.radius) });
                    tris.AddRange(new[] { n, n + 1, n + 2 });
                }
                Surface("Volume guglia " + spire.id, Mesh(verts.ToArray(), tris.ToArray(), "Spire" + spire.id), stone, tower);
                result.Add(tower);
            }
            return result.ToArray();
        }

        private static void BuildWoods()
        {
            var group = Group("Boschi gia previsti - profondita scenica VN VS VE, alberi 8-14m");
            var trunk = Save(Object.Instantiate(AssetDatabase.LoadAssetAtPath<Material>(CrossroadsStudyBuilder.Data + "/CoastalTrunk.mat")), "DressingTrunk.mat");
            var leaves = Save(Object.Instantiate(AssetDatabase.LoadAssetAtPath<Material>(CrossroadsStudyBuilder.Data + "/CoastalLeaves.mat")), "DressingLeaves.mat");
            leaves.SetColor("_Inner_Color", new Color(.16f,.29f,.13f)); leaves.SetColor("_Outer_Color", new Color(.32f,.48f,.21f));
            leaves.name = "DressingLeaves"; EditorUtility.SetDirty(leaves);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StylizedTrees/Models/Tree_01_LOD2.fbx");
            var prototype = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                var rs = prototype.GetComponentsInChildren<Renderer>(); var bounds = rs[0].bounds; foreach (var r in rs) bounds.Encapsulate(r.bounds);
                foreach (var wood in dressing.woods)
                {
                    var trees = Group(wood.id, group);
                    foreach (var tree in wood.trees)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                        instance.name = "Albero " + tree.height.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "m";
                        instance.transform.SetParent(trees, false);
                        float scale = tree.height / bounds.size.y;
                        var at = tree.position; at.y = GroundHeight(at.x, at.z);
                        instance.transform.SetPositionAndRotation(at - Vector3.up * bounds.min.y * scale, Quaternion.Euler(0, tree.yaw, 0));
                        instance.transform.localScale = new Vector3(scale * (1.05f + Mathf.Sin(tree.yaw) * .13f), scale, scale * (1.1f + Mathf.Cos(tree.yaw) * .12f));
                        foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                        {
                            bool bark = renderer.name.IndexOf("trunk", StringComparison.OrdinalIgnoreCase) >= 0;
                            renderer.sharedMaterials = Enumerable.Repeat(bark ? trunk : leaves, renderer.sharedMaterials.Length).ToArray();
                        }
                        var lod = instance.AddComponent<LODGroup>();
                        lod.SetLODs(new[] { new LOD(.004f, instance.GetComponentsInChildren<Renderer>()) }); lod.RecalculateBounds();
                        if (InsideBoundary(at)) AddTreeCollision(instance.transform, at, tree.height);
                    }
                    // Keep source meshes shared: baking thousands of copies made the study needlessly heavy.
                    foreach (string part in new[] { "Trunk", "Leaves" }) AssetDatabase.DeleteAsset(Generated + "/" + wood.id + part + ".asset");
                }
            }
            finally { Object.DestroyImmediate(prototype); }
        }
        private static void BuildOutlets()
        {
            var group = Group("Scarichi delle Vene - perimetro esterno A, riva libera");
            foreach (var outlet in layout.shore.outlets)
            {
                var arch = Group(outlet.id, group); arch.position = outlet.position;
                arch.rotation = Quaternion.Euler(0, outlet.yaw, 0);
                void Part(string name, Vector3 local, Vector3 size)
                {
                    var piece = GameObject.CreatePrimitive(PrimitiveType.Cube); piece.name = name; piece.transform.SetParent(arch, false);
                    piece.transform.localPosition = local; piece.transform.localScale = size; piece.GetComponent<Renderer>().sharedMaterial = stone;
                }
                Part("Stipite sinistro", new Vector3(-1.7f, 1.5f, .2f), new Vector3(.4f, 3, .4f));
                Part("Stipite destro", new Vector3(1.7f, 1.5f, .2f), new Vector3(.4f, 3, .4f));
                Part("Architrave", new Vector3(0, 3.2f, .2f), new Vector3(3.8f, .4f, .4f));
            }
        }
        private static CompanionFollower BuildCompanion(PlayerMotor player)
        {
            var state = Group("Party di prova - nessun salvataggio"); var roster = state.gameObject.AddComponent<PartyRosterComponent>();
            roster.Configure(AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"),
                AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"),
                AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), new[] { "kaelo", "jonah" });
            var actor = Group("Jonah - unico compagno", root);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/JonahOverworld.prefab")); visual.transform.SetParent(actor, false);
            var follower = actor.gameObject.AddComponent<CompanionFollower>(); follower.Configure("jonah", roster, player, visual); return follower;
        }
        private static void Lighting()
        {
            RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.71f, .76f, .79f); RenderSettings.ambientEquatorColor = new Color(.52f, .54f, .48f);
            RenderSettings.ambientGroundColor = new Color(.29f, .31f, .25f);
            var sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetFloat("_SunSize", .025f); sky.SetFloat("_AtmosphereThickness", .8f);
            sky.SetColor("_SkyTint", new Color(.56f, .64f, .72f)); RenderSettings.skybox = Save(sky, "StudySky.mat");
            var light = new GameObject("Alba - azimut 80 elevazione 3").AddComponent<Light>(); light.type = LightType.Directional;
            light.color = new Color(1, .86f, .65f); light.intensity = 1.1f; light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(3, 260, 0); RenderSettings.sun = light;
        }
        public static void Audit(Scene scene)
        {
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.GetComponent<GameSaveSession>() != null || t.GetComponent<Story.StorySceneExitInteractable>() != null))
                throw new InvalidDataException("Campaign session/exit in isolated study.");
            foreach (var f in all.Select(t => t.GetComponent<MeshFilter>()).Where(f => f != null))
                if (f.sharedMesh == null || f.sharedMesh.vertexCount == 0) throw new InvalidDataException("Missing study mesh: " + f.name);
            foreach (var r in all.Select(t => t.GetComponent<Renderer>()).Where(r => r != null))
                foreach (var m in r.sharedMaterials) if (m == null || m.shader == null || ShaderUtil.ShaderHasError(m.shader)) throw new InvalidDataException("Invalid material: " + r.name);
            Debug.Log("TERRITORY AUDIT: " + all.Length + " transforms; assigned geometry/materials, isolated from campaign.");
        }
    }
}
