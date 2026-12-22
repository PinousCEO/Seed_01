using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;
using Print = SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        RectTransform plazaMenu, plazaTools, plazaLinks;
        GameObject orderShortcut, destinationShortcut;

        void TogglePlazaTools()
        {
            if(!plazaTools || overlay || leaving || MenuTileWipe.Playing)return;
            ShowPlazaTools(!plazaTools.gameObject.activeSelf);
        }

        void ShowPlazaTools(bool open)
        {
            plazaTools.gameObject.SetActive(open);
            if(!open)return;
            var list=(RectTransform)plazaTools.GetChild(0);
            GuildMotion.Enter(list,Vector2.right*22,.95f,0,.19f,true);
            for(int i=0;i<list.childCount;i++)GuildMotion.Row((RectTransform)list.GetChild(i),i);
        }

        void BuildTools()
        {
            var dismiss=UiKit.Panel("DismissActions",pages,new Color32(39,25,20,66),0);
            UiKit.Fill(dismiss.rectTransform);
            Click(dismiss,()=>ShowPlazaTools(false),tap:false);
            plazaTools=dismiss.rectTransform;
            var tools=GuildPostcardGraphic.Make("PlazaActions",plazaTools,Print.RouteCard);
            // The button can still be sliding in after a tab change.
            const float width=264, inset=PlazaShortcutInset+(ShortcutWidth+width)*.5f;
            Anchor(tools.rectTransform,Vector2.one,new Vector2(-inset,-125),new Vector2(width,230));
            PlazaAction(tools.rectTransform,"RankingButton","원정 기록",0,ShowExpeditionRecords);
            PlazaAction(tools.rectTransform,"FieldGuideButton","도감",1,OpenGuide);
            PlazaAction(tools.rectTransform,"ExpeditionSupplies","원정 보급",2,()=>{shopSection=0;Open(Page.Shop);});
            // The shortcut still toggles the list while the rest of the village is dimmed.
            plazaMenu.SetAsLastSibling();
            ShowPlazaTools(false);
        }

        void PlazaAction(RectTransform parent,string id,string caption,int row,UnityAction action)
        {
            var item=UiKit.Panel(id,parent,Color.clear,0);
            FromTop(item.rectTransform,8,8,10+row*70,70);
            if(row>0){
                var line=UiKit.Panel("Rule",item.transform,new Color32(184,111,41,133),0);
                FromTop(line.rectTransform,15,15,0,1);
            }
            if(row==2)Badge(item.transform,ShopIcon("ShopPouch"),44,0,45);
            else{
                var symbol=row==0?Print.Cup:Print.Guide;
                var icon=GuildPostcardGraphic.Make("Icon",item.transform,symbol);
                Pin(icon.rectTransform,44,0,43,43);
            }
            var label=UiKit.Label("Label",item.transform,font,25,GuildPostcardGraphic.WalnutInk);
            Pin(label.rectTransform,155,0,154,53);label.text=caption;label.alignByGeometry=true;
            Click(item,()=>{
                ShowPlazaTools(false);
                if(UnityEngine.EventSystems.EventSystem.current)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(plazaMenu.gameObject);
                action();
            }).targetGraphic=label;
        }

        Text LandscapeLabel(Transform parent,string id,string text,float x,float y,float width,int size,
            Color ink,TextAnchor align=TextAnchor.MiddleCenter,bool outline=true)
        {
            var label=UiKit.Label(id,parent,font,size,ink,align);
            Pin(label.rectTransform,x,y,width,size*1.75f,.5f);
            GuildIcons.Set(label,text);
            label.alignByGeometry=true;
            FitLine(label,width,size*1.75f,size-4);
            if(!outline)return label;
            var stroke=label.gameObject.AddComponent<Outline>();
            stroke.effectColor=tab==Page.Expedition?new Color32(67,34,19,249):new Color32(27,28,36,241);
            stroke.effectDistance=new Vector2(2,-2);
            return label;
        }

        static RectTransform GlowBehind(Transform parent,float x,float y,float width,float height,Color32 color)
        {
            var glow=GuildPostcardGraphic.Make("Light",parent,Print.Glow,color);
            Pin(glow.rectTransform,x,y,width,height,.5f);
            return glow.rectTransform;
        }

        // The touch rectangle belongs to the shortcut, not to its smaller drawing.
        const float ShortcutWidth=132, ShortcutHeight=100, ShortcutPitch=102;
        const float ShortcutInset=76, ShortcutTop=17, PlazaShortcutInset=70;
        internal const float PlazaShortcutDepth=PlazaShortcutInset+ShortcutWidth*.5f;
        const float ShortcutIcon=93/1.5f, DrawnIcon=89/1.5f;

        RectTransform PictureShortcut(Transform parent,string id,int row,string label,int count,UnityAction action,
            Sprite artwork,Print emblem=Print.Hall,float extra=0)
        {
            var tile=UiKit.Panel(id,parent,Color.clear,0);
            // Keep the five plaza shortcuts above the alchemist's roof.
            bool plaza=tab==Page.Expedition;
            float height=plaza?86:ShortcutHeight;
            float y=(plaza?8+88*row:ShortcutTop+ShortcutPitch*row)+(height+extra)*.5f;
            Anchor(tile.rectTransform,Vector2.one,new Vector2(plaza?-PlazaShortcutInset:-ShortcutInset,-y),new Vector2(ShortcutWidth,height+extra));
            var slot=tile.rectTransform;
            if(extra>0)slot=Box(slot,"Artwork",0,extra*.5f,ShortcutWidth,height,.5f);
            DrawShortcut(slot,label,count,action,tile,artwork,emblem);
            if(enteringPage || tab==Page.Summon)
                GuildMotion.Enter(tile.rectTransform,Vector2.right*22,.86f,PageDelay+row*.034f,.222f,true);
            return slot;
        }

        void DrawShortcut(RectTransform slot,string label,int count,UnityAction action,Image tile,Sprite artwork,Print emblem,Page? nav=null)
        {
            bool plaza=tab==Page.Expedition;
            float icon=plaza?54:ShortcutIcon,drawn=plaza?52:DrawnIcon;
            GlowBehind(slot,0,13,100,84,new Color32(10,28,40,168));
            if(count>0)GlowBehind(slot,0,13,plaza?81:95,plaza?81:95,new Color32(255,230,109,226)).name="RewardGlow";
            Graphic image;
            if(nav.HasValue){
                image=GuildNavigationEmblem.Make(slot,nav.Value);
                Pin(image.rectTransform,0,13,icon,icon,.5f);
            }
            else if(artwork)image=Badge(slot,artwork,0,13,icon,.5f,"Emblem");
            else{
                image=GuildPostcardGraphic.Make("Emblem",slot,emblem);
                Pin(image.rectTransform,0,14,drawn,drawn,.5f);
            }
            var shadow=image.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(0,-3);
            shadow.effectColor=new Color32(38,23,27,140);
            float captionY=plaza?-26:-31;
            var backing=UiKit.Panel("Caption",slot,new Color32(19,46,57,222),10);
            Pin(backing.rectTransform,0,captionY,label.Length>5?124:110,plaza?32:36,.5f);
            LandscapeLabel(slot,"Label",label,0,captionY,ShortcutWidth,plaza?20:22,GuildPostcardGraphic.IvoryType,outline:false);
            if(plaza)Counter(slot,count,-39,30,30);
            else Counter(slot,count,-35,32,34);
            Click(tile,action).targetGraphic=image;
        }

        const float FirstLink=96, LastLink=480;
        // Reserve a single slot for the floating crystal or the upgrade clock.
        static float LaboratoryTop(float scale)=>(PlazaVillage.PaperTop+VillageSite.LaboratoryRoof)*scale-BankOverlap;
        static float LinkScale(float scale)=>Mathf.Clamp((LaboratoryTop(scale)-60-FirstLink)/(LastLink-FirstLink),.815f,1);
        internal static float LaboratoryClearance(float scale)
        {
            return LaboratoryTop(scale)-Mathf.Lerp(FirstLink,LastLink,LinkScale(scale));
        }

        void FitPlazaLinks()
        {
            if(!plazaLinks || tab!=Page.Expedition)return;
            // Scale the four lower shortcuts around their first top edge. Keep the
            // menu toggle above the dismiss layer and the season meter off the roof.
            float scale=PlazaVillage.MapScale(root.rect.width,root.rect.height-HeaderHeight+BankOverlap);
            float fit=LinkScale(scale);
            plazaLinks.localScale=Vector3.one*fit;
            plazaLinks.anchoredPosition=Vector2.down*(FirstLink*(1-fit));
        }

        void BuildPlazaShortcuts()
        {
            var t=profile.Town;
            plazaMenu=PictureShortcut(pages,"PlazaMenu",0,"광장 메뉴",0,TogglePlazaTools,null,Print.PlazaMenu);
            plazaLinks=UiKit.Rect("PlazaLinks",pages);
            plazaLinks.pivot=Vector2.one;
            UiKit.Fill(plazaLinks);
            FitPlazaLinks();
            orderShortcut=PictureShortcut(plazaLinks,"DailyOrders",1,"일일 의뢰",profile.TodayOrders.Ready?1:0,ShowOrders,
                WatermillArt.Get("GuildUI/SupplyPass")).gameObject;
            PictureShortcut(plazaLinks,"VillageBook",2,"조합 본부",Pending(t,Desk.Dispatches)+Pending(t,Desk.Collect)+Pending(t,Desk.Dock),
                ()=>OpenDesk(Desk.Center),null,Print.Hall);
            PictureShortcut(plazaLinks,"Weekend",3,FestivalRun.Weekend(DateTime.Today)?"주말 도전":"주말 연습",0,
                ()=>ShowJournal(3),null,Print.Cup);
            var travel=PictureShortcut(plazaLinks,"TravelPass",4,"시즌 여행첩",Pending(t,Desk.Gift),()=>OpenDesk(Desk.Gift),ShopIcon("ShopChest"),extra:34);
            ShortcutMeter(travel,WatermillArt.Rune(5),Math.Min(70,t.seasonXP)+" / 70");
        }

        void ShortcutMeter(RectTransform artwork,Sprite icon,string progress)
        {
            bool plaza=tab==Page.Expedition;
            var meter=UiKit.Panel("Meter",artwork,plaza?Color.clear:new Color32(19,36,52,218),17);
            Pin(meter.rectTransform,0,plaza?-58:-62,108,plaza?34:31,.5f);
            if(plaza)UiKit.Fill(GuildPostcardGraphic.Make("Braid",meter.transform,Print.GuildTag).rectTransform);
            Badge(meter.transform,icon,-36,0,26,.5f);
            var xp=UiKit.Label("Progress",meter.transform,font,20,Warm,TextAnchor.MiddleCenter);
            Pin(xp.rectTransform,13,0,76,32,.5f);
            xp.text=progress;FitLine(xp,76,32,18);xp.alignByGeometry=true;
        }

        void BuildDeparture(int region)
        {
            var strength=PartyReadout(pages,TopLeft,Vector2.zero,GuildPostcardGraphic.IvoryType);
            float signScale=Mathf.Min(.90f,TitleWidth/(36+strength.sizeDelta.x));
            strength.localScale=Vector3.one*signScale;
            // Keep the brass loops attached to the title as large stats scale down.
            strength.anchoredPosition=new Vector2(HeaderInset-4+signScale*(18+strength.sizeDelta.x*.5f),-41*signScale);
            if(enteringPage)GuildMotion.Enter(strength,Vector2.left*20,.97f,PageDelay,.24f,true);
            var ink=GuildPostcardGraphic.Make("StatBacking",strength,Print.PartyFlag);
            UiKit.Place(ink.rectTransform,Vector2.zero,Vector2.one,new Vector2(-18,-5),new Vector2(18,6));
            ink.transform.SetAsFirstSibling();
            strength.Find("AttackIcon").GetComponent<Image>().color=new Color32(255,216,139,255);
            strength.Find("HealthIcon").GetComponent<Image>().color=new Color32(171,248,229,255);

            var shade=GuildPostcardGraphic.Make("Foreground",pages,Print.Waterline);
            UiKit.Place(shade.rectTransform,Vector2.zero,Vector2.right,Vector2.down*FooterReserve,Vector2.up*323);
            var strip=UiKit.Rect("ExpeditionStrip",pages);
            UiKit.Place(strip,Vector2.zero,Vector2.right,new Vector2(SideMargin,18),new Vector2(-SideMargin,152));
            var destination=UiKit.Panel("DestinationNote",strip,Color.clear,0);
            destinationShortcut=destination.gameObject;
            Anchor(destination.rectTransform,Middle,new Vector2(-166,0),new Vector2(340,110));
            UiKit.Fill(GuildPostcardGraphic.Make("Paper",destination.transform,Print.RouteCard).rectTransform);
            var medal=GuildPostcardGraphic.Make("MapRim",destination.transform,Print.Waypoint);
            Pin(medal.rectTransform,56,0,94,94);
            var mask=UiKit.Panel("Viewport",medal.transform,Color.white,40);
            UiKit.Fill(mask.rectTransform,8);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var photo=UiKit.Rect("Region",mask.transform).gameObject.AddComponent<RawImage>();
            UiKit.Fill(photo.rectTransform);
            photo.texture=destinations[region];
            photo.uvRect=WatermillArt.Cover(photo.texture,1,.58f,.82f);
            photo.raycastTarget=false;
            photo.color=new Color32(208,210,207,255);
            var flag=GuildPostcardGraphic.Make("Flag",medal.transform,Print.RouteFlag);
            Pin(flag.rectTransform,0,-2,60,60,.5f);
            var regionName=LandscapeLabel(destination.transform,"Destination",RaidCodex.Routes[region],57,20,208,28,
                GuildPostcardGraphic.WalnutInk,TextAnchor.MiddleLeft,false);
            FitLine(regionName,208,39,23);
            var record=LandscapeLabel(destination.transform,"Record",$"{region+1}장  ·  {GuildPostcard.Accent(profile.Best(region))}/{GuildPostcard.Goal(RaidCodex.Rounds(region))}   ›",
                57,-22,208,23,new Color32(29,91,90,255),TextAnchor.MiddleLeft,false);
            FitLine(record,208,33,19);
            Click(destination,ShowDestination).targetGraphic=regionName;

            startButton=UiKit.Panel("DepartButton",strip,Color.clear,0);
            Anchor(startButton.rectTransform,Middle,new Vector2(181,0),new Vector2(310,112));
            var label=profile.Trail==null?"원정 시작":"이어하기";
            BrassButton(startButton,label,42,StartExpedition);
            if(enteringPage){
                GuildMotion.Enter(destination.rectTransform,Vector2.down*23,.96f,PageDelay+.05f,.25f,true);
                GuildMotion.Enter(startButton.rectTransform,Vector2.down*26,.92f,PageDelay+.09f,.27f,true);
                GuildMotion.Pulse(flag.rectTransform,.16f,PageDelay+.22f);
            }
        }

        Button BrassButton(Image hit,string caption,int size,UnityAction onClick,bool tap=true)
        {
            var face=GuildPostcardGraphic.Make("Brass",hit.transform,Print.Departure);
            UiKit.Fill(face.rectTransform);
            GuildGlint.Polish(face.rectTransform);
            var title=UiKit.Label("Label",hit.transform,font,size,GuildTheme.BrassInk,TextAnchor.MiddleCenter);
            UiKit.Place(title.rectTransform,Vector2.zero,Vector2.one,new Vector2(51,8),new Vector2(-51,0));
            title.alignByGeometry=true;
            title.text=caption;
            var shine=title.gameObject.AddComponent<Shadow>();
            shine.effectColor=new Color32(255,242,159,255);shine.effectDistance=Vector2.down*2;
            var button=Click(hit,onClick,tap);
            button.targetGraphic=face;
            return button;
        }
    }
}
