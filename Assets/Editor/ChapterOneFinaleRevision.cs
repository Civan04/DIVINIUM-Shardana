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
    public static partial class ChapterOneAlphaClosureBuilder
    {
        public const string RadureName = "Radure C1 - vegetazione e pietra r30";
        public static void ReviseInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); ImportInterior(); ReviseHouse(); ReviseExterior();
                AssetDatabase.SaveAssets(); Debug.Log("C1 FINAL REVISION BUILT"); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static void ReviseHouse()
        {
            var scene = EditorSceneManager.OpenScene(House); var nodes = Nodes(scene);
            var root = nodes.Single(t => t.name == "Sa Domu Greybox");
            var room = nodes.Single(t => t.name == "SaDomuInterior");
            var roomMesh = room.GetComponentInChildren<MeshFilter>();
            roomMesh.sharedMesh = Load<Mesh>(Art + "/Unity/SaDomuInterior.asset");
            roomMesh.GetComponent<MeshCollider>().sharedMesh = roomMesh.sharedMesh;
            var table = nodes.Single(t => t.name == "SaDomuTable"); table.position = new Vector3(3, 0, 1.25f);
            foreach (var t in nodes.Where(t => t.name == "Water Mark" || t.name == "Abandoned Fisher House"))
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            var prep = One<WorldPreparationInteractable>(scene);
            var evening = nodes.Single(t => t.name == "Jonah - prima serata");
            var lead = nodes.Single(t => t.name == "Kaelo - allestimento");
            evening.SetParent(root,true); lead.SetParent(root,true);
            var data = new SerializedObject(prep); var parts = data.FindProperty("parts");
            parts.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var bed = nodes.Single(t => t.name == "Giaciglio provvisorio " + (i + 1));
                var at = new Vector3(i == 0 ? 0 : 6, .3f, 4.35f);
                bed.position = at;
                var part = parts.GetArrayElementAtIndex(i);
                part.FindPropertyRelative("transform").objectReferenceValue = bed;
                part.FindPropertyRelative("closedPosition").vector3Value = at;
                part.FindPropertyRelative("openPosition").vector3Value = at;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            foreach (var old in nodes.Where(t => t != null && (t.name == "Disordine prima dell'allestimento" || t.name == "Rumori di allestimento" || t.name == "Nero allestimento" || t.name == "Dialogo al tavolo" || t.name == "Attori al tavolo")).ToArray())
                Object.DestroyImmediate(old.gameObject);
            nodes = Nodes(scene);
            var disorder = new GameObject("Disordine prima dell'allestimento").transform;
            foreach (var p in new[] {new Vector3(.3f,0,.2f),new Vector3(5.5f,0,2.4f),new Vector3(3.9f,0,4.6f)})
            {
                var item = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Prefabs/Environment/Chapter01/MariErmi/Life/MariErmiFishingCrate.prefab"));
                item.transform.SetParent(disorder,false); item.transform.position = p; item.transform.rotation = Quaternion.Euler(0, p.x * 17, 0);
                GroundObject(item.transform, p.y);
            }
            var curtainCanvas = Canvas("Nero allestimento", 950);
            var curtainImage = Image("Dissolvenza", curtainCanvas.transform, Color.black); curtainImage.raycastTarget = true;
            var curtain = curtainImage.gameObject.AddComponent<CanvasGroup>();
            curtain.alpha = 0; curtain.blocksRaycasts = false;
            var sound = new GameObject("Rumori di allestimento").AddComponent<AudioSource>(); sound.playOnAwake = false;
            sound.outputAudioMixerGroup = Mixer("SFX"); sound.ignoreListenerPause = true;
            prep.ConfigureBlackout(curtain, disorder.gameObject, sound, new[] {
                Load<AudioClip>("Assets/Audio/World/Common/Stone.ogg"),
                Load<AudioClip>("Assets/Audio/World/Veins/footstep02.ogg"),
                Load<AudioClip>("Assets/Audio/World/Common/DoorClose.ogg")});
            var workActor = nodes.Single(t => t.name == "Jonah - allestimento"); workActor.position = new Vector3(4.95f,1.1f,1.25f);
            var actors = new GameObject("Attori al tavolo").transform;
            evening.SetParent(actors,true); lead.SetParent(actors,true);
            evening.position = new Vector3(4.95f,1.1f,1.25f); lead.position = new Vector3(1.05f,0,1.25f);
            foreach(Transform child in lead.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            if(lead.TryGetComponent<PlayerSpritePresenter>(out var oldPresenter))Object.DestroyImmediate(oldPresenter);
            if(lead.TryGetComponent<SpriteRenderer>(out var oldSprite))Object.DestroyImmediate(oldSprite);
            var leadVisual=JonahSpriteBuilder.CreateVisual("Visuale al tavolo",Load<PlayerSpriteAnimationProfile>(KaeloSpriteBuilder.ProfilePath),lead,Vector3.right,true);
            leadVisual.transform.SetParent(lead,false);
            foreach (var pair in new[]{(lead,Vector3.right),(evening,Vector3.left),(workActor,Vector3.left)})
            {
                var presenter = pair.Item1.GetComponentsInChildren<PlayerSpritePresenter>(true).Single(p=>p.enabled);
                var settings = new SerializedObject(presenter);
                settings.FindProperty("sceneFacing").vector3Value = pair.Item2;
                settings.FindProperty("useUnscaledSceneTime").boolValue = true;
                settings.FindProperty("animationProfile").objectReferenceValue = Load<PlayerSpriteAnimationProfile>(
                    pair.Item1 == lead ? KaeloSpriteBuilder.ProfilePath : "Assets/GameData/Characters/JonahExplorationAnimations.asset");
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            var rig = One<ZoneCameraController>(scene);
            new GameObject("Dialogo al tavolo").AddComponent<ShelterTableau>().Configure(evening.gameObject, actors.gameObject, lead.gameObject,
                One<PlayerMotor>(scene).GetComponentInChildren<SpriteRenderer>(), rig, rig.GetComponent<Camera>(), new Vector3(3,2.1f,-1.7f), new Vector3(3,1.05f,1.25f));
            actors.gameObject.SetActive(false); evening.gameObject.SetActive(false);
            int lamp = 0;
            foreach (var t in nodes.Where(t => t != null && t.name == "SaDomuWallLamp").OrderBy(t => t.position.x))
                t.position = new Vector3(lamp++ == 0 ? -.5f : 6.5f, 1.8f, 5.975f);
            Persist(scene);
            ShelterCompanionRevision.Apply();
        }
        private static void GroundObject(Transform item, float height)
        {
            var renderers = item.GetComponentsInChildren<Renderer>(true);
            var b = renderers[0].bounds; foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
            item.position += Vector3.up * (height - b.min.y);
        }
        private static bool InWater(TerritoryScaleStudyBuilder.Layout layout, Vector3 p)
        {
            foreach (var surface in layout.water)
            { bool inside = false; foreach (var ring in surface.rings) if (TerritoryScaleStudyBuilder.InsideBoundary(ring.points, p)) inside = !inside; if (inside) return true; }
            return false;
        }
        private static void ReviseExterior()
        {
            var scene = EditorSceneManager.OpenScene(ChapterOneTerritoryBuilder.ScenePath);
            var layout = TerritoryScaleStudyBuilder.Read(); var dressing = TerritoryScaleStudyBuilder.ReadDressing();
            float Height(Vector3 p) => TerritoryScaleStudyBuilder.GroundHeight(layout,dressing,p.x,p.z);
            var original = layout.shore.actors.Single(a => a.id == "K").position;
            var forward = Vector3.ProjectOnPlane(layout.cityCentre-original,Vector3.up).normalized;
            Vector3 dry = default; bool found = false;
            for (int distance = 2; distance <= 200 && !found; distance += 2)
                foreach (float degrees in new[]{0f,30f,-30f,60f,-60f,90f,-90f})
                {
                    var p = original - Quaternion.Euler(0,degrees,0)*forward*distance;
                    if (InWater(layout,p) || Height(p) < .25f) continue;
                    p.y = Height(p) + .03f; dry = p; found = true; break;
                }
            if (!found) throw new InvalidDataException("No dry shore found; do not stage actors in water.");
            var side = Vector3.Cross(Vector3.up,forward);
            var friend = dry + side*2.15f; friend.y = Height(friend)+.03f;
            if (InWater(layout,friend)) { friend = dry-side*2.15f; friend.y = Height(friend)+.03f; }
            if (InWater(layout,friend)) throw new InvalidDataException("Companion bank position is wet.");
            var camera = dry-forward*11-side*2; camera.y = Height(camera)+1.9f;
            var stage = One<ChapterOneTerritoryStage>(scene); stage.ConfigureDryShore(dry,friend,camera,layout.cityCentre);
            var arrival=Nodes(scene).Single(t=>t.GetComponent<SceneArrivalPoint>()?.ArrivalId==ChapterOneVeinsContentBuilder.ExteriorArrivalId);
            arrival.SetPositionAndRotation(dry,Quaternion.LookRotation(forward));
            var logo = stage.WorldLogo; logo.sprite = TitleSprite();
            logo.sharedMaterial = Save(new Material(Load<Shader>("Assets/Shaders/CinematicWorldLogo.shader")),Data+"/CinematicWorldLogo.mat");
            var city = Nodes(scene).Single(t => t.name == "Atlantide approvata - fondale C1").GetComponentInChildren<MeshFilter>();
            logo.gameObject.layer = city.gameObject.layer;
            var hidden = new SerializedObject(stage).FindProperty("villageHiddenHud");
            var hud = Enumerable.Range(0,hidden.arraySize).Select(i=>(GameObject)hidden.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            stage.ConfigureVillageIntroduction(Load<DiviniumShardana.Dialogue.DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder+"gf01_house_sighted.asset"),
                At(74,3.1f,-4),At(36,1.1f,1),At(63,3.8f,-5),At(12,1,1),
                hud);
            Vector3 At(float x,float y,float z) { var p=new Vector3(x,0,z); p.y=Height(p)+y; return p; }
            ExtendMaimoni(scene,layout,dressing); FillRadure(scene,layout,dressing);
            Directory.CreateDirectory(Evidence);
            File.WriteAllText(Evidence+"/DryShore.json",JsonUtility.ToJson(new ShoreRevision{player=dry,companion=friend,camera=camera},true));
            Persist(scene);
        }
        [Serializable] private sealed class ShoreRevision { public Vector3 player,companion,camera; }
        private static void ExtendMaimoni(UnityEngine.SceneManagement.Scene scene,TerritoryScaleStudyBuilder.Layout layout,TerritoryScaleStudyBuilder.Dressing dressing)
        {
            var root=Nodes(scene).Single(t=>t.name=="Maimoni - cancello e mura");
            foreach(var child in root.Cast<Transform>().Where(t=>t.name=="MariErmiRoadWall").ToArray())Object.DestroyImmediate(child.gameObject);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<150;i++)
            {
                var at=root.TransformPoint(Vector3.right*(side*(5.95f+i*4)));
                float h=TerritoryScaleStudyBuilder.GroundHeight(layout,dressing,at.x,at.z);
                at.y=h-.04f;
                var wall=InstantiateRoom("MariErmiRoadWall",root,at);wall.localRotation=Quaternion.identity;
                var f=wall.GetComponentInChildren<MeshFilter>();f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            }
        }
        private static void FillRadure(UnityEngine.SceneManagement.Scene scene,TerritoryScaleStudyBuilder.Layout layout,TerritoryScaleStudyBuilder.Dressing dressing)
        {
            var old=Nodes(scene).SingleOrDefault(t=>t.name==RadureName);if(old!=null)Object.DestroyImmediate(old.gameObject);
            var root=new GameObject(RadureName).transform;var random=new System.Random(301204);
            float Next(float a,float b)=>a+(float)random.NextDouble()*(b-a);
            var shrubs=new List<Matrix4x4>();var rocks=new List<Matrix4x4>();var trees=new List<Matrix4x4>();var grass=new List<Matrix4x4>();
            var obstacles=Nodes(scene).Select(t=>t.GetComponent<Collider>()).Where(c=>c!=null&&!c.isTrigger&&c.bounds.size.x<60&&c.bounds.size.z<60).Select(c=>c.bounds).ToArray();
            for(int i=0;i<7200;i++)
            {
                var p=new Vector3(Next(-130,610),0,Next(-250,230));
                if(p.x<85&&Mathf.Abs(p.z)<105||!TerritoryScaleStudyBuilder.InsideBoundary(dressing.boundary,p)||InWater(layout,p))continue;
                if(dressing.pathSegments.Any(s=>Distance(p,s)<6)||obstacles.Any(b=>b.SqrDistance(p+Vector3.up*(b.center.y-p.y))<9))continue;
                p.y=TerritoryScaleStudyBuilder.GroundHeight(layout,dressing,p.x,p.z);
                // Small islands of vegetation leave paths and broad readable clearings, not an even forest carpet.
                float pattern=Mathf.Sin(p.x*.035f)+Mathf.Cos(p.z*.047f);
                if(pattern<-.3f)continue;
                var matrix=Matrix4x4.TRS(p,Quaternion.Euler(0,Next(0,360),0),Vector3.one);
                if(i%17==0)trees.Add(matrix*Matrix4x4.Scale(Vector3.one*Next(4,6)));
                else if(i%4==0)rocks.Add(matrix*Matrix4x4.Scale(new Vector3(Next(.7f,1.6f),Next(.35f,.85f),Next(.6f,1.3f))));
                else shrubs.Add(matrix*Matrix4x4.Scale(Vector3.one*Next(.9f,1.8f)));
                for(int g=0;g<14;g++)
                {var at=p+new Vector3(Next(-3,3),0,Next(-3,3));if(dressing.pathSegments.Any(s=>Distance(at,s)<3.5f))continue;
                    at.y=TerritoryScaleStudyBuilder.GroundHeight(layout,dressing,at.x,at.z);grass.Add(Matrix4x4.TRS(at,Quaternion.Euler(0,Next(0,360),0),Vector3.one*Next(.25f,.6f)));}
            }
            Batch("Cespugli approvati",Load<GameObject>(MariErmiFoliageShrubStudy.PrefabPath),shrubs,root);
            Batch("Rocce calcaree",Load<GameObject>("Assets/Prefabs/Environment/Chapter01/RubbleRock.prefab"),rocks,root);
            Batch("Alberi di radura - 4-6 metri",Load<GameObject>("Assets/ThirdParty/StylizedTrees/Models/Tree_01_LOD2.fbx"),trees,root,true);
            var source=Load<Mesh>(TerritoryScaleStudyBuilder.Art+"/Unity/DressingGrassShared.asset");var material=Load<Material>(TerritoryScaleStudyBuilder.Art+"/Unity/DressingGrass.mat");
            foreach(var chunk in grass.GroupBy(m=>new Vector2Int(Mathf.FloorToInt(m.m03/32),Mathf.FloorToInt(m.m23/32))))
            {
                var at=chunk.First().GetColumn(3);var group=new GameObject("Erba delle radure "+chunk.Key);group.transform.SetParent(root,false);
                group.AddComponent<TerritoryGrassRenderer>().Configure(source,material,chunk.ToArray(),at,One<PlayerMotor>(scene).transform);
            }
            Debug.Log("RADURE R30: "+shrubs.Count+" shrubs, "+rocks.Count+" rocks, "+trees.Count+" young trees, "+grass.Count+" grass clumps.");
        }
        private static float Distance(Vector3 p,Vector4 segment)
        {var a=new Vector2(segment.x,segment.y);var b=new Vector2(segment.z,segment.w);var v=b-a;return Vector2.Distance(new Vector2(p.x,p.z),a+v*Mathf.Clamp01(Vector2.Dot(new Vector2(p.x,p.z)-a,v)/Mathf.Max(.001f,v.sqrMagnitude)));}
        private static void Batch(string name,GameObject prefab,List<Matrix4x4> positions,Transform parent,bool tree=false)
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var filters=instance.GetComponentsInChildren<MeshFilter>();
                var parts=filters.Select(f=>new TerritoryForestRenderer.Part{mesh=f.sharedMesh,material=f.GetComponent<Renderer>().sharedMaterial,local=instance.transform.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray();
                if(tree)foreach(var part in parts)part.material=Load<Material>(TerritoryScaleStudyBuilder.Art+"/Unity/"+(part.mesh.name.ToLowerInvariant().Contains("trunk")?"DressingTrunk.mat":"DressingLeaves.mat"));
                var copies = new Dictionary<Material,Material>();
                foreach(var part in parts)
                {
                    if(!copies.TryGetValue(part.material,out var material))
                    { material=Save(Object.Instantiate(part.material),Data+"/Radure_"+part.material.name+".mat");material.enableInstancing=true;EditorUtility.SetDirty(material);copies.Add(part.material,material); }
                    part.material=material;
                }
                var bounds=new Bounds();bool first=true;
                foreach(var part in parts)foreach(var vertex in part.mesh.vertices){var p=part.local.MultiplyPoint3x4(vertex);if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}
                var normalized=positions.Select(m=>m*Matrix4x4.Scale(Vector3.one/bounds.size.y)*Matrix4x4.Translate(-Vector3.up*bounds.min.y)).ToArray();
                foreach(var chunk in normalized.GroupBy(m=>new Vector2Int(Mathf.FloorToInt(m.m03/64),Mathf.FloorToInt(m.m23/64))))
                {var group=new GameObject(name+" "+chunk.Key);group.transform.SetParent(parent,false);group.AddComponent<TerritoryForestRenderer>().Configure(parts,chunk.ToArray(),chunk.First().GetColumn(3));}
                if(tree || name=="Rocce calcaree") foreach(var pose in positions)
                {
                    var body=new GameObject(tree?"Tronco di radura":"Collisione pietra di radura");body.transform.SetParent(parent,false);body.transform.position=pose.GetColumn(3);
                    float height=tree?1.8f:pose.GetColumn(1).magnitude;
                    var capsule=body.AddComponent<CapsuleCollider>();capsule.height=height;capsule.radius=tree ? .23f : Mathf.Min(.35f,height*.3f);capsule.center=Vector3.up*(height*.5f);
                    if(tree)
                    {
                        float crownHeight=pose.GetColumn(1).magnitude;
                        var crown=new GameObject("Chioma - solo camera");crown.transform.SetParent(body.transform,false);crown.transform.localPosition=Vector3.up*(crownHeight*.65f);
                        var volume=crown.AddComponent<BoxCollider>();volume.isTrigger=true;volume.size=new Vector3(crownHeight*.7f,crownHeight*.6f,crownHeight*.7f);
                        crown.AddComponent<CameraOcclusionVolume>();
                    }
                }
            }
            finally{Object.DestroyImmediate(instance);}
        }
    }
}
