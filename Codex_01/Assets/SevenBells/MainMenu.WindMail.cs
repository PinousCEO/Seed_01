using UnityEngine;
using UnityEngine.UI;
using Print = SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        RectTransform dispatchWindow;
        SummonFilm summonFilm;
        static readonly Color MailInk=GuildTheme.Ink, PaperInk=GuildTheme.White;
        static readonly string[] SummonPlaces={"대장간","보석 세공소","펫 부화실"};
        static JourneyFeature SummonGate(int pool)=>pool switch {
            1=>JourneyFeature.Accessories,2=>JourneyFeature.Pets,_=>JourneyFeature.Summon
        };

        void Summon()
        {
            var selected=SummonGate(summonPool);
            bool available=profile.HasAccess(selected);
            var page=UiKit.Rect("SummonDesk",pages);
            UiKit.Fill(page);
            if(!available)ClosedWorkshop(page,selected);
            else
            {
                dispatchWindow=UiKit.Rect("LaunchWindow",page);
                UiKit.Place(dispatchWindow,Vector2.zero,Vector2.one,new Vector2(0,193),Vector2.zero);
                dispatchWindow.gameObject.AddComponent<RectMask2D>();
                summonFilm=UiKit.Rect("SummonLocation",dispatchWindow).gameObject.AddComponent<SummonFilm>();
                UiKit.Fill(summonFilm.rectTransform);
                summonFilm.Bind(summonPool);
            }

            var tabs=UiKit.Panel("SummonPools",page,new Color32(39,51,65,244),9);
            Anchor(tabs.rectTransform,new Vector2(.5f,1),new Vector2(0,-42),new Vector2(530,62));
            for(int i=0;i<PoolNames.Length;i++)
            {
                int pool=i;
                var gate=SummonGate(pool);
                bool active=pool==summonPool,locked=!profile.HasAccess(gate);
                var tab=UiKit.Panel("Pool"+i,tabs.transform,Color.clear,0);
                Anchor(tab.rectTransform,Middle,new Vector2((i-1)*174,0),new Vector2(172,56));
                if(active){
                    var plate=GuildTheme.Inlay(tab.transform,Print.Selected);
                    GuildMotion.Enter(plate.rectTransform,Vector2.zero,.8f,PageDelay,.19f,true);
                }
                if(locked){
                    if(!active){
                        var dim=UiKit.Panel("EntryBlocked",tab.transform,new Color32(11,24,35,230),9);
                        UiKit.Fill(dim.rectTransform);
                    }
                    LockBadge(tab.transform,Middle,new Vector2(-15-11*PoolNames[i].Length,0),1.1f);
                }else{
                    var icon=GuildNavigationEmblem.Make(tab.transform,pool==0?Page.Gear:pool==1?Page.Accessories:Page.Pets);
                    Anchor(icon.rectTransform,Middle,new Vector2(-15-11*PoolNames[i].Length,0),new Vector2(39,39));
                }
                var name=UiKit.Label("PoolName",tab.transform,font,24,active?GuildTheme.Amber:Muted,TextAnchor.MiddleCenter);
                Anchor(name.rectTransform,Middle,new Vector2(22,0),new Vector2(106,46));
                name.text=PoolNames[i];
                Click(tab,()=>{
                    if(summonPool==pool || overlay || leaving || MenuTileWipe.Playing)return;
                    if(!profile.HasAccess(gate))PlayJournal.Update(d=>d.lockedOpens++);
                    summonPool=pool;Refresh();
                });
            }

            if(!available)return;

            int displayedPool=summonPool;
            var desk=UiKit.Panel("SummonActions",page,GuildTheme.Slate,0);
            Anchor(desk.rectTransform,Bottom,new Vector2(0,98),new Vector2(720,196));
            DrawButton(desk.rectTransform,1,-163,false);
            DrawButton(desk.rectTransform,ExpeditionProfile.BundleDraws,163,true);
            if(enteringPage)GuildMotion.Row(desk.rectTransform,2,PageDelay);
            if(profile.Keys<int.MaxValue && RewardedAds.Available(AdPlacement.FreeSummon)){
                var video=UiKit.Rect("RewardedSummon",desk.transform).gameObject.AddComponent<Image>();
                Anchor(video.rectTransform,Middle,new Vector2(0,-60),new Vector2(630,61));video.color=Color.clear;
                var adText=UiKit.Label("Offer",video.transform,font,21,GuildTheme.Amber,TextAnchor.MiddleCenter);
                UiKit.Fill(adText.rectTransform);
                adText.text=(RewardedAds.AdFree?"무료 1회 소환":"광고 보고 1회 소환")+"   ·   "+RewardedAds.Status(AdPlacement.FreeSummon);
                Click(video,()=>RewardedSummon(displayedPool));
            }
            else LandscapeLabel(desk.transform,"Bundle",ExpeditionProfile.BundleDraws+"회 소환 시 희귀 이상 1개 보장",0,-60,630,21,Muted);

            var gesture=Block(page,"LaunchGesture",0,0,1,1,Color.clear);
            UiKit.Place(gesture.rectTransform,Vector2.zero,Vector2.one,new Vector2(0,198),new Vector2(0,-83));
            gesture.raycastTarget=true;
            var swipe=gesture.gameObject.AddComponent<WindMailGesture>();
            swipe.transition=Selectable.Transition.None;swipe.interactable=profile.CanOpen(1);
            swipe.aim=summonFilm.Aim;
            swipe.launch=()=>Pull(1,displayedPool);
            var strip=UiKit.Rect("LaunchCaption",gesture.transform);
            Anchor(strip,Bottom,new Vector2(0,37),new Vector2(720,74));
            LandscapeLabel(strip,"Place",SummonPlaces[summonPool],-176,0,286,30,PaperInk,TextAnchor.MiddleLeft);
            LandscapeLabel(strip,"Hint",swipe.interactable?"위로 밀어 1회 소환":$"{GuildIcons.LowKeys} {ExpeditionProfile.SummonCost(1)-profile.Keys} 부족",162,0,314,21,PaperInk,TextAnchor.MiddleRight);

            var rail=UiKit.Rect("Extras",page);
            UiKit.Place(rail,Vector2.zero,Vector2.one,Vector2.up*198,Vector2.down*83);
            PictureShortcut(rail,"SummonDetails",0,"소환 확률",0,OpenSummonDetails,null,Print.Guide);
            if(summonPool!=2){
                int draws=profile.Town.draws-profile.Town.wishes*50;
                var slot=PictureShortcut(rail,"WishList",1,draws>=50?"장비 선택":"선택 보상",draws/50,
                    ()=>OpenDesk(Desk.Wishes),ShopIcon("ShopChest"),extra:34);
                ShortcutMeter(slot,ShopIcon("ShopKey"),Mathf.Min(draws,50)+" / 50");
            }
        }

        void RewardedSummon(int pool)
        {
            bool Unlocked()=>profile.HasAccess(JourneyFeature.Summon) && profile.HasAccess(SummonGate(pool));
            if(tab!=Page.Summon || pool!=summonPool || overlay || leaving || MenuTileWipe.Playing || !Unlocked() || profile.Keys==int.MaxValue)return;
            RewardedAds.Show(AdPlacement.FreeSummon,()=>{
                if(!this || !Unlocked())return;
                profile.Award(ExpeditionProfile.SummonCost(1));
                PlayJournal.Update(d=>d.adSummons++);
                if(tab==Page.Summon && pool==summonPool && !leaving && !overlay && !MenuTileWipe.Playing)Pull(1,pool);
                else RefreshWallet();
            });
        }

        void DrawButton(RectTransform actions,int count,float x,bool primary)
        {
            int pool=summonPool;
            bool ready=profile.CanOpen(count);
            bool gold=ready && (primary || !profile.CanOpen(ExpeditionProfile.BundleDraws));
            var face=UiKit.Panel("Summon"+count,actions,Color.clear,0);
            var finish=GuildTheme.Inlay(face.transform,gold?Print.Primary:Print.Slate);
            Color ink=gold?GuildTheme.BrassInk:ready?GuildTheme.White:GuildTheme.Muted;
            Anchor(face.rectTransform,Middle,new Vector2(x,31),new Vector2(310,95));
            var title=UiKit.Label("DrawCount",face.transform,font,28,ink,TextAnchor.MiddleCenter);
            Anchor(title.rectTransform,Middle,new Vector2(-49,3),new Vector2(163,49));
            title.text=count+"회 소환";
            var key=Exhibit(face.transform,"DrawKey",ShopIcon("ShopKey"),61,3,44);
            if(!ready)GuildIcons.MarkShort(key.rectTransform,44);
            var cost=UiKit.Label("Cost",face.transform,font,25,ready?ink:GuildIcons.ShortLight,TextAnchor.MiddleCenter);
            Anchor(cost.rectTransform,Middle,new Vector2(111,3),new Vector2(46,44));
            cost.text=ExpeditionProfile.SummonCost(count).ToString();
            if(gold)GuildGlint.Polish(finish.rectTransform,1.15f);
            var draw=Click(face,()=>Pull(count,pool));draw.targetGraphic=finish;draw.interactable=ready;
        }
    }
}
