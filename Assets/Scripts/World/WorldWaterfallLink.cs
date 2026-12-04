using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class WorldWaterfallLink : MonoBehaviour
    {
        [SerializeField] private Renderer upstream;
        [SerializeField] private Renderer downstream;
        [SerializeField] private float upstreamLevel;
        [SerializeField] private float downstreamLevel;
        [SerializeField] private float upstreamReferenceY;
        [SerializeField] private float downstreamReferenceY;
        [SerializeField,Min(.05f)] private float width=2;
        private Mesh originalMesh,dynamicMesh;
        private MeshFilter filter;
        private MeshRenderer surface;
        private const int Columns=20,Rows=10;
        private readonly Vector3[] vertices=new Vector3[(Columns+1)*(Rows+1)];
        private MaterialPropertyBlock properties;
        private static readonly string[] FlowProperties={"_WaterSpeed","_WaveSpeed"};
        private float previousUpper=float.NaN,previousLower=float.NaN;
        public bool IsFlowVisible=>surface!=null&&surface.enabled;
        public float UpstreamSurfaceHeight=>upstreamLevel+(upstream!=null?upstream.transform.position.y-upstreamReferenceY:0);
        public float DownstreamSurfaceHeight=>downstreamLevel+(downstream!=null?downstream.transform.position.y-downstreamReferenceY:0);

        public void Configure(Renderer upper,float upperLevel,Renderer lower,float lowerLevel,float channelWidth)
        {
            upstream=upper;downstream=lower;upstreamLevel=upperLevel;downstreamLevel=lowerLevel;
            upstreamReferenceY=upper.transform.position.y;downstreamReferenceY=lower.transform.position.y;width=channelWidth;
            previousUpper=previousLower=float.NaN;
        }
        private void LateUpdate()
        {
            surface??=GetComponent<MeshRenderer>();
            if(!GameSaveSession.IsGameplayReady||GameSaveSession.IsRestoring||CombatController.IsCombatActive)
            {surface.enabled=false;return;}
            RefreshGeometry();
            properties??=new MaterialPropertyBlock();
            var material=surface.sharedMaterial;
            foreach(var name in FlowProperties)
                properties.SetFloat(name,GameSettingsStore.ReduceMotion?0:material.GetFloat(name));
            surface.SetPropertyBlock(properties);
        }
        internal void RefreshGeometry()
        {
            surface??=GetComponent<MeshRenderer>();filter??=GetComponent<MeshFilter>();
            float upper=UpstreamSurfaceHeight,lower=DownstreamSurfaceHeight;
            bool visible=upstream!=null&&downstream!=null&&upper-lower>.025f;
            surface.enabled=visible;if(!visible)return;
            if(dynamicMesh==null)
            {
                originalMesh=filter.sharedMesh;dynamicMesh=new Mesh{name="Recessed water under the G bank"};
                var uv=new Vector2[vertices.Length];
                var triangles=new int[Columns*Rows*6];int index=0;
                for(int row=0;row<=Rows;row++)for(int column=0;column<=Columns;column++)
                {
                    int v=row*(Columns+1)+column;uv[v]=new Vector2((float)column/Columns,1-(float)row/Rows);
                    if(row==Rows||column==Columns)continue;
                    triangles[index++]=v;triangles[index++]=v+1;triangles[index++]=v+Columns+2;
                    triangles[index++]=v;triangles[index++]=v+Columns+2;triangles[index++]=v+Columns+1;
                }
                dynamicMesh.MarkDynamic();dynamicMesh.vertices=vertices;dynamicMesh.uv=uv;dynamicMesh.triangles=triangles;
                filter.sharedMesh=dynamicMesh;previousUpper=previousLower=float.NaN;
            }
            if(Mathf.Approximately(previousUpper,upper)&&Mathf.Approximately(previousLower,lower))return;
            float y=transform.position.y,drop=upper-lower;
            for(int row=0;row<=Rows;row++)for(int column=0;column<=Columns;column++)
            {
                float u=(float)column/Columns,t=(float)row/Rows;
                // Most of the drop stays inside the existing masonry conduit.
                float x=-.58f+.60f*t;
                float height=upper-y-(drop+.02f)*t*t;
                vertices[row*(Columns+1)+column]=new Vector3(x,height,(.5f-u)*width);
            }
            dynamicMesh.vertices=vertices;dynamicMesh.RecalculateNormals();dynamicMesh.RecalculateBounds();
            previousUpper=upper;previousLower=lower;
        }
        private void OnDisable()
        {
            if(surface!=null)surface.enabled=false;
            if(dynamicMesh==null)return;
            if(filter!=null)filter.sharedMesh=originalMesh;
            if(Application.isPlaying)Destroy(dynamicMesh);else DestroyImmediate(dynamicMesh);
            dynamicMesh=null;
            previousUpper=previousLower=float.NaN;
        }
    }
}
