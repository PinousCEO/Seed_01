Shader "SevenBells/Summon/Painted manor"
{
    Properties {
        [PerRendererData] _MainTex ("Forest path", 2D) = "white" {}
        _Garden ("Orchard", 2D) = "white" {}
        _Residents ("Sanctuary pets", 2D) = "white" {}
    }
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "SummonCanvas.cginc"
            sampler2D _MainTex,_Garden,_Residents;
            float _Clock,_Age;
            half3 Resident(half3 ground,float2 uv,float2 center,float width,float cell,float wingbeat)
            {
                float2 local=(uv-center)/float2(width,width*.5625)+.5;
                // Pin the body. Warp just the upper span of the painted wings.
                local.y+=wingbeat*smoothstep(.43,.86,local.y)*smoothstep(.2,.74,local.x);
                if(any(local<.001)||any(local>.999))return ground;
                half4 pet=tex2D(_Residents,float2((cell+local.x)/3,local.y));
                return lerp(ground,pet.rgb,pet.a);
            }
            half4 frag(PaintPixel p):SV_Target
            {
                float2 vanishing=float2(.50,.57);
                float approach=smoothstep(.1,4.9,_Age);
                float2 uv=vanishing+(p.uv-vanishing)/(1+.135*approach);
                float3 art;
                if(_Age<3.36){
                    float leaves=smoothstep(.54,.88,uv.y)*smoothstep(.08,.35,abs(uv.x-.5));
                    uv.x+=.0014*leaves*sin(_Clock*1.6+uv.y*19);
                    art=tex2D(_MainTex,uv).rgb;
                    float ray=uv.x-.52-(uv.y-.54)*.55;
                    art+=float3(1,.78,.41)*exp(-32*abs(ray))*.082*(.82+.18*sin(_Clock*.9));
                }else{
                    uv=.5+(p.uv-.5)*lerp(1,.95,smoothstep(3.36,7,_Age));
                    art=tex2D(_Garden,uv).rgb;
                    float2 wall=float2(.15,.524);
                    float2 shade=(uv-wall)/float2(.065,.009);
                    art*=1-.23*exp(-dot(shade,shade));
                    art=Resident(art,uv,wall+float2(0,.032),.205,0,.016*sin(_Clock*2));
                    float2 flutter=float2(.78+.022*sin(_Clock*1.4),.61+.012*cos(_Clock*2.1));
                    art=Resident(art,uv,flutter,.183,1,.13*sin(_Clock*29));
                    art=Resident(art,uv,float2(.29,.775+.013*sin(_Clock*1.71)),.155,2,.075*sin(_Clock*5));
                }
                // Drifting pollen against the shade; the clearing brightens ahead of the walk.
                float2 cells=uv*float2(8,13)+float2(.09,-.15)*_Clock;
                float2 id=floor(cells);
                float seed=frac(sin(dot(id,float2(31.23,19.73)))*4154.18);
                float2 speck=frac(cells)-(.21+.57*float2(seed,frac(seed*45.4)));
                float dust=(1-smoothstep(.007,.033,length(speck)))*seed*(.55+.45*sin(_Clock*1.9+seed*31));
                art+=float3(.99,.77,.31)*dust*.7;
                float light=smoothstep(1.20,3.18,_Age)*(1-smoothstep(3.55,6.16,_Age));
                float2 offset=(p.uv-vanishing)*float2(1,1.4);
                float bloom=saturate(light+light*(1-light)*(.9-2*dot(offset,offset)));
                half3 sun=lerp(half3(1,.82,.54),half3(1,.985,.925),bloom);
                #ifndef UNITY_COLORSPACE_GAMMA
                sun=GammaToLinearSpace(sun);
                #endif
                art*=1-.39*smoothstep(6.75,7.58,_Age)*exp(-dot((p.uv-.5)*2,(p.uv-.5)*2));
                return CanvasPaint(p,lerp(art,sun,bloom));
            }
            ENDCG
        }
    }
}
