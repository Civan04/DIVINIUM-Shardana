using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsDungeonTests
    {
        [Test]
        public void SceneHasOneFollowerSixEncountersFourChestsAndNativeStage()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var nodes=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(nodes.Count(t=>t.name==VeinsDungeonBuilder.RootName),Is.EqualTo(1));
                Assert.That(nodes.Any(t=>t.name=="Channel Floor"||t.name.StartsWith("Water Membrane")),Is.False);
                Assert.That(nodes.Count(t=>t.GetComponent<CompanionFollower>()!=null),Is.EqualTo(1));
                var encounters=nodes.Select(t=>t.GetComponent<WorldEncounterActor>()).Where(x=>x!=null).ToArray();
                Assert.That(encounters.Length,Is.EqualTo(6));
                Assert.That(encounters.Select(e=>e.WorldEncounterId).Distinct().Count(),Is.EqualTo(6));
                Assert.That(encounters.Single(e=>e.WorldEncounterId==VeinsBestiaryContentBuilder.LegacySlotId).Encounter.Enemies.Single().Enemy.EnemyId,Is.EqualTo("infested_chest_c1"));
                Assert.That(nodes.Count(t=>t.GetComponent<WorldChestPresentation>()!=null),Is.EqualTo(4));
                Assert.That(nodes.Count(t=>t.GetComponent<WorldPickupInteractable>()!=null),Is.EqualTo(3));
                Assert.That(nodes.Count(t=>t.GetComponent<VeinsLayoutSaveMigration>()!=null),Is.EqualTo(1));
                Assert.That(nodes.Single(t=>t.GetComponent<CombatWorldStage>()!=null).GetComponent<CombatWorldStage>().HasCoreReferences,Is.True);
                var controller=nodes.Single(t=>t.GetComponent<CombatController>()!=null).GetComponent<CombatController>();
                Assert.That(controller.ContentCatalog.Encounters.Count,Is.EqualTo(6));
                var threshold=nodes.Single(t=>t.GetComponent<WorldStoryThreshold>()!=null);
                var dam=nodes.Select(t=>t.GetComponent<ContextualWorldInteractable>()).Single(x=>x!=null&&x.InteractionId==ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant());
                Assert.That(Vector3.Distance(threshold.position,dam.transform.position),Is.GreaterThan(10));
            }
            finally {EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void CutawayWallsKeepCollisionAtTheirVisibleHeight()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var walls=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
                    .Where(t=>t.name=="VeinsWall4"&&t.GetComponent<BoxCollider>()!=null).ToArray();
                var native=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsFinalSectorBuilder.RootName);
                Assert.That(native.GetComponentsInChildren<MeshCollider>().Length,Is.GreaterThan(0),"Full-height native walls replace the retired low placeholder walls.");
                foreach(var wall in walls.Where(t=>t.lossyScale.y<.5f))
                {
                    var collider=wall.GetComponent<BoxCollider>();
                    Assert.That(collider.size.y*wall.lossyScale.y,Is.GreaterThanOrEqualTo(1.39f),"Cutaway walls must still block the 1.1m map sight ray: "+wall.name);
                    Assert.That(collider.size.y,Is.EqualTo(3.25f));
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [TestCase("VeinsWall4")][TestCase("VeinsArch4")][TestCase("VeinsPier")][TestCase("VeinsBank4")]
        [TestCase("VeinsStair1_5")][TestCase("VeinsChestBase")][TestCase("VeinsChestLid")][TestCase("VeinsConsole")]
        public void NewModulesHaveCanonicalBlockbenchSourcesAndTexturedFaces(string name)
        {
            Assert.That(File.Exists(VeinsDungeonBuilder.Art+"/Sources/"+name+".bbmodel"),Is.True);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+name+".prefab");
            Assert.That(prefab,Is.Not.Null);
            foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>())
            {Assert.That(filter.sharedMesh.uv.Length,Is.EqualTo(filter.sharedMesh.vertexCount));Assert.That(filter.sharedMesh.triangles.Length,Is.GreaterThan(0));}
            foreach(var material in prefab.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials))
            {Assert.That(material,Is.Not.Null);Assert.That(material.mainTexture,Is.Not.Null);Assert.That(material.shader.name,Does.Not.Contain("Error"));}
        }
        [Test]
        public void GeometryConnectsEveryApprovedBranchAndTheExternalThreshold()
        {
            var reached=ReachWithReserve(new Vector2Int(-38,-44),true);
            foreach(var p in new[]{new Vector2Int(-22,-23),new Vector2Int(-18,-18),new Vector2Int(8,2),new Vector2Int(-19,3),
                new Vector2Int(-24,23),new Vector2Int(8,-26),new Vector2Int(33,-6),new Vector2Int(6,16),new Vector2Int(38,12),
                new Vector2Int(54,26),new Vector2Int(35,26),new Vector2Int(54,39),new Vector2Int(73,48),new Vector2Int(44,54),
                new Vector2Int(50,70),new Vector2Int(36,78),new Vector2Int(0,78),new Vector2Int(-24,82),new Vector2Int(-38,104)})
                Assert.That(reached.Contains(p),Is.True,"Disconnected dry route: "+p);
        }
        private static HashSet<Vector2Int> Reach(Vector2Int start,params Rect[] barriers)
            =>ReachWithReserve(start,false,barriers);
        private static HashSet<Vector2Int> ReachWithReserve(Vector2Int start,bool drained,params Rect[] barriers)
        {
            bool Ground(float x,float z,out float h)=>BranchesLayoutSaveMigration.Owns(x,z)
                ?BranchesLayoutSaveMigration.GroundAt(x,z,drained,out h):VeinsChannelBuilder.GroundAt(x,z,out h);
            var seen=new HashSet<Vector2Int>{start};var todo=new Queue<Vector2Int>();todo.Enqueue(start);
            while(todo.Count>0)
            {
                var p=todo.Dequeue();Ground(p.x+.5f,p.y+.5f,out float y);
                foreach(var d in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
                {
                    var q=p+d;if(seen.Contains(q)||!Ground(q.x+.5f,q.y+.5f,out float h)||Mathf.Abs(h-y)>.51f)continue;
                    Vector2 from=(Vector2)p+Vector2.one*.5f,to=(Vector2)q+Vector2.one*.5f;
                    bool Crosses(Rect r)=>r.Contains(from)||r.Contains(to)||(d.x!=0
                        ? from.y>=r.yMin&&from.y<=r.yMax&&Mathf.Min(from.x,to.x)<=r.xMax&&Mathf.Max(from.x,to.x)>=r.xMin
                        : from.x>=r.xMin&&from.x<=r.xMax&&Mathf.Min(from.y,to.y)<=r.yMax&&Mathf.Max(from.y,to.y)>=r.yMin);
                    if(barriers.Any(Crosses))continue;seen.Add(q);todo.Enqueue(q);
                }
            }
            return seen;
        }
        [Test]
        public void EveryMandatoryChokeAndTheShortcutArePhysicallyNonBypassableInTheFootprint()
        {
            var gates=new[]{Rect.MinMaxRect(-27.6f,-34.5f,-27.4f,-26.5f),Rect.MinMaxRect(-16.6f,-34.5f,-16.4f,-26.5f),
                Rect.MinMaxRect(-14.5f,-7.36f,-11,-7.04f),Rect.MinMaxRect(47.9f,10,48.1f,14),
                Rect.MinMaxRect(52,45.9f,56,46.6f),Rect.MinMaxRect(23.9f,76,24.1f,80),
                Rect.MinMaxRect(-6.1f,76,-5.9f,80),Rect.MinMaxRect(-32,85.9f,-28,86.1f)};
            var shortcut=Rect.MinMaxRect(24,21.9f,27,22.1f);
            foreach(var gate in gates)
                Assert.That(Reach(new Vector2Int(-38,-44),gate,shortcut).Contains(new Vector2Int(-38,104)),Is.False,"Bypassed "+gate);
            var beforeGallery=Reach(new Vector2Int(8,2),gates[3],shortcut);
            Assert.That(beforeGallery.Contains(new Vector2Int(35,26)),Is.False,"Shortcut command reached before Gallery.");
            Assert.That(Reach(new Vector2Int(54,26),shortcut).Contains(new Vector2Int(35,26)),Is.True);
        }
        [Test]
        public void DialogueChoicesConvergeWithoutBranchRewardsAndOrdinaryDialogueHasNoBackdrop()
        {
            var dialogues=AssetDatabase.FindAssets("t:DialogueAsset",new[]{VeinsDungeonDialogueBuilder.Folder.TrimEnd('/')})
                .Select(g=>AssetDatabase.LoadAssetAtPath<DialogueAsset>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a=>a.Nodes.Any(n=>n.text.EntryKey?.StartsWith("ven26.")==true)).ToArray();
            Assert.That(dialogues.Length,Is.GreaterThanOrEqualTo(25));
            foreach(var dialogue in dialogues)
            {
                bool intro = dialogue.ConversationId == ChapterOneContentBuilder.JonahIntroductionDialogueId;
                Assert.That(dialogue.IsValid(out string error),Is.True,error);
                Assert.That(dialogue.PresentationMode,Is.EqualTo(intro ? DialoguePresentationMode.VisualNovel : DialoguePresentationMode.Standard));
                Assert.That(dialogue.VisualNovelBackground,Is.Null);Assert.That(dialogue.BlackBackdrop,Is.EqualTo(intro));
                foreach(var choice in dialogue.Nodes.Where(n=>n.type==DialogueNodeType.Choice&&n.choices.Count==3))
                {
                    var endings=choice.choices.Select(c=>End(dialogue,c.nextNodeId)).ToArray();Assert.That(endings.Distinct().Count(),Is.EqualTo(1),dialogue.name);
                    Assert.That(choice.choices.SelectMany(c=>c.events),Is.Empty);
                }
            }
        }
        private static string End(DialogueAsset dialogue,string id)
        {var seen=new HashSet<string>();while(seen.Add(id)){var node=dialogue.FindNode(id);if(node.type==DialogueNodeType.End)return id;id=node.nextNodeId;}throw new InvalidOperationException("Dialogue loop");}
        [TestCase("",-38,0,-44)]
        [TestCase("world.exploration.encounter.gf01_veins_patrol",-2,-1.5f,2)]
        [TestCase("world.exploration.interaction.pz_c1_ven_02",50,0,24)]
        [TestCase("world.exploration.encounter.gf01_veins_checkpoint",50,-1.5f,51)]
        [TestCase("world.exploration.interaction.pz_c1_ven_04",-26,-3,62)]
        public void LegacyPositionsMoveToSafeOwnedProgressWithoutNewRewards(string flag,float x,float y,float z)
        {
            var d=new GameSaveData{sceneName="Chapter01_Veins",bronze=73};d.player.position=new SerializableVector3(new Vector3(0,0,15));
            if(flag!="")d.customData.Add(new SaveKeyValue{key=flag,value="1"});
            d.customData.Add(new SaveKeyValue{key="inventory.pending_reward.white_fragment",value="1"});
            Assert.That(VeinsLayoutSaveMigration.Migrate(d),Is.True);Assert.That(d.player.position.ToVector3(),Is.EqualTo(new Vector3(x,y,z)));
            Assert.That(d.bronze,Is.EqualTo(73));Assert.That(d.customData.Single(e=>e.key=="inventory.pending_reward.white_fragment").value,Is.EqualTo("1"));
            string once=JsonUtility.ToJson(d);Assert.That(VeinsLayoutSaveMigration.Migrate(d),Is.False);Assert.That(JsonUtility.ToJson(d),Is.EqualTo(once));
            Assert.That(VeinsDungeonBuilder.GroundAt(x+.1f,z+.1f,out float floor),Is.True);Assert.That(floor,Is.EqualTo(y).Within(.3));
        }
        [Test]
        public void CurrentLayoutAndNamedArrivalsAreNotRepositionedByMigration()
        {
            var data=new GameSaveData{sceneName="Chapter01_Veins"};
            data.player.position=new SerializableVector3(new Vector3(31,-1.5f,-14));
            SceneArrivalCoordinator.SetPendingArrival(data,"veins_entry");
            Assert.That(VeinsLayoutSaveMigration.Migrate(data),Is.True);
            Assert.That(data.player.position.ToVector3(),Is.EqualTo(new Vector3(31,-1.5f,-14)));
            Assert.That(SceneArrivalCoordinator.GetPendingArrival(data),Is.EqualTo("veins_entry"));
            string migrated=JsonUtility.ToJson(data);
            Assert.That(VeinsLayoutSaveMigration.Migrate(data),Is.False);
            Assert.That(JsonUtility.ToJson(data),Is.EqualTo(migrated));
        }
        [Test]
        public void LegacyExteriorAndCheckpointKeepTheirRelativeLocationAndRewardHistory()
        {
            var data=new GameSaveData{sceneName="Chapter01_Veins",bronze=91};
            data.unlockedFlags.Add(GameProgressFlags.VeinsCleared);
            data.player.position=new SerializableVector3(new Vector3(-18,0,50));
            data.checkpoint=new CheckpointSaveData{valid=true,sceneName="Chapter01_Veins",checkpointId="encounter.gf01_veins_outlet_guard",
                position=new SerializableVector3(new Vector3(0,0,24))};
            data.customData.Add(new SaveKeyValue{key="commit.story.complete.gf01_veins_exit",value="kept"});
            Assert.That(VeinsLayoutSaveMigration.Migrate(data),Is.True);
            Assert.That(data.player.position.ToVector3(),Is.EqualTo(new Vector3(-18,0,50)+VeinsLayoutSaveMigration.ExteriorOffset));
            Assert.That(data.checkpoint.position.ToVector3(),Is.EqualTo(new Vector3(0,-1.5f,70)));
            Assert.That(data.bronze,Is.EqualTo(91));
            Assert.That(data.customData.Single(e=>e.key=="commit.story.complete.gf01_veins_exit").value,Is.EqualTo("kept"));
        }
        [Test]
        public void OnlyCompletedLegacyGalleryReceivesTheEquivalentSupportResult()
        {
            foreach(bool gallery in new[]{false,true})
            {
                var data=new GameSaveData{sceneName="Chapter01_Veins"};
                if(gallery)data.customData.Add(new SaveKeyValue{key="world.exploration.interaction.pz_c1_ven_02",value="1"});
                VeinsLayoutSaveMigration.Migrate(data);
                Assert.That(data.customData.Any(e=>e.key=="world.exploration.interaction."+VeinsLayoutSaveMigration.SupportId),Is.EqualTo(gallery));
                Assert.That(data.customData.Any(e=>e.key.StartsWith("world.exploration.encounter.")),Is.False);
                Assert.That(data.bronze,Is.Zero);
            }
        }
        [TestCase(0f, true)]
        [TestCase(-.8f, false)]
        public void FollowerRecoveryUsesClearGroundOnTheLeadersLevel(float floorHeight,bool canRecover)
        {
            var root=new GameObject("Follower recovery fixture");root.transform.position=Vector3.one*1000;
            try
            {
                var floor=new GameObject("Ground");floor.transform.SetParent(root.transform,false);
                floor.transform.localPosition=new Vector3(0,floorHeight-.05f,0);floor.AddComponent<BoxCollider>().size=new Vector3(6,.1f,6);
                var player=new GameObject("Leader");player.transform.SetParent(root.transform,false);player.transform.localPosition=Vector3.up*.05f;
                var motor=player.AddComponent<PlayerMotor>();
                var npc=new GameObject("Follower");npc.transform.SetParent(root.transform,false);npc.transform.localPosition=new Vector3(15,.05f,0);
                var follower=npc.AddComponent<CompanionFollower>();follower.Configure("jonah",null,motor,null);
                Vector3 before=npc.transform.position;Physics.SyncTransforms();
                typeof(CompanionFollower).GetMethod("PlaceNearLeader",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(follower,null);
                if(canRecover)
                {
                    Assert.That(Vector3.Distance(npc.transform.position,player.transform.position),Is.LessThan(1.3f));
                    Assert.That(npc.transform.position.y,Is.EqualTo(1000.015f).Within(.01f));
                }
                else Assert.That(npc.transform.position,Is.EqualTo(before),"Do not snap to a lower gallery beneath the leader.");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        [Test]
        public void CollectedChestRaisesItsLidInsteadOfRotatingItThroughTheFloor()
        {
            var root=new GameObject("Chest lid fixture");
            try
            {
                var state=root.AddComponent<ExplorationStateSaveComponent>();
                var lid=new GameObject("Hinge").transform;lid.SetParent(root.transform,false);lid.localPosition=new Vector3(0,.55f,.4f);
                var view=root.AddComponent<WorldChestPresentation>();view.Configure(state,"lid_fixture",lid);
                state.MarkPickupCollected("lid_fixture");
                typeof(WorldChestPresentation).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(view,null);
                Assert.That(view.IsOpen,Is.True);
                Assert.That(lid.TransformPoint(new Vector3(0,0,-.8f)).y,Is.GreaterThan(lid.position.y+.7f));
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        [TestCase(0f)]
        [TestCase(12f)]
        public void WaterWithoutInteractionCameraUsesFiniteGlobalsAndPreservesAnExistingBackend(float initial)
        {
            float previous=Shader.GetGlobalFloat("_ProjectionSize");var position=Shader.GetGlobalVector("_Position");
            var texture=Shader.GetGlobalTexture("_GlobalEffectRT");
            try
            {
                Shader.SetGlobalFloat("_ProjectionSize",initial);Shader.SetGlobalTexture("_GlobalEffectRT",Texture2D.whiteTexture);
                StylizedWaterEnvironment.EnsureDefaults();
                Assert.That(Shader.GetGlobalFloat("_ProjectionSize"),Is.EqualTo(initial>0?initial:1));
                Assert.That(Shader.GetGlobalTexture("_GlobalEffectRT"),Is.SameAs(initial>0?Texture2D.whiteTexture:Texture2D.blackTexture));
            }
            finally{Shader.SetGlobalFloat("_ProjectionSize",previous);Shader.SetGlobalVector("_Position",position);Shader.SetGlobalTexture("_GlobalEffectRT",texture);}
        }
    }
}
