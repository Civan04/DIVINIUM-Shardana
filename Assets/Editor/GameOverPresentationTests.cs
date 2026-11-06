using System.IO;
using System.Linq;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class GameOverPresentationTests
    {
        private GameOverView View => AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPresentationBuilder.PrefabPath).GetComponent<GameOverView>();

        [Test] public void RecoveryPanelRetainsCoreReferencesAndSeparateSummaries()
        {
            var view=View;
            Assert.That(view.HasCoreReferences,Is.True);
            Assert.That(view.lastSaveLabelText,Is.Not.Null);Assert.That(view.lastSaveNameText,Is.Not.Null);
            var panel=view.root.transform.Find("Recovery Panel");
            Assert.That(panel.GetComponent<VerticalLayoutGroup>(),Is.Not.Null);
            Assert.That(panel.Find("Dialogue Frame"),Is.Not.Null);
            Assert.That(view.checkpointNameText.transform.parent,Is.Not.SameAs(view.lastSaveNameText.transform.parent));
            Assert.That(view.root.transform.Find("Gold Rule").gameObject.activeSelf,Is.False);
            Assert.That(view.root.transform.Find("Cyan Rule").gameObject.activeSelf,Is.False);
            Assert.That(view.root.GetComponent<Image>().color.a,Is.EqualTo(1));
        }

        [Test] public void RecoveryActionsHaveUniformLayoutAndEffectiveBindingGlyphs()
        {
            var view=View;
            foreach(var button in new[]{view.retryCheckpointButton,view.loadLastSaveButton,view.mainMenuButton})
            {
                Assert.That(button.transform.parent.GetComponent<VerticalLayoutGroup>(),Is.Not.Null);
                Assert.That(button.GetComponent<LayoutElement>().preferredHeight,Is.EqualTo(68));
                Assert.That(button.GetComponent<UICommandGlyph>().ActionPath,Is.EqualTo("UI/Submit"));
                Assert.That(button.GetComponent<UICommandGlyph>().AlwaysVisible,Is.True);
                Assert.That(button.GetComponent<MenuSelectionVisual>().HasCoreReferences,Is.True);
            }
        }

        [Test] public void PresentationMigrationIsIdempotentAndPreservesOtherSystems()
        {
            string[] paths={GameOverPresentationBuilder.PrefabPath,"Assets/Prefabs/UI/GameMenuView.prefab","Assets/Prefabs/UI/CombatView.prefab",
                "Assets/Prefabs/UI/ShopView.prefab","Assets/Scenes/CheatRoom.unity","Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity"};
            var before=paths.ToDictionary(p=>p,File.ReadAllText);
            GameOverPresentationBuilder.Apply();
            foreach(var pair in before)Assert.That(File.ReadAllText(pair.Key),Is.EqualTo(pair.Value),pair.Key);
        }
    }
}
