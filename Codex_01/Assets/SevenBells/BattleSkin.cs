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

        static void StyleHealth(SevenBellsGame game)
        {
            var hp=game.gateHealth;
            var rail=(RectTransform)hp.fill.parent;
            var track=rail.GetComponent<Image>();
            if(!track)track=rail.gameObject.AddComponent<Image>();
            track.sprite=UiKit.Rounded(8);track.type=Image.Type.Sliced;track.color=new Color32(17,35,36,255);
            UiKit.Place(rail,new Vector2(.65f,.5f),new Vector2(1,.5f),new Vector2(0,-7),new Vector2(-1,7));
            foreach(var bar in new[]{hp.trail,hp.fill})
            {
                bar.offsetMin+=new Vector2(2,3);bar.offsetMax-=new Vector2(0,3);
                var image=bar.GetComponent<Image>();image.sprite=UiKit.Rounded(6);image.type=Image.Type.Sliced;
            }
            foreach(var etching in hp.fill.GetComponentsInChildren<VitalInk>(true))etching.enabled=false;
            hp.trail.GetComponent<Image>().color=new Color32(255,213,123,255);
            foreach(Transform c in rail)if(c.name=="RubySetting" || c.name=="HealthTicks")c.gameObject.SetActive(false);
            hp.value.color=GuildTheme.White;
            var strip=hp.transform.parent.GetComponent<Image>();
            var notice=game.message.transform.parent.GetComponent<Image>();
            GuildTheme.Surface(strip,GuildTheme.Slate,0);notice.color=Color.clear;
            foreach(var edge in new[]{"TopGilt","BottomGilt"})
            {
                var prior=strip.transform.Find(edge);if(prior)prior.gameObject.SetActive(false);
            }
            var line=UiKit.Panel("RailEdge",strip.transform,GuildTheme.Rule,0);
            UiKit.Place(line.rectTransform,Vector2.up,Vector2.one,new Vector2(0,-1),Vector2.zero);
            UiKit.Place((RectTransform)hp.transform,Vector2.zero,new Vector2(.29f,1),new Vector2(18,0),Vector2.zero);
            var hpLabel=hp.transform.Find("HealthLabel");if(hpLabel)hpLabel.gameObject.SetActive(false);
            var heart=hp.transform.Find("LifeHeart");
            if(heart)
            {
                var image=UiKit.Rect("GateIcon",heart.parent).gameObject.AddComponent<Image>();
                image.sprite=WatermillArt.Get("GuildUI/Gate");image.preserveAspect=true;image.raycastTarget=false;
                UiKit.Place(image.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(3,-13),new Vector2(32,16));
                heart.gameObject.SetActive(false);
            }
            var value=hp.value.rectTransform;value.anchorMin=new Vector2(.15f,.5f);value.anchorMax=new Vector2(.64f,.5f);
            value.pivot=new Vector2(.5f,.5f);value.sizeDelta=new Vector2(0,27);value.anchoredPosition=Vector2.zero;
            hp.value.alignment=TextAnchor.MiddleCenter;hp.value.resizeTextForBestFit=true;hp.value.resizeTextMinSize=16;hp.value.resizeTextMaxSize=23;
            hp.value.horizontalOverflow=HorizontalWrapMode.Overflow;hp.value.verticalOverflow=VerticalWrapMode.Truncate;
            foreach(var info in new[]{hp.feedback,hp.shieldValue})
            {
                UiKit.Place(info.rectTransform,new Vector2(.13f,.5f),new Vector2(.67f,.5f),new Vector2(0,-21),new Vector2(0,-1));
                info.alignment=TextAnchor.MiddleCenter;info.fontSize=15;info.resizeTextForBestFit=true;info.resizeTextMinSize=12;info.resizeTextMaxSize=16;
            }
            UiKit.Fill(notice.rectTransform);
            var meter=game.progression.meter;meter.pivot=new Vector2(1,.5f);
            meter.anchorMin=meter.anchorMax=new Vector2(1,.5f);meter.sizeDelta=new Vector2(138,46);meter.anchoredPosition=new Vector2(-15,-1);
            var log=game.message;log.color=GuildTheme.White;log.font=UiKit.SemiBold;log.resizeTextForBestFit=true;
            log.horizontalOverflow=HorizontalWrapMode.Wrap;log.verticalOverflow=VerticalWrapMode.Truncate;
            log.resizeTextMaxSize=25;log.resizeTextMinSize=18;log.alignment=TextAnchor.MiddleCenter;
            UiKit.Place(log.rectTransform,new Vector2(.29f,0),new Vector2(1,1),new Vector2(6,2),new Vector2(-161,-3));

            var pin=(RectTransform)game.threadButton.transform;
            pin.anchorMin=pin.anchorMax=new Vector2(.29f,.5f);pin.pivot=new Vector2(0,.5f);
            pin.anchoredPosition=new Vector2(5,0);pin.sizeDelta=new Vector2(88,42);
            game.progression.fill.GetComponent<Image>().color=WatermillArt.Gold;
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
