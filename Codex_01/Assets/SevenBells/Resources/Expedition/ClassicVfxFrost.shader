// Rime that creeps outwards over the floor in feathered, radial needles.
Shader "SevenBells/Classic Vfx Frost"
{
    Properties { _FlowTex("Noise",2D)="gray"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+24" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_FlowTex); SAMPLER(sampler_FlowTex);
            struct Attributes { float4 position:POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; };
            struct Varyings { float4 clip:SV_POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; };
            Varyings Vert(Attributes v){ Varyings o; o.clip=TransformObjectToHClip(v.position.xyz); o.uv=v.uv; o.color=v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb=SRGBToLinear(o.color.rgb);
                #endif
                return o; }
            half4 Frag(Varyings i):SV_Target
            {
                // uv.z = how far the rime has spread (0..1), uv.w = opacity.
                float2 p=i.uv.xy*2-1; float r=length(p); float a=atan2(p.y,p.x);
                half needles=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,float2(a*1.9,r*.35)).r;
                half fine=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,float2(a*5.1,r*.9+.3)).g;
                half patch=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,p*.6).b;
                float reach=i.uv.z*(.62+.5*needles+.16*fine);
                half cover=step(r,reach);
                half edge=step(abs(r-reach+.035),.035)*step(.02,i.uv.z);
                half sparkle=smoothstep(.72,.8,fine*patch*1.9);
                half3 col=needles*.6+fine*.4>.5?lerp(i.color.rgb,half3(1,1,1),.28):i.color.rgb*.82;
                col=lerp(col,lerp(i.color.rgb,half3(1,1,1),.85),edge);
                half alpha=saturate(cover*(needles*.6+fine*.4>.5?.6:.42)+edge*.85)*i.uv.w*smoothstep(1,.9,r);
                return half4(col,alpha);
            }
            ENDHLSL
        }
    }
}
