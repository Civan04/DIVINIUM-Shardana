using DiviniumShardana.Mapping;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class ExplorationControlSettingsBuilder
    {
        private const string WorldEnvironmentPrefabPath =
            "Assets/Prefabs/Gameplay/WorldEnvironment.prefab";

        [MenuItem("DIVINIUM/Settings/Install Exploration and Control Settings")]
        public static void Install()
        {
            SharedSettingsMenuBuilder.AddGameplaySettings();
            ConfigureMinimapRotationRoot();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Exploration and control settings installed in the shared " +
                "settings menu and minimap prefab.");
        }

        private static void ConfigureMinimapRotationRoot()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                WorldEnvironmentPrefabPath);
            try
            {
                MapView[] mapViews = root.GetComponentsInChildren<MapView>(true);
                MapView minimap = null;
                for (int i = 0; i < mapViews.Length; i++)
                {
                    if (mapViews[i].PresentationMode ==
                        MapPresentationMode.Minimap)
                    {
                        minimap = mapViews[i];
                        break;
                    }
                }
                if (minimap == null || minimap.MapImage == null ||
                    minimap.FogImage == null ||
                    minimap.MarkerContainer == null)
                {
                    throw new MissingReferenceException(
                        "WorldEnvironment has no complete minimap view.");
                }

                RectTransform sharedParent = minimap.MapImage.rectTransform
                    .parent as RectTransform;
                if (sharedParent == null ||
                    minimap.FogImage.rectTransform.parent != sharedParent ||
                    minimap.MarkerContainer.parent != sharedParent)
                {
                    throw new MissingReferenceException(
                        "Minimap map, fog, and markers do not share a " +
                        "rotation container.");
                }

                RectTransform rotationRoot = minimap.RotationRoot;
                RectTransform viewport = rotationRoot != null &&
                    sharedParent == rotationRoot
                        ? rotationRoot.parent as RectTransform
                        : sharedParent;
                if (viewport == null)
                {
                    throw new MissingReferenceException(
                        "Minimap rotation content has no viewport parent.");
                }
                if (rotationRoot == null)
                {
                    Transform existing = viewport.Find(
                        "Rotating Map Content");
                    rotationRoot = existing as RectTransform;
                }
                if (rotationRoot == null)
                {
                    var rotationObject = new GameObject(
                        "Rotating Map Content",
                        typeof(RectTransform));
                    rotationObject.layer = viewport.gameObject.layer;
                    rotationRoot = rotationObject.GetComponent<RectTransform>();
                    rotationRoot.SetParent(viewport, false);
                    rotationRoot.anchorMin = Vector2.zero;
                    rotationRoot.anchorMax = Vector2.one;
                    rotationRoot.offsetMin = Vector2.zero;
                    rotationRoot.offsetMax = Vector2.zero;
                    rotationRoot.pivot = new Vector2(0.5f, 0.5f);
                    rotationRoot.SetSiblingIndex(
                        minimap.MapImage.rectTransform.GetSiblingIndex());
                }

                Reparent(minimap.MapImage.rectTransform, rotationRoot, 0);
                Reparent(minimap.FogImage.rectTransform, rotationRoot, 1);
                Reparent(minimap.MarkerContainer, rotationRoot, 2);

                var serialized = new SerializedObject(minimap);
                serialized.FindProperty("rotationRoot").objectReferenceValue =
                    rotationRoot;
                Transform northIndicator = viewport.Find("North Indicator");
                serialized.FindProperty("northIndicator").objectReferenceValue =
                    northIndicator != null ? northIndicator.gameObject : null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(minimap);

                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    WorldEnvironmentPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Reparent(
            RectTransform child,
            RectTransform parent,
            int siblingIndex)
        {
            if (child.parent != parent)
            {
                child.SetParent(parent, false);
            }
            child.SetSiblingIndex(siblingIndex);
        }
    }
}
