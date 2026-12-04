using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Quests;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsAmbientDetailsTests
    {
        [TestCase("water_slime_c1","Limarra")]
        [TestCase("cheese_blob_c1","Fr\u00e0zigu")]
        [TestCase("infested_chest_c1","C\u00e0scia Mac\u00e8dda")]
        public void ApprovedNamesKeepTheirExistingEnemyIds(string id,string name)
        {
            var enemy=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(VeinsBestiaryContentBuilder.Root+"/Enemies/"+id+".asset");
            Assert.That(enemy.EnemyId,Is.EqualTo(id));Assert.That(enemy.DisplayName.ItalianFallback,Is.EqualTo(name));Assert.That(enemy.DisplayName.EnglishFallback,Is.EqualTo(name));
            Assert.That(VeinsBestiaryContentBuilder.ReadContract().creatures.Single(c=>c.id==id).nameIt,Is.EqualTo(name));
        }

        [Test]
        public void DialogueQuestAndServiceUseTheSameLimarraName()
        {
            var profile=AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/VeinsSlime.asset");
            Assert.That(profile.SpeakerId,Is.EqualTo("veins_slime"));Assert.That(profile.DisplayName.ItalianFallback,Is.EqualTo("Limarra"));
            var quest=AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/GameData/Quests/VeinsQuietWaters.asset");
            Assert.That(quest.QuestId,Is.EqualTo("gf01_quiet_waters"));
            Assert.That(quest.Objectives.Single(o=>o.ObjectiveId=="gf01_colony_return").Description.ItalianFallback,Does.Contain("Limarra"));
            var host=new GameObject("Limarra prompt check");try{Assert.That(host.AddComponent<VeinsColonyService>().GetPrompt(),Does.Contain("Limarra"));}finally{Object.DestroyImmediate(host);}
        }

        [Test]
        public void CanonicalDetailsAreSeparateFromArchitectureAndNonInteractive()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsApprovedLayoutBuilder.RootName);
                var source=VeinsApprovedLayoutBuilder.ReadDetails();var root=world.Find(VeinsApprovedLayoutBuilder.DetailRootName);
                Assert.That(source.models.Length,Is.EqualTo(6));Assert.That(source.items.Select(i=>i.id).Distinct().Count(),Is.EqualTo(source.items.Length));
                Assert.That(root,Is.Not.Null);Assert.That(root.IsChildOf(world.Find(VeinsApprovedLayoutBuilder.LayoutName)),Is.False);
                foreach(var item in source.items){
                    var prop=root.Find(item.room+"/"+item.id);Assert.That(prop,Is.Not.Null,item.id);
                    Assert.That(prop.GetComponentsInChildren<MonoBehaviour>(true).OfType<IInteractable>(),Is.Empty);
                    Assert.That(prop.GetComponentsInChildren<Light>(true),Is.Empty);
                    foreach(var renderer in prop.GetComponentsInChildren<Renderer>(true))foreach(var material in renderer.sharedMaterials){Assert.That(material,Is.Not.Null);Assert.That(material.renderQueue,Is.LessThan(3000));}
                }
                Assert.That(root.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(source.items.Count(i=>i.model=="VeinsMaintenanceShelf")));
                Assert.That(root.GetComponentsInChildren<Collider>(true).All(c=>c is BoxCollider&&!c.isTrigger&&c.gameObject.layer==2),Is.True);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void AllNewRenderersAreHiddenByTheExistingCombatStage()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var roots=scene.GetRootGameObjects();var details=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsApprovedLayoutBuilder.DetailRootName);
                var stage=new SerializedObject(roots.SelectMany(r=>r.GetComponentsInChildren<CombatWorldStage>(true)).Single()).FindProperty("explorationVisuals");
                var hidden=Enumerable.Range(0,stage.arraySize).Select(i=>stage.GetArrayElementAtIndex(i).objectReferenceValue).ToHashSet();
                Assert.That(details.GetComponentsInChildren<Renderer>(true).All(r=>hidden.Contains(r)),Is.True);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
