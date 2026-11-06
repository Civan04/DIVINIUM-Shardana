using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ExpandedCombatRosterTests
    {
        private string root;
        private CharacterCatalog characters;
        private CombatContentCatalog campaign;
        private ExpandedCombatRosterBuilder.Contract contract;
        private readonly Dictionary<string, int[][]> legacyLevels = new Dictionary<string, int[][]>();
        private readonly Dictionary<string, string> expectedLegacyJson = new Dictionary<string, string>();
        private string campaignJson;

        private static readonly string[] MoveIds = {
            "soria.shore_aid", "soria.wave_of_relief", "soria.rescue_grip", "soria.safe_landing",
            "coren.rooted_blow", "coren.herd_shelter", "coren.hold_the_line", "coren.last_bastion",
            "meris.surf_slash", "meris.breaker_impact", "meris.open_wound", "meris.cutting_tide",
            "marbas.modellers_incision", "marbas.living_binding", "marbas.forced_mending", "marbas.armoured_form",
            "vepar.undertow_cut", "vepar.tainted_waters", "vepar.grasping_seabed", "vepar.shipwreck_surge"
        };

        [OneTimeSetUp]
        public void BuildIsolatedFixture()
        {
            root = "Assets/__ExpandedCombatRosterTests_" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(root));
            AssetDatabase.CreateFolder(root, "Characters");
            contract = ExpandedCombatRosterBuilder.ReadContract();
            var legacy = new List<CharacterDefinition>();
            foreach (string id in ExpandedCombatRosterBuilder.LegacyIds)
            {
                var definition = Object.Instantiate(Load<CharacterDefinition>(ExpandedCombatRosterBuilder.DataRoot + "/Characters/" + id + ".asset"));
                definition.name = id;
                // Exercise the first-import path independently of whether the live source has already been built.
                var fields = new SerializedObject(definition);
                fields.FindProperty("useCustomLevelHundredStats").boolValue = false;
                fields.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(definition, root + "/Characters/" + id + ".asset");
                Save(definition);
                legacyLevels.Add(id, Enumerable.Range(1, 30).Select(level => Values(definition.CalculateStats(level))).ToArray());
                var expected = Object.Instantiate(definition);
                expected.name = definition.name;
                expected.ConfigureHighLevelStats(contract.editorRoster.companions.Single(spec => spec.id == id).levelHundred);
                expectedLegacyJson.Add(id, JsonUtility.ToJson(expected));
                Object.DestroyImmediate(expected);
                legacy.Add(definition);
            }
            characters = ScriptableObject.CreateInstance<CharacterCatalog>();
            characters.Configure(legacy);
            AssetDatabase.CreateAsset(characters, root + "/Characters/CharacterCatalog.asset");
            Save(characters);
            campaign = Object.Instantiate(Load<CombatContentCatalog>(ExpandedCombatRosterBuilder.DataRoot + "/Combat/CombatContentCatalog.asset"));
            AssetDatabase.CreateAsset(campaign, root + "/CampaignCatalog.asset");
            Save(campaign);
            campaignJson = JsonUtility.ToJson(campaign);
            ExpandedCombatRosterBuilder.BuildInto(root, characters, campaign);
        }

        [OneTimeTearDown]
        public void DeleteOnlyIsolatedFixture()
        {
            if (!string.IsNullOrEmpty(root) && AssetDatabase.IsValidFolder(root)) AssetDatabase.DeleteAsset(root);
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new MissingReferenceException(path);
        private static T EnumValue<T>(string value) where T : struct => (T)Enum.Parse(typeof(T), value);
        private static int[] Values(CombatStatBlock s) => new[] { s.maxHealth, s.attack, s.defense, s.technique, s.speed, s.accuracy, s.evasion };
        private static void Save(Object asset) { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
        private TechniqueDefinition Move(string id) => Load<TechniqueDefinition>(ExpandedCombatRosterBuilder.TechniquePath(root, id));
        private CombatContentCatalog Preview => Load<CombatContentCatalog>(root + ExpandedCombatRosterBuilder.PreviewFolder + "/CombatContentCatalog.asset");

        private Dictionary<string, byte[]> DiskSnapshot() => Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.Ordinal).ToDictionary(path => path, File.ReadAllBytes);
        private void AssertDiskUnchanged(Dictionary<string, byte[]> expected)
        {
            var actual = DiskSnapshot();
            Assert.That(actual.Keys, Is.EquivalentTo(expected.Keys), "No new assets, duplicates or meta files on rebuild.");
            foreach (string path in expected.Keys) Assert.That(actual[path], Is.EqualTo(expected[path]), path);
        }

        [Test]
        public void ExplicitBuilderHasNoImportOrReloadEntrypoint()
        {
            var type = typeof(ExpandedCombatRosterBuilder);
            Assert.That(type.GetCustomAttributes(typeof(InitializeOnLoadAttribute), false), Is.Empty);
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                Assert.That(method.GetCustomAttributes(typeof(InitializeOnLoadMethodAttribute), false), Is.Empty, method.Name);
        }

        [Test]
        public void RebuildIsByteIdenticalIncludingGuidsAndDoesNotSaveUnrelatedDirtyAssets()
        {
            var unrelated = ScriptableObject.CreateInstance<CharacterCatalog>();
            string path = root + "/Unrelated.asset";
            AssetDatabase.CreateAsset(unrelated, path);
            Save(unrelated);
            try
            {
                byte[] beforeUnrelated = File.ReadAllBytes(path);
                unrelated.Configure(new[] { characters.Find("soria") });
                EditorUtility.SetDirty(unrelated);
                var before = DiskSnapshot();
                ExpandedCombatRosterBuilder.BuildInto(root, characters, campaign);
                ExpandedCombatRosterBuilder.BuildInto(root, characters, campaign);
                AssertDiskUnchanged(before);
                Assert.That(EditorUtility.IsDirty(unrelated), Is.True);
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(beforeUnrelated));
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }

        [TestCase("kaelo")]
        [TestCase("jonah")]
        [TestCase("arua")]
        [TestCase("silar")]
        [TestCase("tiria")]
        public void AllThirtyC1LegacyLevelsAndEveryOtherSerializedFieldSurvive(string id)
        {
            var character = characters.Find(id);
            for (int level = 1; level <= 30; level++)
                Assert.That(Values(character.CalculateStats(level)), Is.EqualTo(legacyLevels[id][level - 1]), id + " level " + level);
            Assert.That(JsonUtility.ToJson(character), Is.EqualTo(expectedLegacyJson[id]), "Only the absent level-100 anchor may be materialized.");
            Assert.That(new SerializedObject(character).FindProperty("useCustomLevelHundredStats").boolValue, Is.True);
        }

        [Test]
        public void PreviouslyAuthoredCustomHundredIsNeverOverwritten()
        {
            var character = characters.Find("kaelo");
            string original = EditorJsonUtility.ToJson(character);
            try
            {
                character.ConfigureHighLevelStats(new CombatStatBlock {
                    maxHealth = 1601, attack = 333, defense = 222, technique = 244, speed = 255, accuracy = 117, evasion = 26
                });
                Save(character);
                string authored = JsonUtility.ToJson(character);
                ExpandedCombatRosterBuilder.BuildInto(root, characters, campaign);
                Assert.That(JsonUtility.ToJson(character), Is.EqualTo(authored));
                Assert.That(character.CalculateStats(100).maxHealth, Is.EqualTo(1601));
            }
            finally { EditorJsonUtility.FromJsonOverwrite(original, character); Save(character); }
        }

        [Test]
        public void FirstImportUsesTheActualLegacyAnchorsNotAHardcodedOrFlatReplacement()
        {
            var character = characters.Find("kaelo");
            string original = EditorJsonUtility.ToJson(character);
            try
            {
                var data = new SerializedObject(character);
                data.FindProperty("useCustomLevelHundredStats").boolValue = false;
                data.FindProperty("levelThirtyStats").FindPropertyRelative("maxHealth").intValue += 17;
                data.ApplyModifiedPropertiesWithoutUndo();
                Save(character);
                var expectedLevels = Enumerable.Range(1, 30).Select(level => Values(character.CalculateStats(level))).ToArray();
                var expectedEndpoint = character.CalculateStats(100);
                expectedEndpoint.defense = Mathf.RoundToInt(character.LevelThirtyStats.defense * 1.4f);
                var endpoint = Values(expectedEndpoint);
                ExpandedCombatRosterBuilder.BuildInto(root, characters, campaign);
                for (int level = 1; level <= 30; level++)
                    Assert.That(Values(character.CalculateStats(level)), Is.EqualTo(expectedLevels[level - 1]));
                Assert.That(Values(character.CalculateStats(100)), Is.EqualTo(endpoint));
                Assert.That(endpoint[0], Is.GreaterThan(character.LevelThirtyStats.maxHealth));
            }
            finally { EditorJsonUtility.FromJsonOverwrite(original, character); Save(character); }
        }

        [TestCase("kaelo", 1060, 248, 74, 184, 198, 110, 18)]
        [TestCase("jonah", 1062, 210, 99, 249, 184, 108, 13)]
        [TestCase("arua", 1394, 200, 148, 122, 85, 103, 4)]
        [TestCase("silar", 991, 97, 101, 271, 124, 106, 9)]
        [TestCase("tiria", 878, 140, 71, 257, 241, 109, 24)]
        [TestCase("soria", 951, 97, 76, 271, 186, 106, 14)]
        [TestCase("coren", 1345, 200, 137, 149, 93, 103, 4)]
        [TestCase("meris", 1060, 248, 70, 134, 190, 110, 18)]
        public void AllEightHaveTheExplicitReviewedHundredEndpoint(string id, int hp, int atk, int def, int tec, int spd, int acc, int eva)
        {
            int[] reviewed = { hp, atk, def, tec, spd, acc, eva };
            Assert.That(Values(contract.editorRoster.companions.Single(c => c.id == id).levelHundred), Is.EqualTo(reviewed), "Contract endpoint drift.");
            var character = characters.Find(id);
            Assert.That(Values(character.CalculateStats(100)), Is.EqualTo(reviewed), "Live legacy-anchor drift requires review, not a replacement anchor in the builder.");
            Assert.That(new SerializedObject(character).FindProperty("useCustomLevelHundredStats").boolValue, Is.True);
            Assert.That(character.CalculateStats(100).maxHealth, Is.GreaterThan(character.LevelThirtyStats.maxHealth));
            Assert.That(Values(character.CalculateStats(100)).Skip(5), Is.EqualTo(Values(character.LevelThirtyStats).Skip(5)));
        }

        [TestCase("soria")]
        [TestCase("coren")]
        [TestCase("meris")]
        public void NewCompanionsMatchIdentityAnchorsAndConservativeUnlocks(string id)
        {
            var character = characters.Find(id);
            var owner = contract.owners.Single(o => o.id == id);
            var stats = contract.editorRoster.companions.Single(c => c.id == id);
            Assert.That(character.Role.ToString(), Is.EqualTo(owner.role));
            Assert.That(character.Nature.ToString(), Is.EqualTo(owner.nature));
            Assert.That(character.BodyKind, Is.EqualTo(CombatBodyKind.Organic));
            Assert.That(character.Element.ToString(), Is.EqualTo(owner.element));
            Assert.That(character.BasicAttackElement, Is.EqualTo(CombatElement.None));
            Assert.That(character.BasicAttackType, Is.EqualTo(DamageType.Physical));
            Assert.That(character.AffinityType, Is.EqualTo(DamageType.Physical));
            Assert.That(character.BaseCriticalChance, Is.EqualTo(.05f));
            Assert.That(character.MinimumJoinLevel, Is.EqualTo(1));
            Assert.That(character.NatureRevealFlag, Is.Null.Or.Empty);
            Assert.That(character.DisplayName.ItalianFallback, Is.EqualTo(owner.nameIt));
            Assert.That(character.Portrait, Is.Not.Null);
            Assert.That(Values(character.LevelOneStats), Is.EqualTo(Values(stats.levelOne)));
            Assert.That(Values(character.LevelThirtyStats), Is.EqualTo(Values(stats.levelThirty)));
            Assert.That(character.Techniques.Select(t => t.TechniqueId), Is.EqualTo(contract.techniques.Where(t => t.ownerId == id).Select(t => t.id)));
            Assert.That(character.Techniques.Select(t => t.UnlockLevel), Is.EqualTo(new[] { 1, 7, 14, 22 }));
            Assert.That(character.Techniques.Select(t => t.EnergyCost), Is.EqualTo(new[] { 25, 40, 60, 100 }));
            Assert.That(character.Techniques.All(t => string.IsNullOrEmpty(t.RequiredProgressFlag)), Is.True);
            var previous = Values(character.CalculateStats(1));
            for (int level = 2; level <= 100; level++)
            {
                var current = Values(character.CalculateStats(level));
                for (int axis = 0; axis < current.Length; axis++) Assert.That(current[axis], Is.GreaterThanOrEqualTo(previous[axis]));
                previous = current;
            }
        }

        [TestCaseSource(nameof(MoveIds))]
        public void EveryMoveMapsTheExactContractIncludingDefaultsAndSelection(string id)
        {
            var raw = contract.techniques.Single(t => t.id == id);
            var actual = Move(id);
            Assert.That(actual.TechniqueId, Is.EqualTo(raw.id));
            Assert.That(actual.DisplayName.ItalianFallback, Is.EqualTo(raw.nameIt));
            Assert.That(actual.DisplayName.EnglishFallback, Is.Not.Null.And.Not.Empty);
            Assert.That(actual.Description.EnglishFallback, Is.Not.Null.And.Not.Empty);
            Assert.That(actual.Description.ItalianFallback, Is.Not.Null.And.Not.Empty);
            Assert.That(actual.Element.ToString(), Is.EqualTo(raw.element));
            Assert.That(actual.Target.ToString(), Is.EqualTo(raw.target));
            Assert.That(actual.EnergyCost, Is.EqualTo(raw.energyCost));
            Assert.That(actual.InitiativePriority, Is.EqualTo(raw.initiativePriority));
            Assert.That(actual.SelectionRule, Is.EqualTo(raw.selectionRule));
            Assert.That(actual.AllowSelfTarget, Is.EqualTo(raw.allowSelfTarget));
            Assert.That(actual.OncePerBattle, Is.EqualTo(raw.oncePerBattle));
            Assert.That(actual.RequiresPreparation, Is.EqualTo(raw.requiresPreparation));
            Assert.That(actual.AllowCritical, Is.EqualTo(raw.allowCritical));
            Assert.That(actual.Hits.Count, Is.EqualTo(raw.hits.Length));
            Assert.That(actual.Effects.Count, Is.EqualTo(raw.effects.Length));
            for (int i = 0; i < raw.hits.Length; i++)
            {
                var expected = raw.hits[i]; var hit = actual.Hits[i];
                Assert.That(hit.ScalingStat, Is.EqualTo(EnumValue<CombatScalingStat>(expected.scalingStat)));
                Assert.That(hit.DamageType, Is.EqualTo(EnumValue<DamageType>(expected.damageType ?? contract.hitDefaults.damageType)));
                Assert.That(hit.Element, Is.EqualTo(EnumValue<CombatElement>(expected.element)));
                Assert.That(hit.Coefficient, Is.EqualTo(expected.coefficient));
                Assert.That(hit.BaseAccuracy, Is.EqualTo(expected.baseAccuracy == 0 ? contract.hitDefaults.baseAccuracy : expected.baseAccuracy));
                Assert.That(hit.Infallible, Is.EqualTo(expected.infallible));
                Assert.That(hit.DefenseIgnorePercent, Is.EqualTo(expected.defenseIgnorePercent));
                Assert.That(hit.ConditionalStatusId, Is.EqualTo(expected.conditionalStatusId ?? contract.hitDefaults.conditionalStatusId));
                Assert.That(hit.ConditionalDamagePercent, Is.EqualTo(expected.conditionalDamagePercent));
                Assert.That(hit.ConditionalDefenseIgnorePercent, Is.EqualTo(expected.conditionalDefenseIgnorePercent));
                Assert.That(hit.ConsumeConditionalStatus, Is.EqualTo(expected.consumeConditionalStatus));
                Assert.That(hit.CriticalWhenConditionalStatus, Is.EqualTo(expected.criticalWhenConditionalStatus));
            }
            for (int i = 0; i < raw.effects.Length; i++)
            {
                var expected = raw.effects[i]; var effect = actual.Effects[i];
                Assert.That(effect.EffectKind.ToString(), Is.EqualTo(expected.kind));
                Assert.That(effect.Recipient.ToString(), Is.EqualTo(expected.recipient ?? contract.effectDefaults.recipient));
                Assert.That(effect.ModifierKind, Is.EqualTo(EnumValue<CombatModifierKind>(expected.modifierKind ?? "AttackPercent")));
                Assert.That(effect.Status, Is.SameAs(string.IsNullOrEmpty(expected.statusId) ? null : campaign.FindStatus(expected.statusId)));
                Assert.That(effect.PrimaryValue, Is.EqualTo(expected.primaryValue));
                Assert.That(effect.SecondaryValue, Is.EqualTo(expected.secondaryValue));
                Assert.That(effect.DurationRounds, Is.EqualTo(expected.durationRounds));
                Assert.That(effect.RequiresSuccessfulHit, Is.EqualTo(expected.requiresSuccessfulHit));
                Assert.That(effect.RequiresConditionalHit, Is.EqualTo(expected.requiresConditionalHit));
                Assert.That(effect.ExcludeActor, Is.EqualTo(expected.excludeActor));
            }
        }

        [Test]
        public void AllTwentyMovesAreReachableOnlyThroughTheCorrectOwnersAndCatalogs()
        {
            Assert.That(characters.IsValid(out string error), Is.True, error);
            Assert.That(characters.Characters.Select(c => c.CharacterId), Is.EqualTo(ExpandedCombatRosterBuilder.LegacyIds.Concat(ExpandedCombatRosterBuilder.NewIds)));
            var partyMoves = ExpandedCombatRosterBuilder.NewIds.SelectMany(id => characters.Find(id).Techniques).ToArray();
            var leaderMoves = Preview.Enemies.SelectMany(e => e.Techniques).ToArray();
            Assert.That(partyMoves.Length, Is.EqualTo(12));
            Assert.That(leaderMoves.Length, Is.EqualTo(8));
            Assert.That(partyMoves.Concat(leaderMoves).Select(t => t.TechniqueId), Is.EquivalentTo(MoveIds));
            Assert.That(partyMoves.Concat(leaderMoves).Distinct().Count(), Is.EqualTo(20));
            Assert.That(JsonUtility.ToJson(campaign), Is.EqualTo(campaignJson));
            Assert.That(Preview.Encounters, Is.Empty);
            Assert.That(Preview.Statuses, Is.EqualTo(campaign.Statuses));
            Assert.That(Preview.IsValid(out error), Is.True, error);
            Assert.That(campaign.Enemies.Intersect(Preview.Enemies), Is.Empty);
            Assert.That(AssetDatabase.FindAssets("t:EncounterDefinition", new[] { root }), Is.Empty);
        }

        [TestCase("marbas", "Marbas", "Philotes")]
        [TestCase("vepar", "Vepar", "Neikos")]
        public void LeaderPreviewsHaveDedicatedAiAndNoCampaignBossAssumptions(string id, string ai, string element)
        {
            var spec = contract.editorRoster.leaderPreviews.Single(p => p.ownerId == id);
            var enemy = Preview.FindEnemy(spec.enemyId);
            Assert.That(enemy, Is.Not.Null);
            Assert.That(enemy.Level, Is.EqualTo(30));
            Assert.That(enemy.Nature, Is.EqualTo(CombatantNature.Demonic));
            Assert.That(enemy.BodyKind, Is.EqualTo(CombatBodyKind.Organic));
            Assert.That(enemy.Element.ToString(), Is.EqualTo(element));
            Assert.That(enemy.BasicAttackElement, Is.EqualTo(CombatElement.None));
            Assert.That(enemy.BasicAttackType, Is.EqualTo(DamageType.Physical));
            Assert.That(enemy.BaseCriticalChance, Is.EqualTo(.03f));
            Assert.That(enemy.AiProfile.ToString(), Is.EqualTo(ai));
            Assert.That(enemy.IsElite, Is.False);
            Assert.That(enemy.StatusResistance, Is.Zero);
            Assert.That(enemy.ExperienceReward, Is.Zero);
            Assert.That(enemy.BronzeReward, Is.Zero);
            Assert.That(enemy.Portrait, Is.Not.Null);
            Assert.That(Values(enemy.Stats), Is.EqualTo(Values(spec.stats)));
            Assert.That(enemy.Techniques.Select(t => t.TechniqueId), Is.EqualTo(contract.techniques.Where(t => t.ownerId == id).Select(t => t.id)));
            Assert.That(enemy.Techniques.All(t => t.UnlockLevel == 1), Is.True);
        }

        [Test]
        public void CriticalChargeConditionalAndCleanseOrderRemainExplicit()
        {
            Assert.That(MoveIds.Select(Move).Where(t => t.OncePerBattle).Select(t => t.TechniqueId), Is.EquivalentTo(new[] {
                "soria.rescue_grip", "coren.last_bastion", "marbas.forced_mending", "vepar.shipwreck_surge"
            }));
            Assert.That(MoveIds.Select(Move).Where(t => t.RequiresPreparation).Select(t => t.TechniqueId), Is.EqualTo(new[] { "vepar.shipwreck_surge" }));
            Assert.That(Move("vepar.shipwreck_surge").AllowCritical, Is.False);
            Assert.That(Move("soria.safe_landing").Effects.Select(e => e.EffectKind), Is.EqualTo(new[] {
                TechniqueEffectKind.RemoveOneCommonStatus, TechniqueEffectKind.Heal
            }));
            Assert.That(Move("coren.rooted_blow").Effects.Single().Recipient, Is.EqualTo(TechniqueEffectRecipient.Actor));
            Assert.That(Move("coren.rooted_blow").Effects.Single().RequiresSuccessfulHit, Is.False);
            var wound = Move("meris.open_wound").Hits.Single();
            Assert.That(wound.ConditionalStatusId, Is.EqualTo("bleeding"));
            Assert.That(wound.ConditionalDamagePercent, Is.EqualTo(.25f));
            Assert.That(wound.ConsumeConditionalStatus, Is.True);
            Assert.That(wound.CriticalWhenConditionalStatus, Is.False);
            Assert.That(Move("soria.rescue_grip").Description.EnglishFallback, Does.Contain("already revived at payment"));
        }

        [Test]
        public void MissingStatusFailsPreflightWithoutPartialWrites()
        {
            var statuses = campaign.Statuses.ToArray();
            try
            {
                campaign.Configure(statuses.Where(s => s.StatusId != "clarity").ToArray(), campaign.Enemies, campaign.Encounters);
                Save(campaign);
                var before = DiskSnapshot();
                Assert.Throws<MissingReferenceException>(() => ExpandedCombatRosterBuilder.BuildInto(root, characters, campaign));
                AssertDiskUnchanged(before);
            }
            finally { campaign.Configure(statuses, campaign.Enemies, campaign.Encounters); Save(campaign); }
        }
    }
}
