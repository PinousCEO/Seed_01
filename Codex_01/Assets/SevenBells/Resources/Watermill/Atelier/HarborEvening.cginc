#ifndef SEVEN_BELLS_HARBOR_EVENING
#define SEVEN_BELLS_HARBOR_EVENING
// A fixed patch of sky above the harbor, sampled by camera elevation.
half3 HarborAir(float elevation)
{
    return lerp(half3(.84,.68,.65),half3(.30,.43,.64),smoothstep(-.34,1.29,elevation));
}
half3 HarborEvening(sampler2D clouds, float2 uv)
{
    half3 air=HarborAir(uv.y);
    float2 patch=float2(uv.x,.42+.58*uv.y);
    half3 paint=tex2D(clouds,saturate(patch)).rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
    paint=LinearToGammaSpace(paint);
    #endif
    half luma=dot(paint,half3(.299,.587,.114));
    half cloudsInLight=smoothstep(-.12,.33,paint.r-paint.b)*smoothstep(.23,.8,luma);
    half3 rim=lerp(half3(.57,.47,.58),half3(1,.88,.72),smoothstep(.25,.93,luma));
    rim+=.15*(paint-luma);
    float edge=smoothstep(-.002,.035,min(patch.x,1-patch.x));
    half3 color=lerp(air,rim,cloudsInLight*edge*smoothstep(-.27,.35,uv.y));
    #ifndef UNITY_COLORSPACE_GAMMA
    color=GammaToLinearSpace(saturate(color));
    #endif
    return color;
}
#endif
