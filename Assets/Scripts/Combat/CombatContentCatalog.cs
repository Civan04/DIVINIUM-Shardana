using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [CreateAssetMenu(
        menuName = "DIVINIUM/Combat/Content Catalog",
        fileName = "CombatContentCatalog")]
    public sealed class CombatContentCatalog : ScriptableObject
    {
        [SerializeField] private List<StatusDefinition> statuses =
            new List<StatusDefinition>();
        [SerializeField] private List<EnemyDefinition> enemies =
            new List<EnemyDefinition>();
        [SerializeField] private List<EncounterDefinition> encounters =
            new List<EncounterDefinition>();

        public IReadOnlyList<StatusDefinition> Statuses => statuses;
        public IReadOnlyList<EnemyDefinition> Enemies => enemies;
        public IReadOnlyList<EncounterDefinition> Encounters => encounters;

        public StatusDefinition FindStatus(string statusId)
        {
            return FindById(
                statuses,
                statusId,
                status => status != null ? status.StatusId : string.Empty);
        }

        public EnemyDefinition FindEnemy(string enemyId)
        {
            return FindById(
                enemies,
                enemyId,
                enemy => enemy != null ? enemy.EnemyId : string.Empty);
        }

        public EncounterDefinition FindEncounter(string encounterId)
        {
            return FindById(
                encounters,
                encounterId,
                encounter => encounter != null
                    ? encounter.EncounterId
                    : string.Empty);
        }

        public void Configure(
            IReadOnlyList<StatusDefinition> configuredStatuses,
            IReadOnlyList<EnemyDefinition> configuredEnemies,
            IReadOnlyList<EncounterDefinition> configuredEncounters)
        {
            statuses = Copy(configuredStatuses);
            enemies = Copy(configuredEnemies);
            encounters = Copy(configuredEncounters);
        }

        public bool IsValid(out string error)
        {
            if (!ValidateUnique(
                    statuses,
                    status => status != null
                        ? status.StatusId
                        : string.Empty,
                    "status",
                    out error) ||
                !ValidateUnique(
                    enemies,
                    enemy => enemy != null
                        ? enemy.EnemyId
                        : string.Empty,
                    "enemy",
                    out error) ||
                !ValidateUnique(
                    encounters,
                    encounter => encounter != null
                        ? encounter.EncounterId
                        : string.Empty,
                    "encounter",
                    out error))
            {
                return false;
            }

            for (int i = 0; i < encounters.Count; i++)
            {
                if (!encounters[i].IsValid(out error))
                {
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }

        private static T FindById<T>(
            IReadOnlyList<T> source,
            string id,
            Func<T, string> getId)
            where T : UnityEngine.Object
        {
            if (source == null || string.IsNullOrWhiteSpace(id))
            {
                return null;
            }
            for (int i = 0; i < source.Count; i++)
            {
                T item = source[i];
                if (item != null &&
                    string.Equals(
                        getId(item),
                        id,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }
            return null;
        }

        private static List<T> Copy<T>(IReadOnlyList<T> source)
        {
            var result = new List<T>();
            if (source == null)
            {
                return result;
            }
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] != null)
                {
                    result.Add(source[i]);
                }
            }
            return result;
        }

        private static bool ValidateUnique<T>(
            IReadOnlyList<T> source,
            Func<T, string> getId,
            string label,
            out string error)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < source.Count; i++)
            {
                T item = source[i];
                string id = item != null ? getId(item)?.Trim() : string.Empty;
                if (string.IsNullOrEmpty(id))
                {
                    error = "Combat content contains an empty " + label + ".";
                    return false;
                }
                if (!ids.Add(id))
                {
                    error = "Duplicate " + label + " ID: " + id;
                    return false;
                }
            }
            error = string.Empty;
            return true;
        }

        private void OnValidate()
        {
            statuses ??= new List<StatusDefinition>();
            enemies ??= new List<EnemyDefinition>();
            encounters ??= new List<EncounterDefinition>();
            statuses.RemoveAll(status => status == null);
            enemies.RemoveAll(enemy => enemy == null);
            encounters.RemoveAll(encounter => encounter == null);
        }
    }
}
