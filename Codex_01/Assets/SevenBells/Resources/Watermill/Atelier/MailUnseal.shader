Shader "SevenBells/Wind Mail/Unseal"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI texture", 2D) = "white" {}
        _Dye ("Seal ink (sRGB)", Vector) = (.4,.6,1,1)
        _Pose ("Charge, seconds since break, strength, running time", Vector) = (0,-1,0,0)
        _View ("Height over width, seal height", Vector) = (1.778,.55,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Dye, _Pose, _View;
            struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Pixel vert(Vertex v) { Pixel o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o; }
            half4 frag(Pixel i):SV_Target
            {
                float live=step(0,_Pose.y), age=max(0,_Pose.y), strength=_Pose.z;
                float2 p=(i.uv-float2(.5,_View.y))*float2(1,_View.x);
                float radius=length(p), a=atan2(p.y,p.x+.00001);
                float front=(.54+.22*strength)*(1-exp(-4*age));
                float ring=exp(-85*abs(radius-front))*live*exp(-4*age);
                float heat=pow(_Pose.x,3)*(1-live);
                float halo=exp(-10*radius)*(heat*.5+live*exp(-5*age));
                float fan=pow(.5+.5*cos(14*a+.6*sin(7*a)-_Pose.w*.26),5);
                float fine=pow(.5+.5*cos(41*a+.9*sin(9*a)+_Pose.w*.32),16);
                float rays=(fan*.56+fine*.44)*smoothstep(.025,.15,radius)*exp(-2.1*radius);
                rays*=live*(.48+.52*strength)*exp(-2.2*age);
                float flare=exp(-55*abs(p.y)-3.2*abs(p.x))*live*exp(-6*age);
                half3 light=lerp(_Dye.rgb,half3(1,.91,.69),.5);
                #ifndef UNITY_COLORSPACE_GAMMA
                light=GammaToLinearSpace(light);
                #endif
                return half4(light,i.color.a*saturate(halo+rays+flare+ring*(.60+.38*strength)));
            }
            ENDCG
        }
    }
}
