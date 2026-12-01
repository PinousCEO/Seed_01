Shader "Seven Bells/Painted Clay"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; half3 normalWS:TEXCOORD0; half3 color:TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS=TransformObjectToWorldNormal(input.normalOS);
                o.color=input.color.rgb;
                return o;
            }
            half4 Frag(Varyings f):SV_Target
            {
                half3 n=normalize(f.normalWS);
                half key=dot(n,normalize(half3(-.48,.78,-.54)));
                half lambert=smoothstep(-.62,.93,key);
                half3 paint=f.color*lerp(half3(.69,.72,.81),half3(1.05,1.035,1.015),lambert);
                paint+=half3(.045,.032,.020)*smoothstep(.77,1.0,key);
                #ifndef UNITY_COLORSPACE_GAMMA
                paint=SRGBToLinear(saturate(paint));
                #endif
                return half4(paint,1);
            }
            ENDHLSL
        }
    }
}
