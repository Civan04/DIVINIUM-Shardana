using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;
using Object = UnityEngine.Object;
using Input = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsMapPlayModeChecks
    {
        private static MapSystemController Map => MapSystemController.Instance;
        private static GameSaveSession Save => Object.FindFirstObjectByType<GameSaveSession>();
        private static PlayerMotor Player => Object.FindFirstObjectByType<PlayerMotor>();
        private static readonly Vector3 RoomCenter = new Vector3(-22, 0, -23);

        public static IEnumerator Verify()
        {
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-22, -27.5f));
            yield return Input.Delay(.6f);
            var discovery = Map.ExportDiscovery();
            var main = Camera.main;
            float mainNear = main.nearClipPlane;
            int mainMask = main.cullingMask;
            AssertRoomHidden();

            Color32[] roof;
            Map.AreaDefinition.ConfigureIndoorCutaway(false);
            try
            {
                Map.RefreshFogNow();
                yield return Input.Delay(.2f);
                roof = CaptureMap("MapRoofBefore.png");
            }
            finally { Map.AreaDefinition.ConfigureIndoorCutaway(true); Map.RefreshFogNow(); }
            yield return Input.Delay(.2f);
            var interior = CaptureMap("MapInteriorAfter.png");
            int changed = roof.Zip(interior, (a, b) =>
                Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 15 ? 1 : 0).Sum();
            Require(changed > 500, "Cutaway did not change rendered map pixels.");
            Require(Map.ExportDiscovery() == discovery, "Presentation changed the exploration bitset.");
            AssertSlice();
            Require(main.nearClipPlane == mainNear && main.cullingMask == mainMask,
                "Map cutaway changed the gameplay camera.");
            var channel = new Vector3(-22, 0, -30.75f);
            Require(Physics.Raycast(channel + Vector3.up * 8, Vector3.down, out var roofHit, 12,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && roofHit.point.y > 3,
                "Real gallery roof/collider is missing.");
            Require(Physics.Raycast(channel + Vector3.up * 2.5f, Vector3.down, out var bedHit, 6,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && bedHit.point.y < -.6f,
                "Cutaway cannot expose the channel bed.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("MapGallery1920.png", 1920, 1080);
            yield return ZoneScreens("MapZoneBefore");
            yield return Reload();
            AssertRoomHidden();

            yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.FirstDiscoveryId);
            Require(Outline().activeSelf, "Perception did not enable its intended world outlines.");
            Require(!Map.IsWorldPositionDiscovered(RoomCenter), "Perception revealed unexplored room contents on the map.");
            yield return VeinsFirstGalleryPlayModeChecks.OpenFirstSeal();
            yield return Input.Delay(.4f);
            Require(Map.IsWorldPositionDiscovered(RoomCenter), "Entering the service room did not explore it.");
            Require(FogAt(RoomCenter).a == 0, "Room remains fogged while standing inside it.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("MapServiceRoom1920.png", 1920, 1080);
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-26, -23));
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-26, -28));
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-22, -28));
            yield return Input.Delay(.4f);
            byte exploredAlpha = FogAt(RoomCenter).a;
            Require(exploredAlpha > 0 && exploredAlpha < 255 && Map.IsWorldPositionDiscovered(RoomCenter),
                "Previously visited room was forgotten or remains currently visible through a wall.");
            yield return Reload();
            Require(Map.IsWorldPositionDiscovered(RoomCenter) && FogAt(RoomCenter).a == exploredAlpha,
                "Reload changed explored-room history/opacity.");
            yield return ZoneScreens("MapZoneExplored");
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-15, -28));
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-15, -22));
            yield return Input.Delay(.3f);
            AssertSlice();
            Require(Player.transform.position.y < -1, "Native descent did not reach the lower floor.");
            Debug.Log("VEINS MAP VERIFIED: " + changed + " changed roof/interior pixels; opaque unseen room; discovery bits unchanged by rendering; native Perception/access; explored fog persisted; gameplay camera/roof colliders unchanged; lower-floor slice.");
        }

        private static void AssertRoomHidden()
        {
            Map.RefreshFogNow();
            Require(!Outline().activeSelf, "Service-room outline is active before Perception.");
            Require(!Map.IsWorldPositionDiscovered(RoomCenter), "Fresh native path reveals the room through its wall.");
            var uv = Map.AreaDefinition.WorldToNormalized(RoomCenter);
            Require(FogAt(RoomCenter).a == 255 && Map.FogTexture.GetPixelBilinear(uv.x, uv.y).a > .999f,
                "Unseen room is still faintly visible, including filtered fog.");
        }

        private static GameObject Outline() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,
            FindObjectsSortMode.None).Single(t => t.name == "Contorni del vano di servizio").gameObject;

        private static Color32 FogAt(Vector3 point)
        {
            Vector2 uv = Map.AreaDefinition.WorldToNormalized(point);
            return Map.FogTexture.GetPixel(Mathf.Clamp((int)(uv.x * Map.FogTexture.width), 0, Map.FogTexture.width - 1),
                Mathf.Clamp((int)(uv.y * Map.FogTexture.height), 0, Map.FogTexture.height - 1));
        }

        private static void AssertSlice()
        {
            Map.RefreshFogNow();
            float ceiling = Map.MapCamera.transform.position.y - Map.MapCamera.nearClipPlane;
            Require(Mathf.Abs(ceiling - Player.transform.position.y - 2.5f) < .01f,
                "Map slice does not follow the player's floor.");
        }

        private static IEnumerator ZoneScreens(string name)
        {
            var menu = Object.FindFirstObjectByType<GameMenuController>();
            menu.OpenGameMenu();
            yield return Input.Delay(.6f);
            menu.ShowWorldMap(false);
            Map.SetFullMapZoom(.92f);
            Map.FocusFullMapOn(Player.transform.position);
            yield return Input.Delay(.3f);
            Require(Map.IsFullMapMode, "Zone map did not open.");
            AssertSlice();
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(640, 480), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture(name + size.x + ".png", size.x, size.y);
            menu.CloseGameMenu();
            yield return Input.Delay(.6f);
        }

        private static Color32[] CaptureMap(string name)
        {
            var previous = RenderTexture.active;
            var texture = new Texture2D(Map.MapTexture.width, Map.MapTexture.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = Map.MapTexture;
                texture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                texture.Apply();
                var pixels = texture.GetPixels32();
                Require(pixels.Select(p => ((int)p.r << 16) | ((int)p.g << 8) | p.b).Distinct().Take(40).Count() == 40,
                    "Map render is blank.");
                File.WriteAllBytes(Path.GetFullPath(name), texture.EncodeToPNG());
                return pixels;
            }
            finally { RenderTexture.active = previous; Object.DestroyImmediate(texture); }
        }

        private static IEnumerator Reload()
        {
            Require(Save.SaveNow(), "Map checkpoint save failed.");
            var before = Save;
            var data = GameSaveManager.Load(Save.ActiveSlotIndex);
            LoadingScreen.LoadScene(data.sceneName);
            yield return Input.Wait(() => Save != before && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading,
                "Map reload failed.", 30);
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            yield return Input.Delay(.3f);
            var after = Save.CaptureCurrentStateSnapshot();
            Require(data.bronze == after.bronze && JsonUtility.ToJson(data.party) == JsonUtility.ToJson(after.party) &&
                data.inventory.Select(v => JsonUtility.ToJson(v)).SequenceEqual(after.inventory.Select(v => JsonUtility.ToJson(v))) &&
                data.customData.All(e => ChapterOneIntegralPlayModeChecks.CustomDataPreserved(e,
                    after.customData.Find(v => v.key == e.key))), "Map reload changed saved gameplay data.");
        }

        private static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }
    }
}
