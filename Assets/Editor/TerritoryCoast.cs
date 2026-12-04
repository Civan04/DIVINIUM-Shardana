using System;
using System.IO;
using System.Linq;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyBuilder
    {
        public const string CoastPath = Art + "/CoastLayout.json";
        public const string CoastForestName = "Costa Mari Ermi - bosco profondo e accesso alla spiaggia";
        public const string CoastGrassName = "Costa Mari Ermi - erba dei margini";
        [Serializable] public sealed class CoastData
        { public string schema; public bool studyOnly, swimmingEnabled; public GroundPatch patch; public Point[] boundary, access; public Point beachCentre; public float beachLength; public Wood[] woods; public Decoration[] grass; }
        public static CoastData ReadCoast() => JsonUtility.FromJson<CoastData>(File.ReadAllText(CoastPath));
        private static Dressing ApplyCoast(Dressing value)
        {
            var coast = ReadCoast();
            if (coast.schema != "mari-ermi-coast-r19" || !coast.studyOnly || coast.swimmingEnabled)
                throw new InvalidDataException("Invalid C1 coast layout.");
            value.patches = new[] { coast.patch }.Concat(value.patches).ToArray(); value.boundary = coast.boundary;
            return value;
        }
        public static void InstallCoastInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); var scene = EditorSceneManager.OpenScene(ScenePath);
                root = scene.GetRootGameObjects().Single(r => r.GetComponent<TerritoryScaleStudy>() != null).transform;
                layout = Read(); dressing = ReadDressing();
                terrainMaterial = AssetDatabase.LoadAssetAtPath<Material>(Generated + "/DressedGround.mat");
                var coast = ReadCoast(); var patch = coast.patch;
                float xmax = patch.x + (patch.width - 1) * patch.step, zmax = patch.z + (patch.rows - 1) * patch.step;
                var terrain = root.Find("Terreno DSM - piastrelle metriche e fondale regionale");
                foreach (var tile in layout.tiles.Where(t => t.x < xmax && t.x + 2048 > patch.x && t.z < zmax && t.z + 2048 > patch.z))
                {
                    var old = terrain.Find(tile.id); if (old != null) Object.DestroyImmediate(old.gameObject);
                    BuildTerrainTile(tile, terrain);
                }
                foreach (var p in dressing.patches.Where(p => p.x < xmax && p.x + (p.width - 1) * p.step > patch.x && p.z < zmax && p.z + (p.rows - 1) * p.step > patch.z))
                {
                    var old = terrain.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith(p.id + " -", StringComparison.Ordinal));
                    if (old != null) Object.DestroyImmediate(old.gameObject); BuildGroundPatch(p, terrain);
                }
                var boundary = root.Find("Limite C1 - collisioni nascoste nei boschi e sulla costa");
                if (boundary != null) Object.DestroyImmediate(boundary.gameObject); BuildBoundary();
                BuildCoastDressing(); AddExistingCoastalTreeCollision();
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Coast save failed.");
                Debug.Log("COAST BUILT: offshore terrain seam submerged, real shoreline unchanged, dry beach access, continuous no-swim boundary and deep coastal forest.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        private static void BuildCoastDressing()
        {
            foreach (string name in new[] { CoastForestName, CoastGrassName })
            { var old = root.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject); }
            BuildForest(ReadCoast().woods, CoastForestName);
            var player = root.GetComponentInChildren<DiviniumShardana.Gameplay.PlayerMotor>();
            var source = AssetDatabase.LoadAssetAtPath<Mesh>(Generated + "/DressingGrassShared.asset");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Generated + "/DressingGrass.mat");
            var group = Group(CoastGrassName);
            foreach (var batch in ReadCoast().grass.GroupBy(g => new Vector2Int(Mathf.FloorToInt(g.position.x / 16), Mathf.FloorToInt(g.position.z / 16))))
            {
                var matrices = batch.Select(g => { float s = g.height / source.bounds.size.y;
                    return Matrix4x4.TRS(g.position - Vector3.up * source.bounds.min.y * s, Quaternion.Euler(0, g.yaw, 0), Vector3.one * s); }).ToArray();
                var centre = new Vector3(batch.Average(g => g.position.x), batch.Average(g => g.position.y), batch.Average(g => g.position.z));
                Group("Erbe costiere " + batch.Key, group).gameObject.AddComponent<TerritoryGrassRenderer>().Configure(source, material, matrices, centre, player != null ? player.transform : null);
            }
        }
        private static void AddExistingCoastalTreeCollision()
        {
            var physical = root.GetComponentsInChildren<CapsuleCollider>().Select(c => c.transform.position).ToList();
            foreach (var set in new[] { (ReadVillage().woods, "Boschi gia previsti - profondita scenica VN VS VE, alberi 8-14m"),
                (ReadLandscape().woods, "Boschi infittiti - istanze condivise, nessun alberello in miniatura") })
            {
                var owner = root.Find(set.Item2);
                foreach (var empty in owner.Cast<Transform>().Where(t => t.name == "Collisioni degli alberi nel nuovo accesso" && t.childCount == 0).ToArray()) Object.DestroyImmediate(empty.gameObject);
                var anchor = owner.GetChild(0);
                foreach (var tree in set.Item1.SelectMany(w => w.trees).Where(t => InsideBoundary(t.position)))
                {
                    if (physical.Any(p => (p - tree.position).sqrMagnitude < .04f)) continue;
                    AddTreeCollision(anchor, tree.position, tree.height); physical.Add(tree.position);
                }
            }
        }
    }
}
