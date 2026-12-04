using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class CrossroadsStudyBuilder
    {
        [Serializable] public sealed class ForestArea {public string id;public Point[] polygon;}
        [Serializable] public sealed class Clearing {public string id;public Point center;public float radius;}
        [Serializable] public sealed class Camp {public string id;public Point at;public float radius;}
        [Serializable] public sealed class Dressing
        {
            public int revision;public Point[] boundary;public int[] boundaryOpenings;
            public ForestArea[] forests;public Clearing[] clearings;public Camp[] camps;
            public float pathClearance,bankClearance;
        }
        private static Dressing dressing;
        public static Dressing ReadDressing()=>dressing=JsonUtility.FromJson<Dressing>(File.ReadAllText(Art+"/CrossroadsDressing.json"));

        public static bool Inside(Point[] polygon,Vector3 p)
        {
            bool result=false;
            for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){
                var a=polygon[i];var b=polygon[j];
                if((a.z>p.z)!=(b.z>p.z)&&p.x<(b.x-a.x)*(p.z-a.z)/(b.z-a.z)+a.x)result=!result;
            }
            return result;
        }
        private static bool DrySurroundings(Vector3 p,float margin)
        {
            if(LandscapeHeight(layout,p.x,p.z)<.55f)return false;
            for(int i=0;i<8;i++){
                float angle=i*Mathf.PI/4;
                if(LandscapeHeight(layout,p.x+Mathf.Cos(angle)*margin,p.z+Mathf.Sin(angle)*margin)<.55f)return false;
            }
            return true;
        }
        private static bool ReservedClearing(Vector3 p,float crownMargin=0)
        {
            return dressing.clearings.Any(c=>Vector3.Distance(p,c.center.Position)<c.radius+crownMargin)||
                dressing.camps.Any(c=>Vector3.Distance(p,c.at.Position)<c.radius+crownMargin);
        }
        private static void BuildCompanion(PlayerMotor player)
        {
            var state=new GameObject("Party di studio - nessuna sessione di salvataggio");
            var roster=state.AddComponent<PartyRosterComponent>();
            roster.Configure(AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"),
                AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"),
                AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"),new[]{"kaelo","jonah"});
            state.AddComponent<GameProgressSaveComponent>().LocationName="Crocevia - studio";
            var actor=new GameObject("Jonah - compagno al seguito");actor.transform.SetParent(terrainRoot,false);
            actor.transform.position=player.transform.position-player.transform.forward*1.25f;
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/JonahOverworld.prefab"));
            visual.transform.SetParent(actor.transform,false);
            var body=actor.AddComponent<CapsuleCollider>();body.height=1.65f;body.radius=.24f;body.center=Vector3.up*.825f;body.isTrigger=true;
            actor.AddComponent<CompanionFollower>().Configure("jonah",roster,player,visual);
        }
        private static void BuildPlayableBoundary()
        {
            var root=new GameObject("Confine esplorabile - rocce e collisioni nascoste").transform;root.SetParent(terrainRoot,false);
            var rock=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Chapter01/RubbleRock.prefab");
            var material=AssetDatabase.LoadAssetAtPath<Material>(Data+"/CoastalLimestone.mat");
            int rockIndex=0;
            for(int i=0;i<dressing.boundary.Length;i++){
                if(dressing.boundaryOpenings.Contains(i))continue;
                Vector3 a=dressing.boundary[i].Position,b=dressing.boundary[(i+1)%dressing.boundary.Length].Position;
                var edge=new GameObject("Confine "+i);edge.layer=2;edge.transform.SetParent(root,false);
                edge.transform.SetPositionAndRotation((a+b)/2+Vector3.up*1.5f,Quaternion.LookRotation(b-a));
                edge.AddComponent<BoxCollider>().size=new Vector3(.4f,6,Vector3.Distance(a,b)+.4f);
                int count=Mathf.CeilToInt(Vector3.Distance(a,b)/4.5f);
                for(int step=0;step<count;step++){
                    var p=Vector3.Lerp(a,b,(step+.5f)/count);
                    if(p.x>85||!DrySurroundings(p,1)||SurfacePathDistance(p)<5||NearHouse(p))continue;
                    p.y=LandscapeHeight(layout,p.x,p.z);
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(rock);instance.name="Affioramento di confine "+rockIndex++;
                    instance.transform.SetParent(root,false);instance.transform.SetPositionAndRotation(p,Quaternion.Euler(0,i*37+step*19,0));
                    var renderers=instance.GetComponentsInChildren<MeshRenderer>();var bounds=renderers[0].bounds;
                    foreach(var renderer in renderers){renderer.sharedMaterial=material;bounds.Encapsulate(renderer.bounds);}
                    float height=1.5f+(step%3)*.35f;instance.transform.localScale*=height/bounds.size.y;
                    bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    instance.transform.position+=Vector3.up*(p.y-bounds.min.y-.08f);
                }
            }
        }
        private static void BuildRouteClosures()
        {
            // Clone only the existing gate roots; campaign scenes and their story conditions stay untouched.
            var source=EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try{
                var all=source.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var north=all.Single(t=>t.GetComponent<StoryRouteGateInteractable>()?.GateId=="gf01_salinas_flock");
                var south=all.Single(t=>t.name=="Strada per Maimoni chiusa");
                var flock=Object.Instantiate(north.gameObject);flock.name=north.name;flock.transform.SetParent(terrainRoot,false);
                flock.transform.SetPositionAndRotation(OnGround(layout.points.Single(p=>p.id=="E").Position),Quaternion.identity);
                flock.GetComponent<BoxCollider>().size=new Vector3(8.8f,3,.9f);
                var road=Object.Instantiate(south.gameObject);road.name=south.name;road.transform.SetParent(terrainRoot,false);
                road.transform.SetPositionAndRotation(OnGround(layout.points.Single(p=>p.id=="F").Position),Quaternion.Euler(0,90,0));
                road.GetComponent<BoxCollider>().size=new Vector3(.5f,2.5f,12.8f);
                var fence=road.transform.Find("Chiusura del passaggio");var size=fence.localScale;size.z=12;fence.localScale=size;
            }finally{EditorSceneManager.ClosePreviewScene(source);}
        }
        private static void BuildColdCamps()
        {
            const string model=Art+"/Exports/CoastalColdCamp.obj";
            var importer=(ModelImporter)AssetImporter.GetAtPath(model);importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.importNormals=ModelImporterNormals.Import;importer.isReadable=true;importer.SaveAndReimport();
            var material=Lit("CoastalColdCamp",Color.white,AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Textures/CoastalCampPalette.png"));
            material.SetTextureScale("_BaseMap",Vector2.one);EditorUtility.SetDirty(material);
            foreach(var camp in dressing.camps){
                var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model));go.name="Focolare spento - "+camp.id;
                go.transform.SetParent(terrainRoot,false);go.transform.SetPositionAndRotation(OnGround(camp.at.Position)+Vector3.up*.015f,Quaternion.Euler(0,camp.id=="campo_1"?25:148,0));
                go.transform.localScale=new Vector3(-1,1,1);
                foreach(var renderer in go.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=Enumerable.Repeat(material,renderer.sharedMaterials.Length).ToArray();
            }
        }
        private static void ForestTrees(Transform root,Material trunk,Material leaf,List<Renderer> leaves)
        {
            var random=new System.Random(271127);
            foreach(var area in dressing.forests){
                float spacing=area.id=="V4"?7.5f:5.2f;
                for(float z=area.polygon.Min(p=>p.z);z<area.polygon.Max(p=>p.z);z+=spacing)
                    for(float x=area.polygon.Min(p=>p.x);x<area.polygon.Max(p=>p.x);x+=spacing){
                        var p=new Vector3(x+(float)random.NextDouble()*spacing*.7f,0,z+(float)random.NextDouble()*spacing*.7f);
                        if(!Inside(area.polygon,p)||!DrySurroundings(p,dressing.bankClearance)||SurfacePathDistance(p)<dressing.pathClearance)continue;
                        p.y=LandscapeHeight(layout,p.x,p.z);
                        if(ReservedClearing(p,2)||NearHouse(p))continue;
                        var group=new GameObject("Bosco "+area.id+" - albero").transform;group.SetParent(root,false);group.position=p;
                        group.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);
                        float height=random.NextDouble()<.12?12+(float)random.NextDouble()*2:6+(float)random.NextDouble()*4;
                        var lods=new List<LOD>();
                        for(int level=0;level<3;level++){
                            var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StylizedTrees/Models/Tree_01_LOD"+level+".fbx");
                            var tree=(GameObject)PrefabUtility.InstantiatePrefab(asset);tree.transform.SetParent(group,false);tree.name="LOD "+level;
                            var renderers=tree.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
                            foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                            float scale=height/bounds.size.y;tree.transform.localScale=Vector3.one*scale;
                            tree.transform.localPosition=Vector3.down*(bounds.min.y-p.y)*scale;
                            foreach(var renderer in renderers){
                                bool bark=renderer.name.IndexOf("trunk",StringComparison.OrdinalIgnoreCase)>=0;
                                renderer.sharedMaterials=Enumerable.Repeat(bark?trunk:leaf,renderer.sharedMaterials.Length).ToArray();
                                if(area.id=="V4")renderer.shadowCastingMode=ShadowCastingMode.Off;
                                if(!bark)leaves.Add(renderer);
                            }
                            lods.Add(new LOD(level==0?.14f:level==1?.05f:.006f,renderers));
                        }
                        var lod=group.gameObject.AddComponent<LODGroup>();lod.SetLODs(lods.ToArray());lod.RecalculateBounds();
                        var crownRenderers=lods[0].renderers.Where(r=>r.name.IndexOf("trunk",StringComparison.OrdinalIgnoreCase)<0).ToArray();
                        if(crownRenderers.Length>0){
                            var crownBounds=crownRenderers[0].bounds;
                            foreach(var renderer in crownRenderers)crownBounds.Encapsulate(renderer.bounds);
                            var crown=new GameObject("Chioma - ingombro solo telecamera");crown.transform.SetParent(group,false);
                            crown.transform.SetPositionAndRotation(crownBounds.center,Quaternion.identity);
                            var volume=crown.AddComponent<BoxCollider>();volume.size=crownBounds.size;volume.isTrigger=true;
                            crown.AddComponent<CameraOcclusionVolume>();
                        }
                        if(Inside(dressing.boundary,p)){
                            var body=group.gameObject.AddComponent<CapsuleCollider>();body.height=3;body.radius=.25f+height*.012f;body.center=Vector3.up*1.5f;
                        }
                    }
            }
        }
    }
}
