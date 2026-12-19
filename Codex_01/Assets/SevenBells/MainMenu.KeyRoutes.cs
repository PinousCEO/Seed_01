using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        // Keep the origin across a trip's retries and consume it on return to the menu.
        static bool fromKeyRoutes;

        Image DungeonFrame(RectTransform list,string id,int row,bool selected,
            out RectTransform card,out RectTransform art,out RectTransform footer)
        {
            var border=UiKit.Panel(id,list,selected?GuildTheme.Amber:HallGreen,12);
            FromTop(border.rectTransform,0,0,row*(CardHeight+CardGap),CardHeight);
            card=UiKit.Panel("Card",border.transform,HallPaper,10).rectTransform;
            UiKit.Fill(card,2);
            card.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            art=UiKit.Rect("Banner",card);
            UiKit.Place(art,Vector2.zero,Vector2.one,new Vector2(0,56),Vector2.zero);
            footer=UiKit.Rect("CardFoot",card);
            UiKit.Place(footer,Vector2.zero,Vector2.right,Vector2.zero,new Vector2(0,56));
            GuildMotion.Enter(border.rectTransform,new Vector2(26,-7),.993f,PageDelay+row*.034f,.22f,true);
            return border;
        }

        void DungeonTag(RectTransform footer,string caption)
        {
            var tag=UiKit.Panel("Challenge",footer,Color.clear,0);
            Anchor(tag.rectTransform,new Vector2(1,.5f),new Vector2(-73,0),new Vector2(120,43));
            GuildTheme.Inlay(tag.transform,GuildPostcardGraphic.Print.Primary);
            var words=HallLabel("Caption",tag.transform,caption,22,GuildTheme.BrassInk,TextAnchor.MiddleCenter);
            words.alignByGeometry=true;
            UiKit.Fill(words.rectTransform);
        }

        // These share the special challenges' progress and rewards. They have no sweep or dungeon stage record.
        void KeyRoutes(RectTransform list,ref int count)
        {
            var town=profile.Town;
            int day=town.day,floor=town.NextFloor;
            var cache=BellBattle.TreasureRoute(day);
            bool claimed=town.treasure!=0,complete=town.tower>=BellBattle.Summit;
            int milestone=5*((floor+4)/5);

            Entry(count++,Trip.Cache,"KeyCache","오늘의 보물길",DungeonChallenge.Name(cache.mode)+"  "+cache.stage+"단계",
                claimed?$"{GuildIcons.Keys} 오늘 보상 수령 완료":$"오늘 첫 완주   {GuildIcons.Keys} +1  ·  {GuildIcons.Star} +3",claimed);
            Entry(count++,Trip.Tower,"KeyTower","나선탑",floor+"층  ·  "+BellBattle.Trials[(floor-1)%5],
                complete?$"{GuildIcons.Keys} 정상 보상 수령 완료":$"{milestone}층 첫 돌파   {GuildIcons.Keys} +1",complete);

            void Entry(int row,Trip trip,string id,string title,string rule,string reward,bool practice)
            {
                var border=DungeonFrame(list,id,row,false,out var card,out var art,out var footer);
                if(trip==Trip.Cache)PaintDestination(art,cache.mode,false);
                else PaintTower(art,(floor-1)/5);

                var amount=HallLabel("KeyReward",footer,reward,23,practice?HallMuted:MapInk);
                UiKit.Place(amount.rectTransform,Vector2.zero,Vector2.one,new Vector2(22,0),new Vector2(-157,0));
                RectTransform caption=null;
                if(profile.TripGate(trip) is JourneyFeature gate && !profile.HasAccess(gate))
                    caption=CoverLocked(card,gate,title);
                else
                {
                    var name=HallLabel("DestinationName",art,title,37,Cream);
                    UiKit.Place(name.rectTransform,Vector2.zero,new Vector2(.7f,1),new Vector2(22,32),Vector2.zero);
                    var sub=HallLabel("TripRule",art,rule,22,GuildTheme.Amber);
                    UiKit.Place(sub.rectTransform,Vector2.zero,new Vector2(.7f,.5f),new Vector2(23,0),new Vector2(0,-8));
                    DungeonTag(footer,practice?"연습":"바로 도전");
                }
                Click(border,()=>{
                    if(leaving || overlay || MenuTileWipe.Playing)return;
                    if(trip==Trip.Cache && profile.Town.day!=day){Refresh();return;}
                    if(profile.TripGate(trip) is JourneyFeature required && !profile.HasAccess(required)){
                        ShowLocked(required,caption);
                        return;
                    }
                    if(trip==Trip.Tower)profile.ReadLesson(JourneyFeature.Tower);
                    fromKeyRoutes=true;
                    SetOut(trip);
                });
            }
        }

        void PaintTower(RectTransform art,int region)
        {
            art.gameObject.AddComponent<RectMask2D>();
            var print=UiKit.Rect("Print",art).gameObject.AddComponent<RawImage>();
            print.texture=destinations[region];
            print.raycastTarget=false;
            print.rectTransform.pivot=new Vector2(.5f,.91f);
            var crop=print.gameObject.AddComponent<AspectRatioFitter>();
            crop.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            crop.aspectRatio=(float)print.texture.width/print.texture.height;
            var shade=UiKit.Rect("TitleShade",art).gameObject.AddComponent<CatalogGradient>();
            shade.postcard=true;
            shade.raycastTarget=false;
            UiKit.Fill(shade.rectTransform);
            var emblem=UiKit.Rect("GuardianEmblem",art);
            Anchor(emblem,new Vector2(1,.5f),new Vector2(-134,0),Vector2.one*108);
            GuardianPicture(emblem,region,54,0,108);
        }
    }
}
