using System;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ShelterCompanionRevision
    {
        public const string RootName = "Jonah - presenza libera";
        public static void Build()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Apply(); AssetDatabase.SaveAssets();
                Debug.Log("SHELTER COMPANION PRESENCE BUILT"); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        internal static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ChapterOneAlphaClosureBuilder.House);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach (var old in all.Where(t => t.name == RootName).ToArray()) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName);
            root.transform.position = new Vector3(4.95f, .015f, 1.25f);
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>("Assets/GameData/Characters/JonahExplorationAnimations.asset");
            var visual = JonahSpriteBuilder.CreateVisual("Jonah - riposo al tavolo", profile, root.transform, Vector3.left, false);
            visual.transform.SetParent(root.transform, false);
            var body = visual.AddComponent<CapsuleCollider>(); body.radius = .22f; body.height = 1.4f; body.center = Vector3.up * .7f;
            var staged = all.Where(t => t != null && (t.name == "Jonah - prima serata" ||
                t.name == "Jonah - allestimento" || t.name == "Jonah - partenza al mattino" ||
                t.name == "Jonah - presenza di scena provvisoria")).Select(t => t.gameObject).ToArray();
            if (staged.Length != 4) throw new InvalidOperationException("Unexpected shelter staging actors.");
            root.AddComponent<ShelterCompanionPresence>().Configure(
                all.Select(t => t == null ? null : t.GetComponent<PartyRosterComponent>()).Single(p => p != null), visual, staged,
                all.Select(t => t == null ? null : t.GetComponent<WorldPreparationInteractable>()).Single(p => p != null));
            visual.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save shelter presence.");
        }
    }
}
