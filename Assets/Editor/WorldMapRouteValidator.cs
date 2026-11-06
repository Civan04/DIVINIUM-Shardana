using System;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public sealed class WorldMapRouteValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        [MenuItem("DIVINIUM/Map/Validate Travel Destinations")]
        public static void ValidateAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WorldMapDefinition"))
                Validate(AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
            AssetDatabase.SaveAssets();
        }
        public void OnPreprocessBuild(BuildReport report)
        {
            ValidateAll();
        }

        public static void Validate(WorldMapDefinition definition)
        {
            if (definition == null || definition.Artwork == null) throw new BuildFailedException("World map artwork is missing.");
            var ids = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var location in definition.Locations)
            {
                if (location == null || string.IsNullOrWhiteSpace(location.Id) || !ids.Add(location.Id) ||
                    (location.Kind != WorldMapLocationKind.Inn && string.IsNullOrWhiteSpace(location.DiscoveryFlag)) ||
                    location.Position.x < 0 || location.Position.x > 1 || location.Position.y < 0 || location.Position.y > 1)
                    throw new BuildFailedException("Invalid/duplicate world map destination or position.");
                location.SetRouteVerification(false);
                if (string.IsNullOrWhiteSpace(location.SceneName) && string.IsNullOrWhiteSpace(location.ArrivalId)) continue;
                string[] paths = EditorBuildSettings.scenes.Where(scene => scene.enabled &&
                    System.IO.Path.GetFileNameWithoutExtension(scene.path) == location.SceneName).Select(scene => scene.path).ToArray();
                if (paths.Length != 1) throw new BuildFailedException("Missing/ambiguous destination scene: " + location.Id);
                var scene = EditorSceneManager.OpenPreviewScene(paths[0]);
                try
                {
                    if (!HasValidArrival(location, scene))
                        throw new BuildFailedException("Invalid travel arrival: " + location.Id);
                    location.SetRouteVerification(true);
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            EditorUtility.SetDirty(definition);
        }

        internal static bool HasValidArrival(WorldMapLocation location, UnityEngine.SceneManagement.Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var arrivals = roots.SelectMany(root => root.GetComponentsInChildren<SceneArrivalPoint>(true))
                .Where(arrival => arrival.ArrivalId == location.ArrivalId).ToArray();
            var links = roots.SelectMany(root => root.GetComponentsInChildren<WorldMapArrival>(true))
                .Where(link => link.isActiveAndEnabled && link.DestinationId == location.Id &&
                    (location.Kind == WorldMapLocationKind.Inn ? link.Inn != null && link.Inn.isActiveAndEnabled &&
                        link.Inn.City == location.City && link.Inn.gameObject.scene == scene &&
                        (link.Arrival != null && (link.Arrival.transform.position - link.Inn.InteractionTransform.position).sqrMagnitude <= 16) : link.Inn == null) &&
                    link.Arrival != null && link.Arrival.ArrivalId == location.ArrivalId &&
                    link.Arrival.gameObject.scene == scene).ToArray();
            return arrivals.Length == 1 && links.Length == 1 && links[0].Arrival == arrivals[0] &&
                roots.Any(root => root.GetComponentInChildren<GameSaveSession>(true) != null) &&
                roots.SelectMany(root => root.GetComponentsInChildren<SceneArrivalCoordinator>(true))
                    .Any(coordinator => new SerializedObject(coordinator).FindProperty("player").objectReferenceValue != null);
        }
    }
}
