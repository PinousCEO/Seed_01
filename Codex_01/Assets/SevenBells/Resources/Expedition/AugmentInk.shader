Shader "SevenBells/Augment Ink"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+35" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Vertex { float3 positionOS : POSITION; half4 pigment : COLOR; };
            struct Fragment { float4 positionCS : SV_POSITION; half4 pigment : COLOR; };
            Fragment Vert(Vertex input)
            {
                Fragment output;
                output.positionCS=TransformObjectToHClip(input.positionOS);
                output.pigment=input.pigment;
                #ifndef UNITY_COLORSPACE_GAMMA
                output.pigment.rgb=SRGBToLinear(output.pigment.rgb);
                #endif
                return output;
            }
            half4 Frag(Fragment input):SV_Target
            {
                clip(input.pigment.a-.008);
                return input.pigment;
            }
            ENDHLSL
        }
    }
}
