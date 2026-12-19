Shader "SevenBells/Regional Court"
{
    Properties { [MainTexture] _MainTex("Court painting",2D)="white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/SevenBells/SpringCourt/Field3D/SpellBounce.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _CourtRect;
            CBUFFER_END
            struct Attributes { float3 pos:POSITION; half3 normal:NORMAL; half4 color:COLOR; float2 tile:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 normal:TEXCOORD1; half3 tint:COLOR; float2 uv:TEXCOORD2; float2 tile:TEXCOORD3; };
            Varyings Vert(Attributes a)
            {
                Varyings o;
                o.ws=TransformObjectToWorld(a.pos);o.pos=TransformWorldToHClip(o.ws);
                o.normal=TransformObjectToWorldNormal(a.normal);o.tint=a.color.rgb;
                o.tile=a.tile;
                o.uv=(a.pos.xz-_CourtRect.xy)*_CourtRect.zw;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 n=normalize(i.normal);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
                half ndl=saturate(dot(n,sun.direction));
                half shadow=lerp(.56,1,sun.shadowAttenuation);
                half3 surface=i.tint;
                if(i.tile.x < -2.5)
                {
                    // The craft dungeons continue onto the rune tray below.
                    float2 edge=min(i.uv,1-i.uv);
                    half3 pigment=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,saturate(i.uv)).rgb;
                    surface=lerp(i.tint*.7,pigment,smoothstep(-.055,0,min(edge.x,edge.y)));
                    return half4(surface*shadow+SpellBounce(i.ws,surface),1);
                }
                else if(i.tile.x < -1.5)
                    surface*=.74; // retaining wall and mortar
                else if(i.tile.x < -.5)
                {
                    float2 edge=min(i.uv,1-i.uv);
                    float fade=smoothstep(0,.065,min(edge.x,edge.y));
                    half3 pigment=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,saturate(i.uv)).rgb;
                    surface=lerp(i.tint*.77,pigment,fade*.77);
                }
                else
                {
                    // Use only the middle floor pigment of the illustration. The
                    // rim, broken slabs and engraved lines are physical surfaces.
                    float2 brushUV=.36+.28*frac(i.ws.xz*.37+i.tile*.11);
                    half3 brush=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,brushUV).rgb;
                    half value=dot(brush,half3(.24,.62,.14));
                    // Mineral colour runs through the stone; directional lighting still
                    // follows each slab and the individual cut and bevel faces.
                    half3 mineral=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(i.uv,.24,.76)).rgb;
                    half3 localGrain=brush/(.19+value);
                    surface=lerp(i.tint*(.70+.53*sqrt(saturate(value))),mineral,.30);
                    surface*=.89+.16*localGrain;
                    float drift=sin(i.ws.x*.91+i.ws.z*.62+_Time.y*.19)+sin(i.ws.z*1.34-i.ws.x*.71);
                    surface*=.93+.08*smoothstep(-.7,.9,drift);
                }
                half3 light=lerp(half3(.64,.69,.79),sun.color,.39+.61*ndl);
                return half4(surface*light*(.66+.34*ndl)*shadow+SpellBounce(i.ws,surface),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
