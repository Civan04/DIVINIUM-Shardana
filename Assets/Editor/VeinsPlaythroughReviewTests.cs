using System;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsPlaythroughReviewTests
    {
        private sealed class Fixture:IDisposable
        {
            public readonly Scene scene;
            public readonly Transform world;
            private readonly bool owned;
            public Fixture(){scene=SceneManager.GetSceneByPath(VeinsDungeonBuilder.ScenePath);owned=!scene.IsValid()||!scene.isLoaded;if(owned)scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath,OpenSceneMode.Additive);world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsApprovedLayoutBuilder.RootName);Physics.SyncTransforms();}
            public void Dispose(){if(owned)EditorSceneManager.CloseScene(scene,true);}
        }

        [Test]
        public void CompanionsRemainSilentWithoutMutingThePlayerOrScriptedGuards()
        {
            var root=new GameObject("Footstep roles");
            try{
                var player=new GameObject("Kaelo");player.transform.SetParent(root.transform);player.AddComponent<PlayerMotor>();
                var companion=new GameObject("Companion");companion.transform.SetParent(root.transform);companion.AddComponent<CompanionFollower>();
                var child=new GameObject("Companion sound");child.transform.SetParent(companion.transform);
                var guard=new GameObject("Guard");guard.transform.SetParent(root.transform);
                Assert.That(player.AddComponent<WorldFootstepAudio>().EmitsFootsteps,Is.True);
                Assert.That(child.AddComponent<WorldFootstepAudio>().EmitsFootsteps,Is.False);
                Assert.That(guard.AddComponent<WorldFootstepAudio>().EmitsFootsteps,Is.True);
            }finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void NpcUsesASolidTintableDotNotAHollowFigure()
        {
            var sprite=Resources.Load<GameIconCatalog>("UI/GameIconCatalog").Find("map_npc");
            var pixels=sprite.texture.GetPixels32();Assert.That(pixels[16*32+16].a,Is.EqualTo(255));Assert.That(pixels[0].a,Is.Zero);
            for(int y=6;y<=26;y++)for(int x=6;x<=26;x++)if((x-16)*(x-16)+(y-16)*(y-16)<=100){var c=pixels[y*32+x];Assert.That(c.r==255&&c.g==255&&c.b==255&&c.a==255,Is.True,"A hole appears inside the filled NPC dot.");}
            var root=new GameObject("NPC marker");try{var marker=root.AddComponent<NpcMapMarker>();marker.Configure(Resources.Load<GameIconCatalog>("UI/GameIconCatalog"),null);Assert.That(marker.Definition.Color,Is.EqualTo(DiviniumUiPalette.MutedGold(marker)));}finally{Object.DestroyImmediate(root);}
            var hud=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/WorldEnvironment.prefab");
            Assert.That(hud.GetComponentInChildren<MapView>(true).PlayerMarker.GetComponent<UnityEngine.UI.Image>().color,Is.Not.EqualTo(DiviniumUiPalette.DefaultMutedGold));
        }

        [Test]
        public void ArenaMapSlicesBelowTheVaultAndKeepsSeatingVisible()
        {
            var area=AssetDatabase.LoadAssetAtPath<MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Arena.asset");
            Assert.That(area.MapNearClipPlane(36,0),Is.EqualTo(30.5f));
            Assert.That(area.AreaId,Is.EqualTo("chapter01_arena"));Assert.That(area.FogResolution,Is.EqualTo(128));
        }

        [Test]
        public void CompactStairStructureExistsBeforeDrainAndHasFourConnectedFlights()
        {
            using(var f=new Fixture()){
                var stairs=f.world.Find(VeinsApprovedLayoutBuilder.LayoutName+"/VeinsDamDescent");Assert.That(stairs.gameObject.activeSelf,Is.True);
                var renderers=stairs.GetComponentsInChildren<MeshRenderer>(true);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                Assert.That(bounds.size.x,Is.LessThan(3.5f));Assert.That(bounds.size.z,Is.LessThan(5));Assert.That(bounds.min.y,Is.LessThan(-9.3f));
                Assert.That(renderers.All(r=>r.sharedMaterials.All(m=>m!=null&&m.renderQueue<3000)),Is.True);
                for(int level=0;level<4;level++)foreach(var side in new[]{Vector3.left,Vector3.right}){
                    var origin=VeinsApprovedLayoutBuilder.At(112,level%2==0?37.5f:33.95f,-4.5f-level*1.2f+.93f);
                    Assert.That(Physics.RaycastAll(origin,side,1.7f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider.transform.IsChildOf(stairs)&&h.distance>1.4f&&h.distance<1.6f),Is.True,"An exposed landing edge lacks a guardrail.");
                }
                foreach(var owner in f.world.GetComponentsInChildren<WorldMechanismPresentation>(true))foreach(string field in new[]{"openVisuals","closedVisuals"}){
                    var list=new SerializedObject(owner).FindProperty(field);for(int i=0;i<list.arraySize;i++)Assert.That(list.GetArrayElementAtIndex(i).objectReferenceValue,Is.Not.SameAs(stairs.gameObject));
                }
            }
        }

        [TestCase(64,138,1,0,5)]
        [TestCase(87,138,1,0,5)]
        [TestCase(78,124,0,1,5)]
        [TestCase(78,147,0,1,5)]
        [TestCase(62,114,1,0,3)]
        [TestCase(91,162,1,0,3)]
        [TestCase(100,138,1,0,4)]
        [TestCase(120,138,1,0,4)]
        [TestCase(112,95,0,1,5)]
        [TestCase(112,100,1,0,10)]
        [TestCase(112,60,0,1,8)]
        [TestCase(112,84,0,1,8)]
        public void MasonryCrossingsKeepAnOpenBoundedHydraulicPath(float x,float y,float dx,float dy,float length)
        {
            using(var f=new Fixture()){
                var layout=VeinsApprovedLayoutBuilder.ReadLayout();var direction=new Vector3(dx,0,-dy);
                var start=VeinsApprovedLayoutBuilder.At(x,y);start.y-=.9f;
                var hits=Physics.RaycastAll(start+direction*.1f,direction,length-.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider is MeshCollider&&Mathf.Abs(Vector3.Dot(h.normal,direction))>.8f).ToArray();
                Assert.That(hits,Is.Empty,"A foundation blocks the covered water route at "+x+","+y);
                float mx=x+dx*length/2,my=y+dy*length/2;
                Assert.That(layout.water.SelectMany(w=>w.tiles).Any(t=>mx>=t.x&&mx<t.x+t.width&&my>=t.y&&my<t.y+t.height),Is.True,"Missing water beneath masonry.");
                var top=VeinsApprovedLayoutBuilder.At(mx,my);
                Assert.That(Physics.RaycastAll(top+Vector3.up*.25f,Vector3.down,.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider is MeshCollider&&Mathf.Abs(h.point.y-top.y)<.03f),Is.True,"The dry crossing floor is missing.");
            }
        }

        [Test]
        public void LowBlobOutletHasNoGrateOrAboveGroundAnnexAndClosesBehindTheWall()
        {
            using(var f=new Fixture()){
                Assert.That(f.world.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Grata - condotto idraulico non percorribile"),Is.False);
                var p=VeinsApprovedLayoutBuilder.At(104.65f,114,-2.4f);
                var hit=Physics.RaycastAll(p,Vector3.right,1.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider is MeshCollider).OrderBy(h=>h.distance).First();
                Assert.That(hit.distance,Is.InRange(.8f,1.2f));
                var upper=Physics.RaycastAll(p+Vector3.up*2.4f,Vector3.right,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider is MeshCollider).OrderBy(h=>h.distance).First();
                Assert.That(upper.distance,Is.LessThan(.5f));
            }
        }

        [Test]
        public void ChestsFaceTheirEntrySideAndBConsoleIsCenteredOnTheNorthWall()
        {
            using(var f=new Fixture()){
                foreach(var chest in f.world.GetComponentsInChildren<WorldChestPresentation>(true)){
                    var front=-chest.transform.forward;Assert.That(Vector3.Dot(front,chest.name.Contains("B3")?Vector3.right:Vector3.forward),Is.GreaterThan(.99f),chest.name);
                }
                var terminal=f.world.GetComponentsInChildren<ContextualWorldInteractable>(true).Single(a=>a.InteractionId==ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant()).transform.Find("VeinsConsole");
                Assert.That(terminal.position.x+45.5f,Is.EqualTo(28.5f).Within(.01));Assert.That(133.5f-terminal.position.z,Is.EqualTo(123.5f).Within(.01));
                var shelf=f.world.Find(VeinsApprovedLayoutBuilder.DetailRootName+"/B1/b1_shelf").GetComponent<BoxCollider>().bounds;
                Assert.That(shelf.min.x+45.5f,Is.GreaterThan(51.5f));
            }
        }

        [TestCase(-6f,true)]
        [TestCase(-4.47f,false)]
        [TestCase(-9.27f,false)]
        public void OldStairSavesOnlyRelocateIntermediateRemovedFlightsAndPreserveRewards(float height,bool relocated)
        {
            var data=new GameSaveData{sceneName="Chapter01_Veins",bronze=719};data.EnsureDefaults();
            data.customData.Add(new SaveKeyValue{key=ApprovedVeinsLayoutSaveMigration.VersionKey,value="9"});data.customData.Add(new SaveKeyValue{key=ApprovedVeinsLayoutSaveMigration.SurfaceVersionKey,value="1"});
            data.customData.Add(new SaveKeyValue{key="world.exploration.interaction.pz_c1_ven_04",value="1"});data.customData.Add(new SaveKeyValue{key="commit.reward.kept",value="receipt"});
            var old=VeinsApprovedLayoutBuilder.At(114.5f,32,height);data.player.position=new SerializableVector3(old);
            data.checkpoint=new CheckpointSaveData{valid=true,checkpointId="old.stair",sceneName=data.sceneName,position=data.player.position};
            Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(data),Is.True);
            Assert.That(data.player.position.ToVector3(),Is.EqualTo(relocated?new Vector3(69,-4.47f,91.5f):old));
            Assert.That(data.checkpoint.position.ToVector3(),Is.EqualTo(data.player.position.ToVector3()));Assert.That(data.bronze,Is.EqualTo(719));Assert.That(data.customData.Any(v=>v.key=="commit.reward.kept"&&v.value=="receipt"),Is.True);
            string once=JsonUtility.ToJson(data);Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(data),Is.False);Assert.That(JsonUtility.ToJson(data),Is.EqualTo(once));
        }
    }
}
