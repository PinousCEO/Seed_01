// Textured spell sprites. One material covers additive light and opaque smoke:
// output is premultiplied, and the per-vertex "additive" factor removes coverage.
// A panned flow noise bends each sprite and eats its edge, so flames and energy keep moving.
Shader "SevenBells/Classic Vfx"
{
    Properties { _MainTex("Atlas",2D)="white"{} _FlowTex("Flow noise",2D)="gray"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_FlowTex); SAMPLER(sampler_FlowTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END
            struct Attributes { float4 position:POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; float4 fx:TEXCOORD1; float4 cell:TEXCOORD2; };
            struct Varyings { float4 clip:SV_POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; float4 fx:TEXCOORD1; float4 cell:TEXCOORD2; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.clip=TransformObjectToHClip(v.position.xyz);
                o.color=v.color; o.uv=v.uv; o.fx=v.fx; o.cell=v.cell;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb=SRGBToLinear(o.color.rgb);
                #endif
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                // cell.xy = atlas cell, cell.z = per-particle seed, cell.w = flow strength.
                float flow=i.cell.w;
                float2 local=i.uv.xy;
                float2 pan=float2(.13,-.71)*_Time.y+i.cell.z*float2(.37,.61);
                half3 n=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,local*.55+pan).rgb;
                half fine=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,local*1.3+pan*1.7).b;
                local=clamp(local+(n.rg-.5)*.34*flow,.012,.988);
                half4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,(i.cell.xy+local)*float2(.25,.2));
                // uv.z erodes the shape from its thin edges inwards; uv.w is the edge softness.
                half shape=t.a-flow*.42*(fine-.35)*(1-t.a*.6);
                half a=smoothstep(i.uv.z,i.uv.z+i.uv.w,shape);
                half v=saturate(t.r*a+flow*.25*(fine-.5));
                // Three-stop ramp: saturated shadow rim, body colour, white-hot core.
                half3 rim=i.color.rgb*i.color.rgb*half3(.9,.55,.75);
                half3 col=lerp(rim,i.color.rgb,smoothstep(.05,.5,v));
                col=lerp(col,lerp(i.color.rgb,half3(1,1,1),.85),i.fx.y*smoothstep(.5,.92,v));
                a*=i.color.a;
                return half4(col*a*i.fx.z,a*(1-i.fx.x));
            }
            ENDHLSL
        }
    }
}
