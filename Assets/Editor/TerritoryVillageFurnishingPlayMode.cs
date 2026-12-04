using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyChecks
    {
        [Serializable] private sealed class FurnishingRendered { public string model; public int changedPixels; }
        [Serializable] private sealed class FurnishingPlayReport { public int instances, clearEntranceSamples, clearRoadSamples; public bool lampsUnlit, followerWithoutFootsteps; public FurnishingRendered[] rendered; }
        private static IEnumerator ReviewVillageFurnishing(TerritoryScaleStudy review, TerritoryScaleStudyBuilder.Layout terrain, ZoneCameraController rig)
        {
            var group = GameObject.Find(TerritoryScaleStudyBuilder.FurnishingName);
            Require(group != null, "Missing approved furnishing.");
            var instances = group.transform.Cast<Transform>().SelectMany(t => t.Cast<Transform>()).ToArray();
            Require(instances.Length == 188, "Missing or duplicated furnishing objects.");
            Require(group.GetComponentsInChildren<Light>(true).Length == 0, "A lamp was lit in the abandoned village.");
            Require(!group.GetComponentsInChildren<MonoBehaviour>().OfType<IInteractable>().Any(), "Dressing must not add an interaction.");
            Require(Object.FindFirstObjectByType<GameSaveSession>() == null, "Study cannot write campaign saves.");
            var camera = review.StudyCamera; var orbit = camera.GetComponent<OpenZoneCameraOrbit>();
            rig.enabled = false; orbit.enabled = false;
            var dressing = TerritoryScaleStudyBuilder.ReadDressing(); Physics.SyncTransforms();
            bool Blocks(Vector3 at)
            {
                at.y = TerritoryScaleStudyBuilder.GroundHeight(terrain, dressing, at.x, at.z);
                return Physics.OverlapCapsule(at + Vector3.up * .42f, at + Vector3.up * 1.45f, .34f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(c => c.transform.IsChildOf(group.transform));
            }
            int entrances = 0, roads = 0;
            foreach (var entry in TerritoryScaleStudyBuilder.ReadVillage().entrances)
                for (int i = 0; i < entry.points.Length - 1; i++)
                {
                    var a = entry.points[i].Position; var b = entry.points[i + 1].Position; float length = Vector3.Distance(a, b);
                    for (float along = i == 0 ? .75f : 0; along < length; along += .5f)
                    { var at = Vector3.Lerp(a, b, along / length); Require(!Blocks(at), "New detail blocks entrance " + entry.id); entrances++; }
                }
            foreach (var segment in dressing.pathSegments)
            {
                var a = new Vector3(segment.x, 0, segment.y); var b = new Vector3(segment.z, 0, segment.w); float length = Vector3.Distance(a, b);
                for (float along = 0; along < length; along += .5f)
                { Require(!Blocks(Vector3.Lerp(a, b, along / length)), "New detail blocks a village path."); roads++; }
            }
            foreach (var gate in new[] { new Vector3(65, 0, 3), new Vector3(-70, 0, -4) })
                for (int offset = -2; offset <= 2; offset++) Require(!Blocks(gate + Vector3.forward * offset * .5f), "Blocked old village gate.");

            Debug.Log("FURNISHING CHECK: route clearances passed; beginning traversal.");
            review.ShowVillage(); yield return Frames(20);
            var motor = review.Player; motor.enabled = false; var start = motor.transform.position;
            for (int i = 0; i < 100; i++) { motor.SimulateMovement(Vector2.up, false, .02f); yield return null; }
            var follower = Object.FindFirstObjectByType<CompanionFollower>();
            Require(Vector3.Distance(motor.transform.position, start) > 3, "Furnishing blocks initial traversal.");
            Require(follower.IsFollowing && Vector3.Distance(follower.transform.position, motor.transform.position) < 4, "Jonah does not follow.");
            Require(follower.GetComponentsInChildren<DiviniumShardana.Audio.WorldFootstepAudio>().All(f => !f.EmitsFootsteps), "Companion footsteps duplicated.");
            motor.enabled = true; rig.enabled = false; orbit.enabled = false;
            Debug.Log("FURNISHING CHECK: movement and Jonah follow passed; beginning rendered views.");

            camera.fieldOfView = 55; camera.transform.position = new Vector3(75, 96, -110); camera.transform.LookAt(new Vector3(0, 9, 0));
            yield return Shot("Mari_Ermi_Palizzata_Lampioni_Cespugli", 1920, 1080);
            yield return Shot("Mari_Ermi_Palizzata_Lampioni_Cespugli_640", 640, 360);
            yield return Shot("Mari_Ermi_Palizzata_Lampioni_Cespugli_3440", 3440, 1440);
            foreach (var view in new[] { ("Varco_Orientale", new Vector3(75, 5, -12), new Vector3(62, 1, 3)),
                ("Mercato_Lampioni", new Vector3(27, 6, 39), new Vector3(10, 1, 20)),
                ("Ruderi_Cespugli", new Vector3(-39, 9, 24), new Vector3(-31, .8f, 15)),
                ("Palizzata_Ceduta", new Vector3(21, 5, 47), new Vector3(30, .6f, 56)) })
            {
                var at = view.Item2; at.y += TerritoryScaleStudyBuilder.GroundHeight(terrain, dressing, at.x, at.z);
                var target = view.Item3; target.y += TerritoryScaleStudyBuilder.GroundHeight(terrain, dressing, target.x, target.z);
                camera.transform.position = at; camera.transform.LookAt(target);
                yield return Shot("Mari_Ermi_" + view.Item1, 1920, 1080);
            }
            if (Environment.GetCommandLineArgs().Contains("-territory-furnishing-views-only"))
            { Debug.Log("MARI ERMI FURNISHING VIEWS PASSED: ground-relative inspection cameras and three viewport sizes."); yield break; }
            var rendered = new List<FurnishingRendered>();
            foreach (string name in TerritoryScaleStudyBuilder.DamageNames.Concat(new[] { MariErmiFoliageShrubStudy.Name }))
            {
                string path = name == MariErmiFoliageShrubStudy.Name ? MariErmiFoliageShrubStudy.PrefabPath : TerritoryScaleStudyBuilder.FurnishingPrefabs + "/" + name + ".prefab";
                var sample = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                sample.transform.position = new Vector3(0, TerritoryScaleStudyBuilder.GroundHeight(terrain, dressing, 0, 0), 0);
                var bounds = MariErmiPublicBuildingsStudy.BoundsOf(sample);
                MariErmiPublicBuildingsStudy.Frame(camera, bounds, new Vector3(.65f, .55f, -1.3f), 1600, 1000);
                float speed = Time.timeScale; Time.timeScale = 0;
                try
                {
                    yield return Shot(name + "_Dettaglio", 1600, 1000);
                    sample.SetActive(false); yield return Shot(name + "_Controllo", 1600, 1000, true); sample.SetActive(true);
                    int pixels = ChangedCentrePixels(name + "_Dettaglio", name + "_Controllo");
                    Require(pixels > 1000, "Counted but invisible furnishing: " + name);
                    rendered.Add(new FurnishingRendered { model = name, changedPixels = pixels });
                    MariErmiPublicBuildingsStudy.Frame(camera, bounds, new Vector3(-.6f, .65f, 1.2f), 1600, 1000);
                    yield return Shot(name + "_Retro", 1600, 1000);
                }
                finally { Time.timeScale = speed; Object.Destroy(sample); }
            }
            var report = new FurnishingPlayReport { instances = instances.Length, clearEntranceSamples = entrances, clearRoadSamples = roads,
                lampsUnlit = true, followerWithoutFootsteps = true, rendered = rendered.ToArray() };
            File.WriteAllText(Path.Combine(Evidence, "FurnishingPlayMode.json"), JsonUtility.ToJson(report, true));
            Debug.Log("MARI ERMI FURNISHING PLAY CHECKS PASSED: 188 objects, " + entrances + " entrance and " + roads + " path samples clear; four native damage models and foliage rendered, lamps off.");
        }
    }
}
