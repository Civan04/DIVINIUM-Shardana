using System;
using System.Collections;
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
        private static IEnumerator ReviewLandscape(TerritoryScaleStudy review, ZoneCameraController rig)
        {
            var forest = Object.FindObjectsByType<TerritoryForestRenderer>(FindObjectsSortMode.None);
            Require(forest.Sum(f => f.TreeCount) == 6400 && forest.All(f => f.PartCount >= 2), "Missing instanced forest parts.");
            Require(!Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => TerritoryScaleStudyBuilder.ShrubNames.Contains(t.name)), "Unapproved shrub entered the village.");
            review.ShowVillage(); yield return Frames(12);
            Require(RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && RenderSettings.fogEndDistance == 1200, "Missing gradual village haze.");
            var camera = review.StudyCamera; rig.enabled = false; camera.GetComponent<OpenZoneCameraOrbit>().enabled = false;
            camera.transform.position = new Vector3(0, 32, -10); camera.transform.LookAt(new Vector3(-10, 11, 105)); camera.fieldOfView = 55;
            float timeScale = Time.timeScale; Time.timeScale = 0;
            try
            {
                yield return Shot("Bosco_Infittito", 1920,1080);
                foreach (var f in forest) f.enabled = false;
                yield return Shot("Bosco_Controllo_Senza_Istanze", 1920,1080);
            }
            finally { foreach (var f in forest) f.enabled = true; Time.timeScale = timeScale; }
            Require(ChangedCentrePixels("Bosco_Infittito", "Bosco_Controllo_Senza_Istanze") > 5000, "Additional trees counted but not rendered.");
            camera.transform.position = new Vector3(67, 17, 6); camera.transform.LookAt(new Vector3(0, 11, 0)); camera.fieldOfView = 64;
            yield return Shot("Mari_Ermi_Paesaggio_Giocatore",1920,1080);
            yield return Shot("Mari_Ermi_Paesaggio_Giocatore_3440",3440,1440);
            yield return Shot("Mari_Ermi_Paesaggio_Giocatore_640",640,360);
            var fog = RenderSettings.fog;
            try { RenderSettings.fog = false; yield return Shot("Mari_Ermi_Controllo_Senza_Foschia",1920,1080); }
            finally { RenderSettings.fog = fog; }
            // Restore the same viewport before comparing pixels.
            yield return Shot("Mari_Ermi_Foschia",1920,1080);
            Require(ChangedCentrePixels("Mari_Ermi_Foschia", "Mari_Ermi_Controllo_Senza_Foschia") > 5000, "Distance haze was not visible.");
            camera.transform.position = new Vector3(0, 15, -4); camera.transform.LookAt(TerritoryScaleStudyBuilder.Read().cityCentre + Vector3.up * 900); camera.fieldOfView = 55;
            var city = GameObject.Find("Atlantide 8 km - volumi da valutare, non asset definitivo");
            yield return Shot("Atlantide_Dal_Villaggio_Con_Foschia",1920,1080);
            try { city.SetActive(false); yield return Shot("Atlantide_Dal_Villaggio_Controllo",1920,1080); }
            finally { city.SetActive(true); }
            Require(ChangedCentrePixels("Atlantide_Dal_Villaggio_Con_Foschia", "Atlantide_Dal_Villaggio_Controllo") > 500, "Haze hid the Atlantis skyline.");
            review.ShowShore(); rig.enabled = false; camera.GetComponent<OpenZoneCameraOrbit>().enabled = false;
            Require(RenderSettings.fog && RenderSettings.fogEndDistance == 14000, "Shore panorama has the village haze range.");
            var point = TerritoryScaleStudyBuilder.Read().shore.origin;
            camera.transform.position = point + new Vector3(-20, 14, -25); camera.transform.LookAt(point); camera.fieldOfView = 55;
            yield return Shot("Riva_Sabbia_e_Acqua",1920,1080);
            review.ShowVillage();
            var grass = Object.FindObjectsByType<TerritoryGrassRenderer>(FindObjectsSortMode.None);
            yield return Frames(10);
            Require(grass.Sum(g => g.SubmittedCount) > 0 && grass.Sum(g => g.SubmittedCount) < grass.Sum(g => g.Count), "Grass distance thinning failed.");
            File.WriteAllText(Path.Combine(Evidence,"LandscapePlayMode.json"), "{\"addedTrees\":6400,\"addedGrass\":32000,\"forestRendered\":true,\"hazeRendered\":true,\"skylineVisible\":true,\"grassDistanceThinning\":true}");
            Debug.Log("LANDSCAPE PLAY CHECKS PASSED: forest and haze visible, skyline preserved, local coast, shared grass with distance thinning; shrub proposals remain separate.");
        }
    }
}
