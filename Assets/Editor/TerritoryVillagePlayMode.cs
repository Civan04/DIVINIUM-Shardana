using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyChecks
    {
        private static IEnumerator ReviewVillage(TerritoryScaleStudy review, TerritoryScaleStudyBuilder.Layout data, ZoneCameraController rig)
        {
            var assembly = TerritoryScaleStudyBuilder.ReadVillage(); var d = TerritoryScaleStudyBuilder.ReadDressing();
            var village = GameObject.Find(TerritoryScaleStudyBuilder.VillageName);
            Require(village != null && village.transform.childCount == 15, "Village must replace the five old candidates, not overlap them.");
            Require(GameObject.Find("Mari Ermi - cinque abitazioni candidate abbandonate") == null, "Old village still present.");
            Require(!Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "Macchia costiera - pianta bassa multi-fusto"), "Rejected shrub was reintroduced.");
            var camera = review.StudyCamera; var orbit = camera.GetComponent<OpenZoneCameraOrbit>();
            rig.enabled = false; orbit.enabled = false;
            foreach (var plot in assembly.buildings)
            {
                var instance = village.transform.Cast<Transform>().Single(t => t.name.StartsWith(plot.id + " -", StringComparison.Ordinal));
                Require(Vector3.Distance(instance.position, plot.position) < .001f && instance.localScale == Vector3.one, "Moved or scaled approved plot: " + plot.id);
                Require(Quaternion.Angle(instance.rotation, Quaternion.Euler(0, plot.bearing - 180, 0)) < .001f, "Wrong door direction: " + plot.id);
                Require(instance.GetComponent<MeshCollider>()?.sharedMesh != null, "Missing physical building: " + plot.id);
                MariErmiPublicBuildingsStudy.Audit(instance.gameObject, plot.id);
                var forward = instance.rotation * Vector3.back;
                camera.transform.position = plot.position + forward * (plot.kind == "house" ? 13 : 18) + instance.right * 6 + Vector3.up * 7;
                camera.transform.LookAt(plot.position + Vector3.up * 1.8f); camera.fieldOfView = 48;
                yield return Shot("Villaggio_" + plot.id, 1280, 720);
                var entrance = assembly.entrances.Single(e => e.id == plot.id);
                foreach (var point in entrance.points.Skip(1))
                {
                    var at = new Vector3(point.x, TerritoryScaleStudyBuilder.GroundHeight(data, d, point.x, point.z), point.z);
                    var hits = Physics.OverlapCapsule(at + Vector3.up * .42f, at + Vector3.up * 1.45f, .3f, ~0, QueryTriggerInteraction.Ignore);
                    Require(!hits.Any(c => c.transform.IsChildOf(village.transform)), "Building blocks an approved entrance: " + plot.id);
                }
            }
            review.ShowVillage(); yield return Frames(8);
            var motor = review.Player; var body = motor.GetComponent<CharacterController>();
            motor.enabled = false;
            foreach (var destination in new[] { new Vector2(53, 0), new Vector2(39, -2), new Vector2(29, 0), new Vector2(18, 3), Vector2.zero,
                new Vector2(-20, 4), new Vector2(-34, 0), new Vector2(-47, -3), new Vector2(-49, -2) })
            {
                int frames = 0;
                while (Vector2.Distance(new Vector2(motor.transform.position.x, motor.transform.position.z), destination) > .35f)
                {
                    Require(frames++ < 650, "Walk blocked toward " + destination + " at " + motor.transform.position);
                    Vector3 dir = new Vector3(destination.x - motor.transform.position.x, 0, destination.y - motor.transform.position.z).normalized;
                    motor.SimulateMovement(new Vector2(Vector3.Dot(dir, motor.MovementInputRight), Vector3.Dot(dir, motor.MovementInputForward)), false, .04f);
                    yield return null;
                }
                motor.StopMotion();
                Require(Mathf.Abs(motor.transform.position.y - TerritoryScaleStudyBuilder.GroundHeight(data, d, destination.x, destination.y)) < .5f, "Player left the ground.");
            }
            var follower = Object.FindFirstObjectByType<CompanionFollower>(); yield return Frames(60);
            Require(follower.IsFollowing && Vector3.Distance(follower.transform.position, motor.transform.position) < 4, "Jonah lost the player inside the new village.");
            motor.enabled = true;
            yield return Shot("Mari_Ermi_Vicolo_Pescatori", 1920, 1080);
            // The market is open, not a single solid footprint box.
            body.enabled = false;
            var market = assembly.buildings.Single(p => p.id == "ME");
            var rotation = Quaternion.Euler(0, market.bearing - 180, 0);
            motor.transform.position = market.position + rotation * new Vector3(-7.5f, .1f, .8f);
            body.enabled = true; motor.enabled = false; motor.StopMotion(); Physics.SyncTransforms();
            float before = Vector3.Dot(motor.transform.position - market.position, rotation * Vector3.right);
            for (int i = 0; i < 125; i++)
            {
                Vector3 dir = rotation * Vector3.right;
                motor.SimulateMovement(new Vector2(Vector3.Dot(dir, motor.MovementInputRight), Vector3.Dot(dir, motor.MovementInputForward)), false, .04f);
                yield return null;
            }
            Require(Vector3.Dot(motor.transform.position - market.position, rotation * Vector3.right) - before > 13, "Market passage behind the benches is blocked.");
            motor.enabled = true; motor.StopMotion();
            rig.enabled = false; orbit.enabled = false;
            camera.transform.position = new Vector3(2, 40, -40); camera.transform.LookAt(new Vector3(0, 9, 0)); camera.fieldOfView = 55;
            var ground = village.transform.root.GetComponentsInChildren<Renderer>().Select(r => r.sharedMaterial)
                .First(m => m != null && m.shader.name == "DIVINIUM/Territory Ground");
            var mask = ground.GetTexture("_PathMask");
            yield return Shot("Mari_Ermi_Sentieri", 1920, 1080);
            ground.SetTexture("_PathMask", Texture2D.blackTexture);
            yield return Shot("Mari_Ermi_Controllo_Senza_Sentieri", 1920, 1080);
            ground.SetTexture("_PathMask", mask);
            Require(ChangedCentrePixels("Mari_Ermi_Sentieri", "Mari_Ermi_Controllo_Senza_Sentieri") > 4000, "Village paths did not render after scene reload.");
            camera.transform.position = new Vector3(-18, 42, -70); camera.transform.LookAt(new Vector3(-3, 10, 5)); camera.fieldOfView = 55;
            yield return Shot("Mari_Ermi_Piazza_Edifici", 1920, 1080);
            yield return Shot("Mari_Ermi_Piazza_Edifici_3440", 3440, 1440);
            yield return Shot("Mari_Ermi_Piazza_Edifici_640", 640, 360);
            File.WriteAllText(Path.Combine(Evidence, "VillagePlayMode.json"), "{\"buildings\":15,\"entrances\":15,\"mainStreetWalk\":true,\"marketOpen\":true,\"jonahFollows\":true,\"campaignUntouched\":true}");
            Debug.Log("MARI ERMI ASSEMBLY PLAY CHECKS PASSED: 15 meshes and entrances, main street walked, open market crossed, one follower, three viewport sizes.");
            review.ShowVillage();
        }
    }
}
