using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class SevenBellsGame
    {
        bool FirstJourney=>!Excursion && !Festival.Active && Battle.Dungeon==0 && Battle.Region==0 && profile.Best(0)<3;
        float JourneyHintDelay=>FirstJourney?1.25f:8f;
        RectTransform tipPaper,pointer;
        Text tipText;
        string newFeature;
        float bannerLeft;
        int nextRoom;

        void GuideMilestone(int room)
        {
            foreach(var step in JourneyGuide.Route)
            {
                if(step.Chapter!=Battle.Region+1 || step.Room!=room || !profile.NeedsLesson(step.Feature))continue;
                if(Battle.FinalRound)return; // The plaza queues chapter rewards as the first unread lesson.
                newFeature=step.Name+" 개방   ·   광장에서 확인하세요";
                nextRoom=room+1;
                bannerLeft=3.2f;
                return;
            }
        }

        void LateUpdate()
        {
            if(!spellLayer || Battle==null || !ReadyForMove || MenuTileWipe.Playing || boardPointer.HasValue || selected>=0 || idleSeconds<.2f)
            {
                if(tipPaper)tipPaper.gameObject.SetActive(false);
                if(pointer)pointer.gameObject.SetActive(false);
                return;
            }
            string copy=null;
            if(bannerLeft>0 && Battle.room==nextRoom){
                bannerLeft-=Time.deltaTime;
                copy=newFeature;
            }
            else if(FirstJourney && Battle.turn==0 && Battle.room>profile.Best(0))
                copy=Battle.room switch {
                    1=>"옆 보석과 자리를 바꿔 같은 색 3개를 이으세요",
                    2=>"보석을 맞춘 열에서 성문을 지킬 탄이 날아가요",
                    3=>"같은 색 4개를 이으면 특수 보석이 생겨요",
                    _=>null
                };
            else if(!Excursion && !Festival.Active && Battle.Dungeon>0 && Battle.room==1 && Battle.turn==0 && profile.DungeonBest(Battle.Dungeon)==0)
                copy=JourneyGuide.At(JourneyGuide.Dungeon(Battle.Dungeon)).Lesson;
            if(copy!=null){
                if(!tipPaper){
                    tipPaper=GuildPostcardGraphic.Make("JourneyTip",spellLayer,GuildPostcardGraphic.Print.RouteCard).rectTransform;
                    tipPaper.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
                    tipText=UiKit.Label("Instruction",tipPaper,message.font,23,GuildPostcardGraphic.WalnutInk,TextAnchor.MiddleCenter);
                    UiKit.Fill(tipText.rectTransform,9);
                    tipText.resizeTextForBestFit=true;
                    tipText.resizeTextMinSize=17;
                    tipText.resizeTextMaxSize=23;
                }
                tipPaper.gameObject.SetActive(true);
                tipText.text=copy;
                tipPaper.sizeDelta=new Vector2(Mathf.Min(spellLayer.rect.width-36,580),copy.Length>28?86:64);
                var strip=spellLayer.InverseTransformPoint(message.transform.position);
                tipPaper.anchoredPosition=new Vector2(0,strip.y+85);
            }else if(tipPaper)tipPaper.gameObject.SetActive(false);

            bool point=FirstJourney && hintA>=0 && hintB>=0 && (idleSeconds-JourneyHintDelay)%5<1.6f;
            if(!point){if(pointer)pointer.gameObject.SetActive(false);return;}
            if(!pointer){
                pointer=UiKit.Rect("JourneyPointer",spellLayer);
                pointer.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
                var edge=UiKit.Panel("Rim",pointer,new Color32(103,58,25,255),14);
                UiKit.Fill(edge.rectTransform);
                UiKit.Fill(UiKit.Panel("Pearl",edge.transform,new Color32(255,251,208,255),12).rectTransform,3);
                pointer.sizeDelta=Vector2.one*28;
            }
            pointer.gameObject.SetActive(true);
            var a=spellLayer.InverseTransformPoint(tiles[hintA].transform.position);
            var b=spellLayer.InverseTransformPoint(tiles[hintB].transform.position);
            float phase=(idleSeconds-JourneyHintDelay)%.8f/.8f;
            pointer.anchoredPosition=Vector3.Lerp(a,b,GuildSettings.Motion?Mathf.SmoothStep(.12f,.88f,phase):.5f);
        }
    }
}
