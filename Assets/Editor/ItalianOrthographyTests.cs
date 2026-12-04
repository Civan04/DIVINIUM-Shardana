using System.Linq;
using System;
using System.IO;
using DiviniumShardana.Mapping;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public sealed class ItalianOrthographyTests
    {
        [TestCase("Il meccanismo e gia in posizione.","Il meccanismo \u00e8 gi\u00e0 in posizione.")]
        [TestCase("Si'. Si e' richiusa dietro di me.","S\u00ec. Si \u00e8 richiusa dietro di me.")]
        [TestCase("C'e' una via. Puo portarci piu giu.","C'\u00e8 una via. Pu\u00f2 portarci pi\u00f9 gi\u00f9.")]
        [TestCase("Velocita e priorita: perche?","Velocit\u00e0 e priorit\u00e0: perch\u00e9?")]
        [TestCase("Un respiro e il debole movimento di una catena.","Un respiro e il debole movimento di una catena.")]
        [TestCase("La meta del viaggio e la strada per la Terra.","La meta del viaggio e la strada per la Terra.")]
        [TestCase("world.veins.ability_title / {0} / <b>HP</b>","world.veins.ability_title / {0} / <b>HP</b>")]
        public void CorrectionsPreserveConjunctionsIdentifiersAndFormatting(string before,string after)
        {Assert.That(ItalianOrthography.Correct(before),Is.EqualTo(after));Assert.That(ItalianOrthography.Correct(after),Is.EqualTo(after));}

        [Test]
        public void ItalianTablesHaveNoKnownOrthographicRegressions()
        {
            foreach(var collection in LocalizationEditorSettings.GetStringTableCollections())foreach(var table in collection.StringTables.Where(t=>t.LocaleIdentifier.Code=="it"))foreach(var entry in table.Values)
                Assert.That(ItalianOrthography.Correct(entry.Value),Is.EqualTo(entry.Value),collection.TableCollectionName+"/"+entry.Key);
        }

        [Test]
        public void MouthStoneUsesWallTilesAndFloorDecorStaysOutsideTheMainWalkingStrip()
        {
            var source=VeinsApprovedLayoutBuilder.ReadDetails();Assert.That(source.items.Single(i=>i.id=="channel_pottery").x,Is.EqualTo(10.5f));
            Assert.That(source.items.Single(i=>i.id=="f_pottery").x,Is.EqualTo(91.55f));
            var palette=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Chapter01/Veins/Textures/VeinsArrivalPalette.png");Assert.That(palette,Is.Not.Null);
        }
        [Serializable] private sealed class NativeModel { public NativeElement[] elements; }
        [Serializable] private sealed class NativeElement { public string name;public float[] from,to;public NativeFaces faces; }
        [Serializable] private sealed class NativeFaces { public NativeFace north,south; }
        [Serializable] private sealed class NativeFace { public float[] uv; }
        [Test]
        public void NewMouthFacesMatchTheAdjacentWallTextureDensity()
        {
            var data=JsonUtility.FromJson<NativeModel>(File.ReadAllText("Assets/Art/Environment/Chapter01/Veins/Sources/VeinsChannelStraight.bbmodel"));
            var panels=data.elements.Where(e=>e.name=="Hydraulic mouth wall-matched stone").ToArray();Assert.That(panels.Length,Is.EqualTo(16));
            foreach(var panel in panels)foreach(var face in new[]{panel.faces.north,panel.faces.south}){
                Assert.That(face.uv[0],Is.Zero);Assert.That(Mathf.Abs(face.uv[2]-face.uv[0]),Is.EqualTo((panel.to[0]-panel.from[0])*2).Within(.001));
            }
        }
        [Test]
        public void ArenaKeepsFiveCourtMarkersAndTheWholeMonolithBelowTheMapSlice()
        {
            var scene=EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try{
                var markers=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NpcMapMarker>(true)).ToArray();Assert.That(markers.Length,Is.EqualTo(5));
                Assert.That(markers.Any(m=>m.name.StartsWith("Cleito"))&&markers.Any(m=>m.name.StartsWith("Caliel"))&&markers.Any(m=>m.name.StartsWith("Chamuel")),Is.True);
                var stone=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Pietra del Tributo - Blockbench").GetComponentInChildren<Renderer>();
                var map=AssetDatabase.LoadAssetAtPath<MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Arena.asset");Assert.That(stone.bounds.max.y,Is.LessThan(36-map.MapNearClipPlane(36,0)));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
