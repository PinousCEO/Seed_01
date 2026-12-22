using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Printer's marks, paper and foil are drawn at the card's final size.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed partial class GuildPostcardGraphic : MaskableGraphic
    {
        internal enum Print { Paper, Ledger, Stamp, Display, Perforation, Coupon, Primary, Secondary, Header, FooterFade, Dock, Selection, Tactic, Bubble, Jewel, Orbit, Setting, Guide, Arc, Spark, Waterline, Departure, Waypoint, Hall, Cup, SealCheck, Glow, RouteFlag, Cog, Selected, Slate, Upgrade, Sound, Timber, Masonry, SpeedTicket, Keep, Reroll, Banish, CountSeal, PurseRule, PartyFlag, RouteCard, GuildTag, PlazaMenu, SettingsBezel,
            SettingsPaper, SettingsRule, MotionBadge, BrassKnob, SwitchOn, SwitchOff, Choice, ChoiceActive, StarryStamp, Dismiss, FurnaceDoors, RestSign, TradeArrow, SoldStamp, Shortage,
            MergeStage, MergeRibbon, Socket, SocketSelected, WeaponWheel, AccessoryWheel, SpellHalo, Backpack, TrayCell, RoomShade, LampGlow, PriceWell }
        Print pattern;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal bool IsDismiss => pattern==Print.Dismiss;
#endif
        internal Color32 ink;
        VertexHelper mesh;
        Rect bounds;
        static readonly Color32 Paper = new(255, 248, 229, 255);
        static readonly Color32 Edge = new(175, 151, 114, 255);
        static readonly Color32 Brass = new(217, 181, 121, 255);
        static readonly Color32 PostalBlue = new(71, 112, 122, 255);
        static readonly Color32 PostalRed = new(168, 92, 93, 255);

        internal static GuildPostcardGraphic Make(string id, Transform parent, Print print, Color32 ink = default)
        {
            var graphic = UiKit.Rect(id, parent).gameObject.AddComponent<GuildPostcardGraphic>();
            graphic.pattern = print;
            graphic.ink = ink;
            graphic.raycastTarget = false;
            return graphic;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            bounds = rectTransform.rect;
            if (bounds.width < 2 || bounds.height < 2) return;
            mesh = vh;
            switch (pattern)
            {
                case Print.Socket: case Print.SocketSelected: SocketFace(pattern==Print.SocketSelected);break;
                case Print.WeaponWheel: case Print.AccessoryWheel: WorkshopWheel(pattern==Print.WeaponWheel?5:3);break;
                case Print.SpellHalo: SpellHalo();break;
                case Print.TrayCell: TrayCell();break;
                case Print.RoomShade: RoomShade();break;
                case Print.LampGlow: LampGlow();break;
                case Print.PriceWell: PriceWell();break;
                case Print.MergeStage: MergeStage();break;
                case Print.MergeRibbon: MergeRibbon();break;
                case Print.FurnaceDoors: FurnaceDoors();break;
                case Print.RestSign: RestSign();break;
                case Print.TradeArrow: TradeArrow();break;
                case Print.SoldStamp: SoldStamp();break;
                case Print.Shortage: Shortage();break;
                case Print.Keep: case Print.Reroll: case Print.Banish: case Print.CountSeal: DraftMark();break;
                case Print.Timber: case Print.Masonry: case Print.SpeedTicket: ConstructionGoods();break;
                case Print.Tactic: Tactics();break;
                case Print.Bubble: Bubble();break;
                case Print.Jewel: Diamond();break;
                case Print.Orbit: Orbit();break;
                case Print.Setting: Setting();break;
                case Print.Guide: Handbook();break;
                case Print.Arc: Arc();break;
                case Print.Spark: Spark();break;
                case Print.Waterline: Waterline();break;
                case Print.Departure: Departure();break;
                case Print.Primary: BrassFace();break;
                case Print.Dismiss: RedFace();break;
                case Print.Selected: Enamel(true);break;
                case Print.Slate: Enamel(false);break;
                case Print.Waypoint: Waypoint();break;
                case Print.Hall: GuildHall();break;
                case Print.Cup: ChallengeCup();break;
                case Print.RouteFlag: RouteFlag();break;
                case Print.Cog: Cog();break;
                case Print.Backpack: Backpack();break;
                case Print.Sound: Speaker();break;
                case Print.Upgrade: UpgradeChevron();break;
                case Print.SealCheck: SealCheck();break;
                case Print.Glow: Disc(bounds.center,bounds.width*.5f,bounds.height*.5f,ink,new Color32(ink.r,ink.g,ink.b,0));break;
                case Print.Paper: Stock(); break;
                case Print.Ledger: Ledger(); break;
                case Print.Stamp: case Print.StarryStamp: Postage(); break;
                case Print.Display: Display(); break;
                case Print.Coupon: Coupon(); break;
                case Print.Header: Header(); break;
                case Print.PlazaMenu: PlazaMenu();break;
                case Print.SettingsPaper: SettingsPaper();break;
                case Print.SettingsRule: SettingsRule();break;
                case Print.MotionBadge: MotionBadge();break;
                case Print.BrassKnob: BrassKnob();break;
                case Print.SwitchOn: case Print.SwitchOff: SwitchTrack(pattern==Print.SwitchOn);break;
                case Print.Choice: case Print.ChoiceActive: Choice(pattern==Print.ChoiceActive);break;
                case Print.SettingsBezel: SettingsBezel();break;
                case Print.PurseRule: Rule(bounds.center,17);break;
                case Print.PartyFlag: PartyFlag();break;
                case Print.RouteCard: Vellum(23);break;
                case Print.GuildTag: GuildTag();break;
                case Print.FooterFade: FooterFade(); break;
                case Print.Dock: Dock(); break;
                case Print.Selection: Selection(); break;
                case Print.Perforation:
                    for (float x = bounds.xMin; x < bounds.xMax; x += 12)
                        Box(x, bounds.center.y-1, Mathf.Min(6, bounds.xMax-x), 2, new Color32(176,152,120,160));
                    break;
                case Print.Secondary: PaperButton();break;
            }
            mesh = null;
        }

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color low, Color high)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, low, Vector2.zero); mesh.AddVert(b, high, Vector2.zero);
            mesh.AddVert(c, high, Vector2.zero); mesh.AddVert(d, low, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }

        void Box(float x, float y, float w, float h, Color tint) =>
            Quad(new(x,y), new(x,y+h), new(x+w,y+h), new(x+w,y), tint, tint);

        void Line(Vector2 a, Vector2 b, float width, Color tint)
        {
            var dir = (b - a).normalized;
            var n = new Vector2(-dir.y, dir.x) * (.5f * width);
            Quad(a-n, a+n, b+n, b-n, tint, tint);
        }

        // Eight-sided paper cuts give the edge and the press controls the same profile.
        void Bevel(Rect r, float cut, Color bottom, Color top)
        {
            float x = r.xMin, y = r.yMin, w = r.width, h = r.height;
            cut = Mathf.Min(cut, Mathf.Min(w,h)*.4f);
            var lo = Color.Lerp(bottom, top, cut / h);
            var hi = Color.Lerp(top, bottom, cut / h);
            Quad(new(x+cut,y), new(x,y+cut), new(x+w,y+cut), new(x+w-cut,y), bottom, lo);
            Quad(new(x,y+cut), new(x,y+h-cut), new(x+w,y+h-cut), new(x+w,y+cut), lo, hi);
            Quad(new(x,y+h-cut), new(x+cut,y+h), new(x+w-cut,y+h), new(x+w,y+h-cut), hi, top);
        }

        Rect Inset(float amount) => Rect.MinMaxRect(bounds.xMin+amount, bounds.yMin+amount, bounds.xMax-amount, bounds.yMax-amount);

        void Stock()
        {
            Bevel(bounds, 14, new Color32(118, 104, 90, 255), new Color32(221, 207, 174, 255));
            var page = Inset(2);
            page.yMin += 3;
            Bevel(page, 12, new Color32(241, 227, 202, 255), Paper);
            float left = page.xMin+14, right = page.xMax-14, y = page.yMax-7;
            Box(left,y,right-left,3,new Color32(228,211,181,255));
            for (int i = 0; left + 16 < right; i++, left += 23)
            {
                var tint = i%2 == 0 ? PostalBlue : PostalRed;
                Quad(new(left,y), new(left+3,y+3), new(left+16,y+3), new(left+13,y), tint, tint);
            }
        }

        void Ledger()
        {
            Bevel(bounds, 13, new Color32(102,82,64,255), new Color32(215,185,135,255));
            var leather=Inset(2);
            leather.yMin+=2;
            Bevel(leather,11,new Color32(41,53,62,255),new Color32(44,66,72,255));
            var thread=new Color32(133,151,148,100);
            float left=leather.xMin+9, right=leather.xMax-9;
            for(float y=leather.yMin+16;y+7<leather.yMax-12;y+=15)
            {
                Box(left,y,1,6,thread);
                Box(right-1,y,1,6,thread);
            }
        }

        void Disc(Vector2 at, float rx, float ry, Color centre, Color edge, int count = 40)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(at, centre, Vector2.zero);
            for (int i=0; i<count; i++)
            {
                float a=i*Mathf.PI*2/count;
                mesh.AddVert(at+new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry), edge, Vector2.zero);
            }
            for (int i=0;i<count;i++) mesh.AddTriangle(start,start+1+(i+1)%count,start+1+i);
        }

        void Ring(Vector2 c, float r, float weight, Color tint, int count = 32)
        {
            for (int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count, b=(i+1)*Mathf.PI*2/count;
                var v=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                var w=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                Quad(c+v*(r-weight),c+v*r,c+w*r,c+w*(r-weight),tint,tint);
            }
        }

        void Postage()
        {
            // The wheel and water are the guild mark pressed into its gold coins.
            var paper = new Color32(255, 240, 205, 255);
            var r = Inset(3);
            Box(r.x,r.y,r.width,r.height,paper);
            for(float x=r.xMin+2;x<=r.xMax-4;x+=8)
            {
                Box(x,r.yMin-3,4,3,paper); Box(x,r.yMax,4,3,paper);
            }
            for(float y=r.yMin+2;y<=r.yMax-4;y+=8)
            {
                Box(r.xMin-3,y,3,4,paper); Box(r.xMax,y,3,4,paper);
            }
            var plate = Inset(7);
            Bevel(plate, 3, ink, ink);
            var rim = Inset(10);
            Bevel(rim, 2, paper, paper);
            var field = Inset(11.5f);
            Bevel(field, 1, ink, ink);
            if(pattern==Print.StarryStamp){
                void Star(float x,float y,float scale,Color tip)
                {
                    var center=bounds.center+new Vector2(x*field.width,y*field.height);
                    float r=field.width*scale;
                    for(int i=0;i<4;i++){
                        var a=Quaternion.Euler(0,0,i*90);
                        Quad(center,center+(Vector2)(a*Vector3.up)*r,center+(Vector2)(a*new Vector3(.21f,.21f,0))*r,
                            center+(Vector2)(a*Vector3.right)*r,tip,paper);
                    }
                }
                Star(-.05f,.01f,.39f,new Color32(252,172,48,255));
                Star(.28f,.3f,.12f,paper);
                Star(-.28f,-.27f,.1f,paper);
                return;
            }
            MillMark(bounds.center+Vector2.up*4, field.width*.34f, field.width*.87f, paper);
        }

        void MillMark(Vector2 hub, float radius, float waveWidth, Color tint)
        {
            Ring(hub,radius,1.7f,tint);
            for (int i=0;i<8;i++)
            {
                float a=i*Mathf.PI*.25f;
                Line(hub,hub+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,1.4f,tint);
            }
            Disc(hub,3,3,tint,tint,12);
            for (int row=0;row<2;row++)
            for (int i=0;i<18;i++)
            {
                Vector2 Wave(int n) => new(hub.x+(n/18f-.5f)*waveWidth,
                    hub.y-radius-3-row*3.4f+Mathf.Sin(n*Mathf.PI/4.5f)*1.4f);
                Line(Wave(i),Wave(i+1),1.4f,tint);
            }
        }

        void Display()
        {
            var c=bounds.center;
            float rx=bounds.width*.45f, ry=bounds.height*.45f;
            Color haze=ink; haze.a=.32f;
            Color clear=ink; clear.a=0;
            for(int i=0;i<18;i++){
                float angle=(i+.3f)*Mathf.PI/9;
                Vector2 Ray(float a,float f)=>c+new Vector2(rx*Mathf.Cos(a),ry*Mathf.Sin(a))*f;
                float length=i%2==0?1.06f:.82f;
                Quad(Ray(angle-.06f,.18f),Ray(angle-.11f,length),Ray(angle+.11f,length),Ray(angle+.06f,.18f),haze,clear);
            }
            Disc(c,rx,ry,haze,clear);
            Color shadow=new Color32(105,78,55,65);
            Disc(c+Vector2.down*(ry*.69f),rx*.61f,ry*.15f,shadow,new Color(0,0,0,0));
            void Glint(float x,float y,float size)
            {
                var at=c+new Vector2(x*rx,y*ry);
                Quad(at+Vector2.down*size,at+Vector2.left*size*.47f,at+Vector2.up*size,at+Vector2.right*size*.47f,ink,ink);
            }
            Glint(-.76f,.23f,9); Glint(.76f,.49f,7); Glint(-.55f,.76f,4); Glint(.71f,-.32f,5);
        }

        void PaperButton()
        {
            float r=Mathf.Min(18,Mathf.Min(bounds.width,bounds.height)*.245f);
            var outline=new Color32(152,114,74,255);
            RoundedPanel(bounds,r,outline,outline,outline);
            RoundedPanel(Inset(1.7f),r-1.7f,Edge,Paper,Paper);
            var fill=Inset(3);
            fill.yMin+=Mathf.Min(3,bounds.height*.05f);
            RoundedPanel(fill,r-3,new Color32(232,211,176,255),new Color32(255,248,228,255),new Color32(250,238,211,255));
        }

        void Coupon()
        {
            var r = bounds;
            r.yMin += 10;
            r.yMax -= 10;
            var border = new Color32(118,150,135,255);
            Bevel(r,8,border,border);
            var inner = Rect.MinMaxRect(r.xMin+1.5f,r.yMin+1.5f,r.xMax-1.5f,r.yMax-1.5f);
            Bevel(inner,7,new Color32(213,228,211,255),new Color32(232,242,224,255));
            for(float y=r.yMin+4;y<r.yMax-3;y+=8)
                Box(r.xMin+56,y,1.5f,Mathf.Min(4,r.yMax-y),border);
            // Two impressions on the stub denote the second payout.
            var c=new Vector2(r.xMin+29,r.center.y);
            var ink=new Color32(79,122,109,255);
            Ring(c+new Vector2(-3,3),8,1.8f,ink,20);
            var front=c+new Vector2(3,-3);
            Disc(front,8,8,new Color32(220,234,215,255),new Color32(220,234,215,255),20);
            Ring(front,8,1.8f,ink,20);
            Line(front-Vector2.right*3.2f,front+Vector2.right*3.2f,1.5f,ink);
            Line(front-Vector2.up*3.2f,front+Vector2.up*3.2f,1.5f,ink);
        }
    }
}
