using System;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class WorldAbilityWheelBuilder
    {
        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                var catalog = AssetDatabase.LoadAssetAtPath<GameIconCatalog>(GameIconsBuilder.CatalogPath);
                foreach (var id in new[] { "ability_vision", "ability_support", "ability_locked" })
                    if (catalog.AddIfMissing(id, GameIconsBuilder.EnsureIcon(id, 32))) EditorUtility.SetDirty(catalog);
                const string path = "Assets/Resources/UI/WorldAbilityHighlight.mat";
                var shader = Shader.Find("DIVINIUM/World Ability Highlight");
                if (shader == null) throw new InvalidOperationException("Ability highlight shader missing.");
                if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) AssetDatabase.CreateAsset(new Material(shader), path);
                AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
