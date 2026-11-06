using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Explicitly invoked only. No load hooks, scene changes, asset writes, or personal saves.
    public static class CombatBalanceValidation
    {
        public const string VerificationCompany = "Divinium Save Verification";
        public const string VerificationProduct = "Isolated C1 Save Tests";
        public const string ReportRelativePath = "Library/CombatBalanceValidation/report.json";
        internal const string DataRoot = "Assets/GameData/";
        internal static readonly string[] ExpectedProfiles =
            { "kaelo", "jonah", "arua", "silar", "tiria", "soria", "coren", "meris" };
        internal static readonly int[] SampleLevels = { 1, 7, 14, 22, 30, 50, 75, 100 };
        internal static readonly int[] SampleSeeds = { 17, 7421, 104729 };
        internal const float RecoveryHealthFraction = .35f;

        [Serializable]
        public sealed class Options
        {
            public int[] levels = (int[])SampleLevels.Clone();
            public int[] seeds = (int[])SampleSeeds.Clone();
            public int maximumRounds = 200;
            public int noHealthEventRounds = 32;
            public int calibrationSamples = 64;
        }

        [Serializable]
        public sealed class Issue
        {
            public string severity;
            public string code;
            public string context;
            public string message;
        }

        [Serializable]
        public sealed class Report
        {
            public int schemaVersion = 2;
            public string engine = "CombatSession";
            public string unityVersion = Application.unityVersion;
            public string scope = "Sampled mechanics and comparable-stat fixtures, not campaign certification or a mandatory level-100 target.";
            public string[] assumptions =
            {
                "All eight authored profiles and four roles; no equipment bonuses; full health and native starting energy in battles.",
                "Sample levels include pre-join stress cases; every story technique gate is explicitly enabled, not claimed reachable in the campaign.",
                "Enemy fixtures clone training_sentinel or pressure_regulator, retaining identity, AI and authored techniques; each stat equals the roster mean at the sampled level.",
                "Rotating contiguous formations cover all profiles in 1v1/2v2/4v4, not every possible formation or authored encounter.",
                "AttackOnly and RoleAware are deterministic sampling policies, not optimal play; RoleAware has finite stock (two bandages, one salts, one energy fragment).",
                "RoleAware v2 uses the existing 35% recovery threshold for healing and regen, and does not refresh equal-or-weaker active utility just for duration. Urgent healing remains useful while regen is active.",
                "High-level healer/regulator policyComparisons retain complete native RoleAwareLegacy v1 replays, including censored results; a revised-policy pass does not dismiss sustain sensitivity.",
                "Directed probes resolve a committed subject action without pretending to be full battles; their fixture setup is recorded separately.",
                "Damage/healing count actual runtime event amounts. Energy gross gain uses native events; spending reconciles events against state deltas.",
                "TTK uses rounds and resolution slots, never animation or real-time seconds; -1 means no knockout, not zero TTK.",
                "Round/no-health-event caps are censored failures requiring review, not victories or proof of mathematical infinite combat.",
                "Broad regression bounds and class comparisons are explicit diagnostics; passing does not establish perfect balance at unsampled levels."
            };
            public Options options;
            public bool passed;
            public int profileCount;
            public int techniqueCount;
            public List<string> contentHashes = new List<string>();
            public List<Issue> issues = new List<Issue>();
            public List<ProgressionMetric> progression = new List<ProgressionMetric>();
            public List<ProfileMetric> profiles = new List<ProfileMetric>();
            public List<BattleMetric> battles = new List<BattleMetric>();
            public List<ProbeMetric> techniques = new List<ProbeMetric>();
            public List<ProbeMetric> consumables = new List<ProbeMetric>();
            public List<ClassComparison> comparisons = new List<ClassComparison>();
            public List<PolicyComparison> policyComparisons = new List<PolicyComparison>();

            public void Add(string severity, string code, string context, string message)
            {
                issues.Add(new Issue { severity = severity, code = code, context = context, message = message });
            }
        }

        [Serializable]
        public sealed class ProgressionMetric
        {
            public int level;
            public long cumulativeExperience;
            public int experienceToNextLevel;
            public int actualAwardReachedLevel;
            public int actualAwardRemainder;
            public bool legacyCumulativeMatches;
        }

        [Serializable]
        public sealed class ProfileMetric
        {
            public string characterId;
            public string role;
            public int level;
            public int minimumJoinLevel;
            public CombatStatBlock stats;
            public int basicHitChance;
            public int samples;
            public int landed;
            public int missed;
            public float damagePerAttack;
            public float damagePerLandedAttack;
            public float incomingDamagePerLandedAttack;
            public float estimatedLandedHitsToDefeat;
            public int nativeHeal;
            public int healEnergyDelta;
            public bool secondHealAccepted;
        }

        [Serializable]
        public sealed class ActorMetric
        {
            public string runtimeId;
            public string definitionId;
            public string side;
            public string role;
            public CombatStatBlock stats;
            public int initialHealth;
            public int finalHealth;
            public int initialEnergy;
            public int finalEnergy;
            public int resolvedActions;
            public int damage;
            public int healing;
            public int energyGained;
            public int energySpent;
            public int firstKnockoutRound = -1;
            public int firstKnockoutResolution = -1;
        }

        [Serializable]
        public sealed class BattleMetric
        {
            public string key;
            public int level;
            public int seed;
            public int size;
            public string fixture;
            public string policy;
            public int policyRevision;
            public string outcome;
            public string stopReason;
            public bool completed;
            public int rounds;
            public int resolutionSlots;
            public int firstKnockoutRound = -1;
            public int firstKnockoutResolution = -1;
            public int failedActions;
            public int damage;
            public int healing;
            public int statusApplications;
            public int statusRemovals;
            public int barrierAbsorbed;
            public int itemsConsumed;
            public int resourceViolations;
            public string digest;
            public List<string> techniqueIds = new List<string>();
            public List<string> failureDetails = new List<string>();
            public List<ActorMetric> actors = new List<ActorMetric>();
        }

        [Serializable]
        public sealed class ProbeMetric
        {
            public string id;
            public string owner;
            public int level;
            public int seed;
            public int cost;
            public int startEnergy;
            public int energyAfter;
            public int energySpent;
            public int chargeRoundsFromNativeStart;
            public bool available;
            public bool lockedBelowUnlock;
            public bool gateRejected;
            public bool insufficientEnergyRejected;
            public bool queued;
            public bool executed;
            public bool repeatRejected;
            public bool stockConsumed;
            public bool stockDepletedRejected;
            public bool oncePerBattle;
            public int damage;
            public int healing;
            public int energyRestored;
            public int revivals;
            public int utilityEvents;
            public int barriers;
            public string rejection;
            public string context;
            public List<string> events = new List<string>();
        }

        [Serializable]
        public sealed class ClassComparison
        {
            public int level;
            public float attackerToHealerDamage;
            public float healerToNonHealerHealing;
            public float tankToAttackerDurability;
            public float supportToAttackerSpeed;
        }

        [Serializable]
        public sealed class PolicyComparison
        {
            public BattleMetric legacy;
            public BattleMetric revised;
        }

        public static bool IsIsolatedProfile(bool batchMode, string company, string product)
        {
            return batchMode && company == VerificationCompany && product == VerificationProduct;
        }

        public static void RunFromCommandLine()
        {
            if (!IsIsolatedProfile(Application.isBatchMode, Application.companyName, Application.productName))
            {
                Debug.LogError("Combat balance validation refused: use the isolated verification company/product in batch mode.");
                EditorApplication.Exit(1);
                return;
            }

            var report = new Report();
            try
            {
                report = BuildReport();
            }
            catch (Exception exception)
            {
                report.Add("error", "runner_exception", "BuildReport", exception.ToString());
            }
            report.passed = report.issues.All(issue => issue.severity != "error");
            try
            {
                string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportRelativePath));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonUtility.ToJson(report, true));
                Debug.Log("Combat balance report: " + path + "; battles=" + report.battles.Count +
                    "; errors=" + report.issues.Count(issue => issue.severity == "error"));
            }
            catch (Exception exception)
            {
                report.passed = false;
                Debug.LogError("Could not write balance report: " + exception);
            }
            EditorApplication.Exit(report.passed ? 0 : 1);
        }

        public static Report BuildReport(Options options = null)
        {
            options = options ?? new Options();
            ValidateOptions(options);
            var report = new Report { options = options };
            using (var data = new Content())
            {
                data.Validate(report);
                AddProgression(data, report);
                if (data.Characters.Length == 0) return Finish(report);
                foreach (int level in options.levels)
                {
                    foreach (var character in data.Characters)
                    {
                        report.profiles.Add(Calibrate(data, character, level, options.calibrationSamples));
                        foreach (var technique in character.Techniques.Where(value => value != null && value.UnlockLevel <= level))
                            foreach (int seed in options.seeds)
                                report.techniques.Add(ProbeTechnique(data, character, technique, level, seed));
                    }
                    foreach (var item in data.Items.Items.OfType<ConsumableItemDefinition>().OrderBy(value => value.ItemId, StringComparer.Ordinal))
                        report.consumables.Add(ProbeConsumable(data, item, level));
                    foreach (int size in new[] { 1, 2, 4 })
                        for (int rotation = 0; rotation < data.Characters.Length; rotation++)
                            foreach (string fixture in new[] { "training_sentinel", "pressure_regulator" })
                                foreach (bool tactical in new[] { false, true })
                                    foreach (int seed in options.seeds)
                                    {
                                        var formation = Enumerable.Range(0, size).Select(slot =>
                                            data.Characters[(rotation + slot) % data.Characters.Length]).ToArray();
                                        report.battles.Add(Simulate(data, formation, level, seed, fixture, tactical, options));
                                    }
                }
                foreach (var revised in report.battles.Where(value => value.level >= 50 && value.size == 1 &&
                    value.fixture == "pressure_regulator" && value.policy == "RoleAware" && value.actors[0].role == "Healer"))
                {
                    var character = data.Roster.Find(revised.actors[0].definitionId);
                    report.policyComparisons.Add(new PolicyComparison { revised = revised,
                        legacy = Simulate(data, new[] { character }, revised.level, revised.seed, revised.fixture, true, options, true) });
                }
                Assess(report);
            }
            return Finish(report);
        }

        private static Report Finish(Report report)
        {
            report.passed = report.issues.All(issue => issue.severity != "error");
            return report;
        }

        private static void ValidateOptions(Options options)
        {
            if (options.levels == null || options.levels.Length == 0 || options.levels.Any(level => level < 1 || level > 100) ||
                options.levels.Distinct().Count() != options.levels.Length || options.seeds == null || options.seeds.Length == 0 ||
                options.seeds.Distinct().Count() != options.seeds.Length || options.maximumRounds < 1 ||
                options.noHealthEventRounds < 1 || options.calibrationSamples < 1)
                throw new ArgumentException("Invalid deterministic validation options.");
        }

        internal sealed class Content : IDisposable
        {
            internal readonly CombatBalanceProfile Balance = Load<CombatBalanceProfile>(DataRoot + "Combat/CombatBalance_Normal.asset");
            internal readonly CombatContentCatalog Catalog = Load<CombatContentCatalog>(DataRoot + "Combat/CombatContentCatalog.asset");
            internal readonly CharacterCatalog Roster = Load<CharacterCatalog>(DataRoot + "Characters/CharacterCatalog.asset");
            internal readonly ItemCatalog Items = Load<ItemCatalog>(DataRoot + "Items/ItemCatalog.asset");
            internal readonly CharacterDefinition[] Characters;
            private readonly List<Object> owned = new List<Object>();

            internal Content()
            {
                Characters = ExpectedProfiles.Select(id => Roster.Find(id)).Where(value => value != null).ToArray();
            }

            internal T Own<T>(T value) where T : Object { owned.Add(value); return value; }

            internal void Validate(Report report)
            {
                report.profileCount = Characters.Length;
                report.techniqueCount = Characters.SelectMany(value => value.Techniques).Where(value => value != null)
                    .Select(value => value.TechniqueId).Distinct(StringComparer.Ordinal).Count();
                foreach (string id in ExpectedProfiles)
                    if (Roster.Find(id) == null)
                        report.Add("error", "missing_profile", id, "Run ExpandedCombatRosterBuilder in the verification clone before validation. No substitute profile was fabricated.");
                if (!Roster.IsValid(out string rosterError)) report.Add("error", "roster_invalid", "catalog", rosterError);
                if (!Catalog.IsValid(out string catalogError)) report.Add("error", "combat_content_invalid", "catalog", catalogError);
                if (!Items.IsValid(out string itemError)) report.Add("error", "items_invalid", "catalog", itemError);
                if (report.techniqueCount != 32)
                    report.Add("error", "party_technique_count", "catalog", "Expected existing 20 plus new 12; found " + report.techniqueCount + ".");
                if (Characters.Select(value => value.Role).Distinct().Count() != 4)
                    report.Add("error", "role_coverage", "catalog", "All four roles are required.");
                foreach (var character in Characters)
                {
                    if (character.Techniques.Count != 4 || character.Techniques.Any(value => value == null))
                        report.Add("error", "profile_techniques", character.CharacterId, "Expected four non-null authored techniques.");
                    for (int level = 1; level <= 30; level++)
                    {
                        int[] start = StatValues(character.LevelOneStats), end = StatValues(character.LevelThirtyStats);
                        int[] expected = start.Select((value, axis) => Mathf.RoundToInt(Mathf.Lerp(value, end[axis], (level - 1) / 29f))).ToArray();
                        if (!StatValues(character.CalculateStats(level)).SequenceEqual(expected))
                            report.Add("error", "legacy_stats_changed", character.CharacterId + "/" + level, "Legacy level-1..30 interpolation no longer matches authored anchors.");
                    }
                    var anchor = character.CalculateStats(30);
                    for (int level = 31; level <= 100; level++)
                    {
                        var current = character.CalculateStats(level);
                        if (current.accuracy != anchor.accuracy || current.evasion != anchor.evasion)
                        {
                            report.Add("error", "probability_extrapolation", character.CharacterId + "/" + level, "Accuracy/evasion extrapolate beyond the legacy anchor; review explicitly instead of assuming 100% hits.");
                            break;
                        }
                    }
                }
                var assets = new List<Object> { Balance, Catalog, Roster, Items };
                assets.AddRange(Characters);
                assets.AddRange(Characters.SelectMany(value => value.Techniques).Where(value => value != null));
                assets.AddRange(Catalog.Statuses);
                assets.AddRange(Catalog.Enemies);
                assets.AddRange(Items.Items);
                foreach (string path in assets.Where(value => value != null).Select(AssetDatabase.GetAssetPath).Distinct().OrderBy(value => value, StringComparer.Ordinal))
                    report.contentHashes.Add(path + ":" + AssetDatabase.GetAssetDependencyHash(path));
                if (Balance.MaximumLevel != 100 || Balance.HitChanceRange.y >= 100)
                    report.Add("error", "canon_bounds", "balance", "Expected optional cap 100 and non-infallible accuracy strictly below 100%.");
            }

            public void Dispose()
            {
                for (int index = owned.Count - 1; index >= 0; index--) if (owned[index] != null) Object.DestroyImmediate(owned[index]);
                owned.Clear();
            }
        }

        internal sealed class Fixture : IDisposable
        {
            internal readonly CombatSession Session;
            internal readonly CombatantState[] Party;
            internal readonly CombatantState[] Enemies;
            internal readonly Dictionary<string, int> Stock = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly List<Object> owned = new List<Object>();

            internal Fixture(Content data, IReadOnlyList<CharacterDefinition> formation, int level, int seed,
                string templateId = "training_sentinel", int? startingEnergy = null, Func<TechniqueDefinition, bool> gates = null)
            {
                try
                {
                    int energy = startingEnergy ?? data.Balance.BattleStartEnergy;
                    Party = formation.Select((definition, slot) => Member(data, definition, level, slot, energy)).ToArray();
                    var template = data.Catalog.FindEnemy(templateId);
                    if (template == null) throw new InvalidOperationException("Missing enemy fixture template: " + templateId);
                    var definitionCopy = Object.Instantiate(template);
                    owned.Add(definitionCopy);
                    definitionCopy.Configure(template.EnemyId, "Balance fixture", "Balance fixture", "Fixture", "Fixture", "", "", level,
                        template.Nature, template.AffinityType, template.BasicAttackType, template.BaseCriticalChance,
                        ComparableStats(data.Characters, level), template.AiProfile, template.Techniques,
                        template.ExperienceReward, template.BronzeReward, template.IsElite, template.StatusResistance);
                    Enemies = Enumerable.Range(0, formation.Count).Select(slot => CombatantState.CreateEnemy(
                        "enemy." + slot, "Balance fixture", slot, definitionCopy, energy, data.Balance.MaximumEnergy)).ToArray();
                    var entry = new EncounterEnemyEntry(); entry.Configure(definitionCopy, formation.Count);
                    var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
                    owned.Add(encounter);
                    encounter.Configure("validation.fixture", "Balance fixture", "Balance fixture", "", "", "", "",
                        new[] { entry }, false, 0, null, seed);
                    Session = new CombatSession(data.Balance, seed, data.Catalog, gates ?? (_ => true),
                        item => Stock.TryGetValue(item.ItemId, out int quantity) && quantity > 0);
                    Session.Start(encounter, Party, Enemies);
                }
                catch { Dispose(); throw; }
            }

            internal void Prepare(CombatActionSelection subject)
            {
                foreach (var member in Party.Where(value => !value.IsDefeated))
                {
                    var action = member.RuntimeId == subject.ActorRuntimeId ? subject :
                        new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend);
                    if (!Session.TryQueuePlayerAction(action, out string error)) throw new InvalidOperationException(error);
                }
                if (!Session.PrepareRound()) throw new InvalidOperationException("prepare_round_failed");
                Session.BeginResolution();
            }

            internal CombatActionResolution Directed(CombatActionSelection action)
            {
                Prepare(action);
                return Session.ResolveAction(action);
            }

            public void Dispose()
            {
                for (int index = owned.Count - 1; index >= 0; index--) if (owned[index] != null) Object.DestroyImmediate(owned[index]);
                owned.Clear();
            }
        }

        internal static T Load<T>(string path) where T : Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (value == null) throw new InvalidOperationException("Missing validation input " + path);
            return value;
        }

        internal static CombatantState Member(Content data, CharacterDefinition definition, int level, int slot, int energy)
        {
            var stats = definition.CalculateStats(level);
            return CombatantState.CreatePartyMember("party." + slot, slot, definition, level, stats, stats.maxHealth,
                energy, data.Balance.MaximumEnergy, "");
        }

        internal static CombatStatBlock ComparableStats(IReadOnlyList<CharacterDefinition> characters, int level)
        {
            var values = characters.Select(character => StatValues(character.CalculateStats(level))).ToArray();
            if (values.Length == 0) throw new InvalidOperationException("No authored comparable-stat profiles.");
            int Mean(int axis) => Mathf.RoundToInt((float)values.Average(value => value[axis]));
            return new CombatStatBlock { maxHealth = Mean(0), attack = Mean(1), defense = Mean(2), technique = Mean(3),
                speed = Mean(4), accuracy = Mean(5), evasion = Mean(6) };
        }

        private static int[] StatValues(CombatStatBlock stats) => new[]
            { stats.maxHealth, stats.attack, stats.defense, stats.technique, stats.speed, stats.accuracy, stats.evasion };

        private static void AddProgression(Content data, Report report)
        {
            long cumulative = 0, legacy = 0;
            var fixture = data.Own(new GameObject("Balance EXP probe") { hideFlags = HideFlags.HideAndDontSave });
            var roster = fixture.AddComponent<PartyRosterComponent>();
            roster.Configure(data.Roster, data.Items, data.Balance, new[] { "kaelo" });
            roster.ConfigureCombatContentCatalog(data.Catalog);
            for (int level = 1; level <= 100; level++)
            {
                if (level > 1)
                {
                    int cost = data.Balance.ExperienceToNextLevel(level - 1);
                    cumulative += cost;
                    if (cost <= 0) report.Add("error", "nonpositive_exp", level.ToString(), "Level progression became unreachable.");
                    if (level <= 30) legacy += Mathf.RoundToInt(45f + 18f * (level - 1) + 2.5f * (level - 1) * (level - 1));
                }
                if (level <= 30 && cumulative != legacy)
                    report.Add("error", "legacy_exp_changed", level.ToString(), "Cumulative EXP differs from the old level-1..30 curve.");
                if (!report.options.levels.Contains(level)) continue;
                roster.RestoreSave(new GameSaveData { party = new PartySaveData
                {
                    members = new List<PartyMemberSaveData> { new PartyMemberSaveData { characterId = "kaelo", level = 1,
                        currentHealth = 17, isAvailable = true, activeSlotIndex = 0 } },
                    activeCharacterIds = new List<string> { "kaelo" }
                } });
                if (cumulative > 0 && cumulative < int.MaxValue) roster.AddExperience("kaelo", (int)cumulative);
                var member = roster.FindMember("kaelo");
                report.progression.Add(new ProgressionMetric { level = level, cumulativeExperience = cumulative,
                    experienceToNextLevel = data.Balance.ExperienceToNextLevel(level), actualAwardReachedLevel = member.level,
                    actualAwardRemainder = member.experience, legacyCumulativeMatches = level > 30 || cumulative == legacy });
                if (cumulative >= int.MaxValue || member.level != level || member.experience != 0 || member.currentHealth != 17)
                    report.Add("error", "exp_award_milestone", level.ToString(), "Actual AddExperience did not reach the exact finite milestone without healing.");
            }
        }

        internal static ProfileMetric Calibrate(Content data, CharacterDefinition character, int level, int samples)
        {
            var result = new ProfileMetric { characterId = character.CharacterId, role = character.Role.ToString(), level = level,
                minimumJoinLevel = character.MinimumJoinLevel, stats = character.CalculateStats(level), samples = samples };
            int damage = 0, incoming = 0, incomingHits = 0;
            for (int index = 0; index < samples; index++)
                using (var fixture = new Fixture(data, new[] { character }, level, unchecked(1701 + 7919 * index)))
                {
                    var actor = fixture.Party[0]; var target = fixture.Enemies[0];
                    result.basicHitChance = data.Balance.CalculateHitChance(100, actor.BaseStats.accuracy, target.BaseStats.evasion, 0);
                    var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Attack, new[] { target.RuntimeId });
                    var resolution = fixture.Directed(action);
                    int dealt = resolution.Events.Where(value => value.Kind == CombatEventKind.Damage).Sum(value => value.Amount);
                    damage += dealt;
                    if (resolution.Events.Any(value => value.Kind == CombatEventKind.Miss)) result.missed++;
                    if (dealt > 0) result.landed++;
                    var enemyResult = fixture.Session.ResolveAction(fixture.Session.EnemyActions[0]);
                    int received = enemyResult.Events.Where(value => value.Kind == CombatEventKind.Damage && value.TargetRuntimeId == actor.RuntimeId).Sum(value => value.Amount);
                    incoming += received;
                    if (received > 0) incomingHits++;
                }
            result.damagePerAttack = damage / (float)samples;
            result.damagePerLandedAttack = damage / (float)Math.Max(1, result.landed);
            result.incomingDamagePerLandedAttack = incoming / (float)Math.Max(1, incomingHits);
            result.estimatedLandedHitsToDefeat = result.stats.maxHealth / Math.Max(1f, result.incomingDamagePerLandedAttack);
            var ally = data.Roster.Find("kaelo") ?? character;
            using (var fixture = new Fixture(data, new[] { character, ally }, level, 1701))
            {
                var actor = fixture.Party[0]; var target = fixture.Party[1];
                target.ApplyDamage(target.MaximumHealth - 1);
                int before = actor.Energy;
                var resolution = fixture.Directed(new CombatActionSelection(actor.RuntimeId, CombatCommandType.Heal, new[] { target.RuntimeId }));
                result.nativeHeal = resolution.Events.Where(value => value.Kind == CombatEventKind.Healing).Sum(value => value.Amount);
                result.healEnergyDelta = actor.Energy - before;
                fixture.Session.FinishRound();
                target.ApplyNonLethalPeriodicDamage(target.MaximumHealth);
                result.secondHealAccepted = fixture.Session.TryQueuePlayerAction(new CombatActionSelection(actor.RuntimeId,
                    CombatCommandType.Heal, new[] { target.RuntimeId }), out _);
            }
            return result;
        }

        internal static BattleMetric Simulate(Content data, CharacterDefinition[] formation, int level, int seed,
            string template, bool tactical, Options options, bool legacyUtilityPolicy = false)
        {
            var metric = new BattleMetric { level = level, seed = seed, size = formation.Length, fixture = template,
                policy = tactical ? legacyUtilityPolicy ? "RoleAwareLegacy" : "RoleAware" : "AttackOnly",
                policyRevision = tactical ? legacyUtilityPolicy ? 1 : 2 : 0 };
            metric.key = level + "/" + string.Join("+", formation.Select(value => value.CharacterId)) + "/" + template + "/" + metric.policy + "/" + seed;
            using (var fixture = new Fixture(data, formation, level, seed, template))
            {
                fixture.Stock["linen_bandage"] = 2;
                fixture.Stock["waking_salts"] = 1;
                fixture.Stock["resonant_fragment"] = 1;
                var session = fixture.Session;
                var states = fixture.Party.Concat(fixture.Enemies).ToArray();
                foreach (var state in states)
                    metric.actors.Add(new ActorMetric { runtimeId = state.RuntimeId, definitionId = state.DefinitionId,
                        side = state.Side.ToString(), role = state.CharacterDefinition != null ? state.CharacterDefinition.Role.ToString() : "Enemy",
                        stats = state.BaseStats, initialHealth = state.CurrentHealth, initialEnergy = state.Energy });
                ulong digest = 14695981039346656037UL;
                int noHealthRounds = 0;
                while (session.Outcome == CombatOutcome.None && metric.rounds < options.maximumRounds)
                {
                    int healthEventsBefore = metric.damage + metric.healing;
                    metric.rounds++;
                    var actor = session.GetNextUnplannedPartyCombatant();
                    while (actor != null)
                    {
                        bool queued = false;
                        foreach (var choice in Choices(data, fixture, actor, tactical, legacyUtilityPolicy))
                            if (session.TryQueuePlayerAction(choice, out _)) { queued = true; break; }
                        if (!queued) { metric.stopReason = "unreachable_action_plan"; break; }
                        actor = session.GetNextUnplannedPartyCombatant();
                    }
                    if (metric.stopReason != null) break;
                    if (!session.PrepareRound()) { metric.stopReason = "prepare_failed"; break; }
                    session.BeginResolution();
                    var resolved = new HashSet<CombatActionSelection>();
                    // Timeline order can change during resolution; never iterate a frozen snapshot.
                    for (int index = 0; index < session.Timeline.Count && session.Outcome == CombatOutcome.None; index++)
                    {
                        var action = session.Timeline[index];
                        if (!resolved.Add(action)) { metric.stopReason = "repeated_timeline_slot"; break; }
                        metric.resolutionSlots++;
                        int[] energy = states.Select(value => value.Energy).ToArray();
                        var resolution = session.ResolveAction(action);
                        if (resolution.ConsumeItem)
                        {
                            metric.itemsConsumed++;
                            fixture.Stock[action.Item.ItemId]--;
                        }
                        Observe(metric, session, states, energy, resolution, action, ref digest);
                    }
                    if (metric.stopReason != null) break;
                    int[] endEnergy = states.Select(value => value.Energy).ToArray();
                    var end = session.FinishRound();
                    Observe(metric, session, states, endEnergy, end, null, ref digest);
                    noHealthRounds = metric.damage + metric.healing == healthEventsBefore ? noHealthRounds + 1 : 0;
                    if (noHealthRounds >= options.noHealthEventRounds && session.Outcome == CombatOutcome.None)
                    { metric.stopReason = "no_health_events"; break; }
                }
                metric.completed = session.Outcome == CombatOutcome.Victory || session.Outcome == CombatOutcome.Defeat;
                metric.outcome = session.Outcome.ToString();
                if (metric.stopReason == null) metric.stopReason = metric.completed ? "outcome" : "round_limit";
                for (int index = 0; index < states.Length; index++)
                {
                    metric.actors[index].finalHealth = states[index].CurrentHealth;
                    metric.actors[index].finalEnergy = states[index].Energy;
                    Hash(ref digest, states[index].RuntimeId + ":" + states[index].CurrentHealth + ":" + states[index].Energy);
                }
                metric.digest = digest.ToString("x16");
            }
            return metric;
        }

        internal static IEnumerable<CombatActionSelection> Choices(Content data, Fixture fixture, CombatantState actor, bool tactical,
            bool legacyUtilityPolicy = false)
        {
            var session = fixture.Session;
            var target = fixture.Enemies.Where(value => !value.IsDefeated).OrderBy(value => value.CurrentHealth).ThenBy(value => value.SlotIndex).FirstOrDefault();
            if (tactical)
            {
                var defeated = fixture.Party.FirstOrDefault(value => value.IsDefeated);
                var injured = fixture.Party.Where(value => !value.IsDefeated).OrderBy(HealthFraction).ThenBy(value => value.SlotIndex).First();
                if (!session.BagCommittedThisRound && defeated != null)
                    yield return ItemAction(data, actor, defeated, "waking_salts");
                if (!session.BagCommittedThisRound && HealthFraction(injured) < .25f)
                    yield return ItemAction(data, actor, injured, "linen_bandage");
                if (legacyUtilityPolicy && actor.CharacterDefinition.Role == CharacterRole.Healer && HealthFraction(injured) < RecoveryHealthFraction)
                    yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Heal, new[] { injured.RuntimeId });
                var techniques = actor.CharacterDefinition.Techniques.Where(value => value != null).ToArray();
                for (int offset = 0; offset < techniques.Length; offset++)
                {
                    var technique = techniques[(session.RoundNumber + actor.SlotIndex + offset - 1) % techniques.Length];
                    if (!session.IsTechniqueAvailable(actor, technique) ||
                        !(legacyUtilityPolicy ? LegacyUseful(fixture, actor, technique) : Useful(fixture, actor, technique))) continue;
                    // Alternate recovery attacks with casts; utility does not replace every damaging turn.
                    if (session.RoundNumber % 2 == 1 || technique.Effects.Any(effect => effect.EffectKind == TechniqueEffectKind.Revive) && defeated != null)
                        yield return TechniqueAction(fixture, actor, technique);
                }
                if (!legacyUtilityPolicy && actor.CharacterDefinition.Role == CharacterRole.Healer && HealthFraction(injured) < RecoveryHealthFraction)
                    yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Heal, new[] { injured.RuntimeId });
                if (!session.BagCommittedThisRound && actor.Energy < 20 && session.RoundNumber > 2)
                    yield return ItemAction(data, actor, actor, "resonant_fragment");
            }
            if (target != null) yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Attack, new[] { target.RuntimeId });
            yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend);
        }

        // Preserve v1 unchanged so a revised policy cannot erase its native sustain counterexample.
        internal static bool LegacyUseful(Fixture fixture, CombatantState actor, TechniqueDefinition technique)
        {
            if (technique.HasDirectDamage) return true;
            foreach (var effect in technique.Effects)
                switch (effect.EffectKind)
                {
                    case TechniqueEffectKind.Revive:
                        if (fixture.Party.Any(value => value.IsDefeated)) return true;
                        break;
                    case TechniqueEffectKind.Heal:
                        if (fixture.Party.Any(value => !value.IsDefeated && HealthFraction(value) < .65f)) return true;
                        break;
                    case TechniqueEffectKind.RestoreEnergy:
                        if (fixture.Party.Any(value => !value.IsDefeated && value != actor && value.Energy < 50)) return true;
                        break;
                    case TechniqueEffectKind.RemoveOneCommonStatus:
                    case TechniqueEffectKind.RemoveAllCommonStatuses:
                    case TechniqueEffectKind.RemoveCommonNegativeModifier:
                        if (fixture.Party.Any(value => value.HasCommonNegativeEffect)) return true;
                        break;
                    case TechniqueEffectKind.ApplyStatus:
                        var recipients = effect.Status != null && effect.Status.Category == StatusCategory.Negative ? fixture.Enemies : fixture.Party;
                        if (effect.Status != null && recipients.Any(value => !value.IsDefeated && !value.HasStatus(effect.Status.StatusId))) return true;
                        break;
                    default:
                        if (fixture.Session.RoundNumber % 4 == 1) return true;
                        break;
                }
            return false;
        }

        internal static bool Useful(Fixture fixture, CombatantState actor, TechniqueDefinition technique)
        {
            if (technique.HasDirectDamage) return true;
            var action = TechniqueAction(fixture, actor, technique);
            foreach (var effect in technique.Effects)
                foreach (var target in EffectRecipients(fixture, actor, action, effect))
                {
                    if (effect.ExcludeActor && target == actor) continue;
                    if (effect.EffectKind == TechniqueEffectKind.Revive)
                    { if (target.IsDefeated) return true; continue; }
                    if (target.IsDefeated) continue;
                    switch (effect.EffectKind)
                    {
                        case TechniqueEffectKind.Heal:
                            if (HealthFraction(target) < RecoveryHealthFraction) return true;
                            break;
                        case TechniqueEffectKind.RestoreEnergy:
                            if (target.Energy < target.MaximumEnergy / 2 && effect.PrimaryValue > 0) return true;
                            break;
                        case TechniqueEffectKind.RemoveOneCommonStatus:
                        case TechniqueEffectKind.RemoveAllCommonStatuses:
                        case TechniqueEffectKind.RemoveCommonNegativeModifier:
                            if (target.HasCommonNegativeEffect) return true;
                            break;
                        case TechniqueEffectKind.RemoveOneControlStatus:
                        case TechniqueEffectKind.RemoveAllControlStatuses:
                            if (target.Statuses.Any(value => value.Definition.DispelGroup == StatusDispelGroup.Control)) return true;
                            break;
                        case TechniqueEffectKind.RemoveOnePositiveStatus:
                            if (target.Statuses.Any(value => value.Definition.Category == StatusCategory.Positive)) return true;
                            break;
                        case TechniqueEffectKind.ApplyStatus:
                            if (StatusAddsValue(target, effect)) return true;
                            break;
                        case TechniqueEffectKind.ApplyModifier:
                            if (effect.ModifierKind == CombatModifierKind.PeriodicHealPercent &&
                                HealthFraction(target) >= RecoveryHealthFraction) break;
                            if (ModifierAddsValue(target, effect.ModifierKind, effect.PrimaryValue)) return true;
                            break;
                        case TechniqueEffectKind.ApplyBarrier:
                            int proposed = Mathf.RoundToInt(target.MaximumHealth * effect.PrimaryValue +
                                actor.GetEffectiveStats().technique * effect.SecondaryValue);
                            if (proposed > target.BarrierHealth) return true;
                            break;
                        case TechniqueEffectKind.AnalyzeFormation:
                            if (!target.IsAnalyzed && fixture.Session.RoundNumber == 1) return true;
                            break;
                        default:
                            if (fixture.Session.RoundNumber % 4 == 1) return true;
                            break;
                    }
                }
            return false;
        }

        private static IEnumerable<CombatantState> EffectRecipients(Fixture fixture, CombatantState actor,
            CombatActionSelection action, TechniqueEffectProfile effect)
        {
            switch (effect.Recipient)
            {
                case TechniqueEffectRecipient.Actor: return new[] { actor };
                case TechniqueEffectRecipient.AllAllies:
                case TechniqueEffectRecipient.AllAlliesIncludingDefeated: return fixture.Party;
                case TechniqueEffectRecipient.AllEnemies: return fixture.Enemies;
            }
            switch (action.Technique.Target)
            {
                case TechniqueTarget.Self: return new[] { actor };
                case TechniqueTarget.AllAllies: return fixture.Party;
                case TechniqueTarget.AllEnemies: return fixture.Enemies;
                case TechniqueTarget.AllCombatants: return fixture.Party.Concat(fixture.Enemies);
                default: return action.TargetRuntimeIds.Select(fixture.Session.FindCombatant).Where(value => value != null);
            }
        }

        private static bool StatusAddsValue(CombatantState target, TechniqueEffectProfile effect)
        {
            var status = effect.Status;
            if (status == null) return false;
            float strength = Mathf.Approximately(effect.PrimaryValue, 0) ? 1 : effect.PrimaryValue;
            var active = target.FindStatus(status.StatusId);
            if (active != null && Mathf.Abs(active.Strength) >= Mathf.Abs(strength)) return false;
            foreach (var candidate in status.Effects)
            {
                float proposed = candidate.Value * strength;
                if (candidate.EffectKind == StatusEffectKind.PeriodicHealthPercent && proposed > 0)
                {
                    if (HealthFraction(target) < RecoveryHealthFraction && target.GetPeriodicHealFraction() < proposed) return true;
                    continue;
                }
                float current = target.GetStatusEffectTotal(candidate.EffectKind);
                if (Enum.TryParse(candidate.EffectKind.ToString(), out CombatModifierKind kind))
                    current += target.Modifiers.Where(value => value.Kind == kind).Sum(value => value.Value);
                if (!Dominates(current, proposed)) return true;
            }
            return status.Effects.Count == 0 && active == null;
        }

        private static bool ModifierAddsValue(CombatantState target, CombatModifierKind kind, float proposed)
        {
            float current = target.Modifiers.Where(value => value.Kind == kind)
                .Select(value => value.Value).OrderByDescending(Mathf.Abs).FirstOrDefault();
            if (kind == CombatModifierKind.PeriodicHealPercent) current = target.GetPeriodicHealFraction();
            else if (Enum.TryParse(kind.ToString(), out StatusEffectKind statusKind))
            {
                float statusValue = target.GetStatusEffectTotal(statusKind);
                if (Mathf.Abs(statusValue) > Mathf.Abs(current)) current = statusValue;
            }
            return !Dominates(current, proposed);
        }

        private static bool Dominates(float current, float proposed) =>
            !Mathf.Approximately(current, 0) && Mathf.Sign(current) == Mathf.Sign(proposed) && Mathf.Abs(current) >= Mathf.Abs(proposed);

        internal static CombatActionSelection TechniqueAction(Fixture fixture, CombatantState actor, TechniqueDefinition technique)
        {
            CombatantState target = null;
            if (technique.Target == TechniqueTarget.SingleEnemy)
                target = fixture.Enemies.Where(value => !value.IsDefeated).OrderBy(value => value.CurrentHealth).ThenBy(value => value.SlotIndex).FirstOrDefault();
            else if (technique.Target == TechniqueTarget.SingleAlly || technique.Target == TechniqueTarget.AnyCombatant)
                target = fixture.Party.Where(value => (technique.AllowSelfTarget || value != actor) &&
                    (technique.Effects.Any(effect => effect.EffectKind == TechniqueEffectKind.Revive) ? value.IsDefeated : !value.IsDefeated))
                    .OrderBy(HealthFraction).ThenBy(value => value.Energy).ThenBy(value => value.SlotIndex).FirstOrDefault();
            return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Technique,
                target == null ? null : new[] { target.RuntimeId }, technique);
        }

        private static CombatActionSelection ItemAction(Content data, CombatantState actor, CombatantState target, string id) =>
            new CombatActionSelection(actor.RuntimeId, CombatCommandType.Item, new[] { target.RuntimeId }, item: data.Items.Find<ConsumableItemDefinition>(id));

        private static float HealthFraction(CombatantState state) => state.CurrentHealth / (float)state.MaximumHealth;

        private static void Observe(BattleMetric metric, CombatSession session, CombatantState[] states, int[] energy,
            CombatActionResolution resolution, CombatActionSelection action, ref ulong digest)
        {
            if (action != null) Hash(ref digest, action.ActorRuntimeId + ":" + action.Command + ":" + action.Technique?.TechniqueId + ":" + action.Item?.ItemId);
            foreach (var value in resolution.Events)
            {
                Hash(ref digest, (int)value.Kind + ":" + value.ActorRuntimeId + ":" + value.TargetRuntimeId + ":" + value.Amount + ":" + value.Detail + ":" + value.Critical);
                var owner = metric.actors.FirstOrDefault(actor => actor.runtimeId == value.ActorRuntimeId);
                var recipient = metric.actors.FirstOrDefault(actor => actor.runtimeId == value.TargetRuntimeId);
                switch (value.Kind)
                {
                    case CombatEventKind.Action:
                        if (owner != null) owner.resolvedActions++;
                        break;
                    case CombatEventKind.Damage:
                        metric.damage += value.Amount;
                        if (owner != null) owner.damage += value.Amount;
                        break;
                    case CombatEventKind.Healing:
                        metric.healing += value.Amount;
                        if (owner != null) owner.healing += value.Amount;
                        break;
                    case CombatEventKind.Knockout:
                        if (metric.firstKnockoutRound < 0) { metric.firstKnockoutRound = metric.rounds; metric.firstKnockoutResolution = metric.resolutionSlots; }
                        if (recipient != null && recipient.firstKnockoutRound < 0)
                        { recipient.firstKnockoutRound = metric.rounds; recipient.firstKnockoutResolution = metric.resolutionSlots; }
                        break;
                    case CombatEventKind.Failed:
                        metric.failedActions++;
                        metric.failureDetails.Add(value.Detail);
                        break;
                    case CombatEventKind.StatusApplied: metric.statusApplications++; break;
                    case CombatEventKind.StatusRemoved: metric.statusRemovals++; break;
                    case CombatEventKind.Barrier:
                        if (value.Detail == "barrier_absorbed") metric.barrierAbsorbed += value.Amount;
                        break;
                }
            }
            if (!string.IsNullOrEmpty(resolution.ExecutedTechniqueId) && !metric.techniqueIds.Contains(resolution.ExecutedTechniqueId))
                metric.techniqueIds.Add(resolution.ExecutedTechniqueId);
            for (int index = 0; index < states.Length; index++)
            {
                var state = states[index]; var actor = metric.actors[index];
                int gained = resolution.Events.Where(value => value.Kind == CombatEventKind.Energy && value.TargetRuntimeId == state.RuntimeId && value.Amount > 0 ||
                    value.Kind == CombatEventKind.Dodge && value.Detail == "dodge_triggered" && value.ActorRuntimeId == state.RuntimeId).Sum(value => value.Amount);
                actor.energyGained += gained;
                actor.energySpent += Math.Max(0, energy[index] + gained - state.Energy);
                if (state.Energy < 0 || state.Energy > state.MaximumEnergy || state.CurrentHealth < 0 || state.CurrentHealth > state.MaximumHealth)
                    metric.resourceViolations++;
            }
        }

        private static void Hash(ref ulong digest, string value)
        {
            unchecked
            {
                foreach (char character in value ?? "") { digest ^= character; digest *= 1099511628211UL; }
                digest ^= 255; digest *= 1099511628211UL;
            }
        }

        internal static ProbeMetric ProbeTechnique(Content data, CharacterDefinition character, TechniqueDefinition technique, int level, int seed)
        {
            var formation = ProbeFormation(data, character);
            var result = new ProbeMetric { id = technique.TechniqueId, owner = character.CharacterId, level = level, seed = seed,
                cost = technique.EnergyCost, oncePerBattle = technique.OncePerBattle,
                context = "Directed cast: injured/depleted allies, seeded removable effects and conditional marks; native enemy AI remains planned. Story gate explicitly enabled. Energy charging separately uses native Defend with a large fixture-only barrier; it is not a survival claim." };
            using (var fixture = new Fixture(data, formation, level, seed, startingEnergy: 0))
            {
                var actor = fixture.Party[0];
                SetupTechniqueConditions(data, fixture, actor, technique);
                var action = TechniqueAction(fixture, actor, technique);
                result.available = fixture.Session.IsTechniqueAvailable(actor, technique);
                result.insufficientEnergyRejected = technique.EnergyCost == 0 ||
                    !fixture.Session.TryQueuePlayerAction(action, out result.rejection) && result.rejection == "not_enough_energy";
                if (technique.EnergyCost == 0 && fixture.Session.PlayerActions.Count > 0) fixture.Session.UndoLastPlayerAction();
                actor.GainEnergy(actor.GetTechniqueCost(technique));
                result.startEnergy = actor.Energy;
                result.queued = fixture.Session.TryQueuePlayerAction(action, out string error);
                result.rejection = error;
                if (result.queued)
                {
                    foreach (var member in fixture.Party.Skip(1).Where(value => !value.IsDefeated))
                        if (!fixture.Session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out error))
                            throw new InvalidOperationException(error);
                    if (!fixture.Session.PrepareRound()) throw new InvalidOperationException("probe_prepare_failed");
                    fixture.Session.BeginResolution();
                    int defeated = fixture.Party.Count(value => value.IsDefeated);
                    var resolution = fixture.Session.ResolveAction(action);
                    ReadProbe(result, resolution);
                    result.revivals = defeated - fixture.Party.Count(value => value.IsDefeated);
                    result.executed = !resolution.Events.Any(value => value.Kind == CombatEventKind.Failed) &&
                        (resolution.ExecutedTechniqueId == technique.TechniqueId || result.revivals > 0);
                    result.energyAfter = actor.Energy;
                    int gained = resolution.Events.Where(value => value.Kind == CombatEventKind.Energy && value.TargetRuntimeId == actor.RuntimeId).Sum(value => value.Amount);
                    result.energySpent = result.startEnergy + gained - result.energyAfter;
                    if (technique.OncePerBattle)
                    {
                        fixture.Session.FinishRound();
                        actor.GainEnergy(actor.MaximumEnergy);
                        result.repeatRejected = !fixture.Session.TryQueuePlayerAction(TechniqueAction(fixture, actor, technique), out error) && error == "technique_spent";
                    }
                }
            }
            using (var gated = new Fixture(data, formation, level, seed, gates: _ => false))
                result.gateRejected = !gated.Session.IsTechniqueAvailable(gated.Party[0], technique);
            result.lockedBelowUnlock = technique.UnlockLevel <= 1;
            if (technique.UnlockLevel > 1)
                using (var locked = new Fixture(data, formation, technique.UnlockLevel - 1, seed))
                    result.lockedBelowUnlock = !locked.Session.IsTechniqueAvailable(locked.Party[0], technique);
            result.chargeRoundsFromNativeStart = ChargeRounds(data, character, technique, level, seed);
            return result;
        }

        private static CharacterDefinition[] ProbeFormation(Content data, CharacterDefinition actor) =>
            new[] { actor }.Concat(data.Characters.Where(value => value != actor).Take(3)).ToArray();

        private static void SetupTechniqueConditions(Content data, Fixture fixture, CombatantState actor, TechniqueDefinition technique)
        {
            foreach (var member in fixture.Party)
            {
                member.ApplyNonLethalPeriodicDamage(Mathf.RoundToInt(member.MaximumHealth * .7f));
                member.SpendEnergy(member.Energy);
            }
            foreach (var hit in technique.Hits.Where(value => value != null && !string.IsNullOrWhiteSpace(value.ConditionalStatusId)))
                foreach (var enemy in fixture.Enemies) AddStatus(data, enemy, hit.ConditionalStatusId, actor.RuntimeId);
            foreach (var effect in technique.Effects)
            {
                if (effect.EffectKind == TechniqueEffectKind.Revive)
                    foreach (var member in fixture.Party.Skip(1).Take(2)) member.ApplyDamage(member.MaximumHealth);
                if (effect.EffectKind == TechniqueEffectKind.RemoveOneCommonStatus || effect.EffectKind == TechniqueEffectKind.RemoveAllCommonStatuses ||
                    effect.EffectKind == TechniqueEffectKind.RemoveCommonNegativeModifier)
                    foreach (var member in fixture.Party) { AddStatus(data, member, "weakened", actor.RuntimeId); AddStatus(data, member, "slowed", actor.RuntimeId); }
                if (effect.EffectKind == TechniqueEffectKind.RemoveOneControlStatus || effect.EffectKind == TechniqueEffectKind.RemoveAllControlStatuses)
                    foreach (var member in fixture.Party.Skip(1)) AddStatus(data, member, "bound", actor.RuntimeId);
                if (effect.EffectKind == TechniqueEffectKind.RemoveOnePositiveStatus)
                    foreach (var enemy in fixture.Enemies) AddStatus(data, enemy, "vigor", enemy.RuntimeId);
            }
        }

        private static void AddStatus(Content data, CombatantState state, string id, string source)
        {
            var status = data.Catalog.FindStatus(id);
            if (status == null) throw new InvalidOperationException("Missing status probe input " + id);
            state.AddStatus(status, 1, 3, 1, source);
        }

        private static int ChargeRounds(Content data, CharacterDefinition character, TechniqueDefinition technique, int level, int seed)
        {
            using (var fixture = new Fixture(data, new[] { character }, level, seed))
            {
                var actor = fixture.Party[0];
                if (actor.GetTechniqueCost(technique) > actor.MaximumEnergy) return -1;
                // A bounded resource-economy probe, not a survival claim. A barrier isolates native Defend energy gains.
                actor.ApplyBarrier(1000000, 16, 0);
                int rounds = 0;
                while (actor.Energy < actor.GetTechniqueCost(technique) && rounds < 12 && fixture.Session.Outcome == CombatOutcome.None)
                {
                    fixture.Prepare(new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend));
                    for (int index = 0; index < fixture.Session.Timeline.Count; index++) fixture.Session.ResolveAction(fixture.Session.Timeline[index]);
                    fixture.Session.FinishRound();
                    rounds++;
                }
                return actor.Energy >= actor.GetTechniqueCost(technique) ? rounds : -1;
            }
        }

        internal static ProbeMetric ProbeConsumable(Content data, ConsumableItemDefinition item, int level)
        {
            var result = new ProbeMetric { id = item.ItemId, owner = "kaelo", level = level, seed = 1701,
                context = "Directed native item use with one real stock unit and an effect-specific target. Exploration-only items must be rejected by combat." };
            var actorDefinition = data.Roster.Find("kaelo");
            using (var fixture = new Fixture(data, ProbeFormation(data, actorDefinition), level, 1701))
            {
                var actor = fixture.Party[0]; var target = fixture.Party[1];
                if (item.EffectKind == ConsumableEffectKind.ReviveHealthPercent) target.ApplyDamage(target.MaximumHealth);
                if (item.EffectKind == ConsumableEffectKind.HealHealthPercent) target.ApplyNonLethalPeriodicDamage(target.MaximumHealth);
                if (item.EffectKind == ConsumableEffectKind.RestoreEnergy) target.SpendEnergy(target.Energy);
                if (item.EffectKind == ConsumableEffectKind.RemoveOneCommonStatus || item.EffectKind == ConsumableEffectKind.RemoveAllCommonStatuses)
                { AddStatus(data, target, "weakened", actor.RuntimeId); AddStatus(data, target, "slowed", actor.RuntimeId); AddStatus(data, target, "vigor", actor.RuntimeId); }
                fixture.Stock[item.ItemId] = 1;
                var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Item, new[] { target.RuntimeId }, item: item);
                result.available = item.CanUseIn(ItemUsageContext.Combat);
                result.queued = fixture.Session.TryQueuePlayerAction(action, out result.rejection);
                if (result.queued)
                {
                    foreach (var member in fixture.Party.Skip(1).Where(value => !value.IsDefeated))
                        if (!fixture.Session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out string error))
                            throw new InvalidOperationException(error);
                    if (!fixture.Session.PrepareRound()) throw new InvalidOperationException("item_probe_prepare_failed");
                    fixture.Session.BeginResolution();
                    int defeated = fixture.Party.Count(value => value.IsDefeated);
                    var resolution = fixture.Session.ResolveAction(action);
                    ReadProbe(result, resolution);
                    result.executed = resolution.ConsumeItem;
                    result.stockConsumed = resolution.ConsumeItem;
                    result.revivals = defeated - fixture.Party.Count(value => value.IsDefeated);
                    if (resolution.ConsumeItem) fixture.Stock[item.ItemId]--;
                    fixture.Session.FinishRound();
                    result.stockDepletedRejected = !fixture.Session.TryQueuePlayerAction(new CombatActionSelection(actor.RuntimeId,
                        CombatCommandType.Item, new[] { target.RuntimeId }, item: item), out string exhausted) && exhausted == "item_unavailable";
                }
            }
            return result;
        }

        private static void ReadProbe(ProbeMetric metric, CombatActionResolution resolution)
        {
            foreach (var value in resolution.Events)
            {
                metric.events.Add(value.Kind + ":" + value.TargetRuntimeId + ":" + value.Amount + ":" + value.Detail);
                if (value.Kind == CombatEventKind.Damage) metric.damage += value.Amount;
                if (value.Kind == CombatEventKind.Healing) metric.healing += value.Amount;
                if (value.Kind == CombatEventKind.Energy) metric.energyRestored += value.Amount;
                if (value.Kind == CombatEventKind.Barrier && value.Detail == "barrier_applied") metric.barriers += value.Amount;
                if (value.Kind == CombatEventKind.StatusApplied || value.Kind == CombatEventKind.StatusRemoved ||
                    value.Kind == CombatEventKind.Modifier || value.Kind == CombatEventKind.Item) metric.utilityEvents++;
            }
        }

        internal static void Assess(Report report)
        {
            var reference = report.battles.Where(value => value.level == 30 && value.size == 4 && value.policy == "RoleAware")
                .Select(value => value.rounds).OrderBy(value => value).ToArray();
            if (reference.Length > 0)
            {
                double median = (reference[(reference.Length - 1) / 2] + reference[reference.Length / 2]) / 2.0;
                int tail = reference[Mathf.CeilToInt(reference.Length * .95f) - 1];
                foreach (int level in report.battles.Where(value => value.level > 30).Select(value => value.level).Distinct())
                {
                    var rounds = report.battles.Where(value => value.level == level && value.size == 4 && value.policy == "RoleAware")
                        .Select(value => value.rounds).OrderBy(value => value).ToArray();
                    if (rounds.Length == 0) continue;
                    double measured = (rounds[(rounds.Length - 1) / 2] + rounds[rounds.Length / 2]) / 2.0;
                    if (measured > median * 1.5 || rounds[Mathf.CeilToInt(rounds.Length * .95f) - 1] > tail * 2)
                        report.Add("error", "late_round_pacing", level.ToString(),
                            "Comparable 4v4 RoleAware pacing exceeds 1.5x median or 2x P95 of level 30. Median: " + measured + ", baseline: " + median);
                }
            }
            foreach (var comparison in report.policyComparisons)
            {
                if (!comparison.legacy.completed || comparison.legacy.rounds > 100)
                    report.Add("warning", "policy_sensitive_sustain", comparison.legacy.key,
                        "Retained legacy replay: " + comparison.legacy.outcome + " after " + comparison.legacy.rounds +
                        " rounds (" + comparison.legacy.stopReason + "). No-waste replay: " + comparison.revised.outcome +
                        " after " + comparison.revised.rounds + ". This policy-sensitive sustain risk remains, even if revised-policy gates pass.");
                if (comparison.legacy.resourceViolations != 0)
                    report.Add("error", "legacy_resource_bounds", comparison.legacy.key, "Legacy-policy diagnostic also left native resource bounds.");
            }
            foreach (var metric in report.battles)
            {
                if (!metric.completed) report.Add("error", "censored_battle", metric.key, metric.stopReason + " after " + metric.rounds + " rounds; not counted as victory.");
                if (metric.resourceViolations != 0) report.Add("error", "resource_bounds", metric.key, "Native health/energy left allowed bounds.");
                if (metric.failedActions > Math.Max(8, metric.resolutionSlots / 3))
                    report.Add("error", "failed_action_rate", metric.key, "More than one third of slots failed (minimum tolerance eight): " + string.Join(",", metric.failureDetails.Distinct()));
                if (metric.rounds > 100) report.Add("warning", "slow_combat", metric.key, "Over 100 rounds against comparable stats; inspect healing/defense scaling.");
                if (metric.firstKnockoutRound == 1) report.Add("warning", "opening_knockout", metric.key, "Comparable-stat opening-round knockout; inspect burst/initiative focus.");
            }
            foreach (var probe in report.techniques)
            {
                string key = probe.id + "/" + probe.level + "/" + probe.seed;
                if (!probe.available || !probe.queued || !probe.executed || !probe.insufficientEnergyRejected || !probe.lockedBelowUnlock || !probe.gateRejected || probe.chargeRoundsFromNativeStart < 0)
                    report.Add("error", "unreachable_technique", key, "Availability, exact-cost cast, unlock/gate, zero-energy rejection, or native energy charging failed: " + probe.rejection);
                if (probe.energySpent != probe.cost) report.Add("error", "technique_cost", key, "Actual gross spending " + probe.energySpent + " differs from authored cost " + probe.cost + ".");
                if (probe.oncePerBattle && !probe.repeatRejected)
                    report.Add("error", "once_per_battle", key, "The used once-per-battle technique remained selectable.");
            }
            foreach (var group in report.techniques.GroupBy(value => value.id))
                if (!group.Any(value => value.damage > 0 || value.healing > 0 || value.energyRestored > 0 || value.revivals > 0 || value.utilityEvents > 0 || value.barriers > 0))
                    report.Add("error", "effectless_technique", group.Key, "No measurable native effect in any sampled directed probe.");
            foreach (var probe in report.consumables)
                if (probe.available ? !probe.queued || !probe.executed || !probe.stockConsumed || !probe.stockDepletedRejected : probe.queued)
                    report.Add("error", "consumable_probe", probe.id + "/" + probe.level, "Native context/effect/stock contract failed: " + probe.rejection);
            foreach (var metric in report.profiles)
            {
                if (metric.basicHitChance >= 100 || metric.basicHitChance < 1 || metric.damagePerAttack <= 0 || metric.nativeHeal <= 0 ||
                    metric.healEnergyDelta != 0 || metric.secondHealAccepted != (metric.role == CharacterRole.Healer.ToString()))
                    report.Add("error", "native_profile_contract", metric.characterId + "/" + metric.level, "Basic accuracy, positive damage/heal, or healer repeatability contract failed.");
            }
            foreach (var group in report.profiles.GroupBy(value => value.level))
            {
                var attacker = group.Where(value => value.role == "Attacker").ToArray();
                var healer = group.Where(value => value.role == "Healer").ToArray();
                var tank = group.Where(value => value.role == "Tank").ToArray();
                var support = group.Where(value => value.role == "Support").ToArray();
                var nonHealer = group.Where(value => value.role != "Healer").ToArray();
                if (attacker.Length == 0 || healer.Length == 0 || tank.Length == 0 || support.Length == 0) continue;
                var comparison = new ClassComparison { level = group.Key,
                    attackerToHealerDamage = attacker.Average(value => value.damagePerAttack) / Math.Max(1f, healer.Average(value => value.damagePerAttack)),
                    healerToNonHealerHealing = healer.Average(value => (float)value.nativeHeal) / Math.Max(1f, nonHealer.Average(value => (float)value.nativeHeal)),
                    tankToAttackerDurability = tank.Average(value => value.estimatedLandedHitsToDefeat) / Math.Max(1f, attacker.Average(value => value.estimatedLandedHitsToDefeat)),
                    supportToAttackerSpeed = (float)support.Average(value => value.stats.speed) / Math.Max(1f, (float)attacker.Average(value => value.stats.speed)) };
                report.comparisons.Add(comparison);
                if (comparison.attackerToHealerDamage < 1.15f || comparison.healerToNonHealerHealing < 1.15f || comparison.tankToAttackerDurability < 1.1f)
                    report.Add("error", "role_identity", group.Key.ToString(), "Measured attacker/healer damage or healer healing must exceed comparator by 15%; tank landed-hit durability by 10%.");
                if (comparison.supportToAttackerSpeed < .6f || comparison.supportToAttackerSpeed > 1.8f)
                    report.Add("warning", "support_speed", group.Key.ToString(), "Support/attacker average speed is outside broad 0.6..1.8 review bounds.");
            }
            if (report.profiles.Count > 0 && report.profiles.Sum(value => value.missed) == 0)
                report.Add("error", "sampled_perfect_accuracy", "calibration", "All non-infallible basic attacks landed across the entire calibration sample.");
            foreach (var group in report.battles.GroupBy(value => value.level + "/" + value.size + "/" + value.policy))
            {
                float winRate = group.Count(value => value.outcome == "Victory") / (float)group.Count();
                if (winRate < .1f || winRate > .95f)
                    report.Add("warning", "matchup_win_rate", group.Key, "Sampled win rate " + winRate.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " outside review interval 0.10..0.95; fixtures/policy are not campaign difficulty.");
            }
        }
    }
}
