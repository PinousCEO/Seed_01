#ifndef SEVENBELLS_SPELL_BOUNCE_INCLUDED
#define SEVENBELLS_SPELL_BOUNCE_INCLUDED
// xyz is the brightest live spell's world position. w is its inverse squared light radius.
float4 _SBSpellLight;
half4 _SBSpellRadiance;
half3 SpellBounce(float3 worldPos, half3 surface)
{
    float3 offset = worldPos - _SBSpellLight.xyz;
    half falloff = saturate(1.0 - dot(offset,offset) * _SBSpellLight.w);
    return _SBSpellRadiance.rgb * (falloff * falloff) * (0.23h + 0.77h * surface);
}
#endif
