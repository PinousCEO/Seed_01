Shader "SevenBells/Overshot mill water"
{
    Properties
    {
        _MainTex ("Plaza painting",2D)="white" {}
        _Sunlight ("Local sunlight",2D)="white" {}
        _StageY ("Axle height",Float)=0
        _Clock ("Water clock",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "MillFlow.cginc"
            #include "MillShadowSampling.cginc"
            sampler2D _MainTex;
            float4x4 _LightSpace;
            float _StageY, _Clock;
            struct Vertex { float4 pos:POSITION; float4 uv:TEXCOORD0; half4 kind:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; float3 local:TEXCOORD1; float3 light:TEXCOORD2; half kind:TEXCOORD3; };
            Pixel vert(Vertex v)
            {
                Pixel o; o.uv=v.uv; o.kind=v.kind.a;
                if(v.kind.a>.65)
                {
                    float passTime=_Clock-v.uv.x;
                    float freeEdge=smoothstep(.28,.84,v.uv.z)*v.uv.w;
                    if(v.kind.a<.9)freeEdge*=smoothstep(-.955,-.81,v.pos.y);
                    float ripple=sin(passTime*10.2+v.uv.y*3.1)+.47*sin(passTime*16.7-v.uv.y*5.3);
                    v.pos.z+=.016*freeEdge*ripple;
                    v.pos.x+=.007*freeEdge*sin(passTime*8.1+v.uv.y);
                }
                o.pos=UnityObjectToClipPos(v.pos);
                o.local=mul(unity_ObjectToWorld,v.pos).xyz-float3(0,_StageY,0);
                o.light=mul(_LightSpace,float4(o.local,1)).xyz;
                return o;
            }
            half3 RiverPaint(float pathOffset,float across)
            {
                float x=lerp(325,290,pathOffset);
                float y=74.5+(325-x)*.345+(across-.5)*4.15;
                half3 color=tex2D(_MainTex,float2(x/610,1-y/(610*4.0/3))).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                color=LinearToGammaSpace(color);
                #endif
                return color;
            }
            half4 frag(Pixel i):SV_Target
            {
                clip(i.local.y+.964);
                half3 c; half alpha;
                if(i.kind<.1)
                {
                    c=half3(.84,.94,.91); alpha=.84;
                }
                else if(i.kind<.60)
                {
                    half2 wave=MillBrush(_Clock*.47+i.local.x*.42,i.uv.y);
                    c=lerp(half3(.30,.48,.48),half3(.66,.85,.81),.26*wave.x+.67*wave.y);
                    alpha=.34+.17*wave.x;
                }
                else
                {
                    float localTime=_Clock-i.uv.x;
                    float v=i.uv.y, air=i.uv.z;
                    half2 wave=MillBrush(localTime,v);
                    float brush=frac(-localTime*.69);
                    half3 pigment=lerp(RiverPaint(brush,v),RiverPaint(frac(brush+.5),v),abs(brush*2-1));
                    c=lerp(half3(.22,.60,.73),pigment,.66)+half3(.045,.053,.037)*(wave.x-.48);
                    c=lerp(c,half3(.83,.95,.91),saturate((.28+.48*air)*wave.y+.12*air*wave.x));
                    float feather=max(fwidth(v)*.66,.025)+air*.034;
                    float edge=min(v,1-v)-.026*air*(.5+.5*sin(localTime*11.3+5*v));
                    alpha=smoothstep(0,feather,edge)*i.uv.w;
                    if(i.kind<.90)
                    {
                        // The returning sheet thins into translucent strands between each lip and the river.
                        float notch=abs(v-.48-.12*sin(localTime*7.5));
                        float split=(1-smoothstep(.016,.105,notch))*smoothstep(.52,.88,air);
                        c=lerp(half3(.27,.56,.61),c,.42+.49*wave.x);
                        alpha*=(.39+.46*wave.x+.14*wave.y)*(1-.67*split);
                    }
                    else alpha*=.92+.05*air;
                }
                c*=lerp(half3(1,1,1),half3(.85,.92,.96),MillShade(i.light,1.8,.004));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                return half4(c,alpha);
            }
            ENDCG
        }
    }
}
