using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    // Meteor impact lobes intersect the camera ray in world space. The ground pass carries the contact glow.
    internal sealed class SpellAtmosphere
    {
        internal readonly Material Cloud, Ground, Crust;
        internal readonly Mesh BoundsMesh, GroundMesh, StoneMesh;
        readonly Texture3D noise;

        public SpellAtmosphere()
        {
            const int side=48;
            var source=GameContent.Load<TextAsset>("Expedition/SpellTurbulence");
            noise=new Texture3D(side,side,side,TextureFormat.RG16,false) {
                name="Periodic spell turbulence", wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Bilinear
            };
            noise.SetPixelData(source.bytes,0);
            noise.Apply(false,true);
            Cloud=Medium("SpellCloud");
            Ground=Medium("SpellGround");Crust=Medium("MeteorCrust");
            StoneMesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            BoundsMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            GroundMesh=new Mesh {name="Spell ground projection"};
            GroundMesh.vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)};
            GroundMesh.triangles=new[]{0,1,2,0,2,3};GroundMesh.RecalculateBounds();
        }
        Material Medium(string shader)
        {
            var material=new Material(Resources.Load<Shader>("Expedition/"+shader));
            if(material.HasProperty("_NoiseTex"))material.SetTexture("_NoiseTex",noise);
            return material;
        }
        internal void Dispose()
        {
            Object.Destroy(Crust);Object.Destroy(Cloud);Object.Destroy(Ground);Object.Destroy(GroundMesh);Object.Destroy(noise);
        }
    }

    internal sealed partial class WorldSpell
    {
        readonly SpellAtmosphere atmosphere;
        MeshRenderer cloud, ground, stone;
        MaterialPropertyBlock fieldParameters;
        static readonly int Evolution=Shader.PropertyToID("_Evolution");
        float MeteorSize=>Mathf.Min(size,1.1f);
        bool Meteor=>element==0 && form==2 && primary;

        MeshRenderer MediumRenderer(string name,Mesh shape,Material material)
        {
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.layer=root.gameObject.layer;obj.transform.SetParent(root,false);
            obj.GetComponent<MeshFilter>().sharedMesh=shape;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return renderer;
        }
        void ClearMedium()
        {
            if(stone)stone.enabled=false;
            if(cloud)cloud.enabled=false;
            if(ground)ground.enabled=false;
        }
        void SetMedium(MeshRenderer renderer,Vector3 center,Vector3 scale,Quaternion rotation,float phase)
        {
            var frame=renderer.transform;
            frame.SetLocalPositionAndRotation(center,rotation);frame.localScale=scale;
            fieldParameters??=new MaterialPropertyBlock();
            fieldParameters.SetVector(Evolution,new Vector4(phase,element,form,age));
            renderer.SetPropertyBlock(fieldParameters);renderer.enabled=true;
        }
        // Negative phase means approach. Zero is the exact frame that releases the hit.
        void DrawMedium(float phase)
        {
            if(!ground)ground=MediumRenderer("ImpactFootprint",atmosphere.GroundMesh,atmosphere.Ground);
            SetMedium(ground,Up*.080f*size,Vector3.one*(1.13f*MeteorSize),Quaternion.identity,phase);
            if(phase<0){
                if(!stone)stone=MediumRenderer("MeteorCore",atmosphere.StoneMesh,atmosphere.Crust);
                stone.enabled=true;
                float speed=1+phase;
                stone.transform.SetLocalPositionAndRotation(FlightPoint(speed,0),
                    Quaternion.Euler(32+speed*28,51+speed*62,-18-speed*32));
                stone.transform.localScale=new Vector3(.30f,.33f,.34f)*MeteorSize;
                return;
            }
            if(stone)stone.enabled=false;
            if(phase>.94f){if(cloud)cloud.enabled=false;return;}
            if(!cloud)cloud=MediumRenderer("SpellCloudVolume",atmosphere.BoundsMesh,atmosphere.Cloud);
            float spread=1-Mathf.Pow(1-phase,4);
            float width=.59f+1.36f*spread,height=.66f+.91f*spread;
            var extent=new Vector3(width,height,width)*MeteorSize;
            var drift=Right*(.10f*phase*phase)+Up*(.10f*phase);
            SetMedium(cloud,Up*(extent.y*.47f)+drift*size,extent,Quaternion.identity,phase);
        }

        void MeteorBreakout(float t)
        {
            // The shock breaks out radially before the slower smoke rises. Curves bend
            // back over the lip; the hot inner stroke travels with its wider orange edge.
            for(int k=0;k<9;k++){
                float q=(t-.039f*Noise(k+40))/(.22f+.13f*Noise(k+27));
                if(q<=0 || q>=1)continue;
                float front=1-(1-q)*(1-q)*(1-q);
                float back=Smooth((q-.24f)/.76f)*.99f;
                var radial=Rad(k*2.40f+.10f);
                var side=Vector3.Cross(Up,radial);
                float reach=(.48f+.76f*Noise(k+60))*MeteorSize;
                float height=(.22f+.70f*Noise(k+17))*MeteorSize;
                float span=(.085f+.12f*Noise(k+5))*size*Mathf.Sin(q*Mathf.PI);
                for(int j=0;j<9;j++){
                    float u=j/8f, v=Mathf.Lerp(back,front,u);
                    sweep[j]=radial*(reach*v)+side*(.18f*v*v*size)+Up*((.14f+.83f*Mathf.Sin(v*2.05f))*height);
                    breadth[j]=span*(.05f+Mathf.Sin(u*Mathf.PI)*1.15f);
                }
                g.PaintedBand(sweep,breadth,9,side,Soot,Vermilion,Honey);
                for(int j=0;j<9;j++)breadth[j]*=.41f;
                lightGeometry.LightBand(sweep,breadth,9,side,new Color32(255,247,188,255));
            }
        }

        static readonly Vector3 MeteorSky=new(-2.02f,2.70f,1.50f);
        void DrawMeteor()
        {
            float phase=age<travel?age/travel-1:Unit((age-travel)/AfterTime);
            DrawMedium(phase);
            lightGeometry.Clear();
            if(phase<0){
                float t=1+phase;
                var head=FlightPoint(t,0);
                var back=MeteorSky.normalized;
                var side=Vector3.Cross(Up,back).normalized;
                var cross=Vector3.Cross(back,side);
                // One tapered core and two shorter tongues pull apart behind the nose.
                // The outer tongues curl in opposite directions as the stone accelerates.
                for(int k=0;k<3;k++){
                    float hand=k==1?-1:1;
                    var fin=k==0?Vector3.zero:(side*hand+.27f*cross).normalized;
                    float length=(k==0?1.46f:k==1?.96f:.76f)*(.72f+.37f*t);
                    for(int j=0;j<sweep.Length;j++){
                        float u=j/(sweep.Length-1f);
                        float curl=Mathf.Sin(u*6.1f-t*7.8f)*u*u;
                        var drift=side*(.16f*curl)+cross*(.055f*Mathf.Sin(3*u+t*4)*u);
                        var flare=k==0?Vector3.zero:fin*(.16f+.19f*Mathf.Sin(u*Mathf.PI)+.22f*u+.07f*curl);
                        sweep[j]=head+(back*(.14f+u*length)+drift+flare)*MeteorSize;
                        float taper=Mathf.Pow(1-u,.83f)*(.82f+.26f*Mathf.Sin(u*Mathf.PI));
                        breadth[j]=(k==0?.25f:.117f)*taper*Mathf.SmoothStep(.12f,1,u/.14f)*MeteorSize;
                    }
                    g.CometFlame(sweep,breadth,side,cross,k==0?.86f:.73f);
                }
                Illuminate(head,.87f);
            }else{
                Illuminate(Up*.16f*size,1.72f*Mathf.Exp(-phase*9));
                float flash=Window(phase,.023f,.11f)*(1-Smooth((phase-.13f)/.15f));
                if(flash>.008f)g.ImpactStar(Up*.48f*MeteorSize,Right,(Forward+.50f*Up).normalized,
                    (.61f+.29f*Smooth(phase/.10f))*flash*MeteorSize,.24f);
                // The shell tears into three turning crescents after the central flash.
                for(int i=0;i<3;i++){
                    float q=Unit((phase-.085f-.026f*i)/.47f);
                    float power=Window(q,.17f,.52f);
                    Crescent(Up*(.18f+.17f*q)*MeteorSize,Right,Forward+.23f*Up,
                        i*Tau/3+.52f*q,1.22f,(.41f+.68f*Smooth(q/.72f))*MeteorSize,
                        .16f*power*MeteorSize,Soot,Vermilion,Honey);
                }
                MeteorBreakout(phase);
                for(int k=0;k<18;k++){
                    float delay=.085f*Noise(k+20),duration=.38f+.51f*Noise(k+49);
                    float q=(phase-delay)/duration;
                    if(q<0 || q>=1)continue;
                    var dir=Rad(k*2.39996f);
                    float reach=(.47f+.96f*Noise(k+51))*MeteorSize;
                    float arc=(.22f+.88f*Noise(k+88))*MeteorSize;
                    float tail=.14f+.12f*Noise(k), width=(.029f+.030f*Noise(k+13))*size;
                    Color32 tint=Color32.Lerp(new Color32(255,232,153,255),new Color32(255,97,22,155),q);
                    for(int j=0;j<6;j++){
                        float u=j*.2f;
                        float a=Mathf.Max(0,q-(1-u)*tail);
                        sweep[j]=dir*((.06f+a*(1.6f-.60f*a))*reach)+Up*((3.8f*arc*a*(1-a))+.075f*size);
                        breadth[j]=width*(1-q*q)*(.15f+.85f*u);
                    }
                    if(k%3==0)g.PaintedBand(sweep,breadth,6,Right+Forward,Soot,Vermilion,Honey);
                    g.Gem(sweep[4],sweep[5]+(sweep[5]-sweep[4])*.43f,breadth[5]*1.1f,Copper,Lit);
                    lightGeometry.LightBand(sweep,breadth,6,Right+Forward,tint);
                }
            }
            g.Upload(mesh);
            UploadWake();
        }
    }
}
