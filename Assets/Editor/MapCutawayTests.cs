using DiviniumShardana.Mapping;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class MapCutawayTests
    {
        [Test]
        public void OutdoorAreasKeepTheirNormalCameraFrustum()
        {
            var area = ScriptableObject.CreateInstance<MapAreaDefinition>();
            try { Assert.That(area.MapNearClipPlane(52f, -3f), Is.EqualTo(0.1f)); }
            finally { Object.DestroyImmediate(area); }
        }

        [TestCase(0f, 49.5f)]
        [TestCase(-1.5f, 51f)]
        [TestCase(-3f, 52.5f)]
        public void IndoorSliceFollowsTheCurrentFloor(float playerHeight, float expectedNear)
        {
            var area = ScriptableObject.CreateInstance<MapAreaDefinition>();
            try
            {
                area.ConfigureIndoorCutaway(true);
                Assert.That(area.MapNearClipPlane(52f, playerHeight), Is.EqualTo(expectedNear));
                area.ConfigureIndoorCutaway(false);
                Assert.That(area.MapNearClipPlane(52f, playerHeight), Is.EqualTo(0.1f));
            }
            finally { Object.DestroyImmediate(area); }
        }

        [Test]
        public void InvalidHeightAndNearbyCameraNeverProduceANegativeNearPlane()
        {
            var area = ScriptableObject.CreateInstance<MapAreaDefinition>();
            try
            {
                area.ConfigureIndoorCutaway(true, -20f);
                Assert.That(area.MapNearClipPlane(52f, 0f), Is.EqualTo(51.9f).Within(0.001f));
                Assert.That(area.MapNearClipPlane(0f, 0f), Is.EqualTo(0.1f));
            }
            finally { Object.DestroyImmediate(area); }
        }

        [Test]
        public void NativeVeinsAreaKeepsTheApprovedDiscoveryIdentityAndCutaway()
        {
            var area = AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(
                "Assets/GameData/Story/Chapter01/VeinsDungeon/VeinsMap.asset");
            Assert.That(area.AreaId, Is.EqualTo("gf01_veins_approved_20261118"));
            Assert.That(area.MapNearClipPlane(52f, 0f), Is.EqualTo(49.5f));
            Assert.That(area.FogResolution, Is.EqualTo(256));
        }
    }
}
