using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class JournalMissionsTests
    {
        private GameMenuView View => AssetDatabase.LoadAssetAtPath<GameObject>(GameMenuHeaderBuilder.PrefabPath).GetComponent<GameMenuView>();

        [Test] public void NativeMissionPageRetainsReferencesAndHasCrispTextAndFixedCommands()
        {
            var view = View;
            Assert.That(view.HasMissionReferences(), Is.True);
            Assert.That(view.missionsPanel.GetComponentsInChildren<Shadow>(true), Is.Empty);
            Assert.That(view.questProgressSlider.gameObject.activeSelf, Is.False);
            Assert.That(view.questProgressLabelText.transform.parent.gameObject.activeSelf, Is.False);
            Assert.That(view.questRewardTemplate.HasCoreReferences, Is.True);
            Assert.That(view.questBackButton.GetComponent<UICommandGlyph>().ActionPath, Is.EqualTo("UI/Cancel"));
            Assert.That(view.questTrackButton.GetComponent<UICommandGlyph>().AlwaysVisible, Is.True);
            foreach (var section in new[] { view.trackedQuestSection, view.assignedQuestSection, view.completedQuestSection })
            {
                Assert.That(section.scrollRect.GetComponent<SettingsScrollView>(), Is.Not.Null);
                Assert.That(section.itemTemplate.GetComponent<LayoutElement>().preferredHeight, Is.EqualTo(104));
                Assert.That(section.itemTemplate.Button.targetGraphic, Is.TypeOf<Text>());
            }
        }

        [Test] public void EmptySectionsDoNotReserveUnusedScrollSpaceAndExpandedRowsStayCapped()
        {
            var root = Object.Instantiate(View.gameObject);
            try
            {
                var section = root.GetComponent<GameMenuView>().assignedQuestSection;
                section.SetExpanded(true);
                Assert.That(section.layoutElement.preferredHeight, Is.EqualTo(56));
                Assert.That(section.scrollRoot.activeSelf, Is.False);
                for (int i = 0; i < 12; i++)
                {
                    var item = Object.Instantiate(section.itemTemplate, section.listContent);
                    item.gameObject.SetActive(true);
                }
                section.SetExpanded(true);
                Assert.That(section.layoutElement.preferredHeight, Is.EqualTo(section.expandedHeight));
                Assert.That(section.scrollRoot.activeSelf, Is.True);
                section.SetExpanded(false);
                Assert.That(section.layoutElement.preferredHeight, Is.EqualTo(56));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void MissionMigrationIsIdempotentWithoutChangingOtherInterfaces()
        {
            string[] protectedPaths = { "Assets/Prefabs/UI/CombatView.prefab", "Assets/Prefabs/UI/SettingsMenuView.prefab", "Assets/Scenes/CheatRoom.unity" };
            var before = protectedPaths.ToDictionary(p => p, File.ReadAllText);
            string journal = File.ReadAllText(GameMenuHeaderBuilder.PrefabPath);
            JournalMissionsBuilder.Apply();
            Assert.That(File.ReadAllText(GameMenuHeaderBuilder.PrefabPath), Is.EqualTo(journal));
            foreach (var pair in before) Assert.That(File.ReadAllText(pair.Key), Is.EqualTo(pair.Value), pair.Key);
        }

        [Test] public void ObjectiveChecklistShowsCompletionWithoutRedundantBinaryCounters()
        {
            var row = Object.Instantiate(View.questObjectiveTemplate);
            try
            {
                var fields = new SerializedObject(row);
                var mark = (Image)fields.FindProperty("completedMark").objectReferenceValue;
                var count = (Text)fields.FindProperty("progressText").objectReferenceValue;
                row.Apply("Examine the gate", "0 / 1", false, false);
                Assert.That(mark.gameObject.activeSelf, Is.False);
                Assert.That(count.gameObject.activeSelf, Is.False);
                row.Apply("Examine the gate", "1 / 1", true, false);
                Assert.That(mark.gameObject.activeSelf, Is.True);
                Assert.That(count.gameObject.activeSelf, Is.False);
                row.Apply("Collect fragments", "2 / 3", false);
                Assert.That(mark.gameObject.activeSelf, Is.False);
                Assert.That(count.gameObject.activeSelf, Is.True);
                Assert.That(count.text, Is.EqualTo("2 / 3"));
            }
            finally { Object.DestroyImmediate(row.gameObject); }
        }
    }
}
