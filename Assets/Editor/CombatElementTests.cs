using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Settings;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatElementTests
    {
        private readonly List<Object> temporary = new List<Object>();
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static CharacterDefinition Character(string id) => Load<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
        private static TalismanDefinition Talisman(string id) => Load<TalismanDefinition>("Assets/GameData/Items/Talismans/" + id + ".asset");
        private T Keep<T>(T value) where T : Object { temporary.Add(value); return value; }
        [TearDown] public void Cleanup() { foreach (var value in temporary) Object.DestroyImmediate(value); temporary.Clear(); }

        public static IEnumerable<TestCaseData> MatrixCases()
        {
            // Independent transcription of the approved PDF, retaining its Philotes-first order.
            CombatElement[] order = { CombatElement.Philotes, CombatElement.Neikos, CombatElement.Fire,
                CombatElement.Water, CombatElement.Earth, CombatElement.Air };
            float[,] cells = { { .5f, .5f, .5f, 2, 2, 1 }, { 2, .5f, .5f, 1, .5f, 2 },
                { 2, 2, .5f, .5f, 1, .5f }, { .5f, 1, 2, .5f, 2, .5f },
                { .5f, 2, 1, .5f, .5f, 2 }, { 1, .5f, 2, 2, .5f, .5f } };
            for (int row = 0; row < 6; row++) for (int col = 0; col < 6; col++)
                yield return new TestCaseData(order[row], order[col], cells[row, col]);
        }
        [TestCaseSource(nameof(MatrixCases))]
        public void EveryApprovedElementCell(CombatElement attack, CombatElement defense, float expected) =>
            Assert.That(CombatSession.CalculateElementMultiplier(attack, defense), Is.EqualTo(expected));

        [Test]
        public void NonElementalAndInvalidValuesAreNeutralAndNeverASeventhElement()
        {
            foreach (CombatElement element in Enum.GetValues(typeof(CombatElement)))
            {
                Assert.That(CombatElements.Multiplier(CombatElement.None, element), Is.EqualTo(1));
                Assert.That(CombatElements.Multiplier(element, CombatElement.None), Is.EqualTo(1));
            }
            Assert.That(CombatElements.Multiplier((CombatElement)200, CombatElement.Fire), Is.EqualTo(1));
            Assert.That(CombatElements.Mask((CombatElement)(-1)), Is.EqualTo(CombatElementMask.None));
            foreach (DamageType attack in Enum.GetValues(typeof(DamageType)))
                foreach (DamageType defense in Enum.GetValues(typeof(DamageType)))
                    Assert.That(CombatSession.CalculateTypeMultiplier(attack, defense), Is.EqualTo(1));
        }

        [TestCase("kaelo", CharacterRole.Attacker, CombatantNature.Human, CombatElement.Neikos)]
        [TestCase("arua", CharacterRole.Tank, CombatantNature.Human, CombatElement.Earth)]
        [TestCase("silar", CharacterRole.Healer, CombatantNature.Human, CombatElement.Philotes)]
        [TestCase("tiria", CharacterRole.Support, CombatantNature.Human, CombatElement.Air)]
        [TestCase("jonah", CharacterRole.Support, CombatantNature.Demonic, CombatElement.Water)]
        public void PartyIdentityIsIndependentFromRoleAndBasicAttack(string id, CharacterRole role, CombatantNature nature, CombatElement element)
        {
            var character = Character(id);
            Assert.That(character.Role, Is.EqualTo(role)); Assert.That(character.Nature, Is.EqualTo(nature));
            Assert.That(character.BodyKind, Is.EqualTo(CombatBodyKind.Organic)); Assert.That(character.Element, Is.EqualTo(element));
            Assert.That(character.BasicAttackElement, Is.EqualTo(CombatElement.None));
        }

        [TestCase("white_fragment", CombatElementMask.Fire | CombatElementMask.Air, .85f)]
        [TestCase("abyss_scale", CombatElementMask.Water | CombatElementMask.Neikos, .85f)]
        [TestCase("bare_stone", CombatElementMask.NonElemental, .88f)]
        public void ApprovedTalismanCoverageIsExactAndIdsRemainUnique(string id, CombatElementMask mask, float multiplier)
        {
            var talisman = Talisman(id); var definition = Character("kaelo"); var stats = definition.CalculateStats(7);
            var actor = CombatantState.CreatePartyMember("probe", 0, definition, 7, stats, stats.maxHealth, 100, 100, id, talisman);
            Assert.That(talisman.ItemId, Is.EqualTo(id)); Assert.That(talisman.MaximumQuantity, Is.EqualTo(1));
            Assert.That(talisman.AffectedElements, Is.EqualTo(mask));
            foreach (CombatElement element in Enum.GetValues(typeof(CombatElement)))
                Assert.That(actor.GetElementResistanceMultiplier(element),
                    Is.EqualTo((mask & CombatElements.Mask(element)) != 0 ? multiplier : 1f).Within(.0001f), element.ToString());
        }

        [TestCase("it")]
        [TestCase("en")]
        public void JonahKnowledgeGateSurvivesSaveAndIsNotGrantedByRecruitmentPactOrAnalysis(string locale)
        {
            var previous = LocalizationSettings.SelectedLocale;
            try
            {
                LocalizationSettings.SelectedLocale = LocalizationEditorSettings.GetLocale(locale);
                var go = Keep(new GameObject("knowledge test")); var progress = go.AddComponent<GameProgressSaveComponent>();
                progress.RestoreSave(JsonUtility.FromJson<GameSaveData>("{\"schemaVersion\":7,\"unlockedFlags\":[\"GF01_PACT_ACTIVE\",\"GF01_JONAH_JOINED\"]}"));
                var definition = Character("jonah"); var stats = definition.CalculateStats(7);
                var actor = CombatantState.CreatePartyMember("jonah", 0, definition, 7, stats, stats.maxHealth, 100, 100, "");
                actor.IsAnalyzed = true;
                string hidden = locale == "it" ? "Non verificata" : "Unverified";
                Assert.That(CombatIdentityText.Character(definition, progress.HasFlag), Does.Contain(hidden));
                Assert.That(CombatIdentityText.Combatant(actor, true, progress.HasFlag), Does.Contain(hidden));
                Assert.That(CombatIdentityText.Character(definition, null), Does.Contain(hidden));
                progress.UnlockFlag(GameProgressFlags.JonahNatureRevealed);
                var save = new GameSaveData(); progress.CaptureSave(save);
                var restored = Keep(new GameObject("restored knowledge")).AddComponent<GameProgressSaveComponent>();
                restored.RestoreSave(JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(save)));
                Assert.That(CombatIdentityText.Character(definition, restored.HasFlag),
                    Does.Contain(locale == "it" ? "Demoniaco" : "Demonic"));
                Assert.That(save.schemaVersion, Is.EqualTo(7));
            }
            finally { LocalizationSettings.SelectedLocale = previous; }
        }

        [Test]
        public void LegacyNatureIdsRemainReadableWithoutInventingBiology()
        {
            Assert.That((int)CombatantNature.Biological, Is.EqualTo(0)); Assert.That((int)CombatantNature.Construct, Is.EqualTo(1));
            Assert.That(CombatElements.ResolveNature(CombatantNature.Biological), Is.EqualTo(CombatantNature.Human));
            Assert.That(CombatElements.ResolveNature(CombatantNature.Construct), Is.EqualTo(CombatantNature.Unspecified));
            Assert.That(CombatElements.LegacyBody(CombatantNature.Construct), Is.EqualTo(CombatBodyKind.Artificial));
            foreach (var nature in new[] { CombatantNature.HumanAngelic, CombatantNature.HumanDemonic, CombatantNature.AngelicDemonic })
                Assert.That(CombatElements.ResolveNature(nature), Is.EqualTo(nature));
        }

        [Test]
        public void AllMigratedTechniquesHaveExplicitHitElementsAndNoLegacyDamageDescriptions()
        {
            var paths = AssetDatabase.FindAssets("t:TechniqueDefinition", new[] { "Assets/GameData/Combat" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var imported = ExpandedCombatRosterBuilder.ReadContract().techniques;
            var veins = VeinsBestiaryContentBuilder.ReadContract().moves;
            Assert.That(paths.Length, Is.EqualTo(34 + imported.Length + veins.Length));
            Assert.That(paths.Select(path => Load<TechniqueDefinition>(path).TechniqueId),
                Is.SupersetOf(veins.Select(move => move.id)));
            foreach (string path in paths)
            {
                var skill = Load<TechniqueDefinition>(path);
                var newMove = imported.FirstOrDefault(move => move.id == skill.TechniqueId);
                var veinsMove = veins.FirstOrDefault(move => move.id == skill.TechniqueId);
                CombatElement expected = newMove != null ? (CombatElement)System.Enum.Parse(typeof(CombatElement), newMove.element) :
                    veinsMove != null ? (CombatElement)System.Enum.Parse(typeof(CombatElement), veinsMove.element) :
                    CombatElementMigration.TechniqueElement(System.IO.Path.GetFileNameWithoutExtension(path));
                Assert.That(skill.Element, Is.EqualTo(expected), path);
                for (int index = 0; index < skill.Hits.Count; index++)
                    Assert.That(skill.Hits[index].Element, Is.EqualTo(skill.TechniqueId == "kaelo.hunt_in_the_dark" && index == 0 ? CombatElement.None : expected), path);
                Assert.That(skill.Description.EnglishFallback, Does.Not.Contain("Demonic").And.Not.Contain("Angelic"), path);
                Assert.That(skill.Description.ItalianFallback, Does.Not.Contain("Demoniaco").And.Not.Contain("Angelico"), path);
            }
        }

        [TestCase(CombatElement.Air, CombatantNature.Human, CombatElement.Fire, .5f)]
        [TestCase(CombatElement.Air, CombatantNature.Human, CombatElement.Water, .5f)]
        [TestCase(CombatElement.Air, CombatantNature.Human, CombatElement.Earth, 2f)]
        [TestCase(CombatElement.Air, CombatantNature.Human, CombatElement.Air, .5f)]
        [TestCase(CombatElement.Air, CombatantNature.Human, CombatElement.Philotes, 1f)]
        [TestCase(CombatElement.Air, CombatantNature.Human, CombatElement.Neikos, 2f)]
        [TestCase(CombatElement.Fire, CombatantNature.HumanDemonic, CombatElement.Fire, .5f)]
        [TestCase(CombatElement.Fire, CombatantNature.HumanDemonic, CombatElement.Water, 2f)]
        [TestCase(CombatElement.Fire, CombatantNature.HumanDemonic, CombatElement.Earth, 1f)]
        [TestCase(CombatElement.Fire, CombatantNature.HumanDemonic, CombatElement.Air, 2f)]
        [TestCase(CombatElement.Fire, CombatantNature.HumanDemonic, CombatElement.Philotes, .5f)]
        [TestCase(CombatElement.Fire, CombatantNature.HumanDemonic, CombatElement.Neikos, .5f)]
        public void ApprovedAirHealerAndFireTankDefensesUseTheExistingMatrix(
            CombatElement defense, CombatantNature nature, CombatElement attack, float multiplier)
        {
            int baseline = Hit(attack, CombatElement.None, CombatantNature.Human);
            Assert.That(Hit(attack, defense, nature), Is.EqualTo(baseline * multiplier).Within(1.5f));
        }

        [TestCase(CombatElement.Fire, .5f)]
        [TestCase(CombatElement.Water, .5f)]
        [TestCase(CombatElement.Earth, 1f)]
        [TestCase(CombatElement.Air, .5f)]
        [TestCase(CombatElement.Philotes, 2f)]
        [TestCase(CombatElement.Neikos, 2f)]
        public void DraftFireStrikeHasNoExtraSameElementBonus(CombatElement defense, float multiplier)
        {
            int baseline = Hit(CombatElement.Fire, CombatElement.None, CombatantNature.Human, actorElement: CombatElement.None);
            int damage = Hit(CombatElement.Fire, defense, CombatantNature.HumanDemonic,
                actorElement: CombatElement.Fire, actorNature: CombatantNature.HumanDemonic);
            Assert.That(damage, Is.EqualTo(baseline * multiplier).Within(1.5f));
        }

        [TestCase(CombatElement.Air, CombatantNature.Human)]
        [TestCase(CombatElement.Fire, CombatantNature.HumanDemonic)]
        public void NewResonancesDoNotElementalizeBasicAttacks(CombatElement actorElement, CombatantNature actorNature)
        {
            int baseline = Hit(CombatElement.None, CombatElement.None, CombatantNature.Human, true);
            Assert.That(Hit(CombatElement.Fire, CombatElement.Water, CombatantNature.HumanDemonic,
                true, actorElement: actorElement, actorNature: actorNature), Is.EqualTo(baseline));
        }

        public static IEnumerable<TestCaseData> SupportElementCases()
        {
            foreach (CombatElement element in Enum.GetValues(typeof(CombatElement)))
            {
                yield return new TestCaseData(TechniqueEffectKind.Heal, CombatElement.Air, element, 274);
                yield return new TestCaseData(TechniqueEffectKind.ApplyBarrier, CombatElement.Fire, element, 138);
            }
        }

        [TestCaseSource(nameof(SupportElementCases))]
        public void SupportEffectsIgnoreElementMatchups(
            TechniqueEffectKind kind, CombatElement actorElement, CombatElement targetElement, int expected)
        {
            Assert.That(ResolveSupportEffect(kind, CombatElement.None, targetElement), Is.EqualTo(expected));
            Assert.That(ResolveSupportEffect(kind, actorElement, targetElement), Is.EqualTo(expected));
        }

        private int ResolveSupportEffect(TechniqueEffectKind kind, CombatElement element, CombatElement targetElement)
        {
            bool healing = kind == TechniqueEffectKind.Heal;
            var effect = new TechniqueEffectProfile();
            effect.Configure(kind, TechniqueEffectRecipient.ActionTargets,
                healing ? .22f : .12f, healing ? .9f : .3f, healing ? 0 : 2);
            var skill = Keep(ScriptableObject.CreateInstance<TechniqueDefinition>());
            skill.Configure("element_fixture.support", "Support", "Supporto", "", "", 1,
                healing ? 25 : 40, 0, TechniqueTarget.SingleAlly, Array.Empty<TechniqueHitProfile>(), new[] { effect });
            skill.ConfigureElement(element);
            var actorDefinition = SupportFixture("actor", element,
                healing ? CombatantNature.Human : CombatantNature.HumanDemonic, new[] { skill });
            var targetDefinition = SupportFixture("target", targetElement, CombatantNature.HumanDemonic,
                Array.Empty<TechniqueDefinition>());
            var actor = CombatantState.CreatePartyMember("support.actor", 0, actorDefinition, 1,
                actorDefinition.CalculateStats(1), 1000, 100, 100, "");
            var target = CombatantState.CreatePartyMember("support.target", 1, targetDefinition, 1,
                targetDefinition.CalculateStats(1), 1, 100, 100, "");
            var content = Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            var enemy = CombatantState.CreateEnemy("support.enemy", "Probe", 0, content.FindEnemy("training_sentinel"), 100, 100);
            var session = new CombatSession(Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), 1403, content);
            session.Start(content.FindEncounter("prototype_combat_trial"), new[] { actor, target }, new[] { enemy });
            var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Technique,
                new[] { target.RuntimeId }, technique: skill);
            Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
            Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(target.RuntimeId, CombatCommandType.Defend), out error), Is.True, error);
            Assert.That(session.PrepareRound(), Is.True);
            session.BeginResolution();
            var result = session.ResolveAction(action);
            Assert.That(result.Events.Count(value => value.Kind == (healing ? CombatEventKind.Healing : CombatEventKind.Barrier)), Is.EqualTo(1));
            Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(actor.Energy, Is.EqualTo(100 - skill.EnergyCost));
            return healing ? target.CurrentHealth - 1 : target.BarrierHealth;
        }

        private CharacterDefinition SupportFixture(string id, CombatElement element, CombatantNature nature,
            IReadOnlyList<TechniqueDefinition> techniques)
        {
            var stats = new CombatStatBlock { maxHealth = 1000, attack = 50, defense = 40,
                technique = 60, speed = 40, accuracy = 100, evasion = 0 };
            var definition = Keep(ScriptableObject.CreateInstance<CharacterDefinition>());
            definition.Configure("element_fixture." + id, "Probe", "Prova", "Healer", "Healer", "", "",
                CharacterRole.Healer, nature, DamageType.Physical, 0f, 1, stats, stats, techniques);
            definition.ConfigureIdentity(nature, CombatBodyKind.Organic, element);
            return definition;
        }

        private int Hit(CombatElement attack, CombatElement defense, CombatantNature nature,
            bool basic = false, string talisman = "", DamageType legacy = DamageType.Neutral,
            CombatElement actorElement = CombatElement.Neikos, CombatantNature actorNature = CombatantNature.Human)
        {
            var definition = Keep(Object.Instantiate(Character("kaelo")));
            definition.ConfigureIdentity(actorNature, CombatBodyKind.Organic, actorElement);
            var stats = definition.CalculateStats(30);
            var actor = CombatantState.CreatePartyMember("actor", 0, definition, 30, stats, stats.maxHealth, 100, 100, "");
            var targetDef = Keep(Object.Instantiate(Character("arua")));
            targetDef.ConfigureIdentity(nature, CombatBodyKind.Organic, defense);
            var targetStats = targetDef.CalculateStats(30); targetStats.maxHealth = 100000;
            var target = CombatantState.CreatePartyMember("target", 1, targetDef, 30, targetStats, 100000, 100, 100,
                talisman, string.IsNullOrEmpty(talisman) ? null : Talisman(talisman));
            var skill = new TechniqueHitProfile(); skill.ConfigureElement(attack);
            var result = new CombatActionResolution();
            var session = new CombatSession(Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), 7421);
            typeof(CombatSession).GetMethod("ResolveHit", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(session,
                new object[] { actor, target, CombatScalingStat.Attack, legacy, 1f, 100, true, result, basic ? null : skill, false, false });
            var hit = result.Events.Single(value => value.Kind == CombatEventKind.Damage);
            Assert.That(hit.Element, Is.EqualTo(basic ? CombatElement.None : attack));
            return hit.Amount;
        }

        [TestCaseSource(nameof(MatrixCases))]
        public void RealDamageAppliesOnlyOneElementMatrixAndNoNatureBonus(CombatElement attack, CombatElement defense, float multiplier)
        {
            int baseline = Hit(attack, CombatElement.None, CombatantNature.Human);
            int damage = Hit(attack, defense, CombatantNature.Demonic, legacy: DamageType.Angelic);
            Assert.That(damage, Is.EqualTo(baseline * multiplier).Within(1.5f));
        }

        [Test]
        public void BasicAttackStaysNonElementalAndTalismanMultipliesOnce()
        {
            int normal = Hit(CombatElement.None, CombatElement.Earth, CombatantNature.Human, true);
            Assert.That(Hit(CombatElement.Fire, CombatElement.Air, CombatantNature.Demonic, true, legacy: DamageType.Angelic), Is.EqualTo(normal));
            int elemental = Hit(CombatElement.Air, CombatElement.Water, CombatantNature.Human);
            Assert.That(Hit(CombatElement.Air, CombatElement.Water, CombatantNature.Human, talisman: "white_fragment"), Is.EqualTo(elemental * .85f).Within(1.5f));
            Assert.That(Hit(CombatElement.None, CombatElement.Earth, CombatantNature.Human, true, "bare_stone"), Is.EqualTo(normal * .88f).Within(1.5f));
        }
    }
}
