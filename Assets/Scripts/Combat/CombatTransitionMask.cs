using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    public enum EncounterEntranceStyle { Default, Atlantean, Limarra, Blob, InfestedChest }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CombatTransitionMask : MaskableGraphic
    {
        [SerializeField, Range(4, 16)] private int bands = 8;
        [SerializeField, Min(1)] private float pixelStep = 8;
        [SerializeField, Range(0, .5f)] private float stagger = .25f;
        private float coverage;
        private EncounterEntranceStyle style;
        public float Coverage => coverage;
        public EncounterEntranceStyle Style => style;

        public void SetStyle(EncounterEntranceStyle value)
        {
            if(style==value)return;
            style=value;SetVerticesDirty();
        }

        public void SetCoverage(float value)
        {
            value = Mathf.Clamp01(value);
            if (coverage == value) return;
            coverage = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (coverage <= 0 || rect.width <= 0 || rect.height <= 0) return;
            if(style!=EncounterEntranceStyle.Default)
            {
                if(coverage>=1){Quad(mesh,rect.xMin,rect.yMin,rect.xMax,rect.yMax,color);return;}
                if(style==EncounterEntranceStyle.Limarra){Ripple(mesh,rect);return;}
                if(style==EncounterEntranceStyle.Blob||style==EncounterEntranceStyle.InfestedChest){Organic(mesh,rect);return;}
            }
            int count = Mathf.Max(1, bands);
            for (int row = 0; row < count; row++)
            {
                float delay = stagger * ((row * 3) % count) / Mathf.Max(1, count - 1);
                float progress = Mathf.Clamp01(coverage * (1 + stagger) - delay);
                if (progress <= 0) continue;
                float width = Mathf.Min(rect.width, Mathf.Ceil(rect.width * progress / Mathf.Max(1, pixelStep)) * Mathf.Max(1, pixelStep));
                float left = row % 2 == 0 ? rect.xMin : rect.xMax - width;
                float bottom = rect.yMin + rect.height * row / count;
                float top = rect.yMin + rect.height * (row + 1) / count;
                int index = mesh.currentVertCount;
                mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
                mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
                mesh.AddVert(new Vector3(left + width, top), color, Vector2.zero);
                mesh.AddVert(new Vector3(left + width, bottom), color, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index, index + 2, index + 3);
                if(style==EncounterEntranceStyle.Atlantean&&progress<1)
                {
                    float edge=row%2==0?left+width:left;
                    float accent=Mathf.Min(width,4);
                    Quad(mesh,edge-(row%2==0?accent:0),bottom,edge+(row%2==0?0:accent),top,new Color32(157,119,65,255));
                }
            }
        }

        private void Ripple(VertexHelper mesh,Rect rect)
        {
            const int segments=96;Vector2 centre=rect.center;
            for(int i=0;i<segments;i++)
            {
                Vector2 Direction(int n)=>new Vector2(Mathf.Cos(n*Mathf.PI*2/segments),Mathf.Sin(n*Mathf.PI*2/segments));
                Vector2 Outer(Vector2 d)=>centre+Vector2.Scale(d,rect.size*.5f)/Mathf.Max(Mathf.Abs(d.x),Mathf.Abs(d.y));
                Vector2 Inner(Vector2 d,int n)
                {
                    float ripple=.035f*Mathf.Sin(n*Mathf.PI*12/segments+coverage*9)*Mathf.Sin(coverage*Mathf.PI);
                    return centre+(Outer(d)-centre)*Mathf.Clamp01(1-coverage+ripple);
                }
                Vector2 a=Direction(i),b=Direction(i+1);int index=mesh.currentVertCount;
                mesh.AddVert(Outer(a),color,Vector2.zero);mesh.AddVert(Outer(b),color,Vector2.zero);
                mesh.AddVert(Inner(b,i+1),color,Vector2.zero);mesh.AddVert(Inner(a,i),color,Vector2.zero);
                mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
            }
        }

        private void Organic(VertexHelper mesh,Rect rect)
        {
            const int segments=64;
            for(int i=0;i<segments;i++)
            {
                float Height(int n)
                {
                    float wave=style==EncounterEntranceStyle.Blob
                        ? .075f*Mathf.Sin(n*.37f)+.035f*Mathf.Sin(n*.91f+1.4f)
                        : (n%4<2?.055f:-.055f);
                    return Mathf.Clamp01(coverage+wave*Mathf.Sin(coverage*Mathf.PI));
                }
                float x0=Mathf.Lerp(rect.xMin,rect.xMax,(float)i/segments),x1=Mathf.Lerp(rect.xMin,rect.xMax,(float)(i+1)/segments);
                float a=Height(i),b=Height(i+1);int index=mesh.currentVertCount;
                mesh.AddVert(new Vector2(x0,rect.yMin),color,Vector2.zero);mesh.AddVert(new Vector2(x1,rect.yMin),color,Vector2.zero);
                mesh.AddVert(new Vector2(x1,rect.yMin+rect.height*b*(style==EncounterEntranceStyle.Blob?1:.5f)),color,Vector2.zero);
                mesh.AddVert(new Vector2(x0,rect.yMin+rect.height*a*(style==EncounterEntranceStyle.Blob?1:.5f)),color,Vector2.zero);
                mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
                if(style!=EncounterEntranceStyle.InfestedChest)continue;
                index=mesh.currentVertCount;
                mesh.AddVert(new Vector2(x0,rect.yMax),color,Vector2.zero);mesh.AddVert(new Vector2(x1,rect.yMax),color,Vector2.zero);
                mesh.AddVert(new Vector2(x1,rect.yMax-rect.height*b*.5f),color,Vector2.zero);
                mesh.AddVert(new Vector2(x0,rect.yMax-rect.height*a*.5f),color,Vector2.zero);
                mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
            }
        }

        private static void Quad(VertexHelper mesh,float left,float bottom,float right,float top,Color tint)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(new Vector2(left,bottom),tint,Vector2.zero);mesh.AddVert(new Vector2(left,top),tint,Vector2.zero);
            mesh.AddVert(new Vector2(right,top),tint,Vector2.zero);mesh.AddVert(new Vector2(right,bottom),tint,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }
    }
}
