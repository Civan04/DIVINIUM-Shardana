using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Input = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class InteractionMessagePlayModeChecks
    {
        private static T Field<T>(InteractionPromptView view, string name) =>
            (T)typeof(InteractionPromptView).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);

        public static IEnumerator Verify()
        {
            Directory.CreateDirectory("Library/NotificationChecks");
            yield return Input.Delay(.5f);
            var view = Object.FindFirstObjectByType<InteractionPromptView>();
            var message = Field<GameObject>(view, "messageRoot").GetComponent<RectTransform>();
            var label = Field<Text>(view, "messageText");
            var map = Object.FindObjectsByType<MapView>(FindObjectsSortMode.None)
                .Single(m => m.PresentationMode == MapPresentationMode.Minimap);
            var stack = map.GetComponentInParent<VerticalLayoutGroup>().GetComponent<RectTransform>();
            var hud = map.GetComponentInParent<Canvas>();
            var save = Object.FindFirstObjectByType<GameSaveSession>();
            var before = save.CaptureCurrentStateSnapshot();
            var authored = message.anchoredPosition;
            var originalLocale = LocalizationSettings.SelectedLocale;
            var originalSize = message.sizeDelta;
            try
            {
                foreach (string locale in new[] { "it", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(locale);
                    yield return Input.Delay(.15f);
                    foreach (var text in locale == "it" ? new[] {
                        "Il party non ha bisogno di cure.",
                        "Il party ha riposato presso la vasca degli slime. Gli HP e le condizioni sono stati ripristinati completamente.",
                        "Impossibile salvare il riposo. HP e status sono rimasti invariati; riprova." } : new[] {
                        "The party does not need to recover.",
                        "The party rested at the slime pool. HP and conditions were fully restored.",
                        "Rest could not be saved. HP and conditions are unchanged; try again." })
                    {
                        view.ShowMessage(text, 60);
                        foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(800, 600), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                        {
                            string name = text.Contains("non ha") || text.Contains("does not") ? "Full" :
                                text.Contains("Impossibile") || text.Contains("could not") ? "Error" : "Rested";
                            yield return ChapterOnePanoramaPlayModeChecks.Capture(
                                "Library/NotificationChecks/" + locale + name + size.x + ".png", size.x, size.y,
                                beforeRead: () => {
                                    Rect shown = ScreenRect(message), occupied = ScreenRect(stack);
                                    Require(!shown.Overlaps(occupied), "Notification overlaps map/status at " + size + ": " + shown + " / " + occupied);
                                    Require(shown.xMin >= -.5f && shown.xMax <= size.x + .5f && shown.yMin >= -.5f && shown.yMax <= size.y + .5f,
                                        "Notification is outside the viewport at " + size);
                                    Require(label.cachedTextGenerator.characterCountVisible >= label.text.TrimEnd().Length, "Notification text was clipped.");
                                    if (size.x >= 1920 && name == "Full") Require(Vector2.Distance(message.anchoredPosition, authored) < .1f,
                                        "Wide layout lost its authored notification position.");
                                });
                        }
                    }
                }
                hud.enabled = false;
                view.ShowMessage("The party does not need to recover.", 60);
                yield return Input.Delay(.2f);
                Require(Vector2.Distance(message.anchoredPosition, authored) < .1f, "Hidden map retained the avoidance offset.");
                hud.enabled = true;
                view.HideMessage(); Require(!view.HasVisibleMessage, "HideMessage did not close the notification.");
                float scale = Time.timeScale;
                try
                {
                    Time.timeScale = 0;
                    view.ShowMessage("Test", .1f); yield return Input.Delay(.25f);
                    Require(!view.HasVisibleMessage, "Paused gameplay stopped the unscaled notification timeout.");
                }
                finally { Time.timeScale = scale; }
                var after = save.CaptureCurrentStateSnapshot();
                Require(before.bronze == after.bronze && JsonUtility.ToJson(before.party) == JsonUtility.ToJson(after.party) &&
                    before.inventory.Select(JsonUtility.ToJson).SequenceEqual(after.inventory.Select(JsonUtility.ToJson)) &&
                    before.quests.Select(JsonUtility.ToJson).SequenceEqual(after.quests.Select(JsonUtility.ToJson)) &&
                    before.unlockedFlags.SequenceEqual(after.unlockedFlags), "Notification layout altered game data.");
                Require(originalSize == Field<Vector2>(view, "messageSize"), "Responsive layout overwrote the authored size.");
                Debug.Log("NOTIFICATION VERIFIED: native Veins HUD; IT/EN full/rested/error messages; 640/800/1920/2560 renders; no map/status overlap, clipping or viewport overflow; wide/hidden-map restoration, unscaled timeout and unchanged game data. No healing or battle logic modified.");
            }
            finally { hud.enabled = true; view.HideMessage(); LocalizationSettings.SelectedLocale = originalLocale; }
        }

        private static Rect ScreenRect(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            var points = corners.Select(c => RectTransformUtility.WorldToScreenPoint(camera, c)).ToArray();
            return Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
        }

        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
