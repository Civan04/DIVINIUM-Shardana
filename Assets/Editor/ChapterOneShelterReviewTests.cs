using System.Linq;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneShelterReviewTests
    {
        [Test]
        public void NightIsAnAutomaticEmptyCutOnlyAfterTheEveningDialogue()
        {
            var sequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(ChapterOneShelterContentBuilder.SequenceFolder + "SaDomuFirstEvening.asset");
            Assert.That(sequence.Slideshow.TimedBlackout, Is.True);
            Assert.That(sequence.IsValid(out var error), Is.True, error);
            Assert.That(sequence.Prerequisites.Conditions.Any(c => c.Kind == StoryConditionKind.DialogueCompleted &&
                c.Key == ChapterOneContentBuilder.SaDomuEveningDialogueId), Is.True);
            var evening = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + "SaDomuEvening.asset");
            Assert.That(evening.Nodes.SelectMany(n => n.events), Is.Empty);
        }

        [TestCase(640, 360)]
        [TestCase(1280, 720)]
        [TestCase(2560, 1080)]
        public void TimedBlackoutCoversTheViewportWithoutAnEmptyDialogueFrame(int width, int height)
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab"));
            var cameraObject = new GameObject("Blackout canvas fixture", typeof(Camera));
            var texture = new RenderTexture(width, height, 24);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                var camera = cameraObject.GetComponent<Camera>();
                camera.targetTexture = texture; camera.cullingMask = 1 << 5;
                foreach (var node in root.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = 5;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.magenta;
                var view = root.GetComponent<NarrativeSlideshowView>();
                view.canvas.GetComponent<CanvasScaler>().enabled = false;
                view.canvas.renderMode = RenderMode.ScreenSpaceCamera; view.canvas.worldCamera = camera;
                view.canvas.planeDistance = 1; view.canvas.scaleFactor = 1;
                view.SetVisibleImmediate(true); view.SetWorldOverlay(false); view.SetContent("", "");
                view.SetTimedBlackout(true);
                Assert.That(view.slideGroup.alpha, Is.Zero);
                Assert.That(view.dialogueFrame.activeSelf, Is.False);
                Canvas.ForceUpdateCanvases(); camera.Render();
                RenderTexture.active = texture; pixels.ReadPixels(new Rect(0,0,width,height),0,0); pixels.Apply();
                foreach (var uv in new[] {new Vector2(.01f,.01f),new Vector2(.99f,.01f),new Vector2(.01f,.99f),new Vector2(.99f,.99f),new Vector2(.5f,.5f)})
                    Assert.That(pixels.GetPixel((int)(width*uv.x),(int)(height*uv.y)).maxColorComponent, Is.LessThan(.02f), uv.ToString());
                view.SetVisibleImmediate(false); view.SetVisibleImmediate(true); view.SetWorldDialogue(true);
                Assert.That(view.root.GetComponent<Image>().color.a, Is.Zero, "Blackout must not leak into a later world dialogue.");
                Assert.That(view.slideGroup.alpha, Is.EqualTo(1));
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(root); Object.DestroyImmediate(cameraObject);
                texture.Release(); Object.DestroyImmediate(texture); Object.DestroyImmediate(pixels);
            }
        }

        [Test]
        public void AFailedBlackoutCommitRestoresVisibleRetryControls()
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab"));
            try
            {
                var controller = root.GetComponent<NarrativeSlideshowController>(); var view = controller.View;
                typeof(NarrativeSlideshowController).GetField("activeSlideshow", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(controller, AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(ChapterOneShelterContentBuilder.ClosureSlideshowPath));
                view.SetVisibleImmediate(true); view.SetTimedBlackout(true); view.continueButton.gameObject.SetActive(false);
                typeof(NarrativeSlideshowController).GetMethod("RenderCompletionFailure", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controller, null);
                Assert.That(view.continueButton.gameObject.activeSelf, Is.True);
                Assert.That(view.slideGroup.alpha, Is.EqualTo(1)); Assert.That(view.bodyText.text, Is.Not.Empty);
                typeof(NarrativeSlideshowController).GetField("activeSlideshow", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(controller, null);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void GeographicLabelsMatchTheCurrentVillageInBothLanguages()
        {
            foreach (string language in new[] { "en", "it" })
            {
                var table = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/Localization/Tables/UI_Story/UI_Story_" + language + ".asset");
                Assert.That(table.GetEntry("gf01.house.destination").LocalizedValue, Is.EqualTo(ChapterOneShelterReview.HouseName));
                Assert.That(table.GetEntry("gf01.crossroads.location").LocalizedValue, Is.EqualTo("Mari Ermi"));
            }
            foreach (string sceneName in new[] { "Chapter01_SaDomu", "Chapter01_Territory", "Chapter01_Veins" })
            {
                var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/" + sceneName + ".unity");
                try
                {
                    var exit = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<StorySceneExitInteractable>(true))
                        .Single(e => new SerializedObject(e).FindProperty("exitId").stringValue == (sceneName.EndsWith("SaDomu") ? "gf01_house_to_crossroads" : "gf01_to_sa_domu"));
                    var label = new SerializedObject(exit).FindProperty("displayName");
                    string expected = sceneName.EndsWith("SaDomu") ? "Mari Ermi" : ChapterOneShelterReview.HouseName;
                    Assert.That(label.FindPropertyRelative("italianFallback").stringValue, Is.EqualTo(expected));
                    Assert.That(label.FindPropertyRelative("englishFallback").stringValue, Is.EqualTo(expected));
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
        }
    }
}
