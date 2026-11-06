using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class WorldMapTests
    {
        private GameObject root;
        private FastTravelService travel;
        private GameProgressSaveComponent progress;
        private CityDefinition city;
        private InnInteractable inn;
        private Transform player;

        [SetUp] public void Setup()
        {
            root = new GameObject("World map test"); player = new GameObject("Player").transform; player.SetParent(root.transform);
            progress = root.AddComponent<GameProgressSaveComponent>(); travel = root.AddComponent<FastTravelService>();
            travel.Configure(null, progress, null, player);
            city = AssetDatabase.LoadAssetAtPath<CityCatalog>("Assets/GameData/Economy/CityCatalog.asset").Find("salinas");
            inn = new GameObject("Inn").AddComponent<InnInteractable>(); inn.transform.SetParent(root.transform); inn.Configure(null, city);
        }
        [TearDown] public void Cleanup() => Object.DestroyImmediate(root);

        [Test] public void NativeViewsAreSeparateAndOnlyLocalStartsActive()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(GameMenuHeaderBuilder.PrefabPath).GetComponent<GameMenuView>();
            Assert.That(view.worldMapView.definition.Artwork, Is.Not.Null);
            Assert.That(view.localMapRoot.gameObject.activeSelf, Is.True);
            Assert.That(view.worldMapRoot.gameObject.activeSelf, Is.False);
            Assert.That(view.worldMapView.GetComponent<MapView>(), Is.Null);
            Assert.That(view.worldMapView.scroll.content, Is.EqualTo(view.worldMapView.artwork.rectTransform));
            Assert.That(view.localMapButton, Is.Not.EqualTo(view.worldMapButton));
        }
        [Test] public void ProductionMapReusesCitiesButDoesNotInventPlayableArrivals()
        {
            var map = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath);
            CollectionAssert.AreEquivalent(new[] { "salinas", "donigala", "maimoni", "ft_sa_domu", "ft_atlantis_gate_camp" },
                map.Locations.Where(location => location.IsTravelDestination).Select(location => location.Id));
            foreach (var location in map.Locations)
            {
                if (location.Kind != WorldMapLocationKind.Home)
                { Assert.That(location.HasVerifiedRoute, Is.False); Assert.That(location.SceneName, Is.Null.Or.Empty); }
                Assert.That(location.Position.x, Is.InRange(0, 1)); Assert.That(location.Position.y, Is.InRange(0, 1));
            }
            WorldMapRouteValidator.Validate(map);
        }
        [Test] public void WorldMapMigrationIsIdempotent()
        {
            string before = File.ReadAllText(GameMenuHeaderBuilder.PrefabPath);
            WorldMapBuilder.Build();
            Assert.That(File.ReadAllText(GameMenuHeaderBuilder.PrefabPath), Is.EqualTo(before));
        }

        [TestCase("salinas", "Salinas de Putzu Idu")]
        [TestCase("donigala", "Cisternas de Donig\u00e0la")]
        [TestCase("maimoni", "Mem\u00f2ria de Maimoni")]
        [TestCase("ft_sa_domu", "Sa domu de Mari Ermi")]
        public void DestinationNamesUseConsistentLocalityNamesInBothLanguagesAndFallbacks(string id, string expected)
        {
            var map = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath);
            var location = map.Find(id);
            string table, key;
            if (location.City != null)
            {
                var name = location.City.DisplayName;
                Assert.That(name.EnglishFallback, Is.EqualTo(expected));
                Assert.That(name.ItalianFallback, Is.EqualTo(expected));
                table = name.TableName; key = name.EntryKey;
            }
            else
            {
                var name = new SerializedObject(map).FindProperty("locations")
                    .GetArrayElementAtIndex(map.Locations.ToList().IndexOf(location)).FindPropertyRelative("displayName");
                Assert.That(name.FindPropertyRelative("englishFallback").stringValue, Is.EqualTo(expected));
                Assert.That(name.FindPropertyRelative("italianFallback").stringValue, Is.EqualTo(expected));
                table = name.FindPropertyRelative("tableName").stringValue;
                key = name.FindPropertyRelative("entryKey").stringValue;
            }
            foreach (string language in new[] { "it", "en" })
            {
                var translations = AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
                    "Assets/Localization/Tables/" + table + "/" + table + "_" + language + ".asset");
                Assert.That(translations.GetEntry(key).LocalizedValue, Is.EqualTo(expected), language + ": " + key);
            }
            Assert.That(location.Name, Is.EqualTo(expected));
        }

        [Test] public void HomeDestinationAndLocalMapLabelsUseTheSameName()
        {
            foreach (string language in new[] { "it", "en" })
            {
                var table = AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
                    "Assets/Localization/Tables/UI_GameMenu/UI_GameMenu_" + language + ".asset");
                foreach (string key in new[] { "map.chapter01_sa_domu.name", "marker.chapter01.sa_domu_rest.name",
                    "marker.chapter01.sa_domu_rest.description", "map.destination.ft_sa_domu" })
                    Assert.That(table.GetEntry(key).LocalizedValue, Is.EqualTo("Sa domu de Mari Ermi"), language + ": " + key);
                var world = AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
                    "Assets/Localization/Tables/UI_World/UI_World_" + language + ".asset");
                Assert.That(world.GetEntry("rest_site.gf01_sa_domu_rest.name").LocalizedValue, Is.EqualTo("Sa domu de Mari Ermi"));
            }
        }
        [Test] public void OverlayMigrationIsIdempotentAndKeepsCompactZoomAndInactivePopups()
        {
            string before = File.ReadAllText(GameMenuHeaderBuilder.PrefabPath);
            WorldMapOverlayBuilder.Build();
            Assert.That(File.ReadAllText(GameMenuHeaderBuilder.PrefabPath), Is.EqualTo(before));
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(GameMenuHeaderBuilder.PrefabPath).GetComponent<GameMenuView>();
            Assert.That(view.mapDestinationsPopup.gameObject.activeSelf, Is.False);
            Assert.That(view.mapSelectionPanel.gameObject.activeSelf, Is.False);
            Assert.That(view.mapSelectionPanel.GetComponent<UnityEngine.UI.ScrollRect>(), Is.Not.Null);
            Assert.That(view.mapZoomSlider.handleRect.sizeDelta, Is.EqualTo(new Vector2(16, 24)));
            Assert.That(((RectTransform)view.mapZoomSlider.handleRect.parent).rect.height, Is.Zero);
            Assert.That(view.worldMapView.markerTemplate.GetComponent<RectTransform>().sizeDelta, Is.EqualTo(new Vector2(52, 52)));
            Assert.That(view.markerListItemTemplate.GetComponent<MapDestinationRow>().icon, Is.Not.Null);
        }
        [Test] public void HomeRequiresDiscoveryAndC3UnlockWithoutInventingAnInn()
        {
            var home = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath).Find("ft_sa_domu");
            Assert.That(home.Kind, Is.EqualTo(WorldMapLocationKind.Home)); Assert.That(home.City, Is.Null);
            Assert.That(travel.IsKnown(home), Is.False);
            progress.UnlockFlag(GameProgressFlags.SaDomuFound); Assert.That(travel.IsKnown(home), Is.True);
            Assert.That(travel.GetAvailability(home), Is.EqualTo(FastTravelAvailability.Locked));
            var save = new GameSaveData(); progress.CaptureSave(save);
            progress.RestoreSave(new GameSaveData()); Assert.That(travel.IsKnown(home), Is.False);
            progress.RestoreSave(save); Assert.That(travel.IsKnown(home), Is.True);
            progress.UnlockFlag(GameProgressFlags.FastTravelUnlocked);
            Assert.That(home.HasVerifiedRoute, Is.True);
            Assert.That(travel.GetAvailability(home), Is.EqualTo(FastTravelAvailability.Unavailable), "No ready save session in this fixture.");
            Assert.That(travel.IsInnVisited(home.Id), Is.False);
        }
        [Test] public void AtlantisCampIsHiddenUntilEstablishedAndBlockedAfterTowerConfirmation()
        {
            var camp = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath).Find("ft_atlantis_gate_camp");
            progress.UnlockFlag(GameProgressFlags.FastTravelUnlocked);
            Assert.That(travel.IsKnown(camp), Is.False);
            progress.UnlockFlag("GF05_GATE_CAMP_OPEN"); Assert.That(travel.IsKnown(camp), Is.True);
            Assert.That(travel.GetAvailability(camp), Is.EqualTo(FastTravelAvailability.ArrivalUnavailable));
            progress.UnlockFlag("GF05_POINT_OF_NO_RETURN");
            Assert.That(travel.GetAvailability(camp), Is.EqualTo(FastTravelAvailability.StoryBlocked));
        }
        [TestCase(1)] [TestCase(2)] public void LegacyMarkerVisitsNeverBecomeInnVisitsOrAuthorizeLocalTeleport(int version)
        {
            var data = new GameSaveData();
            data.customData.Add(new SaveKeyValue { key = "map.fast_travel.visited_destinations", value =
                "{\"version\":" + version + ",\"visitedDestinationIds\":[\"area/salinas\"]}" });
            travel.RestoreSave(data); progress.UnlockFlag(GameProgressFlags.FastTravelUnlocked);
            var marker = new MapMarkerDefinition(); marker.ConfigureFastTravelArrival(true, Vector3.one * 100);
            Assert.That(travel.VisitedDestinationCount, Is.EqualTo(1)); Assert.That(travel.IsInnVisited("salinas"), Is.False);
            Assert.That(travel.GetAvailability(marker), Is.EqualTo(FastTravelAvailability.NotFastTravelPoint));
            Assert.That(travel.TryFastTravel(marker), Is.False); Assert.That(player.position, Is.EqualTo(Vector3.zero));
        }
        [Test] public void VisitingPhysicalInnIsDurableWithoutGrantingAllianceOrTravelUnlock()
        {
            int changed = 0; travel.DestinationsChanged += () => changed++;
            Assert.That(travel.RegisterInnVisited(inn), Is.True); Assert.That(travel.RegisterInnVisited(inn), Is.False);
            Assert.That(changed, Is.EqualTo(1)); Assert.That(travel.IsUnlocked, Is.False); Assert.That(city.IsAllied(progress), Is.False);
            var snapshot = new GameSaveData(); travel.CaptureSave(snapshot);
            travel.RestoreSave(new GameSaveData()); Assert.That(travel.IsInnVisited(city.CityId), Is.False);
            travel.RestoreSave(GameSaveManager.Clone(snapshot)); Assert.That(travel.IsInnVisited(city.CityId), Is.True);
            Assert.That(snapshot.schemaVersion, Is.EqualTo(GameSaveData.CurrentSchemaVersion));
        }
        [TestCase(0, false)] [TestCase(10, true)] public void InactiveOrDistantInnCannotBeDiscovered(float distance, bool active)
        {
            inn.gameObject.SetActive(active); player.position = new Vector3(distance, 0, 0);
            Assert.That(travel.RegisterInnVisited(inn), Is.False); Assert.That(travel.IsInnVisited(city.CityId), Is.False);
        }
        [Test] public void MissingRouteAndStoryLockCannotBeBypassedByVisit()
        {
            var location = new WorldMapLocation(city, Vector2.one * .5f);
            Assert.That(travel.GetAvailability(location), Is.EqualTo(FastTravelAvailability.NotVisited));
            travel.RegisterInnVisited(inn);
            Assert.That(travel.GetAvailability(location), Is.EqualTo(FastTravelAvailability.Locked));
            progress.UnlockFlag(GameProgressFlags.FastTravelUnlocked);
            Assert.That(travel.GetAvailability(location), Is.EqualTo(FastTravelAvailability.ArrivalUnavailable));
            Assert.That(travel.TryFastTravel(location), Is.False);
            progress.UnlockFlag("GF05_POINT_OF_NO_RETURN");
            Assert.That(travel.GetAvailability(location), Is.EqualTo(FastTravelAvailability.StoryBlocked));
        }
        [Test] public void InvalidConfiguredRouteFailsValidationAndLosesVerification()
        {
            var map = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath));
            try
            {
                var so = new SerializedObject(map); var entry = so.FindProperty("locations").GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("sceneName").stringValue = "NonexistentCity";
                entry.FindPropertyRelative("arrivalId").stringValue = "inn"; so.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<BuildFailedException>(() => WorldMapRouteValidator.Validate(map));
                Assert.That(map.Locations[0].HasVerifiedRoute, Is.False);
            }
            finally { Object.DestroyImmediate(map); }
        }
        [TestCase("[]", "[]", true)]
        [TestCase("[]", "[\"salinas\"]", false)]
        [TestCase("[\"area/marker\"]", "[]", false)]
        public void HistoricalC1AssertionAcceptsOnlyLosslessMigration(string oldMarkers, string newInns, bool accepted)
        {
            const string key = "map.fast_travel.visited_destinations";
            var before = new SaveKeyValue { key = key, value = "{\"version\":1,\"visitedDestinationIds\":" + oldMarkers + "}" };
            var after = new SaveKeyValue { key = key, value = "{\"version\":2,\"visitedDestinationIds\":[],\"visitedInnIds\":" + newInns + "}" };
            Assert.That(ChapterOneIntegralPlayModeChecks.CustomDataPreserved(before, after), Is.EqualTo(accepted));
        }
        [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)]
        public void OnlyUniqueCityInnArrivalCanBeVerified(bool duplicateArrival, bool wrongCity)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var map = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath));
            var fixture = new GameObject("Inn route fixture");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fixture, scene);
            try
            {
                var service = fixture.AddComponent<InnService>();
                var innFixture = fixture.AddComponent<InnInteractable>();
                var catalog = AssetDatabase.LoadAssetAtPath<CityCatalog>("Assets/GameData/Economy/CityCatalog.asset");
                innFixture.Configure(service, wrongCity ? catalog.Find("maimoni") : city);
                var arrival = fixture.AddComponent<SceneArrivalPoint>(); arrival.Configure("inn_entry", null);
                if (duplicateArrival)
                {
                    var other = new GameObject("Duplicate"); other.transform.SetParent(fixture.transform);
                    other.AddComponent<SceneArrivalPoint>().Configure("inn_entry", null);
                }
                var link = fixture.AddComponent<WorldMapArrival>(); var linkData = new SerializedObject(link);
                linkData.FindProperty("inn").objectReferenceValue = innFixture;
                linkData.FindProperty("arrival").objectReferenceValue = arrival; linkData.ApplyModifiedPropertiesWithoutUndo();
                var session = fixture.AddComponent<GameSaveSession>();
                fixture.AddComponent<SceneArrivalCoordinator>().Configure(fixture.transform, null, null, session);
                var data = new SerializedObject(map); var entry = data.FindProperty("locations").GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("sceneName").stringValue = "InnFixture";
                entry.FindPropertyRelative("arrivalId").stringValue = "inn_entry"; data.ApplyModifiedPropertiesWithoutUndo();
                if (duplicateArrival || wrongCity)
                {
                    Assert.That(WorldMapRouteValidator.HasValidArrival(map.Locations[0], scene), Is.False);
                    Assert.That(map.Locations[0].HasVerifiedRoute, Is.False);
                }
                else
                {
                    Assert.That(WorldMapRouteValidator.HasValidArrival(map.Locations[0], scene), Is.True);
                    map.Locations[0].SetRouteVerification(true);
                    Assert.That(map.Locations[0].HasVerifiedRoute, Is.True);
                    var snapshot = StorySceneTransitionService.PrepareTransitionSnapshot(map.Locations[0].SceneName, map.Locations[0].ArrivalId, null);
                    Assert.That(snapshot.sceneName, Is.EqualTo(map.Locations[0].SceneName));
                    Assert.That(SceneArrivalCoordinator.GetPendingArrival(snapshot), Is.EqualTo("inn_entry"));
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(map);
            }
        }
    }
}
