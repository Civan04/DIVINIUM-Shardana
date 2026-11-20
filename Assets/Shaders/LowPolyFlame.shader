Shader "DIVINIUM/Low Poly Flame"
{
    Properties
    {
        _BaseMap ("Pixel Palette", 2D) = "white" {}
        _MotionScale ("Motion", Range(0, 1)) = 1
        _Sway ("Sway", Range(0, 0.2)) = 0.08
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _MotionScale;
                float _Sway;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 p = input.positionOS.xyz;
                float height = saturate(p.y);
                float phase = _Time.y * 3.5 + GetObjectToWorldMatrix()._m03 * 1.7 + GetObjectToWorldMatrix()._m23;
                p.x += sin(phase + height * 2.2) * _Sway * height * height * _MotionScale;
                p.z += cos(phase * 0.73 + height) * _Sway * 0.45 * height * height * _MotionScale;
                p.y *= 1 + sin(phase * 1.17) * 0.035 * _MotionScale;
                output.positionCS = TransformObjectToHClip(p);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            { return half4(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb, 1); }
            ENDHLSL
        }
    }
}
