using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Print = SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static readonly Color32 AlbumInk = new(60,38,25,255), AlbumTeal = new(19,93,87,255);
        Color32 TrayRail => tab==Page.Accessories?new Color32(37,29,43,255):tab==Page.Pets?new Color32(15,48,48,255):new Color32(21,45,55,255);
        static readonly Color32 TrayTab = new(43,74,85,255);
        Color32 Bay => tab==Page.Accessories? new Color32(54,40,56,255):tab==Page.Pets? new Color32(25,62,59,255):new Color32(29,56,65,255);

        static RectTransform AlbumLayer(Transform parent,string id,float left,float bottom,float right,float top)
        {
            var rt=UiKit.Rect(id,parent);
            UiKit.Place(rt,Vector2.zero,Vector2.one,new Vector2(left,bottom),new Vector2(-right,-top));
            return rt;
        }
        void AlbumDesk(Transform surface,float drawerHeight){
            UiKit.Fill(UiKit.Panel("Bay",surface,Bay,0).rectTransform);
            var seam=UiKit.Panel("Seam",surface,new Color32(113,158,157,65),0);
            Anchor(seam.rectTransform,Bottom,new Vector2(0,drawerHeight),new Vector2(646,2));
        }
        float Apron => tab==Page.Pets?198:tab==Page.Accessories?222:238;

        static Texture2D RoomTexture(string key) => GameContent.Load<Texture2D>(key);
        static float SceneHeight(RectTransform scene) => Mathf.Max(1,scene.rect.height);
        RectTransform SceneLayer(RectTransform root) => AlbumLayer(root,"Scene",0,Apron,0,0);

        void AlbumSpread(RectTransform display)
        {
            string key=tab switch {
                Page.Accessories=>"Watermill/Atelier/JewelerLight",
                Page.Pets=>"Watermill/Atelier/PetRetreat",
                _=>"Watermill/Atelier/Armory"
            };
            var mount=SceneLayer(display);
            var art=UiKit.Rect("GuildScene",mount).gameObject.AddComponent<RawImage>();
            art.raycastTarget=false;
            art.texture=RoomTexture(key);
            art.enabled=art.texture;
            art.uvRect=WatermillArt.Cover(art.texture,mount.rect.width/SceneHeight(mount),.5f,tab==Page.Gear?.235f:.5f);
            UiKit.Fill(art.rectTransform);
            if(tab!=Page.Gear){
                bool jewel=tab==Page.Accessories;
                var shade=GuildPostcardGraphic.Make("SoftShadow",mount,Print.RoomShade,
                    jewel?new Color32(25,12,32,181):new Color32(10,30,29,184));
                UiKit.Fill(shade.rectTransform);
                if(jewel)shade.rectTransform.localScale=new Vector3(-1,1,1);
            }
            Line(mount,0,0,mount.rect.width,new Color32(249,201,112,165));
        }

        void ShowPortrait(RectTransform root,string id,Sprite sprite,bool upgraded=false,bool empty=false)
        {
            float h=SceneHeight(root)-Apron;
            bool buddy=tab==Page.Pets,jewel=tab==Page.Accessories;
            float x=buddy?131:jewel?-164:0;
            float size=buddy?Mathf.Min(280,h*.62f):jewel?Mathf.Min(184,h*.50f):Mathf.Min(215,h*.57f);
            float y=Apron+(buddy?h*.526f:jewel?h*.485f:h*.28f+size*.58f);
            var spot=UiKit.Rect("Still",root);
            Anchor(spot,Bottom,new Vector2(x,y),Vector2.one*size);
            if(!jewel){
                var contact=GuildPostcardGraphic.Make("Ground",root,Print.Glow,new Color32(46,16,5,209));
                Anchor(contact.rectTransform,Bottom,new Vector2(x,Apron+h*(buddy?.221f:.328f)),new Vector2(213,42));
                var glow=GuildPostcardGraphic.Make("Rim",spot,Print.Glow,new Color32(255,214,126,buddy?(byte)106:(byte)80));
                UiKit.Fill(glow.rectTransform,-45);
            }
            else{
                var light=GuildPostcardGraphic.Make("Lamplight",spot,Print.LampGlow,new Color32(255,199,110,82));
                Anchor(light.rectTransform,Middle,new Vector2(0,4),new Vector2(353,340));
                var contact=GuildPostcardGraphic.Make("Shadow",root,Print.LampGlow,new Color32(94,48,20,92));
                Anchor(contact.rectTransform,Bottom,new Vector2(x,Apron+h*.12f),new Vector2(190,35));
            }
            var portrait=Exhibit(spot,id,sprite,0,0,size);
            var shade=portrait.gameObject.AddComponent<Shadow>();
            shade.effectColor=new Color32(37,22,24,108);shade.effectDistance=new Vector2(1,jewel?-4:-7);
            if(buddy){
                var outline=portrait.gameObject.AddComponent<Outline>();
                outline.effectDistance=new Vector2(1.3f,1.3f);outline.effectColor=new Color32(255,249,214,230);
            }
            if(empty)portrait.color=new Color(1,1,1,.58f);
            GuildMotion.Enter(portrait.rectTransform,Vector2.down*12,.85f,PageDelay,.24f);
            if(upgraded)GuildGlint.Scatter(portrait.rectTransform,.06f);
        }

        Text AlbumText(Transform parent,string id,string text,float x,float fraction,float y,float width,float height,int size,Color ink,int min=18)
        {
            var label=UiKit.Label(id,parent,font,size,ink,TextAnchor.MiddleCenter);
            label.text=text;
            Anchor(label.rectTransform,new Vector2(.5f,fraction),new Vector2(x,y),new Vector2(width,height));
            FitLine(label,width,height,min);
            return label;
        }

        Text Caption(Transform root,string key,string val,float x,float y,float w,int px,Color ink,bool heavy=false,bool left=false)
        {
            var label=AlbumText(root,key,val,x,0,y,w,px*1.55f,px,ink);
            if(heavy)label.font=UiKit.SemiBold;
            if(left)label.alignment=TextAnchor.MiddleLeft;
            var shade=label.gameObject.AddComponent<Shadow>();
            shade.effectDistance=new Vector2(0,-2);shade.effectColor=new Color32(21,9,16,202);
            return label;
        }
        void Line(Transform parent, float x,float y,float w,Color color){
            var panel=UiKit.Panel("Filigree",parent,color,0);panel.raycastTarget=false;
            Anchor(panel.rectTransform,Bottom,new Vector2(x,y),new Vector2(w,2));
        }
        void AlbumButton(RectTransform parent,string id,string caption,float x,Print emblem,UnityAction action,Page? page=null,float y=46)
        {
            var button=UiKit.Panel(id,parent,Color.clear,0);
            Anchor(button.rectTransform,Bottom,new Vector2(x,y),new Vector2(210,65));
            Click(button,action).targetGraphic=GuildTheme.Inlay(button.transform,Print.Choice);
            Graphic icon=page.HasValue?GuildNavigationEmblem.Make(button.transform,page.Value):
                GuildPostcardGraphic.Make("Emblem",button.transform,emblem);
            Anchor(icon.rectTransform,Middle,new Vector2(-66,0),Vector2.one*44);
            AlbumText(button.transform,"Label",caption,24,.5f,0,141,44,24,GuildPostcardGraphic.WalnutInk);
            if(enteringPage)GuildMotion.Enter(icon.rectTransform,Vector2.down*6,.85f,PageDelay,.24f,true);
        }

        static int StarterPower(GearItem item)
        {
            bool boost=item.tier>=EquipmentCodex.SupportTier && EquipmentCodex.Prototype(item.id)==18;
            return EquipmentCodex.SpellPower(item,false)+(boost?20:0);
        }
    }
}
