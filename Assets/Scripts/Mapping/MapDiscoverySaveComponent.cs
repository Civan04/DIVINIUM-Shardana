using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    [RequireComponent(typeof(MapSystemController))]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Presentation, 10)]
    public sealed class MapDiscoverySaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        [Serializable]
        private sealed class DiscoveryPayload
        {
            public int version = 1;
            public int resolution;
            public string discoveredBits;
        }

        private const string KeyPrefix = "map.discovery.";

        [SerializeField] private MapSystemController controller;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<MapSystemController>();
            }
        }

        public void Configure(MapSystemController configuredController)
        {
            controller = configuredController;
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (controller?.AreaDefinition == null || saveData == null)
            {
                return;
            }

            saveData.customData ??= new List<SaveKeyValue>();
            if(ArenaMapDiscoveryMigration.Applies(controller.AreaDefinition))ArenaMapDiscoveryMigration.Mark(saveData);
            string key = BuildKey(controller.AreaDefinition.AreaId);
            saveData.customData.RemoveAll(entry => entry != null && entry.key == key);
            var payload = new DiscoveryPayload
            {
                resolution = controller.AreaDefinition.FogResolution,
                discoveredBits = controller.ExportDiscovery()
            };
            saveData.customData.Add(new SaveKeyValue
            {
                key = key,
                value = JsonUtility.ToJson(payload)
            });
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (controller?.AreaDefinition == null || saveData?.customData == null)
            {
                return;
            }

            string key = BuildKey(controller.AreaDefinition.AreaId);
            SaveKeyValue entry = saveData.customData.Find(item => item != null && item.key == key);
            if (entry == null || string.IsNullOrEmpty(entry.value))
            {
                return;
            }

            try
            {
                DiscoveryPayload payload = JsonUtility.FromJson<DiscoveryPayload>(entry.value);
                if (payload != null)
                {
                    bool migrate=ArenaMapDiscoveryMigration.Applies(controller.AreaDefinition)&&!ArenaMapDiscoveryMigration.IsMarked(saveData);
                    string bits=migrate?ArenaMapDiscoveryMigration.Remap(payload.discoveredBits,payload.resolution,controller.AreaDefinition.FogResolution):payload.discoveredBits;
                    int resolution=migrate?controller.AreaDefinition.FogResolution:payload.resolution;
                    if(bits!=null&&controller.ImportDiscovery(bits,resolution)&&migrate){payload.discoveredBits=bits;payload.resolution=resolution;entry.value=JsonUtility.ToJson(payload);ArenaMapDiscoveryMigration.Mark(saveData);}
                }
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning("Could not restore map discovery data: " + exception.Message, this);
            }
        }

        private static string BuildKey(string areaId)
        {
            return KeyPrefix + (string.IsNullOrWhiteSpace(areaId) ? "unknown" : areaId);
        }
    }
}
