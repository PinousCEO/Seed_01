Shader "SevenBells/Faceted Spell"
{
    Properties { [HideInInspector] _PaintedSchool("Surface response",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+12" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZTest LEqual
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _PaintedSchool;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.color = i.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                float3 normal = normalize(cross(ddy(i.world), ddx(i.world)));
                normal = dot(normal,eye) < 0 ? -normal : normal;
                Light sceneKey=GetMainLight();
                float3 key=dot(sceneKey.direction,sceneKey.direction)>.1 ? sceneKey.direction : normalize(float3(-.48,.82,-.30));
                half light = saturate(dot(normal,key));
                half tone = .57 + .29*smoothstep(.24,.29,light) + .29*smoothstep(.68,.73,light);
                half glint = smoothstep(.944,.959,saturate(dot(normal,normalize(key+eye))));
                half3 pigment = i.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                pigment = SRGBToLinear(pigment);
                #endif
                half heat = i.color.a;
                half3 value = pigment * (tone + .30*heat);
                value += (.075 + .17*heat) * glint * lerp(pigment,half3(1,1,1),0.42);
                if(_PaintedSchool>.5){
                    // Fire emits its painted bands. Foliage has a diffuse fold;
                    // a narrow glint belongs only to an edge of sunlit metal.
                    half diffuse=.73+.29*smoothstep(.21,.55,light);
                    half emissive=_PaintedSchool<1.5?.97:(_PaintedSchool<3.5?1.02:diffuse);
                    value=pigment*(emissive+.10*heat);
                    if(_PaintedSchool>4.5)value+=pigment*.12*glint*heat;
                }
                return half4(value,1);
            }
            ENDHLSL
        }
    }
}
