Shader "SevenBells/Watermill/Relic Halo"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A{float3 p:POSITION;float2 uv:TEXCOORD0;};
            struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
            V Vert(A i){V o;o.p=TransformObjectToHClip(i.p);o.uv=2*i.uv-1;return o;}
            half4 Frag(V i):SV_Target
            {
                float r=length(i.uv), a=atan2(i.uv.y,i.uv.x), t=_Time.y;
                float rim=1-smoothstep(.017,.055,abs(r-.83));
                float rays=pow(saturate(.5+.5*cos(6*a+t*2)),6)*smoothstep(.35,.68,r)*(1-smoothstep(.72,.99,r));
                float glow=(1-smoothstep(.22,.89,r))*.50;
                float2 beacon=float2(cos(t*.95),sin(t*.95))*.72;
                float2 d=abs(i.uv-beacon);
                float star=saturate(1-min(d.x*24+d.y*7,d.y*24+d.x*7));
                return half4(lerp(half3(1,.66,.09),half3(1,1,.88),saturate(rim*.65+star)),
                    saturate(glow+rim*(.85+.15*sin(t*3))+rays*.76+star));
            }
            ENDHLSL
        }
    }
}
