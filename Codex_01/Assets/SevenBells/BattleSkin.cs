using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public static class BattleSkin
    {
        public static void Apply(SevenBellsGame game)
        {
            if (!game.watermill)
            {
                var board = (RectTransform)game.tiles[0].transform.parent;
                game.watermill = board.gameObject.AddComponent<WatermillBoard>();
                game.watermill.Build(game);
                var inset=board.Find("Board inset");if(inset)inset.gameObject.SetActive(false);
                var baseImage=board.GetComponent<Image>();
                if(baseImage)baseImage.color=Color.clear;
                foreach(var tile in game.tiles)tile.color=Color.clear;
                foreach(var rune in game.runeIcons)
                {
                    rune.color=Color.clear;
                    var socket=rune.transform.parent.GetComponent<Image>();
                    if(socket)socket.color=Color.clear;
                }
                var runes=new Sprite[5];
                for(int i=0;i<runes.Length;i++)runes[i]=WatermillArt.Rune(i);
                game.runeArt=runes; game.essenceArt=runes; game.wildStar=WatermillArt.Rune(5);
                StyleHealth(game);
                StyleMenus(game);
            }
            game.watermill.SetRegion(game.Battle.Scenery);
            game.watermill.SetNight(game.Battle.Night);
            game.Render();
        }

        internal static void StyleHeader(SevenBellsGame game,RectTransform header)
        {
            float height=game.hud.HeaderDepth;
            UiKit.Place(header,Vector2.up,Vector2.one,new Vector2(0,-height),Vector2.zero);
            var background=header.gameObject.AddComponent<Image>();
            background.color=GuildTheme.Slate;background.raycastTarget=false;
            var fade=header.Find("CenterCaptionFade");
            if(fade)fade.gameObject.SetActive(false);

            void Caption(Text label,Vector2 low,Vector2 high,Vector2 from,Vector2 to,int size,Color tint,TextAnchor alignment)
            {
                label.rectTransform.SetParent(header,false);
                UiKit.Place(label.rectTransform,low,high,from,to);
                label.font=UiKit.SemiBold;label.fontStyle=FontStyle.Normal;label.color=tint;
                label.alignment=alignment;label.fontSize=size;label.resizeTextForBestFit=true;
                label.resizeTextMinSize=size-4;label.resizeTextMaxSize=size;
                label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;
                foreach(var shadow in label.GetComponents<Shadow>())shadow.enabled=false;
            }
            Caption(game.roomTitle,new Vector2(0,.40f),Vector2.one,new Vector2(24,0),new Vector2(-159,-2),32,GuildTheme.White,TextAnchor.MiddleLeft);
            Caption(game.hud.chapter,Vector2.zero,new Vector2(1,.46f),new Vector2(24,4),new Vector2(-159,0),21,GuildTheme.Muted,TextAnchor.MiddleLeft);
            Caption(game.gate,Vector2.right,Vector2.one,new Vector2(-152,0),new Vector2(-80,0),24,GuildTheme.White,TextAnchor.MiddleCenter);
            var pause=game.hud.pause;
            var button=(RectTransform)pause.transform;
            button.SetParent(header,false);
            UiKit.Place(button,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-70,-27),new Vector2(-16,27));
            pause.targetGraphic=GuildTheme.Surface(pause.GetComponent<Image>(),GuildTheme.Tile);
            var edge=UiKit.Rect("HeaderEdge",header).gameObject.AddComponent<Image>();
            edge.color=GuildTheme.Rule;edge.raycastTarget=false;
            UiKit.Place(edge.rectTransform,Vector2.zero,Vector2.right,Vector2.zero,Vector2.up);
        }

        internal const int HealthHeight=22;
        // Allow for the 3 px bezel on each rail and 2 px trim on the strip.
        const int GaugeGap=12, ExperienceHeight=14;
        const int SideInset=10, LegendWidth=90, LegendGap=8;
        internal const int GaugeStripHeight=HealthHeight+ExperienceHeight+3*GaugeGap;

        static void GaugeLegend(RectTransform parent, BellArt.Part symbol, string caption, Text value)
        {
            bool health=symbol==BellArt.Part.Heart;
            var icon=BellArt.Make(parent,symbol,caption+"Icon");
            var iconSize=health ? new Vector2(40,26) : new Vector2(24,22);
            float centerY=health ? -GaugeGap-HealthHeight*.5f : GaugeGap+ExperienceHeight*.5f-GaugeStripHeight;
            var center=new Vector2(20,centerY);
            UiKit.Place(icon.rectTransform,Vector2.up,Vector2.up,center-iconSize*.5f,center+iconSize*.5f);
            var tint=health ? new Color32(255,217,183,255) : new Color32(135,244,223,255);
            var label=UiKit.Label(caption+"Label",parent,UiKit.SemiBold,19,tint,TextAnchor.MiddleCenter);
            label.text=caption;
            label.alignByGeometry=true;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            UiKit.Place(label.rectTransform,Vector2.up,Vector2.up,new Vector2(42,centerY-12),new Vector2(LegendWidth-LegendGap,centerY+12));

            // Mirror the legend on the right so changing values never move the tracks.
            var number=value.rectTransform;
            number.SetParent(parent,false);
            number.pivot=Vector2.one*.5f;
            UiKit.Place(number,Vector2.one,Vector2.one,new Vector2(LegendGap-LegendWidth,centerY-16),new Vector2(0,centerY+16));
            value.font=UiKit.SemiBold;
            value.fontStyle=FontStyle.Normal;
            value.fontSize=value.resizeTextMaxSize=21;
            value.resizeTextMinSize=12;
            value.resizeTextForBestFit=true;
            value.supportRichText=true;
            value.color=health ? GuildTheme.White : new Color32(159,250,232,255);
            value.alignment=TextAnchor.MiddleCenter;
            value.alignByGeometry=true;
            value.horizontalOverflow=HorizontalWrapMode.Wrap;
            value.verticalOverflow=VerticalWrapMode.Truncate;
            value.raycastTarget=false;
        }

        static void StyleHealth(SevenBellsGame game)
        {
            var hp=game.gateHealth;
            var strip=hp.transform.parent.GetComponent<Image>();
            BattleGaugeArt.Backing(strip);
            foreach(var edge in new[]{"TopGilt","BottomGilt"})
                strip.transform.Find(edge)?.gameObject.SetActive(false);

            var sideInset=Vector2.right*SideInset;
            UiKit.Place((RectTransform)hp.transform,Vector2.zero,Vector2.one,sideInset,-sideInset);
            foreach(var id in new[]{"Shadow","GiltFrame","NavyBacking","TopEdge","HealthLabel","LifeHeart"})
                hp.transform.Find(id)?.gameObject.SetActive(false);
            hp.feedback.gameObject.SetActive(false);

            void Round(Image image,int radius,Color tint)
            {
                image.sprite=UiKit.Rounded(radius);
                image.type=Image.Type.Sliced;
                image.color=tint;
                image.raycastTarget=false;
            }
            var rail=(RectTransform)hp.fill.parent;
            UiKit.Place(rail,Vector2.up,Vector2.one,new Vector2(LegendWidth,-GaugeGap-HealthHeight),new Vector2(-LegendWidth,-GaugeGap));
            GaugeLegend((RectTransform)hp.transform,BellArt.Part.Heart,"HP",hp.value);
            Round(rail.GetComponent<Image>(),HealthHeight/2,new Color32(50,23,41,255));
            foreach(Transform child in rail)
                if(child!=hp.fill && child!=hp.trail)child.gameObject.SetActive(false);
            foreach(Transform child in hp.fill)child.gameObject.SetActive(false);
            hp.trail.offsetMin=hp.trail.offsetMax=Vector2.zero;
            hp.fill.offsetMin=hp.fill.offsetMax=Vector2.zero;
            Round(hp.trail.GetComponent<Image>(),HealthHeight/2,new Color32(255,190,96,255));
            Round(hp.bar,HealthHeight/2,hp.bar.color);
            BattleGaugeArt.Dress(rail,hp.fill,HealthHeight,true);
            hp.shieldRim=UiKit.Panel("ShieldRim",rail,Color.white,HealthHeight/2,3);
            UiKit.Fill(hp.shieldRim.rectTransform);
            hp.shieldRim.enabled=false;
            hp.BuildShieldBadge(rail);

            // Keep the original augment button easy to tap even though the XP line is thin.
            var xp=game.progression;
            var meter=xp.meter;
            meter.pivot=new Vector2(.5f,.5f);
            UiKit.Place(meter,Vector2.zero,Vector2.one,sideInset,-sideInset);
            xp.inspectAugments.targetGraphic=meter.GetComponent<Image>();
            xp.level.gameObject.SetActive(false);
            meter.Find("OwnedAugments").gameObject.SetActive(false);
            var xpTrack=(RectTransform)xp.fill.parent;
            UiKit.Place(xpTrack,Vector2.zero,Vector2.right,new Vector2(LegendWidth,GaugeGap),new Vector2(-LegendWidth,GaugeGap+ExperienceHeight));
            GaugeLegend(meter,BellArt.Part.Star,"EXP",xp.experience);
            Round(xpTrack.GetComponent<Image>(),ExperienceHeight/2,new Color32(9,48,58,255));
            Round(xp.fill.GetComponent<Image>(),ExperienceHeight/2,new Color32(21,218,183,255));
            BattleGaugeArt.Dress(xpTrack,xp.fill,ExperienceHeight,false);

            // Transient match hints and combos float above the gauges, outside the strip.
            var log=game.message;
            var notice=log.transform.parent.GetComponent<Image>();
            notice.color=Color.clear;notice.raycastTarget=false;
            UiKit.Place(notice.rectTransform,Vector2.up,Vector2.one,Vector2.zero,new Vector2(0,44));
            log.color=GuildTheme.White;log.font=UiKit.SemiBold;log.resizeTextForBestFit=true;
            log.horizontalOverflow=HorizontalWrapMode.Wrap;log.verticalOverflow=VerticalWrapMode.Truncate;
            log.resizeTextMaxSize=25;log.resizeTextMinSize=18;log.alignment=TextAnchor.MiddleCenter;
            UiKit.Place(log.rectTransform,Vector2.zero,Vector2.one,new Vector2(164,0),new Vector2(-164,0));
            WatermillArt.Lettering(log);

            var pin=(RectTransform)game.threadButton.transform;
            pin.SetParent(game.roomTitle.transform.parent,false);
            UiKit.Place(pin,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-254,-27),new Vector2(-162,27));
            game.roomTitle.color=GuildTheme.White;
        }

        internal static void Control(Button button,bool primary=false)
        {
            if(!button || !(button.targetGraphic is Image face))return;
            GuildTheme.Surface(face,primary?GuildTheme.Berry:GuildTheme.Tile);
            var label=button.GetComponentInChildren<Text>(true);
            if(label)label.color=GuildTheme.White;
        }

        internal static ScrollRect ScrollRules(Text text)
        {
            var area=UiKit.Rect("RoundRules",text.transform.parent);
            UiKit.Fill(area);
            area.gameObject.AddComponent<Image>().color=Color.clear;
            var view=UiKit.Rect("Viewport",area);
            UiKit.Place(view,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-16,0));
            view.gameObject.AddComponent<RectMask2D>();
            var content=text.rectTransform;
            content.SetParent(view,false);content.pivot=new Vector2(.5f,1);
            UiKit.Place(content,Vector2.up,Vector2.one,Vector2.zero,Vector2.zero);
            text.alignment=TextAnchor.UpperLeft;text.resizeTextForBestFit=false;text.fontSize=21;
            text.lineSpacing=1.06f;text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;

            var rail=UiKit.Panel("ScrollTrack",area,new Color32(224,211,187,255),3);
            UiKit.Place(rail.rectTransform,Vector2.right,Vector2.one,new Vector2(-5,0),Vector2.zero);
            var thumb=UiKit.Panel("Thumb",rail.transform,GuildPostcard.Jade,3);
            UiKit.Fill(thumb.rectTransform);
            var bar=rail.gameObject.AddComponent<Scrollbar>();
            bar.direction=Scrollbar.Direction.BottomToTop;bar.handleRect=thumb.rectTransform;bar.targetGraphic=thumb;
            rail.raycastTarget=true;
            var scroll=area.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=view;scroll.content=content;scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
            scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        static void StyleMenus(SevenBellsGame game)
        {
            game.progression.Style();
            Control(game.threadButton);
        }

        public static void ReviveOffer(SevenBellsGame game, System.Action revive, System.Action giveUp) =>
            ExpeditionResultView.OfferRevive(game, revive, giveUp);

        public static void Result(SevenBellsGame game,bool firstClear)
        {
            GuildMusic.Result(game.Battle.victory);
            GameSfx.Play(game.Battle.victory ? "Board/victory" : "Board/retreat", .85f, priority: 100);
            ExpeditionResultView.Show(game, firstClear);
        }
    }
}
