using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsCameraPlanBuilder
    {
        public const string ContractPath = "Docs/Design/Regia_Vene_2026_11_25.json";
        public const string RootName = "Regia delle Vene - pianta approvata";
        private const string Data = "Assets/GameData/Story/Chapter01/VeinsDungeon/";
        [Serializable] public sealed class Arrow { public string id, area; public Vector2 point, direction; }
        [Serializable] public sealed class Line { public Vector2[] points; }
        [Serializable] public sealed class Boundary { public string id, area; public Line[] lines; }
        [Serializable] public sealed class Contract { public int revision, geometryRevision; public Arrow[] arrows; public Boundary[] boundaries; }
        public static Contract ReadContract() => JsonUtility.FromJson<Contract>(File.ReadAllText(ContractPath));

        public static void BuildInIsolatedProject()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification checkout.");
                var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Single(t => t.name == VeinsApprovedLayoutBuilder.RootName);
                ApplyCurrentScene(world, Object.FindFirstObjectByType<PlayerMotor>());
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the camera plan.");
                Debug.Log("VEINS CAMERA PLAN BUILT: revision 2 bearings, four diagonal D sectors, corner partitions; geometry and gameplay unchanged.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static void ApplyCurrentScene(Transform world, PlayerMotor player)
        {
            VeinsApprovedLayoutBuilder.ReadLayout();
            Contract contract = ReadContract();
            if (contract.revision != 2 || contract.geometryRevision != 9) throw new InvalidOperationException("Unexpected camera plan revision.");
            var controller = Object.FindFirstObjectByType<ZoneCameraController>();
            if (controller == null || player == null) throw new InvalidOperationException("Missing exploration camera or player.");
            foreach (var old in world.GetComponentsInChildren<CameraZone>(true))
            {
                if (old.transform.childCount != 0 || old.GetComponents<Component>().Any(c => !(c is Transform) && !(c is CameraZone) && !(c is BoxCollider)))
                    throw new InvalidOperationException("Camera zone owns non-camera content: " + old.name);
                Object.DestroyImmediate(old.gameObject);
            }
            var previousRoot = world.Find(RootName);
            if (previousRoot != null) Object.DestroyImmediate(previousRoot.gameObject);
            var root = new GameObject(RootName).transform; root.SetParent(world, false);
            Vector3 At(float x, float y) => VeinsApprovedLayoutBuilder.At(x, y);
            Vector2 V(float x, float y) => new Vector2(x, y);
            Vector2[] Box(float x0, float y0, float x1, float y1) => new[] { V(x0,y0), V(x1,y0), V(x1,y1), V(x0,y1) };
            CameraProfile Profile(string name, string arrow, float distance = 3.5f, float elevation = 2.8f, float fov = 60f)
            {
                Vector2 direction = contract.arrows.Single(a => a.id == arrow).direction;
                string path = Data + "Approved" + name + "Camera.asset";
                var profile = AssetDatabase.LoadAssetAtPath<CameraProfile>(path);
                if (profile == null) { profile = ScriptableObject.CreateInstance<CameraProfile>(); AssetDatabase.CreateAsset(profile, path); }
                profile.Configure(new Vector3(-direction.x * distance, elevation, direction.y * distance), new Vector3(0,1.1f,0), fov, 7, 8);
                profile.ConfigureNearPlaneCutaway(0);
                EditorUtility.SetDirty(profile); return profile;
            }
            CameraZone Zone(string name, CameraProfile profile, Vector2[] points, int priority = 100)
            {
                float x0 = points.Min(p => p.x), x1 = points.Max(p => p.x), y0 = points.Min(p => p.y), y1 = points.Max(p => p.y);
                Vector2 centre = V((x0+x1)*.5f,(y0+y1)*.5f);
                var t = new GameObject("Camera " + name).transform; t.SetParent(root, false); t.position = At(centre.x,centre.y) + Vector3.up;
                var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(x1-x0,16,y1-y0);
                var zone = t.gameObject.AddComponent<CameraZone>(); zone.Configure(profile,controller,priority); zone.ConfigureBoundaryStability(.3f);
                zone.ConfigureFootprint(points.Select(p => new Vector2(p.x-centre.x,centre.y-p.y)).ToArray());
                return zone;
            }
            CameraZone Rect(string name, CameraProfile profile, float x0, float y0, float x1, float y1, int priority = 100) => Zone(name,profile,Box(x0,y0,x1,y1),priority);
            var north = Profile("Default","Canale alto",4,2.7f);
            var upper = Profile("Corridor14_141","Canale alto",4,2.7f);
            var lower = Profile("ChannelLower","Canale basso",4,2.7f);
            CameraProfile a = Profile("A","A"), b = Profile("B","B"), cache = Profile("B1","B1");
            var c = Profile("C","C",4);
            var dn = Profile("D","D nord",5,3.3f); var de = Profile("DEast","D est",5,3.3f);
            var ds = Profile("DSouth","D sud",5,3.3f); var dw = Profile("DWest","D ovest",5,3.3f);
            CameraProfile e = Profile("E","E",4), f = Profile("F","F",4), g = Profile("G","G",4), h = Profile("H","H",4);
            CameraProfile i = Profile("I","I",4), l = Profile("L","L",4), m = Profile("M","M");
            CameraProfile kh = Profile("Corridor89_100","K orizzontale",3.3f,2.7f), kv = Profile("Corridor78_106","K verticale",3.3f,2.7f);
            foreach(var compact in new[]{kh,kv})
            {
                var offset=compact.WorldOffset;offset.y=1.9f;
                compact.Configure(offset,new Vector3(0,1.3f,0),42,7,8);
                compact.ConfigureNearPlaneCutaway(1f);
            }
            CameraProfile returnNorth = Profile("Corridor132_116","Raccordo I alto",3.5f,2.7f), returnSouth = Profile("ReturnBlind","Raccordo I basso",3.5f,2.7f);
            var n = Profile("N","N raccordo superiore",4.3f,3.1f);
            CameraProfile ol = Profile("Corridor94_76","O sinistro",3.5f,2.7f), rightO = Profile("Corridor130_76","O destro",3.5f,2.7f);
            CameraProfile p = Profile("Presidio","P",3.5f,2.7f), q = Profile("Q","Q",4.6f,3.3f), r = Profile("Outlets","R2",3.3f,2.4f);
            var stair = Profile("DamStair","Q",3.3f,1.9f);
            stair.Configure(stair.WorldOffset,new Vector3(0,1.3f,0),42,7,8);
            stair.ConfigureNearPlaneCutaway(.2f);
            controller.Configure(player.transform,north,true); controller.ConfigureStability(.22f,42,.25f);
            controller.ConfigureOcclusionAvoidance(true,Physics.DefaultRaycastLayers,.24f,.08f,.45f,32,5);
            controller.ConfigureCloseFraming(2.1f,90);
            player.ConfigureCameraInputContinuity(true);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);

            Rect("A",a,-.5f,174,8.75f,182); Rect("Accesso A",lower,8.75f,176.75f,10,179.25f);
            Rect("Nicchia A",a,-1.5f,176.5f,-.5f,179.5f);
            Rect("Porta alta",a,7.5f,102.75f,8.75f,105.25f); Rect("Accesso porta alta",upper,8.75f,102.75f,10,105.25f);
            Rect("B",b,24.5f,123,32.5f,131.7f); Rect("Accesso B",c,27,131.7f,30,134);
            Rect("C",c,40,132,58,144); Rect("Raccordo BC",c,18,134,64,142,80);
            Rect("B1",cache,45,145,53,154); Rect("Accesso B1",c,47.5f,144,50.5f,145);
            Rect("Canale alto",upper,10,91,18,134,80); Rect("Canale basso",lower,10,142,18,194,80);
            Zone("Bivio B nord",upper,new[]{V(10,134),V(18,134),V(14,138),V(10,138)});
            Zone("Bivio B sud",lower,new[]{V(10,138),V(14,138),V(18,142),V(10,142)});
            Zone("Bivio B est",c,new[]{V(18,134),V(18,142),V(14,138)});

            Zone("D nord",dn,new[]{V(64,124),V(92,124),V(78,138)});
            Zone("D est",de,new[]{V(92,124),V(92,152),V(78,138)});
            Zone("D sud",ds,new[]{V(92,152),V(64,152),V(78,138)});
            Zone("D ovest",dw,new[]{V(64,152),V(64,124),V(78,138)});
            Rect("E",e,51,107,65,121); Rect("F",f,91,107,105,121);
            Rect("Ramo E",e,65,110,74,118); Rect("Ramo F",f,82,110,91,118); Rect("Raccordo DN",dn,74,118,82,124);
            Zone("Bivio EF nord",kv,new[]{V(74,110),V(82,110),V(78,114)});
            Zone("Bivio EF est",f,new[]{V(82,110),V(82,118),V(78,114)});
            Zone("Bivio EF sud",dn,new[]{V(82,118),V(74,118),V(78,114)});
            Zone("Bivio EF ovest",e,new[]{V(74,118),V(74,110),V(78,114)});
            Rect("H",h,51,155,65,169); Rect("G",g,91,155,105,169);
            Rect("Ramo H",h,65,158,74,166); Rect("Ramo G",g,82,158,91,166); Rect("Raccordo DS",ds,74,152,82,158);
            Rect("Bivio HG ovest",h,74,158,78,166); Rect("Bivio HG est",g,78,158,82,166);
            Zone("Bivio HG nord",ds,new[]{V(74,158),V(82,158),V(78,162)},120);
            Rect("Porta scenografica HG",ds,76,166,80,168);

            Rect("I",i,100,132,124,144); Rect("Raccordo DI",i,92,134,100,142); Rect("Accesso paratie",i,124,134,128,142);
            Zone("Paratie ovest",i,new[]{V(128,134),V(132,138),V(128,142)});
            Zone("Paratie nord",returnNorth,new[]{V(128,134),V(136,134),V(136,138),V(132,138)});
            Zone("Paratie sud",returnSouth,new[]{V(128,142),V(132,138),V(136,138),V(136,142)});
            Rect("Ritorno verso L",returnNorth,128,104,136,134); Rect("Paratia chiusa",returnSouth,128,142,136,146);
            Zone("Gomito IL orizzontale",l,new[]{V(128,96),V(136,96),V(128,104)});
            Zone("Gomito IL verticale",returnNorth,new[]{V(136,96),V(136,104),V(128,104)});
            Rect("Raccordo IL",l,122,96,128,104); Rect("L",l,102,95,122,105);
            Rect("Accesso K",l,100.5f,98,102,102); Rect("K orizzontale",kh,80,98,100.5f,102);
            Zone("Gomito K orizzontale",kh,new[]{V(76,98),V(80,98),V(80,102)});
            Zone("Gomito K verticale",kv,new[]{V(76,98),V(80,102),V(76,102)});
            Rect("K verticale",kv,76,102,80,110);
            Rect("Accesso M",l,108,105,116,110.5f);
            var roomM = Rect("M",m,108,107.5f,116,118,110);
            var mRetention = roomM.Footprint.ToArray();
            roomM.ConfigureFootprint(Box(108,110.5f,116,118).Select(point=>
            {
                Vector3 local=roomM.transform.InverseTransformPoint(At(point.x,point.y));
                return new Vector2(local.x,local.z);
            }).ToArray());
            roomM.ConfigureRetentionFootprint(mRetention);
            Rect("Accesso LN",l,108,93.5f,116,95); Rect("Accesso N",n,108,88,116,93.5f,110);
            Rect("N",n,100,64,124,88); Rect("O sinistro",ol,92,60,96,92); Rect("O destro",rightO,128,60,132,92);
            Rect("Cornice N inferiore",n,96,88,128,92,80); Rect("Cornice N superiore",n,96,60,128,64,80);
            Rect("P",p,108,44,116,60); Rect("Q",q,98,20,126,44);
            Rect("Scala Q",stair,110,33,115,39.3f,130);
            var lowerQ = Rect("Fondo Q",stair,98,20,126,40,130);
            lowerQ.transform.position = new Vector3(lowerQ.transform.position.x,-7.1f,lowerQ.transform.position.z);
            var lowerBox = lowerQ.GetComponent<BoxCollider>(); lowerBox.size = new Vector3(lowerBox.size.x,6.6f,lowerBox.size.z);
            for(int exit=0;exit<3;exit++) Rect("R"+(exit+1),r,102.5f+exit*8,14,105.5f+exit*8,20);
            Physics.SyncTransforms();
        }
    }
}
