using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsBestiaryContentBuilder
    {
        public const string ContractPath = "Docs/Design/Kit_Vene_Contratto_IT_2026_11_06.json";
        public const string Root = "Assets/GameData/Combat/Chapter01Veins";
        public const string CatalogPath = Root + "/CombatContentCatalog.asset";
        public const string LegacySlotId = "gf01_veins_maintenance_elite";
        public static readonly string[] MandatoryIds =
            { "gf01_veins_patrol", "gf01_veins_checkpoint", "gf01_veins_outlet_guard" };

        public static void BuildInIsolatedProject()
        {
            if (!CombatBalanceValidation.IsIsolatedProfile(Application.isBatchMode,
                    Application.companyName, Application.productName))
                throw new InvalidOperationException("Use the isolated verification project.");
            BuildInto(Root, Require<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset"));
            AssetDatabase.SaveAssets();
            Debug.Log("VEINS BESTIARY DATA BUILT: three profiles/moves, six encounters, no scene or legacy catalog changed.");
            EditorApplication.Exit(0);
        }

        internal static CombatContentCatalog BuildInto(string root, CombatContentCatalog campaign)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build outside Play Mode.");
            if (string.IsNullOrWhiteSpace(root) || !root.StartsWith("Assets/", StringComparison.Ordinal) || root.Contains(".."))
                throw new ArgumentException("Expected a folder below Assets.", nameof(root));
            Contract source = ReadContract();
            Preflight(root, campaign, source);
            var moves = new Dictionary<string, TechniqueDefinition>(StringComparer.Ordinal);
            foreach (Move spec in source.moves)
            {
                var move = GetOrCreate<TechniqueDefinition>(MovePath(root, spec.id));
                var hits = new List<TechniqueHitProfile>();
                if (spec.coefficient > 0)
                {
                    var hit = new TechniqueHitProfile();
                    hit.Configure(Parse<CombatScalingStat>(spec.scaling), DamageType.Physical, spec.coefficient, 100);
                    hit.ConfigureElement(Parse<CombatElement>(spec.element));
                    hits.Add(hit);
                }
                var effects = new List<TechniqueEffectProfile>();
                if (!string.IsNullOrEmpty(spec.statusId))
                {
                    var effect = new TechniqueEffectProfile();
                    effect.Configure(TechniqueEffectKind.ApplyStatus, TechniqueEffectRecipient.ActionTargets,
                        configuredDurationRounds: spec.statusRounds, configuredStatus: campaign.FindStatus(spec.statusId),
                        configuredRequiresSuccessfulHit: spec.statusRequiresHit);
                    effects.Add(effect);
                }
                move.Configure(spec.id, spec.nameIt, spec.nameIt, spec.descriptionIt, spec.descriptionIt,
                    1, spec.cost, 0, Parse<TechniqueTarget>(spec.target), hits, effects,
                    configuredAllowSelfTarget: spec.target == "Self", configuredOncePerBattle: true);
                move.ConfigureElement(Parse<CombatElement>(spec.element));
                move.ConfigurePreparation(spec.preparation, criticalAllowed: false);
                move.ConfigureSelectionRule("");
                EditorUtility.SetDirty(move);
                moves.Add(spec.id, move);
            }
            var creatures = new Dictionary<string, EnemyDefinition>(StringComparer.Ordinal);
            foreach (Creature spec in source.creatures)
            {
                var enemy = GetOrCreate<EnemyDefinition>(EnemyPath(root, spec.id));
                enemy.Configure(spec.id, spec.nameIt, spec.nameIt, spec.roleIt, spec.roleIt,
                    spec.descriptionIt, spec.descriptionIt, spec.level, CombatantNature.Unspecified,
                    DamageType.Physical, DamageType.Physical, spec.criticalChance, spec.stats,
                    Parse<EnemyAiProfile>(spec.aiProfile), new[] { moves[spec.techniqueId] },
                    spec.experience, spec.bronze, configuredElite: false, configuredStatusResistance: 0);
                enemy.ConfigureIdentity(Parse<CombatantNature>(spec.nature), Parse<CombatBodyKind>(spec.bodyKind),
                    Parse<CombatElement>(spec.element), Parse<CombatElement>(spec.basicAttackElement));
                SetMissingPortrait(enemy);
                EditorUtility.SetDirty(enemy);
                creatures.Add(spec.id, enemy);
            }
            var encounters = MandatoryIds.Select(campaign.FindEncounter).ToList();
            foreach (Encounter spec in source.encounters)
            {
                var encounter = GetOrCreate<EncounterDefinition>(EncounterPath(root, spec.assetName));
                var entry = new EncounterEnemyEntry(); entry.Configure(creatures[spec.enemyId], spec.count);
                var rewards = new List<EncounterItemReward>();
                if (!string.IsNullOrEmpty(spec.rewardItemId))
                {
                    var reward = new EncounterItemReward(); reward.Configure(spec.rewardItemId, spec.rewardQuantity);
                    rewards.Add(reward);
                }
                encounter.Configure(spec.id, spec.nameIt, spec.nameIt, "", "", "", "", new[] { entry },
                    spec.escapeAllowed, spec.escapeChance, rewards, spec.seed);
                // The reward slot keeps its ID, but must not resolve the old elite's localized title.
                encounter.DisplayName.Configure("encounter." + spec.assetName + ".name", spec.nameIt, spec.nameIt);
                encounter.Description.Configure("encounter." + spec.assetName + ".description", "", "");
                var warning = Text("encounter." + spec.id + ".veins_party", "Questo incontro richiede Kaelo e Jonah nel gruppo attivo.");
                var hints = new EncounterTutorialHints();
                if (spec.id == LegacySlotId)
                {
                    hints.chargePrepared = Text("c1.chest.swarm_prepared", "Lo sciame si prepara. Attaccher\u00e0 l'intero gruppo nel prossimo round.");
                    hints.chargeAdvice = Text("c1.chest.swarm_advice", "Puoi usare Difendi o Schiva, oppure fermare il baule prima del rilascio.");
                    hints.chargeCancelled = Text("c1.chest.swarm_cancelled", "Sciame annullato.");
                }
                encounter.ConfigurePresentation(new[] { "kaelo", "jonah" }, warning, hints);
                EditorUtility.SetDirty(encounter);
                encounters.Add(encounter);
            }
            var catalog = GetOrCreate<CombatContentCatalog>(root + "/CombatContentCatalog.asset");
            catalog.Configure(campaign.Statuses, encounters.SelectMany(value => value.Enemies)
                .Select(value => value.Enemy).Distinct().ToArray(), encounters);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        internal static Contract ReadContract()
        {
            var result = JsonUtility.FromJson<Contract>(File.ReadAllText(ContractPath));
            if (result == null || result.schemaVersion != 1 || result.creatures?.Length != 3 || result.moves?.Length != 3 ||
                result.encounters?.Length != 3 || result.dryChest == null || result.legacySlot == null)
                throw new InvalidDataException("Incomplete Veins bestiary contract.");
            return result;
        }

        private static void Preflight(string root, CombatContentCatalog campaign, Contract source)
        {
            if (campaign == null || !campaign.IsValid(out string error))
                throw new InvalidDataException("Missing or invalid campaign catalog.");
            if (Require<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile)
                    .Sample(PlayerSpriteDirection.Front, false, false, 0) == null)
                throw new InvalidDataException("Missing neutral portrait.");
            foreach (string id in MandatoryIds)
                if (campaign.FindEncounter(id) == null) throw new InvalidDataException("Missing mandatory encounter: " + id);
            if (source.creatures.Select(value => value.id).Distinct().Count() != 3 ||
                source.moves.Select(value => value.id).Distinct().Count() != 3 ||
                source.encounters.Select(value => value.id).Distinct().Count() != 3)
                throw new InvalidDataException("Duplicate bestiary IDs.");
            foreach (Creature spec in source.creatures)
            {
                if (Parse<CombatantNature>(spec.nature) != CombatantNature.Unspecified || spec.stats.maxHealth <= 0 ||
                    spec.level < 1 || spec.level > 3 || spec.experience < 0 || spec.bronze < 0 ||
                    !source.moves.Any(move => move.id == spec.techniqueId)) throw new InvalidDataException("Invalid creature: " + spec.id);
                Parse<CombatBodyKind>(spec.bodyKind); Parse<CombatElement>(spec.element);
                Parse<CombatElement>(spec.basicAttackElement); Parse<EnemyAiProfile>(spec.aiProfile);
                CheckPath<EnemyDefinition>(EnemyPath(root, spec.id), value => value.EnemyId == spec.id);
            }
            foreach (Move spec in source.moves)
            {
                if (spec.cost < 0 || spec.cost > 100 || spec.coefficient < 0 || spec.statusRounds < 0 ||
                    !string.IsNullOrEmpty(spec.statusId) && campaign.FindStatus(spec.statusId) == null)
                    throw new InvalidDataException("Invalid move: " + spec.id);
                Parse<CombatElement>(spec.element); Parse<CombatScalingStat>(spec.scaling); Parse<TechniqueTarget>(spec.target);
                CheckPath<TechniqueDefinition>(MovePath(root, spec.id), value => value.TechniqueId == spec.id);
            }
            foreach (Encounter spec in source.encounters)
            {
                if (!source.creatures.Any(value => value.id == spec.enemyId) || spec.count < 1 || spec.count > 4)
                    throw new InvalidDataException("Invalid encounter: " + spec.id);
                CheckPath<EncounterDefinition>(EncounterPath(root, spec.assetName), value => value.EncounterId == spec.id);
            }
            if (source.legacySlot.encounterId != LegacySlotId || source.legacySlot.worldEncounterId != LegacySlotId ||
                source.encounters.Single(value => value.id == LegacySlotId).rewardItemId != "white_fragment")
                throw new InvalidDataException("The replacement must retain the existing optional reward identity.");
            CheckPath<CombatContentCatalog>(root + "/CombatContentCatalog.asset", _ => true);
        }

        internal static string MovePath(string root, string id) => root + "/Techniques/" + id.Replace('.', '_') + ".asset";
        internal static string EnemyPath(string root, string id) => root + "/Enemies/" + id + ".asset";
        internal static string EncounterPath(string root, string name) => root + "/Encounters/" + name + ".asset";
        private static T Parse<T>(string value) where T : struct => Enum.TryParse(value, out T result) && Enum.IsDefined(typeof(T), result)
            ? result : throw new InvalidDataException("Invalid " + typeof(T).Name + ": " + value);
        private static LocalizedGameText Text(string key, string line)
        { var text = new LocalizedGameText(); text.Configure(key, line, line); return text; }
        private static void SetMissingPortrait(EnemyDefinition enemy)
        {
            var serialized = new SerializedObject(enemy);
            var portrait = serialized.FindProperty("portrait");
            if (portrait.objectReferenceValue != null) return;
            portrait.objectReferenceValue = Require<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile)
                .Sample(PlayerSpriteDirection.Front, false, false, 0);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static T Require<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new MissingReferenceException("Missing asset: " + path);
        private static void CheckPath<T>(string path, Func<T, bool> matches) where T : Object
        {
            Object asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null && !File.Exists(path)) return;
            if (!(asset is T typed) || !matches(typed) || EditorUtility.IsDirty(asset))
                throw new InvalidDataException("Asset ownership or pending-edit conflict: " + path);
        }
        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string[] parts = folder.Split('/'); string current = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                    current = next;
                }
            }
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        [Serializable] internal sealed class Contract
        { public int schemaVersion; public Creature[] creatures; public Move[] moves; public Encounter[] encounters; public Chest dryChest; public LegacySlot legacySlot; }
        [Serializable] internal sealed class Creature
        {
            public string id, nameIt, roleIt, descriptionIt, nature, bodyKind, element, basicAttackElement, aiProfile, techniqueId;
            public int level, experience, bronze; public float criticalChance; public CombatStatBlock stats;
        }
        [Serializable] internal sealed class Move
        {
            public string id, nameIt, descriptionIt, element, target, scaling, statusId;
            public int cost, statusRounds; public float coefficient; public bool statusRequiresHit, preparation;
        }
        [Serializable] internal sealed class Encounter
        {
            public string id, assetName, nameIt, enemyId, rewardItemId; public int count, rewardQuantity, seed;
            public bool escapeAllowed; public float escapeChance;
        }
        [Serializable] internal sealed class Chest { public string pickupId, itemId; public int quantity, bronze; public bool criticalPickup; }
        [Serializable] internal sealed class LegacySlot { public string encounterId, worldEncounterId; }
    }
}
