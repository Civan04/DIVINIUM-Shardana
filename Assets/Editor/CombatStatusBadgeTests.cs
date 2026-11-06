using System;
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
    public sealed class CombatStatusBadgeTests
    {
        private CombatantCardView card;
        private CombatantState actor;
        private StatusDefinition Status(string id) => AssetDatabase.LoadAssetAtPath<StatusDefinition>("Assets/GameData/Combat/Statuses/" + id + ".asset");
        [SetUp]
        public void Setup()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
            card = Object.Instantiate(view.combatantCardTemplate); card.gameObject.SetActive(true);
            var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/kaelo.asset");
            var stats = definition.CalculateStats(5);
            actor = CombatantState.CreatePartyMember("party.kaelo", 0, definition, 5, stats, stats.maxHealth, 30, 100, "");
            card.Apply(actor, "Lv.", "PS", "EN", "", "", true);
        }
        [TearDown] public void Cleanup() { Object.DestroyImmediate(card.gameObject); }

        [Test]
        public void AllThirtyStatesHaveDistinctTransparentPointFilteredPixelIcons()
        {
            var states = AssetDatabase.FindAssets("t:StatusDefinition", new[] { "Assets/GameData/Combat/Statuses" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<StatusDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            Assert.That(states.Length, Is.EqualTo(30));
            var hashes = new System.Collections.Generic.HashSet<string>();
            foreach (var state in states)
            {
                Assert.That(state.Icon, Is.Not.Null, state.StatusId);
                Assert.That(state.Icon.rect.size, Is.EqualTo(Vector2.one * 32));
                Assert.That(state.Icon.texture.filterMode, Is.EqualTo(FilterMode.Point));
                var pixels = state.Icon.texture.GetPixels32();
                Assert.That(pixels.Any(pixel => pixel.a == 0) && pixels.Any(pixel => pixel.a == 255), Is.True);
                Assert.That(pixels.All(pixel => pixel.a == 0 || pixel.a == 255), Is.True);
                hashes.Add(Convert.ToBase64String(state.Icon.texture.EncodeToPNG()));
            }
            Assert.That(hashes.Count, Is.EqualTo(30), "Every status needs its own symbol, not only a recolor.");
        }

        [Test]
        public void FirstAppliedStateStaysFirstOnRefreshAndAdvancesOnlyWhenRemoved()
        {
            actor.AddStatus(Status("bleeding"), 1, 3, 1, "source"); actor.AddStatus(Status("haste"), 1, 2, 1, "source");
            card.ApplyStatusBadge(actor, false);
            Assert.That(card.DisplayedStatusId, Is.EqualTo("bleeding")); Assert.That(card.AdditionalStatusCount, Is.EqualTo(1));
            Assert.That(card.AdditionalStatusText.text, Is.EqualTo("+1")); Assert.That(card.StatusIcon.sprite, Is.SameAs(Status("bleeding").Icon));
            actor.AddStatus(Status("bleeding"), 1, 5, 2, "source"); card.ApplyStatusBadge(actor, false);
            Assert.That(card.DisplayedStatusId, Is.EqualTo("bleeding"));
            actor.TryConsumeStatus("bleeding", out _); card.ApplyStatusBadge(actor, false);
            Assert.That(card.DisplayedStatusId, Is.EqualTo("haste")); Assert.That(card.AdditionalStatusCount, Is.Zero);
        }

        [Test]
        public void NoStateHasNoVisibleGraphicCounterOrEmptyStatusRow()
        {
            card.ApplyStatusBadge(actor, false);
            Assert.That(card.StatusIcon.gameObject.activeSelf || card.AdditionalStatusText.gameObject.activeSelf, Is.False);
            Assert.That(card.DisplayedStatusId, Is.Null);
        }

        [Test]
        public void ConditionsAndModifiersCountWithoutReplacingTheFirstNamedState()
        {
            actor.AddStatus(Status("focus"), 1, 3, 1, "source"); actor.EnterGuard();
            actor.AddModifier(CombatModifierKind.AttackPercent, .1f, 2, 1, "source");
            card.ApplyStatusBadge(actor, true);
            Assert.That(card.DisplayedStatusId, Is.EqualTo("focus")); Assert.That(card.AdditionalStatusCount, Is.EqualTo(3));
            actor.TryConsumeStatus("focus", out _); card.ApplyStatusBadge(actor, false);
            Assert.That(card.DisplayedStatusId, Is.EqualTo("defending")); Assert.That(card.StatusIcon.sprite, Is.Not.Null);
        }

        [Test]
        public void KnockoutSuppressesTheBadgeAndRetainsTheTextualLabel()
        {
            actor.AddStatus(Status("bleeding"), 1, 3, 1, "source"); actor.ApplyDamage(actor.CurrentHealth + 100);
            card.Apply(actor, "Lv.", "PS", "EN", "K.O.", "", false); card.ApplyStatusBadge(actor, false);
            Assert.That(card.StatusIcon.gameObject.activeSelf, Is.False);
            var text = (UnityEngine.UI.Text)new SerializedObject(card).FindProperty("statusText").objectReferenceValue;
            Assert.That(text.gameObject.activeSelf && text.text == "K.O.", Is.True);
        }

        [Test]
        public void BadgeIsLastInHeaderAndInstallationIsIdempotent()
        {
            Assert.That(card.HasStatusBadgeReferences, Is.True);
            var level = (UnityEngine.UI.Text)new SerializedObject(card).FindProperty("levelText").objectReferenceValue;
            Assert.That(card.StatusIcon.transform.parent.GetSiblingIndex(), Is.GreaterThan(level.transform.GetSiblingIndex()));
            Assert.That(card.StatusIcon.raycastTarget || card.AdditionalStatusText.raycastTarget, Is.False);
            string before = File.ReadAllText(CombatCommandHubBuilder.PrefabPath);
            CombatStatusIconsBuilder.Build();
            Assert.That(File.ReadAllText(CombatCommandHubBuilder.PrefabPath), Is.EqualTo(before));
        }

        [Test]
        public void FullDescriptionIncludesEveryStateNotOnlyTheFirstThree()
        {
            var host = new GameObject("Inactive description test"); host.SetActive(false);
            var controller = host.AddComponent<CombatController>();
            var definition = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            var session = new CombatSession(AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), 8, definition);
            typeof(CombatController).GetField("session", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(controller, session);
            try
            {
                foreach (var state in definition.Statuses) actor.AddStatus(state, 1, 3, 1, "source");
                string text = (string)typeof(CombatController).GetMethod("BuildStatusLabel", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(controller, new object[] { actor, true });
                foreach (var state in definition.Statuses)
                    Assert.That(text, Does.Contain(state.DisplayName.Resolve()).And.Contain(state.Description.Resolve()));
                Assert.That(text, Does.Not.Contain("+27"));
                actor.TryConsumeStatus("unsevered_thread", out _); actor.TryConsumeStatus("burden_anchor", out _);
                actor.ApplyDamage(actor.CurrentHealth + 100);
                text = (string)typeof(CombatController).GetMethod("BuildStatusLabel", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(controller, new object[] { actor, true });
                Assert.That(text, Does.Contain("K.O.").And.Contain(Status("abyssal_mark").Description.Resolve()));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void RepeatedRenderingDoesNotChangeBattleValuesOrStatusOrder()
        {
            actor.AddStatus(Status("bleeding"), 1, 3, 1, "source"); actor.AddStatus(Status("clarity"), 1, 2, 1, "source");
            int hp = actor.CurrentHealth, energy = actor.Energy;
            for (int i = 0; i < 20; i++) card.ApplyStatusBadge(actor, false);
            Assert.That(actor.CurrentHealth, Is.EqualTo(hp)); Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(actor.Statuses.Select(state => state.Definition.StatusId), Is.EqualTo(new[] { "bleeding", "clarity" }));
            Assert.That(actor.Statuses[0].RemainingRounds, Is.EqualTo(3));
        }

        [TestCase(CombatModifierKind.AttackPercent, .2f, "+20%")]
        [TestCase(CombatModifierKind.SpeedPercent, -.15f, "-15%")]
        [TestCase(CombatModifierKind.InitiativeShift, 25, "+25")]
        public void DetailedModifierValuesUsePercentagesOnlyForPercentageEffects(CombatModifierKind kind, float value, string expected)
        {
            var modifier = new CombatModifierState(kind, value, 2, 1, "source");
            var actual = typeof(CombatController).GetMethod("FormatModifierValue", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { modifier });
            Assert.That(actual, Is.EqualTo(expected));
        }
    }
}
