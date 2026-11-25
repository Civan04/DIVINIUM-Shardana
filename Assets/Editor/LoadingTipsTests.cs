using System;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public sealed class LoadingTipsTests
    {
        [TestCase(LoadingTransitionStyle.Standard, false)]
        [TestCase(LoadingTransitionStyle.NewGame, true)]
        [TestCase(LoadingTransitionStyle.Cinematic, false)]
        [TestCase(LoadingTransitionStyle.SavedGame, true)]
        [TestCase(LoadingTransitionStyle.FastTravel, true)]
        public void LoadingContentIsRestrictedToExplicitReasons(LoadingTransitionStyle style, bool expected) =>
            Assert.That(LoadingScreen.ShowsLoadingContent(style), Is.EqualTo(expected));

        [Test]
        public void CatalogHasCompleteUniqueBilingualEntriesWithoutHardcodedBindings()
        {
            Assert.That(LoadingTipCatalog.All.Count, Is.EqualTo(36));
            Assert.That(LoadingTipCatalog.All.Select(t => t.Id).Distinct().Count(), Is.EqualTo(36));
            foreach (var tip in LoadingTipCatalog.All)
            {
                Assert.That(tip.English, Is.Not.Empty); Assert.That(tip.Italian, Is.Not.Empty);
                Assert.That(tip.English, Is.Not.EqualTo(tip.Italian));
                Assert.That(tip.Italian + tip.English, Does.Not.Contain("WASD").And.Not.Contain("Press E").And.Not.Contain("Premi E"));
                Assert.That(ItalianOrthography.Correct(tip.Italian), Is.EqualTo(tip.Italian));
            }
        }

        [Test]
        public void KnowledgeAndActualPartyAvailabilityGateAdvancedTips()
        {
            var data = new GameSaveData(); data.EnsureDefaults();
            Assert.That(LoadingTipCatalog.All.Where(t => LoadingTipCatalog.IsAvailable(t, data)).All(t => t.Unlock == LoadingTipUnlock.Always), Is.True);
            data.unlockedFlags.Add(GameProgressFlags.NormalizeForSave(GameProgressFlags.PactActive));
            Assert.That(Available("energy", data), Is.True); Assert.That(Available("vision", data), Is.False);
            Complete(data, "gf01_first_battito_discovery"); Assert.That(Available("vision", data), Is.True);
            Assert.That(Available("ability_wheel", data), Is.True);
            data.unlockedFlags.Add(GameProgressFlags.JonahJoined); data.party.members.Add(new PartyMemberSaveData { characterId = "jonah" });
            Assert.That(Available("support", data), Is.False);
            Complete(data, "gf01_first_support_approach"); Assert.That(Available("support", data), Is.True);
            data.party.members[0].isAvailable = false; Assert.That(Available("support", data), Is.False);
            data.party.members[0].isAvailable = true;
            data.party.members.Clear(); Assert.That(Available("support", data), Is.False);
            data.party.members.Add(new PartyMemberSaveData { characterId = "kaelo" });
            data.party.activeCharacterIds.Add("kaelo"); Assert.That(Available("switch_cost", data), Is.False);
            data.party.members.Add(new PartyMemberSaveData { characterId = "jonah" }); Assert.That(Available("switch_cost", data), Is.True);
            data.party.members[1].isAvailable = false; Assert.That(Available("switch_cost", data), Is.False);
            data.party.members[1].isAvailable = true;
            Assert.That(Available("inn", data), Is.False); Assert.That(Available("fast_travel", data), Is.False);
            data.unlockedFlags.Add(GameProgressFlags.SaDomuFound); data.unlockedFlags.Add(GameProgressFlags.FastTravelUnlocked);
            Assert.That(Available("inn", data), Is.True); Assert.That(Available("fast_travel", data), Is.True);
            Assert.That(Available("vision", null), Is.False); Assert.That(Available("support", null), Is.False);
        }

        [Test]
        public void SelectionNeverRepeatsConsecutivelyAndNeverUsesAnotherContext()
        {
            var state = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(4081); int previous = -1;
                for (int i = 0; i < 500; i++)
                {
                    int next = LoadingTipCatalog.NextIndex(null, previous);
                    Assert.That(next, Is.Not.EqualTo(previous));
                    Assert.That(LoadingTipCatalog.All[next].Unlock, Is.EqualTo(LoadingTipUnlock.Always)); previous = next;
                }
            }
            finally { UnityEngine.Random.state = state; }
        }

        [Test]
        public void PeekingAtQueuedRestoreDoesNotConsumeOrMutateIt()
        {
            try
            {
                var source = new GameSaveData { bronze = 731 }; source.EnsureDefaults();
                source.unlockedFlags.Add(GameProgressFlags.PactActive);
                Assert.That(GameSaveSession.QueueRestoreForNextScene(source), Is.True);
                var first = GameSaveSession.PeekPendingSceneRestore(); first.bronze = 0; first.unlockedFlags.Clear();
                var second = GameSaveSession.PeekPendingSceneRestore();
                Assert.That(second.bronze, Is.EqualTo(731)); Assert.That(second.unlockedFlags, Does.Contain(GameProgressFlags.PactActive));
                Assert.That(GameSaveSession.PeekPendingSceneRestore(), Is.Not.Null);
            }
            finally { GameSaveSession.QueueRestoreForNextScene(null); }
        }

        [TestCase(640, 360)] [TestCase(640, 480)] [TestCase(1280, 720)] [TestCase(1920, 1080)] [TestCase(3440, 1440)]
        public void EveryTipFitsAndRemainsReadableInBothLanguages(int width, int height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/LoadingScreen.prefab");
            var root = Object.Instantiate(prefab.GetComponentInChildren<LoadingScreenView>(true).gameObject);
            var cameraRoot = new GameObject("Loading tip camera", typeof(Camera)); var target = new RenderTexture(width, height, 24);
            try
            {
                var view = root.GetComponent<LoadingScreenView>(); var camera = cameraRoot.GetComponent<Camera>(); camera.targetTexture = target;
                view.ProgressText.text = "100%";
                view.Canvas.GetComponent<CanvasScaler>().enabled = false;
                view.Canvas.renderMode = RenderMode.ScreenSpaceCamera; view.Canvas.worldCamera = camera; view.Canvas.planeDistance = camera.nearClipPlane + .01f;
                view.Canvas.scaleFactor = (float)height / 1080;
                view.SetVisibleImmediate(true);
                foreach (var tip in LoadingTipCatalog.All)
                foreach (string text in new[] { "Tip: " + tip.English, "Suggerimento: " + tip.Italian })
                {
                    view.TipText.text = text; view.RefreshTipLayout(); Canvas.ForceUpdateCanvases();
                    var label = view.TipText;
                    label.cachedTextGenerator.Populate(text, label.GetGenerationSettings(label.rectTransform.rect.size));
                    Assert.That(label.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(text.Length), tip.Id + "/" + width + "x" + height);
                    int font = label.cachedTextGenerator.fontSizeUsedForBestFit;
                    // Unity's best-fit generator reports the scaled font size.
                    Assert.That(font, Is.GreaterThanOrEqualTo(14), tip.Id + " is too small");
                    var a = new Vector3[4]; var b = new Vector3[4]; label.rectTransform.GetWorldCorners(a); view.ProgressText.rectTransform.GetWorldCorners(b);
                    Assert.That(a.Max(p => p.y), Is.LessThan(b.Min(p => p.y)), "Tip overlaps progress: " + tip.Id);
                    Assert.That(view.ProgressText.fontSize * view.Canvas.scaleFactor, Is.GreaterThanOrEqualTo(14), "Progress is too small.");
                    view.ProgressText.cachedTextGenerator.Populate(view.ProgressText.text,
                        view.ProgressText.GetGenerationSettings(view.ProgressText.rectTransform.rect.size));
                    Assert.That(view.ProgressText.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(4), "Progress is clipped.");
                }
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(cameraRoot); target.Release(); Object.DestroyImmediate(target); }
        }

        private static bool Available(string id, GameSaveData data) => LoadingTipCatalog.IsAvailable(LoadingTipCatalog.All.Single(t => t.Id == id), data);
        private static void Complete(GameSaveData data, string id)
        {
            var root = new GameObject("Dialogue knowledge fixture");
            try { var component = root.AddComponent<DialogueSaveComponent>(); component.RestoreSave(data); component.MarkCompleted(id); component.CaptureSave(data); }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
