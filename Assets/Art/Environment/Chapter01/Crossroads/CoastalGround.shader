Shader "DIVINIUM/Coastal Ground"
{
    Properties
    {
        _BaseMap("Ground detail", 2D) = "white" {}
        _GrassColor("Coastal grass", Color) = (.50,.62,.38,1)
        _DryColor("Dry grass", Color) = (.57,.57,.38,1)
        _SandColor("Quartz shore", Color) = (.78,.79,.68,1)
        _PathColor("Worn path", Color) = (.65,.64,.48,1)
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
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _GrassColor, _DryColor, _SandColor, _PathColor;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half4 color:COLOR; half fog:TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS=p.positionCS;output.positionWS=p.positionWS;
                output.normalWS=TransformObjectToWorldNormal(input.normalOS);
                output.color=input.color;output.fog=ComputeFogFactor(p.positionCS.z);return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                half3 detail=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.positionWS.xz*.24).rgb;
                half3 ground=lerp(_GrassColor.rgb,_DryColor.rgb,input.color.b);
                ground=lerp(ground,_SandColor.rgb,input.color.g);
                ground=lerp(ground,_PathColor.rgb,input.color.r);
                ground*=lerp(half3(.91,.94,.89),saturate(detail*1.5+.3),.24);
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=ground;surface.alpha=1;surface.occlusion=1;surface.smoothness=.03;surface.normalTS=half3(0,0,1);
                InputData data=(InputData)0;
                data.positionWS=input.positionWS;data.normalWS=normalize(input.normalWS);
                data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
                data.shadowCoord=TransformWorldToShadowCoord(input.positionWS);
                data.bakedGI=SampleSH(data.normalWS);data.shadowMask=half4(1,1,1,1);
                data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);
                half4 color=UniversalFragmentPBR(data,surface);color.rgb=MixFog(color.rgb,input.fog);return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 DepthVert(float4 positionOS:POSITION):SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 DepthFrag():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
