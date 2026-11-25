using System;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public sealed class ArenaMapDiscoveryTests
    {
        [Serializable] private sealed class Payload {public int version=1,resolution=128;public string discoveredBits;}
        [TestCase(null)] [TestCase("")] [TestCase("bad!")] [TestCase("AA==")]
        public void InvalidOldFogDoesNotProduceAReplacement(string value)=>Assert.That(ArenaMapDiscoveryMigration.Remap(value,128,128),Is.Null);
        [Test]
        public void ExpandingArenaKeepsOldWorldDiscoveryWithoutRevealingTheCourt()
        {
            var root=new GameObject("Arena fog migration");
            try{
                var area=AssetDatabase.LoadAssetAtPath<MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Arena.asset");
                Assert.That(area.WorldBounds,Is.EqualTo(ArenaMapDiscoveryMigration.CurrentBounds));Assert.That(area.WorldBounds.Contains(new Vector3(0,3.75f,28.35f)),Is.True);
                Assert.That(area.MapNearClipPlane(36,3.75f),Is.EqualTo(30.5f));
                var controller=root.AddComponent<MapSystemController>();controller.Configure(area,null,null,null);
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;typeof(MapSystemController).GetField("fogResolution",flags).SetValue(controller,128);typeof(MapSystemController).GetField("discoveredBits",flags).SetValue(controller,new byte[2048]);
                var save=root.AddComponent<MapDiscoverySaveComponent>();save.Configure(controller);var source=new byte[2048];int index=64*128+64;source[index>>3]|=(byte)(1<<(index&7));
                var data=new GameSaveData{sceneName="Chapter01_Arena",bronze=719};data.EnsureDefaults();
                data.customData.Add(new SaveKeyValue{key="map.discovery.chapter01_arena",value=JsonUtility.ToJson(new Payload{discoveredBits=Convert.ToBase64String(source)})});data.customData.Add(new SaveKeyValue{key="receipt.kept",value="1"});
                save.RestoreSave(data);Assert.That(controller.IsWorldPositionDiscovered(Vector3.zero),Is.True);Assert.That(controller.IsWorldPositionDiscovered(new Vector3(0,0,28)),Is.False);
                Assert.That(ArenaMapDiscoveryMigration.IsMarked(data),Is.True);Assert.That(data.bronze,Is.EqualTo(719));Assert.That(data.customData.Any(e=>e.key=="receipt.kept"&&e.value=="1"),Is.True);
                string once=JsonUtility.ToJson(data),bits=controller.ExportDiscovery();save.RestoreSave(data);Assert.That(JsonUtility.ToJson(data),Is.EqualTo(once));Assert.That(controller.ExportDiscovery(),Is.EqualTo(bits));
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
