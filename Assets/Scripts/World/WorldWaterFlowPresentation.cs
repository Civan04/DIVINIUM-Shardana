using DiviniumShardana.SaveSystem;
using DiviniumShardana.Puzzles;
using UnityEngine;

namespace DiviniumShardana.World
{
    public sealed class WorldWaterFlowPresentation : MonoBehaviour
    {
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private string interactionId;
        [SerializeField] private string defeatedEncounterId;
        [SerializeField] private PuzzleStateSaveComponent solvedState;
        [SerializeField] private string solvedId;
        [SerializeField] private WorldMechanismPresentation gate;
        [SerializeField] private Renderer[] surfaces=System.Array.Empty<Renderer>();
        [SerializeField] private float stoppedSpeed;
        [SerializeField] private float flowingSpeed=.035f;
        private MaterialPropertyBlock properties;
        private float speed;
        private bool initialized;
        public float CurrentSpeed => speed;
        public void Configure(ExplorationStateSaveComponent owner,string id,WorldMechanismPresentation mechanism,Renderer[] water)
        {state=owner;interactionId=id;defeatedEncounterId=string.Empty;solvedId=string.Empty;solvedState=null;gate=mechanism;surfaces=water??System.Array.Empty<Renderer>();}
        public void ConfigureEncounterFlow(ExplorationStateSaveComponent owner,string id,Renderer[] water)
        {state=owner;interactionId=string.Empty;defeatedEncounterId=id;solvedId=string.Empty;solvedState=null;gate=null;surfaces=water??System.Array.Empty<Renderer>();}
        public void ConfigurePuzzleFlow(ExplorationStateSaveComponent owner,PuzzleStateSaveComponent puzzles,string id,WorldMechanismPresentation mechanism,Renderer[] water)
        {Configure(owner,string.Empty,mechanism,water);solvedState=puzzles;solvedId=id;}
        private void OnEnable(){initialized=false;properties??=new MaterialPropertyBlock();}
        private void Update()
        {
            if(!GameSaveSession.IsGameplayReady)return;
            bool completed=!string.IsNullOrEmpty(solvedId)?solvedState!=null&&solvedState.IsPuzzleSolved(solvedId):state!=null&&(!string.IsNullOrEmpty(defeatedEncounterId)?state.IsEncounterDefeated(defeatedEncounterId):state.IsInteractionCompleted(interactionId));
            bool moving=completed&&gate?.IsAnimating!=true;
            float target=moving?flowingSpeed:stoppedSpeed;
            speed=!initialized||GameSaveSession.IsRestoring?target:Mathf.MoveTowards(speed,target,Time.unscaledDeltaTime*.06f);
            initialized=true;
            foreach(var surface in surfaces)
            {
                if(surface==null)continue;
                surface.GetPropertyBlock(properties);properties.SetFloat("_WaterSpeed",speed);surface.SetPropertyBlock(properties);
            }
        }
        private void OnDisable(){foreach(var surface in surfaces??System.Array.Empty<Renderer>())if(surface!=null)surface.SetPropertyBlock(null);}
    }
}
