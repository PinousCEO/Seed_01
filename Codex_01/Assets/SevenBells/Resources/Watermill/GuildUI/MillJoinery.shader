Shader "SevenBells/Painted mill joinery"
{
    Properties
    {
        _MainTex ("Plaza painting",2D)="white" {}
        _Figure ("Painted oak figure",2D)="white" {}
        _Sun ("Sun direction",Vector)=(-.6,.8,-.3,0)
        _StageY ("Axle height",Float)=0
        _Sunlight ("Local sunlight",2D)="white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "MillShadowSampling.cginc"
            sampler2D _MainTex, _Figure;
            float4x4 _LightSpace;
            float3 _Sun;
            float _StageY,_ArtScale;
            struct Input { float4 pos:POSITION; float3 normal:NORMAL; float4 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; float3 normal:TEXCOORD1;
                float3 axleSpace:TEXCOORD2; float3 light:TEXCOORD3; half4 pigment:COLOR; };
            Varying vert(Input v)
            {
                Varying o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.axleSpace=mul(unity_ObjectToWorld,v.pos).xyz-float3(0,_StageY,0);
                o.light=mul(_LightSpace,float4(o.axleSpace,1)).xyz;
                o.pigment=v.color;
                return o;
            }
            half3 Pigment(float2 paper)
            {
                half3 c=tex2D(_MainTex,float2(paper.x/610,1-paper.y/(610*4.0/3))).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=LinearToGammaSpace(c);
                #endif
                return c;
            }
            half3 Timber(Varying i)
            {
                float3 n=normalize(i.normal);
                float u=.09+.82*i.uv.x;
                float x=159+88*u;
                half3 brush=Pigment(float2(x,176-(x-159)*.18+lerp(-2.8,2.8,i.uv.y)));
                half3 grain=clamp(brush/half3(.738,.487,.259),.75,1.23);
                // Use the oak grain inside a painted spoke. Its old rim and baked edge lighting are outside this sample.
                float uBoard=lerp(.045+i.uv.z*.16,.77+i.uv.z*.16,i.uv.x);
                float vBoard=lerp(.09,.87,i.uv.z<.5?i.uv.y:1-i.uv.y);
                half3 figure=tex2D(_Figure,float2((311+113*uBoard)/640,1-(244+22*vBoard)/512)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                figure=LinearToGammaSpace(figure);
                #endif
                float figureValue=clamp((dot(figure,half3(.38,.49,.13))-.60)*1.42+.99,.72,1.24);
                half3 base=i.pigment.rgb*lerp(1,grain*figureValue,.59*i.pigment.a);
                float sunlight=dot(n,_Sun);
                float shade=.81+.205*smoothstep(-.38,.69,sunlight)+.10*smoothstep(.62,.93,sunlight);
                float pocket=saturate((.29-abs(i.axleSpace.z))*3.2);
                float r=length(i.axleSpace.xy);
                shade*=1-.21*pocket*smoothstep(.61,.78,r)*(1-smoothstep(.90,1,r));
                float damp=1-smoothstep(-.92,-.42,i.axleSpace.y);
                half3 result=base*shade;
                result=lerp(result,result*half3(.76,.82,.85),damp*.56);
                float edgeLight=smoothstep(.77,.97,sunlight);
                result+=half3(.041,.034,.021)*edgeLight;
                // The adjacent trestle has fine umber joint lines and occasional pale checks along the grain.
                float2 perPixel=max(fwidth(i.uv.xy)*_ArtScale,.0001);
                float2 toEdge=min(i.uv.xy,1-i.uv.xy)/perPixel;
                float border=(1-smoothstep(.05,.70,min(toEdge.x,toEdge.y)))*i.uv.w;
                float strokeY=.25+.33*i.uv.z+.028*sin(7*i.uv.x+15*i.uv.z);
                float grainLine=(1-smoothstep(.08,.58,abs(i.uv.y-strokeY)/perPixel.y))*
                    smoothstep(.08,.27,i.uv.x)*(1-smoothstep(.58,.91,i.uv.x))*i.uv.w;
                result=lerp(result,half3(.95,.72,.43),.19*grainLine);
                return lerp(result,result*half3(.57,.52,.47),.75*border);
            }
            half4 frag(Varying i):SV_Target
            {
                clip(i.axleSpace.y+.962);
                half3 c=Timber(i);
                c*=lerp(half3(1,1,1),half3(.79,.80,.84),MillShade(i.light,1.3,.006));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                return half4(c,1);
            }
            ENDCG
        }
    }
}
