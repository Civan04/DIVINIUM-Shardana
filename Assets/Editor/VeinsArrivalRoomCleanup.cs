using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsArrivalRoomCleanup
    {
        public static readonly Rect[] ReplacedFloors =
        {
            Rect.MinMaxRect(-45.5f, -48.5f, -38.5f, -40.5f),
            Rect.MinMaxRect(-38.5f, -46, -35.5f, -43),
            Rect.MinMaxRect(-46.4f, -45.85f, -45.5f, -43.15f)
        };
        [Serializable] private sealed class Report
        {
            public List<long> allowedOriginalIds = new List<long>();
            public List<string> removedOriginalIds = new List<string>();
            public List<string> removedGeometry = new List<string>();
        }

        public static void RunInIsolatedProject()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                string before = File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var world = nodes.Single(t => t.name == VeinsDungeonBuilder.RootName);
                var intro = world.Find("1 - Sotto l'Arena");
                var room = intro.Find(VeinsArrivalRoomBuilder.RootName);
                if (room == null) throw new InvalidOperationException("The approved arrival room is missing.");
                var report = new Report();
                void Touch(Object obj)
                {
                    long id = (long)GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId;
                    if (id != 0 && !report.allowedOriginalIds.Contains(id)) report.allowedOriginalIds.Add(id);
                }
                void Remove(Transform part)
                {
                    // Never retire a gameplay script together with an old decorative module.
                    foreach (var component in part.GetComponentsInChildren<Component>(true))
                        if (!(component is Transform || component is MeshFilter || component is Renderer ||
                              component is Collider || component is Light) &&
                            component.GetType().FullName != "UnityEngine.Rendering.Universal.UniversalAdditionalLightData")
                            throw new InvalidOperationException("Refusing to remove functional object: " + part.name);
                    Touch(part.parent);
                    report.removedGeometry.Add(part.name + " " + part.position);
                    Object.DestroyImmediate(part.gameObject);
                }
                foreach (Transform part in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())
                {
                    var p = part.position;
                    bool overlap = p.x >= -45.6f && p.x <= -38.9f && p.z >= -48.6f && p.z <= -40.8f;
                    bool corner = p.x < -44.8f && p.x > -45.2f && p.z > -40.8f && p.z < -39.9f;
                    bool arch = part.name == "VeinsArch4" && Vector3.Distance(p, new Vector3(-38, 0, -40)) < .1f;
                    if (overlap || corner || arch) Remove(part);
                }
                foreach (string name in new[] { "VeinsParatia4", "VeinsDebris", "VeinsArch4", "Porta di servizio/VeinsConsole" })
                {
                    var part = intro.Find(name);
                    if (part != null) Remove(part);
                }
                var door = intro.Find("Porta di servizio");
                Touch(door); door.position = VeinsArrivalRoomBuilder.DoorInteraction;
                // Retain just the outside half of the old boundary, not its hidden wall inside the room.
                if (room.Find("Limite raccordo esterno") == null)
                {
                    Touch(room);
                    var boundary = new GameObject("Limite raccordo esterno");
                    boundary.transform.SetParent(room, false);
                    boundary.transform.position = new Vector3(-45, 1.625f, -40.25f);
                    boundary.AddComponent<BoxCollider>().size = new Vector3(.6f, 3.25f, .5f);
                }
                TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset"));
                var stage = nodes.Where(t => t != null).Select(t => t.GetComponent<CombatWorldStage>()).Single(c => c != null);
                Touch(stage);
                var stageData = new SerializedObject(stage);
                var visuals = stageData.FindProperty("explorationVisuals");
                var retained = Enumerable.Range(0, visuals.arraySize)
                    .Select(i => visuals.GetArrayElementAtIndex(i).objectReferenceValue).Where(r => r != null)
                    .Concat(room.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                visuals.arraySize = retained.Length;
                for (int i = 0; i < retained.Length; i++) visuals.GetArrayElementAtIndex(i).objectReferenceValue = retained[i];
                stageData.ApplyModifiedPropertiesWithoutUndo();
                var trigger = intro.Find("Incontro con Jonah").GetComponent<WorldDialogueTrigger>();
                Touch(trigger); trigger.ConfigureSceneOpening(true);
                var dialogue = trigger.Dialogue;
                dialogue.Configure(dialogue.ConversationId, DialoguePresentationMode.VisualNovel, dialogue.ProtagonistProfile,
                    null, dialogue.StartNodeId, dialogue.Nodes.ToList());
                dialogue.ConfigureBlackOpening("line_1");
                EditorUtility.SetDirty(dialogue);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save arrival cleanup.");
                var after = new HashSet<string>(RecordIds(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));
                report.removedOriginalIds = RecordIds(before).Where(id => !after.Contains(id)).ToList();
                File.WriteAllText("VeinsArrivalCleanupPatch.json", JsonUtility.ToJson(report, true));
                Debug.Log("VEINS ARRIVAL CLEANED: removed " + report.removedGeometry.Count +
                    " obsolete modules; old floor cut out; native black-opening dialogue configured.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static IEnumerable<string> RecordIds(string text) =>
            Regex.Matches(text, @"^--- !u!\d+ &(-?\d+)", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value);

        public static void AlignDoorInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            var room = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name == VeinsArrivalRoomBuilder.RootName);
            room.parent.Find("Porta di servizio").position = VeinsArrivalRoomBuilder.DoorInteraction;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            EditorApplication.Exit(0);
        }

        private readonly struct Vertex
        {
            public readonly Vector3 position;
            public readonly Vector2 uv;
            public Vertex(Vector3 p, Vector2 texture) { position = p; uv = texture; }
            public static Vertex Lerp(Vertex a, Vertex b, float t) =>
                new Vertex(Vector3.Lerp(a.position, b.position, t), Vector2.Lerp(a.uv, b.uv, t));
        }

        public static void TrimFloor(Mesh mesh, IReadOnlyList<Rect> replacements = null)
        {
            if (mesh == null || mesh.subMeshCount != 1) throw new InvalidOperationException("Unexpected shared floor mesh.");
            var oldVertices = mesh.vertices;
            var oldUvs = mesh.uv;
            var indices = mesh.triangles;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                var pieces = new List<List<Vertex>> { new List<Vertex> {
                    new Vertex(oldVertices[indices[i]], oldUvs[indices[i]]),
                    new Vertex(oldVertices[indices[i+1]], oldUvs[indices[i+1]]),
                    new Vertex(oldVertices[indices[i+2]], oldUvs[indices[i+2]]) } };
                foreach (var rectangle in replacements ?? ReplacedFloors)
                {
                    var outside = new List<List<Vertex>>();
                    foreach (var polygon in pieces) Subtract(polygon, rectangle, outside);
                    pieces = outside;
                }
                foreach (var polygon in pieces)
                {
                    int start = vertices.Count;
                    foreach (var vertex in polygon) { vertices.Add(vertex.position); uvs.Add(vertex.uv); }
                    for (int t = 1; t < polygon.Count - 1; t++)
                    {
                        if (Vector3.Cross(polygon[t].position - polygon[0].position,
                            polygon[t + 1].position - polygon[0].position).sqrMagnitude < .00000001f) continue;
                        triangles.Add(start); triangles.Add(start + t); triangles.Add(start + t + 1);
                    }
                }
            }
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }

        private static void Subtract(List<Vertex> polygon, Rect rectangle, List<List<Vertex>> outside)
        {
            if (polygon.Max(v => v.position.x) <= rectangle.xMin || polygon.Min(v => v.position.x) >= rectangle.xMax ||
                polygon.Max(v => v.position.z) <= rectangle.yMin || polygon.Min(v => v.position.z) >= rectangle.yMax)
            {
                outside.Add(polygon);
                return;
            }
            float Axis(Vertex v, int plane) => plane < 2 ? v.position.x : v.position.z;
            void Add(List<Vertex> list, Vertex vertex)
            {
                if (list.Count == 0 || (list[list.Count - 1].position - vertex.position).sqrMagnitude > .000000001f)
                    list.Add(vertex);
            }
            for (int plane = 0; plane < 4 && polygon.Count >= 3; plane++)
            {
                float edge = plane == 0 ? rectangle.xMin : plane == 1 ? rectangle.xMax : plane == 2 ? rectangle.yMin : rectangle.yMax;
                float sign = plane % 2 == 0 ? 1f : -1f;
                var inside = new List<Vertex>();
                var rejected = new List<Vertex>();
                var previous = polygon[polygon.Count - 1];
                float previousDistance = sign * (Axis(previous, plane) - edge);
                foreach (var current in polygon)
                {
                    float distance = sign * (Axis(current, plane) - edge);
                    if ((distance >= 0) != (previousDistance >= 0))
                    {
                        var intersection = Vertex.Lerp(previous, current, previousDistance / (previousDistance - distance));
                        Add(inside, intersection); Add(rejected, intersection);
                    }
                    if (distance >= 0) Add(inside, current); else Add(rejected, current);
                    previous = current; previousDistance = distance;
                }
                foreach (var list in new[] { inside, rejected })
                    if (list.Count > 1 && (list[0].position - list[list.Count - 1].position).sqrMagnitude < .000000001f)
                        list.RemoveAt(list.Count - 1);
                if (rejected.Count >= 3) outside.Add(rejected);
                polygon = inside;
            }
        }
    }
}
