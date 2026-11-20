using System;
using System.Collections.Generic;
using System.IO;
using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class VeinsCameraMotionProbe
    {
        [Serializable] private sealed class Sample{public string profile;public Vector3 player;public float angularSpeed,distance;}
        [Serializable] private sealed class Report{public List<Sample> samples=new List<Sample>();public float maximumAngularSpeed;}
        private static readonly Report report=new Report();
        private static int previousCamera;
        private static Quaternion previous;
        private static float previousTime;
        public static void SampleFrame(PlayerMotor player)
        {
            var camera=Camera.main;var controller=camera!=null?camera.GetComponent<ZoneCameraController>():null;if(controller==null||!controller.enabled)return;
            float elapsed=Time.unscaledTime-previousTime;float speed=0;
            if(previousCamera==camera.GetInstanceID()&&elapsed>0&&elapsed<.15f)
            {
                speed=Quaternion.Angle(previous,camera.transform.rotation)/elapsed;
                if(speed>48)throw new InvalidOperationException("Uncontrolled camera rotation: "+speed+" at "+player.transform.position);
            }
            previousCamera=camera.GetInstanceID();previous=camera.transform.rotation;previousTime=Time.unscaledTime;
            report.maximumAngularSpeed=Mathf.Max(report.maximumAngularSpeed,speed);
            if(report.samples.Count==0||Time.frameCount%15==0)report.samples.Add(new Sample{profile=controller.ActiveProfile?.name,player=player.transform.position,angularSpeed=speed,distance=controller.CurrentCameraDistance});
        }
        public static void WriteReport(string name){Directory.CreateDirectory("Library/CameraStability");File.WriteAllText("Library/CameraStability/"+name+".json",JsonUtility.ToJson(report,true));}
    }
}
