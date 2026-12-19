using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        void ShowCanalCard()
        {
            var village=profile.Village;
            if(village.Water<GuildLife.CanalGoal || !village.Current(DateTime.Today)){
                ReopenJournal(2,true);
                return;
            }
            ClosePlazaDialog();
            var card=OpenMenuPostcard();
            var face=card.Row("CanalPostcard",758,16);
            var paper=UiKit.Panel("Paper",face,new Color32(255,248,229,255),0);
            UiKit.Fill(paper.rectTransform);
            var window=UiKit.Rect("Mill",face);
            FromTop(window,12,12,12,588);
            var painting=GuildTheme.Art("Village",window,"Plaza");
            painting.rectTransform.pivot=new Vector2(.12f,.63f);
            PlazaMillwheel.Attach(painting);
            var marks=UiKit.Rect("Detail",painting.transform).gameObject.AddComponent<VillageAccents>();
            UiKit.Fill(marks.rectTransform);
            marks.raycastTarget=false;
            marks.Set(profile.AugmentProgress,village.Water,Threads[village.Trim]);
            var stamp=TrimStamp("Seal",face,village.Trim);
            Anchor(stamp.rectTransform,Vector2.right,new Vector2(-75,81),new Vector2(94,111));
            stamp.rectTransform.localRotation=Quaternion.Euler(0,0,-10);
            var now=DateTime.Today;
            var start=now.AddDays(-((int)now.DayOfWeek+6)%7);
            var title=card.Words("Title",face,"물이 돌아온 방앗간",36,Ink);
            FromTop(title.rectTransform,22,145,616,60);
            var caption=card.Words("Issue",face,$"{start:yyyy.MM.dd}   ·   조합 수로 복구   제{village.FinishedWeeks}호",21,GuildPostcard.Muted);
            FromTop(caption.rectTransform,23,136,679,46);
            card.TearLine();
            var status=card.Words("CardNotice",card.Row("Notice",90),"그림과 복구 기록만 이 기기에 저장합니다.",20,Ink,TextAnchor.MiddleCenter,false);
            var save=card.Button(card.Row("Export",75),"SavePostcard","기념 엽서 저장",true);
            save.onClick.AddListener(()=>{
                save.interactable=false;
                // A quick tap must still export the full-size, opaque illustration.
                GuildMotion.Stop((RectTransform)card.transform);
                GuildMotion.Stop(card.Sheet);
                StartCoroutine(SavePostcard(face,status,save));
            });
            card.Space(12);
            var close=card.Button(card.Row("Back",75),"BackToCanal","수첩으로",false);
            close.onClick.AddListener(()=>ReopenJournal(2));
            card.Finish(close);
        }

        static IEnumerator SavePostcard(RectTransform face,Text status,Button save)
        {
            yield return new WaitForEndOfFrame();
            if(!face || !face.gameObject.activeInHierarchy)yield break;
            var bounds=new Vector3[4];
            face.GetWorldCorners(bounds);
            var min=Vector2Int.CeilToInt(RectTransformUtility.WorldToScreenPoint(null,bounds[0]));
            var max=Vector2Int.FloorToInt(RectTransformUtility.WorldToScreenPoint(null,bounds[2]));
            Texture2D image=null;
            try{
                if(min.x<0 || min.y<0 || max.x>Screen.width || max.y>Screen.height || max.x<=min.x || max.y<=min.y)
                    throw new InvalidOperationException();
                image=new Texture2D(max.x-min.x,max.y-min.y,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(min.x,min.y,image.width,image.height),0,0,false);
                string folder=Path.Combine(Application.persistentDataPath,"Postcards");
                Directory.CreateDirectory(folder);
                string path=Path.Combine(folder,"SevenBells-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png");
                File.WriteAllBytes(path,image.EncodeToPNG());
                status.text="저장 완료\n"+path;
            }catch(Exception){
                status.text="저장하지 못했습니다. 저장 공간과 권한을 확인해 주세요.";
                save.interactable=true;
            }finally{if(image)Destroy(image);}
        }
    }
}
