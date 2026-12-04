using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyBuilder
    {
        public const string DressingPath = Art + "/Dressing.json";
        [Serializable] public sealed class GroundPatch
        { public string id; public float x, z, step; public int width, rows; public float[] heights, sand, trampled; }
        [Serializable] public sealed class Decoration
        { public string id; public Vector3 position; public float height, yaw, width, length; }
        [Serializable] public sealed class Dressing
        {
            public string schema, sourceScaleSha256; public bool studyOnly;
            public GroundPatch[] patches; public Vector4[] pathSegments;
            public Decoration[] grass, rocks, timber, shrubs, camps; public Point[] boundary; public Vector3[] treeBodies;
            public Wood[] woods;
        }
        private static Dressing dressing;
        public static Dressing ReadDressing() => ApplyCoast(ApplyLandscape(ApplyVillage(JsonUtility.FromJson<Dressing>(File.ReadAllText(DressingPath)))));

        public static float GroundHeight(Layout data, Dressing details, float x, float z)
        {
            foreach (var p in details.patches)
            {
                float u = (x - p.x) / p.step, v = (z - p.z) / p.step;
                if (u < 0 || v < 0 || u >= p.width - 1 || v >= p.rows - 1) continue;
                int c = Mathf.FloorToInt(u), r = Mathf.FloorToInt(v); u -= c; v -= r;
                int i = r * p.width + c;
                return TriangleHeight(p.heights[i], p.heights[i + 1], p.heights[i + p.width], p.heights[i + p.width + 1], u, v);
            }
            var tile = data.tiles.First(t => x >= t.x && x <= t.x + 2048 && z >= t.z && z <= t.z + 2048);
            float fx = Mathf.Clamp((x - tile.x) / tile.step, 0, tile.side - 1.00001f), fz = Mathf.Clamp((z - tile.z) / tile.step, 0, tile.side - 1.00001f);
            int col = Mathf.FloorToInt(fx), row = Mathf.FloorToInt(fz), index = row * tile.side + col;
            return TriangleHeight(tile.heights[index], tile.heights[index + 1], tile.heights[index + tile.side], tile.heights[index + tile.side + 1], fx - col, fz - row);
        }
        private static float TriangleHeight(float a, float b, float c, float d, float u, float v) =>
            u + v <= 1 ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1 - u) + (b - d) * (1 - v);
        private static float GroundHeight(float x, float z) => GroundHeight(layout, dressing, x, z);
        private static bool InsidePatch(float x, float z) => dressing.patches.Any(p => x > p.x && x < p.x + (p.width - 1) * p.step && z > p.z && z < p.z + (p.rows - 1) * p.step);
        public static bool InsideBoundary(Point[] polygon, Vector3 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[i]; var b = polygon[j];
                if ((a.z > p.z) != (b.z > p.z) && p.x < (b.x - a.x) * (p.z - a.z) / (b.z - a.z) + a.x) inside = !inside;
            }
            return inside;
        }
        private static bool InsideBoundary(Vector3 p) => InsideBoundary(dressing.boundary, p);
        private static Material GroundMaterial()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Art + "/TerritoryGround.shader");
            if (shader == null) throw new InvalidDataException("Invalid local ground dressing.");
            var material = new Material(shader);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/InteractiveGrass/Textures/T_Terrain_BaseColor.png"));
            material.SetColor("_GrassColor", new Color(.32f,.45f,.24f)); material.SetColor("_DryColor", new Color(.55f,.57f,.37f));
            material.SetColor("_SandColor", new Color(.80f,.81f,.73f)); material.SetColor("_PathColor", new Color(.51f,.49f,.39f));
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + "/MariErmiPaths.png");
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = false; importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            material.SetTexture("_PathMask", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/MariErmiPaths.png"));
            material.SetVector("_DetailBounds", new Vector4(-256, -384, 896, 384));
            ConfigureVillageUseMaterial(material);
            return Save(material, "DressedGround.mat");
        }
        private static void BuildGroundPatches(Transform parent)
        {
            foreach (var p in dressing.patches) BuildGroundPatch(p, parent);
        }
        private static void BuildGroundPatch(GroundPatch p, Transform parent)
        {
                var vertices = new Vector3[p.heights.Length]; var colours = new Color32[vertices.Length]; var triangles = new List<int>();
                for (int r = 0; r < p.rows; r++) for (int c = 0; c < p.width; c++)
                {
                    int i = r * p.width + c; vertices[i] = new Vector3(c * p.step, p.heights[i], r * p.step);
                    colours[i] = new Color32((byte)(p.sand[i] * 255), 0, p.trampled != null && p.trampled.Length == vertices.Length ? (byte)(p.trampled[i] * 255) : (byte)0, 255);
                    bool replaced = dressing.patches.Any(q => q.step < p.step &&
                        p.x + (c + .5f) * p.step > q.x && p.x + (c + .5f) * p.step < q.x + (q.width - 1) * q.step &&
                        p.z + (r + .5f) * p.step > q.z && p.z + (r + .5f) * p.step < q.z + (q.rows - 1) * q.step);
                    if (c < p.width - 1 && r < p.rows - 1 && !replaced) triangles.AddRange(new[] { i, i + p.width, i + 1, i + 1, i + p.width, i + p.width + 1 });
                }
                var mesh = Mesh(vertices, triangles.ToArray(), p.id); mesh.colors32 = colours; EditorUtility.SetDirty(mesh);
                var go = Surface(p.id + " - superficie unica senza sovrapposizioni", mesh, terrainMaterial, parent, true);
                go.position = new Vector3(p.x, 0, p.z);
        }
        private static void AddTreeCollision(Transform visual, Vector3 at, float height)
        {
            var body = Group("Tronco - collisione e ingombro camera", visual.parent); body.position = at;
            var capsule = body.gameObject.AddComponent<CapsuleCollider>(); capsule.height = 3; capsule.radius = .30f + height * .006f; capsule.center = Vector3.up * 1.5f;
            var crown = Group("Chioma - solo camera", body); crown.localPosition = Vector3.up * (height * .65f);
            var box = crown.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(5.2f, height * .62f, 5.2f); box.isTrigger = true;
            crown.gameObject.AddComponent<CameraOcclusionVolume>();
        }

        private static void BuildDressing(Transform player)
        {
            if (!dressing.studyOnly || dressing.schema != "sinis-territory-dressing-r11") throw new InvalidDataException("Invalid C1 dressing.");
            var group = Group("Allestimento C1 - erbe, pietre e tracce di abbandono");
            var rockSource = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Chapter01/RubbleRock.prefab");
            var stoneMaterial = Lit("Pietra costiera", new Color(.57f, .61f, .56f));
            foreach (var rock in dressing.rocks)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(rockSource); go.name = "Pietra calcarea non interattiva"; go.transform.SetParent(group, false);
                go.transform.SetPositionAndRotation(rock.position, Quaternion.Euler(0, rock.yaw, 0));
                foreach (var collider in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
                var renderers = go.GetComponentsInChildren<Renderer>(); var bounds = BoundsOf(renderers);
                go.transform.localScale = new Vector3(rock.width / bounds.size.x, rock.height / bounds.size.y, rock.width * .7f / bounds.size.z);
                foreach (var renderer in renderers) renderer.sharedMaterial = stoneMaterial;
                bounds = BoundsOf(renderers); go.transform.position += Vector3.up * (rock.position.y - bounds.min.y - .035f);
            }
            BuildTimberAndCamps(group); BuildScrub(group); BuildGrass(group, player); BuildBoundary(); BuildRouteClosures();
            group.gameObject.AddComponent<CoastalVegetationMotion>().Configure(player, Array.Empty<Renderer>(), root.GetComponentsInChildren<Renderer>()
                .Where(r => r.sharedMaterials.Any(m => m != null && m.name == "DressingLeaves")).ToArray());
            Debug.Log("TERRITORY DRESSING: " + dressing.grass.Length + " instanced grass clumps, " + dressing.rocks.Length + " rocks, " + dressing.camps.Length + " cold camps; same geography and city outlets.");
        }
        private static Bounds BoundsOf(Renderer[] renderers)
        {
            if (renderers.Length == 0) throw new InvalidDataException("Environmental asset without renderers.");
            var bounds = renderers[0].bounds; foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds); return bounds;
        }
        private static void BuildTimberAndCamps(Transform group)
        {
            var post = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Chapter01/WoodPost.prefab");
            foreach (var item in dressing.timber)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(post); go.name = "Trave caduta fuori dal passaggio"; go.transform.SetParent(group, false);
                float size = BoundsOf(go.GetComponentsInChildren<Renderer>()).size.y;
                go.transform.localScale *= item.length / size; go.transform.rotation = Quaternion.Euler(0, item.yaw, 90);
                go.transform.position = item.position;
                foreach (var collider in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
                var b = BoundsOf(go.GetComponentsInChildren<Renderer>()); go.transform.position += Vector3.up * (item.position.y - b.min.y - .02f);
            }
            var camp = AssetDatabase.LoadAssetAtPath<GameObject>(CrossroadsStudyBuilder.Art + "/Exports/CoastalColdCamp.obj");
            var material = Save(Object.Instantiate(AssetDatabase.LoadAssetAtPath<Material>(CrossroadsStudyBuilder.Data + "/CoastalColdCamp.mat")), "DressingColdCamp.mat");
            foreach (var item in dressing.camps)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(camp); go.name = "Focolare spento - " + item.id; go.transform.SetParent(group, false);
                go.transform.SetPositionAndRotation(item.position + Vector3.up * .015f, Quaternion.Euler(0, item.id == "F1" ? 25 : 148, 0)); go.transform.localScale = new Vector3(-1, 1, 1);
                foreach (var renderer in go.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
            }
        }
        private static void BuildGrass(Transform parent, Transform player)
        {
            var native = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/InteractiveGrass/Models/Grass.fbx").OfType<Mesh>().OrderByDescending(m => m.vertexCount).First();
            var shared = Object.Instantiate(native); shared.name = "Erba condivisa - maschera vento"; shared.triangles = native.triangles;
            if (shared.colors.Length != shared.vertexCount)
                shared.colors32 = shared.vertices.Select(v => new Color32((byte)(255 * Mathf.InverseLerp(shared.bounds.min.y, shared.bounds.max.y, v.y)), 0, 0, 255)).ToArray();
            var source = Save(shared, "DressingGrassShared.asset");
            Debug.Log("GRASS SOURCE: " + source.vertexCount + " vertices; " + source.subMeshCount + " submeshes; " + source.colors32.Length + " vertex colours; bounds " + source.bounds);
            var material = Save(Object.Instantiate(AssetDatabase.LoadAssetAtPath<Material>(CrossroadsStudyBuilder.Data + "/CoastalGrass.mat")), "DressingGrass.mat");
            material.SetColor("_Top_Color", new Color(.50f, .64f, .31f)); material.SetColor("_Bottom_Color", new Color(.19f, .31f, .13f));
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            var groups = dressing.grass.GroupBy(g => new Vector2Int(Mathf.FloorToInt(g.position.x / 16), Mathf.FloorToInt(g.position.z / 16)));
            foreach (var batch in groups)
            {
                var matrices = batch.Select(g => {
                    float scale = g.height / source.bounds.size.y;
                    return Matrix4x4.TRS(g.position - Vector3.up * source.bounds.min.y * scale, Quaternion.Euler(0, g.yaw, 0), Vector3.one * scale);
                }).ToArray();
                if (matrices.Length > 1023) throw new InvalidDataException("Grass chunk exceeds the instancing batch limit.");
                var centre = new Vector3(batch.Average(g => g.position.x), batch.Average(g => g.position.y), batch.Average(g => g.position.z));
                Group("Erbe condivise " + batch.Key, parent).gameObject.AddComponent<TerritoryGrassRenderer>().Configure(source, material, matrices, centre, player);
            }
        }
        private static void BuildScrub(Transform parent)
        {
            string path = CrossroadsStudyBuilder.Art + "/Exports/CoastalScrub.obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidDataException("Missing native scrub export.");
            importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new InvalidDataException("Missing native coastal scrub asset.");
            var material = Lit("Macchia costiera", Color.white);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CrossroadsStudyBuilder.Art + "/Textures/CoastalScrubPalette.png")); EditorUtility.SetDirty(material);
            foreach (var item in dressing.shrubs)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source); go.name = "Macchia costiera - pianta bassa multi-fusto"; go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(item.position, Quaternion.Euler(0, item.yaw, 0));
                float size = BoundsOf(go.GetComponentsInChildren<Renderer>()).size.y;
                go.transform.localScale = new Vector3(-1, 1, 1) * (item.height / size);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();
            }
        }
        private static void BuildBoundary()
        {
            var group = Group("Limite C1 - collisioni nascoste nei boschi e sulla costa"); var p = dressing.boundary;
            for (int i = 0; i < p.Length; i++)
            {
                var a = p[i].Position; var b = p[(i + 1) % p.Length].Position;
                if (Vector3.Distance(a, b) < .01f) continue;
                var go = Group("Confine nascosto " + i, group); go.gameObject.layer = 2;
                var at = (a + b) / 2; at.y = GroundHeight(at.x, at.z) + 1.5f;
                go.SetPositionAndRotation(at, Quaternion.LookRotation(b - a));
                go.gameObject.AddComponent<BoxCollider>().size = new Vector3(.6f, 6, Vector3.Distance(a, b) + .15f);
            }
        }
        private static void BuildRouteClosures()
        {
            var source = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var all = source.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var c = layout.blocks.Single(b => b.id == "C").position;
                foreach (var destination in layout.blocks.Where(b => b.id != "C"))
                {
                    var original = destination.id == "E" ? all.Single(t => t.GetComponent<StoryRouteGateInteractable>()?.GateId == "gf01_salinas_flock") : all.Single(t => t.name == "Strada per Maimoni chiusa");
                    var clone = Object.Instantiate(original.gameObject); clone.name = destination.id == "E" ? "Gregge esistente verso Salinas" : "Strada esistente verso Maimoni"; clone.transform.SetParent(root, false);
                    var at = destination.position; at.y = GroundHeight(at.x, at.z);
                    var forward = destination.position - c; forward.y = 0; forward.Normalize();
                    var rotation = Quaternion.LookRotation(forward);
                    clone.transform.SetPositionAndRotation(at, rotation * (destination.id == "F" ? Quaternion.Euler(0, 90, 0) : Quaternion.identity));
                    var collider = clone.GetComponent<BoxCollider>();
                    if (collider != null) collider.size = destination.id == "E" ? new Vector3(8.8f, 3, .9f) : new Vector3(.5f, 3, 12.8f);
                    var limit = Group("Chiusura C1 " + destination.id); limit.gameObject.layer = 2;
                    limit.SetPositionAndRotation(at + forward * 2 + Vector3.up * 1.5f, rotation);
                    limit.gameObject.AddComponent<BoxCollider>().size = new Vector3(400, 6, .6f);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }
        }
    }
}
