Shader "SevenBells/Courtyard Millwater"
{
    Properties
    {
        _MillReflection("Reflected bank",2D)="black" {}
        _WaterMode("River, launder or falling water",Float)=0
        _PaddlePhase("Passing buckets",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+9" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MillReflection); SAMPLER(sampler_MillReflection);
            CBUFFER_START(UnityPerMaterial)
                float _WaterMode;
                float _PaddlePhase;
            CBUFFER_END
            struct A {float4 p:POSITION;half4 c:COLOR;float2 uv:TEXCOORD0;};
            struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;half4 c:COLOR;float4 screen:TEXCOORD2;};
            V Vert(A a)
            {
                V o;o.w=TransformObjectToWorld(a.p.xyz);o.uv=a.uv;o.c=a.c;
                if(_WaterMode<.5) o.w.y+=.012*sin(o.w.x*2.1+o.w.z*5+_Time.y*1.9);
                else if(_WaterMode>1.5 && a.uv.x>=2)
                {
                    float seed=frac(a.uv.x);
                    float f=frac(_PaddlePhase*(a.uv.x<3?2:3)+seed*1.64);
                    float spread=sin(seed*93.7);
                    o.w.x-=(.11+.29*seed)*f;
                    o.w.z+=spread*f*.32;
                    o.w.y+=f*(.69+.38*seed)-f*f*(a.uv.x<3?1.5:1.12);
                }
                else if(_WaterMode>1.5) o.w.x+=.016*sin(a.uv.x*11-a.uv.y*9+_Time.y*6)*a.uv.y;
                o.p=TransformWorldToHClip(o.w);o.screen=ComputeScreenPos(o.p);return o;
            }
            float hash(float2 p){float3 h=frac(p.xyx*.1031);h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
            float noise(float2 p){
                float2 b=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(b),hash(b+float2(1,0)),f.x),lerp(hash(b+float2(0,1)),hash(b+1),f.x),f.y);}
            half4 Frag(V i):SV_Target
            {
                float t=_Time.y;float2 p=i.w.xz;float3 color;
                Light key=GetMainLight(TransformWorldToShadowCoord(i.w));
                if(_WaterMode<.5)
                {
                    // World-space current follows the east-west bend. Both banks and the rotating wheel
                    // are reflected from their live geometry, with ripples distorting the reflected view.
                    float u=p.x*.92+p.y*.39, v=-p.x*.39+p.y*.92;
                    float2 a=float2(u*.92+t*.57,v*4.7);
                    float warp=noise(float2(u*1.7+t*.65,v*2.5));
                    float b=noise(a+warp*1.17),d=noise(a*float2(1.8,1.45)+float2(t*.27,3.1));
                    float2 uv=i.screen.xy/i.screen.w;
                    float2 ripple=(float2(b,d)-.5)*float2(.033,.018);
                    float3 refl=LinearToSRGB(SAMPLE_TEXTURE2D(_MillReflection,sampler_MillReflection,saturate(uv+ripple)).rgb);
                    color=lerp(i.c.rgb,refl,float3(.24,.31,.30));
                    color+=(b-.47)*float3(.11,.12,.105);
                    float streak=smoothstep(.68,.81,d+.12*(b-.5));
                    color+=streak*float3(.105,.131,.115);
                    float shore=min(i.uv.y,1-i.uv.y);
                    float foam=(1-smoothstep(.014,.087,shore))*(.31+.35*smoothstep(.36,.73,b));
                    float2 wake=(p-float2(-2.575,1.219))*float2(1,1.35);float r=length(wake);
                    foam+=exp(-r*3.2)*smoothstep(.16,.87,sin(r*28-t*5+warp*2))*.8;
                    foam+=exp(-r*r*13)*(.35+.35*d);
                    color=lerp(color,float3(.84,.94,.86),saturate(foam));
                }
                else if(_WaterMode<1.5)
                {
                    float f=noise(float2(i.uv.x*13+i.w.z*.72,i.w.x*1.1+i.w.z*1.6+t*1.3));
                    float glint=smoothstep(.69,.85,noise(float2(i.uv.x*19+i.w.x,i.w.z*2.4+t*1.9)));
                    color=lerp(float3(.27,.53,.55),float3(.67,.84,.76),.18+.62*f)+glint*.10;
                }
                else
                {
                    float strand=noise(float2(i.uv.x*21+.48*sin(i.uv.y*6-t*4),i.uv.y*3-t*3.8));
                    float thread=smoothstep(.47,.82,strand);
                    float rim=smoothstep(.36,.49,abs(i.uv.x-.5));
                    color=lerp(float3(.41,.72,.74),float3(.92,.97,.89),.18+thread*.58+rim*.18);
                    if(i.uv.x>=2) color=float3(.83,.93,.88);
                }
                color*=lerp(float3(.74,.82,.86),1,key.shadowAttenuation);
                return half4(SRGBToLinear(saturate(color)),1);
            }
            ENDHLSL
        }
    }
}
