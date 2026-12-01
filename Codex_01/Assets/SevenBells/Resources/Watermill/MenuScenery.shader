Shader "SevenBells/Menu Scenery"
{
    Properties
    {
        [PerRendererData] _MainTex ("Illustration", 2D) = "white" {}
        _Tint ("Light", Color) = (1,.82,.48,1)
        _Source ("Light source", Vector) = (.5,.8,.4,.4)
        _Waterline ("Upper limit of water", Float) = 0
        _Clock ("Unscaled seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; half4 color:COLOR; };
            sampler2D _MainTex;
            float4 _ClipRect, _Source;
            half4 _Tint;
            float _Waterline, _Clock;
            Varying vert(Vertex v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.local = v.pos.xy;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            float ellipse(float2 uv, float4 area)
            {
                float2 d = (uv - area.xy) / area.zw;
                return 1 - smoothstep(.07, 1, dot(d,d));
            }
            // One softly pulsing mote per cell. Translating the lattice keeps the path
            // continuous as each mote passes behind the controls.
            float motes(float2 uv, float t)
            {
                float2 field = uv * float2(6,10) - float2(.047,.15) * t;
                float2 cell = floor(field);
                float seed = frac(sin(dot(cell,float2(17.17,93.41))) * 4375.45);
                float2 center = .25 + .5 * float2(seed,frac(seed*27.6));
                center.x += .12 * sin(t*1.2 + seed*21);
                float2 particle = frac(field) - center;
                float radius = lerp(.010,.029,seed);
                return (1 - smoothstep(radius*.15,radius+.009,length(particle)))
                     * smoothstep(.28,.96,.5+.5*sin(t*1.65+seed*39));
            }
            half4 frag(Varying i):SV_Target
            {
                float t = _Clock;
                float2 uv = i.uv;
                half3 painted = tex2D(_MainTex,uv).rgb;
                float water = (1-smoothstep(_Waterline-.045,_Waterline,uv.y)) *
                              smoothstep(.025,.16,min(painted.g,painted.b)-painted.r);
                float flow = sin(uv.y*170 + t*2.7 + sin(uv.x*23)*1.8) +
                             .46*sin(uv.y*235 - t*3.2 - uv.x*30);
                float reflections = pow(saturate(.5+.5*flow/1.46),9);
                float light = ellipse(uv,_Source);
                float d = uv.x - _Source.x - (uv.y-_Source.y)*.55;
                float rays = pow(.5+.5*cos(d*32 + sin(d*51)),5);
                float breath = .5+.5*sin(t*.85 + _Source.x*8);
                float ambience = smoothstep(.11,.18,uv.y)*(1-smoothstep(.72,.78,uv.y));
                painted += ambience * (water*reflections*half3(.035,.09,.085)
                           + _Tint.rgb*(light*(.014+.06*rays)*(.5+.5*breath)
                           + motes(uv,t)*(.32+.40*light)));
                half alpha = i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return half4(painted*i.color.rgb,alpha);
            }
            ENDCG
        }
    }
}
