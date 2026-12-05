using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using DiviniumShardana.Audio;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneAlphaClosureTests
    {
        [Test]
        public void ApprovedConversationsHaveCompleteBilingualLinesAndEmotions()
        {
            var script=JsonUtility.FromJson<ChapterOneAlphaClosureBuilder.Script>(File.ReadAllText("Docs/Design/Territorio_1a1/Riva_SaDomu_22_Storyboard_Dialoghi.json"));
            var english=JsonUtility.FromJson<ChapterOneAlphaClosureBuilder.Translation>(File.ReadAllText("Docs/Design/Territorio_1a1/Riva_SaDomu_EN.json"));
            foreach(var c in script.conversations)
            {
                var asset=AssetDatabase.LoadAssetAtPath<DialogueAsset>(c.asset);Assert.That(asset.IsValid(out var error),Is.True,error);
                Assert.That(asset.ConversationId,Is.EqualTo(c.runtimeOwner));Assert.That(asset.PresentationMode,Is.EqualTo(DialoguePresentationMode.Standard));
                var lines=asset.Nodes.Where(n=>n.type==DialogueNodeType.Line).ToArray();var en=english.conversations.Single(e=>e.id==c.id).lines;
                Assert.That(lines.Length,Is.EqualTo(c.lines.Length));
                for(int i=0;i<lines.Length;i++)
                {
                    var so=new SerializedObject(asset);var value=so.FindProperty("nodes").GetArrayElementAtIndex(i).FindPropertyRelative("text");
                    Assert.That(value.FindPropertyRelative("italianFallback").stringValue,Is.EqualTo(c.lines[i].text));
                    Assert.That(value.FindPropertyRelative("englishFallback").stringValue,Is.EqualTo(en[i]));
                    Assert.That(lines[i].speakerEmotion.ToString(),Is.EqualTo(c.lines[i].emotion));Assert.That(lines[i].speaker,Is.Not.Null);
                    if(!string.IsNullOrEmpty(c.lines[i].retainedKey))Assert.That(lines[i].nodeId,Is.EqualTo(c.lines[i].retainedKey));
                }
            }
        }
        [Test]
        public void DiscoveryAndHabitationKeepTheirSeparateDurableOwners()
        {
            var d=AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/gf01_sa_domu_discovery.asset");
            Assert.That(d.Nodes.Last().events.Single().type,Is.EqualTo(DialogueEventType.UnlockFlag));
            Assert.That(d.Nodes.Last().events.Single().key,Is.EqualTo(GameProgressFlags.SaDomuFound));
            var p=AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/gf01_sa_domu_preparation.asset");
            Assert.That(p.Nodes.Last().events.Single().key,Is.EqualTo(ChapterOneShelterContentBuilder.HabitableId));
            Assert.That(p.Nodes.Last().events.Single().type,Is.EqualTo(DialogueEventType.BeginStorySequence));
        }
        [Test]
        public void CreditsDoNotGrantResourcesOpenRoutesOrLoadAnotherChapter()
        {
            var asset=AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(ChapterOneAlphaClosureBuilder.Data+"/ChapterOneCredits.asset");
            Assert.That(asset.IsValid(out var error),Is.True,error);Assert.That(asset.Repeatable,Is.False);
            Assert.That(asset.FixedExperience,Is.Zero);Assert.That(asset.QuestEffects,Is.Empty);Assert.That(asset.UnlockFlags,Is.Empty);
            Assert.That(asset.HasSceneTransition,Is.False);Assert.That(asset.Prerequisites.Conditions.Count,Is.EqualTo(2));
            foreach(var locale in new[]{"en","it"})Assert.That(AssetDatabase.LoadAssetAtPath<StringTable>("Assets/Localization/Tables/UI_Credits/UI_Credits_"+locale+".asset").GetEntry("credits.body").LocalizedValue,Does.Not.Contain("[Nome"));
        }
        [Test]
        public void TerritoryUsesApprovedCityAndAnUnclutteredEndingInsteadOfPrototypeBoundary()
        {
            var scene=EditorSceneManager.OpenPreviewScene(ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var city=all.Single(t=>t.name=="Atlantide approvata - fondale C1");
                Assert.That(city.localScale,Is.EqualTo(Vector3.one));Assert.That(city.position,Is.EqualTo(TerritoryScaleStudyBuilder.Read().cityCentre));
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(city.gameObject),Is.EqualTo(AtlantisUrbanBuilder.Prefabs+"AtlantisUrbanStudy.prefab"));
                Assert.That(all.Any(t=>t.name.Contains("volumi da valutare")),Is.False);
                Assert.That(all.Count(t=>t.GetComponent<ChapterOneEndingDirector>()!=null),Is.EqualTo(1));
                Assert.That(all.Count(t=>t.GetComponent<WorldRouteSignText>()!=null),Is.EqualTo(4));
                Assert.That(all.Single(t=>t.name=="Strada esistente verso Maimoni").GetComponentsInChildren<Renderer>(true).All(r=>!r.enabled),Is.True);
                Assert.That(all.Any(t=>t.name=="Maimoni - chiusura in legno caduto"),Is.False);
                Assert.That(all.Single(t=>t.name=="Maimoni - cancello e mura").childCount,Is.GreaterThanOrEqualTo(301));
                var font=AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>("Assets/Art/UI/DiviniumUiTheme.asset").MenuFont;
                Assert.That(all.Select(t=>t.GetComponent<TextMesh>()).Where(t=>t!=null).All(t=>t.font==font),Is.True);
                Assert.That(all.Select(t=>t.GetComponent<WorldDialogueTrigger>()).Where(t=>t!=null).Any(t=>t.Dialogue?.ConversationId==ChapterOneMorningContentBuilder.BoundaryDialogueId),Is.False);
                Assert.That(all.Select(t=>t.GetComponent<ChapterOneTerritoryStage>()).Single(s=>s!=null).CinematicTitle.sprite,Is.Not.Null);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void DepartureCanObserveTheOpenPassageRatherThanSpeakingFromTheHiddenFork()
        {
            var scene=EditorSceneManager.OpenPreviewScene(ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var trigger=all.Select(t=>t.GetComponent<WorldDialogueTrigger>()).Single(t=>t!=null&&t.Dialogue?.ConversationId==ChapterOneMorningContentBuilder.CrossroadsDialogueId);
                var layout=TerritoryScaleStudyBuilder.Read();var gate=layout.blocks.Single(b=>b.id=="E").position;
                Assert.That(Vector3.Distance(trigger.transform.position,gate),Is.InRange(10,18));
                Assert.That(all.Single(t=>t.name=="Chiusura C1 E").GetComponent<Collider>().bounds.size.magnitude,Is.GreaterThan(350));
                Assert.That(all.Single(t=>t.name=="Chiusura C1 F").GetComponent<Collider>().bounds.size.magnitude,Is.GreaterThan(350));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void ShelterUsesNativeOpaqueGeometryWithoutTheOldOutdoorPierAndWater()
        {
            var scene=EditorSceneManager.OpenPreviewScene(ChapterOneAlphaClosureBuilder.House);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(all.Any(t=>t.name=="Shallow Water"||t.name=="Fishing Pier"),Is.False);
                Assert.That(all.Count(t=>t.name=="SaDomuInterior"),Is.EqualTo(1));Assert.That(all.Count(t=>t.name=="SaDomuBed"),Is.EqualTo(2));
                foreach(var bed in all.Where(t=>t.name=="SaDomuBed"))
                {
                    Assert.That(bed.position.y,Is.EqualTo(0).Within(.001f));
                    Assert.That(bed.GetComponent<BoxCollider>(),Is.Not.Null);
                }
                var geometry=all.Single(t=>t.name=="SaDomuInterior").GetComponentInChildren<MeshFilter>();
                Assert.That(geometry.GetComponent<MeshCollider>().sharedMesh,Is.SameAs(geometry.sharedMesh));
                Assert.That(geometry.GetComponent<Renderer>().sharedMaterial.GetFloat("_Surface"),Is.Zero);
                Assert.That(geometry.sharedMesh.uv.Length,Is.EqualTo(geometry.sharedMesh.vertexCount));
                Assert.That(geometry.sharedMesh.bounds.max.y,Is.GreaterThan(3.5f));
                var camera=all.Select(t=>t.GetComponent<ZoneCameraController>()).Single(t=>t!=null).ActiveProfile;
                Assert.That(camera.NearPlaneCutawayMargin,Is.Zero);
                Assert.That(camera.WorldOffset.y,Is.LessThan(2.7f));
                Assert.That(all.Count(t=>t.name=="SaDomuWallLamp"),Is.EqualTo(2));
                foreach(var actor in all.Where(t=>t.name=="Jonah - prima serata"||t.name=="Jonah - partenza al mattino"))
                    Assert.That(actor.Find(JonahSpriteBuilder.VisualName).position.y,Is.EqualTo(0).Within(.001f),"Scene actor feet must stay on the floor.");
                Assert.That(all.Count(t=>t.GetComponent<GameSaveSession>()!=null),Is.EqualTo(1));
                Assert.That(all.Select(t=>t.GetComponent<WorldPreparationInteractable>()).Single(t=>t!=null).Prerequisites.IsEmpty,Is.False);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void FinaleCuesAreDedicatedAndOldMenuMusicIsDisabled()
        {
            foreach(var path in new[]{ChapterOneTerritoryBuilder.ScenePath,ChapterOneAlphaClosureBuilder.House})
            {
                var scene=EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                    var music=all.Select(t=>t.GetComponent<ChapterOneFinalMusic>()).Single(t=>t!=null);
                    var serialized=new SerializedObject(music);
                    foreach(var name in new[]{"shore","village","shelter","credits"})
                    {
                        var clip=serialized.FindProperty(name).objectReferenceValue as AudioClip;
                        Assert.That(clip,Is.Not.Null);Assert.That(clip.length,Is.GreaterThan(60));
                        Assert.That(AssetDatabase.GetAssetPath(clip),Does.Contain("/ChapterOneFinale/"));
                        var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                        Assert.That(importer.defaultSampleSettings.compressionFormat,Is.EqualTo(AudioCompressionFormat.PCM));
                        Assert.That(importer.defaultSampleSettings.preloadAudioData,Is.True);
                    }
                    Assert.That(all.Select(t=>t.GetComponent<SceneMusicController>()).Where(t=>t!=null).All(t=>!t.enabled),Is.True);
                }
                finally{EditorSceneManager.ClosePreviewScene(scene);}
            }
        }
        [Test]
        public void CreditsUseSharedPaletteAndFonts()
        {
            var scene=EditorSceneManager.OpenPreviewScene(ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                var root=scene.GetRootGameObjects().Single(t=>t.name=="Titoli del capitolo I");
                var theme=AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>("Assets/Art/UI/DiviniumUiTheme.asset");
                Assert.That(root.GetComponent<DiviniumUiThemeContext>().Theme,Is.SameAs(theme));
                Assert.That(root.transform.Find("Titoli/Fondo").GetComponent<Image>().color,Is.EqualTo(theme.Abyss));
                Assert.That(root.transform.Find("Titoli/Titolo").GetComponent<Text>().color,Is.EqualTo(theme.PrimaryText));
                Assert.That(root.transform.Find("Titoli/Titolo").GetComponent<Text>().font,Is.SameAs(theme.MenuFont));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
