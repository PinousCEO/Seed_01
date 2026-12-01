Shader "SevenBells/Wind Mail/Harbor Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted harbor", 2D) = "white" {}
        _Upper ("High clouds", 2D) = "white" {}
        _Cutter ("Painted cutter", 2D) = "black" {}
        _Keel ("Keel and painted size in harbor UV", Vector) = (.416,.307,.595,.245)
        _WaterMask ("Painted shoreline", 2D) = "black" {}
        _Detail ("Caustic distance, foam breakup, cell depth", 2D) = "gray" {}
        _Ship ("Cutter XZ, camera height, wash strength", Vector) = (0,0,1,0)
        _Course ("Heading XZ, traveled hull lengths, seconds underway", Vector) = (1,0,0,0)
        _Tide ("Tide", Float) = 0
        _Orbit ("Camera elevation, sky elevation, aspect, half FOV tangent", Vector) = (0,.66,.5625,.344)
        _Aperture ("Harbor crop",Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "HarborEvening.cginc"
            sampler2D _MainTex,_Upper,_WaterMask,_Detail,_Cutter;
            float4 _Orbit,_Aperture,_Ship,_Course,_Keel;float _Tide;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Pixel vert(Vertex v){Pixel o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;return o;}
            float2 Project(float2 view,float angle)
            {
                float sn,cs;sincos(angle,sn,cs);
                float y=(view.y-.5)*2*_Orbit.w;
                float depth=max(.15,cs-y*sn);
                return float2(.5+(view.x-.5)/depth,.5+(y*cs+sn)/(2*_Orbit.w*depth));
            }
            half3 SeaTint(half3 srgb)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                return GammaToLinearSpace(srgb);
                #else
                return srgb;
                #endif
            }
            half3 Water(float2 uv, float mask, half3 painted)
            {
                float2 view=(uv-_Aperture.xy)/_Aperture.zw;
                float pitch=((.565-_Aperture.y)/_Aperture.w-.5)*2*_Orbit.w;
                float rayY=(view.y-.5)*2*_Orbit.w;
                float reach=_Ship.z/max(.012,pitch-rayY);
                float2 sea=reach*float2((view.x-.5)*2*_Orbit.w*_Orbit.z*sqrt(1+pitch*pitch),1+rayY*pitch);
                float nearWater=smoothstep(.009,.23,.565-uv.y);
                float t=_Tide;
                float2 swell=float2(sin(dot(sea,float2(5.1,8.3))-t*1.12),cos(dot(sea,float2(-7.4,6.7))+t*.88));
                float2 drift=sea*float2(.86,.73)+.068*swell+float2(.021,-.028)*t;
                half3 bed=tex2D(_Detail,drift).rgb;
                half3 crossing=tex2D(_Detail,drift*1.43+float2(-.051,.034)*t+.12*swell.yx).rgb;
                float2 refractUV=uv+mask*nearWater*float2(.014*(swell.x+.40*swell.y)+.006*(crossing.g-.5),
                    .0039*(swell.y-.44*swell.x));
                half3 water=lerp(painted,tex2D(_MainTex,saturate(refractUV)).rgb,tex2D(_WaterMask,saturate(refractUV)).r);

                // Wide moving pools of light, with narrower filaments where two wave trains cross.
                half ridge=1-smoothstep(.014,.143,bed.r);
                half veil=(1-smoothstep(.04,.36,bed.r))*(.24+.76*crossing.g);
                half crossRidge=(1-smoothstep(.018,.095,crossing.r))*smoothstep(.13,.43,bed.r);
                half sunPath=exp2(-abs(uv.x-.675-.032*swell.y)*lerp(30,6,nearWater));
                water*=1+nearWater*(.068*swell.x-.11*bed.b);
                half3 lit=lerp(SeaTint(half3(.54,.96,.89)),SeaTint(half3(1,.87,.59)),sunPath*.70);
                water=lerp(water,lit,nearWater*(.14*veil+.34*ridge*(.48+.52*crossing.g)+.13*crossRidge));
                half facet=tex2D(_Detail,sea*float2(1.48,4.9)+.09*swell+float2(.017,-.084)*t).g;
                half glint=smoothstep(.68,.88,facet)*smoothstep(.28,.91,.5+.5*swell.y);
                water=lerp(water,SeaTint(half3(1,.94,.75)),glint*(.055+.42*sunPath)*smoothstep(.005,.085,.565-uv.y));

                float2 delta=sea-_Ship.xy;
                float aft=.50-dot(delta,_Course.xy);
                float side=abs(dot(delta,float2(-_Course.y,_Course.x)));
                // Displaced water travels out past the attached foam and widens on both flanks.
                float dist=length(float2((aft-.42)*.64,side));
                float waveAge=_Course.w-dist/.62;
                half arriving=smoothstep(0,.38,waveAge)*exp2(-2.7*dist)*smoothstep(.09,.26,side);
                float rings=.5+.5*cos(16.2*waveAge+.76*swell.y);
                half fringe=smoothstep(.72,.97,rings)*(.35+.65*crossing.g);
                water=lerp(water,lit,arriving*fringe*.43);
                float extent=smoothstep(-.03,.07,aft)*(1-smoothstep(.99+_Course.z*.6,1.15+_Course.z,aft));
                float shoulder=.013+.235*pow(saturate(aft/1.7)*1.7,.78);
                float lace=side-shoulder+.014*(crossing.g-.5)+.010*swell.x;
                float crest=1-smoothstep(.006,.047,abs(lace));
                float echo=1-smoothstep(.002,.022,abs(lace-.073));
                float pocket=smoothstep(.75,1.14,aft)*(1-smoothstep(.045,max(.06,shoulder),side));
                half broken=smoothstep(.21,.67,facet+.17*(bed.g-.5));
                float energy=_Ship.w*extent;
                water=lerp(water,SeaTint(half3(.42,.85,.81)),energy*(.32*pocket+.27*crest));
                water=lerp(water,SeaTint(half3(1,.95,.80)),energy*broken*(.82*crest+.30*echo+.45*pocket*ridge));
                return lerp(painted,water,mask);
            }
            fixed4 frag(Pixel p):SV_Target
            {
                float2 view=(p.uv-_Aperture.xy)/_Aperture.zw;
                float2 uv=_Aperture.xy+Project(view,_Orbit.x)*_Aperture.zw;
                half3 low=tex2D(_MainTex,saturate(uv)).rgb;
                half water=tex2D(_WaterMask,saturate(uv)).r;
                UNITY_BRANCH if(water>.002)low=Water(uv,water,low);
                float2 high=Project(view,_Orbit.x-_Orbit.y);
                high=.5+(high-.5)*.95*float2(min(1,_Orbit.z/.5625),min(1,.5625/_Orbit.z));
                half3 sky=HarborEvening(_Upper,high);
                // Match the clear upper harbor sky to the same dusk gradient as
                // the cloud plate. Warm cloud edges keep their painted light.
                half clearSky=smoothstep(.005,.24,min(low.g,low.b)-low.r)*smoothstep(.64,.81,uv.y);
                low=lerp(low,SeaTint(HarborAir(high.y)),clearSky);
                float2 hull=(uv-_Keel.xy)/_Keel.zw;
                hull.y-=.005*sin(_Tide*1.66)+.008*hull.x*sin(_Tide*1.43);
                float2 shipUV=hull+float2(.5,.05);
                if(water>.01 && hull.y<.055 && hull.y>-.55 && abs(hull.x)<.52){
                    float2 reflected=float2(shipUV.x+.012*sin(uv.y*180+_Tide*2.1),.09-2.35*hull.y);
                    half4 pigment=tex2D(_Cutter,saturate(reflected));
                    half ripple=.75+.25*sin(uv.y*700+2.6*_Tide);
                    low=lerp(low,pigment.rgb*.63,pigment.a*water*ripple*.32*smoothstep(-.51,0,hull.y));
                }
                if(all(shipUV>=0) && all(shipUV<=1)){
                    // A small deflection lifts the canvas above the hull. The mast stays pinned.
                    shipUV.x+=.0027*sin(8*shipUV.y+_Tide*2)*smoothstep(.33,.65,shipUV.y);
                    half4 pigment=tex2D(_Cutter,shipUV);
                    low=lerp(low,pigment.rgb,pigment.a);
                }
                // Use only valid harbor texels. Clamping its top row across the
                // uncovered sky would drag masts and clouds into vertical streaks.
                float blend=smoothstep(.81,.995,uv.y);
                float edge=min(uv.x,1-uv.x);
                blend=max(blend,(1-smoothstep(.002,.025,edge))*smoothstep(.71,.93,uv.y));
                return fixed4(lerp(low,sky,blend)*p.color.rgb,p.color.a);
            }
            ENDCG
        }
    }
}

