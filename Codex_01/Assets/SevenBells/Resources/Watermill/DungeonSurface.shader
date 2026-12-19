Shader "SevenBells/Dungeon paving"
{
    Properties
    {
        [MainTexture] _MainTex("Room painting",2D)="white"{}
        _Puzzle("Rune bed",Float)=0
        _Mode("Dungeon",Float)=1
        _View("Visible board coordinates",Vector)=(-1,-0.4,7,8.1)
        _Picture("Camera crop of room painting",Vector)=(0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _View,_Picture;
                float _Puzzle,_Mode;
            CBUFFER_END
            struct Attributes { float3 pos:POSITION;float2 grid:TEXCOORD0;float2 face:TEXCOORD1; };
            struct Varyings { float4 pos:SV_POSITION;float2 grid:TEXCOORD0;float2 face:TEXCOORD1;float3 world:TEXCOORD2; };
            Varyings Vert(Attributes v)
            {
                Varyings o;o.world=TransformObjectToWorld(v.pos);
                o.pos=TransformWorldToHClip(o.world);o.grid=v.grid;o.face=v.face;return o;
            }
            float Seed(float2 id) {return frac(sin(dot(id,float2(41.23,17.17)))*1737.113);}
            half4 Frag(Varyings i):SV_Target
            {
                float rows=lerp(7,5,_Puzzle);
                float2 screen=(i.grid-_View.xy)/(_View.zw-_View.xy);
                float2 uv=_Picture.xy+screen*_Picture.zw;
                float2 roomUV=uv;
                if(_Mode==5 && _Puzzle>.5)
                {
                    // Fit the two tool channels between the socket grid and the tray edges.
                    if(i.grid.x<0) roomUV.x=.124*saturate((i.grid.x-_View.x)/max(.001,-_View.x));
                    else if(i.grid.x>6) roomUV.x=lerp(.868,1,saturate((i.grid.x-6)/max(.001,_View.z-6)));
                    else roomUV.x=lerp(.124,.868,i.grid.x/6);
                    // Keep the front lip of the painted workbench just below the last row.
                    float benchY=.63*_View.y;
                    float benchUV=_Picture.y+(benchY-_View.y)*_Picture.w/(_View.w-_View.y);
                    roomUV.y+=(.050-benchUV)*(1-smoothstep(0,2,i.grid.y));
                }
                half3 room=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,roomUV).rgb;
                float2 outside=max(-i.grid,i.grid-float2(6,rows));
                float edge=max(outside.x,outside.y);
                float2 id=floor(i.grid);
                float grain=Seed(id);
                // Extract the floor pigment from the clear central aisle. Shelves,
                // leaves and tools in the painting remain outside the playable tiles.
                float2 paintUV=float2(.5+(uv.x-.5)*.58,lerp(.53,.46,_Puzzle)+(uv.y-.50)*.57);
                half3 pigment=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,paintUV).rgb;
                if(_Mode==5 && _Puzzle>.5) pigment*=half3(.77,.79,.80);
                half3 tint=pigment;
                float2 p=frac(i.grid)-.5;
                float surface=i.face.x;
                if(surface<.5)
                {
                    float joint=1-smoothstep(-.015,.035,edge);
                    float rim=(1-smoothstep(.055,.095,edge))*smoothstep(.005,.035,edge);
                    float shadow=(1-smoothstep(.07,.19,edge))*smoothstep(.037,.075,edge);
                    tint=lerp(room,pigment*.42,joint);
                    tint=lerp(tint,pigment*1.22,rim*.85);
                    tint*=1-shadow*.19;
                    if(_Mode==6 || _Mode==7)
                    {
                        half3 trim=_Mode==6?half3(.37,.18,.09):half3(.44,.22,.085);
                        tint=lerp(tint,trim,rim*.6);
                    }
                }
                else
                {
                    float lumber=_Mode==8 || _Mode==1;
                    float variation=lerp(.91,1.11,grain);
                    float rib=sin((p.y*.9+p.x*.045+grain*3)*77 + 1.6*sin(p.x*5+grain*9));
                    float wash= .995+.022*lumber*rib + .032*(p.y-p.x);
                    tint=pigment*variation*wash;
                    if(surface<1.5) tint*=i.face.y;
                    else
                    {
                        float2 dist=.5-abs(p);
                        float bevel=min(dist.x,dist.y);
                        tint*=1+.07*(1-smoothstep(.027,.12,bevel))*(p.y-p.x);
                        if(_Mode==1 || _Mode==8)
                        {
                            // Brass fasteners / timber dowels on the outer courses.
                            float boundary=step(min(min(id.x,5-id.x),min(id.y,rows-1-id.y)),.01);
                            float2 peg=p-float2(.365,.36);
                            float radius=length(peg);
                            tint*=1+boundary*((1-smoothstep(.022,.039,radius))*(-.35)
                                +(1-smoothstep(.010,.024,length(peg+float2(.007,-.005))))*.58);
                        }
                        if(_Puzzle>.5)
                        {
                            // A fixed turned recess. A rune rising or dropping
                            // leaves its own empty socket visible beneath it.
                            float d=length(p*float2(1,1.04));
                            float lip=1-smoothstep(.013,.035,abs(d-.372));
                            float inner=1-smoothstep(.315,.359,d);
                            float light=dot(normalize(p+.0001),float2(.63,-.77));
                            tint*=1-inner*(.14+.06*(p.y+.45));
                            tint*=1+lip*(.22*light-.06);
                            tint*=1-.15*(1-smoothstep(.008,.019,abs(d-.350)));
                        }
                    }
                }
                if(_Puzzle<.5)
                {
                    tint*=lerp(.69,1,MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world)));
                    tint*=1-.28*smoothstep(rows,_View.w,i.grid.y);
                }
                return half4(tint,1);
            }
            ENDHLSL
        }
    }
}
