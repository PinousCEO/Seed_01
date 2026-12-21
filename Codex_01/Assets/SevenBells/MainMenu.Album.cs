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
        void IndexTab(RectTransform parent,int index,string id,Sprite sprite,UnityAction choose,bool empty=false,bool selected=false){
            bool jewel=tab==Page.Accessories;
            float x=jewel?(index-2)*126:(index<2?-287:287);
            float y=jewel?168:Apron+(SceneHeight(parent)-Apron)*.415f+(index%2==0?52:-52);
            var button=UiKit.Panel(id,parent,new Color32(18,36,41,198),13);
            Anchor(button.rectTransform,Bottom,new Vector2(x,y),Vector2.one*(jewel?76:84));
            var tile=UiKit.Panel("Inset",button.transform,selected?new Color32(255,206,94,255):empty?new Color32(206,173,158,154):new Color32(252,224,153,245),11);
            UiKit.Fill(tile.rectTransform,2);tile.raycastTarget=false;
            var bed=UiKit.Panel("Setting",tile.transform,empty?new Color32(49,31,48,255):new Color32(255,242,209,255),10);
            UiKit.Fill(bed.rectTransform,selected?3:2);bed.raycastTarget=false;
            var img=Exhibit(button.transform,"Thumbnail",sprite,0,0,jewel?62:73);
            if(empty){
                img.color=new Color(1,1,1,.55f);
                var add=UiKit.Panel("EmptyBadge",button.transform,AlbumTeal,14);
                Anchor(add.rectTransform,Middle,new Vector2(27,-24),new Vector2(27,27));
                add.raycastTarget=false;
                AlbumText(add.transform,"Vacant","+",0,.5f,1,25,28,22,Cream);
            }
            if(jewel)AlbumText(parent,"Socket",EquipmentCodex.SlotNames[index+EquipmentCodex.WeaponSlots],x,0,111,120,32,21,selected?GuildTheme.Amber:Cream);
            Click(button,choose).targetGraphic=tile;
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

        void GearEntry(bool upgraded)
        {
            bool jewelry=tab==Page.Accessories;
            int first=jewelry?EquipmentCodex.WeaponSlots:0;
            var g=focus;
            int slot=g!=null?EquipmentCodex.Slot(g.id):selectedSocket>=first?selectedSocket:Mathf.Max(first,CurrentFilter);
            int count=jewelry?EquipmentCodex.AccessorySlots:EquipmentCodex.WeaponSlots;
            int index=0;
            for(int i=0;i<count;i++){
                int other=first+i;
                if(!jewelry && other==slot)continue;
                var worn=profile.InSlot(other);
                IndexTab(gearDetail,index++,"Page"+SocketKeys[other],worn==null?SlotMark(other):EquipmentIcon(worn.id),
                    ()=>SelectSocket(other),worn==null,other==slot);
            }
            AlbumButton(gearDetail,"EquippedSlots","착용 슬롯",g==null?0:-224,Print.Setting,ShowEquippedSlots,tab);
            if(g==null){
                ShowPortrait(gearDetail,"EmptySlotMark",SlotMark(slot),empty:true);
                string hint=jewelry && !profile.Gear.Any(item=>EquipmentCodex.IsAccessory(item.id))?
                    "1~5장을 클리어하면 장신구를 얻습니다":"보관함에서 장착할 장비를 선택하세요";
                if(jewelry){
                    var scene=SceneLayer(gearDetail);
                    float y=SceneHeight(scene)*.5f;
                    Caption(scene,"ItemName",EquipmentCodex.SlotNames[slot],154,y+64,320,32,Cream,true,true);
                    Caption(scene,"EmptySetting","빈 슬롯",154,y+13,320,26,GuildTheme.Amber,true,true);
                    Caption(scene,"EmptyHint",hint,154,y-42,320,22,Cream,false,true);
                }else{
                    AlbumText(gearDetail,"ItemName",EquipmentCodex.SlotNames[slot],-68,0,184,246,54,32,Cream);
                    AlbumText(gearDetail,"EmptySetting","빈 슬롯",100,0,184,136,50,27,GuildTheme.Amber);
                    AlbumText(gearDetail,"EmptyHint",hint,0,0,133,620,44,23,Cream);
                }
                return;
            }

            ShowPortrait(gearDetail,"SelectedItem",EquipmentIcon(g.id),upgraded);
            string title=EquipmentCodex.Name(g.id)+(g.level==0?"":"  +"+g.level);
            bool active=profile.IsEquipped(g);
            if(jewelry)JewelryLabels(SceneLayer(gearDetail),g,title,active);
            else WeaponLabels(gearDetail,g,title,active);
            AlbumButton(gearDetail,"SkillDetails",jewelry?"세트 정보":"스킬 정보",0,Print.Guide,()=>OpenItemSkill(g,true));
            AlbumButton(gearDetail,"ItemStoryButton",g.locked?"잠금 관리":"장비 관리",224,Print.Cog,()=>OpenDesk(Desk.Equipment));
            BuildUpgradeButton(g);
        }

        void EquipAction(RectTransform root,Vector2 anchor,Vector2 pos)
        {
            var equip=UiKit.Panel("EquipButton",root,Color.clear,0);
            Anchor(equip.rectTransform,anchor,pos,new Vector2(144,50));
            var item=focus;
            Click(equip,()=>EquipFocusedItem(item)).targetGraphic=GuildTheme.Inlay(equip.transform,Print.Primary);
            AlbumText(equip.transform,"Label","장착",0,.5f,0,134,44,24,GuildTheme.BrassInk);
        }

        void JewelryLabels(RectTransform root,GearItem g,string title,bool active)
        {
            float h=SceneHeight(root);
            // Fixed-size equip and stat controls still need a full line between them on 16:9 screens.
            float scale=Mathf.Clamp(h/396f,.88f,1.15f);
            float center=Mathf.Min(h*.5f,h-32-(350-198)*scale);
            float Y(float offset)=>center+(offset-198)*scale;
            if(!active)EquipAction(root,Bottom,new Vector2(244,Y(350)));
            var tag=GuildPostcardGraphic.Make("Current",root,Print.GuildTag);
            Anchor(tag.rectTransform,Bottom,new Vector2(74,Y(350)),new Vector2(163,44));
            AlbumText(tag.transform,"State",EquipmentCodex.TierNames[g.tier]+(active?"  ·  착용 중":"  ·  장착 시"),0,.5f,0,150,34,21,Cream);
            int titleSize=Mathf.Min(32,Mathf.FloorToInt((52*scale-25)*2/1.55f));
            Caption(root,"ItemName",title,154,Y(285),320,titleSize,Cream,true,true);
            var stats=UiKit.Rect("Stats",root);
            float end=PartyStat(stats,0,"Attack","GuildUI/Gear",EquipmentCodex.AttackStat(g),GuildTheme.Amber);
            end=PartyStat(stats,end+35,"Health","GuildUI/Gate",EquipmentCodex.HealthStat(g),GuildTheme.Amber);
            Anchor(stats,Bottom,new Vector2(end*.5f-6,Y(233)),new Vector2(end,44));
            Line(root,135,Y(198),282,new Color32(225,175,113,149));
            int family=TownBook.Set(g.id), pieces=profile.PreviewEquip(g).pieces;
            Caption(root,"Set",TownBook.Sets[family]+" 세트",86,Y(164),184,26,GuildTheme.Amber,true,true);
            Caption(root,"Count",pieces>=4?pieces+"개":pieces+" / 4",231,Y(164),80,24,GuildTheme.Amber,true);
            for(int j=0;j<2;j++){
                int threshold=2+2*j;
                bool bonus=pieces>=threshold;
                float row=Y(112)-48*scale*j;
                var tone=bonus?new Color32(153,253,214,255):new Color32(216,201,202,255);
                if(bonus){
                    var ok=GuildPostcardGraphic.Make("Applied",root,Print.SealCheck,AlbumTeal);
                    Anchor(ok.rectTransform,Bottom,new Vector2(6,row),Vector2.one*28);
                }else {
                    var ring=UiKit.Panel("Waiting",root,tone,11);
                    Anchor(ring.rectTransform,Bottom,new Vector2(6,row),Vector2.one*21);
                    var inset=UiKit.Panel("Inactive",ring.transform,Bay,11);UiKit.Fill(inset.rectTransform,3);
                }
                Caption(root,"Bonus",threshold+"개   "+(j==0?"성문 체력 +2":BellCodex.Colors[family]+" 기본탄 +15%"),170,row,277,23,tone,false,true);
            }
        }

        void WeaponLabels(RectTransform root,GearItem g,string title,bool active)
        {
            var grade=GuildPostcardGraphic.Make("Grade",root,Print.GuildTag);
            Anchor(grade.rectTransform,new Vector2(.5f,1),new Vector2(-196,-44),new Vector2(132,50));
            Exhibit(grade.transform,"Mark",SlotMark(EquipmentCodex.Slot(g.id)),-35,0,35);
            AlbumText(grade.transform,"GradeName",EquipmentCodex.TierNames[g.tier],17,.5f,0,83,42,24,GuildTheme.Amber);
            if(!active)EquipAction(root,new Vector2(.5f,1),new Vector2(196,-44));
            else{
                var state=GuildPostcardGraphic.Make("State",root,Print.GuildTag);
                Anchor(state.rectTransform,new Vector2(.5f,1),new Vector2(196,-44),new Vector2(132,50));
                AlbumText(state.transform,"Current","착용 중",0,.5f,0,110,41,23,Cream);
            }
            var name=AlbumText(root,"ItemName",title,0,0,184,634,54,35,Cream);
            name.font=UiKit.SemiBold;
            int spell=RaidCodex.Starter(EquipmentCodex.Prototype(g.id));
            string power=RaidCodex.HitPercent(spell,StarterPower(g))+"%";
            bool capped=g.level>=EquipmentCodex.LevelCap(g.tier);
            float shift=capped?0:-64;
            var order=UiKit.Panel("EquippedSpell",root,Color.clear,0);
            var strip=order.rectTransform;
            Click(order,()=>OpenItemSkill(g,true));
            Anchor(strip,Bottom,new Vector2(-115+shift,133),new Vector2(245,49));
            var label=AlbumText(strip,"SpellName",RaidCodex.SpellNames[spell],23,.5f,0,191,44,26,GuildTheme.Amber);
            Exhibit(strip,"SpellIcon",SpellIllustration.Get(spell),-Mathf.Min(191,label.preferredWidth)*.5f-5,0,43);
            AlbumText(root,"HitLabel","피해 계수",68+shift,0,133,114,44,24,Cream);
            AlbumText(root,"HitPercent",power,172+shift,0,133,80,44,27,GuildTheme.Amber);
            if(capped)return;
            var next=g.Clone();
            next.level++;
            var arrow=GuildPostcardGraphic.Make("UpgradeArrow",root,Print.TradeArrow);
            Anchor(arrow.rectTransform,Bottom,new Vector2(173,133),new Vector2(37,24));
            string after=RaidCodex.HitPercent(spell,StarterPower(next))+"%";
            AlbumText(root,"NextHitPercent",after,235,0,133,80,44,27,new Color32(140,249,195,255));
        }
    }
}
