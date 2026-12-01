// 스타일라이즈드 물: 버텍스 컬러 R = 물가까지의 거리(0 물가, 1 깊은 곳). 물가 밝은 띠, 깊이 색, 움직이는 물결과 반짝임.
Shader "SevenBells/Stylized Water"
{
    Properties
    {
        _Shallow ("얕은 물", Color) = (0.42,0.88,0.82,1)
        _Deep ("깊은 물", Color) = (0.07,0.52,0.74,1)
        _Foam ("물가 거품", Color) = (0.95,1,0.98,1)
        _FoamWidth ("거품 폭", Range(0,0.5)) = 0.12
        _Sparkle ("반짝임", Range(0,2)) = 0.6
        _Speed ("흐름 속도", Float) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Foam; half _FoamWidth, _Sparkle, _Speed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half4 color : TEXCOORD1; half fog : TEXCOORD2; };
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
            }
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                ws.y += sin(_Time.y * 1.3 + ws.x * 1.7 + ws.z * 1.1) * 0.015;
                o.positionWS = ws; o.positionCS = TransformWorldToHClip(ws); o.color = v.color; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float depth = saturate(i.color.r);
                float t = _Time.y * _Speed;
                float2 p = i.positionWS.xz;
                float wave = Noise(p * 1.6 + float2(t, t * 0.6)) * 0.6 + Noise(p * 3.7 - float2(t * 0.8, -t)) * 0.4;
                half3 col = lerp(_Shallow.rgb, _Deep.rgb, smoothstep(0.02, 0.9, depth + (wave - 0.5) * 0.06));
                // 물가 거품 띠와 그 안쪽 잔물결선
                float shore = 1 - smoothstep(_FoamWidth * 0.55, _FoamWidth, depth + (wave - 0.5) * 0.05);
                float ring = smoothstep(0.85, 1, sin((depth * 9 - t * 2.2) * 6.2831) * 0.5 + 0.5) * (1 - smoothstep(0.1, 0.42, depth)) * 0.55;
                col = lerp(col, _Foam.rgb, saturate(shore * 0.8 + ring * 0.08));
                // 햇빛 반짝임
                float glint = pow(saturate(Noise(p * 4.5 + float2(t * 1.4, -t)) * Noise(p * 3.1 - float2(t, t * .8))), 9) * 7;
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float2 cp = p * 0.11 + _Time.y * float2(0.035, 0.018);
                float cloud = Noise(cp * 1.0 + 3.7) * 0.65 + Noise(cp * 2.3 + 9.1) * 0.35;
                half sh = lerp(0.7, 1, light.shadowAttenuation) * (1 - smoothstep(0.48, 0.68, cloud) * 0.25);
                col = col * sh + glint * _Sparkle * light.color * sh;
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
