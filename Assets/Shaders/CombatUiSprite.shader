Shader "Divinium/UI/Combat Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _CombatOutline ("Selection contour", Color) = (0,0,0,0)
        _CombatOutlineWidth ("Contour width", Float) = 1
        _CombatOutlineUv ("Sprite UV bounds", Vector) = (0,0,1,1)
        _CombatSink ("KO visual descent", Float) = 0
        _CombatGroundY ("KO ground height", Float) = 0
        _CombatKnockoutClip ("KO ground clipping", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp]
            ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct Input { float4 position : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Interpolators { float4 position : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Color, _ClipRect, _TextureSampleAdd, _CombatOutline, _CombatOutlineUv;
            float _CombatOutlineWidth;
            float _CombatSink, _CombatGroundY, _CombatKnockoutClip;
            Interpolators Vert(Input input)
            {
                Interpolators output;
                UNITY_SETUP_INSTANCE_ID(input); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                input.position.y -= _CombatSink;
                output.local = input.position; output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv; output.color = input.color * _Color;
                return output;
            }
            float4 Frag(Interpolators input) : SV_Target
            {
                if (_CombatKnockoutClip > .5) clip(input.local.y - _CombatGroundY);
                float4 color = (tex2D(_MainTex, input.uv) + _TextureSampleAdd) * input.color;
                if (_CombatOutline.a > 0 && color.a < .5)
                {
                    float alpha = 0;
                    for (int x = -1; x <= 1; x++)
                        for (int y = -1; y <= 1; y++)
                        {
                            float2 uv = input.uv + float2(x, y) * _MainTex_TexelSize.xy * _CombatOutlineWidth;
                            float inside = step(_CombatOutlineUv.x, uv.x) * step(uv.x, _CombatOutlineUv.z) *
                                step(_CombatOutlineUv.y, uv.y) * step(uv.y, _CombatOutlineUv.w);
                            alpha = max(alpha, tex2D(_MainTex, uv).a * inside);
                        }
                    color = float4(_CombatOutline.rgb, alpha * input.color.a * _CombatOutline.a);
                }
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.local.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
