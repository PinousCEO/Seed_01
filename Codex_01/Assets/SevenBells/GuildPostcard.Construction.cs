using UnityEngine;
using static SevenBells.GuildPostcardGraphic;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        void ConstructionGoods()
        {
            float k=Mathf.Min(bounds.width,bounds.height)/48;
            Vector2 V(float x,float y)=>bounds.center+k*new Vector2(x-24,y-24);
            Color32 C(int hex)=>new((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            void Face(Vector2 a,Vector2 b,Vector2 c,Vector2 d,int low,int high)=>Quad(a,b,c,d,C(low),C(high));
            void Log(int x,int y)
            {
                var cut=V(x,y);var end=V(x+17,y+9);
                Line(cut,end,18*k,C(0x582F2B));
                Disc(end,k*8,k*9,C(0xB95D35),C(0x582F2B),12);
                Line(cut,end,14*k,C(0xA45132));
                Line(V(x,y+4),V(x+17,y+13),4*k,C(0xE69246));
                Disc(cut,8.8f*k,9.6f*k,C(0x783728),C(0x522629),12);
                Disc(cut,6.9f*k,7.5f*k,C(0xFEBD61),C(0xFFE4A0),12);
                Disc(cut,4.6f*k,5.3f*k,C(0xFFDA82),C(0xBE6633),12);
                Disc(cut,1.7f*k,2*k,C(0xD88746),C(0xA6532F),8);
            }
            void Stone(float x,float y)
            {
                var a=V(x,y);var b=V(x+1,y+10);var c=V(x+10,y+16);var d=V(x+21,y+13);
                var e=V(x+22,y+4);var f=V(x+13,y-2);var centre=V(x+12,y+8);
                Face(a,b,centre,f,0x7285A4,0xC6D5E3);
                Face(b,c,d,centre,0xCEDDE9,0xFFF9E9);
                Face(f,centre,d,e,0x455677,0x849BB9);
                var edge=C(0x353B58);
                Line(a,b,k*2,edge);Line(b,c,k*2,edge);Line(c,d,k*2,edge);
                Line(d,e,k*2,edge);Line(e,f,k*2,edge);Line(f,a,k*2,edge);
                Line(b,centre,k*2,C(0xFFFBEF));
            }

            if(pattern==Print.Timber){Log(10,17);Log(24,10);Log(17,27);}
            else if(pattern==Print.Masonry){Stone(13,25);Stone(2,12);Stone(23,9);}
            else {
                void Foil(float inset,int low,int high)=>Bevel(new Rect(V(2+inset,8+inset),new Vector2(44-2*inset,32-2*inset)*k),4*k,C(low),C(high));
                Foil(0,0x46304B,0x543853);Foil(2,0xD27736,0xFFED9A);Foil(5,0x126888,0x46C8CE);
                for(int i=12;i<=23;i+=11){
                    Line(V(i,15),V(i+9,24),5*k,C(0xFFDD73));
                    Line(V(i+9,24),V(i,33),5*k,C(0xFFFFD6));
                }
            }
        }
    }

    internal sealed partial class GuildPostcard
    {
        internal enum Supply { Gold, Wood, Stone, Star, Speed }
        internal static RectTransform Goods(Transform parent,Supply kind,float x,float y,float size)
        {
            if(kind==Supply.Gold || kind==Supply.Star)
                return Badge(parent,WatermillArt.Get(kind==Supply.Gold?"GuildUI/CoinStack":"GuildUI/Crystal"),x,y,size,0,kind.ToString()).rectTransform;
            var mark=Make(kind.ToString(),parent,kind==Supply.Wood?Print.Timber:kind==Supply.Stone?Print.Masonry:Print.SpeedTicket);
            Pin(mark.rectTransform,x,y,size,size);
            if(kind==Supply.Speed)mark.rectTransform.localRotation=Quaternion.Euler(0,0,11);
            return mark.rectTransform;
        }
        internal void Materials(TownSupplies paid,float delay=.52f)
        {
            if(!paid.Any)return;
            var row=Row("ConstructionReward",68);
            int count=(paid.Wood>0?1:0)+(paid.Stone>0?1:0)+(paid.Crystal>0?1:0)+(paid.Boost>0?1:0);
            int index=0;
            float step=Mathf.Min(156,552f/count);
            var flight=PickupFlight.Make(row);
            void Add(Supply kind,int gain)
            {
                if(gain<=0)return;
                float x=step*(index-(count-1)*.5f);
                bool ticket=kind==Supply.Speed && count==1;
                var icon=Goods(row,kind,0,0,46);
                Pin(icon,x-(ticket?105:34),0,46,46,.5f);
                string time=ticket?"   "+GuildIcons.Clock+" "+TownBook.Timer(TownBook.BoostMinutes*60):"";
                var text=Line(row,kind+"Total","+"+gain+time,x+25,0,ticket?196:79,53,25,Jade,TextAnchor.MiddleCenter,.5f);
                flight.Send(0,null,new Vector2(0,75),icon,delay+index*.07f,new Vector2(x*.6f-32,22),
                    ()=>GuildMotion.Pulse(text.rectTransform,.14f),kind);
                index++;
            }
            Add(Supply.Wood,paid.Wood);Add(Supply.Stone,paid.Stone);
            Add(Supply.Star,paid.Crystal);Add(Supply.Speed,paid.Boost);
            flight.transform.SetAsLastSibling();
        }
    }
}
