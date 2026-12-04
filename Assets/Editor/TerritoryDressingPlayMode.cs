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
        private static IEnumerator ReviewDressing(TerritoryScaleStudy review, TerritoryScaleStudyBuilder.Layout data, ZoneCameraController rig)
        {
            var d = TerritoryScaleStudyBuilder.ReadDressing(); var camera = review.StudyCamera;
            var grass = Object.FindObjectsByType<TerritoryGrassRenderer>(FindObjectsSortMode.None);
            Require(grass.Sum(g => g.Count) == d.grass.Length, "Lost grass instances.");
            var body = review.Player.GetComponent<CharacterController>(); body.enabled = false;
            int clear = 0;
            foreach (var segment in d.pathSegments)
            {
                var a = new Vector3(segment.x, 0, segment.y); var b = new Vector3(segment.z, 0, segment.w);
                float distance = Vector3.Distance(a, b);
                for (float along = 3; along < distance - 5; along += 3)
                {
                    var p = Vector3.Lerp(a, b, along / distance); p.y = TerritoryScaleStudyBuilder.GroundHeight(data, d, p.x, p.z);
                    var collisions = Physics.OverlapCapsule(p + Vector3.up * .42f, p + Vector3.up * 1.45f, .3f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(c => !c.transform.IsChildOf(review.Player.transform) && c.GetComponentInParent<DiviniumShardana.Party.CompanionFollower>() == null &&
                            !(c is MeshCollider && c.GetComponent<Renderer>() != null)).ToArray();
                    Require(collisions.Length == 0, "Blocked authored path at " + p + ": " + string.Join(",", collisions.Select(c => c.name))); clear++;
                }
            }
            body.enabled = true;
            review.ShowVillage();
            var orbit = camera.GetComponent<OpenZoneCameraOrbit>();
            foreach (float yaw in new[] { 0f, 90, 180, 270 })
            {
                orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw, yaw) / .14f, 0), true, .016f); rig.SnapToActiveProfile(); yield return Frames(12);
                var overlaps = Physics.OverlapSphere(camera.transform.position, .10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                    .Where(c => !c.isTrigger || c.GetComponent<CameraOcclusionVolume>() != null).ToArray();
                Require(overlaps.Length == 0, "Orbit camera inside geometry at " + yaw);
                yield return Shot("Mari_Ermi_Orbita_" + yaw, 1920, 1080);
            }
            var approvedHouse = TerritoryScaleStudyBuilder.ReadVillage().buildings[0];
            body.enabled = false; var close = approvedHouse.position + Quaternion.Euler(0, approvedHouse.bearing - 180, 0) * new Vector3(0, 0, -6);
            close.y = TerritoryScaleStudyBuilder.GroundHeight(data, d, close.x, close.z) + .08f;
            review.Player.transform.position = close; body.enabled = true; Physics.SyncTransforms();
            orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw, 90) / .14f, 0), true, .016f); rig.SnapToActiveProfile(); yield return Frames(15);
            Require(Physics.OverlapSphere(camera.transform.position, .10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                .All(c => c.isTrigger && c.GetComponent<CameraOcclusionVolume>() == null), "Camera clipped the nearby house roof.");
            yield return Shot("Mari_Ermi_Camera_Vicino_Casa", 1920, 1080);
            rig.enabled = false; orbit.enabled = false;
            var target = d.grass.OrderBy(g => Vector2.Distance(new Vector2(g.position.x, g.position.z), new Vector2(15, 0))).First().position;
            camera.transform.position = target + new Vector3(1.8f, 1.3f, 1.8f); camera.transform.LookAt(target + Vector3.up * .25f); camera.fieldOfView = 45;
            yield return Shot("Erba_Presente", 1920, 1080);
            foreach (var g in grass) g.enabled = false;
            yield return Shot("Erba_Controllo_Senza", 1920, 1080);
            foreach (var g in grass) g.enabled = true;
            Require(ChangedCentrePixels("Erba_Presente", "Erba_Controllo_Senza") > 500, "Grass was counted but did not actually render.");
            var camp = d.camps[0].position;
            camera.transform.position = camp + new Vector3(6, 3.5f, 7); camera.transform.LookAt(camp + Vector3.up * .25f); camera.fieldOfView = 55;
            yield return Shot("Mari_Ermi_Focolare", 1920, 1080);
            var house = approvedHouse.position;
            camera.transform.position = house + new Vector3(-16, 8, -9); camera.transform.LookAt(house + new Vector3(-4, 0, -2));
            var sun = RenderSettings.sun; var shadows = sun.shadows;
            Require(shadows != LightShadows.None, "Study sun has shadows disabled.");
            var dawnRotation = sun.transform.rotation;
            // A controlled elevation isolates shadow casting from the grazing dawn/terrain angle.
            sun.transform.rotation = Quaternion.Euler(35, 260, 0);
            foreach (var g in grass) g.enabled = false;
            float timeScale = Time.timeScale; Time.timeScale = 0; yield return Frames(12);
            yield return Shot("Mari_Ermi_Ombre", 1920, 1080);
            sun.shadows = LightShadows.None; yield return Shot("Mari_Ermi_Controllo_Senza_Ombre", 1920, 1080); sun.shadows = shadows;
            sun.transform.rotation = dawnRotation;
            Time.timeScale = timeScale;
            foreach (var g in grass) g.enabled = true;
            Require(ChangedCentrePixels("Mari_Ermi_Ombre", "Mari_Ermi_Controllo_Senza_Ombre") > 250, "Sun shadows did not affect the rendered scene.");
            review.ShowVillage();
            Debug.Log("DRESSING PLAY CHECKS PASSED: " + clear + " clear path samples; four orbit angles; grass and shadows verified by rendered pixel differences, not counts alone.");
        }
        private static int ChangedCentrePixels(string first, string second)
        {
            var a = new Texture2D(2, 2); var b = new Texture2D(2, 2);
            try
            {
                a.LoadImage(File.ReadAllBytes(Path.Combine(Evidence, "Images", first + ".png")));
                b.LoadImage(File.ReadAllBytes(Path.Combine(Evidence, "Images", second + ".png")));
                var aa = a.GetPixels32(); var bb = b.GetPixels32(); int count = 0;
                for (int y = a.height / 4; y < a.height * 3 / 4; y++) for (int x = a.width / 4; x < a.width * 3 / 4; x++)
                {
                    int i = y * a.width + x;
                    if (Mathf.Abs(aa[i].r - bb[i].r) + Mathf.Abs(aa[i].g - bb[i].g) + Mathf.Abs(aa[i].b - bb[i].b) > 20) count++;
                }
                Debug.Log("RENDER DIFFERENCE " + first + ": " + count + " central pixels"); return count;
            }
            finally { Object.Destroy(a); Object.Destroy(b); }
        }
    }
}
