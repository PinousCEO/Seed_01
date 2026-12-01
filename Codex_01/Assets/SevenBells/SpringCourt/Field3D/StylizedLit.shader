// 스타일라이즈드 툰 셰이더: 버텍스 컬러 기반 색, 부드러운 2단 명암, 림 라이트, 그림자/SSAO, 바람 흔들림, 월드 노이즈 얼룩.
Shader "SevenBells/Stylized Lit"
{
    Properties
    {
        _BaseColor ("기본색", Color) = (1,1,1,1)
        _ShadeColor ("그늘 색조", Color) = (0.42,0.47,0.66,1)
        _ShadeStep ("명암 경계", Range(-1,1)) = 0.05
        _ShadeSoft ("명암 부드러움", Range(0.01,1)) = 0.35
        _RimColor ("림 색", Color) = (1,0.96,0.85,1)
        _RimStrength ("림 세기", Range(0,1)) = 0.28
        _Detail ("얼룩 세기", Range(0,0.5)) = 0.12
        _DetailScale ("얼룩 크기", Float) = 0.9
        _Wind ("바람 세기", Range(0,0.5)) = 0
        _WindSpeed ("바람 속도", Float) = 1.6
        [HDR] _EmissionColor ("발광", Color) = (0,0,0,1)
        _BaseMap ("잎 텍스처", 2D) = "white" {}
        _Cutoff ("투명 기준", Range(0,1)) = 0.5
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("투명 잘라내기", Float) = 0
        _Translucency ("역광 투과", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("면 컬링", Float) = 2
        _CoatMap ("Guardian surface pigment", 2D) = "gray" {}
        _GuardianFinish ("Guardian lacquer", Range(0,1)) = 0
        _Vanishing ("Defeat fade", Range(0,1)) = 0
        _HitFlash ("피격 번쩍임", Range(0,1)) = 0
        _OutlineWidth ("외곽선 두께", Range(0,0.05)) = 0
        _OutlineColor ("외곽선 색 (버텍스 컬러에 곱함)", Color) = (0.28,0.2,0.24,1)
        _CloudShadow ("구름 그림자", Range(0,1)) = 0.32
        _CloudScale ("구름 크기", Float) = 0.11
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/SevenBells/SpringCourt/Field3D/SpellBounce.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _ShadeColor, _RimColor, _EmissionColor, _OutlineColor;
            half _ShadeStep, _ShadeSoft, _RimStrength, _Detail, _DetailScale, _Wind, _WindSpeed, _Cutoff, _Translucency, _HitFlash, _OutlineWidth, _CloudShadow, _CloudScale, _GuardianFinish, _Vanishing;
            float4 _BaseMap_ST;
        CBUFFER_END
        TEXTURE2D(_CoatMap); SAMPLER(sampler_CoatMap);
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        void ClipDefeat(float2 pixel)
        {
            if (_Vanishing > 0) clip(InterleavedGradientNoise(pixel,0) - _Vanishing);
        }
        void Clip(float2 uv)
        {
            #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Cutoff);
            #endif
        }

        float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        // 버텍스 컬러 알파 = 흔들림 가중치 (풀 끝, 나뭇잎)
        float3 Sway(float3 positionWS, half weight)
        {
            if (_Wind <= 0) return positionWS;
            float t = _Time.y * _WindSpeed;
            float gust = sin(t * 0.7 + positionWS.x * 0.25 + positionWS.z * 0.18) * 0.5 + 0.5;
            float2 dir = float2(sin(t + positionWS.z * 0.9 + positionWS.x * 0.4), cos(t * 1.3 + positionWS.x * 0.7)) * (0.5 + gust);
            positionWS.xz += dir * _Wind * weight;
            return positionWS;
        }
        // 천천히 흘러가는 구름 그림자 (월드 xz)
        half CloudShade(float3 ws)
        {
            float2 p = ws.xz * _CloudScale + _Time.y * float2(0.035, 0.018);
            float c = Noise(float3(p.x, 3.7, p.y)) * 0.65 + Noise(float3(p.x * 2.3, 9.1, p.y * 2.3)) * 0.35;
            return 1 - smoothstep(0.48, 0.68, c) * _CloudShadow;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2; half fog : TEXCOORD3; float2 uv : TEXCOORD4; float3 posOS : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            Varyings Vert(Attributes input)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 ws = Sway(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                o.posOS=input.positionOS.xyz;
                o.positionWS = ws; o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color; o.fog = ComputeFogFactor(o.positionCS.z); o.uv = input.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                ClipDefeat(i.positionCS.xy);
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 albedo = i.color.rgb * _BaseColor.rgb;
                #if defined(_ALPHATEST_ON)
                    half4 leaf = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                    clip(leaf.a - _Cutoff);
                    albedo *= leaf.rgb;
                #endif
                float grain = Noise(i.positionWS * _DetailScale) * 0.65 + Noise(i.positionWS * _DetailScale * 3.1) * 0.35;
                albedo *= 1 + (grain - 0.5) * 2 * _Detail;

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                half ao = 1, directAo = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aof = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                    ao = aof.indirectAmbientOcclusion; directAo = aof.directAmbientOcclusion;
                #endif
                half ndl = dot(n, light.direction);
                half lit = smoothstep(_ShadeStep - _ShadeSoft * 0.5, _ShadeStep + _ShadeSoft * 0.5, ndl);
                lit *= lerp(1, light.shadowAttenuation, 0.85) * directAo * CloudShade(i.positionWS);
                half3 ambient = SampleSH(n);
                half3 shade = albedo * _ShadeColor.rgb * (ambient * 0.9 + 0.25);
                half3 bright = albedo * light.color * (0.86 + 0.14 * saturate(ndl)) + albedo * ambient * 0.22;
                half3 color = lerp(shade, bright, lit) * lerp(0.72, 1, ao);
                half rim = pow(saturate(1 - dot(n, v)), 3.2) * _RimStrength * (0.35 + 0.65 * lit);
                color += _RimColor.rgb * rim;
                half back = saturate(dot(v, -light.direction)) * _Translucency;
                color += albedo * light.color * back * back * 0.8;
                color += _EmissionColor.rgb * i.color.rgb;
                if (_GuardianFinish > 0)
                {
                    // Soft studio key on the muzzle, cool sky fill beneath armour.
                    // Keep small polished ridges legible in the combat and portrait cameras.
                    half3 weights=abs(TransformWorldToObjectNormal(n));
                    weights*=weights;weights*=weights; weights/=max(dot(weights,half3(1,1,1)),.001);
                    float3 p=i.posOS*2.7;
                    half3 coat=SAMPLE_TEXTURE2D(_CoatMap,sampler_CoatMap,p.zy).rgb*weights.x
                              +SAMPLE_TEXTURE2D(_CoatMap,sampler_CoatMap,p.xz).rgb*weights.y
                              +SAMPLE_TEXTURE2D(_CoatMap,sampler_CoatMap,p.xy).rgb*weights.z;
                    half dye=(.64+.71*coat.r)*(.91+.18*coat.g);
                    half3 pigment=lerp(half3(.93,1.02,1.07),half3(1.07,1,.93),coat.b);
                    albedo*=lerp(half3(1,1,1),dye*pigment,.22h*i.color.a);
                    half3 key=normalize(half3(-.54,.75,-.63));
                    half wrap=saturate(dot(n,key)*.58+.45);
                    half sky=saturate(n.y*.55+.45);
                    half3 fill=lerp(half3(.32,.29,.42),half3(.64,.71,.82),sky);
                    half3 body=albedo*(fill+wrap*half3(.74,.64,.48));
                    half gloss=pow(saturate(dot(n,normalize(key+v))),24);
                    half edge=pow(1-saturate(dot(n,v)),3)*sky;
                    color=(body+half3(.068,.057,.045)*gloss+half3(.032,.038,.052)*edge)
                        *lerp(.70,1,light.shadowAttenuation)*lerp(.74,1,ao);
                }
                color = lerp(color, half3(1, 0.97, 0.9), _HitFlash * 0.75);
                color += SpellBounce(i.positionWS,albedo);
                color = MixFog(color, i.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // 툰 외곽선: 뒷면을 법선 방향으로 부풀려 그립니다. 두께 0이면 그리지 않습니다 (몬스터 전용).
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(input);
                float3 ws = TransformObjectToWorld(input.positionOS.xyz) + TransformObjectToWorldNormal(input.normalOS) * _OutlineWidth;
                o.positionCS = _OutlineWidth > 0 ? TransformWorldToHClip(ws) : float4(2, 2, 2, 1);
                o.color = input.color; return o;
            }
            half4 Frag(Varyings i) : SV_Target { ClipDefeat(i.positionCS.xy); return half4(i.color.rgb * _OutlineColor.rgb, 1); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull [_Cull]
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct ShadowVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            ShadowVaryings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ShadowVaryings o; o.uv = input.uv;
                float3 ws = Sway(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                float3 nws = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir = normalize(_LightPosition - ws);
                #else
                    float3 dir = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, dir));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs; return o;
            }
            half4 Frag(ShadowVaryings i) : SV_Target { ClipDefeat(i.positionCS.xy); Clip(i.uv); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull [_Cull]
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct DepthVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            DepthVaryings Vert(Attributes input) { UNITY_SETUP_INSTANCE_ID(input); DepthVaryings o; o.uv = input.uv; o.positionCS = TransformWorldToHClip(Sway(TransformObjectToWorld(input.positionOS.xyz), input.color.a)); return o; }
            half Frag(DepthVaryings i) : SV_Target { ClipDefeat(i.positionCS.xy); Clip(i.uv); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull [_Cull]
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformWorldToHClip(Sway(TransformObjectToWorld(input.positionOS.xyz), input.color.a));
                o.normalWS = TransformObjectToWorldNormal(input.normalOS); o.uv = input.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { ClipDefeat(i.positionCS.xy); Clip(i.uv); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
