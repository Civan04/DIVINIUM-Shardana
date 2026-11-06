using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class SinisWorldMapTests
    {
        private WorldMapDefinition Production => AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath);
        private static Vector2 Geo(double longitude, double latitude) =>
            new Vector2((float)((longitude - 8.25) / .626), (float)((latitude - 39.85) / .27));
        private static MapAreaDefinition Area(string suffix) => AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(
            "Assets/Mapping/Story/Chapter01/MapArea_Chapter01_" + suffix + ".asset");

        [Test] public void CleanProductionArtworkIsExactlyTheApprovedUnlabelledExport()
        {
            CollectionAssert.AreEqual(File.ReadAllBytes("Docs/Design/Cartografia/Sinis_Mappa_Unity.png"), File.ReadAllBytes(WorldMapBuilder.ArtPath));
            Assert.That(Production.Artwork.rect.size, Is.EqualTo(new Vector2(3200, 1800)));
            Assert.That(AssetDatabase.AssetPathToGUID(WorldMapBuilder.ArtPath), Is.EqualTo("0c5f503a69d0b635ab950003433cea8a"));
            Assert.That(Production.Locations.Count, Is.EqualTo(10));
            Assert.That(Production.Locations.Count(location => location.IsTravelDestination), Is.EqualTo(5));
        }

        [TestCase("salinas", 8.4098033, 40.0240303)]
        [TestCase("maimoni", 8.4013907, 39.9140834)]
        [TestCase("donigala", 8.5732444, 39.9356611)]
        [TestCase("ft_sa_domu", 8.4023, 39.9678)]
        [TestCase("campo_entroterra", 8.605, 40.061)]
        [TestCase("agartha", 8.73359, 40.062078)]
        [TestCase("malu_entu", 8.309, 39.993)]
        [TestCase("sarchittu", 8.4921135, 40.0898857)]
        [TestCase("atlantide", 8.501, 39.967)]
        public void MarkersUseTheNewMapCalibrationNotTheOldArtworkCoordinates(string id, double longitude, double latitude)
        {
            var location = Production.Find(id);
            Assert.That(Vector2.Distance(location.Position, Geo(longitude, latitude)), Is.LessThan(.00003f), id);
            Assert.That(location.MarkerIcon, Is.Not.Null);
        }

        [Test] public void EmblemsAndHouseIconsAreSharedWithoutInventingTravelArrivals()
        {
            Assert.That(Production.Find("agartha").MarkerIcon, Is.EqualTo(Production.Find("malu_entu").MarkerIcon));
            Assert.That(Production.Find("atlantide").MarkerIcon, Is.Not.EqualTo(Production.Find("agartha").MarkerIcon));
            Assert.That(Production.Find("campo_entroterra").MarkerIcon, Is.EqualTo(Production.Find("ft_sa_domu").MarkerIcon));
            Assert.That(Production.Find("campo_entroterra").Name, Is.EqualTo("Sa domu de Milis"));
            foreach (var location in Production.Locations.Where(location => !location.IsTravelDestination))
            { Assert.That(location.HasVerifiedRoute, Is.False); Assert.That(location.SceneName, Is.Null.Or.Empty); }
        }

        [TestCase("sarchittu")] [TestCase("campo_entroterra")] [TestCase("agartha")] [TestCase("malu_entu")]
        public void NewSettlementsRequireAnExplicitRevealAndNeverAuthorizeTeleport(string id)
        {
            var root = new GameObject("Reveal fixture");
            try
            {
                var progress = root.AddComponent<GameProgressSaveComponent>();
                var travel = root.AddComponent<FastTravelService>(); travel.Configure(null, progress, null, root.transform);
                var location = Production.Find(id);
                Assert.That(travel.IsKnown(location), Is.False);
                progress.UnlockFlag(location.DiscoveryFlag);
                Assert.That(travel.IsKnown(location), Is.True);
                Assert.That(travel.IsUnlocked, Is.False);
                progress.UnlockFlag(GameProgressFlags.FastTravelUnlocked);
                Assert.That(travel.GetAvailability(location), Is.EqualTo(FastTravelAvailability.NotFastTravelPoint));
                Assert.That(travel.TryFastTravel(location), Is.False);
                var snapshot = new GameSaveData(); progress.CaptureSave(snapshot);
                progress.RestoreSave(new GameSaveData()); Assert.That(travel.IsKnown(location), Is.False);
                progress.RestoreSave(GameSaveManager.Clone(snapshot)); Assert.That(travel.IsKnown(location), Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("Cells")] [TestCase("Arena")] [TestCase("Veins")] [TestCase("SaDomu")]
        public void EveryC1AreaHasOnePlacementAndNoUnconfiguredAreaFallback(string suffix)
        {
            var area = Area(suffix);
            Assert.That(Production.AreaPlacements.Count(placement => placement.Area == area), Is.EqualTo(1));
            Assert.That(Production.TryProjectPlayer(area, area.WorldBounds.center, out _), Is.True);
            Assert.That(Production.TryProjectPlayer(null, Vector3.zero, out _), Is.False);
            var cheat = AssetDatabase.LoadAssetAtPath<MapAreaDefinition>("Assets/Mapping/Prototype/MapArea_GameplayCheatRoom.asset");
            Assert.That(Production.TryProjectPlayer(cheat, Vector3.zero, out _), Is.False);
            Assert.That(Production.TryProjectPlayer(area, area.WorldBounds.max + Vector3.one * 2, out _), Is.False);
        }

        [TestCase(0, -21, 8.501, 39.967)]
        [TestCase(0, 22, 8.445, 39.966)]
        [TestCase(0, 37, 8.419, 39.965)]
        [TestCase(-38, 46, 8.4023, 39.9678)]
        [TestCase(-18, 58, 8.416, 39.978)]
        [TestCase(10, 46, 8.410, 39.943)]
        public void VeinsAndExteriorJunctionsFollowPhysicalPosition(float x, float z, double longitude, double latitude)
        {
            Assert.That(Production.TryProjectPlayer(Area("Veins"), new Vector3(x, 0, z), out Vector2 position), Is.True);
            Assert.That(Vector2.Distance(position, Geo(longitude, latitude)), Is.LessThan(.00003f));
        }

        [Test] public void RouteInterpolationBacktrackingHeightAndRestoredPositionAreIndependentOfQuestProgress()
        {
            var area = Area("Veins");
            Vector3 before = new Vector3(0, 0, -21), halfway = new Vector3(0, 80, .5f);
            Production.TryProjectPlayer(area, before, out Vector2 start);
            Production.TryProjectPlayer(area, new Vector3(0, 0, 22), out Vector2 end);
            Assert.That(Production.TryProjectPlayer(area, halfway, out Vector2 middle), Is.True);
            Assert.That(Vector2.Distance(middle, (start + end) * .5f), Is.LessThan(.00001f));
            var saved = new GameSaveData(); saved.player.position = new SerializableVector3(before);
            var restored = GameSaveManager.Clone(saved);
            Production.TryProjectPlayer(area, restored.player.position.ToVector3(), out Vector2 backtracked);
            Assert.That(backtracked, Is.EqualTo(start));
            Assert.That(Vector2.Distance(middle, backtracked), Is.GreaterThan(.01f));
        }

        [TestCase(float.NaN, 0)] [TestCase(float.PositiveInfinity, 0)] [TestCase(0, float.NegativeInfinity)]
        public void NonFinitePlayerCoordinatesCannotPoisonTheUI(float x, float z) =>
            Assert.That(Production.TryProjectPlayer(Area("Veins"), new Vector3(x, 0, z), out _), Is.False);

        [Test] public void AreaPlacementMapsBothWorldAxesWithoutStretchingRoomCoordinatesIntoTheWholeWorld()
        {
            var area = ScriptableObject.CreateInstance<MapAreaDefinition>();
            try
            {
                area.Configure("fixture", new Bounds(Vector3.zero, new Vector3(20, 8, 40)), 8, 32, 5, 128, Color.black);
                var placement = new WorldMapAreaPlacement(area, new Rect(.2f, .3f, .1f, .2f));
                Assert.That(placement.TryProject(new Vector3(-10, 2, -20), out Vector2 minimum), Is.True);
                Assert.That(minimum, Is.EqualTo(new Vector2(.2f, .3f)));
                placement.TryProject(new Vector3(10, 0, 20), out Vector2 maximum);
                Assert.That(Vector2.Distance(maximum, new Vector2(.3f, .5f)), Is.LessThan(.00001f));
            }
            finally { Object.DestroyImmediate(area); }
        }

        [Test] public void NativePlayerMarkerIsSeparateFromDestinationsAndDoesNotBlockPointerInput()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(GameMenuHeaderBuilder.PrefabPath).GetComponent<GameMenuView>().worldMapView;
            Assert.That(view.playerMarker, Is.Not.Null);
            Assert.That(view.playerMarker.parent, Is.EqualTo(view.artwork.transform));
            Assert.That(view.playerMarker.pivot, Is.EqualTo(Vector2.one * .5f));
            Assert.That(((RectTransform)view.markerTemplate.transform).pivot, Is.EqualTo(Vector2.one * .5f));
            Assert.That(view.playerMarker.gameObject.activeSelf, Is.False);
            Assert.That(view.playerMarker.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget), Is.True);
        }

        [TestCase("empty")] [TestCase("degenerate")] [TestCase("nonfinite")]
        public void InvalidCalibrationHidesTheMarkerRatherThanInventingAnOrigin(string kind)
        {
            var area = ScriptableObject.CreateInstance<MapAreaDefinition>();
            try
            {
                area.Configure("fixture", new Bounds(Vector3.zero, new Vector3(20, 8, 40)), 8, 32, 5, 128, Color.black);
                var segments = kind == "empty" ? Array.Empty<WorldMapPositionSegment>() : new[] {
                    new WorldMapPositionSegment(Vector2.zero, kind == "degenerate" ? Vector2.zero : Vector2.up,
                        kind == "nonfinite" ? new Vector2(float.NaN, 0) : Vector2.zero, Vector2.one) };
                Assert.That(new WorldMapAreaPlacement(area, segments).TryProject(Vector3.zero, out _), Is.False);
            }
            finally { Object.DestroyImmediate(area); }
        }

        [Test] public void SinisMigrationIsIdempotentAndPreservesVerifiedHomeTravel()
        {
            string prefab = File.ReadAllText(GameMenuHeaderBuilder.PrefabPath), data = File.ReadAllText(WorldMapBuilder.DataPath);
            SinisWorldMapBuilder.Apply();
            Assert.That(File.ReadAllText(GameMenuHeaderBuilder.PrefabPath), Is.EqualTo(prefab));
            Assert.That(File.ReadAllText(WorldMapBuilder.DataPath), Is.EqualTo(data));
            Assert.That(Production.Find("ft_sa_domu").HasVerifiedRoute, Is.True);
        }
    }
}
