using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CompleteUiVisualIdentityTests
    {
        private const string ThemePath =
            "Assets/Art/UI/DiviniumUiTheme.asset";

        private static readonly string[] ThemedPrefabPaths =
        {
            "Assets/Prefabs/UI/GameMenuView.prefab",
            "Assets/Prefabs/UI/CombatView.prefab",
            "Assets/Prefabs/UI/DialogueSystem.prefab",
            "Assets/Prefabs/UI/GameOverView.prefab",
            "Assets/Prefabs/UI/ShopView.prefab",
            "Assets/Resources/UI/CheatConsole.prefab",
            "Assets/Resources/UI/InvestigationBoard.prefab",
            "Assets/Resources/UI/NarrativeSlideshow.prefab",
            "Assets/Prefabs/Gameplay/WorldEnvironment.prefab"
        };

        [Test]
        public void GameplayPrefabsShareThemeAndTypography()
        {
            DiviniumUiTheme theme =
                AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>(ThemePath);
            Assert.That(theme, Is.Not.Null);
            Assert.That(theme.MenuFont, Is.Not.Null);
            Assert.That(theme.BodyFont, Is.Not.Null);

            for (int i = 0; i < ThemedPrefabPaths.Length; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    ThemedPrefabPaths[i]);
                Assert.That(
                    prefab,
                    Is.Not.Null,
                    "Missing prefab: " + ThemedPrefabPaths[i]);

                DiviniumUiThemeContext context =
                    prefab.GetComponent<DiviniumUiThemeContext>();
                Assert.That(
                    context,
                    Is.Not.Null,
                    "Missing theme context: " + ThemedPrefabPaths[i]);
                Assert.That(context.Theme, Is.SameAs(theme));

                Text[] texts = prefab.GetComponentsInChildren<Text>(true);
                for (int j = 0; j < texts.Length; j++)
                {
                    Assert.That(
                        texts[j].font == theme.MenuFont ||
                        texts[j].font == theme.BodyFont,
                        Is.True,
                        "Unexpected font on " +
                        ThemedPrefabPaths[i] + "/" + texts[j].name);
                    Assert.That(
                        IsLegacyCyan(texts[j].color),
                        Is.False,
                        "Legacy cyan text remains on " +
                        ThemedPrefabPaths[i] + "/" + texts[j].name);
                }

                Image[] images = prefab.GetComponentsInChildren<Image>(true);
                for (int j = 0; j < images.Length; j++)
                {
                    Assert.That(
                        IsLegacyCyan(images[j].color),
                        Is.False,
                        "Legacy cyan image remains on " +
                        ThemedPrefabPaths[i] + "/" + images[j].name);
                }
            }
        }

        [Test]
        public void SelectionVisualsAndMissingHoverAudioAreConfigured()
        {
            AssertSelectionCount(
                "Assets/Prefabs/UI/GameMenuView.prefab",
                12);
            AssertSelectionCount(
                "Assets/Prefabs/UI/CombatView.prefab",
                6);
            AssertSelectionCount(
                "Assets/Prefabs/UI/DialogueSystem.prefab",
                4); // Choices and log-close retain selection feedback; shortcuts have no button chrome.
            AssertSelectionCount(
                "Assets/Prefabs/UI/GameOverView.prefab",
                3);
            AssertSelectionCount(
                "Assets/Prefabs/UI/ShopView.prefab",
                3);
            AssertSelectionCount(
                "Assets/Resources/UI/InvestigationBoard.prefab",
                3);
            AssertSelectionCount(
                "Assets/Resources/UI/NarrativeSlideshow.prefab",
                0); // Narrative controls are unframed; no selection accent is required.

            AssertHoverCount(
                "Assets/Prefabs/UI/CombatView.prefab",
                5);
            AssertHoverCount(
                "Assets/Prefabs/UI/DialogueSystem.prefab",
                5);
            AssertHoverCount(
                "Assets/Prefabs/UI/GameOverView.prefab",
                3);
            AssertHoverCount(
                "Assets/Prefabs/UI/ShopView.prefab",
                4);
            AssertHoverCount(
                "Assets/Resources/UI/InvestigationBoard.prefab",
                3);
            AssertHoverCount(
                "Assets/Resources/UI/NarrativeSlideshow.prefab",
                2);
        }

        private static void AssertSelectionCount(
            string path,
            int minimum)
        {
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(path);
            MenuSelectionVisual[] visuals =
                prefab.GetComponentsInChildren<MenuSelectionVisual>(true);
            Assert.That(visuals.Length, Is.GreaterThanOrEqualTo(minimum));
            for (int i = 0; i < visuals.Length; i++)
            {
                Assert.That(
                    visuals[i].HasCoreReferences,
                    Is.True,
                    "Incomplete selection visual in " + path);
            }
        }

        private static void AssertHoverCount(string path, int minimum)
        {
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(path);
            UISelectableAudioFeedback[] feedback =
                prefab.GetComponentsInChildren<UISelectableAudioFeedback>(true);
            Assert.That(feedback.Length, Is.GreaterThanOrEqualTo(minimum));
        }

        private static bool IsLegacyCyan(Color color)
        {
            return Mathf.Abs(color.r - 0.04f) < 0.025f &&
                Mathf.Abs(color.g - 0.66f) < 0.04f &&
                Mathf.Abs(color.b - 0.68f) < 0.04f &&
                color.a > 0.05f;
        }
    }
}
