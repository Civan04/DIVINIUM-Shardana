using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsPressureGalleryBuilder
    {
        public const string RootName = "Galleria delle Pressioni - I J K L";
        public const int CameraCount = 9;
        public static readonly string[] Models = { "VeinsPressureEntry", "VeinsPressureGallery", "VeinsGalleryRise",
            "VeinsReturnRooms", "VeinsReturnRamp", "VeinsCheckpointApproach", "VeinsCheckpointRoom", "VeinsGalleryLegacyLink",
            "VeinsPressurePedestrianLeaf", "VeinsPressureWaterLeaf", "VeinsPressureBeam" };
        private const float Floor = -1.475f, Upper = .025f;
        [Serializable] private sealed class Report
        {
            public List<string> allowedOriginalIds = new List<string>(), removedOriginalIds = new List<string>(), removedGeometry = new List<string>();
        }

        public static void BuildInIsolatedProject()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                string before = File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Single(t => t.name == VeinsDungeonBuilder.RootName);
                if (world.Find(RootName) != null) throw new InvalidOperationException("Preserve the existing pressure gallery Inspector layout.");
                var report = new Report();
                void Touch(Object obj)
                {
                    if (obj == null) return;
                    string id = GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();
                    if (id != "0" && !report.allowedOriginalIds.Contains(id)) report.allowedOriginalIds.Add(id);
                }
                void Remove(Transform part)
                {
                    if (part == null) return;
                    foreach (var c in part.GetComponentsInChildren<Component>(true))
                        if (!(c is Transform || c is Renderer || c is MeshFilter || c is Collider || c is Light || c is MapSightSurface))
                            throw new InvalidOperationException("Functional deletion refused: " + part.name);
                    Touch(part.parent); report.removedGeometry.Add(part.name + " " + part.position); Object.DestroyImmediate(part.gameObject);
                }
                void Move(Transform part, Vector3 position)
                {
                    Touch(part); part.position = position; PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                }
                var stone = AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
                foreach (string model in Models) VeinsArrivalRoomBuilder.Import(model, stone);
                foreach (string model in Models.Skip(8))
                {
                    string path = VeinsDungeonBuilder.Prefabs + "/" + model + ".prefab";
                    var content = PrefabUtility.LoadPrefabContents(path);
                    try { foreach (var c in content.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); PrefabUtility.SaveAsPrefabAsset(content, path); }
                    finally { PrefabUtility.UnloadPrefabContents(content); }
                }
                Touch(world);
                var root = Group(world, RootName, PressureGalleryLayoutSaveMigration.Origin);
                root.gameObject.AddComponent<PressureGalleryLayoutSaveMigration>();
                foreach (string model in Models.Take(8)) Place(root, model, PressureGalleryLayoutSaveMigration.Origin);
                WalkRamp(root);
                var replaced = PressureGalleryLayoutSaveMigration.Footprints.Concat(PressureGalleryLayoutSaveMigration.Retired).ToArray();
                foreach (Transform t in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())
                    if (PressureGalleryLayoutSaveMigration.Owns(t.position.x, t.position.z)) Remove(t);
                VeinsArrivalRoomCleanup.TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset"), replaced);
                foreach (Transform t in world.Cast<Transform>().Where(t => t.name == "Acqua Galleria" || t.name == "Fondo 32 -2").ToArray()) Remove(t);
                var old = world.Find("4 - Galleria delle Pressioni e ritorno");
                var state = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
                var examination = old.Find("Esame della trave"); Move(examination, new Vector3(35, Floor + 1, 12));
                Touch(examination.GetComponent<BoxCollider>()); examination.GetComponent<BoxCollider>().size = new Vector3(3, 3, 4);
                var support = old.Find("Sostenere la trave").GetComponent<CompanionSupportInteractable>();
                Move(support.transform, new Vector3(36.5f, Floor, 12)); Touch(support); support.ConfigureLayoutMigration(false);
                Move(old.Find("Posizione Sostenere Jonah"), new Vector3(36.7f, Floor, 11.4f));
                var beam = old.Find("Sostenere - appoggi stabili"); Move(beam, new Vector3(38, Floor, 12)); beam.rotation = Quaternion.identity;
                foreach (Transform t in beam.Cast<Transform>().ToArray()) Remove(t);
                var beamLeaf = Place(beam, "VeinsPressureBeam", beam.position);
                var beamBlock = Barrier(beam, "Collisione stabile della trave", new Vector3(38, Floor + 1.2f, 12), new Vector3(.55f, 2.4f, 4));
                var beamMotion = beam.GetComponent<WorldMechanismPresentation>(); Touch(beamMotion);
                beamMotion.Configure(Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, VeinsLayoutSaveMigration.SupportId), state,
                    new[] { new MovingMechanismPart { transform = beamLeaf, closedPosition = Vector3.up * .45f, openPosition = Vector3.up * 2.4f, blocker = beamBlock } }, 1.1f, blockDuringAnimation: true);
                var supported = old.Find("Reazione a Sostenere"); Move(supported, new Vector3(36, Floor + 1, 12));
                Touch(supported.GetComponent<WorldDialogueTrigger>()); supported.GetComponent<WorldDialogueTrigger>().ConfigureMechanismWait(beamMotion);
                var command = old.Find("Comando delle paratie").GetComponent<ContextualWorldInteractable>();
                Move(command.transform, new Vector3(46, Floor + 1.2f, 13.55f)); Touch(command);
                foreach (Transform t in command.transform.Cast<Transform>().ToArray()) Remove(t);
                Place(command.transform, "VeinsWallCommand", command.transform.position);
                command.ConfigureLineOfSight(Group(command.transform, "Punto visibile delle paratie", command.transform.position + Vector3.back * .15f));
                var commandData = new SerializedObject(command);
                var restored = (DialogueAsset)commandData.FindProperty("dialogue").objectReferenceValue;
                commandData.FindProperty("dialogue").objectReferenceValue = null; commandData.ApplyModifiedPropertiesWithoutUndo();
                var seal = old.Find("Galleria delle Pressioni"); Move(seal, Vector3.zero); seal.rotation = Quaternion.identity;
                foreach (Transform t in seal.Cast<Transform>().ToArray()) Remove(t);
                var parts = new List<MovingMechanismPart>();
                foreach (float x in new[] { 48f, 51f })
                {
                    var leaf = Place(seal, "VeinsPressurePedestrianLeaf", new Vector3(x, Floor, 12));
                    var block = Barrier(seal, "Paratia pedonale " + x, new Vector3(x, Floor + 1.35f, 12), new Vector3(.34f, 2.7f, 4));
                    parts.Add(Part(leaf, block, x == 51 ? .2f : 0));
                    parts.Add(Part(Place(seal, "VeinsPressureWaterLeaf", new Vector3(x, -3, 6)), null, x == 51 ? .2f : 0));
                }
                var motion = seal.GetComponent<WorldMechanismPresentation>(); Touch(motion);
                motion.Configure(Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, PressureGalleryLayoutSaveMigration.GalleryId), state, parts.ToArray(), 1.3f, blockDuringAnimation: true);
                Touch(seal.GetComponent<StoryRouteGateInteractable>()); ClearBlockers(seal.GetComponent<StoryRouteGateInteractable>());
                Reaction(root, "Reazione dopo le paratie", new Vector3(46, Floor + 1, 12), new Vector3(7, 4, 4), restored, motion,
                    Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, PressureGalleryLayoutSaveMigration.GalleryId));
                var water = Water(root);
                root.gameObject.AddComponent<WorldWaterFlowPresentation>().Configure(state, PressureGalleryLayoutSaveMigration.GalleryId, motion, new[] { water });
                Barrier(root, "Limite acqua banchina", new Vector3(41.5f, Floor + 1, 9.85f), new Vector3(21.1f, 3, .12f));
                Barrier(root, "Limite acqua ingresso", new Vector3(30.85f, Floor + 1, 8), new Vector3(.12f, 3, 4));
                Move(old.Find("Ingresso interno del ritorno"), new Vector3(37, Upper + 1, 26));
                var shortcut = old.Find("Ingranaggio di Ritorno").GetComponent<WorldShortcutInteractable>();
                Move(shortcut.transform, new Vector3(35, Upper, 26)); Touch(shortcut); Touch(shortcut.gameObject);
                foreach (Transform t in shortcut.transform.Cast<Transform>().ToArray()) Remove(t);
                var lever = Place(shortcut.transform, "VeinsConsole", shortcut.transform.position); lever.rotation = Quaternion.Euler(0, 90, 0);
                foreach (var c in lever.GetComponentsInChildren<Collider>()) { Touch(c); Object.DestroyImmediate(c); }
                var point = Group(shortcut.transform, "Lato interno dell'argano", shortcut.transform.position + Vector3.right * .4f); point.rotation = Quaternion.Euler(0, 90, 0);
                foreach (var c in shortcut.GetComponents<Collider>()) Object.DestroyImmediate(c);
                var contact = shortcut.gameObject.AddComponent<SphereCollider>(); contact.isTrigger = true; contact.radius = .55f;
                var shortcutData = new SerializedObject(shortcut); var opened = (DialogueAsset)shortcutData.FindProperty("openingDialogue").objectReferenceValue;
                shortcut.Configure(shortcut.ShortcutId, shortcut.DisplayName, state, point, null, null, Array.Empty<Collider>(), new Collider[] { contact });
                shortcutData = new SerializedObject(shortcut); shortcutData.FindProperty("openingDialogue").objectReferenceValue = null;
                shortcutData.FindProperty("requireInnerSide").boolValue = true; shortcutData.ApplyModifiedPropertiesWithoutUndo();
                var returnGate = Group(root, "Paratia del ritorno", new Vector3(25.5f, -.35f, 22));
                var returnLeaf = Place(returnGate, "VeinsPressurePedestrianLeaf", returnGate.position); returnLeaf.rotation = Quaternion.Euler(0, 90, 0); returnLeaf.localScale = new Vector3(1, 1, .75f);
                var returnBlock = Barrier(returnGate, "Collisione ritorno chiuso", returnGate.position + Vector3.up * 1.35f, new Vector3(3, 2.7f, .34f));
                var returnMotion = returnGate.gameObject.AddComponent<WorldMechanismPresentation>();
                returnMotion.Configure(Conditions(StoryConditionKind.ShortcutUnlocked, PressureGalleryLayoutSaveMigration.ShortcutId), state, new[] { Part(returnLeaf, returnBlock) }, 1.2f, blockDuringAnimation: true);
                Reaction(root, "Reazione dopo l'argano", new Vector3(35, Upper + 1, 26), new Vector3(8, 4, 7), opened, returnMotion,
                    Conditions(StoryConditionKind.ShortcutUnlocked, PressureGalleryLayoutSaveMigration.ShortcutId));
                var encounter = old.Find("Posto di blocco"); Move(encounter, new Vector3(54, Upper, 41));
                Touch(encounter.GetComponent<BoxCollider>()); encounter.GetComponent<BoxCollider>().center = Vector3.up; encounter.GetComponent<BoxCollider>().size = new Vector3(12, 3, 6);
                Move(old.Find("Posizione sicura gf01_veins_checkpoint"), PressureGalleryLayoutSaveMigration.SafeCheckpoint);
                var exit = old.Find("Passaggio del Posto di blocco"); Move(exit, new Vector3(54, Upper, 46)); exit.rotation = Quaternion.identity;
                foreach (Transform t in exit.Cast<Transform>().ToArray()) Remove(t);
                var exitLeaf = Place(exit, "VeinsPressurePedestrianLeaf", exit.position); exitLeaf.rotation = Quaternion.Euler(0, 90, 0);
                var exitBlock = Barrier(exit, "Collisione uscita del presidio", exit.position + Vector3.up * 1.35f, new Vector3(4, 2.7f, .34f));
                var exitMotion = exit.GetComponent<WorldMechanismPresentation>(); Touch(exitMotion);
                exitMotion.Configure(Conditions(StoryConditionKind.EncounterDefeated, PressureGalleryLayoutSaveMigration.CheckpointId), state, new[] { Part(exitLeaf, exitBlock) }, 1.1f, blockDuringAnimation: true);
                Touch(exit.GetComponent<StoryRouteGateInteractable>()); ClearBlockers(exit.GetComponent<StoryRouteGateInteractable>());
                Cameras(root);
                foreach (var p in new[] { new Vector3(24, Floor, 9), new Vector3(32, Floor, 13.6f), new Vector3(42, Floor, 13.6f), new Vector3(50, Floor, 13.6f),
                    new Vector3(55.6f, -.6f, 18), new Vector3(57.6f, Upper, 27), new Vector3(42, Upper, 27.6f), new Vector3(33, Upper, 29.6f), new Vector3(24.4f, -.5f, 19),
                    new Vector3(55.6f, Upper, 33), new Vector3(48.5f, Upper, 39), new Vector3(59.5f, Upper, 44), new Vector3(56, Upper, 48) }) Lamp(root, p);
                var stage = Object.FindFirstObjectByType<CombatWorldStage>(); Touch(stage); var data = new SerializedObject(stage); var visuals = data.FindProperty("explorationVisuals");
                var renderers = Enumerable.Range(0, visuals.arraySize).Select(i => visuals.GetArrayElementAtIndex(i).objectReferenceValue).Where(o => o != null)
                    .Concat(root.GetComponentsInChildren<Renderer>(true)).Concat(old.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                visuals.arraySize = renderers.Length; for (int i = 0; i < renderers.Length; i++) visuals.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i]; data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Gallery scene save failed.");
                var after = Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)).ToHashSet(); report.removedOriginalIds = Ids(before).Where(id => !after.Contains(id)).ToList();
                File.WriteAllText("VeinsPressureGalleryPatch.json", JsonUtility.ToJson(report, true)); Debug.Log("PRESSURE GALLERY BUILT: I/J/K/L, retained state IDs and provisional M/N links."); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static IEnumerable<string> Ids(string text) => Regex.Matches(text, @"^--- !u!\d+ &(-?\d+)", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value);
        private static Transform Group(Transform parent, string name, Vector3 p) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = p; return t; }
        private static Transform Place(Transform parent, string model, Vector3 p) { var t = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs + "/" + model + ".prefab"))).transform; t.SetParent(parent, false); t.position = p; return t; }
        private static BoxCollider Barrier(Transform parent, string name, Vector3 p, Vector3 size) { var t = Group(parent, name, p); t.gameObject.layer = 2; var c = t.gameObject.AddComponent<BoxCollider>(); c.size = size; t.gameObject.AddComponent<MapSightSurface>(); return c; }
        private static MovingMechanismPart Part(Transform leaf, Collider blocker, float delay = 0) => new MovingMechanismPart { transform = leaf, closedPosition = leaf.localPosition, openPosition = leaf.localPosition + Vector3.down * 3, blocker = blocker, delay = delay };
        private static StoryConditionSet Conditions(StoryConditionKind kind, string id) { var c = new StoryCondition(); c.Configure(kind, id); var s = new StoryConditionSet(); s.Configure(StoryConditionMatchMode.All, new[] { c }); return s; }
        private static void ClearBlockers(Component gate) { var data = new SerializedObject(gate); data.FindProperty("blockingColliders").arraySize = 0; data.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Reaction(Transform root, string name, Vector3 p, Vector3 size, DialogueAsset dialogue, WorldMechanismPresentation motion, StoryConditionSet conditions)
        { if (dialogue == null) throw new InvalidOperationException("Missing retained dialogue: " + name); var t = Group(root, name, p); var c = t.gameObject.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = size; var trigger = t.gameObject.AddComponent<WorldDialogueTrigger>(); trigger.Configure(dialogue, conditions); trigger.ConfigureMechanismWait(motion); }
        private static Renderer Water(Transform root)
        {
            var mesh = new Mesh { name = "PressureGalleryWater" }; mesh.vertices = new[] { new Vector3(31, -2.2f, 2), new Vector3(31, -2.2f, 10), new Vector3(52, -2.2f, 10), new Vector3(52, -2.2f, 2) }.Select(p => p - PressureGalleryLayoutSaveMigration.Origin).ToArray();
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 4), new Vector2(10.5f, 4), new Vector2(10.5f, 0) }; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, VeinsDungeonBuilder.Data + "/PressureGalleryWater.asset"); var t = Group(root, "Acqua della Galleria delle Pressioni", PressureGalleryLayoutSaveMigration.Origin); t.gameObject.layer = 4; t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data + "/ChannelWater.mat"); r.shadowCastingMode = ShadowCastingMode.Off; return r;
        }
        internal static void WalkRamp(Transform root)
        {
            var visual = root.Find("VeinsGalleryRise").GetComponentsInChildren<MeshFilter>(true).Single();
            var vertices = visual.sharedMesh.vertices; var source = visual.sharedMesh.triangles; var kept = new List<int>();
            bool Stair(int i) { var p = visual.transform.TransformPoint(vertices[i]); return p.x >= 51.999f && p.x <= 56.001f && p.z >= 13.999f && p.z <= 22.001f && p.y <= .026f; }
            for (int i = 0; i < source.Length; i += 3) if (!(Stair(source[i]) && Stair(source[i + 1]) && Stair(source[i + 2]))) kept.AddRange(new[] { source[i], source[i + 1], source[i + 2] });
            if (kept.Count == source.Length) throw new InvalidOperationException("Stair collision not identified.");
            var collision = Object.Instantiate(visual.sharedMesh); collision.name = "PressureRiseCollision"; collision.triangles = kept.ToArray(); collision.RecalculateBounds();
            string collisionPath=VeinsDungeonBuilder.Data+"/PressureRiseCollision.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(collisionPath);
            if(existing!=null){EditorUtility.CopySerialized(collision,existing);Object.DestroyImmediate(collision);collision=existing;EditorUtility.SetDirty(collision);}else AssetDatabase.CreateAsset(collision,collisionPath);
            visual.GetComponent<MeshCollider>().sharedMesh = collision; PrefabUtility.RecordPrefabInstancePropertyModifications(visual.GetComponent<MeshCollider>());
            if(root.Find("Collisione continua della salita")!=null)return;
            var mesh = new Mesh { name = "PressureRiseWalkRamp" }; mesh.vertices = new[] { new Vector3(52, Floor, 14), new Vector3(52, Upper, 22), new Vector3(56, Upper, 22), new Vector3(56, Floor, 14) }.Select(p => p - PressureGalleryLayoutSaveMigration.Origin).ToArray();
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, VeinsDungeonBuilder.Data + "/PressureRiseWalkRamp.asset");
            var ramp = Group(root, "Collisione continua della salita", PressureGalleryLayoutSaveMigration.Origin); ramp.gameObject.layer = 2; ramp.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh; ramp.gameObject.AddComponent<MapSightSurface>();
        }
        private static void Cameras(Transform root)
        {
            Zone("PressureEntry", new Vector3(25, 0, 8), new Vector3(6, 8, 4), new Vector3(-4, 2.7f, 0));
            Zone("PressureBank", new Vector3(40, 0, 12), new Vector3(24, 8, 4), new Vector3(-4.3f, 2.7f, .3f));
            Zone("PressureRise", new Vector3(54, 1, 16), new Vector3(4, 9, 12), new Vector3(.3f, 2.7f, -4.5f));
            Zone("PressureJunction", new Vector3(54, 2, 26), new Vector3(8, 8, 8), new Vector3(0, 3, -4.2f));
            Zone("PressureReturnHall", new Vector3(44, 2, 26), new Vector3(12, 8, 4), new Vector3(4, 2.6f, 0));
            Zone("PressureWinch", new Vector3(32, 2, 26), new Vector3(16, 8, 8), new Vector3(3.5f, 2.7f, -1.5f));
            Zone("PressureReturnSlope", new Vector3(25.5f, 1, 18), new Vector3(3, 8, 12), new Vector3(0, 2.6f, 4));
            Zone("PressureApproach", new Vector3(54, 2, 33), new Vector3(4, 8, 6), new Vector3(0, 2.7f, -4.2f));
            Zone("PressureCheckpoint", new Vector3(54, 2, 41), new Vector3(12, 8, 10), new Vector3(0, 3, -4.5f));
            void Zone(string name, Vector3 p, Vector3 size, Vector3 offset) { var profile = ScriptableObject.CreateInstance<CameraProfile>(); profile.Configure(offset, new Vector3(0, 1.2f, 0), 62, 7, 9); AssetDatabase.CreateAsset(profile, VeinsDungeonBuilder.Data + "/" + name + "Camera.asset"); var t = Group(root, "Camera " + name, p); t.gameObject.AddComponent<BoxCollider>().size = size; t.gameObject.AddComponent<CameraZone>().Configure(profile, Object.FindFirstObjectByType<ZoneCameraController>(), 92); }
        }
        private static void Lamp(Transform root, Vector3 p) { Place(root, "VeinsLamp", p); var l = Group(root, "Luce della Galleria", p + Vector3.up * 2.3f).gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(.88f, .81f, .65f); l.intensity = 8; l.range = 10; l.shadows = LightShadows.None; }
    }
}
