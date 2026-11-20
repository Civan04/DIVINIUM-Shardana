using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsClosureTests
    {
        [Test]
        public void FoundedBackdropReplacesOnlyOldBattleSceneryAndSupportsEverySlot()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);try{
                var stage=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CombatWorldStage>(true)).Single();Assert.That(stage.HasCoreReferences,Is.True);
                Assert.That(stage.transform.Find(VeinsClosureBuilder.OldBackdrop),Is.Null);var model=stage.transform.Find(VeinsClosureBuilder.Model);Assert.That(model,Is.Not.Null);
                Assert.That(File.Exists(VeinsDungeonBuilder.Art+"/Sources/"+VeinsClosureBuilder.Model+".bbmodel"),Is.True);
                var colliders=model.GetComponentsInChildren<MeshCollider>();Assert.That(colliders.Length,Is.GreaterThan(0));Physics.SyncTransforms();
                foreach(var slot in stage.PartySlots.Concat(stage.EnemySlots)){
                    var ray=new Ray(slot.transform.position+Vector3.up,Vector3.down);Assert.That(colliders.Any(c=>c.Raycast(ray,out var hit,2)&&Mathf.Abs(hit.point.y-stage.transform.position.y)<.01f),Is.True,"Fighter has no founded floor: "+slot.name);
                }
                foreach(var filter in model.GetComponentsInChildren<MeshFilter>()){Assert.That(filter.sharedMesh.vertexCount,Is.GreaterThan(0));Assert.That(filter.sharedMesh.uv.Length,Is.EqualTo(filter.sharedMesh.vertexCount));}
                foreach(var material in model.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials)){Assert.That(material.mainTexture,Is.Not.Null);Assert.That(material.shader.name,Does.Not.Contain("Error"));}
                var water=stage.transform.Find("Battle canal - shared stylized water");Assert.That(water,Is.Not.Null);Assert.That(water.GetComponent<Renderer>().sharedMaterial,Is.SameAs(AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat")));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void ApprovedVeinsLoopUsesMusicMixerResumesAfterCombatAndStopsAtTheCommittedExit()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);try{
                var root=scene.GetRootGameObjects().Single(r=>r.name==VeinsClosureBuilder.MusicRoot);var music=root.GetComponent<SceneMusicController>();
                Assert.That(music.Intro,Is.Null);Assert.That(music.StopsForCombatMusic&&music.ResumesAfterCombat,Is.True);Assert.That(music.StopAfterFlag,Is.EqualTo(GameProgressFlags.VeinsCleared));
                Assert.That(music.Loop,Is.SameAs(AssetDatabase.LoadAssetAtPath<AudioClip>(VeinsClosureBuilder.LoopPath)));Assert.That(music.Loop.channels,Is.EqualTo(2));Assert.That(music.Loop.frequency,Is.EqualTo(44100));Assert.That(music.Loop.length,Is.EqualTo(76.8f).Within(.01));
                Assert.That(music.Player.MusicMixerGroup.name,Is.EqualTo("Music"));Assert.That(music.Player.LoopSource.outputAudioMixerGroup,Is.SameAs(music.Player.MusicMixerGroup));Assert.That(music.Player.LoopSource.loop,Is.True);Assert.That(music.Player.LoopSource.playOnAwake,Is.False);
                var importer=(AudioImporter)AssetImporter.GetAtPath(VeinsClosureBuilder.LoopPath);Assert.That(importer.defaultSampleSettings.compressionFormat,Is.EqualTo(AudioCompressionFormat.PCM));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void LegacyArenaDoesNotResumeItsCeremonyAfterCombat()
        {
            var scene=EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);try{var music=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<SceneMusicController>(true)).Single();Assert.That(music.ResumesAfterCombat,Is.False);Assert.That(music.StopAfterFlag,Is.Null.Or.Empty);}finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void NewMusicOptionsAreOptIn()
        {var root=new GameObject("Music defaults");root.SetActive(false);try{var music=root.AddComponent<SceneMusicController>();Assert.That(music.ResumesAfterCombat,Is.False);Assert.That(music.StopAfterFlag,Is.Null.Or.Empty);}finally{Object.DestroyImmediate(root);}}
    }
}
