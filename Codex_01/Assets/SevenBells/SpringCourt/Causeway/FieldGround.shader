Shader "Seven Bells/Regional ground"
{
    Properties
    {
        _MainTex ("Ground swatches", 2D) = "white" {}
        _Tile ("Column, row, atlas column, atlas row", Vector) = (0,0,0,4)
        _Apron ("Outer shoulder", Float) = 0
        _StepGlow ("Enemy step", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry-20" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            // The court uses ordered illustration layers for sprites, attacks and contact shadows.
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/SevenBells/SpringCourt/Field3D/SpellBounce.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tile;
                half _StepGlow;
                half _Apron;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 ws:TEXCOORD1; };
            Varyings Vert(Attributes input){
                Varyings o;o.ws=TransformObjectToWorld(input.position.xyz);o.position=TransformWorldToHClip(o.ws);o.uv=input.uv;return o;
            }
            half3 GroundSample(float2 uv) {
                float2 map=(_Tile.zw+lerp(.009,.991,uv))/float2(4,5);
                return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,map).rgb;
            }
            half4 Frag(Varyings input) : SV_Target {
                float2 size=float2(6,7);
                float2 local=_Tile.xy+input.uv;
                if (_Apron > .5) local=input.uv*(size+.56)-.28;
                float region=(4-_Tile.w)*4+_Tile.z;
                bool built=region==2||region==6||region==7||region==10||region==11||region==13||region==15||region==16||region==19;
                half3 soil;
                if (built) {
                    soil=GroundSample(saturate(local/size));
                } else {
                    // Alternate two sample windows near swatch edges without reflecting the brush strokes.
                    float2 wave=local*float2(.36,.34)+_Tile.zw*float2(.23,.31);
                    wave+=float2(.17*sin(local.y*.76)+.08*local.y,.12*cos(local.x*1.07)-.05*local.x);
                    float2 a=frac(wave),b=frac(wave+.5);
                    float2 blend=smoothstep(.03,.25,min(a,1-a));
                    half3 bottom=lerp(GroundSample(b),GroundSample(float2(a.x,b.y)),blend.x);
                    half3 top=lerp(GroundSample(float2(b.x,a.y)),GroundSample(a),blend.x);
                    soil=lerp(bottom,top,blend.y);
                }
                if (_Apron > .5) {
                    float2 distances=max(-local,local-size);
                    float outside=max(distances.x,distances.y);
                    clip(outside-.001);
                    float along=distances.x>distances.y?local.y:local.x;
                    float undulation=.045*sin(along*8)+.018*sin(along*23+.7)+.014*cos(along*41);
                    float lip=.12+undulation;
                    float slope=saturate(outside/(lip+.08));
                    half3 bank=lerp(soil*.78,soil*.30,slope);
                    bank+=soil*.25*(1-smoothstep(.01,.06,abs(outside-.04-undulation*.4)));
                    return half4(bank,1-smoothstep(lip,lip+.075,outside));
                }
                float2 edge=min(input.uv,1-input.uv);
                float edgeDistance=min(edge.x,edge.y);
                float aa=clamp(max(fwidth(input.uv.x),fwidth(input.uv.y)),.004,.025);
                half checker=fmod(_Tile.x+_Tile.y,2.0);
                soil*=lerp(.89,1.0,checker);
                half3 ink=soil*.40;
                half3 surface=lerp(ink,soil,smoothstep(.008,.008+aa,edgeDistance));
                float2 ends=min(local,size-local);
                float rim=min(ends.x,ends.y);
                // A continuous stone lip around the perimeter seats all forty-two cells in the scene.
                surface=lerp(soil*.43,surface,smoothstep(.050,.050+aa,rim));
                surface+=soil*.32*(1-smoothstep(.006,.023,abs(rim-.061)));
                float seam=1-smoothstep(.008,.065,edgeDistance);
                surface=lerp(surface,half3(.97,.61,.23),_StepGlow*(.11+.46*seam));
                return half4(surface+SpellBounce(input.ws,surface),1);
            }
            ENDHLSL
        }
    }
}
