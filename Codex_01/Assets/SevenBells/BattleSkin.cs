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
            WatermillArt.Lettering(hp.value);
            var strip=hp.transform.parent.GetComponent<Image>();
            var notice=game.message.transform.parent.GetComponent<Image>();
            strip.color=Color.clear;notice.color=Color.clear;
            foreach(var edge in new[]{"TopGilt","BottomGilt"})
            {
                var prior=strip.transform.Find(edge);if(prior)prior.gameObject.SetActive(false);
            }
            var bridge=UiKit.Rect("GateCrossbeam",strip.transform).gameObject.AddComponent<Image>();
            bridge.sprite=WatermillArt.Get("crossbeam");bridge.raycastTarget=false;
            bridge.type=Image.Type.Sliced;bridge.pixelsPerUnitMultiplier=4.2f;
            UiKit.Place(bridge.rectTransform,Vector2.zero,Vector2.one,new Vector2(-13,-1),new Vector2(13,1));
            bridge.transform.SetAsFirstSibling();
            UiKit.Place((RectTransform)hp.transform,Vector2.zero,new Vector2(.29f,1),new Vector2(18,0),Vector2.zero);
            var hpLabel=hp.transform.Find("HealthLabel");if(hpLabel)hpLabel.gameObject.SetActive(false);
            var heart=hp.transform.Find("LifeHeart");
            if(heart)
            {
                var image=UiKit.Rect("RubyHeart",heart.parent).gameObject.AddComponent<Image>();
                image.sprite=Resources.Load<Sprite>("UiArt/icon_heart");image.preserveAspect=true;image.raycastTarget=false;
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
            meter.anchorMin=meter.anchorMax=new Vector2(1,.5f);meter.sizeDelta=new Vector2(138,46);meter.anchoredPosition=new Vector2(-73,-1);
            var pause=(RectTransform)game.hud.pause.transform;
            pause.pivot=new Vector2(1,.5f);pause.anchorMin=pause.anchorMax=new Vector2(1,.5f);
            pause.sizeDelta=new Vector2(52,50);pause.anchoredPosition=new Vector2(-14,-1);
            var log=game.message;log.color=WatermillArt.Cream;log.resizeTextForBestFit=true;
            log.horizontalOverflow=HorizontalWrapMode.Wrap;log.verticalOverflow=VerticalWrapMode.Truncate;
            log.resizeTextMaxSize=21;log.resizeTextMinSize=15;log.alignment=TextAnchor.MiddleCenter;
            UiKit.Place(log.rectTransform,new Vector2(.29f,0),new Vector2(1,1),new Vector2(6,7),new Vector2(-219,-9));
            WatermillArt.Lettering(log);
            var pin=(RectTransform)game.threadButton.transform;
            pin.anchorMin=pin.anchorMax=new Vector2(.29f,.5f);pin.pivot=new Vector2(0,.5f);
            pin.anchoredPosition=new Vector2(5,0);pin.sizeDelta=new Vector2(88,42);
            game.progression.fill.GetComponent<Image>().color=WatermillArt.Gold;
            WatermillArt.Lettering(game.roomTitle);
        }

        internal static void Control(Button button,bool primary=false)
        {
            if(!button || !(button.targetGraphic is Image face))return;
            WatermillArt.Plate(face,primary?"brass":"enamel");
            var label=button.GetComponentInChildren<Text>(true);
            if(label)label.color=primary?new Color32(73,43,19,255):WatermillArt.Cream;
        }

        static void StyleMenus(SevenBellsGame game)
        {
            foreach(Transform panel in game.hud.menu.transform)
            {
                var image=panel.GetComponent<Image>();
                if(image)WatermillArt.Plate(image,"slate");
                var fold=panel.Find("FoldedCover");if(fold)WatermillArt.Plate(fold.GetComponent<Image>(),"enamel");
                foreach(var t in panel.GetComponentsInChildren<Text>(true))t.color=WatermillArt.Cream;
                foreach(var button in panel.GetComponentsInChildren<Button>(true))Control(button,button==game.hud.resume);
            }
            game.hud.menu.GetComponent<Image>().color=new Color(.025f,.105f,.115f,.78f);
            game.progression.Style();
            Control(game.threadButton);
        }

        // Offered once per expedition when the gate falls. The reward is stated before the ad.
        public static void ReviveOffer(SevenBellsGame game,System.Action revive,System.Action giveUp)
        {
            var root=UiKit.Rect("ReviveOffer",game.hud.safeContent);UiKit.Fill(root);
            var shade=root.gameObject.AddComponent<Image>();shade.color=new Color(.02f,.06f,.08f,.84f);shade.raycastTarget=true;
            var frame=WatermillArt.Plate(UiKit.Panel("Offer",root,Color.white),"slate");
            frame.rectTransform.sizeDelta=new Vector2(625,430);
            var font=game.roomTitle.font;
            Text Line(string name,string value,int size,float y,Color color)
            {
                var t=UiKit.Label(name,frame.transform,font,size,color,TextAnchor.MiddleCenter);
                t.rectTransform.sizeDelta=new Vector2(568,80);t.rectTransform.anchoredPosition=Vector2.up*y;t.text=value;return t;
            }
            Line("Title","성문이 무너졌습니다",42,140,WatermillArt.Gold);
            Line("Reward",$"광고를 보면 성문 체력 {RewardedAds.ReviveHealthPercent}%와 보호막으로 이어서 싸웁니다",22,72,WatermillArt.Cream);
            Line("Limit","원정당 1회  ·  "+RewardedAds.TodayLabel(AdPlacement.Revive),19,30,WatermillArt.Cream);
            Button Plate(string name,string copy,string art,float y,Color ink)
            {
                var face=WatermillArt.Plate(UiKit.Panel(name,frame.transform,Color.white),art);
                face.rectTransform.sizeDelta=new Vector2(400,78);face.rectTransform.anchoredPosition=Vector2.up*y;face.raycastTarget=true;
                var button=face.gameObject.AddComponent<Button>();button.targetGraphic=face;
                var text=UiKit.Label("Copy",face.transform,font,28,ink,TextAnchor.MiddleCenter);UiKit.Fill(text.rectTransform);text.text=copy;
                return button;
            }
            var watch=Plate("WatchAdRevive","광고 보고 부활","brass",-56,new Color32(70,41,19,255));
            var leave=Plate("DeclineRevive","포기하고 결과 보기","slate",-146,WatermillArt.Cream);
            watch.onClick.AddListener(()=>RewardedAds.Show(AdPlacement.Revive,()=>{Object.Destroy(root.gameObject);revive();}));
            leave.onClick.AddListener(()=>{Object.Destroy(root.gameObject);giveUp();});
        }

        public static void Result(SevenBellsGame game,bool firstClear)
        {
            GameSfx.Play(game.Battle.victory ? "Board/victory" : "Board/retreat", .85f, priority: 100);
            var root=UiKit.Rect("ExpeditionResult",game.hud.safeContent);UiKit.Fill(root);
            var bg=root.gameObject.AddComponent<Image>();
            bg.sprite=WatermillArt.Get("home");bg.raycastTarget=true;
            var frame=WatermillArt.Plate(UiKit.Panel("Return",root,Color.white),"slate");
            var b=game.Battle;var font=game.roomTitle.font;
            int accessory=firstClear?ExpeditionProfile.FirstClearAccessory(b.Region):-1;
            bool haul=game.CanDoubleHaul;
            frame.rectTransform.sizeDelta=new Vector2(625,(firstClear?(accessory>=0?615:550):380)+(haul?200:0));
            Text Line(string name,string value,int size,float y,Color color)
            {
                var t=UiKit.Label(name,frame.transform,font,size,color,TextAnchor.MiddleCenter);
                t.rectTransform.sizeDelta=new Vector2(568,80);t.rectTransform.anchoredPosition=Vector2.up*y;t.text=value;return t;
            }
            float shift=firstClear?86:0;
            Line("Region",b.Location+"   ·   "+b.room+"라운드",23,133+shift,WatermillArt.Cream);
            Line("Result",b.victory?"원정 돌파":"원정 종료",46,71+shift,WatermillArt.Gold);
            string bonus=!b.victory || b.Dungeon==0?"":"  ·  "+(b.InBelfry?(game.BelfryPaid?Belfry.Loot(b.BelfryStage,b.BelfryOaths):"보상 횟수 없음"):ExpeditionProfile.DungeonLoot(b.Dungeon,b.Region)+(b.VaultBonus>0?" + "+b.VaultBonus:""));
            Line("Record",$"레벨 {b.Level}   ·   처치 {b.kills}   ·   증강 {b.cards.Count}"+bonus,23,-7+shift,WatermillArt.Cream);
            if(firstClear)
            {
                var unlocked=AugmentUnlocks.AtChapter(b.Region+1);
                Line("UnlockTitle",$"새 증강 {unlocked.Count}종 · 다음 원정부터 등장",25,14,WatermillArt.Gold);
                float width=560f/unlocked.Count;
                for(int i=0;i<unlocked.Count;i++)
                {
                    int card=unlocked[i];
                    float x=(i+.5f)*width-280f;
                    var image=UiKit.Rect("UnlockedCard"+card,frame.transform).gameObject.AddComponent<Image>();
                    image.sprite=game.progression.IconFor(card);image.preserveAspect=true;image.raycastTarget=false;
                    image.rectTransform.sizeDelta=Vector2.one*62;image.rectTransform.anchoredPosition=new Vector2(x,-52);
                    var label=Line("CardName",BellCodex.Names[card],18,-113,WatermillArt.Cream);
                    label.rectTransform.sizeDelta=new Vector2(width-4,54);label.rectTransform.anchoredPosition=new Vector2(x,-110);
                }
                if(accessory>=0)
                {
                    var reward=Line("FirstClearGear",EquipmentCodex.Name(accessory)+" 획득",23,-160,WatermillArt.Gold);
                    const float iconSize=42, gap=8;
                    float labelWidth=Mathf.Min(510,reward.preferredWidth+4);
                    reward.rectTransform.sizeDelta=new Vector2(labelWidth,48);
                    reward.rectTransform.anchoredPosition=new Vector2((iconSize+gap)*.5f,-160);
                    var icon=UiKit.Rect("FirstClearGearIcon",frame.transform).gameObject.AddComponent<Image>();
                    icon.sprite=game.progression.EquipmentIcon(accessory);icon.preserveAspect=true;icon.raycastTarget=false;
                    icon.rectTransform.sizeDelta=Vector2.one*iconSize;
                    icon.rectTransform.anchoredPosition=new Vector2(-(labelWidth+gap)*.5f,-160);
                }
            }
            var face=WatermillArt.Plate(UiKit.Panel("ReturnToTown",frame.transform,Color.white),"brass");
            face.rectTransform.sizeDelta=new Vector2(360,80);face.rectTransform.anchoredPosition=Vector2.down*(104+shift+(accessory>=0?49:0));face.raycastTarget=true;
            var button=face.gameObject.AddComponent<Button>();button.targetGraphic=face;button.onClick.AddListener(game.ReturnToTown);
            var text=UiKit.Label("Return",face.transform,font,30,new Color32(70,41,19,255),TextAnchor.MiddleCenter);
            UiKit.Fill(text.rectTransform);text.text="원정 본부로";
            if(!haul)return;
            // Optional: watch an ad to receive this expedition's supplies a second time.
            var ad=WatermillArt.Plate(UiKit.Panel("WatchAdDoubleHaul",frame.transform,Color.white),"brass");
            ad.rectTransform.sizeDelta=new Vector2(520,92);ad.rectTransform.anchoredPosition=face.rectTransform.anchoredPosition+Vector2.down*98;ad.raycastTarget=true;
            var adButton=ad.gameObject.AddComponent<Button>();adButton.targetGraphic=ad;
            var adTitle=UiKit.Label("Offer",ad.transform,font,25,new Color32(70,41,19,255),TextAnchor.MiddleCenter);
            adTitle.rectTransform.sizeDelta=new Vector2(500,40);adTitle.rectTransform.anchoredPosition=Vector2.up*17;adTitle.text="광고 보고 원정 보상 한 번 더";
            var adDetail=UiKit.Label("Reward",ad.transform,font,19,new Color32(70,41,19,255),TextAnchor.MiddleCenter);
            adDetail.rectTransform.sizeDelta=new Vector2(500,34);adDetail.rectTransform.anchoredPosition=Vector2.down*19;adDetail.text=game.HaulText;
            adButton.onClick.AddListener(()=>RewardedAds.Show(AdPlacement.DoubleReward,()=>{
                game.ClaimDoubleHaul();
                adButton.interactable=false;adTitle.text="추가 보상을 받았습니다";
                GameSfx.Play("Interface/purchase", .68f, priority: 139);
            }));
        }
    }
}
