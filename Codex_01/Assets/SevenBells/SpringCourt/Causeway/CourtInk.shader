Shader "Seven Bells/Court Illustration"
{
    Properties {
        _MainTex ("Artwork", 2D) = "white" {}
        _StepGlow ("Landing highlight", Range(0,1)) = 0
        _HitFlash ("Impact glint", Range(0,1)) = 0
        _Vanishing ("Defeat fade", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float _StepGlow, _HitFlash, _Vanishing;
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Fragment { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Fragment Vert(Vertex input)
            {
                Fragment output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Fragment input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float2 edges = min(input.uv, 1.0 - input.uv);
                float rim = 1.0 - smoothstep(.035, .105, min(edges.x, edges.y));
                color.rgb = lerp(color.rgb, half3(1,.71,.31), _StepGlow * (.13 + .71 * rim));
                if (_HitFlash > 0 || _Vanishing > 0)
                {
                    // Object-space screentone stays attached to the moving silhouette.
                    float2 grid = input.uv * 18.0;
                    grid.x += .5 * fmod(floor(grid.y), 2.0);
                    float radius = length(frac(grid) - .5);
                    float aa = max(.025, fwidth(radius));
                    half paper = smoothstep(.20 - aa, .20 + aa, radius);
                    half3 impact = lerp(half3(.085,.06,.115), half3(1,.93,.73), paper);
                    color.rgb = lerp(color.rgb, impact, _HitFlash * .90);
                    float erasure = lerp(-aa, .74 + aa, _Vanishing);
                    color.a *= smoothstep(erasure - aa, erasure + aa, radius);
                }
                return color;
            }
            ENDHLSL
        }
    }
}
