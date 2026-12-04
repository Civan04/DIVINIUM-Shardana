using System.Collections;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    // Visual-only prelude. CombatController owns the input/save lock and the covered handoff.
    [DisallowMultipleComponent,DefaultExecutionOrder(200)]
    public sealed class CombatEncounterEntrance : MonoBehaviour
    {
        [SerializeField] private EncounterEntranceStyle style;
        [SerializeField] private Transform[] bodies=System.Array.Empty<Transform>();
        [SerializeField] private Transform lid;
        private Vector3[] positions,scales;
        private Quaternion[] rotations;
        private Quaternion lidRotation;
        private Camera cameraView;
        private Transform playerTarget;
        private float cameraFov;
        private bool captured;
        public bool IsPlaying=>captured;
        public EncounterEntranceStyle Style=>style;
        public float Duration=>style==EncounterEntranceStyle.InfestedChest?.76f:style==EncounterEntranceStyle.Atlantean?.65f:.6f;
        public float Progress {get;private set;}

        public void Configure(EncounterEntranceStyle entrance,Transform[] visuals,Transform cover=null)
        {style=entrance;bodies=visuals??System.Array.Empty<Transform>();lid=cover;}

        public IEnumerator Play()
        {
            if(style==EncounterEntranceStyle.Default||GameSettingsStore.ReduceMotion||GameSettingsStore.ReduceFlashes)yield break;
            Capture();float elapsed=0;
            try
            {
                while(elapsed<Duration)
                {
                    if(GameSaveSession.IsRestoring)yield break;
                    elapsed+=Time.unscaledDeltaTime;Progress=Mathf.Clamp01(elapsed/Duration);
                    ApplyPose(Progress);yield return null;
                }
                // Keep the pose until the transition has completely covered the world.
            }
            finally {if(elapsed<Duration)Restore();}
        }

        private void Capture()
        {
            Restore();positions=new Vector3[bodies.Length];scales=new Vector3[bodies.Length];rotations=new Quaternion[bodies.Length];
            for(int i=0;i<bodies.Length;i++)if(bodies[i]!=null)
            {positions[i]=bodies[i].localPosition;scales[i]=bodies[i].localScale;rotations[i]=bodies[i].localRotation;}
            if(lid!=null)lidRotation=lid.localRotation;
            cameraView=Camera.main;if(cameraView!=null)cameraFov=cameraView.fieldOfView;
            var player=FindFirstObjectByType<PlayerMotor>();
            playerTarget=player!=null?player.transform:null;
            if(player!=null)foreach(var sprite in GetComponentsInChildren<PlayerSpritePresenter>())sprite.FaceTowards(player.transform.position);
            captured=true;Progress=0;
        }

        private void LateUpdate(){if(captured)ApplyPose(Progress);}

        internal void ApplyPose(float progress)
        {
            if(!captured)return;
            float eased=progress*progress*(3-2*progress);
            for(int i=0;i<bodies.Length;i++)
            {
                var body=bodies[i];if(body==null)continue;
                Vector3 origin=body.parent!=null?body.parent.TransformPoint(positions[i]):positions[i];
                Vector3 direction=playerTarget==null?Vector3.zero:Vector3.ProjectOnPlane(playerTarget.position-origin,Vector3.up).normalized;
                Vector3 localDirection=body.parent!=null?body.parent.InverseTransformVector(direction):direction;
                Vector3 offset=Vector3.zero,scale=Vector3.one;
                if(style==EncounterEntranceStyle.Atlantean)offset=localDirection*(.22f*eased);
                else if(style==EncounterEntranceStyle.Limarra)
                {
                    float squash=Mathf.Sin(Mathf.Clamp01(progress/.35f)*Mathf.PI)*.14f;
                    float hop=Mathf.Sin(Mathf.Clamp01((progress-.28f)/.72f)*Mathf.PI)*.24f;
                    offset=Vector3.up*hop+localDirection*(.12f*eased);scale=new Vector3(1+squash,1-squash,1+squash);
                }
                else if(style==EncounterEntranceStyle.Blob)
                {offset=localDirection*(.2f*eased);scale=new Vector3(1+.12f*eased,1-.07f*eased,1+.08f*eased);}
                else if(style==EncounterEntranceStyle.InfestedChest)
                {
                    offset=localDirection*(.18f*Mathf.SmoothStep(0,1,Mathf.Clamp01((progress-.5f)*2)));
                    body.localRotation=rotations[i]*Quaternion.Euler(0,0,Mathf.Sin(progress*30)*.9f*(1-eased));
                }
                body.localPosition=positions[i]+offset;body.localScale=Vector3.Scale(scales[i],scale);
            }
            if(lid!=null)lid.localRotation=lidRotation*Quaternion.Euler(66*Mathf.SmoothStep(0,1,Mathf.Clamp01((progress-.3f)/.5f)),0,0);
            if(cameraView!=null)cameraView.fieldOfView=cameraFov-(style==EncounterEntranceStyle.InfestedChest?2.2f:1.5f)*eased;
        }

        public void Restore()
        {
            if(!captured)return;
            for(int i=0;i<bodies.Length;i++)if(bodies[i]!=null)
            {bodies[i].localPosition=positions[i];bodies[i].localScale=scales[i];bodies[i].localRotation=rotations[i];}
            if(lid!=null)lid.localRotation=lidRotation;
            if(cameraView!=null)cameraView.fieldOfView=cameraFov;
            captured=false;cameraView=null;playerTarget=null;Progress=0;
        }
        private void OnDisable()=>Restore();
        private void OnDestroy()=>Restore();
    }
}
