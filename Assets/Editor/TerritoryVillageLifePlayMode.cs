using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyChecks
    {
        [Serializable] private sealed class LifeRenderedModel { public string model; public int changedPixels; }
        [Serializable] private sealed class LifePlayReport { public int objects, clearEntranceSamples; public LifeRenderedModel[] renderedModels; }
        private static IEnumerator ReviewVillageLife(TerritoryScaleStudy review, TerritoryScaleStudyBuilder.Layout terrain, ZoneCameraController rig)
        {
            var life = TerritoryScaleStudyBuilder.ReadVillageLife(); var d = TerritoryScaleStudyBuilder.ReadDressing();
            var group = GameObject.Find(TerritoryScaleStudyBuilder.VillageLifeName);
            Require(group != null && group.transform.childCount == 8, "Missing approved work/court plots.");
            Require(!group.GetComponentsInChildren<MonoBehaviour>().OfType<IInteractable>().Any(), "Decorative details acquired interactions.");
            var camera = review.StudyCamera; var orbit = camera.GetComponent<OpenZoneCameraOrbit>();
            rig.enabled = false; orbit.enabled = false;
            var instances = group.transform.Cast<Transform>().SelectMany(t => t.Cast<Transform>()).ToArray();
            Require(instances.Length == life.objects.Length, "Missing or duplicate village-life objects.");
            foreach (var space in life.spaces)
            {
                var area = group.transform.Cast<Transform>().Single(t => t.name.StartsWith(space.id + " -", StringComparison.Ordinal));
                var bounds = MariErmiPublicBuildingsStudy.BoundsOf(area.gameObject);
                MariErmiPublicBuildingsStudy.Frame(camera, bounds, new Vector3(.7f, 1.2f, -1), 1920, 1080);
                yield return Shot("Mari_Ermi_" + space.id + "_" + space.kind, 1920, 1080);
            }
            var rendered = new List<LifeRenderedModel>();
            foreach (var model in TerritoryScaleStudyBuilder.ReadLifeKit().models)
            {
                var item = life.objects.First(o => o.model == model.name);
                var instance = instances.Single(t => t.name.StartsWith(item.id + " -", StringComparison.Ordinal));
                var bounds = MariErmiPublicBuildingsStudy.BoundsOf(instance.gameObject);
                MariErmiPublicBuildingsStudy.Frame(camera, bounds, new Vector3(.7f, 1.2f, -1), 1280, 720);
                string name = "Dettaglio_" + model.name;
                float timeScale = Time.timeScale; Time.timeScale = 0;
                try
                {
                    yield return Shot(name, 1280, 720);
                    instance.gameObject.SetActive(false);
                    yield return Shot(name + "_Controllo", 1280, 720, true);
                }
                finally { instance.gameObject.SetActive(true); Time.timeScale = timeScale; }
                int changed = ChangedCentrePixels(name, name + "_Controllo");
                Require(changed > 500, "Counted but invisible village detail: " + model.name);
                rendered.Add(new LifeRenderedModel { model = model.name, changedPixels = changed });
            }
            var garden = life.spaces.Single(s => s.id == "O1");
            var centre = new Vector3(garden.x, TerritoryScaleStudyBuilder.GroundHeight(terrain, d, garden.x, garden.z), garden.z);
            camera.transform.position = centre + new Vector3(5, 16, -12); camera.transform.LookAt(centre); camera.fieldOfView = 55;
            var ground = group.transform.root.GetComponentsInChildren<Renderer>().Select(r => r.sharedMaterial).First(m => m != null && m.shader.name == "DIVINIUM/Territory Ground");
            var mask = ground.GetTexture("_UseMask");
            float soilTimeScale = Time.timeScale; Time.timeScale = 0;
            try
            {
                yield return Shot("Mari_Ermi_Orto_Suolo", 1920, 1080);
                ground.SetTexture("_UseMask", Texture2D.blackTexture);
                yield return Shot("Mari_Ermi_Orto_Controllo", 1920, 1080);
            }
            finally { ground.SetTexture("_UseMask", mask); Time.timeScale = soilTimeScale; }
            Require(ChangedCentrePixels("Mari_Ermi_Orto_Suolo", "Mari_Ermi_Orto_Controllo") > 2000, "Old garden rows did not render.");
            int clear = 0;
            foreach (var entrance in TerritoryScaleStudyBuilder.ReadVillage().entrances)
            {
                for (int i = 0; i < entrance.points.Length - 1; i++)
                {
                    var a = entrance.points[i].Position; var b = entrance.points[i + 1].Position; float length = Vector3.Distance(a, b);
                    for (float along = i == 0 ? .75f : 0; along < length; along += .5f)
                    {
                        var p = Vector3.Lerp(a, b, along / length); p.y = TerritoryScaleStudyBuilder.GroundHeight(terrain, d, p.x, p.z);
                        var hits = Physics.OverlapCapsule(p + Vector3.up * .42f, p + Vector3.up * 1.45f, .34f, ~0, QueryTriggerInteraction.Ignore);
                        Require(!hits.Any(c => c.transform.IsChildOf(group.transform)), "New detail blocks entrance " + entrance.id + " at " + p);
                        clear++;
                    }
                }
            }
            camera.transform.position = new Vector3(-18, 42, -70); camera.transform.LookAt(new Vector3(-3, 10, 5)); camera.fieldOfView = 55;
            yield return Shot("Mari_Ermi_Allestimento_Vissuto", 1920, 1080);
            yield return Shot("Mari_Ermi_Allestimento_Vissuto_3440", 3440, 1440);
            yield return Shot("Mari_Ermi_Allestimento_Vissuto_640", 640, 360);
            File.WriteAllText(Path.Combine(Evidence, "LifePlayMode.json"), JsonUtility.ToJson(new LifePlayReport { objects = life.objects.Length, clearEntranceSamples = clear, renderedModels = rendered.ToArray() }, true));
            Debug.Log("MARI ERMI LIFE PLAY CHECKS PASSED: " + life.objects.Length + " non-interactive details, 8 plots, 10 rendered models, " + clear + " free entrance samples; old soil visible.");
            review.ShowVillage();
        }
    }
}
