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
    public static class VeinsBestiaryValidation
    {
        [Serializable] public sealed class Report
        {
            public string scope = "CombatSession numerico con HP/EXP/scorte reali; non traversata Unity o certificazione del dungeon.";
            public string[] assumptions = {
                "Kaelo e Jonah partono al livello 1, a pieni HP dopo Ordalia, 30 Energia, senza equipaggiamento.",
                "Due Fasce iniziali; premi dei veri EncounterDefinition tramite CombatOutcomeCommitter; HP conservati fra gli scontri.",
                "Tre politiche deterministiche e 32 semi; nessun grinding, nuova azione o tecnica sbloccata prima del livello reale.",
                "Cautious usa attacchi, Cura limitata, Difendi sulle cariche e Fasce finite. SupportAware aggiunge i comandi iniziali disponibili.",
                "Complete visita tutti gli incontri, prende B3/Nucleo e riceve una cura della colonia. CompleteNoRest non riceve quella cura.",
                "Il grant fisso di uscita 122 e applicato una volta al roster dopo l ultima vittoria, non come premio di un impianto.",
                "Tempi, collisioni, transizioni, cure in scena, nebbia, regia e checkpoint fisici richiedono il blockout ancora da costruire."
            };
            public bool passed;
            public List<string> errors = new List<string>();
            public List<RouteMetric> routes = new List<RouteMetric>();
        }
        [Serializable] public sealed class RouteMetric
        {
            public string route, policy, stopReason;
            public int seed, rounds, bandagesUsed, recoveryUses, bronze;
            public bool victory;
            public int[] levelsBeforeExit, finalLevels, finalExperience, finalHealth;
            public List<BattleMetric> battles = new List<BattleMetric>();
        }
        [Serializable] public sealed class BattleMetric
        {
            public string id, outcome;
            public int rounds, bandagesUsed, damageTaken, healing, failedActions, knockoutSkips, controlSkips, resourceViolations;
            public int[] startHealth, startLevels, endHealth;
            public List<string> moves = new List<string>();
            public List<string> failureDetails = new List<string>();
        }

        public static void RunInIsolatedProject()
        {
            if (!CombatBalanceValidation.IsIsolatedProfile(Application.isBatchMode,
                    Application.companyName, Application.productName))
                throw new InvalidOperationException("Use the isolated verification project.");
            Report report = BuildReport();
            Directory.CreateDirectory("Library/VeinsBestiary");
            File.WriteAllText("Library/VeinsBestiary/report.json", JsonUtility.ToJson(report, true));
            Debug.Log("VEINS BESTIARY REPORT: routes=" + report.routes.Count + ", errors=" + report.errors.Count);
            foreach (string error in report.errors.Take(12)) Debug.LogError(error);
            EditorApplication.Exit(report.passed ? 0 : 1);
        }

        internal static Report BuildReport(int seedCount = 32)
        {
            var report = new Report();
            foreach (string route in new[] { "Direct", "Colony", "BlobFirst", "Complete", "CompleteNoRest" })
                foreach (string policy in new[] { "AttackOnly", "Cautious", "SupportAware" })
                    for (int seed = 0; seed < seedCount; seed++)
                    {
                        RouteMetric metric = RunRoute(route, policy, 4100 + seed);
                        report.routes.Add(metric);
                        if (policy != "AttackOnly" && !metric.victory)
                            report.errors.Add(route + "/" + policy + "/" + metric.seed + ": " + metric.stopReason);
                        foreach (BattleMetric battle in metric.battles)
                            if (battle.resourceViolations > 0 || battle.failedActions > 0 || battle.rounds > 20)
                                report.errors.Add(route + "/" + policy + "/" + metric.seed + "/" + battle.id + ": invalid resource/action/round bound");
                    }
            report.passed = report.errors.Count == 0;
            return report;
        }

        internal static RouteMetric RunRoute(string route, string policy, int seed)
        {
            var metric = new RouteMetric { route = route, policy = policy, seed = seed };
            using (var fixture = new Fixture())
            {
                fixture.Inventory.AddItem("linen_bandage", 2);
                var ids = new List<string> { "gf01_veins_patrol" };
                if (route != "Direct")
                {
                    if (route != "BlobFirst") ids.Add("gf01_veins_colony");
                    ids.Add("gf01_veins_blob");
                }
                ids.Add("gf01_veins_checkpoint");
                if (route.StartsWith("Complete", StringComparison.Ordinal)) ids.Add(VeinsBestiaryContentBuilder.LegacySlotId);
                ids.Add("gf01_veins_outlet_guard");
                for (int index = 0; index < ids.Count; index++)
                {
                    if (ids[index] == "gf01_veins_checkpoint" && route.StartsWith("Complete", StringComparison.Ordinal))
                    {
                        var chest = VeinsBestiaryContentBuilder.ReadContract().dryChest;
                        fixture.Inventory.TryGrantReward(chest.itemId, chest.quantity, out _, out _);
                        fixture.Inventory.TryGrantReward("vein_core", 1, out _, out _);
                    }
                    BattleMetric battle = fixture.Fight(ids[index], policy, seed + index * 997);
                    metric.battles.Add(battle); metric.rounds += battle.rounds; metric.bandagesUsed += battle.bandagesUsed;
                    if (battle.outcome != CombatOutcome.Victory.ToString())
                    { metric.stopReason = ids[index] + ":" + battle.outcome; break; }
                    if (ids[index] == "gf01_veins_blob" && route != "CompleteNoRest")
                    {
                        PartyRecoveryResult recovery = PartyRecoveryUtility.RecoverActiveParty(fixture.Party);
                        metric.recoveryUses += recovery.RecoveredAnything ? 1 : 0;
                    }
                }
                metric.victory = metric.battles.Count == ids.Count && metric.battles.All(b => b.outcome == "Victory");
                metric.levelsBeforeExit = fixture.Party.Members.Select(m => m.level).ToArray();
                if (metric.victory)
                    foreach (var member in fixture.Party.Members) fixture.Party.AddExperience(member.characterId, 122);
                metric.finalLevels = fixture.Party.Members.Select(m => m.level).ToArray();
                metric.finalExperience = fixture.Party.Members.Select(m => m.experience).ToArray();
                metric.finalHealth = fixture.Party.Members.Select(m => m.currentHealth).ToArray();
                metric.bronze = fixture.Inventory.Bronze;
                metric.stopReason ??= metric.victory ? "completed" : "incomplete";
            }
            return metric;
        }

        internal sealed class Fixture : IDisposable
        {
            internal readonly GameObject Root;
            internal readonly CombatContentCatalog Content;
            internal readonly CombatBalanceProfile Balance;
            internal readonly PartyRosterComponent Party;
            internal readonly InventorySaveComponent Inventory;
            internal CombatSession Session;
            internal CombatantState[] Allies, Enemies;

            internal Fixture(int level = 1, bool reverse = false)
            {
                Root = new GameObject("Veins bestiary verification"); Root.SetActive(false);
                Content = Load<CombatContentCatalog>(VeinsBestiaryContentBuilder.CatalogPath);
                Balance = Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
                Inventory = Root.AddComponent<InventorySaveComponent>();
                Inventory.Configure(Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"));
                Party = Root.AddComponent<PartyRosterComponent>();
                var roster = Load<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
                string[] ids = reverse ? new[] { "jonah", "kaelo" } : new[] { "kaelo", "jonah" };
                Party.Configure(roster, Inventory.Catalog, Balance, ids);
                Party.ConfigureCombatContentCatalog(Content);
                Party.RestoreSave(new GameSaveData { party = new PartySaveData {
                    activeCharacterIds = ids.ToList(), members = ids.Select(id => new PartyMemberSaveData {
                        characterId = id, isAvailable = true, level = level, currentHealth = roster.Find(id).CalculateStats(level).maxHealth
                    }).ToList() } });
            }

            internal void Start(string id, int seed = 17)
            {
                EncounterDefinition encounter = Content.FindEncounter(id) ?? throw new InvalidOperationException("Missing encounter: " + id);
                Allies = Party.ActiveCharacterIds.Select((characterId, slot) => {
                    var member = Party.FindMember(characterId); var definition = Party.FindDefinition(characterId);
                    var actor = CombatantState.CreatePartyMember("party." + characterId, slot, definition, member.level,
                        Party.CalculateEffectiveStats(member), member.currentHealth, Balance.BattleStartEnergy, Balance.MaximumEnergy, "");
                    foreach (var status in member.statuses ?? new List<PartyStatusSaveData>())
                    {
                        var statusDefinition = Content.FindStatus(status.statusId);
                        if (statusDefinition != null) actor.AddStatus(statusDefinition, status.strength, status.remainingRounds, 0, actor.RuntimeId);
                    }
                    return actor;
                }).ToArray();
                Enemies = encounter.Enemies.SelectMany(entry => Enumerable.Repeat(entry.Enemy, entry.Count))
                    .Select((enemy, slot) => CombatantState.CreateEnemy("enemy." + slot, enemy.DisplayName.ItalianFallback,
                        slot, enemy, Balance.BattleStartEnergy, Balance.MaximumEnergy)).ToArray();
                // Only initial story gates are considered available; level checks remain native.
                Session = new CombatSession(Balance, seed, Content,
                    technique => string.IsNullOrEmpty(technique.RequiredProgressFlag) ||
                        technique == Party.FindDefinition("kaelo").Techniques[0],
                    item => Inventory.GetQuantity(item.ItemId) > 0);
                Session.Start(encounter, Allies, Enemies);
            }

            internal BattleMetric Fight(string id, string policy, int seed)
            {
                Start(id, seed);
                var metric = new BattleMetric { id = id, startHealth = Allies.Select(a => a.CurrentHealth).ToArray(),
                    startLevels = Allies.Select(a => a.Level).ToArray() };
                while (Session.Outcome == CombatOutcome.None && metric.rounds < 40)
                {
                    metric.rounds++;
                    var plannedRecovery = new HashSet<string>(StringComparer.Ordinal);
                    CombatantState actor;
                    while ((actor = Session.GetNextUnplannedPartyCombatant()) != null)
                    {
                        bool queued = false;
                        foreach (var action in Choices(actor, policy, plannedRecovery))
                            if (Session.TryQueuePlayerAction(action, out _))
                            {
                                queued = true;
                                if (action.Command == CombatCommandType.Heal || action.Command == CombatCommandType.Item)
                                    foreach (string target in action.TargetRuntimeIds) plannedRecovery.Add(target);
                                break;
                            }
                        if (!queued) throw new InvalidOperationException("No legal player action.");
                    }
                    if (!Session.PrepareRound()) throw new InvalidOperationException("Round could not be prepared.");
                    Session.BeginResolution();
                    for (int index = 0; index < Session.Timeline.Count && Session.Outcome == CombatOutcome.None; index++)
                    {
                        var action = Session.Timeline[index];
                        Observe(metric, Session.ResolveAction(action), action);
                    }
                    Observe(metric, Session.FinishRound(), null);
                }
                metric.outcome = Session.Outcome.ToString();
                if (Session.Outcome == CombatOutcome.Victory)
                {
                    var result = CombatOutcomeCommitter.Commit(Session, Session.Encounter, Party, Inventory);
                    if (!result.CommitSucceeded) throw new InvalidOperationException(result.CommitError);
                }
                metric.endHealth = Allies.Select(a => a.CurrentHealth).ToArray();
                return metric;
            }

            private IEnumerable<CombatActionSelection> Choices(CombatantState actor, string policy, HashSet<string> plannedRecovery)
            {
                var target = Enemies.Where(value => !value.IsDefeated).OrderBy(value => value.CurrentHealth)
                    .ThenBy(value => value.SlotIndex).FirstOrDefault();
                if (policy != "AttackOnly")
                {
                    var injured = Allies.Where(value => !value.IsDefeated && !plannedRecovery.Contains(value.RuntimeId))
                        .OrderBy(value => value.CurrentHealth / (float)value.MaximumHealth).FirstOrDefault();
                    if (injured != null && injured.CurrentHealth < injured.MaximumHealth * .45f && !actor.UniversalHealUsed)
                        yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Heal, new[] { injured.RuntimeId });
                    if (injured != null && injured.CurrentHealth < injured.MaximumHealth * .35f && !Session.BagCommittedThisRound &&
                        Inventory.GetQuantity("linen_bandage") > 0)
                        yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Item, new[] { injured.RuntimeId },
                            item: Inventory.FindDefinition("linen_bandage") as ConsumableItemDefinition);
                    if (Session.PreparedCharges.Any(charge => charge.ReleaseRound <= Session.RoundNumber &&
                        charge.TargetRuntimeIds.Contains(actor.RuntimeId)))
                        yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend);
                    if (policy == "SupportAware" && Session.RoundNumber == 1)
                    {
                        var first = actor.CharacterDefinition.Techniques[0];
                        if (Session.IsTechniqueAvailable(actor, first))
                        {
                            var recipient = actor.DefinitionId == "jonah" ? Allies.FirstOrDefault(a => a.DefinitionId == "kaelo" && !a.IsDefeated) : target;
                            if (recipient != null)
                                yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Technique, new[] { recipient.RuntimeId }, first);
                        }
                    }
                }
                if (target != null) yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Attack, new[] { target.RuntimeId });
                yield return new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend);
            }

            private void Observe(BattleMetric metric, CombatActionResolution resolution, CombatActionSelection action)
            {
                if (resolution.ConsumeItem)
                {
                    if (action?.Item == null || !Inventory.RemoveItem(action.Item.ItemId, 1)) metric.resourceViolations++;
                    else metric.bandagesUsed++;
                }
                if (!string.IsNullOrEmpty(resolution.ExecutedTechniqueId)) metric.moves.Add(resolution.ExecutedTechniqueId);
                foreach (var entry in resolution.Events)
                {
                    if (entry.Kind == CombatEventKind.Failed)
                    {
                        var actor = Session.FindCombatant(entry.ActorRuntimeId);
                        if (entry.Detail == "actor_unavailable" && actor?.IsDefeated == true) metric.knockoutSkips++;
                        else if (entry.Detail == "action_blocked_by_status") metric.controlSkips++;
                        else
                        {
                            metric.failedActions++;
                            metric.failureDetails.Add(entry.ActorRuntimeId + ":" + entry.Detail);
                        }
                    }
                    if (entry.Kind == CombatEventKind.Damage && Session.FindCombatant(entry.TargetRuntimeId)?.Side == CombatSide.Party)
                        metric.damageTaken += entry.Amount;
                    if (entry.Kind == CombatEventKind.Healing && Session.FindCombatant(entry.TargetRuntimeId)?.Side == CombatSide.Party)
                        metric.healing += entry.Amount;
                }
                if (Allies.Concat(Enemies).Any(a => a.Energy < 0 || a.Energy > a.MaximumEnergy || a.CurrentHealth < 0 || a.CurrentHealth > a.MaximumHealth))
                    metric.resourceViolations++;
            }

            public void Dispose() { if (Root != null) Object.DestroyImmediate(Root); }
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new MissingReferenceException(path);
    }
}
