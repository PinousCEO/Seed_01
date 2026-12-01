Shader "SevenBells/Spell Cloud"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-2" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Back ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Evolution;
            CBUFFER_END
            struct Varyings {float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 ws:TEXCOORD1;};
            Varyings Vert(float3 pos:POSITION){
                Varyings o;o.local=pos*2;o.ws=TransformObjectToWorld(pos);o.pos=TransformWorldToHClip(o.ws);return o;
            }
            // Intersect overlapping lobes in the field camera's local ray. The first
            // surface owns the contour, so ink follows the silhouette even on an orbit.
            void Lobe(float3 origin,float3 ray,float3 center,float3 axes,float maxDepth,
                      inout float nearest,inout float3 normal,inout float rimDepth)
            {
                float3 o=(origin-center)/axes, d=ray/axes;
                float a=dot(d,d), b=dot(o,d), c=dot(o,o)-1;
                float disc=b*b-a*c;
                if(disc<=0)return;
                float hit=(-b-sqrt(disc))/a;
                if(hit<0 || hit>=nearest || hit>=maxDepth)return;
                nearest=hit;
                normal=normalize((o+d*hit)/axes);
                rimDepth=sqrt(disc/a);
            }
            half4 MeteorBloom(float3 origin,float3 ray,float depth,float t)
            {
                float nearest=10,edge=0;
                float3 normal=0;
                float roll=smoothstep(.01,.49,t), drift=smoothstep(.55,1,t);
                float r=.37+.17*roll;
                float puff=(1-.58*drift)*smoothstep(0,.075,t);
                [unroll] for(int j=0;j<6;j++){
                    float a=j*1.0472+.19+sin(j*2.4)*.17+.25*roll;
                    float3 center=float3(cos(a)*r,-.37+.22*roll+.22*drift+.11*cos(2*a),sin(a)*r);
                    float width=(.42+.06*cos(j*3.7))*puff+.012;
                    Lobe(origin,ray,center,float3(width,width*(1+.31*roll),width*.92),depth,nearest,normal,edge);
                }
                float tower=.39*(1-smoothstep(.23,.63,t))+.012;
                Lobe(origin,ray,float3(.02,-.27+.64*roll,-.04),float3(tower,tower*1.4,tower),depth,nearest,normal,edge);
                if(nearest>=10)return 0;
                float3 pos=origin+nearest*ray;
                float lit=dot(normal,normalize(float3(-.53,.84,-.28)))+.075*sin(pos.x*8+pos.y*5);
                float3 ink=float3(.40,.15,.21);
                float3 shade=lerp(float3(.85,.20,.13),float3(.53,.31,.36),smoothstep(.29,.62,t));
                float3 face=lerp(float3(1,.52,.17),float3(.73,.51,.47),smoothstep(.31,.66,t));
                float3 key=lerp(float3(1,.91,.51),float3(.94,.75,.59),smoothstep(.31,.66,t));
                float3 color=lerp(shade,face,smoothstep(-.02,.055,lit));
                color=lerp(color,key,smoothstep(.59,.66,lit));
                color=lerp(ink,color,smoothstep(.09,.23,edge));
                float alpha=smoothstep(.012,.13,edge)*(1-smoothstep(.47,.93,t));
                #ifndef UNITY_COLORSPACE_GAMMA
                color=SRGBToLinear(color);
                #endif
                return half4(color*alpha,alpha);
            }


            half4 Frag(Varyings i):SV_Target {
                float3 viewRay=-GetWorldSpaceNormalizeViewDir(i.ws);
                float3 objectRay=2*TransformWorldToObjectDir(viewRay,false);
                float3 ray=normalize(objectRay);
                float3 inv=(step(0,ray)*2-1)/max(abs(ray),.0001);
                float3 farPlane=((step(0,ray)*2-1)-i.local)*inv;
                float distance=max(0,min(farPlane.x,min(farPlane.y,farPlane.z)));
                float raw=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos));
                float sceneEye=IsPerspectiveProjection()?LinearEyeDepth(raw,_ZBufferParams):LinearDepthToEyeDepth(raw);
                float frontEye=-TransformWorldToView(i.ws).z;
                float viewCos=max(.001,-TransformWorldToViewDir(viewRay).z);
                distance=min(distance,max(0,sceneEye-frontEye)*length(objectRay)/viewCos);
                return MeteorBloom(i.local,ray,distance,_Evolution.x);
            }
            ENDHLSL
        }
    }
}
