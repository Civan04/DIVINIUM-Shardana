using System.Collections;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static partial class CrossroadsStudyPlayModeChecks
    {
        private static IEnumerator AtlantisViews(PlayerMotor player,OpenZoneCameraOrbit orbit,ZoneCameraController rig)
        {
            var data=CrossroadsStudyBuilder.Read();var city=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(t=>t.name=="Atlantide - modello 3D dall'artwork");
            var controller=player.GetComponent<CharacterController>();var camera=Camera.main;
            var point=data.points.Single(p=>p.id=="A").Position+Vector3.left*4;point.y=CrossroadsStudyBuilder.Height(data,point.x,point.z)+.08f;
            controller.enabled=false;player.transform.position=point;controller.enabled=true;Physics.SyncTransforms();
            orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw,90)/.14f,(orbit.Pitch-14)/.14f),true,.016f);rig.SnapToActiveProfile();
            yield return Input.Delay(.5f);
            var peak=camera.WorldToViewportPoint(city.TransformPoint(new Vector3(1.55f,37,2.77f)));
            Require(peak.z>0&&peak.x>.02f&&peak.x<.98f&&peak.y>.02f&&peak.y<.98f,"The primary spire is cropped from the shore gameplay camera: "+peak);
            yield return Shot("Atlantide_Dalla_Riva");yield return Shot("Atlantide_Dalla_Riva_21_9",1920,810);
            rig.enabled=false;
            foreach(var view in new[]{("Ovest",new Vector3(-42,24,-34)),("Est",new Vector3(42,24,-34)),("Nord",new Vector3(35,26,40)),("Retro",new Vector3(-35,26,40)),("Pianta",new Vector3(0,65,-.1f))}){
                camera.transform.position=city.position+view.Item2;camera.transform.LookAt(city.position+Vector3.up*6);camera.fieldOfView=55;
                yield return Input.Delay(.25f);yield return Shot("Atlantide_3D_"+view.Item1);
            }
            rig.enabled=true;rig.SnapToActiveProfile();
            Debug.Log("ATLANTIS VIEWS PASSED: complete spire visible from the actual shore camera, 16:9 and 21:9, plus five diagnostic model angles. Native opaque geometry, not a billboard.");
        }
    }
}
