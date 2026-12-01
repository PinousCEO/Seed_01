Shader "SevenBells/Spell Particles"
{
    Properties
    {
        _Ink ("Shadow colour",Color)=(.15,.12,.17,1)
        _Light ("Lit edge",Color)=(1,.89,.68,1)
        _School ("Element",Float)=0
        _Layer ("Particle layer",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+6" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes {float4 position:POSITION; half4 color:COLOR; float3 uv:TEXCOORD0;};
            struct Varyings {float4 position:SV_POSITION; half4 color:COLOR; float3 uv:TEXCOORD0; float3 world:TEXCOORD1;};
            CBUFFER_START(UnityPerMaterial)
                float4 _Ink, _Light;
                float _School, _Layer;
            CBUFFER_END
            Varyings Vert(Attributes v){
                Varyings o; o.world=TransformObjectToWorld(v.position.xyz);
                o.position=TransformWorldToHClip(o.world);o.uv=v.uv;o.color=v.color;return o;
            }
            half4 Frag(Varyings i):SV_Target{
                float2 p=i.uv.xy*2-1;
                float age=saturate(i.uv.z);
                half3 col=i.color.rgb; half alpha=i.color.a;
                if(_Layer>3.5){ // Ribbon cross-section. The taper along its length comes from the Trails module.
                    float band=abs(p.y);
                    col=lerp(col,_Light.rgb,smoothstep(.65,.97,1-band)*.72);
                    alpha*=1-smoothstep(.42,1,band);
                }else if(_Layer>2.5){
                    float ridge=1-abs(p.y);
                    col=lerp(col*.85,_Light.rgb,smoothstep(.39,.81,ridge));
                    alpha*=1-smoothstep(.79,1,abs(p.y))*.78;
                }else if(_Layer>1.5){ // Flat facets on freely tumbling 3D ejecta.
                    float3 n=normalize(cross(ddy(i.world),ddx(i.world)));
                    n=faceforward(n,-GetWorldSpaceNormalizeViewDir(i.world),n);
                    float key=dot(n,normalize(float3(-.46,.79,-.42)));
                    col=lerp(lerp(_Ink.rgb,col,.47),col,smoothstep(.02,.16,key));
                    if(_School>2.5 && _School<3.5){
                        col*=.85+.18*smoothstep(.15,.71,key);
                    }else{
                        half edgeWeight=_School>.5 && _School<1.5?.80:.46;
                        col=lerp(col,_Light.rgb,edgeWeight*smoothstep(.58,.66,key));
                    }
                }else if(_Layer>.5){
                    // Two intersecting tapered rays have a tiny hot core and a soft penumbra.
                    float2 a=abs(p);
                    float ray=min(a.x*6.6+a.y*1.12,a.y*7.8+a.x*1.26);
                    float halo=exp2(-7.5*dot(p,p));
                    col=lerp(col,_Light.rgb,1-smoothstep(.16,.92,ray));
                    alpha*=saturate(.29*halo+1-smoothstep(.72,1.02,ray));
                }else{
                    float angle=atan2(p.y,p.x), r=length(p);
                    float scallop=.085*cos(5*angle+age*3.4)+.045*sin(3*angle-age*4.7);
                    float edge=.78+scallop;
                    if(_School<.5){ // Flame rolls in on itself; the narrow tongue breaks up from the base.
                        float h=saturate(p.y*.55+.48);
                        float curve=.24*sin(h*7.3-age*4.2)*h;
                        float width=(.035+.53*sin(3.14159*pow(h,.62)))*(1-.46*h);
                        float main=abs(p.x-curve)-width;
                        float barb=length(float2((p.x+.28-.57*h)*4.9,(p.y-.04)*1.85))-.83;
                        float sd=min(main,barb);
                        float body=(1-smoothstep(-.03,.055,sd))*smoothstep(-.94,-.76,p.y)*(1-smoothstep(.86,.99,p.y));
                        float tongue=abs(p.x-curve+.09)-width*.48;
                        col=lerp(lerp(_Ink.rgb,col,.48),col,1-smoothstep(-.11,-.045,sd));
                        col=lerp(col,_Light.rgb,.87*(1-smoothstep(-.045,.012,tongue))*(1-smoothstep(.23,.55,h))*(1-age));
                        col=lerp(col,_Ink.rgb,.49*smoothstep(.49,.98,age));
                        alpha*=body;
                    }else if(_School<1.5 || (_School>2.5 && _School<3.5)){
                        // Suspended frost and pollen have a lit upper lip and air between folds.
                        float density=1-smoothstep(edge-.30,edge+.14,r);
                        float curl=length(p-float2(-.20,.22))+.09*cos(angle*3-age*3.7);
                        col=lerp(col,_Light.rgb,.64*(1-smoothstep(.035,.25,abs(curl-.50))));
                        alpha*=density*(.5+.5*(1-smoothstep(.14,.65,curl)));
                    }else if(_School<2.5){
                        float fork=min(abs(p.x+.23*p.y)*6+abs(p.y)*1.24,abs(p.y-.29*p.x)*5.8+abs(p.x)*1.34);
                        col=lerp(col,_Light.rgb,1-smoothstep(.32,.72,fork));
                        alpha*=saturate(1-smoothstep(.73,.97,fork)+.25*exp2(-9*r*r));
                    }else{
                        // A short corona collapsing towards a luminous rim.
                        float rim=1-smoothstep(.035,.17,abs(r-(.37+.30*age+.035*sin(6*angle))));
                        col=lerp(col,_Light.rgb,.74*rim);
                        alpha*=saturate(.46*exp2(-5*r*r)+.83*rim)*(1-smoothstep(.80,1,r));
                    }
                }
                clip(alpha-.009);
                return half4(col,alpha);
            }
            ENDHLSL
        }
    }
}
