Shader "SevenBells/Summon/Painted forge"
{
    Properties {
        [PerRendererData] _MainTex ("Painted workshop", 2D) = "white" {}
        _Tool ("Painted hammer and grip", 2D) = "white" {}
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
            sampler2D _MainTex,_Tool;
            float _Age,_Clock;

            float Swing(float t)
            {
                if(t<.51) return lerp(10,36,smoothstep(0,.51,t));
                if(t<.97) return 36*(1-pow(saturate((t-.51)/.46),2));
                if(t<1.70) return 27*smoothstep(.97,1.70,t)+6*sin(18*(t-.97))*exp(-10*(t-.97));
                if(t<2.08) return 27*(1-pow(saturate((t-1.70)/.38),2));
                return 17*smoothstep(2.08,2.8,t)+5*sin(20*(t-2.08))*exp(-10*(t-2.08));
            }
            half4 frag(PaintPixel p):SV_Target
            {
                const float aspect=.5625;
                float2 contact=float2(.555,.516);
                float2 uv=lerp(p.uv,contact,.045*smoothstep(.3,2.95,_Age));
                float2 hearth=(uv-float2(.912,.71))/float2(.23,.16);
                float fire=saturate(1-dot(hearth,hearth));
                float flicker=sin(uv.y*54-_Clock*2.8+3*sin(uv.x*31))+.4*sin(uv.x*77+_Clock*4);
                float3 room=tex2D(_MainTex,uv+fire*.0017*float2(flicker,sin(_Clock*3+uv.x*48))).rgb;
                room*=1+fire*.13*flicker;
                // Rotate the original painted hand about a wrist just beyond the right edge.
                float angle=radians(Swing(_Age));
                float sn,cs;sincos(angle,sn,cs);
                float2 pivot=float2(1.15,.59);
                float withdraw=smoothstep(2.43,3.47,_Age);
                float2 q=(uv-pivot-withdraw*float2(.52,.11))*float2(1,1/aspect);
                float2 unturned=float2(cs*q.x-sn*q.y,sn*q.x+cs*q.y);
                float2 toolUV=((pivot-contact)*float2(1,1/aspect)+unturned)/float2(.70,.35)+float2(.116,.036);
                if(all(toolUV>=0) && all(toolUV<=1)){
                    half4 tool=tex2D(_Tool,toolUV);
                    room=lerp(room,tool.rgb,tool.a);
                }
                float since=_Age-(_Age>=2.08?2.08:.97);
                if(since>=0 && since<.68){
                    float2 pos=(uv-contact)*float2(1,1/aspect);
                    float ignition=exp(-since*13);
                    room+=float3(1,.36,.065)*ignition*(.25*exp(-dot(pos,pos)*41)+.86*exp(-length(pos*float2(1,3))*22));
                    // Separate fans of bright scale curve back down under gravity.
                    float2 launch=pos+float2(0,.51*since*since);
                    float theta=atan2(launch.y,launch.x+.000001);
                    float sector=floor(theta*8);
                    float seed=frac(sin(sector*51.7+(_Age>=2.08?34:71))*4375.24);
                    float direction=(sector+.15+.7*seed)/8;
                    float2 axis=float2(cos(direction),sin(direction));
                    float travel=dot(launch,axis),normal=abs(dot(launch,float2(-axis.y,axis.x)));
                    float head=since*(.19+.78*seed);
                    float tail=head-.008-.058*(1-saturate(since/.65));
                    float spark=smoothstep(tail,head,travel)*(1-smoothstep(head,head+.004,travel))*
                        (1-smoothstep(.0007,.0025,normal))*saturate(axis.y*6+.3)*(1-smoothstep(.15,.65,since));
                    room+=spark*float3(1,.61,.17);
                }
                float reveal=smoothstep(3.12,3.82,_Age);
                room*=1-reveal*.34*exp(-dot((p.uv-.5)*2,(p.uv-.5)*2));
                return CanvasPaint(p,room);
            }
            ENDCG
        }
    }
}
