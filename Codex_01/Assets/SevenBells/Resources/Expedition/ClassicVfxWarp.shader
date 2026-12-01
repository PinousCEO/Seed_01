// A refracting shock ring: bends the already drawn battlefield outwards from the blast.
Shader "SevenBells/Classic Vfx Warp"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+25" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            struct Attributes { float4 position:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 clip:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; float4 screen:TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.clip=TransformObjectToHClip(v.position.xyz);
                o.color=v.color; o.uv=v.uv; o.screen=ComputeScreenPos(o.clip); return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=i.uv*2-1; float r=length(p);
                float band=exp(-pow((r-.68)/.15,2))*smoothstep(1,.86,r);
                float2 push=p/max(r,.001)*band*i.color.a*.06;
                float2 uv=i.screen.xy/i.screen.w-push;
                half3 scene=SampleSceneColor(uv);
                // A faint bright lip on the leading edge sells the pressure front.
                scene+=i.color.rgb*band*band*.22*i.color.a;
                return half4(scene,saturate(band*3)*step(r,1));
            }
            ENDHLSL
        }
    }
}
