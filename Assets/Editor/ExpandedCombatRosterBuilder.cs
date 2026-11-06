using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ExpandedCombatRosterBuilder
    {
        public const string ContractPath = "Docs/Design/Kit_Mancanti_Rebirth_Contratto_IT_2026_11_04.json";
        public const string DataRoot = "Assets/GameData";
        public const string PreviewFolder = "/Combat/Previews/ExpandedRoster";
        internal static readonly string[] LegacyIds = { "kaelo", "jonah", "arua", "silar", "tiria" };
        internal static readonly string[] NewIds = { "soria", "coren", "meris" };

        [MenuItem("DIVINIUM/Combat/Build Expanded Roster (Explicit)")]
        public static void Build()
        {
            BuildInto(DataRoot,
                Require<CharacterCatalog>(DataRoot + "/Characters/CharacterCatalog.asset"),
                Require<CombatContentCatalog>(DataRoot + "/Combat/CombatContentCatalog.asset"));
            Debug.Log("Expanded roster built explicitly: 3 companions, 20 techniques, 2 isolated leader previews. No encounters or recruitment authored.");
        }

        // The isolated root/catalog overload lets Edit Mode tests avoid campaign writes.
        internal static void BuildInto(string root, CharacterCatalog characters, CombatContentCatalog campaign)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build the roster outside Play Mode.");
            if (string.IsNullOrEmpty(root) || !root.StartsWith("Assets/", StringComparison.Ordinal) || root.Contains(".."))
                throw new ArgumentException("Use an asset folder below Assets.", nameof(root));
            Contract source = ReadContract();
            Preflight(root, characters, campaign, source);
            var moves = new Dictionary<string, TechniqueDefinition>(StringComparer.Ordinal);
            foreach (MoveSpec spec in source.techniques)
            {
                var move = GetOrCreate<TechniqueDefinition>(TechniquePath(root, spec.id));
                Update(move, () =>
                {
                    var text = MoveText(spec.id);
                    int slot = Array.IndexOf(source.techniques.Where(t => t.ownerId == spec.ownerId).ToArray(), spec);
                    int unlock = NewIds.Contains(spec.ownerId) ? source.editorRoster.unlockLevels[slot] : 1;
                    move.Configure(spec.id, text[0], spec.nameIt, text[1], text[2], unlock, spec.energyCost,
                        spec.initiativePriority, Parse<TechniqueTarget>(spec.target),
                        spec.hits.Select(hit => MakeHit(hit, source.hitDefaults)).ToArray(),
                        spec.effects.Select(effect => MakeEffect(effect, campaign)).ToArray(),
                        spec.allowSelfTarget, spec.oncePerBattle, source.editorRoster.requiredProgressFlag);
                    move.ConfigureElement(Parse<CombatElement>(spec.element));
                    move.ConfigurePreparation(spec.requiresPreparation, spec.allowCritical);
                    move.ConfigureSelectionRule(spec.selectionRule);
                });
                moves.Add(spec.id, move);
            }

            var additions = new List<CharacterDefinition>();
            foreach (string id in NewIds)
            {
                OwnerSpec owner = source.owners.Single(o => o.id == id);
                CompanionSpec stats = source.editorRoster.companions.Single(c => c.id == id);
                var character = GetOrCreate<CharacterDefinition>(root + "/Characters/" + id + ".asset");
                Update(character, () =>
                {
                    string roleIt = id == "soria" ? "Guaritrice" : id == "coren" ? "Tank" : "Attaccante";
                    string[] description = CharacterText(id);
                    character.Configure(id, owner.nameIt, owner.nameIt, owner.role, roleIt,
                        description[0], description[1], Parse<CharacterRole>(owner.role), Parse<CombatantNature>(owner.nature),
                        DamageType.Physical, owner.baseCriticalChance, source.editorRoster.minimumJoinLevel,
                        stats.levelOne, stats.levelThirty, OwnerMoves(source, moves, id));
                    character.ConfigureIdentity(Parse<CombatantNature>(owner.nature), Parse<CombatBodyKind>(owner.bodyKind),
                        Parse<CombatElement>(owner.element), Parse<CombatElement>(owner.basicAttackElement));
                    character.ConfigureHighLevelStats(stats.levelHundred);
                    SetMissingPortrait(character);
                });
                additions.Add(character);
            }

            foreach (string id in LegacyIds)
            {
                CharacterDefinition character = characters.Find(id);
                bool custom = new SerializedObject(character).FindProperty("useCustomLevelHundredStats").boolValue;
                var previousAutomatic = CombatStatBlock.Interpolate(character.LevelOneStats, character.LevelThirtyStats, 100);
                if (custom && !character.CalculateStats(100).Equals(previousAutomatic)) continue;
                var endpoint = previousAutomatic;
                endpoint.defense = Mathf.Max(character.LevelThirtyStats.defense, Mathf.RoundToInt(character.LevelThirtyStats.defense * 1.4f));
                Update(character, () => character.ConfigureHighLevelStats(endpoint));
            }
            Update(characters, () => characters.Configure(characters.Characters.Concat(additions)
                .Distinct().ToArray()));

            var previews = new List<EnemyDefinition>();
            foreach (LeaderSpec spec in source.editorRoster.leaderPreviews)
            {
                OwnerSpec owner = source.owners.Single(o => o.id == spec.ownerId);
                var enemy = GetOrCreate<EnemyDefinition>(root + PreviewFolder + "/" + spec.enemyId + ".asset");
                Update(enemy, () =>
                {
                    enemy.Configure(spec.enemyId, owner.nameIt + " (Preview)", owner.nameIt + " (Anteprima)",
                        owner.role, owner.role == "Support" ? "Supporto" : "Attaccante",
                        "Isolated kit preview, not a campaign encounter or a certified boss balance profile.",
                        "Anteprima isolata del kit, non incontro di campagna o profilo boss bilanciato e certificato.",
                        spec.level, Parse<CombatantNature>(owner.nature), DamageType.Physical, DamageType.Physical,
                        owner.baseCriticalChance, spec.stats, Parse<EnemyAiProfile>(spec.aiProfile),
                        OwnerMoves(source, moves, spec.ownerId), spec.experienceReward, spec.bronzeReward,
                        spec.elite, spec.statusResistance);
                    enemy.ConfigureIdentity(Parse<CombatantNature>(owner.nature), Parse<CombatBodyKind>(owner.bodyKind),
                        Parse<CombatElement>(owner.element), Parse<CombatElement>(owner.basicAttackElement));
                    SetMissingPortrait(enemy);
                });
                previews.Add(enemy);
            }
            var previewCatalog = GetOrCreate<CombatContentCatalog>(root + PreviewFolder + "/CombatContentCatalog.asset");
            // Content catalogs own statuses/enemies/encounters, not a global technique list.
            Update(previewCatalog, () => previewCatalog.Configure(campaign.Statuses, previews, Array.Empty<EncounterDefinition>()));
        }

        internal static Contract ReadContract()
        {
            var contract = JsonUtility.FromJson<Contract>(File.ReadAllText(ContractPath));
            if (contract == null || contract.schemaVersion != 1 || contract.editorRoster == null)
                throw new InvalidDataException("Missing supported expanded-roster contract.");
            // These omission defaults are deliberately pinned. Fail if the schema changes instead of silently remapping it.
            var t = contract.techniqueDefaults; var h = contract.hitDefaults; var e = contract.effectDefaults;
            if (t == null || t.initiativePriority != 0 || t.allowSelfTarget || t.oncePerBattle || t.requiresPreparation || t.allowCritical ||
                h == null || h.damageType != "Physical" || h.baseAccuracy != 100 || h.infallible || h.defenseIgnorePercent != 0 ||
                !string.IsNullOrEmpty(h.conditionalStatusId) || h.conditionalDamagePercent != 0 || h.conditionalDefenseIgnorePercent != 0 ||
                h.consumeConditionalStatus || h.criticalWhenConditionalStatus || e == null || e.recipient != "ActionTargets" ||
                e.primaryValue != 0 || e.secondaryValue != 0 || e.durationRounds != 0 || e.requiresSuccessfulHit || e.requiresConditionalHit || e.excludeActor)
                throw new InvalidDataException("Unsupported kit defaults; update the explicit mapping before building.");
            return contract;
        }

        internal static string TechniquePath(string root, string id) =>
            root + (id.StartsWith("marbas.", StringComparison.Ordinal) || id.StartsWith("vepar.", StringComparison.Ordinal)
                ? PreviewFolder + "/Techniques/" : "/Combat/Techniques/") + id.Replace('.', '_') + ".asset";

        private static TechniqueDefinition[] OwnerMoves(Contract source, Dictionary<string, TechniqueDefinition> moves, string id) =>
            source.techniques.Where(t => t.ownerId == id).Select(t => moves[t.id]).ToArray();

        private static TechniqueHitProfile MakeHit(HitSpec spec, HitSpec defaults)
        {
            var hit = new TechniqueHitProfile();
            hit.Configure(Parse<CombatScalingStat>(spec.scalingStat), Parse<DamageType>(spec.damageType ?? defaults.damageType),
                spec.coefficient, spec.baseAccuracy == 0 ? defaults.baseAccuracy : spec.baseAccuracy, spec.infallible,
                spec.defenseIgnorePercent, spec.conditionalStatusId ?? defaults.conditionalStatusId,
                spec.conditionalDamagePercent, spec.conditionalDefenseIgnorePercent, spec.consumeConditionalStatus,
                spec.criticalWhenConditionalStatus);
            hit.ConfigureElement(Parse<CombatElement>(spec.element));
            return hit;
        }

        private static TechniqueEffectProfile MakeEffect(EffectSpec spec, CombatContentCatalog catalog)
        {
            var effect = new TechniqueEffectProfile();
            effect.Configure(Parse<TechniqueEffectKind>(spec.kind), Parse<TechniqueEffectRecipient>(spec.recipient ?? "ActionTargets"),
                spec.primaryValue, spec.secondaryValue, spec.durationRounds,
                Parse<CombatModifierKind>(spec.modifierKind ?? "AttackPercent"),
                string.IsNullOrEmpty(spec.statusId) ? null : catalog.FindStatus(spec.statusId),
                spec.requiresSuccessfulHit, spec.requiresConditionalHit, spec.excludeActor);
            return effect;
        }

        private static void Preflight(string root, CharacterCatalog characters, CombatContentCatalog campaign, Contract source)
        {
            if (characters == null || campaign == null) throw new MissingReferenceException("Provide both catalogs.");
            if (!characters.IsValid(out string error)) throw new InvalidDataException(error);
            if (source.owners == null || source.owners.Length != 5 || source.techniques == null || source.techniques.Length != 20 ||
                source.techniques.Select(t => t.id).Distinct().Count() != 20 ||
                !source.editorRoster.unlockLevels.SequenceEqual(new[] { 1, 7, 14, 22 }) || source.editorRoster.minimumJoinLevel != 1 ||
                !string.IsNullOrEmpty(source.editorRoster.requiredProgressFlag))
                throw new InvalidDataException("Expected five kits, twenty moves, join 1 and unlocks 1/7/14/22.");
            CheckClean(characters);
            foreach (string id in LegacyIds)
            {
                var character = characters.Find(id);
                if (character == null) throw new MissingReferenceException("Missing existing companion: " + id);
                CheckClean(character);
            }
            foreach (string id in NewIds)
            {
                var spec = source.editorRoster.companions.Single(c => c.id == id && !c.existing);
                if (spec.levelOne.maxHealth < 1 || spec.levelThirty.maxHealth < spec.levelOne.maxHealth ||
                    spec.levelHundred.maxHealth < spec.levelThirty.maxHealth)
                    throw new InvalidDataException("Invalid companion growth: " + id);
                string path = root + "/Characters/" + id + ".asset";
                CheckPath<CharacterDefinition>(path, c => c.CharacterId == id);
                if (characters.Find(id) != null && AssetDatabase.GetAssetPath(characters.Find(id)) != path)
                    throw new InvalidDataException("A different companion asset already owns ID " + id);
            }
            foreach (OwnerSpec owner in source.owners)
            {
                Parse<CharacterRole>(owner.role); Parse<CombatantNature>(owner.nature); Parse<CombatBodyKind>(owner.bodyKind);
                Parse<CombatElement>(owner.element); Parse<CombatElement>(owner.basicAttackElement);
                if (source.techniques.Count(t => t.ownerId == owner.id) != 4)
                    throw new InvalidDataException("Expected four moves for " + owner.id);
            }
            foreach (MoveSpec move in source.techniques)
            {
                MoveText(move.id);
                if (string.IsNullOrEmpty(move.selectionRule) || move.hits == null || move.effects == null)
                    throw new InvalidDataException("Incomplete move " + move.id);
                Parse<TechniqueTarget>(move.target); Parse<CombatElement>(move.element);
                foreach (var hit in move.hits) MakeHit(hit, source.hitDefaults);
                foreach (var effect in move.effects)
                {
                    if (!string.IsNullOrEmpty(effect.statusId) && campaign.FindStatus(effect.statusId) == null)
                        throw new MissingReferenceException("Missing reused status: " + effect.statusId);
                    MakeEffect(effect, campaign);
                }
                CheckPath<TechniqueDefinition>(TechniquePath(root, move.id), t => t.TechniqueId == move.id);
            }
            foreach (LeaderSpec leader in source.editorRoster.leaderPreviews)
            {
                Parse<EnemyAiProfile>(leader.aiProfile);
                CheckPath<EnemyDefinition>(root + PreviewFolder + "/" + leader.enemyId + ".asset", e => e.EnemyId == leader.enemyId);
            }
            CheckPath<CombatContentCatalog>(root + PreviewFolder + "/CombatContentCatalog.asset", _ => true);
            Require<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile);
        }

        private static void CheckClean(Object asset)
        {
            if (EditorUtility.IsDirty(asset))
                throw new InvalidOperationException("Save pending edits before building: " + AssetDatabase.GetAssetPath(asset));
        }

        private static void CheckPath<T>(string path, Func<T, bool> matches) where T : Object
        {
            Object asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null && !File.Exists(path)) return;
            if (!(asset is T typed) || !matches(typed)) throw new InvalidDataException("Asset ownership conflict: " + path);
            CheckClean(asset);
        }

        private static T Require<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new MissingReferenceException("Missing asset: " + path);

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void Update(Object asset, Action configure)
        {
            string before = EditorJsonUtility.ToJson(asset);
            configure();
            if (EditorJsonUtility.ToJson(asset) == before) return;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        private static void SetMissingPortrait(Object asset)
        {
            var serialized = new SerializedObject(asset);
            var portrait = serialized.FindProperty("portrait");
            if (portrait.objectReferenceValue != null) return;
            portrait.objectReferenceValue = Require<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile)
                .Sample(PlayerSpriteDirection.Front, false, false, 0);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Parse<T>(string value) where T : struct =>
            Enum.TryParse(value, out T result) && Enum.IsDefined(typeof(T), result) ? result
                : throw new InvalidDataException("Unknown " + typeof(T).Name + ": " + value);

        private static string[] CharacterText(string id)
        {
            switch (id)
            {
                case "soria": return new[] { "Coastal rescuer: immediate healing and a single rescue, with Air resonance.", "Soccorritrice costiera: cure immediate e un singolo salvataggio, risonanza Aria." };
                case "coren": return new[] { "A human-demonic guardian of the hearth: collective protection and Fire resonance.", "Guardiano umano-demoniaco del focolare: protezioni collettive e risonanza Fuoco." };
                case "meris": return new[] { "A human-demonic attacker: physical pressure, wounds and Water strikes.", "Attaccante umano-demoniaco: pressione fisica, ferite e colpi d'Acqua." };
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
        }

        private static string[] MoveText(string id)
        {
            switch (id)
            {
                case "soria.shore_aid": return new[] { "Shore Aid", "Heal a conscious wounded ally, including self, for 22% of their maximum HP + 0.9 TEC.", "Cura un alleato cosciente ferito, inclusa S\u00f2ria: 22% HP massimi + 0,9 TEC." };
                case "soria.wave_of_relief": return new[] { "Breath of Relief", "Heal each conscious active ally for 12% maximum HP + 0.6 TEC. No revival or cleansing.", "Cura ogni alleato attivo cosciente: 12% HP massimi + 0,6 TEC. Non rianima o purifica." };
                case "soria.rescue_grip": return new[] { "Rescue Grip", "Once per battle, revive another KO ally at 50% maximum HP, rounded up. Keep remaining Energy; no restored action. If already revived at payment, the cost and use are spent without healing or retargeting.", "Una volta per battaglia, rianima un altro alleato KO al 50% HP massimi, per eccesso. Conserva Energia residua; nessuna azione ripristinata. Se gi\u00e0 rianimato al pagamento, costo e uso consumati senza cura o cambio bersaglio." };
                case "soria.safe_landing": return new[] { "Safe Landing", "For each conscious active ally, remove one common negative effect first, then heal 30% maximum HP + 0.9 TEC. No revival or control cleansing.", "Per ogni alleato attivo cosciente, prima rimuove un malus comune, poi cura 30% HP massimi + 0,9 TEC. Non rianima o rimuove controlli." };
                case "coren.rooted_blow": return new[] { "Ember Blow", "One Fire hit at 1.0 ATK. The caster gains Defense +25% for two rounds even if the hit misses.", "Un colpo Fuoco da 1,0 ATK. L'autore ottiene Difesa +25% per due round anche se manca." };
                case "coren.herd_shelter": return new[] { "Hearth Shelter", "Each conscious active ally gains a two-round barrier: 12% maximum HP + 0.3 TEC. Barriers do not add together.", "Ogni alleato attivo cosciente riceve una barriera per due round: 12% HP massimi + 0,3 TEC. Le barriere non si sommano." };
                case "coren.hold_the_line": return new[] { "Circle of Embers", "Conscious active allies take 20% less damage for two rounds. No damage transfer or provoke.", "Gli alleati attivi coscienti subiscono il 20% di danni in meno per due round. Nessun trasferimento o provocazione." };
                case "coren.last_bastion": return new[] { "Last Bastion", "Once per battle, each conscious active ally gains a two-round barrier of 30% maximum HP + 0.6 TEC and Clarity against the next compatible control. Does not remove existing controls.", "Una volta per battaglia, ogni alleato attivo cosciente riceve barriera 30% HP massimi + 0,6 TEC e Lucidit\u00e0 per due round contro il prossimo controllo compatibile. Non rimuove controlli esistenti." };
                case "meris.surf_slash": return new[] { "Surf Slash", "One physical non-elemental hit at 1.3 ATK. On hit, attempt Bleeding for two rounds; normal compatibility and resistance apply.", "Un colpo fisico non elementale da 1,3 ATK. Se colpisce tenta Sanguinamento per due round, rispettando compatibilit\u00e0 e resistenze." };
                case "meris.breaker_impact": return new[] { "Breaker Impact", "One Water hit at 1.15 ATK against each conscious active enemy.", "Un colpo Acqua da 1,15 ATK per ogni nemico attivo cosciente." };
                case "meris.open_wound": return new[] { "Open Wound", "One physical non-elemental hit at 2.1 ATK. Against a Bleeding target, +25% damage and consume Bleeding only after a successful hit.", "Un colpo fisico non elementale da 2,1 ATK. Contro un bersaglio Sanguinante: danno +25% e consumo di Sanguinamento solo dopo un colpo riuscito." };
                case "meris.cutting_tide": return new[] { "Cutting Tide", "One Water hit at 2.0 ATK per conscious active enemy. On each hit, attempt Reduced Healing for two rounds (-35% healing received).", "Un colpo Acqua da 2,0 ATK per nemico attivo cosciente. Su ogni colpito tenta Cure Ridotte per due round (-35% cure ricevute)." };
                case "marbas.modellers_incision": return new[] { "Modeller's Incision", "One Philotes hit at 1.35 TEC against one conscious enemy. Critical hits allowed; no effect on souls.", "Un colpo Philotes da 1,35 TEC su un nemico cosciente. Critico consentito; nessun effetto sulle anime." };
                case "marbas.living_binding": return new[] { "Living Binding", "Attempt Bound for two rounds against one eligible enemy. No damage or extra accuracy roll; normal status resistance and negation apply.", "Tenta Legato per due round su un nemico eleggibile. Nessun danno o tiro precisione extra; restano resistenze e negazioni dello status." };
                case "marbas.forced_mending": return new[] { "Forced Mending", "Once per battle, heal one conscious wounded organic ally, including self, for 20% maximum HP. No revival or construct repair.", "Una volta per battaglia, cura un alleato organico cosciente ferito, incluso l'autore, per il 20% HP massimi. Non rianima o ripara costrutti." };
                case "marbas.armoured_form": return new[] { "Armoured Form", "Gain a personal barrier of 20% maximum HP for two rounds. No change to nature, body or affinities.", "Riceve una barriera personale del 20% HP massimi per due round. Non cambia natura, corpo o affinit\u00e0." };
                case "vepar.undertow_cut": return new[] { "Undertow Cut", "One physical non-elemental hit at 1.25 ATK. On hit, attempt Bleeding for two rounds.", "Un colpo fisico non elementale da 1,25 ATK. Se colpisce tenta Sanguinamento per due round." };
                case "vepar.tainted_waters": return new[] { "Tainted Waters", "One Neikos hit at 1.0 TEC per conscious active enemy. On each hit, attempt Reduced Healing for two rounds.", "Un colpo Neikos da 1,0 TEC per nemico attivo cosciente. Su ogni colpito tenta Cure Ridotte per due round." };
                case "vepar.grasping_seabed": return new[] { "Grasping Seabed", "Attempt Bound for one round against one eligible enemy. No damage or extra accuracy roll; normal status resistance applies.", "Tenta Legato per un round su un nemico eleggibile. Nessun danno o tiro precisione extra; restano le resistenze allo status." };
                case "vepar.shipwreck_surge": return new[] { "Shipwreck Surge", "Once per battle, pay 60 Energy to prepare. Next round, use the normal action to release one Water hit at 1.8 TEC on the fixed targets still valid, without a second cost or critical hits. Interrupted preparation is not refunded; no replacement targets.", "Una volta per battaglia, paga 60 Energia alla preparazione. Nel round successivo usa l'azione ordinaria per un colpo Acqua da 1,8 TEC sui bersagli fissati ancora validi, senza secondo costo o critici. Interruzione senza rimborso; nessun nuovo bersaglio." };
                default: throw new InvalidDataException("Unreviewed technique ID: " + id);
            }
        }

#pragma warning disable 0649
        [Serializable] internal sealed class Contract
        {
            public int schemaVersion;
            public MoveSpec techniqueDefaults;
            public HitSpec hitDefaults;
            public EffectSpec effectDefaults;
            public OwnerSpec[] owners;
            public MoveSpec[] techniques;
            public RosterSpec editorRoster;
        }
        [Serializable] internal sealed class OwnerSpec
        {
            public string id, nameIt, side, role, nature, bodyKind, element, basicAttackElement;
            public float baseCriticalChance;
        }
        [Serializable] internal sealed class RosterSpec
        {
            public int minimumJoinLevel;
            public int[] unlockLevels;
            public string requiredProgressFlag;
            public CompanionSpec[] companions;
            public LeaderSpec[] leaderPreviews;
        }
        [Serializable] internal sealed class CompanionSpec
        {
            public string id;
            public bool existing;
            public CombatStatBlock levelOne, levelThirty, levelHundred;
        }
        [Serializable] internal sealed class LeaderSpec
        {
            public string ownerId, enemyId, aiProfile;
            public int level, experienceReward, bronzeReward;
            public bool elite;
            public float statusResistance;
            public CombatStatBlock stats;
        }
        [Serializable] internal sealed class MoveSpec
        {
            public string id, ownerId, nameIt, element, target, selectionRule;
            public int energyCost, initiativePriority;
            public bool allowSelfTarget, oncePerBattle, requiresPreparation, allowCritical;
            public HitSpec[] hits;
            public EffectSpec[] effects;
        }
        [Serializable] internal sealed class HitSpec
        {
            public string scalingStat, damageType, element, conditionalStatusId;
            public int baseAccuracy;
            public float coefficient, defenseIgnorePercent, conditionalDamagePercent, conditionalDefenseIgnorePercent;
            public bool infallible, consumeConditionalStatus, criticalWhenConditionalStatus;
        }
        [Serializable] internal sealed class EffectSpec
        {
            public string kind, recipient, modifierKind, statusId;
            public float primaryValue, secondaryValue;
            public int durationRounds;
            public bool requiresSuccessfulHit, requiresConditionalHit, excludeActor;
        }
#pragma warning restore 0649
    }
}
