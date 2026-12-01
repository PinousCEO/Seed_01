#ifndef SEVEN_BELLS_SUMMON_CANVAS
#define SEVEN_BELLS_SUMMON_CANVAS
#include "UnityCG.cginc"
#include "UnityUI.cginc"
struct PaintVertex {float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR;};
struct PaintPixel {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; float2 local:TEXCOORD1;};
float4 _ClipRect;
PaintPixel vert(PaintVertex v)
{
    PaintPixel p;
    p.pos=UnityObjectToClipPos(v.vertex);
    p.local=v.vertex.xy;
    p.uv=v.uv;
    p.color=v.color;
    return p;
}
half4 CanvasPaint(PaintPixel p,half3 rgb)
{
    half a=p.color.a;
    #ifdef UNITY_UI_CLIP_RECT
    a*=UnityGet2DClipping(p.local,_ClipRect);
    #endif
    return half4(rgb*p.color.rgb,a);
}
#endif
