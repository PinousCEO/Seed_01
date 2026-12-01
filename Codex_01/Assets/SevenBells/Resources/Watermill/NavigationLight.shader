Shader "SevenBells/Navigation Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI texture", 2D) = "white" {}
        _Tint ("Light", Color) = (1,.75,.25,1)
        _Strength ("Intensity", Range(0,1)) = 1
        _Map ("Expedition map", Float) = 0
        _Arrival ("Selection pulse", Range(0,1)) = 0
        _Clock ("Unscaled seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half alpha:COLOR; };
            half4 _Tint;
            float _Strength, _Arrival, _Clock, _Map;
            Varying vert(Vertex v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.uv = v.uv;
                o.alpha = v.color.a;
                return o;
            }
            float star(float2 p, float2 spot, float phase, float size)
            {
                float beat = smoothstep(.36,1,.5+.5*sin(_Clock*2.6+phase));
                spot.y += .052*sin(_Clock*1.35+phase);
                float2 q = abs(p-spot)/size;
                float arms = min(q.x*8 + q.y,q.x + q.y*8);
                return beat * (1-smoothstep(.10,1,arms/(.5+.5*beat)));
            }
            half4 frag(Varying i):SV_Target
            {
                float2 p = 2*i.uv-1;
                float r = length(p);
                if (_Map > .5)
                {
                    float glow = 1-smoothstep(.30,1,r);
                    float opacity = .17+.57*smoothstep(0,1,_Arrival);
                    return half4(_Tint.rgb,glow*opacity*i.alpha);
                }
                float t = _Clock;
                float angle = atan2(p.y,p.x);
                float sweep = .45*sin(t*.8) + t*.28;
                float broad = .5+.5*cos(7*angle+sweep);
                float fine = pow(.5+.5*cos(13*angle-sweep*1.4),7);
                float ray = broad*broad*broad + .68*fine;
                float reach = 1-smoothstep(.38,.98+_Arrival*.02,r);
                float bloom = 1-smoothstep(.22,.84,r);
                float sparks = star(p,float2(-.61,.46),.2,.20)
                             + star(p,float2(.58,.56),2.7,.19)
                             + star(p,float2(.72,-.13),4.1,.13)
                             + star(p,float2(-.68,-.17),5.3,.12)
                             + star(p,float2(.13,.79),1.6,.12);
                float pulse = .84 + .16*sin(t*1.9);
                float alpha = saturate((.40*bloom+ray*reach*(.82+.36*_Arrival))*pulse+sparks);
                half3 color = lerp(_Tint.rgb,half3(1,.98,.82),saturate(.50*ray+.27*bloom+sparks));
                return half4(color,alpha*_Strength*i.alpha);
            }
            ENDCG
        }
    }
}
