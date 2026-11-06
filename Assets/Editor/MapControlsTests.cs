using System.IO;
using System.Linq;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class MapControlsTests
    {
        private GameMenuView View => AssetDatabase.LoadAssetAtPath<GameObject>(GameMenuHeaderBuilder.PrefabPath).GetComponent<GameMenuView>();

        [Test] public void DestinationsArePinnedBottomRightWithTheSameWidthAsZoom()
        {
            var view = View;
            var zoom = (RectTransform)view.mapZoomSlider.transform.parent;
            var popup = (RectTransform)view.mapDestinationsPopup.transform;
            Assert.That(zoom.anchorMin, Is.EqualTo(Vector2.one)); Assert.That(zoom.pivot, Is.EqualTo(Vector2.one));
            Assert.That(popup.anchorMin, Is.EqualTo(new Vector2(1, 0))); Assert.That(popup.pivot, Is.EqualTo(new Vector2(1, 0)));
            Assert.That(view.mapDestinationsPinned, Is.True);
            Assert.That(popup.sizeDelta.x, Is.EqualTo(zoom.sizeDelta.x));
            Assert.That(popup.anchoredPosition.y, Is.EqualTo(16));
            var panel = (RectTransform)view.mapDestinationsCloseButton.transform.parent;
            Assert.That(panel.offsetMin, Is.EqualTo(Vector2.zero)); Assert.That(panel.offsetMax, Is.EqualTo(Vector2.zero));
            Assert.That(view.mapDestinationsButton.transform.parent, Is.EqualTo(panel));
            Assert.That(view.worldMapView.transform.Find("Geographic Attribution"), Is.Null);
        }

        [Test] public void PinnedListHasNoDismissButtonOrFullMapInputBlocker()
        {
            Assert.That(View.mapDestinationsBackdropButton.enabled, Is.False);
            Assert.That(View.mapDestinationsBackdropButton.GetComponent<UnityEngine.UI.Image>().raycastTarget, Is.False);
            Assert.That(View.mapDestinationsCloseButton.gameObject.activeSelf, Is.False);
            Assert.That(View.mapDestinationsButton.transform.Find("Expand").gameObject.activeSelf, Is.False);
            Assert.That(View.mapDestinationsButton.GetComponent<UICommandGlyph>(), Is.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions").FindAction("UI/MapDestinations"), Is.Null);
        }

        [Test] public void ActiveTabUnderlineUsesTheExistingHeaderAccent()
        {
            var underline = View.tabUnderline;
            Assert.That(underline, Is.Not.Null);
            Assert.That(underline.parent.name, Is.EqualTo("Accent Line"));
            Assert.That(underline.anchorMin.x, Is.Zero); Assert.That(underline.anchorMax.x, Is.Zero);
            Assert.That(underline.pivot.x, Is.Zero);
        }

        [TestCase("MapZoomIn", "<Keyboard>/equals", "<Gamepad>/rightShoulder")]
        [TestCase("MapZoomOut", "<Keyboard>/minus", "<Gamepad>/leftShoulder")]
        public void FixedShortcutsHaveIndependentUIActionsAndNativeGlyphs(string name, string keyboard, string controller)
        {
            var source = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            var action = source.FindAction("UI/" + name, true);
            Assert.That(action.type, Is.EqualTo(InputActionType.Button));
            Assert.That(action.bindings.Select(binding => binding.path), Does.Contain(keyboard).And.Contain(controller));
            var button = name == "MapZoomIn" ? View.mapZoomInButton : View.mapZoomOutButton;
            var hint = button.GetComponent<UICommandGlyph>();
            Assert.That(hint.ActionPath, Is.EqualTo("UI/" + name)); Assert.That(hint.AlwaysVisible, Is.True);
            Assert.That(hint.Glyph.IconImage.raycastTarget, Is.False);
        }

        [TestCase("it")] [TestCase("en")]
        public void ExistingCreditsContainFullGeographicAttributionExactlyOnce(string language)
        {
            var table = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/Localization/Tables/UI_Credits/UI_Credits_" + language + ".asset");
            string body = table.GetEntry("credits.body").LocalizedValue;
            Assert.That(body, Does.Contain("Kenney").And.Contain("OpenStreetMap contributors").And.Contain("ODbL").And.Contain("Natural Earth"));
            Assert.That(body.Split(new[] { "https://www.openstreetmap.org/copyright" }, System.StringSplitOptions.None).Length, Is.EqualTo(2));
            Assert.That(body, Does.Contain("https://opendatacommons.org/licenses/odbl/1-0/").And.Contain("https://www.naturalearthdata.com/about/terms-of-use/"));
        }

        [Test] public void MigrationIsIdempotentAndDoesNotTouchSettingsOrScenes()
        {
            string settings = File.ReadAllText(SettingsLanguagePageBuilder.PrefabPath);
            string main = File.ReadAllText("Assets/Scenes/MainMenu.unity");
            string prefab = File.ReadAllText(GameMenuHeaderBuilder.PrefabPath);
            string italian = File.ReadAllText("Assets/Localization/Tables/UI_Credits/UI_Credits_it.asset");
            string english = File.ReadAllText("Assets/Localization/Tables/UI_Credits/UI_Credits_en.asset");
            MapControlsBuilder.Apply();
            Assert.That(File.ReadAllText(GameMenuHeaderBuilder.PrefabPath), Is.EqualTo(prefab));
            Assert.That(File.ReadAllText(SettingsLanguagePageBuilder.PrefabPath), Is.EqualTo(settings));
            Assert.That(File.ReadAllText("Assets/Scenes/MainMenu.unity"), Is.EqualTo(main));
            Assert.That(File.ReadAllText("Assets/Localization/Tables/UI_Credits/UI_Credits_it.asset"), Is.EqualTo(italian));
            Assert.That(File.ReadAllText("Assets/Localization/Tables/UI_Credits/UI_Credits_en.asset"), Is.EqualTo(english));
        }
    }
}
