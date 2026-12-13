using System;
using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public sealed class ApprovedVeinsMigrationTests
    {
        private static GameSaveData Legacy()
        {
            var save=new GameSaveData{sceneName="Chapter01_Veins",saveId="retained",bronze=731};save.EnsureDefaults();
            save.customData.Add(new SaveKeyValue{key="commit.world_encounter.gf01_veins_patrol",value="receipt"});
            save.customData.Add(new SaveKeyValue{key="world.exploration.pickup.gf01_intro_bandages_pickup",value="1"});
            return save;
        }

        [Test]
        public void MigrationPreservesRewardsAndIsIdempotent()
        {
            var save=Legacy();save.customData.Add(new SaveKeyValue{key="world.puzzle.solved.pz_c1_ven_01",value="1"});
            Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(save),Is.True);
            Assert.That(save.bronze,Is.EqualTo(731));Assert.That(save.saveId,Is.EqualTo("retained"));
            Assert.That(save.customData.Any(v=>v.key=="commit.world_encounter.gf01_veins_patrol"&&v.value=="receipt"),Is.True);
            Assert.That(save.customData.Any(v=>v.key=="world.exploration.pickup.gf01_intro_bandages_pickup"&&v.value=="1"),Is.True);
            Assert.That(save.customData.Any(v=>v.key=="world.exploration.interaction.pz_c1_ven_01"&&v.value=="1"),Is.True);
            string once=JsonUtility.ToJson(save);Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(save),Is.False);Assert.That(JsonUtility.ToJson(save),Is.EqualTo(once));
        }

        [Test]
        public void ExistingArrivalWinsOverLegacyPosition()
        {
            var save=Legacy();save.player.position=new SerializableVector3(new Vector3(7,8,9));SceneArrivalCoordinator.SetPendingArrival(save,"veins_entry");
            ApprovedVeinsLayoutSaveMigration.Migrate(save);Assert.That(save.player.position.ToVector3(),Is.EqualTo(new Vector3(7,8,9)));
            Assert.That(SceneArrivalCoordinator.GetPendingArrival(save),Is.EqualTo("veins_entry"));
        }

        [Test]
        public void CompletedExteriorIsNotTeleportedIntoDungeon()
        {
            var save=Legacy();save.unlockedFlags.Add(GameProgressFlags.VeinsCleared);var p=new Vector3(-18,0,120);save.player.position=new SerializableVector3(p);
            ApprovedVeinsLayoutSaveMigration.Migrate(save);Assert.That(save.player.position.ToVector3(),Is.EqualTo(p));
        }

        [Test]
        public void OldNodeOpensOnlyEarnedAlternative()
        {
            var save=Legacy();save.customData.Add(new SaveKeyValue{key="world.puzzle.solved.gf01_veins_flow",value="1"});ApprovedVeinsLayoutSaveMigration.Migrate(save);
            Assert.That(save.customData.Any(v=>v.key=="world.exploration.interaction."+FinalVeinsLayoutSaveMigration.EntrySupportId),Is.True);
            Assert.That(save.customData.Any(v=>v.key.Contains("right_entry_support")),Is.False);
        }

        [TestCase(87,34,-4.47f,88.25f,-4.47f,34)]
        [TestCase(32,-29,-1.47f,30.75f,-1.47f,-29)]
        public void ExistingLayoutSaveOnNewlyWetCornerMovesOnlyToAdjacentBank(float x,float z,float y,float safeX,float safeY,float safeZ)
        {
            var save=Legacy();save.customData.Add(new SaveKeyValue{key=ApprovedVeinsLayoutSaveMigration.VersionKey,value="9"});
            save.player.position=new SerializableVector3(new Vector3(x,y,z));save.checkpoint=new CheckpointSaveData{valid=true,checkpointId="retained",sceneName=save.sceneName,position=save.player.position};
            string receipts=JsonUtility.ToJson(save.customData.First(v=>v.key.StartsWith("commit.")));
            Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(save),Is.True);
            Assert.That(save.player.position.ToVector3(),Is.EqualTo(new Vector3(safeX,safeY,safeZ)));
            Assert.That(save.checkpoint.position.ToVector3(),Is.EqualTo(new Vector3(safeX,safeY,safeZ)));
            Assert.That(save.bronze,Is.EqualTo(731));Assert.That(save.checkpoint.checkpointId,Is.EqualTo("retained"));
            Assert.That(JsonUtility.ToJson(save.customData.First(v=>v.key.StartsWith("commit."))),Is.EqualTo(receipts));
            string once=JsonUtility.ToJson(save);Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(save),Is.False);Assert.That(JsonUtility.ToJson(save),Is.EqualTo(once));
        }

        [Test]
        public void SurfaceRevisionDoesNotRelocateAnExistingSafeLayoutPosition()
        {
            var save=Legacy();save.customData.Add(new SaveKeyValue{key=ApprovedVeinsLayoutSaveMigration.VersionKey,value="9"});
            var position=new Vector3(66.5f,-4.47f,43.5f);save.player.position=new SerializableVector3(position);
            Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(save),Is.True);Assert.That(save.player.position.ToVector3(),Is.EqualTo(position));
        }

        [Test]
        public void OtherScenesRemainUnchanged()
        {
            var save=Legacy();save.sceneName="Chapter01_Cells";string before=JsonUtility.ToJson(save);
            Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(save),Is.False);Assert.That(JsonUtility.ToJson(save),Is.EqualTo(before));
        }

        [TestCase(true,true)] [TestCase(false,true)] [TestCase(true,false)] [TestCase(false,false)]
        public void RotatedMimicCheckpointRepairsAttemptsWithoutInventingVictory(bool unsafePlayer,bool won)
        {
            var save=Legacy();
            foreach(var pair in new[]{(ApprovedVeinsLayoutSaveMigration.VersionKey,"9"),(ApprovedVeinsLayoutSaveMigration.SurfaceVersionKey,"1"),(ApprovedVeinsLayoutSaveMigration.StairsVersionKey,"1")})
                save.customData.Add(new SaveKeyValue{key=pair.Item1,value=pair.Item2});
            if(won)save.customData.Add(new SaveKeyValue{key="world.exploration.encounter.gf01_veins_maintenance_elite",value="1"});
            var bad=new Vector3(66.5f,-4.47f,8.1f);var safe=new Vector3(66.5f,-4.47f,25.5f);var ordinary=new Vector3(66.5f,-4.47f,19);
            save.player.position=new SerializableVector3(unsafePlayer?bad:ordinary);
            save.checkpoint=new CheckpointSaveData{valid=true,checkpointId="encounter.gf01_veins_maintenance_elite",sceneName=save.sceneName,position=new SerializableVector3(bad)};
            string receipts=string.Join(";",save.customData.Select(v=>v.key+"="+v.value));
            Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(save),Is.True);
            Assert.That(save.checkpoint.position.ToVector3(),Is.EqualTo(safe));
            Assert.That(save.player.position.ToVector3(),Is.EqualTo(unsafePlayer?safe:ordinary));
            Assert.That(save.bronze,Is.EqualTo(731));Assert.That(save.saveId,Is.EqualTo("retained"));
            Assert.That(string.Join(";",save.customData.Select(v=>v.key+"="+v.value)),Is.EqualTo(receipts));
            Assert.That(ApprovedVeinsLayoutSaveMigration.Migrate(save),Is.False);
        }

        [Test]
        public void AbilityInvocationScopeAlwaysReleases()
        {
            Assert.That(WorldAbilityWheel.IsAbilityInvocation,Is.False);
            Assert.Throws<InvalidOperationException>(()=>WorldAbilityWheel.Invoke<bool>(()=>throw new InvalidOperationException()));
            Assert.That(WorldAbilityWheel.IsAbilityInvocation,Is.False);
            Assert.That(WorldAbilityWheel.Invoke(()=>WorldAbilityWheel.Invoke(()=>WorldAbilityWheel.IsAbilityInvocation)),Is.True);
            Assert.That(WorldAbilityWheel.IsAbilityInvocation,Is.False);
        }

        [Test]
        public void SuspendedListenerDoesNotRestartWorldAmbience()
        {
            bool paused=AudioListener.pause;var root=new GameObject("Paused ambience test");var clip=AudioClip.Create("Test loop",64,1,8000,false);
            try{
                var source=root.AddComponent<AudioSource>();source.playOnAwake=false;
                var ambience=root.AddComponent<WorldAmbienceAudio>();ambience.Configure(source,clip,null,Array.Empty<Renderer>(),null,null,"",.04f,.12f,.6f);
                AudioListener.pause=true;var update=typeof(WorldAmbienceAudio).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic);
                for(int i=0;i<20;i++)update.Invoke(ambience,null);
                Assert.That(ambience.TargetVolume,Is.Zero);Assert.That(source.isPlaying,Is.False);
            }finally{AudioListener.pause=paused;UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(clip);}
        }

        [TestCase("local_drain")]
        [TestCase("main_drain")]
        public void EitherDrainStopsLocalWaterAndRestoreReleasesIt(string completed)
        {
            bool paused=AudioListener.pause;var root=new GameObject("Two drain audio test");var clip=AudioClip.Create("Test loop",64,1,8000,false);
            try{
                AudioListener.pause=false;
                var state=root.AddComponent<ExplorationStateSaveComponent>();var before=new GameSaveData();state.CaptureSave(before);
                var source=root.AddComponent<AudioSource>();source.playOnAwake=false;
                var ambience=root.AddComponent<WorldAmbienceAudio>();ambience.Configure(source,clip,root.transform,Array.Empty<Renderer>(),null,null,"",.2f,.2f,1);
                ambience.ConfigureWaterRegions(new[]{new Bounds(Vector3.zero,new Vector3(2,1,2))});ambience.ConfigureDrain(state,"local_drain","main_drain");
                var update=typeof(WorldAmbienceAudio).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic);
                update.Invoke(ambience,null);Assert.That(ambience.TargetVolume,Is.EqualTo(.2f));
                state.MarkInteractionCompleted(completed);update.Invoke(ambience,null);Assert.That(ambience.TargetVolume,Is.Zero);
                state.RestoreSave(before);update.Invoke(ambience,null);Assert.That(ambience.TargetVolume,Is.EqualTo(.2f));
            }finally{AudioListener.pause=paused;UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(clip);}
        }

        [Test]
        public void AbilityOnlyInteractionDoesNotConsumeOrdinaryPrompt()
        {
            var root=new GameObject("Ability scope test");
            try{
                var state=root.AddComponent<ExplorationStateSaveComponent>();var action=root.AddComponent<ContextualWorldInteractable>();
                action.Configure("test_ability_scope",false,new LocalizedWorldText(),new LocalizedWorldText(),new StoryConditionSet(),state);action.ConfigureAbilitySelection(true);
                Assert.That(action.CanInteract(root),Is.False);
                Assert.That(WorldAbilityWheel.Invoke(()=>action.CanInteract(root)),Is.True);
                action.ConfigureAbilitySelection(false);Assert.That(action.CanInteract(root),Is.True);
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }

        [Test]
        public void SpriteNpcCollisionDoesNotCompressCameraButRealWallsStillDo()
        {
            var camera=new GameObject("NPC occlusion camera");var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try{
                var controller=camera.AddComponent<ZoneCameraController>();var marker=obstacle.AddComponent<NpcMapMarker>();
                var ignored=typeof(ZoneCameraController).GetMethod("IsIgnoredObstruction",BindingFlags.Instance|BindingFlags.NonPublic);
                Assert.That((bool)ignored.Invoke(controller,new object[]{obstacle.transform}),Is.True);
                Assert.That(obstacle.GetComponent<Collider>().enabled,Is.True);
                UnityEngine.Object.DestroyImmediate(marker);
                Assert.That((bool)ignored.Invoke(controller,new object[]{obstacle.transform}),Is.False);
            }finally{UnityEngine.Object.DestroyImmediate(camera);UnityEngine.Object.DestroyImmediate(obstacle);}
        }
    }
}
