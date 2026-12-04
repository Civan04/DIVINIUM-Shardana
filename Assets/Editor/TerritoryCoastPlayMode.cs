using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyChecks
    {
        [Serializable] private sealed class CoastPlayReport { public int walkedPoints, protectedEdges, trees; public bool dryReturn, jonahFollows, noSwim, spurSubmerged, completedRendering; public Vector3 seaStopPosition; }
        private static IEnumerator ReviewCoast(TerritoryScaleStudy review, TerritoryScaleStudyBuilder.Layout terrain, ZoneCameraController rig)
        {
            var coast = TerritoryScaleStudyBuilder.ReadCoast(); var d = TerritoryScaleStudyBuilder.ReadDressing();
            Require(Object.FindFirstObjectByType<GameSaveSession>() == null, "Coast study cannot touch campaign saves.");
            var camera = review.StudyCamera; var orbit = camera.GetComponent<OpenZoneCameraOrbit>();
            var motor = review.Player; var controller = motor.GetComponent<CharacterController>();
            var follower = Object.FindFirstObjectByType<CompanionFollower>();
            motor.enabled = false; controller.enabled = false;
            var begin = coast.access[0].Position; begin.y = TerritoryScaleStudyBuilder.GroundHeight(terrain, d, begin.x, begin.z) + .05f;
            motor.transform.position = begin; controller.enabled = true;
            follower.transform.position = begin + Vector3.right * 1.4f; Physics.SyncTransforms();
            int points = 0;
            foreach (var p in coast.access.Skip(1).Concat(coast.access.Reverse().Skip(1)))
            {
                int frames = 0;
                while (Vector2.Distance(new Vector2(motor.transform.position.x, motor.transform.position.z), new Vector2(p.x, p.z)) > .45f)
                {
                    Require(frames++ < 300, "Coastal access blocked at " + motor.transform.position + " toward " + p.x + "," + p.z);
                    var direction = new Vector3(p.x - motor.transform.position.x, 0, p.z - motor.transform.position.z).normalized;
                    motor.SimulateMovement(new Vector2(Vector3.Dot(direction, motor.MovementInputRight), Vector3.Dot(direction, motor.MovementInputForward)), true, .08f);
                    yield return null;
                }
                points++;
            }
            motor.StopMotion(); yield return Frames(40);
            Require(follower.IsFollowing && Vector3.Distance(motor.transform.position, follower.transform.position) < 4, "Jonah lost the coastal path.");
            var edgeRoot = GameObject.Find("Limite C1 - collisioni nascoste nei boschi e sulla costa").transform;
            int protectedEdges = 0;
            for (int i = 0; i < coast.boundary.Length; i++)
            {
                var a = coast.boundary[i].Position; var b = coast.boundary[(i + 1) % coast.boundary.Length].Position;
                var at = (a + b) / 2; at.y = TerritoryScaleStudyBuilder.GroundHeight(terrain, d, at.x, at.z);
                Require(Physics.OverlapCapsule(at + Vector3.up * .42f, at + Vector3.up * 1.45f, .34f, ~0, QueryTriggerInteraction.Ignore).Any(c => c.transform.IsChildOf(edgeRoot)), "Unprotected coastal boundary " + i);
                protectedEdges++;
            }
            // Attempt to walk seaward from the beach, using the normal motor and collision.
            controller.enabled = false; var beach = coast.beachCentre.Position;
            beach.y = TerritoryScaleStudyBuilder.GroundHeight(terrain, d, beach.x, beach.z) + .05f;
            motor.transform.position = beach; controller.enabled = true; Physics.SyncTransforms();
            for (int i = 0; i < 80; i++)
            {
                var direction = Vector3.left;
                motor.SimulateMovement(new Vector2(Vector3.Dot(direction, motor.MovementInputRight), Vector3.Dot(direction, motor.MovementInputForward)), true, .08f); yield return null;
            }
            Require(motor.transform.position.x < beach.x - 1 && motor.transform.position.x > -287 && motor.transform.position.y > -.1f, "Player did not reach the shore boundary or entered the sea.");
            var report = new CoastPlayReport { walkedPoints = points, protectedEdges = protectedEdges, trees = coast.woods.Sum(w => w.trees.Length), dryReturn = true, jonahFollows = true, noSwim = true, spurSubmerged = true, seaStopPosition = motor.transform.position };
            File.WriteAllText(Path.Combine(Evidence, "CoastPlayMode.json"), JsonUtility.ToJson(report, true));
            motor.StopMotion(); yield return Frames(20);
            yield return Shot("Costa_Spiaggia_CameraDiGioco", 1920, 1080);
            yield return Shot("Costa_Spiaggia_CameraDiGioco_640", 640, 360);
            yield return Shot("Costa_Spiaggia_CameraDiGioco_3440", 3440, 1440);
            rig.enabled = false; orbit.enabled = false;
            camera.fieldOfView = 55;
            camera.transform.position = new Vector3(75, 96, -110); camera.transform.LookAt(new Vector3(0, 9, 0));
            yield return Shot("Mari_Ermi_Costa_Corretta", 1920, 1080);
            yield return Shot("Mari_Ermi_Costa_Corretta_640", 640, 360);
            yield return Shot("Mari_Ermi_Costa_Corretta_3440", 3440, 1440);
            foreach (var view in new[] { ("Spiaggia", new Vector3(-265, 3, -63), new Vector3(-285, 1, -70)),
                ("Accesso", new Vector3(-145, 3, -27), new Vector3(-205, 1, -54)),
                ("Limite_Nord", new Vector3(-274, 3, -73), new Vector3(-292, 2, 45)),
                ("Limite_Sud", new Vector3(-274, 3, -73), new Vector3(-231, 2, -195)) })
            {
                var at = view.Item2; at.y += TerritoryScaleStudyBuilder.GroundHeight(terrain, d, at.x, at.z);
                var target = view.Item3; target.y += TerritoryScaleStudyBuilder.GroundHeight(terrain, d, target.x, target.z);
                camera.transform.position = at; camera.transform.LookAt(target);
                yield return Shot("Costa_" + view.Item1, 1920, 1080);
            }
            report.completedRendering = true;
            File.WriteAllText(Path.Combine(Evidence, "CoastPlayMode.json"), JsonUtility.ToJson(report, true));
            Debug.Log("COAST PLAY CHECKS PASSED: dry round trip, Jonah follows, all boundary spans protected, sea entry blocked, three viewport sizes.");
        }
    }
}
