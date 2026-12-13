using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneFunctionalRevision
    {
        public static void Build()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); VeinsApprovedLayoutBuilder.ReadLayout();
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                var actor=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<WorldEncounterActor>(true))
                    .Single(a=>a.WorldEncounterId==ChapterOneVeinsContentBuilder.MaintenanceEliteId);
                var safe=(Transform)new SerializedObject(actor).FindProperty("safeReturnPoint").objectReferenceValue;
                safe.position=VeinsApprovedLayoutBuilder.At(112,108)+Vector3.up*.03f;
                EditorUtility.SetDirty(safe);EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the corrected M recovery anchor.");
                scene=EditorSceneManager.OpenScene(ChapterOneAlphaClosureBuilder.House);
                var names=new[]{"Jonah - allestimento","Jonah - prima serata","Jonah - partenza al mattino"};
                var presenters=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PlayerSpritePresenter>(true)).Where(p=>names.Contains(p.name)).ToArray();
                if(presenters.Length!=3)throw new InvalidOperationException("Unexpected shelter staging actors.");
                foreach(var presenter in presenters)
                    CharacterWorldPresentationBuilder.ConfigureVisual(presenter,
                        AssetDatabase.LoadAssetAtPath<Material>(CharacterWorldPresentationBuilder.MaterialPath),
                        AssetDatabase.LoadAssetAtPath<Material>(CharacterWorldPresentationBuilder.ShadowMaterialPath));
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save shelter actor lighting.");
                AssetDatabase.SaveAssets();Debug.Log("C1 FUNCTIONAL FIXES APPLIED: safe M recovery and lit staged Jonah.");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
