Shader "DIVINIUM/World Ability Highlight"
{
    Properties
    {
        _Color ("Color", Color) = (0.4, 0.8, 1, 0.32)
        _UseClip ("Clip to reveal space", Float) = 0
        _ClipMin ("Reveal minimum", Vector) = (0,0,0,0)
        _ClipMax ("Reveal maximum", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+76" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _UseClip;
            float4 _ClipMin, _ClipMax;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output; output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz); return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                if (_UseClip > .5)
                {
                    float3 inside = min(input.positionWS - _ClipMin.xyz, _ClipMax.xyz - input.positionWS);
                    clip(min(inside.x, min(inside.y, inside.z)) + .015);
                }
                half light = .7h + .3h * abs(normalize(input.normalWS).y);
                return half4(_Color.rgb * light, _Color.a);
            }
            ENDHLSL
        }
    }
}
