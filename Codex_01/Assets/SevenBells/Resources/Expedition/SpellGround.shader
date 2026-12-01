Shader "SevenBells/Spell Ground"
{
    Properties { _NoiseTex("Turbulence",3D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-5" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest LEqual Offset -1,-1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE3D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Evolution;
            CBUFFER_END
            struct Varyings {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            Varyings Vert(float3 p:POSITION){Varyings o;o.pos=TransformObjectToHClip(p);o.uv=p.xz;return o;}
            float ribbon(float d,float width){return 1-smoothstep(width,width+max(.008,fwidth(d)),abs(d));}
            half4 Frag(Varyings i):SV_Target {
                float2 p=i.uv;float r=length(p),angle=atan2(p.y,p.x+1e-6);
                float t=_Evolution.x;
                int school=(int)_Evolution.y;
                float noise=SAMPLE_TEXTURE3D(_NoiseTex,sampler_NoiseTex,float3(p*.64+.32,_Evolution.w*.09)).r;
                float detail=SAMPLE_TEXTURE3D(_NoiseTex,sampler_NoiseTex,float3(p*1.4+.11,.48)).r;
                float warp=(noise-.5)*.11+(detail-.5)*.027;
                float dist=r+warp;
                float3 c;float alpha;
                if(t<0){
                    float q=1+t;
                    float rim=exp(-49*abs(dist-(.29-.16*q)));
                    alpha=(.69*rim+.64*exp(-12*r))*smoothstep(0,.85,q);
                    c=lerp(float3(.98,.33,.08),float3(1,.81,.36),q);
                }else{
                    float spread=1-pow(1-saturate(t/.75),3);
                    float front=.06+.85*spread;
                    float wave=ribbon(dist-front,.008+.023*(1-spread))*(1-smoothstep(.19,.70,t));
                    wave*=smoothstep(.13,.60,detail+.18*sin(angle*5+dist*6));
                    float flash=(1-smoothstep(.05,.18,t))*exp(-4*r)*smoothstep(-.05,.025,front-r);
                    float interior=(1-smoothstep(.55,.84,dist))*smoothstep(-.02,.06,front-dist);
                    float fade=1-smoothstep(.52,1,t);
                    if(school==0){
                        float cracks=abs(sin(angle*7.5+sin(angle*5+2)*1.2+dist*6+(noise-.5)*5));
                        cracks=1-smoothstep(.035,.15+fwidth(cracks),cracks);
                        float rim=exp(-14*abs(dist-front));
                        float lava=saturate(cracks*(.32+.68*detail)*fade+rim*.95+.46*exp(-5*r)*exp(-t*4));
                        float3 charred=lerp(float3(.16,.105,.13),float3(.42,.18,.14),detail);
                        c=lerp(charred,float3(1,.45,.085),lava);
                        c=lerp(c,float3(1,.94,.65),saturate(wave+flash));
                        alpha=saturate(interior*(.39+.52*lava)+wave+.20*rim+flash)*fade;
                    }else if(school==1){
                        float six=abs(frac(angle*6/6.283185+.5)-.5)*r;
                        float offshoot=abs(frac(r*5-six*2+.13)-.5);
                        float vein=max(ribbon(six,.012),ribbon(offshoot,.036)*(1-smoothstep(.01,.14,six)));
                        c=lerp(float3(.33,.66,.83),float3(.87,.99,1),vein);
                        alpha=(wave*.55+interior*(.20+.73*vein))*fade;
                    }else if(school==2){
                        float filament=abs(sin(angle*4+sin(r*17+angle*3)+noise*4));
                        c=lerp(float3(.53,.31,.95),float3(.89,.94,1),1-filament);
                        alpha=interior*(.13+.85*ribbon(filament,.095))*exp(-3*t);
                    }else if(school==3){
                        float tendril=abs(sin(angle*3+r*7+noise*3));
                        c=lerp(float3(.25,.43,.28),float3(.73,.88,.43),detail);
                        alpha=interior*(.11+.69*ribbon(tendril,.14))*fade;
                    }else{
                        float spoke=pow(saturate(cos(angle*5+r*.6)),13);
                        c=lerp(float3(.98,.67,.29),float3(1,.96,.74),spoke);
                        alpha=(.67*wave+interior*(.12+.67*spoke))*fade;
                    }
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(c);
                #endif
                return half4(c,saturate(alpha)*(1-smoothstep(.92,1,r)));
            }
            ENDHLSL
        }
    }
}
