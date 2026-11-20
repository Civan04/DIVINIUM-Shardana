using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsBendBuilder
    {
        public const string RootName="Gomito del primo canale";
        public static readonly Vector3 Origin=new Vector3(-27.5f,0,-34.5f);
        public static readonly Rect Footprint=Rect.MinMaxRect(-36.1f,-34.5f,-27.1f,-25.9f);
        public static bool GroundAt(float x,float z,out float y)
        {
            y=.025f;float dx=x-Origin.x,dz=z-Origin.z;
            // The conceptual route must not jump across the outer walls at grid centres.
            if(dx<=-7.999f)return false;
            if(dz>=7.999f)return false;
            if(dx>=-8.00001f&&dx<=.00001f&&dz>=-.00001f&&dz<=8.00001f)
            {float radius=Mathf.Sqrt(dx*dx+dz*dz);return radius<=2.5f||radius>=5;}
            return false;
        }
        [Serializable] private sealed class Report
        {
            public List<string> allowedOriginalIds=new List<string>();
            public List<string> removedOriginalIds=new List<string>();
            public List<string> removedGeometry=new List<string>();
        }
        public static void BuildInIsolatedProject()
        {
            try
            {
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                string before=File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var nodes=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var world=nodes.Single(t=>t.name==VeinsDungeonBuilder.RootName);
                if(world.Find(RootName)!=null)throw new InvalidOperationException("Preserve the existing bend arrangement.");
                var report=new Report();
                void Touch(Object o){string id=GlobalObjectId.GetGlobalObjectIdSlow(o).targetObjectId.ToString();if(id!="0"&&!report.allowedOriginalIds.Contains(id))report.allowedOriginalIds.Add(id);}
                void Remove(Transform t)
                {
                    foreach(var c in t.GetComponentsInChildren<Component>(true))
                        if(!(c is Transform||c is Renderer||c is MeshFilter||c is Collider||c is Light||c is MapSightSurface||c is CameraZone))
                            throw new InvalidOperationException("Refusing functional deletion: "+t.name);
                    Touch(t.parent);report.removedGeometry.Add(t.name+" "+t.position);Object.DestroyImmediate(t.gameObject);
                }
                var channel=world.Find(VeinsChannelBuilder.RootName);
                Remove(channel.Find("Raccordo al blockout del Primo Battito"));
                foreach(var name in new[]{"Camera raccordo conservato","Luce raccordo"})Remove(channel.Find(name));
                foreach(Transform t in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())
                    if(Footprint.Contains(new Vector2(t.position.x,t.position.z)))Remove(t);
                VeinsArrivalRoomCleanup.TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/DryWalkways.asset"),new[]{Footprint});
                var stone=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
                VeinsArrivalRoomBuilder.Import("VeinsChannelBend",stone);
                Touch(world);var root=Group(world,RootName,Origin);
                var model=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/VeinsChannelBend.prefab"))).transform;
                model.SetParent(root,false);
                var gate=world.Find("1 - Sotto l'Arena/Passaggio dopo il reclutamento");Touch(gate);gate.position=new Vector3(-34,0,-26);
                var camera=nodes.Where(t=>t!=null).Select(t=>t.GetComponent<ZoneCameraController>()).Single(c=>c!=null);
                Zone(root,"Camera del gomito",new Vector3(-4,2,3.5f),new Vector3(8.5f,7,8),"BendCamera",new Vector3(-3.8f,2.8f,-4),camera,43);
                Zone(root,"Camera uscita est",new Vector3(-1.2f,2,5),new Vector3(2.5f,7,6),"BendExitCamera",new Vector3(-5.5f,2.8f,0),camera,44);
                Zone(root,"Camera accesso B conservato",new Vector3(-6.5f,2,8),new Vector3(3.3f,7,3),"ChannelOutletCamera",new Vector3(0,2.6f,-4.4f),camera,45);
                for(int i=0;i<12;i++)foreach(float r in new[]{2.625f,4.875f})
                {
                    float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;
                    var p=new Vector3(-r*Mathf.Cos(a),1.3f,r*Mathf.Sin(a));
                    var q=new Vector3(-r*Mathf.Cos(b),1.3f,r*Mathf.Sin(b));
                    var edge=Group(root,"Bordo curvo acqua "+r+" "+i,(p+q)/2);edge.gameObject.layer=2;
                    edge.rotation=Quaternion.LookRotation(q-p,Vector3.up);
                    edge.gameObject.AddComponent<BoxCollider>().size=new Vector3(.14f,3,Vector3.Distance(p,q)+.035f);
                    edge.gameObject.AddComponent<MapSightSurface>();
                }
                Light(root,"Riflesso verde della curva",new Vector3(-6,2.6f,3),new Color(.58f,.77f,.72f),10,10);
                Light(root,"Luce calda banchina est",new Vector3(-1.7f,2.7f,6),new Color(.92f,.82f,.65f),9,10);
                TuneWater(root);
                var stage=nodes.Where(t=>t!=null).Select(t=>t.GetComponent<CombatWorldStage>()).Single(c=>c!=null);Touch(stage);
                var data=new SerializedObject(stage);var list=data.FindProperty("explorationVisuals");
                var renderers=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue)
                    .Where(r=>r!=null).Concat(root.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                list.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save bend.");
                var after=new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));
                report.removedOriginalIds=Ids(before).Where(id=>!after.Contains(id)).ToList();
                File.WriteAllText("VeinsBendPatch.json",JsonUtility.ToJson(report,true));
                Debug.Log("VEINS BEND BUILT: continuous curved channel, two solid banks, 24 movement-only edges, retained B through temporary north access.");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static IEnumerable<string> Ids(string s)=>Regex.Matches(s,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
        public static void RefreshInIsolatedProject()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
            var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            var gate=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Passaggio dopo il reclutamento");
            var bend=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
            var obsolete=bend.Find("Chiusura provvisoria verso la futura galleria B");if(obsolete!=null)Object.DestroyImmediate(obsolete.gameObject);
            var stage=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CombatWorldStage>(true)).Single();
            var data=new SerializedObject(stage);var list=data.FindProperty("explorationVisuals");
            for(int i=list.arraySize-1;i>=0;i--)if(list.GetArrayElementAtIndex(i).objectReferenceValue==null)
            {list.GetArrayElementAtIndex(i).objectReferenceValue=null;list.DeleteArrayElementAtIndex(i);}
            data.ApplyModifiedPropertiesWithoutUndo();
            gate.position=new Vector3(-34,0,-26);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);EditorApplication.Exit(0);
        }
        private static Transform Group(Transform parent,string name,Vector3 p)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        private static void Zone(Transform root,string name,Vector3 p,Vector3 size,string file,Vector3 offset,ZoneCameraController camera,int priority)
        {
            string path=VeinsDungeonBuilder.Data+"/"+file+".asset";var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(path);
            if(profile==null){profile=ScriptableObject.CreateInstance<CameraProfile>();profile.Configure(offset,new Vector3(0,1,.2f),58,7,9);AssetDatabase.CreateAsset(profile,path);}
            var t=Group(root,name,p);t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<CameraZone>().Configure(profile,camera,priority);
        }
        private static void Light(Transform root,string name,Vector3 p,Color c,float intensity,float range)
        {var l=Group(root,name,p).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;}
        private static void TuneWater(Transform root)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");
            // The upstream graph multiplies UVs by SurfaceScale, then uses noise scale 20.
            foreach(var v in new[]{("_SurfaceScale",.32f),("_NormalStrength",.012f),("_RefractionStrength",.0015f),
                ("_WaterSpeed",.035f),("_WaveAmplitude",.012f),("_WaveFrequency",.25f),("_WaveSpeed",.18f),("_Shineness",.07f)})
            {if(!material.HasProperty(v.Item1))throw new InvalidOperationException("Missing water property "+v.Item1);material.SetFloat(v.Item1,v.Item2);}
            EditorUtility.SetDirty(material);
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int i=0;i<=24;i++)
            {
                float a=i*Mathf.PI/48;
                foreach(float r in new[]{4.75f,2.75f})
                {vertices.Add(new Vector3(-r*Mathf.Cos(a),-.7f,r*Mathf.Sin(a)));uv.Add(new Vector2(r==4.75f?0:1,8.5f+a*3.75f/2));}
                if(i==24)continue;int k=i*2;triangles.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});
            }
            var mesh=new Mesh{name="BendWater"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            string path=VeinsDungeonBuilder.Data+"/BendWater.asset";if(AssetDatabase.LoadAssetAtPath<Mesh>(path)!=null)throw new InvalidOperationException("Preserve existing bend water.");
            AssetDatabase.CreateAsset(mesh,path);var water=Group(root,"Acqua continua del gomito",Vector3.zero);water.gameObject.layer=4;
            water.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=water.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
