Shader "SevenBells/Meteor Crust"
{
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        struct Varyings {float4 pos:SV_POSITION;float3 rockDir:TEXCOORD0;float3 normal:TEXCOORD1;float3 world:TEXCOORD2;};
        Varyings Vert(float3 p:POSITION,float3 normal:NORMAL){
            Varyings o;
            float3 q=normalize(normal);
            // Three broad bevels give the rolling silhouette a cut corner at game resolution.
            float cut=max(max(dot(q,normalize(float3(.8,.6,.2))),dot(q,normalize(float3(-.1,-.6,.9)))),
                          dot(q,normalize(float3(-.6,.5,-.6))));
            p*=min(1,.845/max(cut,.001));
            o.rockDir=q;o.normal=TransformObjectToWorldNormal(q);o.world=TransformObjectToWorld(p);
            o.pos=TransformWorldToHClip(o.world);return o;
        }
        ENDHLSL
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i):SV_Target{
                float3 n=normalize(i.normal),q=normalize(i.rockDir);
                float3 face=normalize(cross(ddy(i.world),ddx(i.world)));
                float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                face=dot(face,eye)<0?-face:face;
                float k=dot(normalize(n+.62*face),normalize(float3(-.48,.78,-.37)));
                float3 ink=float3(.30,.095,.17), shade=float3(.45,.15,.21), copper=float3(.69,.245,.18);
                float3 color=lerp(shade,copper,smoothstep(.12,.16,k));
                color=lerp(color,float3(.95,.48,.23),smoothstep(.72,.76,k));
                // Six broad plates meet along stable, angular seams on every side of the rolling core.
                float3 plates=abs(float3(.87*q.x+.49*q.z,.94*q.y+.21*q.x,-.49*q.x+.87*q.z)+float3(.09,-.045,.02));
                float largest=max(max(plates.x,plates.y),plates.z);
                float middle=plates.x+plates.y+plates.z-largest-min(min(plates.x,plates.y),plates.z);
                float split=largest-middle;
                float aa=max(.014,.65*fwidth(split));
                color=lerp(color,float3(1,.50,.10),1-smoothstep(.112-aa,.112+aa,split));
                color=lerp(color,float3(1,.92,.48),1-smoothstep(.048-aa,.048+aa,split));
                float inside=saturate(dot(n,eye));color=lerp(ink,color,smoothstep(.28,.39,inside));
                #ifndef UNITY_COLORSPACE_GAMMA
                color=SRGBToLinear(color);
                #endif
                return half4(color,1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags {"LightMode"="DepthOnly"} ColorMask 0 ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Depth
            half4 Depth(Varyings i):SV_Target{return 0;}
            ENDHLSL
        }
    }
}
