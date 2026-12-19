using UnityEngine;

namespace SevenBells
{
    public sealed partial class GuardianRig : MonoBehaviour
    {
        // One bind pose and one skin per sculpt in this battlefield. Poses and
        // attack clocks belong to the individual actor, never the shared mesh.
        internal sealed class Binding
        {
            public Mesh mesh;
            public Limb[] parts;
            public Vector3[] pivots;
            public bool queen,air,swim,hover,slide;
            public float tempo;
        }
        Binding body;
        Transform chest;
        SkinnedMeshRenderer face;
        Transform[] joints;
        float age,gait,stride,hitAge=10,actionAge=10,fall,phase,footLift;
        bool special,large;

        internal static Binding Prepare(Mesh mesh,int species,Matrix4x4 studio,int props,RangeInt tail)
        {
            var parts=Parts(species,props);
            bool boss=species%5==3;
            bool regional=props!=Battlefield3D.VaultProps && WorkshopDungeon.For(props)==null;
            var bind=new Binding{mesh=mesh,parts=parts,pivots=new Vector3[1+parts.Length*2],
                tempo=1.8f+(species*17%11)*.092f,queen=regional && species==43,
                air=parts==avian || boss && (regional?(species==78 || species==38):props==WorkshopDungeon.Ferry),
                swim=parts==swimmer || regional && (species==48 || species==83),
                slide=parts==crawler, hover=parts==drifter || regional && species==98};
            Vector3[] v=mesh.vertices;
            var inv=studio.inverse;
            var bounds=new Bounds(inv.MultiplyPoint3x4(v[0]),Vector3.zero);
            for(int i=0;i<v.Length;i++){v[i]=inv.MultiplyPoint3x4(v[i]);bounds.Encapsulate(v[i]);}
            if(!boss){
                Vector3 min=bounds.min,range=bounds.size;
                studio*=Matrix4x4.TRS(new Vector3(bounds.center.x,min.y,bounds.center.z),Quaternion.identity,range);
                inv=Matrix4x4.TRS(new Vector3(bounds.center.x,min.y,bounds.center.z),Quaternion.identity,range).inverse;
                for(int i=0;i<v.Length;i++)v[i]=inv.MultiplyPoint3x4(v[i]);
            }
            Vector3 center=mesh.bounds.center;
            center.y=mesh.bounds.min.y+mesh.bounds.size.y*.40f;
            bind.pivots[0]=center;
            for(int i=0;i<parts.Length;i++){
                var part=parts[i];
                bind.pivots[i*2+1]=studio.MultiplyPoint3x4(part.pivot);
                bind.pivots[i*2+2]=studio.MultiplyPoint3x4(Vector3.Lerp(part.pivot,part.tip,.54f));
            }
            var poses=new Matrix4x4[bind.pivots.Length];
            for(int i=0;i<poses.Length;i++)poses[i]=Matrix4x4.Translate(-bind.pivots[i]);
            // A muzzle, eye, claw or jewel is one rigid island. Classify it by
            // its centre so a pupil can't shear as a paw or wing travels past it.
            var links=new int[v.Length];
            for(int i=0;i<links.Length;i++)links[i]=i;
            int Root(int n){while(links[n]!=n){links[n]=links[links[n]];n=links[n];}return n;}
            var tris=mesh.triangles;
            for(int k=0;k<tris.Length;k+=3){
                int a=Root(tris[k]);links[Root(tris[k+1])]=a;links[Root(tris[k+2])]=a;
            }
            var islands=new Bounds[v.Length];var counts=new int[v.Length];
            for(int i=0;i<v.Length;i++){
                int j=Root(i);
                if(counts[j]++==0)islands[j]=new Bounds(v[i],Vector3.zero);
                else islands[j].Encapsulate(v[i]);
            }
            var weights=new BoneWeight[v.Length];
            var rigid=new BoneWeight[v.Length];
            for(int i=0;i<v.Length;i++){
                int island=Root(i);
                bool small=islands[island].size.sqrMagnitude<.11f;
                if(small && rigid[island].weight0>0){weights[i]=rigid[island];continue;}
                Vector3 p=small?islands[island].center:v[i];
                int best=0;float max=0,along=0;
                for(int j=0;j<parts.Length;j++){
                    var limb=parts[j];
                    if(tail.length>0 && limb.type==Joint.Tail){
                        if(i>=tail.start && i<tail.end){best=1+j*2;along=0;max=1;break;}
                        continue;
                    }
                    var axis=limb.tip-limb.pivot;
                    float u=Vector3.Dot(p-limb.pivot,axis)/Mathf.Max(.0001f,axis.sqrMagnitude);
                    Vector3 d=p-(limb.pivot+axis*Mathf.Clamp01(u));
                    float weight=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,1.32f,d.magnitude/limb.radius)))*
                        Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.09f,.64f,u));
                    if(small && weight>.42f)weight=1;
                    if(limb.type==Joint.Head && p.z<limb.tip.z && p.y>limb.pivot.y-.06f && Mathf.Abs(p.x)<limb.radius)weight=1;
                    if(bind.queen){
                        if(p.y>.82f && Mathf.Abs(p.x)<.33f){weight=limb.type==Joint.Head?1:0;}
                        if(Mathf.Abs(p.x)>.36f && p.y>.42f){
                            weight=limb.type==Joint.Pincer && limb.side*p.x>0?1:0;
                            if(p.x>0 && p.y>.85f)u=1;
                        }
                    }
                    if(weight<=max)continue;
                    max=weight;best=j*2+1;
                    along=limb.type==Joint.Head || limb.type==Joint.Mantle?0:
                        Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.83f,u));
                }
                if(best==0)weights[i]=new BoneWeight{weight0=1};
                else{
                    float mid=max*(1-along),end=max*along,baseWeight=1-max;
                    int a=best,b=best+1,c=0;
                    // Unity retains the highest weights if skin quality is limited.
                    if(mid<end){(mid,end)=(end,mid);(a,b)=(b,a);}
                    if(end<baseWeight){(end,baseWeight)=(baseWeight,end);(b,c)=(c,b);}
                    if(mid<end){(mid,end)=(end,mid);(a,b)=(b,a);}
                    weights[i]=new BoneWeight{boneIndex0=a,weight0=mid,boneIndex1=b,weight1=end,boneIndex2=c,weight2=baseWeight};
                }
                if(small)rigid[island]=weights[i];
            }
            mesh.bindposes=poses;mesh.boneWeights=weights;
            return bind;
        }

        internal void Bind(SkinnedMeshRenderer renderer,Binding rig,bool featured)
        {
            body=rig;large=featured;
            if(rig.mesh.blendShapeCount!=0)face=renderer;
            phase=Mathf.Repeat(GetInstanceID()*.347f,Mathf.PI*2);
            joints=new Transform[rig.pivots.Length];
            for(int i=0;i<joints.Length;i++){
                int parent=i%2==1?0:i-1;
                var name=i==0?"Chest":rig.parts[(i-1)/2].type+(i%2==1?" base":" tip");
                var joint=joints[i]=new GameObject(name).transform;
                joint.SetParent(i==0?transform:joints[parent],false);
                joint.localPosition=rig.pivots[i]-(i==0?Vector3.zero:rig.pivots[parent]);
            }
            chest=joints[0];
            renderer.bones=joints;renderer.rootBone=transform;renderer.sharedMesh=rig.mesh;
            renderer.quality=SkinQuality.Bone4;
            var bounds=rig.mesh.bounds;bounds.Expand(bounds.size*.64f);renderer.localBounds=bounds;
        }
        internal void Step(float travel)
        {
            float u=Mathf.Clamp01(travel);
            stride=Mathf.Sin(u*Mathf.PI);
            gait=u*Mathf.PI*2;
            footLift=Mathf.Abs(Mathf.Sin(gait))*stride;
        }
        internal void Cast(bool technique){special=technique;actionAge=0;}
        internal void Hit(){hitAge=0;}
        internal void Fold(float progress){fall=progress;}
        internal void EndEntrance(){actionAge=10;}
        static float Ease(float start,float stop,float time)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,stop,time));

        void LateUpdate()
        {
            if(body==null || Time.deltaTime<=0)return;
            float dt=Time.deltaTime;
            age+=dt;actionAge+=dt;hitAge+=dt;
            float clock=age*body.tempo+phase;
            float breath=Mathf.Sin(clock),rock=Mathf.Sin(clock*.59f+.6f);
            if(face){
                float blink=Mathf.Repeat(age+phase,3.45f+phase*.17f);
                float shut=Ease(.03f,.087f,blink)*(1-Ease(.098f,.19f,blink));
                face.SetBlendShapeWeight(0,100*Mathf.Max(shut,.67f*Ease(0,.035f,hitAge)*(1-Ease(.04f,.11f,hitAge))));
            }
            float t=actionAge/(special?.36f:.245f);
            float brace=Ease(0,.61f,t)*(1-Ease(.61f,.95f,t));
            float snap=Ease(.54f,1,t)*(1-Ease(1.07f,2.65f,t));
            float follow=Ease(.80f,1.22f,t)*(1-Ease(1.28f,2.72f,t));
            float recoil=Ease(0,.057f,hitAge)*(1-Ease(.057f,.255f,hitAge));
            float collapse=Ease(.06f,.86f,fall);
            float strike=snap-.64f*brace;
            float beat=clock*3.76f;
            float rise=body.air?.085f+.043f*Mathf.Sin(beat-.85f):body.swim || body.hover?.044f+.036f*breath:
                body.slide?.009f*stride:.018f*footLift;
            float lean=(body.air?5:body.swim?3:1.4f)*rock+stride*2.3f*Mathf.Sin(gait);
            var move=new Vector3(.009f*rock+stride*.019f*Mathf.Sin(gait),
                rise+.006f*breath-.024f*brace-.086f*collapse,
                recoil*(large?.035f:.061f)+.04f*brace-.09f*snap);
            // Pitch forward about the chest, then settle back against planted feet.
            chest.localPosition=body.pivots[0]+move;
            chest.localRotation=Quaternion.Euler(1.3f*breath+6*brace-10*snap+6*recoil-17*collapse,
                (body.swim || body.slide?5:1.9f)*rock+stride*3*Mathf.Sin(gait)+(body.queen?13:5)*strike,lean);
            for(int i=0;i<body.parts.Length;i++)
            {
                var limb=body.parts[i];float side=limb.side;
                var root=joints[i*2+1];var tip=joints[i*2+2];
                float swing=Mathf.Sin(gait)*stride*side*(limb.tip.z<0?1:-1);
                float wave=Mathf.Sin(clock*.94f+i*.61f);
                Vector3 turn,flex=Vector3.zero;
                switch(limb.type){
                    case Joint.Head:
                        turn=new Vector3(-1.6f*breath+3*footLift+9*brace-6*follow+5*recoil-12*collapse,4*rock-4*strike,-.6f*lean);break;
                    case Joint.Wing:
                        float flap=body.air?Mathf.Sin(beat)*20:wave*7;
                        float lag=body.air?Mathf.Sin(beat-.88f)*14:Mathf.Sin(clock-.6f)*5;
                        turn=new Vector3(-6*strike,side*(6*stride-9*snap),side*(flap+11*brace-15*snap-26*collapse));
                        flex.z=side*(lag-8*follow);break;
                    case Joint.Foot:
                        float lift=Mathf.Max(0,swing);
                        Vector3 sole=body.pivots[2*i+2];
                        var local=Quaternion.Inverse(chest.localRotation)*(sole-chest.localPosition)+body.pivots[0];
                        float plant=1-Mathf.Max(collapse,lift);
                        var offset=Vector3.ClampMagnitude(local-sole,.042f)*plant;
                        root.localPosition=body.pivots[2*i+1]-body.pivots[0]+offset+Vector3.up*(lift*.049f);
                        turn=new Vector3(21*swing+7*brace-9*follow+14*collapse,side*4*stride,side*3*brace);
                        flex.x=-18*lift-6*brace;break;
                    case Joint.Pincer:
                        if(body.queen && side>0){
                            turn=new Vector3(14*brace-45*snap,4*brace+21*snap,11*brace-38*snap);
                            flex=new Vector3(11*brace-22*follow,9*follow,6*brace-9*follow);
                        }else{
                            turn=new Vector3(3*wave+7*swing-14*brace+21*snap,side*(14*brace-11*snap),side*(4*wave+7*strike));
                            flex.y=-side*16*follow;
                        }
                        break;
                    case Joint.Tail:
                        turn=new Vector3(3*wave+8*brace-9*follow,10*wave+12*swing,6*recoil);
                        flex.y=14*Mathf.Sin(clock-1.2f)+16*follow;break;
                    case Joint.Tendril:
                        turn=new Vector3(6*wave-13*strike,side*(8*wave+12*swing),side*(4*wave+11*brace));
                        flex.x=9*Mathf.Sin(clock+i*.61f-1)-13*follow;break;
                    default:
                        turn=new Vector3(2*breath+6*brace-7*follow-9*collapse,3*wave,side*3*swing);break;
                }
                root.localRotation=Quaternion.Euler(turn);tip.localRotation=Quaternion.Euler(flex);
            }
        }
    }
}
