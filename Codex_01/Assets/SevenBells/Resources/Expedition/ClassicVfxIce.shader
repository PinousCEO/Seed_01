// Cel-shaded solids for spell geometry: crystals, rocks, fire balls, vines, light pillars.
// Three flat tones per facet, a hard highlight and an ink outline, to sit with the outlined monsters.
// Glowing solids are shaded by how squarely a facet faces the lens, so a ball reads hot in the middle.
Shader "SevenBells/Classic Vfx Ice"
{
    Properties { _FlowTex("Noise",2D)="gray"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+27" "RenderType"="Transparent" "IgnoreProjector"="True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_FlowTex); SAMPLER(sampler_FlowTex);
        struct Attributes { float4 position:POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; float4 outward:TEXCOORD1; };
        struct Varyings { float4 clip:SV_POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; float4 world:TEXCOORD1; };
        // uv: x height along the solid, y seed, z flash, w dissolve. outward.w: glow.
        #include "PaintSpell.hlsl"
        void Dissolve(Varyings i)
        {
            float2 across=float2(dot(i.world.xyz,UNITY_MATRIX_V[0].xyz),dot(i.world.xyz,UNITY_MATRIX_V[1].xyz));
            half grain=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,across*.45+i.uv.y).b;
            clip(grain-i.uv.w*1.15+.08);
        }
        half3 Pigment(half4 c)
        {
            #ifndef UNITY_COLORSPACE_GAMMA
            return SRGBToLinear(c.rgb);
            #else
            return c.rgb;
            #endif
        }
        ENDHLSL
        Pass
        {
            // Ink: the same solid, swollen and pushed behind itself.
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One Zero, Zero One
            ZWrite On ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            Varyings Vert(Attributes v)
            {
                Varyings o; float3 away=-UNITY_MATRIX_V[2].xyz;
                o.world.xyz=TransformObjectToWorld(v.position.xyz)+v.outward.xyz*.045+away*.12;
                o.world.w=v.outward.w;
                o.clip=TransformWorldToHClip(o.world.xyz); o.uv=v.uv; o.color=v.color; return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                if(i.world.w>=9.5)discard;
                if(i.world.w>3.5 && i.world.w<4.5)discard;
                Dissolve(i);
                half3 body=Pigment(i.color);
                // Cold solids get a navy line; glowing ones a deep line of their own hue.
                half3 ink=lerp(body*half3(.10,.14,.30)+half3(.01,.02,.06),body*body*half3(.62,.30,.30),saturate(i.world.w));
                return half4(lerp(ink,lerp(body,half3(1,1,1),.6),(i.world.w<1.5?saturate(i.uv.z):0)),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite On ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            Varyings Vert(Attributes v)
            {
                Varyings o; o.world.xyz=TransformObjectToWorld(v.position.xyz); o.world.w=v.outward.w;
                o.clip=TransformWorldToHClip(o.world.xyz); o.uv=v.uv; o.color=v.color; return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                if(i.world.w>=9.5)return PaintSpell(i.uv,(int)round(i.world.w)-10);
                Dissolve(i);
                float3 right=UNITY_MATRIX_V[0].xyz, up=UNITY_MATRIX_V[1].xyz, toEye=UNITY_MATRIX_V[2].xyz;
                float3 n=normalize(cross(ddy(i.world.xyz),ddx(i.world.xyz)));
                if(dot(n,toEye)<0)n=-n;
                half3 body=Pigment(i.color);
                half3 col; half opacity=1;
                if(i.world.w>1.5 && i.world.w<2.5){
                    float2 face=float2(dot(i.world.xyz,right),dot(i.world.xyz,up));
                    float flow=sin(face.x*10+i.uv.y*9)+.52*sin(face.y*14-i.uv.y*21);
                    float fire=i.uv.x+.105*flow+.20*dot(n,up);
                    col=fire<.27?half3(.74,.033,.019):fire<.58?half3(1,.14,.018):
                        fire<.80?half3(1,.54,.034):half3(1,.91,.38);
                }else if(i.world.w>2.5 && i.world.w<3.5){
                    float3 local=float3(i.uv.y,i.uv.z,i.uv.x);
                    float crust=min(abs(sin(local.x*3.9+local.z*5+1.6*sin(local.y*3))),abs(sin(local.z*8+local.y*2.4))+.08);
                    float light=dot(n,normalize(up*.65-right*.67+toEye*.42));
                    col=light>.48?half3(.23,.115,.096):half3(.075,.04,.057);
                    if(crust<.17)col=crust<.075?half3(1,.66,.09):half3(1,.18,.015);
                }else if(i.world.w>3.5 && i.world.w<4.5){
                    opacity=lerp(.28,.79,smoothstep(0,.82,dot(n,toEye)))*(1-i.uv.w);
                    half vapor=dot(n,normalize(up*.8-right*.35+toEye*.48));
                    col=vapor<-.1?body*half3(.52,.55,.86):vapor<.55?body:lerp(body,half3(.72,.88,.66),.38);
                }else if(i.world.w>.5 && i.world.w<1.5){
                    // Self-lit: white-hot where it faces the lens, body colour, then a deep rim.
                    half facing=dot(n,toEye)+.12*dot(n,up);
                    half3 hot=lerp(body,half3(1,1,.92),.72), rim=body*body*half3(1.05,.55,.5)+body*.18;
                    col=facing>.8?hot:facing>.45?body:rim;
                }else{
                    float3 light=normalize(up*.55-right*.72+toEye*.42);
                    half lit=dot(n,light);
                    half3 shadow=body*half3(.36,.48,.80)+half3(0,.01,.04), bright=lerp(body,half3(1,1,1),.52);
                    col=lit<.05?shadow:lit<.55?body:bright;
                    if(lit>.86)col=lerp(bright,half3(1,1,1),.8);
                    // The base sinks a step darker so the cluster reads as rooted.
                    if(i.uv.x<.16)col=lerp(col,shadow*.78,.6);
                }
                col=lerp(col,lerp(body,half3(1,1,1),.8),(i.world.w<1.5?saturate(i.uv.z):0)*.7);
                return half4(col,opacity);
            }
            ENDHLSL
        }
    }
}
