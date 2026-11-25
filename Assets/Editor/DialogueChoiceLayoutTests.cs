using System.Linq;
using DiviniumShardana.Dialogue;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public sealed class DialogueChoiceLayoutTests
    {
        [TestCase(640, 360)]
        [TestCase(640, 480)]
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(3440, 1440)]
        public void ChapterOneChoicesStayAboveThePanelAndReadableInBothLanguages(int width, int height)
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/DialogueSystem.prefab"));
            var cameraRoot = new GameObject("Choice layout camera", typeof(Camera));
            var target = new RenderTexture(width, height, 24);
            try
            {
                var camera = cameraRoot.GetComponent<Camera>(); camera.targetTexture = target;
                var view = root.GetComponentInChildren<DialogueView>(true);
                var canvas = view.Canvas; var scaler = canvas.GetComponent<CanvasScaler>(); scaler.enabled = false;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = camera.nearClipPlane + .01f;
                canvas.scaleFactor = Mathf.Pow(2, Mathf.Lerp(Mathf.Log((float)width / scaler.referenceResolution.x, 2), Mathf.Log((float)height / scaler.referenceResolution.y, 2), scaler.matchWidthOrHeight));
                view.SetVisibleImmediate(true); view.SetPresentation(DialoguePresentationMode.Standard, null); view.SetLogVisible(false, "Log", "Back", "");
                var conversations = AssetDatabase.FindAssets("t:DialogueAsset", new[] { "Assets/Dialogue/Chapter01/Data" })
                    .Select(g => AssetDatabase.LoadAssetAtPath<DialogueAsset>(AssetDatabase.GUIDToAssetPath(g)));
                int checkedChoices = 0;
                foreach (var node in conversations.SelectMany(a => a.Nodes).Where(n => n.type == DialogueNodeType.Choice && n.choices.Count > 0))
                for (int language = 0; language < 2; language++)
                {
                    view.ShowChoices(node.choices.Count);
                    for (int i = 0; i < node.choices.Count; i++)
                        view.Choices[i].Bind(i, language == 0 ? node.choices[i].text.ItalianFallback : node.choices[i].text.EnglishFallback, null, null);
                    view.SetDialogueText("Kaelo", ""); Canvas.ForceUpdateCanvases();
                    var frame = new Vector3[4]; view.SubtitleBackground.rectTransform.GetWorldCorners(frame);
                    float top = frame.Max(p => p.y);
                    for (int i = 0; i < node.choices.Count; i++)
                    {
                        var choice = view.Choices[i]; choice.GetComponent<RectTransform>().GetWorldCorners(frame);
                        Assert.That(frame.Min(p => p.y), Is.GreaterThan(top), node.nodeId + " choice intersects dialogue panel");
                        var label = choice.Label;
                        Assert.That(label.fontSize * canvas.scaleFactor, Is.GreaterThanOrEqualTo(13.99f));
                        Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1), node.nodeId + ": " + label.text);
                        checkedChoices++;
                    }
                }
                Assert.That(checkedChoices, Is.GreaterThan(0));
                view.HideChoices(); view.SetDialogueText("Jonah", "Ordinary dialogue."); Canvas.ForceUpdateCanvases();
                var panel = view.SubtitleBackground.rectTransform;
                Assert.That(panel.anchorMax.y, Is.EqualTo(width < 960 || height < 600 ? .64f : .36f).Within(.001));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(cameraRoot); target.Release(); Object.DestroyImmediate(target); }
        }
    }
}
