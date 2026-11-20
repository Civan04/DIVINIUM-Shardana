using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        private const string ScenePath = "Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity";
        public static void InspectInIsolatedProject()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                var scene = EditorSceneManager.OpenScene(ScenePath);
                var lines = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Select(t => Path(t) + " | " + t.position + " | " + string.Join(",", t.GetComponents<Component>()
                        .Where(c => c != null && !(c is Transform) && !(c is Renderer) && !(c is MeshFilter))
                        .Select(c => c.GetType().Name))).ToArray();
                File.WriteAllLines("VeinsApprovedInventory.txt", lines);
                Debug.Log("APPROVED VEINS INVENTORY: " + lines.Length);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
