// 정산 때의 밤 (M10h S8c): 아래에 그려진 방에 푸른색을 곱하고, 침대 곁은 덜 어두운 달빛으로 남긴다. NightBackdrop 의 화면 전체 Image 한 장이 쓴다.
// 덮는 막이 아니라 곱하기라서 겉선과 털의 색차가 낮처럼 남는다 (알파로 덮으면 안개가 낀다). 곱은 렌더 공간 (선형) 에서 일어난다.
// 곱하는 색 = lerp(1, 색, 정점 알파): CanvasGroup 의 알파가 정점 알파로 오므로 걷히는 페이드가 그대로 산다.
// 달빛: 침대 칸의 가운데에서 _MoonRadii.x 칸까지 _MoonColor, _MoonRadii.y 칸에서 _NightColor (smoothstep). _MoonLight 가 0 이면 고른 밤이다 (침대가 없는 곳).
// 거리는 Image 의 UV (그림이 없는 Image 는 사각형 전체가 0–1) 에 사각형의 크기 (칸) 를 곱해 잰다. 텍스처는 읽지 않는다.
// RectMask2D 의 자르기는 받지 않는다 (화면 전체의 층이다). Mask 의 스텐실은 UGUI 의 기본 셰이더와 같이 받는다.
Shader "CatVillage/UI/NightBackdrop"
{
    Properties
    {
        // UGUI 가 Image 의 텍스처를 넣는 자리다. 읽지 않는다: 이 이름이 없으면 Image 가 오류를 남긴다.
        [PerRendererData] _MainTex ("Unused (UGUI)", 2D) = "white" {}
        _NightColor ("Night, far from the bed", Color) = (0.44, 0.51, 0.8, 1)
        _MoonColor ("Moonlight, by the bed", Color) = (0.66, 0.71, 0.92, 1)
        _Moon ("Bed centre (xy, 0-1 of the rect) and rect size in cells (zw)", Vector) = (0.5, 0.5, 1, 1)
        _MoonRadii ("Moonlight radii in cells (x full, y gone)", Vector) = (0.5, 2.9, 0, 0)
        _MoonLight ("Moonlight amount", Range(0, 1)) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        // 색은 아래의 것에 곱하고, 알파는 아래의 것을 그대로 둔다.
        Blend DstColor Zero, Zero One
        ColorMask [_ColorMask]

        Pass
        {
            Name "Night"

            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                fixed amount : COLOR;
                float2 cells : TEXCOORD0;
            };

            fixed4 _NightColor;
            fixed4 _MoonColor;
            float4 _Moon;
            float4 _MoonRadii;
            fixed _MoonLight;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.amount = input.color.a;

                // 침대 칸의 가운데에서 잰 자리 (칸). 화면비가 달라도 달빛이 둥글다.
                output.cells = (input.texcoord - _Moon.xy) * _Moon.zw;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float range = max(_MoonRadii.y - _MoonRadii.x, 0.0001);
                float fade = saturate((length(input.cells) - _MoonRadii.x) / range);
                float moon = (1.0 - fade * fade * (3.0 - 2.0 * fade)) * _MoonLight;
                fixed3 tint = lerp(_NightColor.rgb, _MoonColor.rgb, moon);
                return fixed4(lerp(fixed3(1.0, 1.0, 1.0), tint, input.amount), 1.0);
            }
            ENDCG
        }
    }
}
