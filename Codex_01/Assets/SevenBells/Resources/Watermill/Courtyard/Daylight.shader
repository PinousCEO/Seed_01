Shader "SevenBells/Courtyard Daylight"
{
    Properties
    {
        _Chart ("Survey on vellum", 2D) = "white" {}
        _Foliage ("Leaf pigment", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct A { float4 p:POSITION; float3 n:NORMAL; half4 c:COLOR; float2 uv:TEXCOORD0; float2 material:TEXCOORD1; };
        float3 World(A a)
        {
            float3 p=TransformObjectToWorld(a.p.xyz);
            if (a.material.x > 6.5)
            {
                float gust=sin(_Time.y*1.19+p.z*.71)+.43*sin(_Time.y*1.83+p.x*1.2);
                p.x += .013*gust*saturate(p.y-.14);
            }
            return p;
        }
        ENDHLSL
        Pass
        {
            Name "Courtyard"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Chart); SAMPLER(sampler_Chart);
            TEXTURE2D(_Foliage); SAMPLER(sampler_Foliage);
            struct V { float4 clip:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 c:COLOR; nointerpolation float material:TEXCOORD3; };
            V Vert(A a)
            {
                V o;o.w=World(a);o.clip=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(a.n);o.c=a.c;o.uv=a.uv;o.material=a.material.x;return o;
            }
            float Hash(float2 p)
            {
                float3 h=frac(p.xyx*float3(.1031,.1030,.0973));h+=dot(h,h.yzx+33.33);
                return frac((h.x+h.y)*h.z);
            }
            float Noise(float2 p)
            {
                float2 f=frac(p),a=f*f*(3-2*f),i=floor(p);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),a.x),lerp(Hash(i+float2(0,1)),Hash(i+1),a.x),a.y);
            }
            half4 Frag(V i):SV_Target
            {
                float3 n=normalize(i.n),v=GetWorldSpaceNormalizeViewDir(i.w);
                Light light=GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 pigment=i.c.rgb;
                float kind=i.material;
                float2 surface=i.w.xz+i.w.y*float2(.28,.71);
                float fleck=Noise(surface*9.3);
                if (kind>.5 && kind<1.5)
                {
                    float field=Noise(i.w.xz*1.95)*.52+Noise(i.w.xz*6.2)*.32+fleck*.16;
                    pigment*=.913+.163*field+.034*smoothstep(.69,.83,fleck);
                }
                else if (kind>1.5 && kind<2.5)
                {
                    float2 uv=i.uv;
                    float wiggle=.37*sin(uv.x*2.3+uv.y*4)+.21*sin(uv.x*5.4+uv.y*9);
                    float grain=Noise(float2(uv.x*1.55,uv.y*19+wiggle));
                    float streak=smoothstep(.78,.965,grain);
                    float growth=sin(uv.y*106+2.6*wiggle+4.6*grain);
                    float detail=1-smoothstep(.5,2.4,fwidth(uv.y)*106);
                    pigment*=1.0+.13*(grain-.5)-.12*streak+.019*growth*detail;
                }
                else if (kind>5.5 && kind<6.5)
                    pigment=LinearToSRGB(SAMPLE_TEXTURE2D(_Chart,sampler_Chart,i.uv).rgb);
                else if (kind>6.5)
                {
                    float2 leaves=surface*4.7;
                    float cluster=Noise(leaves+1.22*Noise(surface*2.6));
                    pigment*=lerp(float3(.89,.94,.95),float3(1.10,1.07,.99),smoothstep(.25,.76,cluster));
                    if(kind>7.5)
                    {
                        float3 weights=abs(n);weights*=weights;weights/=max(.001,weights.x+weights.y+weights.z);
                        float3 tile=i.w*.51;
                        float brush=weights.x*SAMPLE_TEXTURE2D(_Foliage,sampler_Foliage,tile.zy).r
                            +weights.y*SAMPLE_TEXTURE2D(_Foliage,sampler_Foliage,tile.xz).r
                            +weights.z*SAMPLE_TEXTURE2D(_Foliage,sampler_Foliage,tile.xy).r;
                        pigment*=lerp(float3(.80,.86,.90),float3(1.15,1.13,1.02),smoothstep(.30,.73,brush));
                    }
                }
                else pigment*=.978+.047*fleck;
                float wrap=saturate(dot(n,light.direction)*.77+.24);
                float shadow=lerp(.20,1,light.shadowAttenuation);
                float lambert=wrap*shadow;
                float sky=saturate(n.y*.5+.5);
                float3 fill=lerp(float3(.51,.58,.63),float3(.69,.75,.81),sky);
                fill*=lerp(float3(.65,.69,.74),1,i.c.a);
                float3 lit=fill + float3(.413,.340,.235)*lambert;
                lit+=.030*sky*shadow;
                if(kind>4.5 && kind<5.5)lit=max(lit,float3(.96,.91,.83));
                float3 color=pigment*lit;
                float haze=smoothstep(11,29,i.w.z)*.48;
                color=lerp(color,float3(.697,.802,.78),haze);
                return half4(SRGBToLinear(saturate(color)),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 ShadowVert(A a):SV_POSITION
            {
                float3 n=TransformObjectToWorldNormal(a.n);
                float4 p=TransformWorldToHClip(ApplyShadowBias(World(a),n,_LightDirection));
                return ApplyShadowClamping(p);
            }
            half4 ShadowFrag():SV_Target{return 0;}
            ENDHLSL
        }
    }
}
