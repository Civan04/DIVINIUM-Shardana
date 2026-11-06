using System;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class MapOcclusionPlayModeChecks
    {
        public static void VerifyCells()
        {
            var map = Object.FindFirstObjectByType<MapSystemController>();
            var body = map.Player.GetComponent<CharacterController>();
            var originalPosition = map.Player.position;
            string originalBits = map.ExportDiscovery();
            var gate = Object.FindObjectsByType<MapSightSurface>(FindObjectsSortMode.None)
                .Where(value => value.name.StartsWith("CellsGate2")).OrderBy(value => value.transform.position.x).First();
            var data = new SerializedObject(gate);
            var blocks = data.FindProperty("blocksSight");
            bool originalBlocks = blocks.boolValue;
            bool enabledBody = body.enabled;
            try
            {
                body.enabled = false;
                map.Player.position = new Vector3(0, .01f, -3.5f); Physics.SyncTransforms();
                map.ClearDiscovery(false); map.RevealAt(map.Player.position); map.RefreshFogNow();
                var neighbour = new Vector3(4, 0, -3.5f);
                var corridor = new Vector3(0, 0, .2f);
                Require(!map.IsWorldPositionDiscovered(neighbour) && Alpha(map, neighbour) > .9f,
                    "Cells revealed the neighbouring room through the solid side wall.");
                Require(map.IsWorldPositionDiscovered(corridor) && Alpha(map, corridor) < .05f,
                    "The physically solid grate blocked the open sightline to the corridor.");
                blocks.boolValue = true; data.ApplyModifiedPropertiesWithoutUndo(); map.RefreshFogNow();
                Require(map.IsWorldPositionDiscovered(corridor) && Alpha(map, corridor) > .4f,
                    "An occluded explored location remained currently visible or lost its memory.");
                var saved = new GameSaveData();
                var participant = map.GetComponent<MapDiscoverySaveComponent>();
                participant.CaptureSave(saved); string explored = map.ExportDiscovery();
                map.ClearDiscovery(false); participant.RestoreSave(saved);
                Require(map.ExportDiscovery() == explored, "Occlusion broke the discovery save roundtrip.");
                var texture = map.FogTexture;
                map.SetFullMapMode(true); map.RefreshFogNow();
                Require(map.FogTexture == texture && Alpha(map, neighbour) > .9f && Alpha(map, corridor) > .4f,
                    "Full map and minimap disagree about sight/memory.");
                map.SetFullMapMode(false);
                Debug.Log("MAP OCCLUSION CELLS PASSED: actual walls/grates, unexplored versus remembered fog, sight refresh, shared full-map texture and save roundtrip; physical collision unchanged.");
            }
            finally
            {
                blocks.boolValue = originalBlocks; data.ApplyModifiedPropertiesWithoutUndo();
                map.SetFullMapMode(false); map.Player.position = originalPosition; body.enabled = enabledBody;
                Physics.SyncTransforms(); map.ImportDiscovery(originalBits, map.AreaDefinition.FogResolution); map.RefreshFogNow();
            }
        }

        private static float Alpha(MapSystemController map, Vector3 world)
        {
            var uv = map.AreaDefinition.WorldToNormalized(world);
            int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * map.FogTexture.width), 0, map.FogTexture.width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(uv.y * map.FogTexture.height), 0, map.FogTexture.height - 1);
            return map.FogTexture.GetPixel(x, y).a;
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
