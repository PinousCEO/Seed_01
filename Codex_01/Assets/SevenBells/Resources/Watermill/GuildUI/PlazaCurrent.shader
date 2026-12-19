Shader "SevenBells/Plaza millrace"
{
    Properties
    {
        [PerRendererData] _MainTex ("Plaza painting", 2D) = "white" {}
        _FlowMap ("Water mask and downstream direction", 2D) = "black" {}
        _Mill ("Mill mechanism", 2D) = "black" {}
        _Sunlight ("Mill shadow", 2D) = "white" {}
        _Clock ("Unscaled seconds", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil
        {
            Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp]
            ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "MillShadowSampling.cginc"
            #include "MillFlow.cginc"
            sampler2D _MainTex, _FlowMap, _Mill;
            float4 _ClipRect, _Landings[3];
            float4 _MillBounds, _WaterPlane;
            float4x4 _RiverSun;
            float _Clock;
            static const float ArtAspect=4.0/3.0;
            struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; half4 color:COLOR; };
            Pixel vert(Vertex v)
            {
                Pixel o; o.pos=UnityObjectToClipPos(v.vertex); o.local=v.vertex.xy;
                o.uv=v.uv; o.color=v.color; return o;
            }

            // Short, curved brush marks travel downstream in staggered groups.
            half Highlights(float2 p, float t)
            {
                float along=dot(p,float2(-.91,-.42));
                float crossStream=p.y-.48*p.x+.014*sin(9*p.x);
                float lane=floor(crossStream/.057);
                float seed=frac(sin(lane*17.13)*4375.21);
                float run=(along-t*(.042+.013*seed))/.206+seed;
                float x=frac(run)-.5;
                float bend=.12*sin(6*x+seed*5)+.07*sin(13*p.x+t*.69);
                float y=frac(crossStream/.057)-(.43+.16*seed)-bend;
                float len=.16+.07*seed;
                float taper=saturate(1-abs(x)/len);
                half mainStroke=(1-smoothstep(.018,.058,abs(y)/max(.08,taper)))*smoothstep(0,.25,taper);
                half fleck=(1-smoothstep(.015,.047,abs(y-.17)))*(1-smoothstep(.022,.052,abs(x-.21)));
                return mainStroke*.66+fleck*seed*.53;
            }

            half Wash(float2 paper,float2 current,float4 impact)
            {
                float2 delta=paper-impact.xy;
                float ahead=dot(delta,current),side=dot(delta,float2(-current.y,current.x));
                float s=max(0,ahead);
                float localTime=_Clock-impact.w-s/37;
                float width=2.6+.15*s;
                float v=.5+.5*(side-.08*s*sin(localTime*2.8))/width;
                half2 wave=MillBrush(localTime,v);
                half body=(1-smoothstep(.34,.58,abs(v-.5)))*smoothstep(-3,.4,ahead)*(1-smoothstep(4,29,s));
                half foot=exp2(-dot(delta/float2(4.8,2.9),delta/float2(4.8,2.9)));
                return impact.z*saturate(foot*(.38+.32*wave.x)+body*(.16+.72*wave.y));
            }

            // The water reflects the visible scoops, spokes and water in them from this frame.
            half3 WheelReflection(float2 uv, half3 stream)
            {
                float2 art = float2(uv.x, (1 - uv.y) * ArtAspect) * _WaterPlane.w;
                float surface = _WaterPlane.y + (art.x - _WaterPlane.x) * _WaterPlane.z;
                float depth = art.y - surface;
                if (depth < 0 || depth > 47 || abs(art.x-_WaterPlane.x)>62) return stream;
                float ripple = sin(art.y*.51-_Clock*2.7)+.42*sin(art.y*1.03+_Clock*1.9);
                float2 sampleAt = float2(art.x + ripple*(.62+depth*.045),surface - depth*1.28);
                float2 local = (sampleAt-_MillBounds.xy)*_MillBounds.zw;
                half4 shape = tex2D(_Mill, float2(local.x,1-local.y));
                half weight = shape.a * (1-smoothstep(1,47,depth))*(.49+.085*ripple);
                return lerp(stream,stream*.52 + shape.rgb*half3(.18,.22,.20),weight);
            }

            half4 frag(Pixel i):SV_Target
            {
                half4 paint=tex2D(_MainTex,i.uv);
                float3 field=tex2D(_FlowMap,i.uv).rgb;
                if (field.r>.002)
                {
                    float2 toUv=float2(1,1/ArtAspect);
                    float2 drift=(field.gb*2-1)*toUv*.048*field.r;
                    float a=frac(_Clock*.43+i.uv.x*.21), b=frac(a+.5);
                    float2 u=i.uv-drift*(a-.5), v=i.uv-drift*(b-.5);
                    half3 first=lerp(paint.rgb,tex2D(_MainTex,u).rgb,tex2D(_FlowMap,u).r);
                    half3 second=lerp(paint.rgb,tex2D(_MainTex,v).rgb,tex2D(_FlowMap,v).r);
                    half3 stream=lerp(first,second,abs(2*a-1));
                    float2 paper=float2(i.uv.x,(1-i.uv.y)*ArtAspect)*_WaterPlane.w;
                    half wake=0;
                    if(paper.x>93 && paper.x<298 && paper.y>117 && paper.y<304)
                    {
                        half shadow=MillShade(mul(_RiverSun,float4(paper,0,1)).xyz,3.1,.007);
                        stream*=lerp(half3(1,1,1),half3(.69,.75,.82),shadow);
                        float2 current=normalize(float2(2*field.g-1,1-2*field.b)+float2(-.001,.0005));
                        [unroll] for(int j=0;j<3;j++)
                            if(_Landings[j].z>.0001)wake=max(wake,Wash(paper,current,_Landings[j]));
                    }
                    stream=WheelReflection(i.uv,stream);
                    float2 p=i.uv/toUv;
                    half3 pale=half3(.82,.97,.94);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    pale=GammaToLinearSpace(pale);
                    #endif
                    half foam=saturate(Highlights(p,_Clock)+wake);
                    paint.rgb=lerp(paint.rgb,lerp(stream,pale,foam),field.r);
                }
                paint*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                paint.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return paint;
            }
            ENDCG
        }
    }
}
