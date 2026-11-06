using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class SharedPanelSurfaceTests
    {
        [Test] public void SceneMigrationCannotPersistUnrelatedGameplayNormalization()
        {
            string header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n";
            string original = header + "--- !u!114 &1\nMonoBehaviour:\n  quests: [original]\n" +
                "--- !u!224 &2\nRectTransform:\n  m_Children: []\n";
            string serialized = header + "--- !u!114 &1\nMonoBehaviour:\n  quests: [normalized]\n" +
                "--- !u!224 &2\nRectTransform:\n  m_Children: [{fileID: 3}]\n" +
                "--- !u!1 &3\nGameObject:\n  m_Name: Dialogue Frame\n";
            string result = MapPreludePanelsBuilder.PreserveNonUiSceneRecords(original, serialized);
            Assert.That(result, Does.Contain("quests: [original]"));
            Assert.That(result, Does.Not.Contain("normalized"));
            Assert.That(result, Does.Contain("m_Children: [{fileID: 3}]"));
            Assert.That(result, Does.Contain("m_Name: Dialogue Frame"));
        }
        [Test] public void PanelMigrationPreservesGeometryFontsAndInteraction()
        {
            var root = new GameObject("Root", typeof(RectTransform));
            try
            {
                var panel = new GameObject("Pause Frame", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
                panel.transform.SetParent(root.transform, false);
                var rect = (RectTransform)panel.transform;
                rect.anchorMin = new Vector2(.2f, .1f); rect.anchorMax = new Vector2(.8f, .9f);
                var image = panel.GetComponent<Image>(); image.color = DiviniumUiPalette.DefaultSlate;
                var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                label.transform.SetParent(panel.transform, false); label.fontSize = 29; label.text = "Custom text";
                var min = rect.anchorMin; var max = rect.anchorMax; var size = rect.sizeDelta;
                Assert.That(MapPreludePanelsBuilder.StylePanels(root), Is.True);
                Assert.That(image.color, Is.EqualTo(DiviniumUiPalette.DefaultAbyss));
                Assert.That(rect.anchorMin, Is.EqualTo(min)); Assert.That(rect.anchorMax, Is.EqualTo(max));
                Assert.That(rect.sizeDelta, Is.EqualTo(size)); Assert.That(label.fontSize, Is.EqualTo(29));
                Assert.That(label.text, Is.EqualTo("Custom text")); Assert.That(image.raycastTarget, Is.True);
                var frame = panel.transform.Find("Dialogue Frame");
                Assert.That(frame, Is.Not.Null);
                Assert.That(frame.GetComponent<LayoutElement>().ignoreLayout, Is.True);
                foreach (var edge in frame.GetComponentsInChildren<Image>()) Assert.That(edge.raycastTarget, Is.False);
                Assert.That(MapPreludePanelsBuilder.StylePanels(root), Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void ControlsAndBlackCurtainsAreNotPaintedAsPanels()
        {
            var root = new GameObject("Root", typeof(RectTransform));
            try
            {
                var control = new GameObject("Button Frame", typeof(RectTransform), typeof(Image), typeof(Button));
                control.transform.SetParent(root.transform, false);
                control.GetComponent<Image>().color = DiviniumUiPalette.DefaultSlate;
                var curtain = new GameObject("Curtain", typeof(RectTransform), typeof(Image));
                curtain.transform.SetParent(root.transform, false); curtain.GetComponent<Image>().color = Color.black;
                Assert.That(MapPreludePanelsBuilder.StylePanels(root), Is.False);
                Assert.That(control.GetComponent<Image>().color, Is.EqualTo(DiviniumUiPalette.DefaultSlate));
                Assert.That(curtain.GetComponent<Image>().color, Is.EqualTo(Color.black));
                Assert.That(control.transform.childCount, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void IllustrationVeilsAreNotConvertedIntoOpaqueThemePanels()
        {
            var root = new GameObject("Illustration fixture", typeof(RectTransform));
            try
            {
                var veil = new GameObject("Image Veil", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                veil.transform.SetParent(root.transform, false);
                var original = new Color(.002f, .005f, .008f, .48f);
                veil.color = original;
                Assert.That(MapPreludePanelsBuilder.StylePanels(root), Is.False);
                Assert.That(veil.color, Is.EqualTo(original));
                Assert.That(veil.transform.childCount, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void SceneOwnedNeutralHudPlatesAlsoUseTheDialogueSurface()
        {
            var root = new GameObject("Map Status Stack", typeof(RectTransform));
            try
            {
                foreach (string name in new[] { "Status", "Interaction Prompt", "Message" })
                {
                    var plate = new GameObject(name, typeof(RectTransform), typeof(Image));
                    plate.transform.SetParent(root.transform, false);
                    plate.GetComponent<Image>().color = new Color(.18f, .16f, .14f, .94f);
                }
                Assert.That(MapPreludePanelsBuilder.StylePanels(root), Is.True);
                foreach (Transform plate in root.transform)
                    Assert.That(plate.GetComponent<Image>().color,
                        Is.EqualTo(DiviniumUiPalette.WithAlpha(DiviniumUiPalette.DefaultAbyss, .94f)));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
