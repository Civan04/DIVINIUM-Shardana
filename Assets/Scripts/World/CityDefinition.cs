using DiviniumShardana.Economy;
using DiviniumShardana.GameData;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.World
{
    [CreateAssetMenu(
        menuName = "DIVINIUM/World/City Definition",
        fileName = "City")]
    public sealed class CityDefinition : ScriptableObject
    {
        [SerializeField] private string cityId;
        [SerializeField, Min(1)] private int progressionTier = 1;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private string allianceProgressFlag;
        [SerializeField] private ShopDefinition shop;

        public string CityId => cityId;
        public int ProgressionTier => Mathf.Max(1, progressionTier);
        public LocalizedGameText DisplayName => displayName;
        public string AllianceProgressFlag => allianceProgressFlag;
        public ShopDefinition Shop => shop;

        public void Configure(
            string configuredId,
            int configuredProgressionTier,
            string englishName,
            string italianName,
            string configuredAllianceProgressFlag,
            ShopDefinition configuredShop)
        {
            cityId = NormalizeId(configuredId);
            progressionTier = Mathf.Max(1, configuredProgressionTier);
            displayName.Configure(
                "city." + cityId + ".name",
                englishName,
                italianName);
            allianceProgressFlag =
                NormalizeId(configuredAllianceProgressFlag);
            shop = configuredShop;
        }

        public bool IsAllied(GameProgressSaveComponent progress)
        {
            return progress != null &&
                !string.IsNullOrWhiteSpace(allianceProgressFlag) &&
                progress.HasFlag(allianceProgressFlag);
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(cityId))
            {
                error = "City ID is empty.";
                return false;
            }
            if (progressionTier < 1)
            {
                error = "City progression tier must be at least one.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(allianceProgressFlag))
            {
                error = "City alliance progress flag is empty.";
                return false;
            }
            if (shop == null)
            {
                error = "City shop is missing.";
                return false;
            }
            if (!shop.IsValid(out string shopError))
            {
                error = "City shop is invalid: " + shopError;
                return false;
            }

            error = string.Empty;
            return true;
        }

        private void OnValidate()
        {
            cityId = NormalizeId(cityId);
            progressionTier = Mathf.Max(1, progressionTier);
            allianceProgressFlag = NormalizeId(allianceProgressFlag);
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }
}
