using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonCast
    {
        static readonly V belt=new(496,645),bench=new(449,898),jewel=new(700,871);
        const float artisanScale=.655f;
        internal V TablePoint(V p)=>Project(new V(700,932)+(p-new V(466,599))*.438f);
        V setting;
        float tilt,roll;
        void JewelerPose()
        {
            float examine=Step(0,.34f)-Step(.36f,.73f);
            float recoil=Step(.4f,.8f)-Step(1.47f,2.24f);
            tilt=1.25f*Sin(clock*2.84f)*(1-Step(0,.31f))+2.2f*examine-6.5f*recoil+pull*.84f;
            Raise=Step(.50f,1.39f);
            var tweezers=BodyPoint(new V(873,531),belt,bench,tilt,artisanScale);
            var grasp=tweezers+new V(4,49-18*pull);
            var floatPoint=jewel+new V(56*Sin(Raise*PI)-133*Raise*Raise,-435*Raise);
            setting=V.Lerp(grasp,floatPoint,Step(.47f,.64f));
            roll=13*Sin(clock*5.5f)*Raise-24*Sin(Raise*PI);
            Source=Project(jewel);
            Focus=Project(setting);
            Secondary=Project(BodyPoint(new V(698,389),belt,bench,tilt,artisanScale));
            Tip=Project(tweezers);
        }
        void Jeweler()
        {
            Body(belt,bench,tilt,artisanScale);
            float size=.287f*(1+Raise*.85f)*(1-Step(1.39f,1.57f));
            Draw(1010,317,1366,797,new V(1186,579),setting,roll,size,Sin(PI*Raise*2)*46);
        }
    }
}
