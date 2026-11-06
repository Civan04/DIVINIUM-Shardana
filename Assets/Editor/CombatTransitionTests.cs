using System.IO;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatTransitionTests
    {
        [Test]
        public void InterruptedApproachRestoresItsCameraAndCanBeReleasedTwice()
        {
            var root = new GameObject("Approach cancellation fixture");
            var cameraObject = new GameObject("Approach camera fixture");
            try
            {
                var approach = root.AddComponent<StoryActorApproach>();
                var camera = cameraObject.AddComponent<Camera>();
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                void Set(string name, object value) => typeof(StoryActorApproach).GetField(name, flags).SetValue(approach, value);
                Set("preludeCamera", camera); Set("cameraPosition", new Vector3(3, 4, 5));
                Set("cameraRotation", Quaternion.Euler(20, 30, 0)); Set("cameraFov", 55f);
                camera.fieldOfView = 43;
                typeof(StoryActorApproach).GetMethod("OnDisable", flags).Invoke(approach, null);
                Assert.That(approach.HasPreludeCamera, Is.False);
                Assert.That(camera.fieldOfView, Is.EqualTo(55));
                Assert.That(camera.transform.position, Is.EqualTo(new Vector3(3, 4, 5)));
                Assert.That(Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(20, 30, 0)), Is.LessThan(.01f));
                Assert.DoesNotThrow(() => typeof(StoryActorApproach).GetMethod("OnDisable", flags).Invoke(approach, null));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(cameraObject); }
        }
        [TestCase(640, 480)]
        [TestCase(1920, 1080)]
        [TestCase(2560, 1080)]
        public void PixelMaskIsEmptyInitiallyAndCoversEveryBandAtTheEnd(int width, int height)
        {
            var go = new GameObject("Mask", typeof(RectTransform), typeof(CanvasRenderer));
            var mask = go.AddComponent<CombatTransitionMask>();
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, height);
            var mesh = new Mesh();
            try
            {
                var populate = typeof(CombatTransitionMask).GetMethod("OnPopulateMesh", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
                using (var helper = new VertexHelper())
                {
                    mask.SetCoverage(0); populate.Invoke(mask, new object[] { helper });
                    Assert.That(helper.currentVertCount, Is.Zero);
                    mask.SetCoverage(.5f); populate.Invoke(mask, new object[] { helper }); helper.FillMesh(mesh);
                    Assert.That(mesh.vertexCount, Is.GreaterThan(0));
                    float partial = Area(mesh);
                    Assert.That(partial, Is.InRange(width * height * .2f, width * height * .8f));
                    mask.SetCoverage(1); populate.Invoke(mask, new object[] { helper }); helper.FillMesh(mesh);
                    Assert.That(Area(mesh), Is.EqualTo(width * height).Within(2));
                }
            }
            finally { Object.DestroyImmediate(mesh); Object.DestroyImmediate(go); }
        }

        private static float Area(Mesh mesh)
        {
            float area = 0; var vertices = mesh.vertices; var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
                area += Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]).magnitude / 2;
            return area;
        }

        [Test]
        public void NativeCurtainsAreBlackEditableAndInstallerPreservesConfiguration()
        {
            var battle = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
            Assert.That(battle.presentationPlayer.OpeningMask, Is.Not.Null);
            Assert.That(battle.presentationPlayer.OpeningMask.color, Is.EqualTo(Color.black));
            var dialogue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/DialogueSystem.prefab").GetComponentInChildren<DialogueView>(true);
            Assert.That(dialogue.TransitionCurtain, Is.Not.Null);
            Assert.That(dialogue.TransitionCurtain.raycastTarget, Is.True);
            Assert.That(dialogue.TransitionCurtain.transform.GetSiblingIndex(), Is.EqualTo(dialogue.TransitionCurtain.transform.parent.childCount - 1));
            string before = File.ReadAllText(CombatCommandHubBuilder.PrefabPath);
            string beforeDialogue = File.ReadAllText("Assets/Prefabs/UI/DialogueSystem.prefab");
            CombatArenaPresentationBuilder.InstallTransitions();
            Assert.That(File.ReadAllText(CombatCommandHubBuilder.PrefabPath), Is.EqualTo(before));
            Assert.That(File.ReadAllText("Assets/Prefabs/UI/DialogueSystem.prefab"), Is.EqualTo(beforeDialogue));
        }

        [Test]
        public void CurtainDoesNotReplaceDialogueBackgroundOrLeakIntoTheNextDialogue()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/DialogueSystem.prefab"));
            try
            {
                var view = instance.GetComponentInChildren<DialogueView>(true);
                var background = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneArenaDialogueBuilder.Folder + "ArenaPact.asset").VisualNovelBackground;
                view.SetVisibleImmediate(true);
                view.SetPresentation(DialoguePresentationMode.VisualNovel, background);
                view.SetTransitionOpacity(1);
                Assert.That(view.BackgroundImage.sprite, Is.SameAs(background));
                Assert.That(view.TransitionOpacity, Is.EqualTo(1));
                view.SetPortraits(background, background, true, true);
                view.HideContentForBattleReturn();
                Assert.That(view.BackgroundImage.sprite, Is.Null);
                Assert.That(view.LeftPortrait.gameObject.activeSelf || view.RightPortrait.gameObject.activeSelf, Is.False);
                Assert.That(view.IsPresentationContentVisible, Is.False);
                view.SetVisibleImmediate(false);
                Assert.That(view.TransitionOpacity, Is.Zero);
                view.SetPresentation(DialoguePresentationMode.Standard, null);
                Assert.That(view.IsPresentationContentVisible, Is.True);
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void AccessibilitySelectsSimpleFadeInsteadOfPixelBands(bool reduceMotion, bool reduceFlashes)
        {
            var before = GameSettingsStore.Load();
            var settings = GameSettingsStore.Load();
            settings.reduceMotion = reduceMotion; settings.reduceFlashes = reduceFlashes;
            try
            {
                GameSettingsStore.Save(settings);
                var player = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>().presentationPlayer;
                Assert.That(player.UsesPixelatedOpening, Is.EqualTo(!reduceMotion && !reduceFlashes));
            }
            finally { GameSettingsStore.Save(before); }
        }
    }
}
