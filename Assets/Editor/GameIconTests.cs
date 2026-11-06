using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class GameIconTests
    {
        private GameIconCatalog Catalog => AssetDatabase.LoadAssetAtPath<GameIconCatalog>(GameIconsBuilder.CatalogPath);

        [Test]
        public void CompleteSetHasDistinctCrispTransparentSprites()
        {
            Assert.That(Catalog.Count, Is.EqualTo(GameIconsBuilder.Symbols.Length + GameIconsBuilder.Objects.Length));
            var hashes = new HashSet<string>();
            foreach (string id in GameIconsBuilder.Symbols.Concat(GameIconsBuilder.Objects))
            {
                var sprite = Catalog.Find(id); Assert.That(sprite, Is.Not.Null, id);
                int size = GameIconsBuilder.Symbols.Contains(id) ? 32 : 64;
                Assert.That(sprite.rect.size, Is.EqualTo(Vector2.one * size), id);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point), id);
                Assert.That(importer.mipmapEnabled, Is.False, id);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), id);
                Assert.That(sprite.texture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), id);
                var pixels = sprite.texture.GetPixels32();
                Assert.That(pixels.Any(pixel => pixel.a == 0) && pixels.Any(pixel => pixel.a == 255), Is.True, id);
                Assert.That(pixels.All(pixel => pixel.a == 0 || pixel.a == 255), Is.True, id);
                Assert.That(pixels.Distinct().Count(), Is.LessThanOrEqualTo(14), id);
                hashes.Add(Convert.ToBase64String(SHA256.Create().ComputeHash(sprite.texture.EncodeToPNG())));
            }
            Assert.That(hashes.Count, Is.EqualTo(GameIconsBuilder.Symbols.Length + GameIconsBuilder.Objects.Length));
        }

        [Test]
        public void AllCatalogItemsUseTheirOwnSpriteIncludingTheProtectedWeight()
        {
            var items = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            Assert.That(items.Items.Count, Is.EqualTo(32));
            foreach (var item in items.Items) Assert.That(item.Icon, Is.SameAs(Catalog.Find(item.ItemId)), item.ItemId);
            Assert.That(items.Items.Any(item => item.ItemId == "bronze"), Is.False);
            Assert.That(items.Find("gf01_inscribed_weight"), Is.TypeOf<KeyItemDefinition>());
        }

        [TestCase(CombatElement.None, "element_neutral")]
        [TestCase(CombatElement.Fire, "element_fire")]
        [TestCase(CombatElement.Water, "element_water")]
        [TestCase(CombatElement.Earth, "element_earth")]
        [TestCase(CombatElement.Air, "element_air")]
        [TestCase(CombatElement.Philotes, "element_philotes")]
        [TestCase(CombatElement.Neikos, "element_neikos")]
        public void ElementLookupUsesSixElementsAndANonElementalCenter(CombatElement value, string id)
        { Assert.That(Catalog.Element(value), Is.SameAs(Catalog.Find(id))); }

        [Test]
        public void UnknownIdentityIsNeverReportedAsNeutralOrArtificial()
        {
            foreach (CombatElement element in Enum.GetValues(typeof(CombatElement)))
                Assert.That(Catalog.Element(element, false), Is.SameAs(Catalog.Find("identity_unknown")));
            foreach (CombatantNature nature in Enum.GetValues(typeof(CombatantNature)))
                Assert.That(Catalog.Nature(nature, CombatBodyKind.Artificial, false), Is.SameAs(Catalog.Find("identity_unknown")));
            Assert.That(Catalog.Element((CombatElement)999), Is.SameAs(Catalog.Find("identity_unknown")));
            Assert.That(Catalog.Element(CombatElement.None), Is.Not.SameAs(Catalog.Find("identity_unknown")));
        }

        [TestCase(CombatantNature.Human, "nature_human")]
        [TestCase(CombatantNature.Angelic, "nature_angelic")]
        [TestCase(CombatantNature.Demonic, "nature_demonic")]
        [TestCase(CombatantNature.HumanAngelic, "nature_human_angelic")]
        [TestCase(CombatantNature.HumanDemonic, "nature_human_demonic")]
        [TestCase(CombatantNature.AngelicDemonic, "nature_angelic_demonic")]
        [TestCase(CombatantNature.Biological, "nature_human")]
        public void NaturesAndTrueHybridsHaveTheirOwnSymbols(CombatantNature nature, string id)
        { Assert.That(Catalog.Nature(nature, CombatBodyKind.Organic, true), Is.SameAs(Catalog.Find(id))); }

        [Test]
        public void ArtificialStructureIsNotAnExtraBiologicalNature()
        {
            Assert.That(Catalog.Nature(CombatantNature.Unspecified, CombatBodyKind.Artificial, true),
                Is.SameAs(Catalog.Find("structure_artificial")));
            Assert.That(Catalog.Nature(CombatantNature.Unspecified, CombatBodyKind.Organic, true),
                Is.SameAs(Catalog.Find("identity_unknown")));
        }

        [Test]
        public void PartyViewDoesNotLeakJonahBeforeTheSavedRevelationAndClearsOnNull()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameMenuView.prefab").GetComponent<GameMenuView>();
            var icons = Object.Instantiate(view.partyIdentityIcons);
            var jonah = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/jonah.asset");
            try
            {
                icons.Present(jonah, _ => false);
                Assert.That(icons.NatureIcon.sprite, Is.SameAs(Catalog.Find("identity_unknown")));
                Assert.That(icons.ElementIcon.sprite, Is.SameAs(Catalog.Find("element_water")));
                icons.Present(jonah, flag => flag == jonah.NatureRevealFlag);
                Assert.That(icons.NatureIcon.sprite, Is.SameAs(Catalog.Find("nature_demonic")));
                icons.Present(jonah, _ => false);
                Assert.That(icons.NatureIcon.sprite, Is.SameAs(Catalog.Find("identity_unknown")));
                icons.Present((CharacterDefinition)null, null);
                Assert.That(icons.NatureIcon.gameObject.activeSelf || icons.ElementIcon.gameObject.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(icons.gameObject); }
        }

        [Test]
        public void EnemyIconsRespectAnalysisWithoutChangingBattleStats()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
            var icons = Object.Instantiate(prefab.panels.inspectionView.identityIcons);
            var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/kaelo.asset");
            var actor = CombatantState.CreatePartyMember("party.kaelo", 0, character, 5, character.CalculateStats(5), 25, 30, 100, "");
            try
            {
                icons.Present(actor, false, _ => false);
                Assert.That(icons.NatureIcon.sprite, Is.SameAs(Catalog.Find("nature_human")));
                Assert.That(icons.ElementIcon.sprite, Is.SameAs(Catalog.Find("element_neikos")));
                Assert.That(actor.CurrentHealth, Is.EqualTo(25)); Assert.That(actor.Energy, Is.EqualTo(30));
                var enemyDefinition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/GameData/Combat/Enemies/concord_guard.asset");
                var enemy = CombatantState.CreateEnemy("enemy.guard", "Guard", 0, enemyDefinition, 30, 100);
                icons.Present(enemy, false, _ => false);
                Assert.That(icons.NatureIcon.sprite, Is.SameAs(Catalog.Find("identity_unknown")));
                Assert.That(icons.ElementIcon.sprite, Is.SameAs(Catalog.Find("identity_unknown")));
                icons.Present(enemy, true, _ => false);
                Assert.That(icons.NatureIcon.sprite, Is.SameAs(Catalog.Nature(enemy.Nature, enemy.BodyKind, true)));
                Assert.That(icons.ElementIcon.sprite, Is.SameAs(Catalog.Element(enemy.Element)));
            }
            finally { Object.DestroyImmediate(icons.gameObject); }
        }

        [Test]
        public void BagIconAddsSpaceAndClearsItWhenTheOptionIsReused()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
            var option = Object.Instantiate(view.optionTemplate);
            try
            {
                option.Bind("Bag item", "", true, null, null, Color.white);
                var label = (Text)new SerializedObject(option).FindProperty("titleText").objectReferenceValue;
                float start = label.rectTransform.offsetMin.x;
                option.SetIcon(Catalog.Find("linen_bandage"));
                Assert.That(option.IconImage.gameObject.activeSelf, Is.True);
                Assert.That(label.rectTransform.offsetMin.x, Is.EqualTo(start + 48));
                option.Bind("Attack", "", true, null, null, Color.white);
                Assert.That(option.IconImage.gameObject.activeSelf, Is.False);
                Assert.That(label.rectTransform.offsetMin.x, Is.EqualTo(start));
                Assert.That(option.IconImage.raycastTarget, Is.False);
            }
            finally { Object.DestroyImmediate(option.gameObject); }
        }

        [TestCase("arua", "nature_human", "element_earth")]
        [TestCase("coren", "nature_human_demonic", "element_fire")]
        [TestCase("meris", "nature_human_demonic", "element_water")]
        [TestCase("soria", "nature_human", "element_air")]
        public void ReserveRowShowsOnlyNameAndIdentityWithoutRepeatingTheLevel(string id, string nature, string element)
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
            var option = Object.Instantiate(view.optionTemplate);
            var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
            var actor = CombatantState.CreatePartyMember("reserve." + id, -1, character, 6, character.CalculateStats(6), 50, 30, 100, "");
            try
            {
                option.Bind(actor.DisplayName, "", true, null, null, Color.white);
                option.SetIdentity(actor, _ => false);
                var data = new SerializedObject(option);
                var title = (Text)data.FindProperty("titleText").objectReferenceValue;
                var detail = (Text)data.FindProperty("detailText").objectReferenceValue;
                var identityTitle = (Text)data.FindProperty("identityTitleText").objectReferenceValue;
                Assert.That(title.gameObject.activeSelf || detail.gameObject.activeSelf, Is.False);
                Assert.That(identityTitle.text, Is.EqualTo(actor.DisplayName));
                Assert.That(option.Title, Is.EqualTo(actor.DisplayName));
                Assert.That(option.IdentityIcons.gameObject.activeSelf, Is.True);
                Assert.That(option.IdentityIcons.NatureIcon.sprite, Is.SameAs(Catalog.Find(nature)));
                Assert.That(option.IdentityIcons.ElementIcon.sprite, Is.SameAs(Catalog.Find(element)));
                Assert.That(option.IdentityIcons.NatureIcon.raycastTarget || option.IdentityIcons.ElementIcon.raycastTarget, Is.False);
                Assert.That(option.IconImage.gameObject.activeSelf, Is.False);
                Assert.That(actor.CurrentHealth, Is.EqualTo(50)); Assert.That(actor.Energy, Is.EqualTo(30));
                option.Bind("Attack", "", true, null, null, Color.white);
                Assert.That(option.IdentityIcons.gameObject.activeSelf, Is.False);
                Assert.That(title.gameObject.activeSelf, Is.True);
            }
            finally { Object.DestroyImmediate(option.gameObject); }
        }

        [Test]
        public void ReserveIdentityRespectsJonahRevelationAndCannotLeakIntoBagOptions()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
            var option = Object.Instantiate(view.optionTemplate);
            var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/jonah.asset");
            var actor = CombatantState.CreatePartyMember("reserve.jonah", -1, character, 6, character.CalculateStats(6), 50, 30, 100, "");
            try
            {
                option.Bind(actor.DisplayName, "", true, null, null, Color.white);
                option.SetIdentity(actor, _ => false);
                Assert.That(option.IdentityIcons.NatureIcon.sprite, Is.SameAs(Catalog.Find("identity_unknown")));
                Assert.That(option.IdentityIcons.ElementIcon.sprite, Is.SameAs(Catalog.Find("element_water")));
                option.SetIdentity(actor, flag => flag == character.NatureRevealFlag);
                Assert.That(option.IdentityIcons.NatureIcon.sprite, Is.SameAs(Catalog.Find("nature_demonic")));
                option.SetIcon(Catalog.Find("linen_bandage"));
                Assert.That(option.IdentityIcons.gameObject.activeSelf, Is.False);
                Assert.That(option.IconImage.gameObject.activeSelf, Is.True);
                option.SetIdentity(actor, _ => false);
                Assert.That(option.IconImage.gameObject.activeSelf, Is.False);
                Assert.That(option.IdentityIcons.NatureIcon.sprite, Is.SameAs(Catalog.Find("identity_unknown")));
            }
            finally { Object.DestroyImmediate(option.gameObject); }
        }

        [Test]
        public void ReserveInstallationIsIdempotent()
        {
            string before = File.ReadAllText(CombatCommandHubBuilder.PrefabPath);
            CombatReserveUiBuilder.Build();
            Assert.That(File.ReadAllText(CombatCommandHubBuilder.PrefabPath), Is.EqualTo(before));
        }

        [Test]
        public void ExistingCatalogChoicesArePreserved()
        {
            var local = ScriptableObject.CreateInstance<GameIconCatalog>();
            try
            {
                Assert.That(local.AddIfMissing("element_neutral", Catalog.Find("element_neutral")), Is.True);
                Assert.That(local.AddIfMissing("element_neutral", Catalog.Find("element_water")), Is.False);
                Assert.That(local.Find("element_neutral"), Is.SameAs(Catalog.Find("element_neutral")));
            }
            finally { Object.DestroyImmediate(local); }
        }

        [Test]
        public void InstallationIsIdempotentAndDoesNotRewriteExistingStatusImages()
        {
            string[] paths = Directory.GetFiles(GameIconsBuilder.Folder, "*", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(CombatStatusIconsBuilder.Folder, "*", SearchOption.AllDirectories))
                .Concat(Directory.GetFiles("Assets/GameData/Items", "*", SearchOption.AllDirectories))
                .Concat(new[] { GameIconsBuilder.CatalogPath, CombatCommandHubBuilder.PrefabPath, "Assets/Prefabs/UI/GameMenuView.prefab" }).ToArray();
            var before = paths.ToDictionary(path => path, path => Convert.ToBase64String(File.ReadAllBytes(path)));
            GameIconsBuilder.Build();
            foreach (var pair in before) Assert.That(Convert.ToBase64String(File.ReadAllBytes(pair.Key)), Is.EqualTo(pair.Value), pair.Key);
        }
    }
}
