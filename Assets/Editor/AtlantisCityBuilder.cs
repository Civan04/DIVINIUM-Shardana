using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class AtlantisCityBuilder
    {
        public const string Art = "Assets/Art/Environment/Atlantis/City";
        public const string PrefabPath = "Assets/Prefabs/Environment/Atlantis/AtlantisCity.prefab";
        public const string ScenePath = "Assets/Scenes/Studies/AtlantisCityReview.unity";
        public const string Evidence = "/home/ivan-pc/.local/share/divinium-verification/atlantis-definitive-20261202/evidence";

        [MenuItem("DIVINIUM/Studies/Open Atlantis City Review")]
        public static void OpenReview() => EditorSceneManager.OpenScene(ScenePath);

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Art + "/Unity"); AssetDatabase.Refresh();
                var textureImporter = (TextureImporter)AssetImporter.GetAtPath(Art + "/Textures/AtlantisCityPalette.png");
                // Palette tiles must not blend into one grey average at long viewing distances.
                textureImporter.mipmapEnabled = false; textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.wrapMode = TextureWrapMode.Clamp; textureImporter.filterMode = FilterMode.Bilinear;
                textureImporter.SaveAndReimport();
                var material = new Material(Shader.Find("DIVINIUM/Atlantis City")) { name = "AtlantisCity" };
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/AtlantisCityPalette.png"));
                material.SetFloat("_Smoothness", .22f); material.SetFloat("_FogLimit", .2f);
                material = Save(material, "AtlantisCity.mat");
                string objPath = Art + "/Exports/AtlantisCity.obj";
                var importer = (ModelImporter)AssetImporter.GetAtPath(objPath);
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(objPath));
                var root = new GameObject("AtlantisCity - 1 unit per metre");
                try
                {
                    var filters = model.GetComponentsInChildren<MeshFilter>();
                    if (filters.Length == 0) throw new InvalidDataException("Native city export has no meshes.");
                    var mesh = new Mesh { name = "AtlantisCity", indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(filters.Select(f => new CombineInstance { mesh = f.sharedMesh,
                        transform = model.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray(), true, true);
                    mesh.RecalculateBounds(); mesh = Save(mesh, "AtlantisCity.asset");
                    var geo = new GameObject("Native Blockbench geometry", typeof(MeshFilter), typeof(MeshRenderer));
                    geo.transform.SetParent(root.transform, false); geo.transform.localScale = new Vector3(-1, 1, 1);
                    geo.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = geo.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                }
                finally { Object.DestroyImmediate(model); Object.DestroyImmediate(root); }
                BuildReviewScene(); AssetDatabase.SaveAssets();
                Debug.Log("ATLANTIS CITY BUILT: native exterior, fixed geographic footprint, isolated review scene; campaign unchanged.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static T Save<T>(T value, string name) where T : Object
        {
            string path = Art + "/Unity/" + name; var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }

        private static void BuildReviewScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            model.name = "AtlantisCity - shared native model";
            var light = new GameObject("Dawn sun", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional; light.color = new Color(1, .87f, .72f); light.intensity = 1.15f;
            light.transform.rotation = Quaternion.Euler(22, 225, 0); light.shadows = LightShadows.Soft;
            RenderSettings.sun = light; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.71f, .77f, .8f);
            RenderSettings.ambientEquatorColor = new Color(.51f, .56f, .51f); RenderSettings.ambientGroundColor = new Color(.29f, .32f, .28f);
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/StudySky.mat");
            RenderSettings.fog = false;
            var water = new GameObject("Review water - existing approved shader", typeof(MeshFilter), typeof(MeshRenderer));
            var mesh = new Mesh { name = "ReviewWater" };
            mesh.vertices = new[] { new Vector3(-50000, 0, -50000), new Vector3(-50000, 0, 50000), new Vector3(50000, 0, 50000), new Vector3(50000, 0, -50000) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.RecalculateNormals(); water.GetComponent<MeshFilter>().sharedMesh = Save(mesh, "ReviewWater.asset");
            water.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/StudyWater.mat");
            var near = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>(); near.tag = "MainCamera";
            near.nearClipPlane = .1f; near.farClipPlane = 120; near.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
            var far = new GameObject("Distant Camera", typeof(Camera)).GetComponent<Camera>();
            far.transform.SetParent(near.transform, false); far.nearClipPlane = 4; far.farClipPlane = 150000;
            far.clearFlags = CameraClearFlags.Skybox; far.GetUniversalAdditionalCameraData().cameraStack.Add(near);
            SetView(near, far, new Vector3(-6700, 5800, -7400), new Vector3(0, 600, 0), 52);
            var layout = TerritoryScaleStudyBuilder.Read();
            foreach (var actor in layout.shore.actors)
            {
                string path = actor.id == "K" ? "Assets/Art/Characters/Kaelo/kaelo_idle_fronte.png" : "Assets/Art/Characters/Jonah/idle_cardinali/jonah_fronte_idle.png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var go = new GameObject(actor.id + " - shore scale reference", typeof(SpriteRenderer));
                go.GetComponent<SpriteRenderer>().sprite = sprite;
                go.transform.position = actor.position - layout.cityCentre + Vector3.up * .85f;
                go.transform.localScale = Vector3.one * (1.7f / sprite.bounds.size.y);
                go.transform.rotation = Quaternion.Euler(0, layout.shore.cameraYaw, 0);
            }
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Cannot save city review scene.");
        }

        public static void SetView(Camera near, Camera far, Vector3 position, Vector3 target, float fov)
        {
            near.transform.position = position; near.transform.LookAt(target); near.fieldOfView = far.fieldOfView = fov;
        }
    }
}
