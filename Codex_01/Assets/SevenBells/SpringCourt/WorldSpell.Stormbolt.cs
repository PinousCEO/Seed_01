using UnityEngine;

namespace SevenBells
{
    internal sealed partial class WorldSpell
    {
        bool Stormbolt => element == 2 && form == 6 && primary;
        static readonly Color32 StormInk = new(52, 46, 96, 65);
        static readonly Color32 StormViolet = new(139, 110, 211, 178);
        static readonly Color32 StormWhite = new(243, 234, 255, 243);
        static readonly Color32 StormHalo = new(161, 130, 219, 131);

        // The leader and the short return flash follow the same broken path down to the target.
        static readonly Vector3[] ChannelKnots = {
            new(-.42f,2.36f,.86f), new(-.24f,1.98f,.69f), new(-.32f,1.81f,.59f),
            new(-.05f,1.48f,.43f), new(-.19f,1.38f,.36f), new(.04f,.89f,.16f),
            new(-.07f,.74f,.10f), new(.03f,.53f,-.03f), Vector3.zero
        };
        static readonly Vector3[] ForkKnots = {
            ChannelKnots[3], new(.23f,1.36f,.38f), new(.18f,1.20f,.33f), new(.41f,.96f,.24f)
        };

        void BoltStroke(Vector3[] knots, float front, float width, bool lit)
        {
            if(front<=0 || width<.002f)return;
            int last=knots.Length-1;
            float reach=Unit(front)*last;
            int count=Mathf.CeilToInt(reach)+1;
            for(int i=0;i<count;i++){
                float q=Mathf.Min(i,reach);
                int index=Mathf.Min((int)q,last-1);
                var knot=Vector3.Lerp(knots[index],knots[index+1],q-index);
                sweep[i]=new Vector3(knot.x*1.18f,knot.y*1.41f,knot.z)*size;
                float taper=Mathf.Lerp(1.10f,.43f,q/last);
                breadth[i]=width*size*taper*(i%2==0?1:.59f);
            }
            breadth[count-1]*=.15f;
            g.PaintedBand(sweep,breadth,count,Right,StormInk,StormViolet,lit?StormWhite:StormViolet);
            for(int i=0;i<count;i++)breadth[i]*=2.75f;
            lightGeometry.LightBand(sweep,breadth,count,Right,StormHalo);
        }

        void DrawStormbolt()
        {
            float elapsed=age-travel;
            float leadIn=Mathf.Min(.12f,travel);
            lightGeometry.Clear();
            float leader=Smooth(1+elapsed/leadIn);
            float flash=elapsed<0?0:1-Smooth((elapsed-.043f)/.087f);
            float echo=elapsed<.15f?0:1-Smooth((elapsed-.15f)/.072f);
            float energy=Mathf.Max(flash,.42f*echo);
            float width=elapsed<0?.030f*leader:energy*.104f;
            BoltStroke(ChannelKnots,leader,width,elapsed>=0);
            BoltStroke(ForkKnots,Unit((leader-.40f)*1.9f),width*.38f,elapsed>=0);
            Illuminate(Up*.18f*size,energy*.79f);
            g.Upload(mesh);
            UploadWake();
        }

        void StormSparks(float before,float now)
        {
            // Charge along the path, then eject sparks sideways from the hit.
            for(int i=0;i<3;i++){
                float beat=travel-Mathf.Min(.12f,travel)*(.85f-i*.25f);
                if(before>=beat || now<beat)continue;
                var d=Rad(i*2.4f);
                var knot=ChannelKnots[i*2];
                var p=(new Vector3(knot.x*1.18f,knot.y*1.41f,knot.z)+d*.10f)*size;
                Speck(SpellParticleArt.Layer.Glint,p,(-d+Up*.24f)*size,.09f,.14f,StormViolet);
            }
            if(before>=travel || now<travel)return;
            for(int i=0;i<6;i++){
                var d=Rad(i*2.40f+.32f);
                var v=d*(1.5f+NextGrain()*2.4f)+Up*(.4f+NextGrain()*.9f);
                Speck(SpellParticleArt.Layer.Glint,(d*.10f+Up*.12f)*size,v*size,
                    .075f+.05f*NextGrain(),.16f+.16f*NextGrain(),i%3==0?StormWhite:StormViolet);
            }
        }
    }
}
