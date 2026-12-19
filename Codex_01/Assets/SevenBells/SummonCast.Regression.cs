#if UNITY_EDITOR || DEVELOPMENT_BUILD || GUILD_NAVIGATION_QA
using System;
using UnityEngine;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonCast
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Seven Bells/검증/대장간 팔 동작과 타격")]
#endif
        internal static void CheckHammerMotion()
        {
            // No player data, draw, audio, or live UI involved.
            var root=new GameObject("SmithPoseProbe",typeof(RectTransform));
            root.SetActive(false);
            try
            {
                var rig=root.AddComponent<SummonCast>();
                rig.rectTransform.sizeDelta=new V(720,1600);
                rig.Bind(0,null);
                rig.CheckCycles();
            }
            finally
            {
                if(Application.isPlaying)Destroy(root);
                else DestroyImmediate(root);
            }
        }

        void CheckCycles()
        {
            var view=new Rect(.244f,.015f,.512f,.94f);
            int samples=0,cycles=0;
            void Require(bool pass,string why)
            {
                if(!pass)throw new InvalidOperationException($"Smith {why} at {t:F4}s, phase {clock:F4}");
            }
            // Clear the visible silhouettes, not just the joint centres. The
            // contact is the right face of the steel head, not its star.
            float Gap(V p,V a,V b)
            {
                V d=b-a;
                return V.Distance(p,a+d*Mathf.Clamp01(V.Dot(p-a,d)/d.sqrMagnitude));
            }
            void Sample()
            {
                samples++;
                V a=elbow-armRoot,b=hammerHand-elbow;
                float flex=V.SignedAngle(a,b);
                Require(flex<0 && flex> -100,"elbow reversed");
                Require(a.magnitude>204 && a.magnitude<314 && b.magnitude>279 && b.magnitude<309,"arm reach");
                V face=hammerHand+Rotate(V.down*faceReach,wrist);
                float grip=V.SignedAngle(face-hammerHand,b);
                Require(grip>17 && grip<73,"haft folded through wrist");
                V eye=SmithBody(new V(541,402));
                Require(Gap(eye,armRoot,elbow)>118 && Gap(eye,elbow,hammerHand)>95,"sleeve over eye");
                Require(Gap(eye,hammerHand,face)>111 && V.Distance(eye,face)>165,"tool over eye");
                Require(Tip.y>=Focus.y-.02f,"crossed through workpiece");
                Require(V.Distance(SmithBody(new V(1120,752)),steel)<.02f,"sliding billet");
                Require(V.Distance(SmithBody(new V(190,1201)),new V(190,1201))<.02f &&
                        V.Distance(SmithBody(new V(694,1165)),new V(694,1165))<.02f,"sliding boots");
                if(HitTime>=0 && HitTime<ContactHold)
                    Require(V.Distance(Focus,Tip)<.02f && Mathf.Abs(wrist-90)<.01f,"false contact");
            }

            // Neither waiting nor holding a swipe may produce an extra blow.
            for(int i=0;i<=480;i++)
            {
                float phase=i/120f;
                Pose(view,phase,-1,V.up*98);
                Sample();
                Require(HitTime<0 && Tip.y>Focus.y+5,"contact during pull");
                Pose(view,phase,-1,V.zero);
                Sample();
                Require(HitTime<0 && Tip.y>Focus.y+5 && Charge==0,"idle strike");
                var handAtRest=hammerHand;
                Pose(view,phase+WorkPeriod,-1,V.zero);
                Require(V.Distance(handAtRest,hammerHand)<.15f,"idle discontinuity");
                Pose(view,phase,-1,V.zero,true);
                Sample();
                Require(Charge==0,"summon effect on inventory");
            }
            foreach(int fps in new[]{20,24,30,45,60,90,120})
            for(int i=0;i<16;i++)
            {
                float phase=i*WorkPeriod/16;
                V gesture=V.up*(i%4*42);
                Pose(view,phase,-1,gesture);
                V start=hammerHand;
                Pose(view,phase,0,gesture);
                Require(V.Distance(start,hammerHand)<.1f,"launch jump");
                bool touching=false;
                int contacts=0,held=0;
                float highest=0;
                for(int f=0;f<fps*2;f++)
                {
                    V last=hammerHand;
                    float angle=wrist;
                    Pose(view,phase,(f+i/16f)/fps,gesture);
                    Sample();
                    Require(V.Distance(last,hammerHand)*smithScale*fps<1000 && Mathf.Abs(angle-wrist)*fps<1450,"discontinuity");
                    if(t>0 && t<StrikeTime-Downstroke)
                        Require(wrist<=angle+.06f,"reversed during wind-up");
                    if(t>.60f && t<StrikeTime-Downstroke && Charge>.70f && (Tip.y-Focus.y)/scale>175)held++;
                    highest=Mathf.Max(highest,(Tip.y-Focus.y)/scale);
                    bool hit=V.Distance(Focus,Tip)<.02f;
                    if(hit && !touching)
                    {
                        Require(highest>180 && held>=fps*.14f,"no held wind-up");
                        Require(t>=StrikeTime-.001f && t<=StrikeTime+ContactHold,"mistimed impact");
                        highest=0;
                        contacts++;
                    }
                    touching=hit;
                }
                Require(contacts==1,"wrong strike count");
                cycles++;
            }
            Debug.Log($"PASS forge {samples} poses, idle, pull and {cycles} charged single strikes at 20-120 fps");
        }
    }
}
#endif
