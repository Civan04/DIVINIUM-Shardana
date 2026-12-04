using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static partial class ChapterOneTerritoryBuilder
    {
        public const string Evidence = "/home/ivan-pc/.local/share/divinium-verification/territory-story-20261202/evidence";
        public static void InspectInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Evidence);
                foreach (string name in new[] { "Chapter01_Veins", "Chapter01_SaDomu" })
                {
                    var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/" + name + ".unity");
                    var report = scene.GetRootGameObjects().Select(root => root.name + "\n" + string.Join("\n",
                        root.GetComponentsInChildren<Transform>(true).Select(t =>
                            string.Join("/", t.GetComponentsInParent<Transform>(true).Reverse().Select(p => p.name)) + ": " +
                            string.Join(", ", t.GetComponents<Component>().Select(c => c == null ? "MISSING" : c.GetType().Name)))));
                    File.WriteAllText(Evidence + "/" + name + "-hierarchy.txt", string.Join("\n\n", report));
                }
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
