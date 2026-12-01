Shader "SevenBells/Regional Puzzle Relief"
{
    Properties { [MainTexture] _MainTex("Bed painting",2D)="white" {} _Region("Region",Float)=1 _Night("Moonlit",Range(0,1))=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Region;
                float _Night;
            CBUFFER_END
            struct Attributes { float3 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            float Bank(float2 uv)
            {
                float2 edge=min(uv,1-uv);
                return 1-smoothstep(.045,.18,min(edge.x,edge.y));
            }
            Varyings Vert(Attributes a)
            {
                Varyings o;
                float3 pigment=SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,a.uv,1).rgb;
                float h=dot(pigment,float3(.25,.56,.19));
                a.pos.z-=Bank(a.uv)*(.035+.10*saturate(h*2))+.055*h;
                o.pos=TransformObjectToHClip(a.pos);o.uv=a.uv;o.local=a.pos.xy;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                float t=_Time.y;
                half bank=Bank(i.uv);
                // Warmth follows ember seams, a traveling glint catches cold facets,
                // leaves interrupt the light in planted regions.
                if(_Region==1 || _Region==10 || _Region==8)
                {
                    half hot=saturate((c.r-c.b)*2.6)*smoothstep(.12,.65,c.r);
                    c*=1+hot*(.12*sin(t*2.9+i.uv.x*14)+.055*sin(t*5.2+i.uv.y*17));
                }
                else if(_Region==4 || _Region==11 || _Region==17 || _Region==2 || _Region==19)
                {
                    half cold=saturate(1.7*(c.b+c.g-c.r))*smoothstep(.14,.7,max(c.b,c.g));
                    float sweep=frac(i.uv.x*.72+i.uv.y*.43-t*.10);
                    half spark=(1-smoothstep(.0,.048,abs(sweep-.50)))*cold;
                    c+=half3(.11,.15,.18)*spark*(.30+.70*bank);
                }
                else
                {
                    float shade=sin(i.uv.x*12+t*.48+sin(i.uv.y*11-t*.27))*sin(i.uv.y*7+t*.33);
                    c*=1+shade*(.012+.057*bank);
                }
                // Soft contact immediately down and right of the independent 3D mounts.
                float2 delta=frac(i.local-float2(.040,-.065)+.5-float2(.5,0))-.5;
                float nearest=length(delta*float2(1,1.06));
                float2 onGrid=float2(3.0,2.5)-abs(i.local-float2(.040,-.065));
                float occlusion=(1-smoothstep(.32,.48,nearest))*step(0,min(onGrid.x,onGrid.y));
                c*=1-.32*occlusion;
                // Moonlit: keep the drawing, cool it to the blue-violet of the night battlefield above.
                float grey=dot(c,float3(.30,.59,.11));
                c=lerp(c,lerp(float3(.10,.11,.24),float3(.50,.56,.92),saturate(grey*1.25)),_Night*.78);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
