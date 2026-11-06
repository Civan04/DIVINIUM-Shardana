using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Economy;
using DiviniumShardana.Inventory;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class EconomyRevisionTests
    {
        private ItemCatalog Items => AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
        private CityCatalog Cities => AssetDatabase.LoadAssetAtPath<CityCatalog>("Assets/GameData/Economy/CityCatalog.asset");
        [TestCase("clear_infusion", "Infuso di mirto")]
        [TestCase("medicinal_poultice", "Impacco d'elicriso")]
        [TestCase("purified_salt", "Sale delle saline")]
        [TestCase("taut_cord", "Corda d'asfodelo")]
        [TestCase("still_water", "Acqua di fonte")]
        [TestCase("golden_sip", "Sorso di corbezzolo")]
        [TestCase("common_cup", "Coppa del ristoro")]
        [TestCase("white_fragment", "Scheggia bianca")]
        [TestCase("bare_stone", "Pietra di basalto")]
        [TestCase("drivers_rope", "Corda del nocchiero")]
        public void ApprovedNamesRetainTheirIdsAndLocalizationKeys(string id, string name)
        {
            var item=Items.Find(id);
            Assert.That(item.DisplayName.ItalianFallback,Is.EqualTo(name));
            Assert.That(item.DisplayName.EntryKey,Is.EqualTo("item."+id+".name"));
            Assert.That(item.Icon,Is.Not.Null);
            var tables=LocalizationEditorSettings.GetStringTableCollection("GameData");
            Assert.That(((StringTable)tables.GetTable("it")).GetEntry(item.DisplayName.EntryKey).Value,Is.EqualTo(name));
            Assert.That(((StringTable)tables.GetTable("en")).GetEntry(item.DisplayName.EntryKey).Value,Is.EqualTo(item.DisplayName.EnglishFallback));
        }
        [Test] public void VeinsRewardUsesTheApprovedNameAndCurrentElementalResistances()
        {
            var dialogue=AssetDatabase.LoadAssetAtPath<DiviniumShardana.Dialogue.DialogueAsset>("Assets/Dialogue/Chapter01/Data/MaintenanceEliteVictory.asset");
            var message=dialogue.CompletionMessages.Single();
            Assert.That(message.ItalianFallback,Does.Contain("Scheggia bianca").And.Contain("Fuoco e Aria").And.Not.Contain("Angelici"));
            var tables=LocalizationEditorSettings.GetStringTableCollection("Dialogue");
            Assert.That(((StringTable)tables.GetTable("it")).GetEntry(message.EntryKey).Value,Is.EqualTo(message.ItalianFallback));
        }
        [Test] public void CatalogStillHasFourteenConsumablesAndSeventeenUniqueProtectedTalismans()
        {
            Assert.That(Items.IsValid(out string error),Is.True,error);
            Assert.That(Items.Items.Count(item => !(item is KeyItemDefinition { IsProtectedStoryObject: true })),Is.EqualTo(31));
            Assert.That(Items.Items.Count(i=>i.Category==ItemCategory.Consumable),Is.EqualTo(14));
            foreach(var item in Items.Items)
            {
                Assert.That(item.Icon,Is.Not.Null,item.ItemId);
                Assert.That(item.MaximumQuantity,Is.EqualTo(item.Category==ItemCategory.Talisman||item.Category==ItemCategory.KeyItem?1:item.Rarity==ItemRarity.Rare?5:20),item.ItemId);
                if(item.Category==ItemCategory.Talisman) Assert.That(!item.IsSellable&&!item.IsPurchasable,Is.True,item.ItemId);
            }
            foreach(string id in new[]{"vein_core","preserved_breath","memory_fragment"})
                Assert.That(!Items.Find(id).IsPurchasable&&Items.Find(id).IsSellable,Is.True,id);
        }
        [Test] public void ReviewedDescriptionsExplainRestrictionsWithoutChangingEffects()
        {
            Assert.That(Items.Find("clear_infusion").Description.ItalianFallback,Does.Contain("malus comune"));
            Assert.That(Items.Find("purified_salt").Description.ItalianFallback,Does.Contain("controlli o effetti unici"));
            Assert.That(Items.Find("memory_fragment").Description.ItalianFallback,Does.Contain("Jonah"));
            Assert.That(Items.Find("memory_fragment").Description.ItalianFallback,Does.Contain("non cura e non rianima"));
            Assert.That(Items.Find("three_villages_preparation").Description.ItalianFallback,Does.Contain("cosciente"));
            Assert.That(Items.Find("open_knot").Description.ItalianFallback,Does.Contain("8 punti"));
        }
        [Test] public void CanonicalMarketsKeepTheirPurchaseHistoryKeysAndCorrectTheirTwoStockRules()
        {
            Assert.That(Cities.IsValid(out string error),Is.True,error);
            Assert.That(Cities.Cities.Select(c=>c.CityId),Is.EqualTo(new[]{"salinas","donigala","maimoni"}));
            Assert.That(Cities.Find("donigala").Shop.ShopId,Is.EqualTo("donigala_shop"));
            Assert.That(Cities.Find("donigala").Shop.FindEntry("waking_salts").PurchaseLimit,Is.EqualTo(2));
            var preparation=Cities.Find("maimoni").Shop.FindEntry("three_villages_preparation");
            Assert.That(preparation.PurchaseLimit,Is.EqualTo(2));
            Assert.That(GameProgressFlags.Canonicalize(preparation.RequiredProgressFlag),Is.EqualTo(GameProgressFlags.MaimoniAllied));
        }
        [TestCase("sarchittu",7)] [TestCase("agartha",10)] [TestCase("malu_entu",11)]
        public void FutureCityDefinitionsAreStandaloneAndUseOnlyApprovedExistingGoods(string id,int count)
        {
            var city=AssetDatabase.LoadAssetAtPath<CityDefinition>(EconomyRevisionBuilder.CityPath(id));
            Assert.That(city.IsValid(out string error),Is.True,error);
            Assert.That(Cities.Find(id),Is.Null);
            Assert.That(city.CityId,Is.EqualTo(id));
            Assert.That(city.InnRestPrice,Is.EqualTo(40));
            Assert.That(city.AllianceProgressFlag,Is.EqualTo(EconomyRevisionBuilder.AllianceFlag(id)));
            Assert.That(city.Shop.ShopId,Is.EqualTo("cheatroom_"+id+"_shop"));
            Assert.That(city.Shop.Stock.Count,Is.EqualTo(count));
            Assert.That(city.Shop.Stock.All(e=>Items.Find(e.Item.ItemId)==e.Item&&e.Item.IsPurchasable),Is.True);
            var map=AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath).Find(id);
            Assert.That(map.Kind,Is.EqualTo(WorldMapLocationKind.Landmark));
            Assert.That(map.City,Is.Null); Assert.That(map.HasVerifiedRoute,Is.False);
            Assert.That(map.SceneName,Is.Empty);
            Assert.That(city.DisplayName.ItalianFallback.Replace("'","\u2019"),Is.EqualTo(map.Name.Replace("'","\u2019")));
        }
        [Test] public void PreviewStationsUseTheExistingServicesWithoutRegisteringTravelVisits()
        {
            var scene=EditorSceneManager.OpenPreviewScene(CheatRoomSceneOrganizer.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true)).ToArray();
                var parent=all.Single(t=>t.name==EconomyRevisionBuilder.StationsName);
                Assert.That(parent.parent.name,Is.EqualTo(CheatRoomSceneOrganizer.EconomyRootName));
                Assert.That(parent.childCount,Is.EqualTo(6));
                foreach(string id in EconomyRevisionBuilder.CityIds)
                {
                    var inn=parent.Find("Preview "+id+" Inn Terminal").GetComponent<InnInteractable>();
                    var shop=parent.Find("Preview "+id+" Shop Terminal").GetComponent<ShopInteractable>();
                    Assert.That(inn.RegistersFastTravelVisit,Is.False); Assert.That(inn.Service,Is.Not.Null);
                    Assert.That(inn.City,Is.SameAs(shop.City)); Assert.That(inn.GetComponent<Collider>(),Is.Not.Null);
                    Assert.That(Vector3.Distance(inn.transform.position,CheatRoomSceneOrganizer.EconomyRoomCenter),Is.LessThan(9));
                }
                Assert.That(all.Single(t=>t.name=="salinas Inn Terminal").GetComponent<InnInteractable>().RegistersFastTravelVisit,Is.True);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void ReapplyingPreservesIdsCustomPreviewValuesAndUnrelatedAssets()
        {
            var paths=new[]{CheatRoomSceneOrganizer.ScenePath,"Assets/GameData/Economy/CityCatalog.asset",WorldMapBuilder.DataPath,
                "Assets/Prefabs/UI/ShopView.prefab","Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity"}
                .Concat(Directory.GetFiles("Assets/GameData/Items","*.asset",SearchOption.AllDirectories))
                .Concat(Directory.GetFiles(EconomyRevisionBuilder.Folder,"*.asset")).ToArray();
            var before=paths.ToDictionary(p=>p,File.ReadAllText);
            EconomyRevisionBuilder.Apply();
            foreach(var pair in before) Assert.That(File.ReadAllText(pair.Key),Is.EqualTo(pair.Value),pair.Key);
        }
    }
}
