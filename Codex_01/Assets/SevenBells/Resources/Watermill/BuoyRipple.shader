Shader "SevenBells/Watermill/Ripples"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float phase : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.pos = TransformObjectToHClip(v.pos.xyz); o.uv = v.uv * 2 - 1;
                o.phase = frac(dot(UNITY_MATRIX_M._m03_m13, float2(.23,.41)) + _Time.y * .52);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float d = length(i.uv);
                float shadow = (1 - smoothstep(.42,.88,length(i.uv-float2(.035,-.055)))) * .43;
                float ring = (1-smoothstep(.009,.042,abs(d - lerp(.65,.97,i.phase))))
                    * sin(i.phase*3.14159) * saturate(.42+i.uv.x*.43-i.uv.y*.25);
                return half4(lerp(float3(.015,.10,.085),float3(.62,1,.91),ring/max(.001,shadow+ring)),saturate(shadow+ring));
            }
            ENDHLSL
        }
    }
}
