using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    internal sealed partial class WorldSpell
    {
        static readonly Color32 FrostWhite=new(230,255,247,237);
        static readonly Color32[] TrailLight={
            new(255,124,36,166),new(113,219,255,128),new(188,151,255,155),
            new(173,221,104,100),new(255,224,138,173)};
        readonly Vector3[] sweep=new Vector3[16];
        readonly float[] breadth=new float[16];

        void PrepareWake()
        {
            var style=element==1?wakeMaterial:washMaterial;
            if(wakeMesh){wakeRenderer.sharedMaterial=style;return;}
            wakeObject=new GameObject("SpellAfterlight",typeof(MeshFilter),typeof(MeshRenderer));
            wakeObject.layer=root.gameObject.layer;wakeObject.transform.SetParent(root,false);
            wakeRenderer=wakeObject.GetComponent<MeshRenderer>();wakeRenderer.sharedMaterial=style;
            wakeRenderer.shadowCastingMode=ShadowCastingMode.Off;wakeRenderer.receiveShadows=false;
            wakeMesh=new Mesh{name="Swept spell light"};wakeMesh.MarkDynamic();
            wakeObject.GetComponent<MeshFilter>().sharedMesh=wakeMesh;
            wakeObject.SetActive(false);
        }

        bool HasWake=>scheduled && (primary || element==2 && form==5 || element==4 && form==9) && form>=0 && form<10;

        void DrawWake()
        {
            lightGeometry.Clear();
            if(!primary)return;
            float elapsed=age-travel;
            // Sample the final approach even after contact: the tail drains into the same
            // point as the head instead of being replaced with an unrelated impact pose.
            if(travel>0 && elapsed<.135f && !(element==2 && form==5))
                ApproachTrail();
            if(elapsed>=0 && (element!=0 || form<2))
            {
                float t=Unit(elapsed/AfterTime);
                FirstContact(t);
                if(element!=0)FieldResponse(t);
            }
        }

        void UploadWake()
        {
            lightGeometry.Upload(wakeMesh);
            bool active=wakeMesh.vertexCount>0;
            if(wakeObject.activeSelf!=active)wakeObject.SetActive(active);
        }
        void ApproachTrail()
        {
            float end=Unit(age/travel);
            float start=Unit((age-.135f)/travel);
            if(end-start<.001f)return;
            float energy=Smooth(age/.075f)*(1-Smooth((age-travel)/.135f))*size;
            float width=element switch {0=>.29f,1=>.15f,2=>.14f,3=>.12f,_=>.21f};
            for(int i=0;i<12;i++){
                float u=i/11f;
                sweep[i]=FlightPoint(Mathf.Lerp(start,end,u),0);
                breadth[i]=Mathf.Sin(u*Mathf.PI)*energy*width;
            }
            var tint=TrailLight[element];
            lightGeometry.LightBand(sweep,breadth,12,Right,tint);
            // Crossed sweeps give the wake thickness through vertical drops and side casts.
            lightGeometry.LightBand(sweep,breadth,12,Up+Forward,tint);
        }

        void FirstContact(float t)
        {
            float energy=size*(1-Smooth(t/.32f));
            if(energy<.002f)return;
            var direction=(FlightPoint(1,0)-FlightPoint(.94f,0)).normalized;
            if(direction.sqrMagnitude<.01f)direction=Vector3.down;
            var side=Vector3.Cross(Mathf.Abs(direction.y)>.9f?Right:Up,direction).normalized;
            var cross=Vector3.Cross(direction,side);
            var p=Up*.065f*size;
            switch(element)
            {
                case 0:
                    for(int h=0;h<6;h++){
                        var dir=Rad(h*Mathf.PI/3+.32f);
                        var foot=p+dir*.08f*size;
                        Beam(foot,foot+(dir+Up*(.27f+.32f*(h%2)))*size*(.42f+t),.07f*energy,
                            Vector3.Cross(Up,dir),new Color32(255,221,121,232));
                    }
                    break;
                case 1:
                    // Broken facets carry momentum away from the nose of the incoming crystal.
                    for(int i=-1;i<=1;i+=2){
                        var edge=side*i;
                        var shard=p+(edge*(.06f+.69f*t)+Up*.12f)*size;
                        g.Gem(shard-direction*.12f*energy,shard+(direction*.24f+edge*.29f)*energy,.11f*energy,Mid,FrostWhite,.43f,.56f,4);
                    }
                    break;
                case 2:
                    for(int i=0;i<3;i++){
                        var dir=Rad(i*Tau/3+.31f);
                        var bend=p+(dir*.32f+Up*.17f)*energy;
                        g.Tube(p,bend,.056f*energy,.030f*energy,Lit,Mid);
                        g.Tube(bend,bend+(dir*.29f-Up*.10f)*energy,.030f*energy,0,Mid,Lit);
                    }
                    break;
                case 3:
                    g.Tube(p-direction*.26f*energy,p,.027f*energy,.088f*energy,Dark,Mid);
                    break;
                default:
                    Beam(p-side*.58f*energy,p+side*.58f*energy,.16f*energy,cross,TrailLight[4]);
                    Beam(p-cross*.39f*energy,p+cross*.39f*energy,.09f*energy,side,FrostWhite);
                    break;
            }
        }
        void Beam(Vector3 start,Vector3 end,float width,Vector3 spread,Color32 tint)
        {
            for(int j=0;j<5;j++){
                float q=j*.25f;sweep[j]=Vector3.Lerp(start,end,q);
                breadth[j]=width*(j==0?.38f:j==4?.10f:1);
            }
            lightGeometry.LightBand(sweep,breadth,5,spread,tint);
        }
        void LeafBlade(Vector3 start,Vector3 dir,float s,float bend)
        {
            g.Leaf(start,dir,s,bend,Dark,Mid,Lit);
        }
        void FieldResponse(float t)
        {
            // Secondary motion originates at the contact point and decays in field space.
            float force=Window(t,.115f,.52f)*size;
            if(force<.003f)return;
            if(element==1 && (form==2 || form==4)){
                // Two quick glints race across opposite sides of a cracking ice sheet.
                for(int arm=0;arm<6;arm++){
                    var d=Rad(arm*Tau/6+.32f);var cross=Vector3.Cross(Up,d);
                    float q=Unit((t-.028f*(arm%3))/.53f);
                    var tip=d*((.16f+1.65f*q)*size)+Up*.13f*size;
                    float streak=force*(1-q*q)*.20f;
                    Beam(tip-d*.46f*size,tip,streak,cross,new Color32(129,231,255,220));
                    if(arm%2==0 && q>.32f){
                        var fork=tip-d*.24f*size;
                        Beam(fork,fork+(d+cross)*.31f*force,streak*.57f,cross,new Color32(217,255,255,215));
                    }
                }
                int shards=form==4?4:form==2?7:3;
                for(int k=0;k<shards;k++){
                    var dir=Rad(k*Tau/shards+.32f);
                    float q=Unit((t-.04f*(k%3))/.91f);
                    var p=(dir*(q*(1.07f+.24f*Noise(k)))+Up*(.15f+(2.1f+.8f*Noise(k+1))*q*(1-q)))*size;
                    var normal=(dir+Up*(1.3f-2.9f*q)).normalized;
                    var cross=Vector3.Cross(Up,dir);
                    var cut=Quaternion.AngleAxis(q*132+k*29,normal)*cross;
                    float f=force*(.72f+.4f*Noise(k+4));
                    g.Gem(p-normal*.14f*f,p+normal*.18f*f,.093f*f,Mid,FrostWhite,.57f,.38f,4);
                    Beam(p-cut*.23f*f,p+cut*.23f*f,.069f*f,normal,new Color32(170,245,255,197));
                }
            }else if(element==3 && (form==8 || form==9)){
                // Falling petals rotate around their own axes and drift out of the growing vine.
                for(int petal=0;petal<12;petal++){
                    float life=(t-petal%4*.054f)/.83f;
                    if(life<=0 || life>=1)continue;
                    float angle=petal*2.4f+life*(1.8f+.7f*Noise(petal));
                    var radial=Rad(angle);
                    var tip=(radial*(.34f+life*(.68f+.70f*Noise(petal+6)))+
                        Up*(.26f+.88f*Mathf.Sin(life*Mathf.PI)+.35f*Noise(petal+17)))*size;
                    var length=Quaternion.AngleAxis(life*173+petal*39,radial)*Up;
                    var curl=Vector3.Cross(radial,length);
                    float width=.10f*size*Window(life,.16f,.67f);
                    for(int j=0;j<6;j++){
                        float u=j/5f;
                        flamePath[j]=tip+length*((u-.5f)*width*3.7f)+curl*(u*u*width);
                        flameWidths[j]=Mathf.Sin(Mathf.PI*u)*width;
                        flameTints[j]=Color32.Lerp(new Color32(172,55,92,63),new Color32(255,196,165,163),u);
                    }
                    g.Stroke(flamePath,flameWidths,flameTints,6,.24f);
                }
                for(int k=0;k<6;k++){
                    float q=Unit((t-.05f*(k%3))/.87f);
                    var ray=Rad(k*2.4f);
                    var center=(ray*(1.05f*q)+Up*(.19f+.74f*q+.17f*Mathf.Sin(q*5+k)))*size;
                    var tilt=Quaternion.AngleAxis(k*57+q*185,ray)*(Up+ray*.45f);
                    LeafBlade(center,tilt.normalized,force*(.19f+.13f*Noise(k)),Mathf.Sin(q*5+k));
                    Beam(center-tilt*.09f*force,center+tilt*.10f*force,.075f*force,Right+Forward,new Color32(202,237,128,102));
                }
            }else if(element==4 && (form==2 || form==7 || form==9)){
                // Shafts open in sequence from the sky, with a distinct white centre at each foot.
                int shafts=form==9?5:3;
                for(int k=0;k<shafts;k++){
                    float q=(t-k*.045f)/.68f;
                    if(q<=0 || q>=1)continue;
                    float f=Window(q,.09f,.42f)*size;
                    var foot=Rad(k*2.4f+.36f)*(.22f+.63f*Noise(k))*size+Up*.09f;
                    var axis=(Up*2.6f-Right*.51f+Forward*.45f)*size;
                    for(int j=0;j<6;j++){
                        float u=j*.2f;
                        sweep[j]=foot+axis*(u*(1-.28f*q));
                        breadth[j]=f*(.03f+.23f*Mathf.Sin(Mathf.PI*u))*(1-.45f*u);
                    }
                    lightGeometry.LightBand(sweep,breadth,6,Right,new Color32(255,202,97,185));
                    Beam(foot,foot+axis*.78f,.057f*f,Right,new Color32(255,249,206,221));
                }
                int arms=form==7?3:5;
                for(int k=0;k<arms;k++){
                    var dir=Rad(k*Tau/arms+.23f);
                    var p=(dir*(.38f+.65f*t)+Up*(.20f+.39f*Mathf.Sin(t*Mathf.PI)+k%2*.18f))*size;
                    Beam(p-Up*.19f*force,p+Up*.32f*force,.073f*force,Right,new Color32(255,224,125,207));
                    Beam(p-Right*.15f*force,p+Right*.15f*force,.050f*force,Up,new Color32(255,245,198,195));
                }
            }
        }
    }
}
