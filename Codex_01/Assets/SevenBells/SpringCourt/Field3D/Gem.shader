// 보석 전용: 카메라 기준 고정 조명으로 면마다 밝기가 달라지는 깎은 보석, 반사 하이라이트, 가장자리 광택, 외곽선.
Shader "SevenBells/Gem"
{
    Properties
    {
        _Glow ("내부 발광", Range(0,1)) = 0
        _Spec ("반사 세기", Range(0,2)) = 1
        _Rim ("가장자리 광택", Range(0,1)) = 0.18
        _OutlineWidth ("외곽선", Range(0,0.2)) = 0.06
        _OutlineColor ("외곽선 색", Color) = (0.08,0.05,0.1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Glow, _OutlineWidth, _Spec, _Rim; half4 _OutlineColor;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Gem"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 normalVS : TEXCOORD0; half4 color : TEXCOORD1; float3 posVS : TEXCOORD2; };
            V Vert(A i)
            {
                V o; float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.normalVS = normalize(mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(i.normalOS)));
                o.posVS = TransformWorldToView(ws); o.color = i.color; return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.normalVS);
                float3 v = float3(0, 0, 1);
                float3 l = normalize(float3(-0.45, 0.65, 0.62));
                half3 base = i.color.rgb;
                half ndl = saturate(dot(n, l));
                half3 col = base * (0.22 + 1.05 * ndl * ndl);
                // 아래쪽 면은 색이 짙어지고 위쪽 면은 밝아져 보석 속이 깊어 보입니다.
                col = lerp(col * 0.7, col, saturate(n.y * 0.5 + 0.6));
                half spec = pow(saturate(dot(reflect(-l, n), v)), 28) * 1.1 * _Spec;
                half spec2 = pow(saturate(dot(reflect(-normalize(float3(0.6, -0.2, 0.75)), n), v)), 18) * 0.25 * _Spec;
                half rim = pow(1 - saturate(dot(n, v)), 2.5) * _Rim;
                col += spec + spec2 + rim * (base + 0.3);
                col += base * _Glow * (0.6 + i.color.a);
                return half4(col, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; half4 color : TEXCOORD0; };
            V Vert(A i)
            {
                V o; float3 ws = TransformObjectToWorld(i.positionOS.xyz * (1 + _OutlineWidth));
                o.positionCS = TransformWorldToHClip(ws); o.color = i.color; return o;
            }
            half4 Frag(V i) : SV_Target { return half4(lerp(_OutlineColor.rgb, i.color.rgb * 0.25, 0.35), 1); }
            ENDHLSL
        }
    }
}
