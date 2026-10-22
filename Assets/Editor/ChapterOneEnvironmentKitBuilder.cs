using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Generates new art assets only; never regenerates the playable chapter.
    public static class ChapterOneEnvironmentKitBuilder
    {
        public const string ArtFolder = "Assets/Art/Environment/Chapter01";
        public const string PrefabFolder = "Assets/Prefabs/Environment/Chapter01";
        public const string PreviewPath = "Assets/Scenes/Art/Chapter01_ArtPreview.unity";
        public static readonly string[] ModuleNames =
        {
            "StoneFloor4", "StoneFloor2", "StoneWall4", "StoneCorner4", "StonePillar", "StonePortal4",
            "BronzeDoor2", "BronzeRail4", "StoneStairs4", "ServiceBridge4", "MembraneFrame2",
            "WoodFloor4", "WoodWall4", "WoodRoof4", "WoodPost", "ClothCanopy4", "WoodCrate", "WoodBench",
            "RubbleRock", "CoastalGround4"
        };

        [MenuItem("DIVINIUM/Art/Create Chapter 1 Modular Kit")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save your open scenes before creating the art kit.");
            EnsureFolder(ArtFolder + "/Textures"); EnsureFolder(ArtFolder + "/Materials");
            EnsureFolder(ArtFolder + "/Meshes"); EnsureFolder(PrefabFolder); EnsureFolder("Assets/Scenes/Art");
            Material stone = Material("Stone", "9AABA7", "7D918E", "627572", "BCC8BE", 0);
            Material bronze = Material("Bronze", "9D7646", "B18C54", "765635", "C0A36E", 1);
            Material wood = Material("Wood", "746458", "958275", "564B44", "B39D88", 2);
            Material cloth = Material("Cloth", "C8C0A6", "B6AB91", "968A75", "DDD5BB", 3);
            Material ground = Material("CoastalGround", "838C73", "A3A88C", "697963", "C0BE9E", 4);
            Material membrane = Material("Membrane", "608782", "82A19A", "476D6B", "A3BAB0", 3);

            Module("StoneFloor4", root => Box(root, "Floor", new Vector3(0, -0.125f, 0), new Vector3(4, 0.25f, 4), stone));
            Module("StoneFloor2", root => Box(root, "Floor", new Vector3(0, -0.125f, 0), new Vector3(2, 0.25f, 2), stone));
            Module("StoneWall4", root => Wall(root, stone, bronze));
            Module("StoneCorner4", root =>
            {
                Wall(root, stone, bronze);
                Box(root, "Return", new Vector3(-1.8f, 1.5f, 1.8f), new Vector3(0.4f, 3, 4), stone);
            });
            Module("StonePillar", root =>
            {
                Box(root, "Foot", new Vector3(0, 0.15f, 0), new Vector3(0.8f, 0.3f, 0.8f), stone);
                Box(root, "Shaft", new Vector3(0, 1.5f, 0), new Vector3(0.55f, 2.4f, 0.55f), stone);
                Box(root, "Capital", new Vector3(0, 2.85f, 0), new Vector3(0.8f, 0.3f, 0.8f), bronze);
            });
            Module("StonePortal4", root =>
            {
                Box(root, "Left pier", new Vector3(-1.5f, 1.5f, 0), new Vector3(1, 3, 0.5f), stone);
                Box(root, "Right pier", new Vector3(1.5f, 1.5f, 0), new Vector3(1, 3, 0.5f), stone);
                Box(root, "Lintel", new Vector3(0, 2.7f, 0), new Vector3(2, 0.6f, 0.5f), stone);
                Box(root, "Inlay", new Vector3(0, 2.7f, -0.27f), new Vector3(2, 0.1f, 0.04f), bronze, false);
            });
            Module("BronzeDoor2", root =>
            {
                Box(root, "Door leaf", new Vector3(0, 1.2f, 0), new Vector3(1.96f, 2.4f, 0.18f), bronze);
                Box(root, "Rib", new Vector3(0, 1.2f, -0.11f), new Vector3(0.1f, 2.3f, 0.04f), stone, false);
            });
            Module("BronzeRail4", root => Rail(root, bronze));
            Module("StoneStairs4", root =>
            {
                for (int i = 0; i < 4; i++)
                    Box(root, "Step " + i, new Vector3(0, (i + 1) * 0.125f, -0.75f + i * 0.5f),
                        new Vector3(4, (i + 1) * 0.25f, 0.5f), stone);
            });
            Module("ServiceBridge4", root =>
            {
                Box(root, "Deck", new Vector3(0, -0.125f, 0), new Vector3(4, 0.25f, 2), stone);
                var near = new GameObject("Near rail"); near.transform.SetParent(root, false); near.transform.localPosition = new Vector3(0, 0, -0.9f); Rail(near.transform, bronze);
                var far = new GameObject("Far rail"); far.transform.SetParent(root, false); far.transform.localPosition = new Vector3(0, 0, 0.9f); Rail(far.transform, bronze);
            });
            Module("MembraneFrame2", root =>
            {
                Box(root, "Membrane", new Vector3(0, 1.1f, 0), new Vector3(1.8f, 2, 0.05f), membrane, false);
                Box(root, "Left support", new Vector3(-0.95f, 1.1f, 0), new Vector3(0.1f, 2.2f, 0.15f), bronze);
                Box(root, "Right support", new Vector3(0.95f, 1.1f, 0), new Vector3(0.1f, 2.2f, 0.15f), bronze);
                Box(root, "Top support", new Vector3(0, 2.15f, 0), new Vector3(2, 0.1f, 0.15f), bronze);
            });
            Module("WoodFloor4", root => Box(root, "Floor", new Vector3(0, -0.125f, 0), new Vector3(4, 0.25f, 4), wood));
            Module("WoodWall4", root =>
            {
                Box(root, "Planks", new Vector3(0, 1.25f, 0), new Vector3(4, 2.5f, 0.18f), wood);
                foreach (float x in new[] { -1.85f, 1.85f })
                    Box(root, "Post", new Vector3(x, 1.3f, -0.14f), new Vector3(0.22f, 2.6f, 0.2f), wood);
                Box(root, "Cross beam", new Vector3(0, 1.1f, -0.15f), new Vector3(4, 0.15f, 0.15f), wood);
            });
            Module("WoodRoof4", root =>
            {
                foreach (float sign in new[] { -1f, 1f })
                {
                    var slope = Box(root, "Roof slope", new Vector3(sign, 3, 0), new Vector3(2.32f, 0.16f, 4.4f), wood);
                    slope.localRotation = Quaternion.Euler(0, 0, -sign * 24);
                }
            });
            Module("WoodPost", root => Box(root, "Post", new Vector3(0, 1.3f, 0), new Vector3(0.22f, 2.6f, 0.22f), wood));
            Module("ClothCanopy4", root =>
            {
                Box(root, "Cloth", new Vector3(0, 2.4f, 0), new Vector3(4, 0.06f, 3), cloth, false);
                foreach (float x in new[] { -1.85f, 1.85f })
                    foreach (float z in new[] { -1.35f, 1.35f })
                        Box(root, "Wood support", new Vector3(x, 1.2f, z), new Vector3(0.15f, 2.4f, 0.15f), wood);
            });
            Module("WoodCrate", root =>
            {
                Box(root, "Crate", new Vector3(0, 0.4f, 0), new Vector3(0.8f, 0.8f, 0.8f), wood);
                foreach (float y in new[] { 0.1f, 0.7f })
                    Box(root, "Binding", new Vector3(0, y, 0), new Vector3(0.82f, 0.1f, 0.82f), bronze, false);
            });
            Module("WoodBench", root =>
            {
                Box(root, "Seat", new Vector3(0, 0.48f, 0), new Vector3(1.6f, 0.12f, 0.5f), wood);
                foreach (float x in new[] { -0.55f, 0.55f })
                    Box(root, "Leg", new Vector3(x, 0.21f, 0), new Vector3(0.18f, 0.42f, 0.4f), wood);
            });
            Module("RubbleRock", root =>
            {
                var rock = new GameObject("Fractured stone"); rock.transform.SetParent(root, false);
                var mesh = RockMesh(); rock.AddComponent<MeshFilter>().sharedMesh = mesh;
                rock.AddComponent<MeshRenderer>().sharedMaterial = stone;
                var collider = rock.AddComponent<MeshCollider>(); collider.sharedMesh = mesh; collider.convex = true;
            });
            Module("CoastalGround4", root => Box(root, "Ground", new Vector3(0, -0.125f, 0), new Vector3(4, 0.25f, 4), ground));
            if (!File.Exists(PreviewPath)) CreatePreview();
            AssetDatabase.SaveAssets();
            Debug.Log("C1 modular kit ready: 20 prefabs, 6 point-filtered pixel textures, separate art preview. Playable scenes unchanged.");
        }

        private static void Wall(Transform root, Material stone, Material bronze)
        {
            Box(root, "Stone", new Vector3(0, 1.5f, 0), new Vector3(4, 3, 0.4f), stone);
            Box(root, "Bronze inlay", new Vector3(0, 0.45f, -0.22f), new Vector3(4, 0.08f, 0.04f), bronze, false);
        }

        private static void Rail(Transform root, Material material)
        {
            foreach (float x in new[] { -1.85f, 0, 1.85f })
                Box(root, "Upright", new Vector3(x, 0.5f, 0), new Vector3(0.1f, 1, 0.1f), material);
            Box(root, "Rail", new Vector3(0, 0.95f, 0), new Vector3(4, 0.1f, 0.1f), material);
        }

        private static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool collision = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name;
            box.transform.SetParent(parent, false); box.transform.localPosition = position; box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            var filter = box.GetComponent<MeshFilter>();
            filter.sharedMesh = BoxMesh(filter.sharedMesh, size);
            if (!collision) Object.DestroyImmediate(box.GetComponent<Collider>());
            return box.transform;
        }

        private static Mesh BoxMesh(Mesh cube, Vector3 size)
        {
            string name = FormattableString.Invariant($"Box_{size.x:0.###}_{size.y:0.###}_{size.z:0.###}");
            string path = ArtFolder + "/Meshes/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (existing != null) return existing;
            var mesh = Object.Instantiate(cube); mesh.name = name;
            var uv = mesh.uv; var normals = mesh.normals;
            for (int i = 0; i < uv.Length; i++)
            {
                // One 32px tile per metre on every face, regardless of module dimensions.
                Vector2 scale = Mathf.Abs(normals[i].y) > 0.5f ? new Vector2(size.x, size.z)
                    : Mathf.Abs(normals[i].x) > 0.5f ? new Vector2(size.z, size.y) : new Vector2(size.x, size.y);
                uv[i] = Vector2.Scale(uv[i], scale);
            }
            mesh.uv = uv; AssetDatabase.CreateAsset(mesh, path); return mesh;
        }

        private static void Module(string name, Action<Transform> build)
        {
            string path = PrefabFolder + "/" + name + ".prefab";
            if (File.Exists(path)) return;
            var root = new GameObject(name);
            try { build(root.transform); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { Object.DestroyImmediate(root); }
        }

        private static Material Material(string name, string a, string b, string c, string d, int pattern)
        {
            string path = ArtFolder + "/Materials/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            string texturePath = ArtFolder + "/Textures/" + name + ".png";
            if (!File.Exists(texturePath))
            {
                Color[] palette = { Hex(a), Hex(b), Hex(c), Hex(d) };
                var texture = new Texture2D(32, 32, TextureFormat.RGB24, false);
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        int seed = (x * 17 + y * 31 + x * y * 7) & 31;
                        int index = seed < 3 ? 1 : seed == 8 ? 3 : 0;
                        if (pattern == 0 && (x == 0 || y == 0)) index = 1;
                        if (pattern == 1 && (x % 16 == 0 || y % 16 == 0)) index = 2;
                        if (pattern == 2 && (x % 8 == 0 || seed == 15)) index = 2;
                        if (pattern == 3 && x % 4 == 0 && y % 4 == 0) index = 1;
                        texture.SetPixel(x, y, palette[index]);
                    }
                texture.Apply(); File.WriteAllBytes(texturePath, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Repeat; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new MissingReferenceException("URP Lit shader missing.");
            var material = new Material(shader) { name = name };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white); material.SetFloat("_Smoothness", 0.12f);
            material.SetFloat("_Metallic", pattern == 1 ? 0.3f : 0f);
            AssetDatabase.CreateAsset(material, path); return material;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color); return color;
        }

        private static Mesh RockMesh()
        {
            string path = ArtFolder + "/Meshes/FracturedStone.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (existing != null) return existing;
            Vector3[] points = { new Vector3(-0.9f, 0, -0.6f), new Vector3(0.8f, 0, -0.5f), new Vector3(0.65f, 0, 0.7f), new Vector3(-0.7f, 0, 0.65f),
                new Vector3(-0.45f, 0.8f, -0.35f), new Vector3(0.35f, 1.05f, -0.25f), new Vector3(0.3f, 0.7f, 0.4f), new Vector3(-0.35f, 0.6f, 0.3f) };
            int[] faces = { 0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0, 4, 7, 6, 4, 6, 5, 0, 1, 2, 0, 2, 3 };
            var vertices = new Vector3[faces.Length]; var triangles = new int[faces.Length]; var uv = new Vector2[faces.Length];
            for (int i = 0; i < faces.Length; i++) { vertices[i] = points[faces[i]]; triangles[i] = i; uv[i] = new Vector2(points[faces[i]].x, points[faces[i]].z); }
            var mesh = new Mesh { name = "Fractured stone - flat shaded", vertices = vertices, triangles = triangles, uv = uv };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, path); return mesh;
        }

        private static void CreatePreview()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the active scene before creating the art preview.");
            try
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.ambientLight = new Color(0.6f, 0.65f, 0.63f);
                var light = new GameObject("Preview daylight").AddComponent<Light>(); light.type = LightType.Directional;
                light.intensity = 1.2f; light.transform.rotation = Quaternion.Euler(45, -30, 0);
                var camera = new GameObject("Preview Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
                camera.orthographic = true; camera.orthographicSize = 6.2f;
                camera.transform.position = new Vector3(0, 9, -13); camera.transform.LookAt(new Vector3(0, 0, 1));
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.18f, 0.25f, 0.24f);
                var angelic = new GameObject("01 - Cells and Veins modules").transform;
                for (int x = -1; x <= 1; x++)
                    for (int z = 0; z < 3; z++) Place("StoneFloor4", angelic, new Vector3(x * 4, 0, z * 4));
                Place("StonePortal4", angelic, new Vector3(0, 0, 5));
                Place("StoneWall4", angelic, new Vector3(-4, 0, 5));
                Place("StoneWall4", angelic, new Vector3(4, 0, 5));
                Place("StonePillar", angelic, new Vector3(-3, 0, 1)); Place("StonePillar", angelic, new Vector3(3, 0, 1));
                Place("MembraneFrame2", angelic, new Vector3(-4, 0, 3));
                Place("BronzeDoor2", angelic, new Vector3(0, 0, 9));
                Place("StoneStairs4", angelic, new Vector3(4, 0, 7));
                Place("ServiceBridge4", angelic, new Vector3(-4, 0, 7));
                var human = new GameObject("02 - Sa Domu and coast modules").transform;
                for (int z = 0; z < 3; z++) Place("CoastalGround4", human, new Vector3(8, 0, z * 4));
                Place("WoodFloor4", human, new Vector3(8, 0.02f, 4));
                Place("WoodWall4", human, new Vector3(8, 0, 6));
                Place("WoodRoof4", human, new Vector3(8, 0, 4));
                Place("WoodPost", human, new Vector3(6.2f, 0, 2.2f)); Place("WoodPost", human, new Vector3(9.8f, 0, 2.2f));
                Place("WoodCrate", human, new Vector3(9, 0, 0)); Place("WoodBench", human, new Vector3(7, 0, 0));
                Place("ClothCanopy4", human, new Vector3(8, 0, 9)); Place("RubbleRock", human, new Vector3(6.8f, 0, -1));
                var kaelo = JonahSpriteBuilder.CreateVisual("Kaelo - scale reference",
                    AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(KaeloSpriteBuilder.ProfilePath), null, Vector3.back, false);
                kaelo.transform.position = new Vector3(-0.8f, 0, 0);
                var jonah = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(JonahSpriteBuilder.PrefabPath));
                jonah.name = "Jonah - scale reference"; jonah.transform.position = new Vector3(0.8f, 0, 0);
                EditorSceneManager.SaveScene(scene, PreviewPath);
            }
            finally
            {
                if (setup.Any(value => value.isLoaded && value.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void Place(string name, Transform parent, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + name + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false); instance.transform.localPosition = position;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/'); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
