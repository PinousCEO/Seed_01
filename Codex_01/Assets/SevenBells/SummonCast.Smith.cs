using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonCast
    {
        // The smith and the arm have separate atlases. Work in the smith’s pixels, y down.
        static readonly V steel=new(1120,816), bar=new(348,488);
        static readonly V hand=new(1247,779);
        const float smithScale=.225f, toolScale=.634f;
        // Hold the shaft at the base of the glove. The flat face on the
        // right of the upright tool turns down onto the billet.
        const float faceReach=539*toolScale, halfHead=189*toolScale;
        internal const float StrikeTime=1.04f, Downstroke=.208f, ContactHold=.077f;
        internal float Charge {get;private set;}
        V armRoot,elbow,hammerHand;
        float wrist,weight,hairLag;
        const float WorkPeriod=3.6f;
        internal V HammerCenter {get;private set;}
        internal float Sweep {get;private set;}
        internal V HammerAxis=>Rotate(V.right,-wrist);
        static V Studio(V p)=>bar+(p-steel)*smithScale;

        // Pull, settle into the backswing, accelerate through a single strike.
        static float Down(float seconds)
        {
            float u=Clamp01(1+seconds/Downstroke);
            return u*u*(1.22f-.22f*u);
        }
        static float Bounce(float seconds)
        {
            float x=Max(0,seconds-ContactHold);
            return 1-.128f*(1-Exp(-20*x)*(Cos(17*x)+.77f*Sin(17*x)));
        }

        void SmithPose(bool showcase)
        {
            float phase=clock-Max(0,t);
            float breath=phase*2*PI/WorkPeriod;
            float rest=.703f+.023f*Sin(breath)+.006f*Sin(2*breath);
            float cock=Lerp(rest,.056f,pull);
            float dt=t-StrikeTime;
            float lift=.91f*Step(0,.51f)+.09f*Step(.38f,StrikeTime-Downstroke);
            float load=dt<0?cock*(1-lift)+Down(dt):Lerp(Bounce(dt),.703f,Step(StrikeTime+.26f,StrikeTime+.84f));
            // The equipment tab is a separate, non-interactive workshop vignette.
            if(showcase)
            {
                dt=Repeat(phase+.64f,WorkPeriod)-2.52f;
                load=dt<0 ? Lerp(rest,.38f,SummonStageArt.Ease(dt,-.70f,-Downstroke))+.62f*Down(dt)
                    : Lerp(Bounce(dt),rest,SummonStageArt.Ease(dt,.20f,.72f));
            }
            HitTime=dt;
            Charge=Lerp(pull*.42f,1,Step(.10f,StrikeTime-Downstroke))*(1-Step(StrikeTime-.043f,StrikeTime+.02f));
            float impact=dt<0?0:Sin(dt*30)*Exp(-13*dt);
            float arc=Sin(load*PI);
            float lead=arc*SummonStageArt.Ease(dt,-Downstroke,-.103f)*(1-SummonStageArt.Ease(dt,0,.06f));
            weight=load+.21f*lead+.265f*impact;
            hairLag=Sin(clock*5)*1.6f+impact*25-25*lead+8*Sin(PI*lift);

            // Reach with the whole arm, leaving the fist out in front on the
            // power stroke. The elbow folds toward the belt on the way back.
            float high=1-SummonStageArt.Ease(load,0,.45f);
            armRoot=SmithBody(new V(239,510))+new V(-4,-19)*high;
            V stop=steel-new V(faceReach,halfHead);
            const float finish=19;
            V endElbow=stop-Rotate(V.right*284,finish);
            elbow=V.Lerp(new V(477,598),endElbow,load)+new V(-33*arc+45*lead,56*arc-51*lead);
            elbow+=new V(1,-81)*high;
            float fore=Lerp(-42,finish,load)-arc*4-4*lead-3*high;
            hammerHand=elbow+Rotate(V.right*Lerp(305,284,load),fore);
            wrist=90+fore-Lerp(56,finish,load)-6*lead-7*high;
            HammerCenter=Project(Studio(hammerHand+Rotate(V.down*faceReach,wrist)));
            Sweep=t>=0 && dt<0 ? SummonStageArt.Ease(dt,-.164f,-.043f) : 0;
            Source=Focus=Project(bar);
            Tip=Project(Studio(hammerHand+Rotate(new V(halfHead,-faceReach),wrist)));
            Secondary=PlatePoint(.752f,.409f);
        }

        // The legs take the load, the chin leads the stroke, the hair follows it.
        // Neither the tongs, far glove nor boots move in the working frame.
        V SmithBody(V p)
        {
            float shift=weight-.48f;
            float held=1-SummonStageArt.Ease(p.x,515,737)*SummonStageArt.Ease(p.y,529,725);
            float body=1-SummonStageArt.Ease(p.y,558,846);
            float legs=1-SummonStageArt.Ease(p.y,898,1140);
            V beltLine=new V(384,758);
            V v=beltLine+Rotate(p-beltLine,shift*14*body*held);
            v+=new V(51,36)*shift*(legs*held);
            v.y+=hairLag*(1-SummonStageArt.Ease(p.y,264,383))*(1-SummonStageArt.Ease(p.x,223,393));
            // Lower only the far sleeve and the tongs. The boot occupies the
            // same texture columns below the empty gap under the far glove.
            if(p.y<850 && p.x>552+.64f*Max(0,p.y-710))
                v.y+=64*SummonStageArt.Ease(p.x,558,687)*SummonStageArt.Ease(p.y,501,691);
            return v;
        }

        internal V AnvilPoint(V p)=>Project(bar+new V(-8,18)+(p-new V(1083,845))*.282f);
        static readonly int[] bodyY={0,80,160,200,255,308,364,428,484,535,584,638,680,719,744,772,795,819,845,851,875,919,994,1040,1104,1140,1254};
        static readonly int[] bodyX={0,97,174,227,294,353,395,453,512,558,574,600,627,647,663,689,725,772,1254};
        internal void SmithBodyMesh(VertexHelper vh)
        {
            int stride=bodyX.Length;
            foreach(int y in bodyY)
            foreach(int x in bodyX)
            {
                int n=vh.currentVertCount;
                vh.AddVert(Project(Studio(SmithBody(new V(x,y)))),Color.white,new V(x/1254f,1-y/1254f));
                if(x==0 || y==0 || (y==851 && x>=647))continue;
                vh.AddTriangle(n-stride-1,n-stride,n);
                vh.AddTriangle(n-stride-1,n,n-1);
            }
        }

        // Keep the caps and the seam round as the arm moves into depth.
        void Sleeve(bool upperArm,V from,V to)
        {
            V axis=(to-from).normalized, across=new V(axis.y,-axis.x);
            float len=(to-from).magnitude;
            float w=upperArm?.69f:.675f;
            if(!upperArm)across=-across;
            void Corner(float x,float y,float dist)
            {
                float lateral=(x-(upperArm?254:736))*w;
                Vertex(Studio(from+axis*dist+across*lateral),new V(x,y),Color.white);
            }
            void Band(float y0,float y1,float start,float end)
            {
                int n=mesh.currentVertCount;
                float a=upperArm?82:592,b=upperArm?430:890;
                Corner(a,y0,start);Corner(b,y0,start);Corner(a,y1,end);Corner(b,y1,end);
                mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n+1,n+3,n+2);
            }
            if(upperArm)
            {
                Band(240,422,-123,0);Band(422,626,0,len-101);Band(626,823,len-101,len+28);
            }
            else
            {
                Band(834,671,-108,0);Band(671,469,0,len-166);Band(469,236,len-166,len-9);
            }
        }

        void Smith()
        {
            Sleeve(true,armRoot,elbow);
            Sleeve(false,elbow,hammerHand);
            Draw(1022,82,1474,932,hand,Studio(hammerHand),wrist,toolScale*smithScale);
        }
    }
}
