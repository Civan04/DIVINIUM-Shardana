using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.World
{
    [CreateAssetMenu(
        menuName = "DIVINIUM/World/City Catalog",
        fileName = "CityCatalog")]
    public sealed class CityCatalog : ScriptableObject
    {
        [SerializeField] private List<CityDefinition> cities =
            new List<CityDefinition>();

        public IReadOnlyList<CityDefinition> Cities => cities;

        public void Configure(IReadOnlyList<CityDefinition> configuredCities)
        {
            cities = configuredCities != null
                ? new List<CityDefinition>(configuredCities)
                : new List<CityDefinition>();
            cities.Sort(CompareProgression);
        }

        public CityDefinition Find(string cityId)
        {
            if (string.IsNullOrWhiteSpace(cityId))
            {
                return null;
            }

            for (int i = 0; i < cities.Count; i++)
            {
                CityDefinition city = cities[i];
                if (city != null &&
                    string.Equals(
                        city.CityId,
                        cityId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return city;
                }
            }
            return null;
        }

        public bool IsValid(out string error)
        {
            if (cities == null || cities.Count == 0)
            {
                error = "City catalog is empty.";
                return false;
            }

            var ids = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            var tiers = new HashSet<int>();
            var ordered = new List<CityDefinition>(cities);
            ordered.Sort(CompareProgression);

            CityDefinition previous = null;
            for (int i = 0; i < ordered.Count; i++)
            {
                CityDefinition city = ordered[i];
                if (city == null)
                {
                    error =
                        "City catalog contains an empty definition.";
                    return false;
                }
                if (!city.IsValid(out string cityError))
                {
                    error = "Invalid city " + city.CityId + ": " +
                        cityError;
                    return false;
                }
                if (!ids.Add(city.CityId))
                {
                    error = "Duplicate city ID: " + city.CityId;
                    return false;
                }
                if (!tiers.Add(city.ProgressionTier))
                {
                    error = "Duplicate city progression tier: " +
                        city.ProgressionTier + ".";
                    return false;
                }
                if (previous != null &&
                    !HasStrictlyExpandedStock(
                        previous,
                        city,
                        out string stockError))
                {
                    error = stockError;
                    return false;
                }
                previous = city;
            }

            error = string.Empty;
            return true;
        }

        private static bool HasStrictlyExpandedStock(
            CityDefinition previous,
            CityDefinition current,
            out string error)
        {
            var currentItems = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < current.Shop.Stock.Count; i++)
            {
                currentItems.Add(current.Shop.Stock[i].Item.ItemId);
            }

            for (int i = 0; i < previous.Shop.Stock.Count; i++)
            {
                string previousItemId =
                    previous.Shop.Stock[i].Item.ItemId;
                if (!currentItems.Contains(previousItemId))
                {
                    error = "Shop in " + current.CityId +
                        " does not retain earlier item " +
                        previousItemId + ".";
                    return false;
                }
            }
            if (current.Shop.Stock.Count <= previous.Shop.Stock.Count)
            {
                error = "Shop in " + current.CityId +
                    " must add stock beyond " + previous.CityId + ".";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static int CompareProgression(
            CityDefinition left,
            CityDefinition right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }
            if (left == null)
            {
                return 1;
            }
            if (right == null)
            {
                return -1;
            }
            return left.ProgressionTier.CompareTo(
                right.ProgressionTier);
        }
    }
}
