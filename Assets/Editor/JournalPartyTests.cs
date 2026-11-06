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
    public sealed class JournalPartyTests
    {
        private GameMenuView View => AssetDatabase.LoadAssetAtPath<GameObject>(GameMenuHeaderBuilder.PrefabPath).GetComponent<GameMenuView>();

        [Test] public void PartyHasSeparatePagesAndTwoMatchingSlotColumns()
        {
            var view = View;
            Assert.That(view.HasPartyOverview && view.HasPartyReferences(), Is.True);
            Assert.That(view.partyOverviewPanel.gameObject.activeSelf, Is.True);
            Assert.That(view.partyCharacterPanel.gameObject.activeSelf, Is.False);
            Assert.That(view.partySlotsContent.parent.parent, Is.SameAs(view.partyReserveSlotsContent.parent.parent));
            Assert.That(view.partySlotsContent.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
            Assert.That(view.partyReserveSlotsContent.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
            Assert.That(view.partySlotTemplate.GetComponent<LayoutElement>().minHeight, Is.EqualTo(116));
            Assert.That(view.partySlotTemplate.GetComponent<LayoutElement>().preferredHeight, Is.EqualTo(152));
            Assert.That(view.partyDetailsBackButton.GetComponent<UICommandGlyph>().ActionPath, Is.EqualTo("UI/Cancel"));
            Assert.That(view.partyMoveButton.GetComponent<UICommandGlyph>().AlwaysVisible, Is.True);
        }

        [Test] public void EmptyTileHidesMemberIdentityAndConditions()
        {
            var tile = Object.Instantiate(View.partySlotTemplate);
            try
            {
                tile.ApplyMember(0, "Probe", "Role", "LV 3", "20 / 100", .2f, null, true, "Bleeding");
                tile.ApplyEmpty(0, "Empty slot", false);
                var fields = new SerializedObject(tile);
                Assert.That(((GameObject)fields.FindProperty("memberContentRoot").objectReferenceValue).activeSelf, Is.False);
                Assert.That(((GameObject)fields.FindProperty("emptyContentRoot").objectReferenceValue).activeSelf, Is.True);
                Assert.That(((Text)fields.FindProperty("conditionText").objectReferenceValue).gameObject.activeInHierarchy, Is.False);
            }
            finally { Object.DestroyImmediate(tile.gameObject); }
        }

        [Test] public void DetailSectionsUseContentDrivenHeightsWithoutCompetingFitters()
        {
            var view=View;
            var techniques=view.partyTechniquesContent.GetComponent<LayoutElement>();
            Assert.That(techniques.preferredHeight,Is.EqualTo(-1),"A fixed techniques height ignores the current row sizes.");
            Assert.That(techniques.minHeight,Is.EqualTo(0));
            Assert.That(view.partyTechniquesContent.GetComponent<ContentSizeFitter>(),Is.Null,
                "The parent layout, not a competing fitter, must own section height.");
            Assert.That(view.partyDescriptionText.GetComponent<ContentSizeFitter>(),Is.Null);
            foreach(var label in new[]{view.partyHealthLabelText,view.partyExperienceLabelText})
            {
                Assert.That(label.transform.parent.parent.GetComponent<LayoutElement>().preferredHeight,Is.EqualTo(-1));
                Assert.That(label.transform.parent.GetComponent<LayoutElement>().preferredHeight,Is.EqualTo(-1));
            }
            foreach(var label in new[]{view.partyNameText,view.partyRoleText,view.partyLevelText})
                Assert.That(label.GetComponent<LayoutElement>().preferredHeight,Is.EqualTo(-1));
            Assert.That(view.partyExperienceValueText.GetComponent<LayoutElement>().preferredWidth,Is.GreaterThanOrEqualTo(300));
        }

        [Test] public void PartyMigrationIsIdempotentWithoutInventingCharactersOrChangingRules()
        {
            string[] paths = { GameMenuHeaderBuilder.PrefabPath, "Assets/Prefabs/UI/CombatView.prefab", "Assets/Prefabs/UI/SettingsMenuView.prefab", "Assets/Scenes/CheatRoom.unity", "Assets/GameData/Characters/CharacterCatalog.asset" };
            var before = paths.ToDictionary(p => p, File.ReadAllText);
            var characters = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(paths[4]).Characters.Select(c => c.CharacterId).ToArray();
            JournalPartyBuilder.Apply();
            foreach (var pair in before) Assert.That(File.ReadAllText(pair.Key), Is.EqualTo(pair.Value), pair.Key);
            Assert.That(characters, Is.EquivalentTo(new[] { "kaelo", "jonah", "arua", "silar", "tiria", "soria", "coren", "meris" }));
        }
    }
}
