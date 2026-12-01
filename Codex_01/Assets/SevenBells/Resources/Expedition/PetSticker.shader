// Illustrated stickers for companion skills: one atlas, tinted and faded per vertex.
Shader "SevenBells/Pet Sticker"
{
    Properties { _MainTex("Atlas",2D)="white"{} [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth test",Float)=8 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off ZTest [_ZTest] Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Attributes { float4 position:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 clip:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Varyings Vert(Attributes v){ Varyings o; o.clip=TransformObjectToHClip(v.position.xyz); o.uv=v.uv; o.color=v.color; return o; }
            half4 Frag(Varyings i):SV_Target
            {
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                // color.rgb above mid-grey washes the art towards white for a hit flash.
                c.rgb=lerp(c.rgb,half3(1,1,1),saturate(i.color.r*2-1));
                c.a*=i.color.a;
                return c;
            }
            ENDHLSL
        }
    }
}
