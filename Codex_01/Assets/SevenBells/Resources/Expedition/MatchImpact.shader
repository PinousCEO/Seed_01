Shader "SevenBells/Match Impact"
{
    Properties { _Tint ("Element", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Origin, _Band, _Tint;
            CBUFFER_END
            struct Input { float3 positionOS:POSITION; float2 grid:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; float2 grid:TEXCOORD0; };
            Output Vert(Input i)
            {
                Output o; o.pos=TransformObjectToHClip(i.positionOS); o.grid=i.grid; return o;
            }
            half4 Frag(Output i):SV_Target
            {
                float2 d=abs(i.grid-_Origin.xy);
                float2 tile=abs(floor(i.grid)+.5-_Origin.xy);
                bool wave=_Band.z<.5;
                float along=_Band.z<1.5?d.x:d.y;
                float across=_Band.z<1.5?d.y:d.x;
                // Clip to the same occupied grid cells as the damage test, including at the board edges.
                clip(wave?_Band.w+.01-tile.x-tile.y:.48-across);
                float distance=wave?d.x+d.y:along+across*.8;
                float behind=_Band.x-distance;
                float aa=max(.014,fwidth(distance));
                float edge=smoothstep(-aa,aa,behind);
                float crest=1-smoothstep(.09,.12+aa,behind);
                float flank=wave?1:1-smoothstep(.15,.45,across);
                float wake=(1-smoothstep(.14,.75,behind))*(.40+.60*flank);
                half3 ink=lerp(_Tint.rgb*.30,_Tint.rgb,flank*saturate(1-behind));
                half3 color=lerp(ink,lerp(_Tint.rgb,half3(1,.98,.89),.68),crest);
                float footprint=wave?.10:.12*flank;
                return half4(color,edge*_Band.y*saturate(footprint+.7*wake+.18*crest));
            }
            ENDHLSL
        }
    }
}
