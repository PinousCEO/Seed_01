using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using Print = SevenBells.GuildPostcardGraphic.Print;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        const float GearPixels = 2f;
        const float InventoryInset = 21, InventoryWidth = 390 - 2 * InventoryInset, InventoryTop = 352;
        const int InventoryColumns = 4, InventoryRowHeight = 75, InventoryTileHeight = 70;
        const int InventoryRowGap = InventoryRowHeight - InventoryTileHeight;
        const float UpgradeHeight = 46;
        // Keep at least two complete rows on short screens. Keep the button clear of the list and navigation.
        float InventoryHeight => Mathf.Clamp(184 - (1440 - root.rect.height) * .25f, 2 * InventoryRowHeight - InventoryRowGap, 184);
        float UpgradeTop => InventoryTop + InventoryHeight + 8;
        float GearHeight => UpgradeTop + UpgradeHeight + 7;
        static readonly Color32 Paper = GuildTheme.Ivory, SelectedPaper = GuildTheme.Sea;
        static readonly Color32 LightInk = GuildTheme.White;
        static readonly string[] GearSorts = { "기본순", "등급순", "레벨순" };
        RectTransform gearStage, gearDetail, gearField, gearWheel, sortMenu;
        ScrollRect gearScroll;
        const int AllCategories = -1;
        int weaponFilter = AllCategories, accessoryFilter, gearSort;
        int CurrentFilter
        {
            get => tab == Page.Accessories ? accessoryFilter : weaponFilter;
            set { if (tab == Page.Accessories) accessoryFilter = value; else weaponFilter = value; }
        }

        static readonly string[] ElementMarks = {
            "markFire", "markIce", "markStorm", "markLeaf", "markSun"
        };
        static readonly string[] SocketKeys = { "Fire", "Ice", "Storm", "Leaf", "Sun", "Earrings", "Necklace", "Bracelet", "Ring", "Belt" };
        float gearScrollPosition = 1;
        sealed class InventoryTile
        {
            public int index = -1;
            public GearItem item;
            public RectTransform rect;
            public Image backing, rim, icon, equipped;
            public Graphic upgradeMark;
            public Text level;
        }

        readonly List<InventoryTile> gearTiles = new List<InventoryTile>();
        List<GearItem> inventoryItems;
        int firstInventoryRow;
        Button upgradeButton;

        static void GearBox(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = TopLeft;
            rt.anchoredPosition = GearPixels * new Vector2(x, -y);
            rt.sizeDelta = GearPixels * new Vector2(w, h);
        }

        static Image GearImage(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, bool fit = false)
        {
            var img = UiKit.Rect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = fit;
            img.raycastTarget = false;
            GearBox(img.rectTransform, x, y, w, h);
            return img;
        }

        static Sprite GearSkin(string key) => WatermillArt.Get("GearUI/" + key);

        static Color GradeLettering(int tier) => Color.Lerp(EquipmentCodex.TierColors[tier], Color.white, .36f);

        static Image GearPanel(Transform parent, string name, Color color, float x, float y, float w, float h, int radius = 0)
        {
            var img = UiKit.Panel(name, parent, color, radius * 2);
            GearBox(img.rectTransform, x, y, w, h);
            return img;
        }

        Text GearLabel(Transform parent, string copy, float x, float y, float w, float h, float size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var t = UiKit.Label("Label", parent, font, Mathf.RoundToInt(size * GearPixels), color, align,
                bold ? FontStyle.Bold : FontStyle.Normal);
            GearBox(t.rectTransform, x, y, w, h);
            t.text = copy;
            t.supportRichText = true;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        Image GearArt(Transform parent, string name, GearItem item, float cx, float cy, float size)
        {
            return GearImage(parent, name, EquipmentIcon(item.id), cx - size * .5f, cy - size * .5f, size, size, true);
        }

        static Sprite SlotMark(int slot) => slot < EquipmentCodex.WeaponSlots
            ? GearSkin(ElementMarks[slot])
            : EquipmentIcon(EquipmentCodex.AccessoryForSlot(slot));

        static Image CenterMark(Transform parent, int slot, float cx, float cy, float size)
        {
            return GearImage(parent, "CategoryMark", SlotMark(slot), cx - size / 2, cy - size / 2, size, size, true);
        }

        int DefaultSocket(Page page)
        {
            if (page == Page.Gear) return Mathf.Max(0, weaponFilter);
            preferredAccessory=-1;
            foreach(var worn in profile.EquippedAccessories)
                if(accessoryFilter<0 || EquipmentCodex.Slot(worn.id)==accessoryFilter)return profile.TargetSlot(worn);
            // Show an owned candidate in the inspector when its setting is still empty.
            return -1;
        }

        void Equipment()
        {
            bool jewelry = tab == Page.Accessories;
            PrepareGearStage(jewelry ? "JewelryWorkshop" : "WeaponWorkshop");
            BuildGearInventoryAndDetail();
        }

        void PrepareGearStage(string name)
        {
            var surface=UiKit.Panel("Workshop",pages,GuildTheme.Slate,0);
            UiKit.Fill(surface.rectTransform);
            const float scale = 720f / (390 * GearPixels);
            gearField=UiKit.Rect("WorkshopView",surface.transform);
            UiKit.Place(gearField,Vector2.zero,Vector2.one,Vector2.up*((GearHeight-177)*GearPixels*scale),Vector2.zero);
            gearField.gameObject.AddComponent<RectMask2D>();
            var room=UiKit.Rect("WorkshopBackdrop",gearField).gameObject.AddComponent<RawImage>();
            room.texture=SummonFilm.Interior(tab==Page.Accessories?1:0);
            room.raycastTarget=false;
            room.color=new Color32(139,158,178,255);
            UiKit.Fill(room.rectTransform);
            var fit=room.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            if(room.texture)fit.aspectRatio=(float)room.texture.width/room.texture.height;
            gearStage=UiKit.Rect(name,surface.transform);
            gearStage.anchorMin=gearStage.anchorMax=gearStage.pivot=Bottom;
            gearStage.sizeDelta=GearPixels*new Vector2(390,GearHeight);
            gearStage.anchoredPosition=Vector2.zero;
            gearStage.localScale=Vector3.one*scale;
            gearDetail=null;gearWheel=null;upgradeButton=null;sortMenu=null;
        }

        void BuildGearInventoryAndDetail()
        {

            if (selectedSocket >= 0) focus = profile.InSlot(selectedSocket);
            else if (!profile.Gear.Contains(focus)) focus = null;
            var items = profile.Gear.Where(InGearFilter);
            if (gearSort == 1) items = items.OrderByDescending(g => g.tier).ThenBy(g => g.uid);
            if (gearSort == 2) items = items.OrderByDescending(g => g.level).ThenBy(g => g.uid);
            var visible = items.ToList();
            if (selectedSocket < 0 && (focus == null || !InGearFilter(focus)))
                focus = visible.FirstOrDefault();

            BuildInventory(visible);
            ShowGearSelection();
        }

        bool InGearFilter(GearItem g)
        {
            return EquipmentCodex.IsAccessory(g.id) == (tab == Page.Accessories)
                && (CurrentFilter < 0 || EquipmentCodex.Slot(g.id) == CurrentFilter);
        }

        void RebuildGear(bool keepScroll)
        {
            gearScrollPosition = keepScroll && gearScroll ? gearScroll.verticalNormalizedPosition : 1;
            Refresh();
        }

        int preferredAccessory=-1;

        void SelectSocket(int slot)
        {
            if(overlay || leaving || MenuTileWipe.Playing)return;
            bool jewelry=tab==Page.Accessories;
            if(jewelry)preferredAccessory=slot;
            // A matching item selected in the inventory can go straight into this socket.
            if(focus!=null && selectedSocket<0 && !profile.IsEquipped(focus) && profile.TargetSlot(focus,slot)==slot){
                EquipFocusedItem(focus);
                return;
            }
            CurrentFilter=jewelry || CurrentFilter==slot?AllCategories:slot;
            selectedSocket=slot;
            RebuildGear(false);
        }

        GuildPostcard GearInfo(string title)
        {
            bool jewelry=tab==Page.Accessories;
            return OpenDetail(title,jewelry?"장신구":"장비",SummonFilm.Interior(jewelry?1:0));
        }

        void DrawEquipmentWheel()
        {
            bool jewelry=tab==Page.Accessories;
            int first=jewelry?EquipmentCodex.WeaponSlots:0;
            int count=jewelry?EquipmentCodex.AccessorySlots:EquipmentCodex.WeaponSlots;
            int target=focus!=null?profile.TargetSlot(focus,preferredAccessory):selectedSocket;
            if(gearWheel){gearWheel.gameObject.SetActive(false);Destroy(gearWheel.gameObject);}
            gearWheel=GuildPostcardGraphic.Make("EquippedSlots",gearField,jewelry?Print.AccessoryWheel:Print.WeaponWheel).rectTransform;
            float stretch=Mathf.InverseLerp(332,610,gearField.rect.height);
            float side=jewelry?146+40*stretch:128+32*stretch;
            var margin=new Vector2(jewelry?121:98,side*.5f+16);
            UiKit.Place(gearWheel,Vector2.zero,Vector2.one,margin,-margin);
            var hub=UiKit.Rect("Capacity",gearWheel);
            Anchor(hub,Middle,GuildPostcardGraphic.WheelHub(count),Vector2.one*88);
            hub.localScale=Vector3.one*GuildPostcardGraphic.HubScale(gearWheel.rect.height);
            int filled=Enumerable.Range(first,count).Count(slot=>profile.InSlot(slot)!=null);
            var label=UiKit.Label("Worn",hub,UiKit.SemiBold,18,Cream,TextAnchor.MiddleCenter);
            Anchor(label.rectTransform,Middle,Vector2.up*15,new Vector2(65,27));
            label.text="착용";label.raycastTarget=false;
            var amount=UiKit.Label("Count",hub,UiKit.SemiBold,25,GuildPostcard.Warm,TextAnchor.MiddleCenter);
            Anchor(amount.rectTransform,Middle,Vector2.down*12,new Vector2(65,33));
            amount.text=filled+"/"+count;amount.raycastTarget=false;
            for(int i=0;i<count;i++)
            {
                int slot=first+i;
                var item=profile.InSlot(slot);
                bool selected=slot==target;
                string id=jewelry?"Accessory"+i:SocketKeys[slot];
                var hit=UiKit.Panel(id+"Socket",gearWheel,Color.clear,0);
                Anchor(hit.rectTransform,GuildPostcardGraphic.SocketAnchor(i,count),Vector2.zero,new Vector2(side*.88f,side*.95f));
                var color=item==null?new Color32(107,129,142,255):EquipmentCodex.TierColors[item.tier];
                var face=GuildPostcardGraphic.Make("Bezel",hit.transform,selected?Print.SocketSelected:Print.Socket,color);
                Anchor(face.rectTransform,Middle,Vector2.zero,Vector2.one*side);
                if(item!=null){
                    var icon=GuildPostcard.Badge(hit.transform,EquipmentIcon(item.id),0,2,side*.63f,.5f,"EquippedItem");
                    if(selected && enteringPage)GuildMotion.Enter(icon.rectTransform,Vector2.zero,.7f,PageDelay,.23f);
                }
                else if(jewelry){
                    var plus=UiKit.Label("Empty",hit.transform,UiKit.SemiBold,54,Muted,TextAnchor.MiddleCenter);
                    UiKit.Fill(plus.rectTransform);plus.text="+";plus.raycastTarget=false;
                }
                else GuildPostcard.Badge(hit.transform,SlotMark(slot),0,0,55,.5f,"Empty").color=new Color(1,1,1,.55f);
                if(!jewelry && item!=null){
                    var badge=UiKit.Panel("Affinity",hit.transform,GuildPostcard.Night,15);
                    Anchor(badge.rectTransform,Middle,Vector2.down*(side*.5f-11),Vector2.one*31);
                    badge.raycastTarget=false;
                    GuildPostcard.Badge(badge.transform,SlotMark(slot),0,0,26,.5f);
                }
                Click(hit,()=>SelectSocket(slot));
            }
        }

        void GearShortcut(string id,int column,string label,Print emblem,UnityAction action)
        {
            var face=UiKit.Panel(id,gearDetail,Color.clear,0);
            Anchor(face.rectTransform,TopLeft,new Vector2(81+column*618,-293),new Vector2(126,102));
            DrawShortcut(face.rectTransform,label,0,action,face,null,emblem);
            if(enteringPage)GuildMotion.Enter(face.rectTransform,Vector2.down*20,.85f,PageDelay+column*.045f,.245f,true);
        }

        void ShowGearSelection(bool upgraded=false)
        {
            bool rebuild=!gearDetail;
            if(upgradeButton){upgradeButton.gameObject.SetActive(false);Destroy(upgradeButton.gameObject);upgradeButton=null;}
            if(gearDetail){gearDetail.gameObject.SetActive(false);Destroy(gearDetail.gameObject);}
            foreach (var tile in gearTiles)
            {
                if (tile.item == null) continue;
                PaintTileSelection(tile);
                if (!rebuild && tile.item == focus) GuildMotion.Pulse(tile.rect,.046f,0,.19f);
            }
            gearDetail=UiKit.Rect("ItemInspector",gearStage);UiKit.Fill(gearDetail);
            DrawEquipmentWheel();
            var card=GearPanel(gearDetail,"ItemSummary",Paper,12,184,366,85,7);
            if(enteringPage)GuildMotion.Row(card.rectTransform,1,PageDelay);
            if(focus==null)
            {
                GearLabel(card.transform,tab==Page.Accessories?"빈 장신구 슬롯":"빈 무기 슬롯",
                    14,12,337,28,16,Ink,TextAnchor.MiddleLeft,true).name="EmptySetting";
                string hint=tab==Page.Accessories && !profile.Gear.Any(g=>EquipmentCodex.IsAccessory(g.id))?
                    "1~5장을 클리어하면 장신구를 얻습니다":"보관함에서 장착할 장비를 선택하세요";
                GearLabel(card.transform,hint,14,42,337,29,13,TealInk);
                return;
            }

            var g=focus;
            var frame=GuildPostcardGraphic.Make("ItemGrade",card.transform,Print.Setting,EquipmentCodex.TierColors[g.tier]);
            GearBox(frame.rectTransform,10,7,71,71);
            var art=GearArt(card.transform,"SelectedItem",g,45.5f,42.5f,56);
            GuildMotion.Enter(art.rectTransform,Vector2.up*7,.73f,PageDelay,.23f);
            if(upgraded){
                GuildGlint.Scatter(art.rectTransform,.06f);
                GuildMotion.Pulse(frame.rectTransform,.115f);
            }
            var itemName=GearLabel(card.transform,EquipmentCodex.Name(g.id)+(g.level>0?" +"+g.level:""),93,6,258,31,18,Ink,TextAnchor.MiddleLeft,true);
            itemName.name="ItemName";FitLine(itemName,508,62,26);
            GearPanel(card.transform,"Divider",MapRule,93,40,258,1);
            if(EquipmentCodex.IsAccessory(g.id)){
                var stats=UiKit.Rect("ItemStats",card.transform);
                Anchor(stats,TopLeft,new Vector2(186,-122),new Vector2(310,48));
                stats.pivot=new Vector2(0,.5f);
                float end=PartyStat(stats,0,"Attack","GuildUI/Gear",EquipmentCodex.AttackStat(g),Ink);
                PartyStat(stats,end+24,"Health","GuildUI/Gate",EquipmentCodex.HealthStat(g),Ink);
            }
            else {
                int spell=RaidCodex.Starter(EquipmentCodex.Prototype(g.id));
                var order=GearPanel(card.transform,"EquippedSpell",Color.clear,93,44,162,36);
                GearImage(order.transform,"SpellIcon",SpellIllustration.Get(spell),0,4,27,27,true);
                var label=GearLabel(order.transform,RaidCodex.SpellNames[spell],31,2,130,31,14,TealInk,TextAnchor.MiddleLeft,true);
                FitLine(label,260,60,21);
                Click(order,()=>OpenItemSkill(g,true));
            }
            GearShortcut("SkillDetails",0,tab==Page.Accessories?"능력치":"스킬 정보",Print.Guide,()=>OpenItemSkill(g,true));
            GearShortcut("ItemStoryButton",1,g.locked?"잠금 관리":"장비 관리",Print.Cog,()=>OpenDesk(Desk.Equipment));
            if(!profile.IsEquipped(g)){
                var replace=profile.InSlot(profile.TargetSlot(g,preferredAccessory));
                var equip=GearPanel(card.transform,"EquipButton",Color.clear,266,46,85,33);
                Click(equip,()=>EquipFocusedItem(g)).targetGraphic=GuildTheme.Inlay(equip.transform,Print.Selected);
                string action=replace==null?"장착":EquipmentCodex.IsAccessory(g.id)?
                    EquipmentCodex.SlotNames[EquipmentCodex.Slot(replace.id)]+" 교체":"교체";
                GearLabel(equip.transform,action,0,0,85,33,13,GuildTheme.Amber,TextAnchor.MiddleCenter,true);
            }
            else if(tab==Page.Accessories || profile.Party.Length>1){
                var remove=GearPanel(card.transform,"UnequipButton",Color.clear,266,46,85,33);
                Click(remove,()=>{
                    int slot=profile.TargetSlot(g);
                    if(!profile.Unequip(slot))return;
                    PlayJournal.Update(d=>d.unequips++);
                    if(tab==Page.Accessories)preferredAccessory=slot;
                    selectedSocket=slot;
                    RebuildGear(true);
                }).targetGraphic=GuildTheme.Inlay(remove.transform,Print.Secondary);
                GearLabel(remove.transform,"장착 해제",0,0,85,33,12,Ink,TextAnchor.MiddleCenter,true);
            }
            else GearLabel(card.transform,"착용 중",268,46,80,30,12,TealInk,TextAnchor.MiddleRight,true);
            if(!rebuild)GuildMotion.Enter(itemName.rectTransform,Vector2.right*14,1,0,.17f,true);
            BuildUpgradeButton(g);
        }

        void OpenItemSkill(GearItem g,bool starter)
        {
            if(overlay || leaving)return;
            PlayJournal.Update(d=>d.skillViews++);
            bool accessory=EquipmentCodex.IsAccessory(g.id);
            string title=accessory||!starter?EquipmentCodex.SkillName(g.id):EquipmentCodex.SpellName(g.id);
            var card=accessory?GearInfo(title):BeginDetail();
            int hero=EquipmentCodex.Prototype(g.id);
            var projected=profile.PreviewEquip(g,preferredAccessory);
            if(accessory){
                int family=TownBook.Set(g.id);
                var item=card.Row("EquippedAccessory",109);
                GuildPostcard.Badge(item,WatermillArt.ItemIcon(g.id),56,0,98,id:"SkillIcon");
                card.Line(item,"ItemName",EquipmentCodex.Name(g.id),340,23,432,48,28,GuildPostcard.Ink);
                card.Line(item,"GearRule",$"공격력 +{EquipmentCodex.AttackStat(g)}     성문 체력 +{EquipmentCodex.HealthStat(g)}",340,-22,432,45,24,GuildPostcard.Jade);
                card.Space(14);
                var band=GuildPostcard.Plate(card.Row("Stats",94),"Comparison",0,0,560,94,GuildPostcard.Night,.5f);
                void Stat(float x,string path,int from,int to){
                    GuildPostcard.Badge(band,WatermillArt.Get("GuildUI/"+path),x,0,42).color=GuildPostcard.Warm;
                    card.Line(band,path,from==to?to.ToString():from+" → "+to,x+134,0,200,54,26,
                        to<from?new Color32(255,166,150,255):Cream,TextAnchor.MiddleCenter);
                }
                Stat(42,"Gear",profile.Attack(profile.Equipped),projected.attack);
                Stat(322,"Gate",profile.StartingGateHealth,projected.health);
                card.Space(20);
                card.Section("SkillCategory",(profile.IsEquipped(g)?"착용 중":"장착 시")+"    ·    "+TownBook.Sets[family]+" 세트 "+projected.pieces+"개");
                BookNote(card,"SetBonus","2개  체력 +2     ·     4개  "+BellCodex.Colors[family]+" 기본탄 +15%",58);
                FinishDetail(card);
                return;
            }

            bool support=g.tier>=EquipmentCodex.SupportTier;
            int spell=RaidCodex.Starter(hero),element=spell/10;
            int cast=starter?spell:HeroWeave.Spell(hero);
            DrawSpellBanner(card,g,title,cast,starter);
            int power=starter?StarterPower(g):EquipmentCodex.SpellPower(g,true)+RaidCodex.EssenceBoost;
            var example=new EffectStory(card.Row("Preview",150));
            GuildPostcard.Pin(example.panel,0,0,624,158,.5f);
            example.panel.localScale=Vector3.one*(560f/624f);
            example.Spell(SpellIllustration.Get(cast),cast,BellBattle.Percent(projected.attack,RaidCodex.HitPercent(cast,power)),!starter);
            if(GuildSettings.Motion)StartCoroutine(RepeatExample(example));
            string category=starter?"장착 시 자동 발동 · " + BellCodex.Colors[element] + " 매치":
                g.tier<EquipmentCodex.SkillTier?"희귀 등급에서 해금":"장착 시 자동 발동 · 정수 생성";
            card.Words("SkillCategory",card.Row("Trigger",65),category,26,GuildPostcard.Jade,TextAnchor.MiddleCenter);
            string rule=(starter?"":HeroWeave.CreationRule(hero)+"\n")+RaidCodex.SpellLine(cast,power,!starter);
            string rider=RaidCodex.SpellRider(cast,starter && support && hero==21);
            if(rider.Length>0)rule+="\n"+rider;
            string passive=EquipmentCodex.SupportRule(g.id);
            if(support && hero==21)passive="턴당 한 번 최대 체력 2% 회복";
            if(support && hero==18)passive="주문 계수 +20%p 적용됨";
            if(starter && passive.Length>0)rule+="\n"+(support?"영웅 효과 · ":"영웅 등급 해금 · ")+passive;
            card.Words("GearRule",card.Row("Description",starter?138:182),rule,24,GuildPostcard.Ink,TextAnchor.MiddleCenter);
            BookAction(card,"SwitchWeaponSkill",starter?"정수 스킬 보기":"기본 주문 보기",()=>{
                ClosePlazaDialog();OpenItemSkill(g,!starter);
            },true);
            FinishDetail(card);
        }

        void DrawSpellBanner(GuildPostcard card,GearItem g,string title,int cast,bool starter)
        {
            var banner=card.Banner("WeaponSkill",246);
            var art=GuildPostcard.Scene(banner,SummonFilm.Interior(0),604,246,.55f,.53f,false);
            art.color=new Color32(131,153,179,255);
            var stage=(RectTransform)art.transform.parent;
            var tint=EquipmentCodex.SlotColors[cast/10];
            var shade=UiKit.Panel("Dusk",stage,new Color32(8,20,37,116),0);
            UiKit.Fill(shade.rectTransform);shade.raycastTarget=false;
            var glow=GuildPostcardGraphic.Make("SpellLight",stage,Print.Glow,tint);
            GuildPostcard.Pin(glow.rectTransform,470,0,460,358);
            var halo=GuildPostcardGraphic.Make("SpellHalo",stage,Print.SpellHalo,tint);
            GuildPostcard.Pin(halo.rectTransform,470,0,280,280);
            var icon=GuildPostcard.Badge(stage,SpellIllustration.Get(cast),470,0,157,id:"CastArt");
            GuildPostcard.Badge(banner,EquipmentIcon(g.id),56,73,56,id:"SourceWeapon");
            card.Line(banner,"SourceName",EquipmentCodex.Name(g.id),225,73,266,45,23,GuildPostcard.Warm);
            var name=card.Line(banner,"Result",title,184,4,308,84,49,Color.white);
            name.gameObject.AddComponent<Shadow>().effectDistance=Vector2.down*3;
            var kind=GuildPostcard.Plate(banner,"SkillType",157,-70,248,55,new Color32(9,20,35,204));
            GuildPostcard.Badge(kind,WatermillArt.Rune(cast/10),29,0,37);
            card.Line(kind,"Kind",BellCodex.Colors[cast/10]+(starter?"  ·  기본 주문":"  ·  정수 스킬"),147,0,191,46,22,Cream);
            if(GuildSettings.Motion){
                GuildGlint.Scatter(icon.rectTransform,.15f);
                StartCoroutine(AnimateSpell(halo.rectTransform,icon.rectTransform,glow.rectTransform));
            }
            card.Space(20);
        }

        static System.Collections.IEnumerator AnimateSpell(RectTransform halo,RectTransform icon,RectTransform glow)
        {
            for(float t=0;halo && halo.gameObject.activeInHierarchy && GuildSettings.Motion;t+=Time.unscaledDeltaTime){
                float beat=Mathf.Sin(t*2*Mathf.PI/2.4f);
                halo.localRotation=Quaternion.Euler(0,0,t*15);
                icon.anchoredPosition=new Vector2(470,beat*6);
                icon.localScale=Vector3.one*(Mathf.SmoothStep(.68f,1,t/.22f)+.03f*beat);
                glow.localScale=Vector3.one*(1+.13f*beat);
                yield return null;
            }
        }

        static System.Collections.IEnumerator RepeatExample(EffectStory example)
        {
            float age=0;
            while(example.panel && example.panel.gameObject.activeInHierarchy){
                if(age<=1)example.Pose(Mathf.Min(1,age+.16f));
                yield return null;
                age=(age+Time.unscaledDeltaTime)%2.4f;
            }
        }

        void ShowItemStory(GearItem gear)
        {
            if(overlay || leaving)return;
            var item=EquipmentCodex.Definition(gear.id);
            var card=GearInfo(item.name);
            var art=card.Row("Artwork",148);
            GuildPostcard.Badge(art,EquipmentIcon(gear.id),0,0,132,.5f,"ItemArt");
            card.Section("Category",EquipmentCodex.TierNames[gear.tier]+"  ·  "+EquipmentCodex.SlotNames[item.slot]);
            card.Words("ItemDescription",card.Row("Description",110),item.description,26,GuildPostcard.Ink,TextAnchor.MiddleCenter);
            card.TearLine();
            card.Words("ItemLore",card.Row("Story",160),item.lore,24,GuildPostcard.Muted,TextAnchor.MiddleLeft,false);
            FinishDetail(card);
        }

        // One recessed cost area. Each icon and amount can flag its own shortage.
        const float CostHeight = 34, CostWidth = 199;
        sealed class UpgradePrice
        {
            readonly Text number;
            readonly Image icon;
            readonly Graphic warning;

            internal UpgradePrice(MainMenu menu, RectTransform row, bool gold)
            {
                var group=UiKit.Rect(gold?"GoldPrice":"StonePrice",row);
                GearBox(group,gold?18:116,0,75,CostHeight);
                float size=gold?31:28;
                icon=GearImage(group,gold?"Coin":"Stone",ShopIcon(gold?"CoinStack":"SealStones"),
                    0,(CostHeight-size)*.5f,size,size,true);
                float width=gold?34:27;
                number=menu.GearLabel(group,"",size+3,0,width,CostHeight,16,Cream,TextAnchor.MiddleCenter,true);
                number.name=gold?"GoldAmount":"StoneAmount";
                number.raycastTarget=false;
                FitLine(number,width*GearPixels,CostHeight*GearPixels,22);
                warning=GuildPostcardGraphic.Make("Shortage",group,Print.Shortage);
                GearBox(warning.rectTransform,size-8,1.5f,12,12);
            }

            internal void Show(int price, int balance)
            {
                bool low=balance<price;
                warning.gameObject.SetActive(low);
                icon.color=low?new Color32(255,135,119,255):Color.white;
                number.color=low?GuildIcons.ShortLight:GuildPostcardGraphic.IvoryType;
                number.text=price.ToString("N0");
            }
        }

        void BuildUpgradeButton(GearItem item)
        {
            int level=item.level;
            bool max=level>=EquipmentCodex.LevelCap(item.tier);
            bool ready=!max && profile.CanUpgrade(item);
            bool low=!max && !ready;
            int gold=max?0:profile.UpgradePrice(level);
            var face=GearPanel(gearStage,"UpgradeButton",Color.clear,InventoryInset,UpgradeTop,InventoryWidth,UpgradeHeight);
            upgradeButton=Click(face,()=>UpgradeSelected(item,level,gold,ready),tap:false);
            if(enteringPage)GuildMotion.Row(face.rectTransform,3,PageDelay);
            upgradeButton.targetGraphic=GuildTheme.Inlay(face.transform,ready?Print.Primary:Print.Slate);
            upgradeButton.interactable=!max;
            GearLabel(face.transform,max?"최대 강화":ready?"강화":"재화 부족",0,low?2:0,max?InventoryWidth:128,
                low?22:44,low?12:17,ready?GuildTheme.BrassInk:Cream,TextAnchor.MiddleCenter,true);
            if(max)return;
            var costs=GuildPostcardGraphic.Make("UpgradeCost",face.transform,Print.PriceWell).rectTransform;
            GearBox(costs,InventoryWidth-CostWidth-12,5,CostWidth,CostHeight);
            new UpgradePrice(this,costs,true).Show(gold,profile.Gold);
            new UpgradePrice(this,costs,false).Show(EquipmentCodex.StoneCost(level),profile.Stones);
            if(low){
                int mode=profile.MaterialRoute(item);
                string route=DungeonChallenge.Name(mode)+(profile.HasDungeon(mode)?"  ›":" 잠김");
                FitLine(GearLabel(face.transform,route,5,22,118,19,10,GuildTheme.Amber,TextAnchor.MiddleCenter),236,38,17);
            }
        }

        bool CanActOn(GearItem item) => item!=null && item==focus && !leaving && !overlay && !sortMenu &&
            !MenuTileWipe.Playing && (tab==Page.Gear || tab==Page.Accessories) && InGearFilter(item);

        void UpgradeSelected(GearItem item,int level,int gold,bool ready)
        {
            if (!CanActOn(item) || level!=item.level || level>=EquipmentCodex.LevelCap(item.tier)) return;
            if (ready!=profile.CanUpgrade(item) || gold!=profile.UpgradePrice(level))
            {
                RefreshWallet();
                ShowGearSelection();
                return;
            }
            if (!ready)
            {
                int mode=profile.MaterialRoute(item);
                PlayJournal.Update(d=>{
                    if(profile.Shortfall(item,1)>0)d.lackGold++;
                    if(profile.Shortfall(item,2)>0)d.lackStones++;
                    if(!profile.HasDungeon(mode))d.lockedMaterials++;
                });
                OpenDungeonShortcut(mode,item);
                return;
            }
            if (!profile.Upgrade(item)) return;
            PlayJournal.Upgrade(item.uid);
            GameSfx.Play("Interface/upgrade", .77f, priority: 123);
            RefreshWallet();
            if (gearSort == 2)
            {
                inventoryItems.Sort((a, b) => a.level != b.level ? b.level.CompareTo(a.level) : a.uid.CompareTo(b.uid));
                RevealInventoryItem(item);
                RefreshInventoryWindow();
            }
            foreach (var tile in gearTiles)
                if (tile.item != null) UpdateTile(tile);
            ShowGearSelection(true);
        }

        void EquipFocusedItem(GearItem item)
        {
            if (!CanActOn(item) || !profile.Equip(item,preferredAccessory)) return;
            PlayJournal.Update(d=>{if(EquipmentCodex.IsAccessory(item.id))d.jewelryEquips++;else d.gearEquips++;});
            selectedSocket=profile.TargetSlot(item);
            preferredAccessory=-1;
            GameSfx.Play("Interface/equip", .71f, priority: 142);
            RebuildGear(true);
        }

        void RevealInventoryItem(GearItem item)
        {
            int index=inventoryItems.IndexOf(item);
            float view=gearScroll.viewport.rect.height;
            float range=gearScroll.content.rect.height-view;
            if(index<0 || range<=0)return;
            gearScroll.StopMovement();
            gearScroll.verticalNormalizedPosition=InventoryPosition(index,view,range,gearScroll.content.anchoredPosition.y);
        }

        // Move only as far as needed to see the whole tile after sorting.
        static float InventoryPosition(int index,float view,float range,float offset)
        {
            float top=index/InventoryColumns*InventoryRowHeight*GearPixels;
            float bottom=top+InventoryTileHeight*GearPixels;
            return 1-Mathf.Clamp01(Mathf.Clamp(offset,bottom-view,top)/range);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Seven Bells/검증/정렬 후 선택 장비 노출")]
        static void CheckInventoryPosition()
        {
            foreach(float height in new[]{145f,164f,184f})
            {
                float view=height*GearPixels;
                const int count=41; // a partial last row
                float range=((count-1)/InventoryColumns*InventoryRowHeight+InventoryTileHeight)*GearPixels-view;
                for(int i=0;i<count;i++)
                for(int step=0;step<=10;step++)
                {
                    float before=range*step/10;
                    float after=range*(1-InventoryPosition(i,view,range,before));
                    float y=i/InventoryColumns*InventoryRowHeight*GearPixels;
                    float end=y+InventoryTileHeight*GearPixels;
                    if(after>y+.01f || after+view<end-.01f ||
                        (before<=y && before+view>=end && Mathf.Abs(before-after)>.01f))
                        throw new System.InvalidOperationException($"Inventory scroll {height} / item {i} / step {step}");
                }
            }
        }
#endif

        void BuildInventory(List<GearItem> items)
        {
            bool jewelry = tab == Page.Accessories;
            int firstSlot = jewelry ? EquipmentCodex.WeaponSlots : 0;
            int count = jewelry ? EquipmentCodex.AccessoryTypes : EquipmentCodex.WeaponSlots;
            GearLabel(gearStage, jewelry ? "장신구 보관함" : "무기 보관함", 16, 280, 107, 27, 15, Cream, TextAnchor.MiddleLeft, true);
            var total = GearLabel(gearStage, "보유 " + items.Count, jewelry ? 113 : 98, 282, jewelry ? 52 : 67, 24, 11, Muted);
            FitLine(total, total.rectTransform.sizeDelta.x, 48, 18);
            GearAction(gearStage, "SortButton", GearSorts[gearSort] + " ▼", 305, 279, 64, 28, ToggleGearSort);
            var auto = GearAction(gearStage, "AutoEquipButton", "빈칸 장착", 169, 279, 66, 28, () => {
                profile.AutoEquip(InGearFilter);
                PlayJournal.Update(d=>d.autoEquips++);
                GameSfx.Play("Interface/equip", .71f, priority: 142);
                RebuildGear(true);
            }, tap: false);
            auto.interactable = items.GroupBy(g=>EquipmentCodex.Slot(g.id))
                .Any(group=>profile.InSlot(profile.TargetSlot(group.First()))==null);
            int merge = ExpeditionProfile.CountMerges(items);
            var fuse = GearAction(gearStage, "MergeButton", "합성" + (merge > 0 ? " " + merge : ""), 239, 279, 62, 28, () => {
                var made = profile.MergeAll(InGearFilter);
                if (made.Count > 0)
                {
                    PlayJournal.Update(d=>d.merges+=made.Count);
                    GameSfx.Play("Interface/fuse", .80f, priority: 120);
                    int steps = made.Count;
                    var retained = new HashSet<GearItem>(profile.Gear);
                    made.RemoveAll(item => !retained.Contains(item));
                    ShowMergeResults(steps, made);
                }
            }, tap: false);
            fuse.interactable = merge > 0;
            if (!auto.interactable) auto.GetComponentInChildren<Text>().color = Muted;
            if (!fuse.interactable) fuse.GetComponentInChildren<Text>().color = Muted;

            var rail = GearPanel(gearStage, "CategoryRail", GuildTheme.Tile, 24, 312, 342, 29, 5);
            BuildCategoryFilter(rail.rectTransform, AllCategories, 0);
            for (int i = 0; i < count; i++) BuildCategoryFilter(rail.rectTransform, firstSlot + i, i + 1);

            var view = UiKit.Rect("InventoryViewport", gearStage);
            GearBox(view, 21, 352, 348, InventoryHeight);
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            gearScroll = view.gameObject.AddComponent<ScrollRect>();
            gearScroll.horizontal = false;
            gearScroll.movementType = ScrollRect.MovementType.Clamped;
            gearScroll.scrollSensitivity = 35;
            var inner = UiKit.Rect("InventoryContent", view);
            int rows = (items.Count + InventoryColumns - 1) / InventoryColumns;
            float height = Mathf.Max(InventoryHeight, rows * InventoryRowHeight - 5);
            GearBox(inner, 0, 0, 348, height);
            gearScroll.viewport = view;
            gearScroll.content = inner;
            if (items.Count == 0)
            {
                string category = CurrentFilter >= 0 ? EquipmentCodex.SlotNames[CurrentFilter] : tab == Page.Accessories ? "장신구" : "무기";
                GearLabel(inner, category + " 보관함이 비어 있습니다", 0, 31, 339, 60, 13, Muted, TextAnchor.MiddleCenter).name = "EmptyInventory";
            }

            if (height > InventoryHeight)
            {
                var track = GearPanel(gearStage, "ScrollTrack", GuildTheme.Tile, 373, 352, 3, InventoryHeight, 1);
                var thumb = UiKit.Panel("ScrollThumb", track.transform, GuildTheme.Rule, 4);
                UiKit.Fill(thumb.rectTransform);
                track.raycastTarget = thumb.raycastTarget = true;
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = thumb.rectTransform;
                bar.targetGraphic = thumb;
                gearScroll.verticalScrollbar = bar;
            }
            gearScroll.verticalNormalizedPosition = Mathf.Clamp01(gearScrollPosition);
            inventoryItems = items;
            // Allow a partial row and one spare row on each side of the viewport.
            int capacity = (Mathf.CeilToInt(InventoryHeight / InventoryRowHeight) + 3) * InventoryColumns;
            for (int i = 0; i < Mathf.Min(capacity, items.Count); i++) BuildTile(inner);
            RefreshInventoryWindow();
            if (items.Count > capacity)
                gearScroll.onValueChanged.AddListener(ScrollInventory);
        }

        void ClearInventory()
        {
            if (gearScroll) gearScroll.onValueChanged.RemoveListener(ScrollInventory);
            gearScroll = null;
            inventoryItems = null;
            gearTiles.Clear();
        }

        int InventoryStartRow()
        {
            int row = Mathf.FloorToInt(gearScroll.content.anchoredPosition.y / (InventoryRowHeight * GearPixels));
            int extra = inventoryItems.Count - gearTiles.Count;
            return Mathf.Clamp(row - 1, 0, (extra + InventoryColumns - 1) / InventoryColumns);
        }

        void ScrollInventory(Vector2 position)
        {
            if (firstInventoryRow != InventoryStartRow()) RefreshInventoryWindow();
        }

        void RefreshInventoryWindow()
        {
            firstInventoryRow = InventoryStartRow();
            int start = firstInventoryRow * InventoryColumns;
            // Rotate the slots by row, keeping the items that are still on screen in place.
            for (int i = start; i < start + gearTiles.Count; i++)
            {
                var tile = gearTiles[i % gearTiles.Count];
                var item = i < inventoryItems.Count ? inventoryItems[i] : null;
                if (tile.index == i && tile.item == item) continue;
                tile.index = i;
                if (tile.item != null)
                {
                    GuildMotion.Stop(tile.rect);
                    GuildMotion.Stop(tile.icon.rectTransform);
                }
                tile.item = item;
                tile.rect.gameObject.SetActive(item != null);
                if (item == null) continue;
                tile.rect.name = "InventoryItem" + item.uid;
                GearBox(tile.rect, i % InventoryColumns * 88, i / InventoryColumns * InventoryRowHeight, 82, 70);
                tile.icon.sprite = EquipmentIcon(item.id);
                tile.equipped.enabled = profile.IsEquipped(item);
                UpdateTile(tile);
                PaintTileSelection(tile);
                if (i < 12 && enteringPage)
                    GuildMotion.Enter(tile.icon.rectTransform,Vector2.down*8,.78f,PageDelay+i*.018f,.19f,true);
            }
        }

        void BuildCategoryFilter(RectTransform rail, int slot, int column)
        {
            bool active = CurrentFilter == slot;
            bool all = slot == AllCategories;
            var hit = GearPanel(rail, all ? "AllFilter" : SocketKeys[slot] + "Filter", Color.clear, column * 57 - 2, -2, 57, 30);
            if (column > 0) GearPanel(hit.transform, "Divider", GuildTheme.Rule, 0, 8, 1, 14);
            if (active) GuildTheme.Inlay(hit.transform,Print.Selected,3);
            if (all)
                GearLabel(hit.transform, "전체", 2, 2, 53, 26, 12, active ? GuildTheme.Amber : Muted, TextAnchor.MiddleCenter, true);
            else
                CenterMark(hit.transform, slot, 28.5f, 15, 22);
            Click(hit, () => {
                if (CurrentFilter == slot) return;
                CurrentFilter = slot;
                selectedSocket=-1;
                RebuildGear(false);
            });
        }

        Button GearAction(Transform parent, string name, string label, float x, float y, float w, float h, UnityAction action, bool selected = false, bool tap = true)
        {
            var face = GearPanel(parent, name, selected ? GuildTheme.Sea : GuildTheme.Tile, x, y, w, h, 5);
            var text = GearLabel(face.transform, label, 2, 0, w-4, h, 12, selected ? GuildTheme.Amber : Cream, TextAnchor.MiddleCenter, true);
            FitLine(text,(w-4)*GearPixels,h*GearPixels,18);
            return Click(face, action, tap);
        }

        void ToggleGearSort()
        {
            if (sortMenu) { sortMenu.gameObject.SetActive(false); Destroy(sortMenu.gameObject); sortMenu = null; return; }
            sortMenu = UiKit.Rect("SortLayer", gearStage.parent);
            UiKit.Fill(sortMenu);
            var dismiss = UiKit.Panel("DismissSort", sortMenu, new Color32(10,21,32,112), 0);
            UiKit.Fill(dismiss.rectTransform);
            dismiss.raycastTarget = true;
            dismiss.gameObject.AddComponent<Button>().onClick.AddListener(ToggleGearSort);
            var anchor = UiKit.Rect("SortAnchor", sortMenu);
            anchor.anchorMin = anchor.anchorMax = anchor.pivot = Bottom;
            anchor.sizeDelta = gearStage.sizeDelta;
            anchor.localScale = gearStage.localScale;
            var skin = GearPanel(anchor, "SortMenu", GuildTheme.Ivory, 260, 308, 109, 118, 6);
            skin.raycastTarget = true;
            GearPanel(skin.transform, "Inset", GuildTheme.Slate, 1, 1, 107, 116, 5);
            GuildMotion.Enter(skin.rectTransform,Vector2.up*12,.96f,0,.17f,true);
            for (int i = 0; i < GearSorts.Length; i++)
            {
                int sort = i;
                GearAction(skin.transform, "SortOption" + i, GearSorts[i], 5, 5 + 37 * i, 99, 34, () => {
                    gearSort = sort; RebuildGear(false);
                }, gearSort == sort);
            }
        }

        void BuildTile(RectTransform inner)
        {
            const int size = 82;
            var edge = GearPanel(inner, "InventoryItem", GuildTheme.Tile, 0, 0, size, 70, 6);
            var backing = GearPanel(edge.transform, "TileBacking", GuildTheme.Tile, 1, 1, size - 2, 68, 5);
            var tile = new InventoryTile { rect = edge.rectTransform, backing = backing, rim = edge };
            gearTiles.Add(tile);
            tile.icon = GearImage(edge.transform, "ItemArt", null, 15, 7, 52, 52, true);
            tile.equipped = GearImage(edge.transform, "EquippedMark", GearSkin("equipped"), 1, 1, 14, 14);
            tile.level = GearLabel(edge.transform, "", 40, 51, 38, 16, 11, Cream, TextAnchor.MiddleRight, true);
            tile.level.name = "Level";
            tile.upgradeMark=GuildPostcardGraphic.Make("CanUpgrade",edge.transform,Print.Upgrade);
            GearBox(tile.upgradeMark.rectTransform,5,52,14,13);
            Click(edge, () => { focus = tile.item; selectedSocket = -1; ShowGearSelection(); });
        }

        void PaintTileSelection(InventoryTile tile)
        {
            bool active = tile.item == focus;
            tile.backing.color = active ? SelectedPaper : GuildTheme.Tile;
            tile.rim.color = active ? GuildTheme.Amber : EquipmentCodex.TierColors[tile.item.tier];
            float pad = active ? 2 : 1;
            GearBox(tile.backing.rectTransform, pad, pad, 82 - pad * 2, 70 - pad * 2);
        }

        void UpdateTile(InventoryTile tile)
        {
            var g=tile.item;
            bool max=g.level>=EquipmentCodex.LevelCap(g.tier);
            tile.level.text=max?"MAX":g.level>0?"+"+g.level:"";
            tile.upgradeMark.enabled=!max && profile.CanUpgrade(g);
        }
    }
}
