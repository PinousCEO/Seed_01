#ifndef SEVENBELLS_MILL_SHADOW_SAMPLING
#define SEVENBELLS_MILL_SHADOW_SAMPLING
sampler2D _Sunlight;
float4 _Sunlight_TexelSize;
half MillShade(float3 light,float radius,float bias)
{
    if(any(light.xy<0) || any(light.xy>1) || light.z<0 || light.z>1)return 0;
    float2 tap=radius*_Sunlight_TexelSize.xy;
    half4 depth=half4(tex2D(_Sunlight,light.xy+tap*float2(-.83,-.39)).r,
        tex2D(_Sunlight,light.xy+tap*float2(.42,-.88)).r,
        tex2D(_Sunlight,light.xy+tap*float2(-.35,.91)).r,
        tex2D(_Sunlight,light.xy+tap*float2(.86,.43)).r);
    return dot(smoothstep(bias,bias+.005,light.z-depth),half4(.25,.25,.25,.25));
}
#endif
