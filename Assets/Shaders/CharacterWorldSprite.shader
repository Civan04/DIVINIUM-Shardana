Shader "Divinium/Characters/World Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _MinimumLight ("Minimum readability", Range(0,1)) = .3
        _LightingStrength ("World lighting", Range(0,1)) = .85
        [PerRendererData] _CombatFlash ("Combat feedback", Color) = (0,0,0,0)
        [PerRendererData] _CombatOutline ("Combat outline", Color) = (0,0,0,0)
        [PerRendererData] _CombatOutlineWidth ("Combat outline width", Float) = 1
        [PerRendererData] _CombatOutlineUv ("Combat sprite UV bounds", Vector) = (0,0,1,1)
        [PerRendererData] _CombatSink ("KO visual descent", Float) = 0
        [PerRendererData] _CombatGroundY ("KO ground height", Float) = 0
        [PerRendererData] _CombatKnockoutClip ("KO ground clipping", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        float4 _MainTex_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _MinimumLight;
            half _LightingStrength;
            half4 _CombatFlash;
            half4 _CombatOutline;
            float _CombatOutlineWidth;
            float4 _CombatOutlineUv;
            float _CombatSink, _CombatGroundY, _CombatKnockoutClip;
        CBUFFER_END
        struct Attributes
        {
            float3 positionOS : POSITION;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float2 uv : TEXCOORD1;
            half3 normalWS : TEXCOORD2;
            half fog : TEXCOORD3;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Varyings Vert(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            SetUpSpriteInstanceProperties();
            input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
            output.positionWS = TransformObjectToWorld(input.positionOS);
            output.positionWS.y -= _CombatSink;
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(float3(0,0,-1));
            output.uv = input.uv;
            output.fog = ComputeFogFactor(output.positionCS.z);
            output.color = input.color * _Color * unity_SpriteColor;
            return output;
        }
        half4 SampleSprite(Varyings input)
        {
            if (_CombatKnockoutClip > .5) clip(input.positionWS.y - _CombatGroundY);
            half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
            half alpha = texel.a;
            if (_CombatOutline.a > 0 && alpha < .5h)
            {
                float2 stepUV = _MainTex_TexelSize.xy * _CombatOutlineWidth;
                // Sample whole sprite pixels, bounded to this frame when an atlas is used.
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        float2 uv = input.uv + float2(x, y) * stepUV;
                        half inside = step(_CombatOutlineUv.x, uv.x) * step(uv.x, _CombatOutlineUv.z) *
                            step(_CombatOutlineUv.y, uv.y) * step(uv.y, _CombatOutlineUv.w);
                        alpha = max(alpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * inside * input.color.a);
                    }
            }
            clip(alpha - .5h);
            return texel;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 texel = SampleSprite(input);
                if (texel.a < .5h)
                    return half4(MixFog(_CombatOutline.rgb * _CombatOutline.a, input.fog), 1);
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normalize(input.normalWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.vertexLighting = VertexLighting(input.positionWS, lighting.normalWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1,1,1,1);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = texel.rgb;
                surface.alpha = 1;
                surface.occlusion = 1;
                half3 lit = UniversalFragmentBlinnPhong(lighting, surface).rgb;
                half3 color = lerp(texel.rgb, max(lit, texel.rgb * _MinimumLight), _LightingStrength);
                color = lerp(color, _CombatFlash.rgb, saturate(_CombatFlash.a));
                return half4(MixFog(color, input.fog), texel.a);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            half4 Depth(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SampleSprite(input);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Normals
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Normals(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SampleSprite(input);
                half3 normal = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(normal);
                    return half4(PackFloat2To888(saturate(oct * .5 + .5)), 0);
                #else
                    return half4(normal, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
