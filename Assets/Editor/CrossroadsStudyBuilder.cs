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
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class CrossroadsStudyBuilder
    {
        public const string ScenePath="Assets/Scenes/Studies/Chapter01_CrossroadsStudy.unity";
        public const string Art="Assets/Art/Environment/Chapter01/Crossroads";
        public const string Data="Assets/GameData/Story/Chapter01/CrossroadsStudy";
        [Serializable] public sealed class Point {public string id,name;public float x,z;public Vector3 Position=>new Vector3(x,0,z);}
        [Serializable] public sealed class Route {public string id;public Point[] points;}
        [Serializable] public sealed class Grid {public float x,z,step;public int columns,rows;}
        [Serializable] public sealed class Surroundings {public float[] x,z,heights;}
        [Serializable] public sealed class Layout {public bool studyOnly;public Grid grid;public float[] heights;public int[] surfaces,dry;public Point[] points;public Route[] routes;public Point atlantide;public Surroundings surroundings;}
        private static Layout layout;
        private static Transform terrainRoot;
        public static Layout Read()=>layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Art+"/CrossroadsStudy.json"));

        [MenuItem("DIVINIUM/Studies/Open Crossroads Study")]
        public static void OpenStudy()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!File.Exists(ScenePath))throw new FileNotFoundException("Build and verify the study before opening it.",ScenePath);
            EditorSceneManager.OpenScene(ScenePath);
        }
        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();layout=Read();dressing=ReadDressing();
                if(!layout.studyOnly)throw new InvalidDataException("This builder only creates an isolated study scene.");
                Directory.CreateDirectory(Data);Directory.CreateDirectory("Assets/Scenes/Studies");AssetDatabase.Refresh();
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                terrainRoot=new GameObject("Crocevia - studio percorribile, fuori campagna").transform;
                BuildTerrain();BuildSurroundings();BuildBanks();BuildWater();BuildHouses();AtlantisLandmarkBuilder.Build();AtlantisLandmarkBuilder.PlaceStudy(terrainRoot,layout);
                var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Player.prefab"));
                var a=layout.points.Single(p=>p.id=="A");var start=a.Position+Vector3.left*4;
                player.transform.SetPositionAndRotation(OnGround(start)+Vector3.up*.08f,Quaternion.Euler(0,-90,0));
                var cameraRoot=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));cameraRoot.tag="MainCamera";
                var camera=cameraRoot.GetComponent<Camera>();camera.nearClipPlane=.12f;camera.farClipPlane=650;camera.backgroundColor=new Color(.58f,.72f,.76f);
                var rig=cameraRoot.AddComponent<ZoneCameraController>();
                var profile=SaveAsset(ScriptableObject.CreateInstance<CameraProfile>(),"CoastalCamera.asset");
                profile.Configure(new Vector3(8,3.1f,0),Vector3.up*1.15f,64,9,11);
                rig.Configure(player.transform,profile);rig.ConfigureStability(.2f,0,.2f);rig.ConfigureOcclusionAvoidance(true,Physics.DefaultRaycastLayers,.24f,.12f,1.1f);
                rig.ConfigureCameraVolumes(true);rig.ConfigureCloseFraming(4.5f,80);
                var controls=StudyControls();var orbit=cameraRoot.AddComponent<OpenZoneCameraOrbit>();orbit.Configure(profile,controls);
                var reader=new SerializedObject(player.GetComponent<PlayerInputReader>());reader.FindProperty("inputActions").objectReferenceValue=controls;reader.ApplyModifiedPropertiesWithoutUndo();
                player.GetComponent<PlayerMotor>().SetMovementCamera(cameraRoot.transform);player.GetComponent<PlayerMotor>().ConfigureCameraInputContinuity(false);
                BuildVegetation(player.transform);BuildCoastalDetails();BuildPlayableBoundary();BuildRouteClosures();BuildColdCamps();
                BuildCompanion(player.GetComponent<PlayerMotor>());Lighting();
                Physics.SyncTransforms();rig.SnapToActiveProfile();Audit(scene);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Cannot save crossroads study.");
                Debug.Log("CROSSROADS STUDY BUILT: new scene only; real horizontal geography compressed 1:40, authored study elevations, source house model, selected repository foliage, opt-in orbit and no save session or campaign transitions.");
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        private static T SaveAsset<T>(T created,string file)where T:Object
        {
            string path=Data+"/"+file;var old=AssetDatabase.LoadAssetAtPath<T>(path);
            if(old==null){created.name=Path.GetFileNameWithoutExtension(file);AssetDatabase.CreateAsset(created,path);return created;}
            created.name=Path.GetFileNameWithoutExtension(file);EditorUtility.CopySerialized(created,old);Object.DestroyImmediate(created);EditorUtility.SetDirty(old);return old;
        }
        private static Material Lit(string name,Color color,Texture texture=null)
        {
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.SetColor("_BaseColor",color);
            material.SetFloat("_Smoothness",.05f);if(texture!=null){material.SetTexture("_BaseMap",texture);material.SetTextureScale("_BaseMap",Vector2.one*.2f);}
            return SaveAsset(material,name+".mat");
        }
        private static MeshRenderer Surface(string name,Mesh mesh,Material[] materials,Transform parent=null,bool collider=false)
        {
            var root=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));root.transform.SetParent(parent??terrainRoot,false);
            root.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=root.GetComponent<MeshRenderer>();renderer.sharedMaterials=materials;
            if(collider)root.AddComponent<MeshCollider>().sharedMesh=mesh;return renderer;
        }
        private static Mesh BuildTerrain()
        {
            var g=layout.grid;var vertices=new Vector3[layout.heights.Length];var uv=new Vector2[vertices.Length];
            var triangles=new List<int>();var colors=new Color[vertices.Length];
            for(int row=0;row<=g.rows;row++)for(int col=0;col<=g.columns;col++){
                int i=row*(g.columns+1)+col;vertices[i]=new Vector3(g.x+col*g.step,layout.heights[i],g.z+row*g.step);uv[i]=new Vector2(vertices[i].x,vertices[i].z);colors[i]=GroundWeights(vertices[i]);
                if(row==g.rows||col==g.columns)continue;
                int next=i+g.columns+1;triangles.AddRange(new[]{i,next,i+1,i+1,next,next+1});
            }
            var mesh=new Mesh{name="Real coast - authored low relief",indexFormat=IndexFormat.UInt32};mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh=SaveAsset(mesh,"CoastalTerrain.asset");
            Surface("Terreno reale - quote di studio",mesh,new[]{GroundMaterial()},collider:true);return mesh;
        }
        public static float Height(Layout data,float x,float z)
        {
            var g=data.grid;float fx=Mathf.Clamp((x-g.x)/g.step,0,g.columns),fz=Mathf.Clamp((z-g.z)/g.step,0,g.rows);
            int c=Mathf.Min(Mathf.FloorToInt(fx),g.columns-1),r=Mathf.Min(Mathf.FloorToInt(fz),g.rows-1),i=r*(g.columns+1)+c;
            return Mathf.Lerp(Mathf.Lerp(data.heights[i],data.heights[i+1],fx-c),Mathf.Lerp(data.heights[i+g.columns+1],data.heights[i+g.columns+2],fx-c),fz-r);
        }
        private static Vector3 OnGround(Vector3 p)=>new Vector3(p.x,Height(layout,p.x,p.z),p.z);
        private static void BuildBanks()
        {
            var root=new GameObject("Limiti anticaduta invisibili - studio").transform;root.SetParent(terrainRoot,false);var g=layout.grid;
            bool Dry(int c,int r)=>layout.heights[r*(g.columns+1)+c]>.12f;
            void Barrier(Vector3 center,Vector3 size){var go=new GameObject("Margine acqua");go.layer=2;go.transform.SetParent(root,false);go.transform.position=center;go.AddComponent<BoxCollider>().size=size;}
            for(int r=0;r<g.rows;r++){
                int start=-1;
                for(int c=0;c<=g.columns;c++){
                    bool edge=c<g.columns&&Dry(c,r)!=Dry(c,r+1);
                    if(edge&&start<0)start=c;
                    if(!edge&&start>=0){Barrier(new Vector3(g.x+(start+c)*.5f*g.step,1.1f,g.z+(r+.5f)*g.step),new Vector3((c-start)*g.step+.08f,3,.12f));start=-1;}
                }
            }
            for(int c=0;c<g.columns;c++){
                int start=-1;
                for(int r=0;r<=g.rows;r++){
                    bool edge=r<g.rows&&Dry(c,r)!=Dry(c+1,r);
                    if(edge&&start<0)start=r;
                    if(!edge&&start>=0){Barrier(new Vector3(g.x+(c+.5f)*g.step,1.1f,g.z+(start+r)*.5f*g.step),new Vector3(.12f,3,(r-start)*g.step+.08f));start=-1;}
                }
            }
            foreach(float x in new[]{g.x,g.x+g.columns*g.step})Barrier(new Vector3(x,1.1f,g.z+g.rows*g.step/2),new Vector3(.2f,5,g.rows*g.step));
            foreach(float z in new[]{g.z,g.z+g.rows*g.step})Barrier(new Vector3(g.x+g.columns*g.step/2,1.1f,z),new Vector3(g.columns*g.step,5,.2f));
        }
        private static void BuildWater()
        {
            var source=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");var material=new Material(source);
            material.SetFloat("_InteractionRippleCutoff",1.1f);material.SetFloat("_WaveAmplitude",.007f);material.SetFloat("_WaveFrequency",.13f);
            material.SetFloat("_NormalStrength",.009f);material.SetFloat("_RefractionStrength",.001f);material.SetFloat("_Shineness",.025f);
            material.SetColor("_ShallowWater",new Color(.18f,.42f,.43f,.9f));material.SetColor("_DeepWater",new Color(.06f,.22f,.28f,.95f));
            material=SaveAsset(material,"CoastalWater.mat");
            // Subdivide the horizon plane so vertex fog and tiny waves remain local near the shore.
            const int side=201;var vertices=new Vector3[side*side];var uv=new Vector2[vertices.Length];var triangles=new List<int>();
            for(int r=0;r<side;r++)for(int c=0;c<side;c++){
                int i=r*side+c;vertices[i]=new Vector3(-2500+c*25,0,-2500+r*25);uv[i]=new Vector2(c/200f,r/200f);
                if(r<side-1&&c<side-1)triangles.AddRange(new[]{i,i+side,i+1,i+1,i+side,i+side+1});
            }
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32,vertices=vertices,uv=uv};mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh=SaveAsset(mesh,"CoastalWater.asset");
            var renderer=Surface("Mare e stagni - livello di studio",mesh,new[]{material});renderer.gameObject.layer=4;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        private static void BuildHouses()
        {
            const string modelPath=Art+"/Exports/CoastalHouse.obj";
            var importer=(ModelImporter)AssetImporter.GetAtPath(modelPath);importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importNormals=ModelImporterNormals.Import;importer.isReadable=true;importer.SaveAndReimport();
            var material=Lit("CoastalHouse",Color.white,AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Textures/CoastalHousePalette.png"));material.SetTextureScale("_BaseMap",Vector2.one);
            var d=layout.points.Single(p=>p.id=="D").Position;
            int index=0;
            foreach(var offset in new[]{Vector3.zero,new Vector3(4,0,12),new Vector3(8,0,-12)}){
                var house=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
                house.name="Casa indicativa "+(++index)+" - numero da approvare";house.transform.SetParent(terrainRoot,false);
                house.transform.SetPositionAndRotation(OnGround(d+offset),Quaternion.Euler(0,-90+offset.z*.5f,0));house.transform.localScale=new Vector3(-1,1,1);
                foreach(var renderer in house.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=Enumerable.Repeat(material,renderer.sharedMaterials.Length).ToArray();
                // Keep physics outside the mirrored OBJ hierarchy: PhysX box colliders require positive scale.
                var collision=new GameObject("Collisione abitazione "+index).transform;collision.SetParent(terrainRoot,false);
                collision.SetPositionAndRotation(house.transform.position,house.transform.rotation);
                var box=collision.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,1.4f,0);box.size=new Vector3(6.05f,2.8f,7.1f);
            }
        }
        private static InputActionAsset StudyControls()
        {
            const string path=Data+"/StudyControls.asset";var existing=AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);if(existing!=null)return existing;
            var asset=InputActionAsset.FromJson(File.ReadAllText("Assets/InputSystem_Actions.inputactions"));asset.name="Crossroads Study Controls";
            var player=asset.FindActionMap("Player",true);
            var look=player.AddAction("CameraLook",InputActionType.Value,expectedControlLayout:"Vector2");look.AddBinding("<Mouse>/delta",groups:"Keyboard&Mouse");look.AddBinding("<Gamepad>/rightStick",groups:"Gamepad");
            player.AddAction("CameraDrag",InputActionType.Button,expectedControlLayout:"Button").AddBinding("<Mouse>/rightButton",groups:"Keyboard&Mouse");
            var center=player.AddAction("CameraRecenter",InputActionType.Button,expectedControlLayout:"Button");center.AddBinding("<Keyboard>/c",groups:"Keyboard&Mouse");center.AddBinding("<Gamepad>/rightStickPress",groups:"Gamepad");
            AssetDatabase.CreateAsset(asset,path);return asset;
        }
        private static void Lighting()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.62f,.72f,.78f);RenderSettings.ambientEquatorColor=new Color(.48f,.51f,.47f);RenderSettings.ambientGroundColor=new Color(.25f,.29f,.25f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.62f,.73f,.77f);RenderSettings.fogStartDistance=320;RenderSettings.fogEndDistance=620;
            var sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_SkyTint",new Color(.52f,.65f,.77f));sky.SetColor("_GroundColor",new Color(.32f,.38f,.36f));sky.SetFloat("_SunSize",.025f);sky.SetFloat("_AtmosphereThickness",.9f);RenderSettings.skybox=SaveAsset(sky,"CoastalSky.asset");
            var sun=new GameObject("Alba - luce orientale").AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.87f,.67f);sun.intensity=1.3f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(16,-95,0);RenderSettings.sun=sun;
        }
        public static void Audit(Scene scene)
        {
            var roots=scene.GetRootGameObjects();var transforms=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            if(transforms.Any(t=>t.GetComponent<DiviniumShardana.SaveSystem.GameSaveSession>()!=null||t.GetComponent<StorySceneExitInteractable>()!=null))throw new InvalidOperationException("Study must not own real saves or campaign exits.");
            foreach(var filter in transforms.Select(t=>t.GetComponent<MeshFilter>()).Where(m=>m!=null))if(filter.sharedMesh==null)throw new InvalidDataException("Missing mesh "+filter.name);
            foreach(var renderer in transforms.Select(t=>t.GetComponent<Renderer>()).Where(r=>r!=null))foreach(var material in renderer.sharedMaterials)
                if(material==null||material.shader==null||ShaderUtil.ShaderHasError(material.shader))throw new InvalidDataException("Missing/invalid study material on "+renderer.name);
            Debug.Log("CROSSROADS STUDY AUDIT: "+transforms.Length+" transforms; all meshes/materials assigned, no campaign save session or exits.");
        }
    }
}
