Shader "DIVINIUM/Territory Ground"
{
    Properties
    {
        _BaseMap("Ground grain", 2D) = "white" {}
        _PathMask("Metric village paths", 2D) = "black" {}
        [HideInInspector] _DetailBounds("Metric path bounds", Vector) = (-256,-384,896,384)
        _UseMask("Abandoned gardens and courts", 2D) = "black" {}
        [HideInInspector] _UseBounds("Village use bounds", Vector) = (-80,-68,80,68)
        _BaseColor("Base", Color) = (1,1,1,1)
        _GrassColor("Coastal vegetation", Color) = (.30,.43,.21,1)
        _DryColor("Dry vegetation", Color) = (.53,.56,.33,1)
        _SandColor("Quartz shore", Color) = (.76,.79,.72,1)
        _PathColor("Trampled ground", Color) = (.57,.56,.46,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_PathMask); SAMPLER(sampler_PathMask);
            TEXTURE2D(_UseMask); SAMPLER(sampler_UseMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor, _GrassColor, _DryColor, _SandColor, _PathColor;
                float4 _DetailBounds, _UseBounds;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half4 color:COLOR; half fog:TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS=p.positionCS; output.positionWS=p.positionWS;
                output.normalWS=TransformObjectToWorldNormal(input.normalOS); output.color=input.color; output.fog=ComputeFogFactor(p.positionCS.z); return output;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float Noise(float2 p)
            {
                float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 p=input.positionWS.xz;
                float broad=Noise(p*.031)+Noise(p*.087)*.32;
                half3 ground=lerp(_GrassColor.rgb,_DryColor.rgb,smoothstep(.26,.93,broad));
                float sand=saturate(input.color.r);
                ground=lerp(ground,_SandColor.rgb,smoothstep(.05,.85,sand));
                ground=lerp(ground,half3(.43,.52,.50),smoothstep(.86,.99,sand)*.32);
                float2 useUV=(p-_UseBounds.xy)/(_UseBounds.zw-_UseBounds.xy);
                if(all(useUV>=0)&&all(useUV<=1))
                {
                    half3 use=SAMPLE_TEXTURE2D(_UseMask,sampler_UseMask,useUV).rgb;
                    ground=lerp(ground,_PathColor.rgb*.76,use.r*.8);
                    ground*=1-use.g*.22;
                    ground=lerp(ground,_PathColor.rgb*.92,use.b*.65);
                }
                float2 pathUV=(p-_DetailBounds.xy)/(_DetailBounds.zw-_DetailBounds.xy);
                float worn=0;
                if(all(pathUV>=0)&&all(pathUV<=1)) worn=SAMPLE_TEXTURE2D(_PathMask,sampler_PathMask,pathUV).r;
                worn=max(worn,input.color.b);
                float solidCentre=smoothstep(.82,.98,worn);
                worn=max(solidCentre*.9,worn*lerp(.35,1,Noise(p*.68)));
                ground=lerp(ground,_PathColor.rgb,worn*(.83+Noise(p*.17)*.17));
                half3 detail=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p*.32).rgb;
                ground*=lerp(.88,1.12,Noise(p*.49));
                ground*=lerp(half3(.94,.96,.92),saturate(detail*1.5+.28),.28);
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=ground; surface.alpha=1; surface.occlusion=1; surface.smoothness=.03; surface.normalTS=half3(0,0,1);
                InputData data=(InputData)0;
                data.positionWS=input.positionWS; data.normalWS=normalize(input.normalWS);
                data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
                data.shadowCoord=TransformWorldToShadowCoord(input.positionWS); data.bakedGI=SampleSH(data.normalWS);
                data.shadowMask=half4(1,1,1,1); data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);
                half4 color=UniversalFragmentPBR(data,surface); color.rgb=MixFog(color.rgb,input.fog); return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float4 p:POSITION):SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 Frag():SV_Target { return 0; }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
