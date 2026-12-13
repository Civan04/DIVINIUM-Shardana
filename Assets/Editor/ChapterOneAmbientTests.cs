using System;
using System.Linq;
using DiviniumShardana.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneAmbientTests
    {
        [TestCase(false,5)] [TestCase(true,1)]
        public void NativeScenesHaveOnlyEnvironmentalLayersAndNoRejectedCues(bool house,int count)
        {
            var scene=EditorSceneManager.OpenPreviewScene(house?ChapterOneAlphaClosureBuilder.House:ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var sounds=all.Select(t=>t.GetComponent<WorldAmbienceAudio>()).Where(a=>a!=null).ToArray();
                Assert.That(sounds.Length,Is.EqualTo(count));
                foreach(var sound in sounds)
                {
                    var data=new SerializedObject(sound);
                    var clip=(AudioClip)data.FindProperty("loop").objectReferenceValue;
                    Assert.That(AssetDatabase.GetAssetPath(clip),Does.StartWith(ChapterOneAmbientRevision.Folder));
                    Assert.That(sound.Source.outputAudioMixerGroup.name,Is.EqualTo("SFX"));
                    Assert.That(data.FindProperty("playDuringNarrative").boolValue,Is.True);
                }
                var music=all.Select(t=>t.GetComponent<ChapterOneFinalMusic>()).Single(a=>a!=null);
                Assert.That(music.HasAssignedCues,Is.True);
                foreach(var field in new[]{"shore","village","shelter","credits","shoreIntro","shoreReveal"})
                    Assert.That(AssetDatabase.GetAssetPath(new SerializedObject(music).FindProperty(field).objectReferenceValue),
                        Does.StartWith(ChapterOneFinalMusicRevision.Folder+"/"));
                if(!house)
                {
                    var birds=new SerializedObject(sounds.Single(s=>s.name=="Richiami diurni occasionali"));
                    Assert.That(birds.FindProperty("daylightOnly").boolValue,Is.True);
                    Assert.That(birds.FindProperty("repeatDelay").vector2Value.x,Is.GreaterThanOrEqualTo(20));
                    Assert.That(birds.FindProperty("waterRegions").arraySize,Is.GreaterThan(0));
                    var lagoon=new SerializedObject(sounds.Single(s=>s.name=="Acqua calma della laguna"));
                    Assert.That(lagoon.FindProperty("distanceFade").boolValue,Is.True);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void AllFiveExcerptsHaveNonSilentPcmAndSeamlessBoundaries()
        {
            foreach(var name in new[]{"Wind_Loop","Lagoon_Loop","Foliage_Loop","IndoorWind_Loop","Birds_Call"})
            {
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(ChapterOneAmbientRevision.Folder+"/"+name+".wav");
                Assert.That(clip,Is.Not.Null);clip.LoadAudioData();var data=new float[clip.samples*clip.channels];Assert.That(clip.GetData(data,0),Is.True);
                Assert.That(data.Any(v=>Mathf.Abs(v)>.001f),Is.True,name+" is silent");
                Assert.That(data.Max(v=>Mathf.Abs(v)),Is.LessThan(.9f));
                for(int channel=0;channel<clip.channels;channel++) Assert.That(Mathf.Abs(data[channel]-data[data.Length-clip.channels+channel]),Is.LessThan(.0001f));
            }
        }
    }
}
