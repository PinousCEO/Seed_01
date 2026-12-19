Shader "SevenBells/Mill painted edges"
{
    Properties
    {
        [PerRendererData] _MainTex ("Mill view",2D)="black" {}
        _StencilComp ("Stencil Comparison", Float)=8
        _Stencil ("Stencil ID", Float)=0
        _StencilOp ("Stencil Operation", Float)=0
        _StencilWriteMask ("Stencil Write Mask", Float)=255
        _StencilReadMask ("Stencil Read Mask", Float)=255
        _ColorMask ("Color Mask", Float)=15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float4 _ClipRect, _MainTex_TexelSize; float2 _Nib;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float2 local:TEXCOORD0; float2 uv:TEXCOORD1; half4 color:COLOR; };
            Varying vert(Vertex v)
            {
                Varying o; o.pos=UnityObjectToClipPos(v.pos); o.local=v.pos.xy; o.uv=v.uv; o.color=v.color; return o;
            }
            half Wood(half4 pixel) { return smoothstep(.005,.11,pixel.r-pixel.b)*pixel.a; }
            half4 frag(Varying i):SV_Target
            {
                float2 footprint=fwidth(i.uv);
                half4 c=.25*(tex2D(_MainTex,i.uv+footprint*float2(.30,.16))+tex2D(_MainTex,i.uv-footprint*float2(.30,.16))
                    +tex2D(_MainTex,i.uv+footprint*float2(-.16,.30))+tex2D(_MainTex,i.uv-footprint*float2(-.16,.30)));
                half4 l=tex2D(_MainTex,i.uv-float2(_Nib.x,0)),r=tex2D(_MainTex,i.uv+float2(_Nib.x,0));
                half4 d=tex2D(_MainTex,i.uv-float2(0,_Nib.y)),u=tex2D(_MainTex,i.uv+float2(0,_Nib.y));
                half surround=max(max(Wood(l),Wood(r)),max(Wood(d),Wood(u)));
                half inkAlpha=.78*surround;
                half a=c.a+(1-c.a)*inkAlpha;
                half3 ink=half3(.29,.188,.122);
                #ifndef UNITY_COLORSPACE_GAMMA
                ink=GammaToLinearSpace(ink);
                #endif
                half3 color=(c.rgb+(1-c.a)*inkAlpha*ink)/max(a,.005);
                half neighbour=max(max(l.g,r.g),max(d.g,u.g));
                half crease=.34*Wood(c)*smoothstep(.026,.19,neighbour-c.g);
                color=lerp(color,ink,crease);
                half4 outColor=half4(color,a)*i.color;
                #ifdef UNITY_UI_CLIP_RECT
                outColor.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return outColor;
            }
            ENDCG
        }
    }
}
