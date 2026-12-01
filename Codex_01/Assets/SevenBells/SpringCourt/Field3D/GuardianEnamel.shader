Shader "SevenBells/Painted Guardian"
{
    Properties
    {
        _BaseMap ("Pigment", 2D) = "white" {}
        _HitFlash ("Hit", Range(0,1)) = 0
        _Vanishing ("Dissolve", Range(0,1)) = 0
        [HideInInspector] _Cull ("Culling", Float) = 2
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline"}
        Pass
        {
            Name "Lacquer"
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/SevenBells/SpringCourt/Field3D/SpellBounce.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            half _HitFlash, _Vanishing;
            CBUFFER_END
            struct Input { float3 positionOS:POSITION; half3 normalOS:NORMAL; half4 paint:COLOR; float2 uv:TEXCOORD0; };
            struct Surface { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half4 paint:COLOR; float2 uv:TEXCOORD2; };
            Surface Vert(Input a)
            {
                Surface o;
                o.world = TransformObjectToWorld(a.positionOS);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(a.normalOS);
                o.uv = a.uv;
                o.paint = a.paint;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                o.paint.rgb = SRGBToLinear(a.paint.rgb);
                #endif
                return o;
            }
            half4 Frag(Surface s):SV_Target
            {
                if (_Vanishing > 0)
                    clip(InterleavedGradientNoise(s.pos.xy, 0) - _Vanishing);
                half4 brush = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv);
                half3 pigment = lerp(s.paint.rgb, brush.rgb, s.paint.a * smoothstep(.1h,.8h,brush.a));
                half3 n = normalize(s.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(s.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(s.world));
                half exposure = .91h + .16h*saturate(dot(n,sun.direction));
                half rim = pow(1-saturate(dot(n,v)),3)*saturate(n.y+.36h);
                half gloss = pow(saturate(dot(n,normalize(v+sun.direction))),40);
                half3 lit = pigment * exposure * lerp(.82h,1.h,sun.shadowAttenuation);
                lit += rim * half3(.024,.038,.061) + gloss * .055h * sun.color;
                lit+=SpellBounce(s.world,pigment);
                return half4(lerp(lit,half3(1,.94,.83),.68h*_HitFlash),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
