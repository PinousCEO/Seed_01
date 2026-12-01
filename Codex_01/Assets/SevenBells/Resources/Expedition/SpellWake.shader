Shader "SevenBells/Spell Wake"
{
    Properties { [HideInInspector] _Destination("Destination blend",Float)=1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha [_Destination]
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Attributes { float4 position : POSITION; half4 tint : COLOR; };
            struct Varyings { float4 clip : SV_POSITION; half4 tint : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;o.clip=TransformObjectToHClip(v.position.xyz);
                o.tint=v.tint;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.tint.rgb=SRGBToLinear(o.tint.rgb);
                #endif
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                return half4(i.tint.rgb, i.tint.a*i.tint.a*1.65);
            }
            ENDHLSL
        }
    }
}
