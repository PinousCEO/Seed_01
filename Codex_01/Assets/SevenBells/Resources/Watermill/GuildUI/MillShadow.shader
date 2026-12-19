Shader "SevenBells/Mill shadow depth"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend One One
            BlendOp Min
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4x4 _LightSpace;
            struct Pixel { float4 pos:SV_POSITION; float depth:TEXCOORD0; };
            Pixel vert(float4 vertex:POSITION)
            {
                Pixel o;
                float3 light=mul(_LightSpace,mul(unity_ObjectToWorld,vertex)).xyz;
                o.pos=float4(2*light.xy-1,.5,1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y=-o.pos.y;
                #endif
                o.depth=light.z;return o;
            }
            half4 frag(Pixel i):SV_Target { return i.depth; }
            ENDCG
        }
    }
}
