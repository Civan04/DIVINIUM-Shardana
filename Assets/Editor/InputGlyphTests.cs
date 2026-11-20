using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class InputGlyphTests
    {
        private const string CatalogPath =
            "Assets/Resources/UI/InputGlyphCatalog.asset";
        private const string SettingsPrefabPath =
            "Assets/Prefabs/UI/SettingsMenuView.prefab";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        [TestCase("<Keyboard>/e", "e")]
        [TestCase("<Keyboard>/leftShift", "shift")]
        [TestCase("<Keyboard>/tab", "tab")]
        [TestCase("<Keyboard>/escape", "esc")]
        [TestCase("<Keyboard>/backslash", "slash")]
        [TestCase("<Mouse>/leftButton", "ml")]
        [TestCase("<Gamepad>/buttonSouth", "xa")]
        [TestCase("<Gamepad>/buttonNorth", "xy")]
        [TestCase("<Gamepad>/leftStickPress", "jlclick")]
        [TestCase("<Gamepad>/dpad/left", "dl")]
        [TestCase("<Gamepad>/start", "xmenu")]
        [TestCase("<Gamepad>/select", "share")]
        public void ControlPathsMapToExpectedGlyphNames(
            string controlPath,
            string expectedGlyph)
        {
            Assert.That(
                InputGlyphCatalog.GetGlyphNameForControlPath(controlPath),
                Is.EqualTo(expectedGlyph));
        }

        [Test]
        public void CatalogContainsEveryDefaultSettingsGlyph()
        {
            InputGlyphCatalog catalog =
                AssetDatabase.LoadAssetAtPath<InputGlyphCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Count, Is.GreaterThanOrEqualTo(100));

            string[] defaultPaths =
            {
                "<Keyboard>/w",
                "<Keyboard>/s",
                "<Keyboard>/a",
                "<Keyboard>/d",
                "<Keyboard>/escape",
                "<Keyboard>/tab",
                "<Mouse>/leftButton",
                "<Keyboard>/e",
                "<Keyboard>/leftShift",
                "<Keyboard>/1",
                "<Keyboard>/2",
                "<Gamepad>/leftStick",
                "<Gamepad>/dpad",
                "<Gamepad>/start",
                "<Gamepad>/select",
                "<Gamepad>/buttonWest",
                "<Gamepad>/buttonNorth",
                "<Gamepad>/leftStickPress",
                "<Gamepad>/dpad/left",
                "<Gamepad>/dpad/right"
            };

            for (int i = 0; i < defaultPaths.Length; i++)
            {
                Assert.That(
                    catalog.TryGetSpriteForControlPath(
                        defaultPaths[i],
                        out Sprite sprite),
                    Is.True,
                    defaultPaths[i]);
                Assert.That(sprite, Is.Not.Null, defaultPaths[i]);
            }
        }

        [Test]
        public void SharedSettingsPrefabHasConfiguredGlyphDisplays()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                SettingsPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            InputGlyphDisplay[] displays =
                prefab.GetComponentsInChildren<InputGlyphDisplay>(true)
                    .Where(glyph => glyph.GetComponentInParent<UICommandGlyph>(true) == null).ToArray();
            var view = new SerializedObject(prefab.GetComponent<SettingsMenuView>());
            int keyboardRows = view.FindProperty("references.keyboardBindingRows").arraySize;
            int controllerRows = view.FindProperty("references.controllerBindingRows").arraySize;
            Assert.That(keyboardRows, Is.EqualTo(15));
            Assert.That(controllerRows, Is.EqualTo(11));
            Assert.That(displays.Length, Is.EqualTo(keyboardRows + controllerRows + 1));
            for (int i = 0; i < displays.Length; i++)
            {
                Assert.That(displays[i].Catalog, Is.Not.Null);
                Assert.That(displays[i].IconImage, Is.Not.Null);
                Assert.That(displays[i].FallbackText, Is.Not.Null);
                Assert.That(
                    displays[i].IconImage.transform.parent,
                    Is.SameAs(displays[i].FallbackText.transform));
            }
        }

        [Test]
        public void GameplayPromptSupportsKeyboardControllerAndFallback()
        {
            var scene = EditorSceneManager.OpenPreviewScene(CheatRoomScenePath);
            try
            {
                var view = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<InteractionPromptView>(true)).Single();
                AssertPromptGlyphs(view);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void AssertPromptGlyphs(InteractionPromptView view)
        {
            Assert.That(view, Is.Not.Null);
            Assert.That(view.BindingIcon, Is.Not.Null);
            Assert.That(view.InputGlyphCatalog, Is.Not.Null);

            view.SetPrompt("<Keyboard>/e", "E", "Interact");
            Assert.That(view.BindingIcon.gameObject.activeSelf, Is.True);
            Assert.That(view.BindingIcon.sprite.name, Is.EqualTo("e"));

            view.SetPrompt(
                "<Gamepad>/buttonNorth",
                "Y",
                "Interact");
            Assert.That(view.BindingIcon.gameObject.activeSelf, Is.True);
            Assert.That(view.BindingIcon.sprite.name, Is.EqualTo("xy"));

            view.SetPrompt(
                "<FlightStick>/trigger",
                "Trigger",
                "Interact");
            Assert.That(view.BindingIcon.gameObject.activeSelf, Is.False);
            view.HidePrompt();
        }
    }
}
