using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        RectTransform dispatchWindow;
        static readonly Color MailInk=new Color32(30,61,74,255), PaperInk=new Color32(255,243,208,255);
        static readonly Color PaperRule=new Color32(170,139,90,255);

        Image Stationery(Transform parent,string name,float y,float width,float height)
        {
            var sheet=Block(parent,name,0,y,width,height,Color.white);
            sheet.sprite=WatermillArt.Get("Atelier/FerryPaper");
            sheet.type=Image.Type.Sliced;
            sheet.pixelsPerUnitMultiplier=1.65f;
            return sheet;
        }

        WindMailPrint PrintAt(Transform parent,string name,WindMailPrint.Print kind,Vector2 pos,Vector2 size)
        {
            var rect=UiKit.Rect(name,parent);
            Anchor(rect,Middle,pos,size);
            var print=rect.gameObject.AddComponent<WindMailPrint>();
            print.kind=kind;print.raycastTarget=false;
            return print;
        }
        static readonly (string flags, string gesture)[] SummonPlaces = {
            ("ForgeFlags", "위로 밀어 단조하기"),
            ("HarborFlags", "위로 밀어 출항"),
            ("GroveFlags", "위로 밀어 숲길 걷기")
        };

        Image SummonArt(Transform parent,string name,string resource)
            => Picture(name,parent,"Atelier/"+resource);

        void Summon()
        {
            var place=SummonPlaces[summonPool];
            var page=UiKit.Rect("SummonDesk",pages);
            UiKit.Fill(page);
            dispatchWindow=UiKit.Rect("LaunchWindow",page);
            UiKit.Fill(dispatchWindow);
            dispatchWindow.gameObject.AddComponent<RectMask2D>();
            if(summonPool==1)
            {
                var water=UiKit.Rect("TidalHarbor",dispatchWindow).gameObject.AddComponent<WindMailSky>();
                UiKit.Fill(water.rectTransform);water.Open();
            }
            else
            {
                var stage=UiKit.Rect("PaintedLocation",dispatchWindow).gameObject.AddComponent<PaintedSummonStage>();
                UiKit.Fill(stage.rectTransform);stage.Rig(summonPool==0);
            }

            var flags=SummonArt(page,"GuildPennants",place.flags);
            Anchor(flags.rectTransform,new Vector2(.5f,1),new Vector2(0,-228),new Vector2(638,207));
            for(int i=0;i<PoolNames.Length;i++)
            {
                int pool=i;
                var face=Block(flags.transform,"Pool"+i,(i-1)*174,0,152,182,Color.clear);
                Click(face,()=>{if(summonPool!=pool && !overlay){summonPool=pool;Refresh();}});
            }

            var actions=UiKit.Rect("SummonActions",page);
            Anchor(actions,Bottom,new Vector2(0,307),new Vector2(720,250));
            var odds=SummonArt(actions,"SummonDetails","RatePlate");
            Anchor(odds.rectTransform,Middle,new Vector2(0,109),new Vector2(593,52));
            Caption(odds.transform,"소환 확률",-207,0,123,20,PaperInk,TextAnchor.MiddleCenter);
            Caption(odds.transform,ExpeditionProfile.BundleDraws+"회 소환 시 희귀 이상 1개 확정",-53,0,321,18,PaperInk,TextAnchor.MiddleCenter);
            Click(odds,OpenSummonDetails);
            var video=SummonArt(actions,"RewardedSummon","VideoPlate");
            Anchor(video.rectTransform,Middle,new Vector2(0,33),new Vector2(597,79));
            Caption(video.transform,"광고 보고 1회 소환",-88,9,276,26,PaperInk,TextAnchor.MiddleCenter);
            // Rewarded video: one free pull from the pool on show. Odds are on the plate just above.
            var videoButton=video.gameObject.AddComponent<Button>();
            videoButton.targetGraphic=video;videoButton.interactable=RewardedAds.Available(AdPlacement.FreeSummon);
            var adColors=videoButton.colors;adColors.disabledColor=new Color(.72f,.78f,.80f,1);videoButton.colors=adColors;
            Caption(video.transform,RewardedAds.Status(AdPlacement.FreeSummon),-88,-18,276,14,PaperInk,TextAnchor.MiddleCenter);
            videoButton.onClick.AddListener(()=>{
                if(overlay || leaving || MenuTileWipe.Playing)return;
                RewardedAds.Show(AdPlacement.FreeSummon,()=>{profile.Award(ExpeditionProfile.SummonCost(1));Pull(1);});
            });
            DrawButton(actions,1,-149,"SinglePlate",MailInk);
            DrawButton(actions,ExpeditionProfile.BundleDraws,149,"BundlePlate",PaperInk);

            var gesture=Block(page,"LaunchGesture",0,0,1,1,Color.clear);
            UiKit.Place(gesture.rectTransform,Vector2.zero,Vector2.one,new Vector2(0,447),new Vector2(0,-339));
            gesture.raycastTarget=true;
            var swipe=gesture.gameObject.AddComponent<WindMailGesture>();
            swipe.transition=Selectable.Transition.None;swipe.interactable=profile.CanOpen(1);
            swipe.launch=()=>{if(tab==Page.Summon && !MenuTileWipe.Playing)Pull(1);};
            var hint=Text(gesture.transform,swipe.interactable?"↑  "+place.gesture+"  ·  1회":"열쇠가 부족합니다",22,PaperInk,new Vector2(0,16),TextAnchor.MiddleCenter,600,Bottom);
            WatermillArt.Lettering(hint);
            swipe.aim=delta=>{if(hint)hint.rectTransform.anchoredPosition=new Vector2(0,16+Mathf.Clamp01(delta.y/100)*9);};
        }

        void DrawButton(RectTransform actions,int count,float x,string plate,Color ink)
        {
            var face=SummonArt(actions,"Summon"+count,plate);
            Anchor(face.rectTransform,Middle,new Vector2(x,-62),new Vector2(284,101));
            Caption(face.transform,count+"회 소환",-115,16,230,31,ink,TextAnchor.MiddleCenter);
            Caption(face.transform,"열쇠 "+ExpeditionProfile.SummonCost(count)+"개",-112,-21,224,21,ink,TextAnchor.MiddleCenter);
            Click(face,()=>Pull(count)).interactable=profile.CanOpen(count);
        }


        IEnumerator FlyMail(List<Loot> rewards,System.Func<bool> skip,SummonResultShade shade)
        {
            // Keep the original draw order and bonus slot in the receipt.
            var featured=new List<int>();
            for(int i=0;i<rewards.Count;i++)
                if(rewards.Count==1 || rewards[i].tier>=EquipmentCodex.RareTier)featured.Add(i);
            if(featured.Count==0)yield break;
            var first=rewards[featured[0]];
            var film=UiKit.Rect("WindMailFlight",overlay);
            UiKit.Fill(film);film.SetSiblingIndex(dispatchWindow.GetSiblingIndex()+1);
            var opening=dispatchWindow;
            float hudAlpha=menuContent.alpha;
            overlay.SetSiblingIndex(menuContent.transform.GetSiblingIndex());
            bool voyage=summonPool==1;
            var harbor=opening.GetComponentInChildren<WindMailSky>();
            var stage=opening.GetComponentInChildren<PaintedSummonStage>();
            var theater=UiKit.Rect("RevealSky",film).gameObject.AddComponent<MailRevealSky>();
            UiKit.Fill(theater.rectTransform);theater.Prepare();
            var letter=PrintAt(film,"PrizeEnvelope",WindMailPrint.Print.Envelope,new Vector2(0,57),new Vector2(253,166));
            letter.canvasRenderer.SetAlpha(0);
            letter.stamp=EquipmentCodex.TierColors[first.tier];
            var foil=PrintAt(film,"FoilFlakes",WindMailPrint.Print.Foil,new Vector2(0,57),film.rect.size);
            var item=Exhibit(film,"DeliveredItem",first.icon,0,57,270);
            var outline=item.gameObject.AddComponent<Shadow>();
            outline.effectColor=new Color(.035f,.055f,.09f,.75f);outline.effectDistance=new Vector2(3,-6);
            var caption=UiKit.Rect("RewardLettering",film);
            Anchor(caption,Middle,new Vector2(0,-166),new Vector2(638,150));
            var rarity=Caption(caption,"",-250,36,500,26,PaperInk,TextAnchor.MiddleCenter);
            var name=Caption(caption,"",-309,-20,618,45,Color.white,TextAnchor.MiddleCenter);
            name.name="RewardName";rarity.name="RewardGrade";
            WatermillArt.Lettering(name);WatermillArt.Lettering(rarity);
            var captionInk=caption.gameObject.AddComponent<CanvasGroup>();
            var bottom=UiKit.Rect("MailCounter",film);
            Anchor(bottom,new Vector2(.5f,0),new Vector2(0,110),new Vector2(640,92));
            var step=Caption(bottom,"",-304,34,608,22,PaperInk,TextAnchor.MiddleCenter);
            var hint=Caption(bottom,"",-305,-4,610,26,Color.white,TextAnchor.MiddleCenter);
            WatermillArt.Lettering(step);WatermillArt.Lettering(hint);
            var bottomInk=bottom.gameObject.AddComponent<CanvasGroup>();
            var touch=Block(film,"NextDelivery",0,0,720,1280,Color.clear);UiKit.Fill(touch.rectTransform);
            bool advance=false;
            var next=Click(touch,()=>advance=true);
            next.transition=Selectable.Transition.None;next.interactable=false;
            item.canvasRenderer.SetAlpha(0);captionInk.alpha=bottomInk.alpha=0;
            AudioSource audio=GuildSettings.Source(film.gameObject);
            float volume=GuildSettings.Gain(SoundChannel.Effects);
            var lift=Resources.Load<AudioClip>("Watermill/Atelier/HarborCastOff");
            var crack=Resources.Load<AudioClip>("Watermill/Atelier/MailBreak");
            var chime=Resources.Load<AudioClip>("Watermill/Atelier/MailOvertone");
            if(voyage && lift)audio.PlayOneShot(lift,volume*.76f);

            bool bundle=rewards.Count>1;
            float landing=voyage?5.28f:stage.Duration;
            for(float t=0;t<landing && !skip();t+=Time.unscaledDeltaTime){
                menuContent.alpha=hudAlpha*(1-Beat(t,0,.24f));
                if(!voyage)
                {
                    stage.Perform(t);
                    yield return null;
                    continue;
                }
                harbor.Depart(t);
                // Let the last gull cross the letter's flight path before the seal takes focus.
                float arrive=Beat(t,3.62f,1.64f);
                float far=1-arrive;
                letter.canvasRenderer.SetAlpha(Beat(t,3.62f,.30f));
                float tanHalf=Mathf.Tan(19*Mathf.Deg2Rad);
                float fixedBearing=Mathf.Atan(114*tanHalf/film.rect.height)+(WindMailSky.HighAngle-harbor.CameraLift)*Mathf.Deg2Rad;
                float glide=Mathf.Sin(arrive*Mathf.PI);
                float landingY=film.rect.height*.5f*Mathf.Tan(fixedBearing)/tanHalf;
                letter.rectTransform.anchoredPosition=new Vector2(film.rect.width*(.30f*far-.065f*glide),
                    landingY+film.rect.height*(.19f*far-.035f*glide));
                letter.rectTransform.localRotation=Quaternion.Euler(17*far,-34*far,-4+22*far-8*glide);
                letter.rectTransform.localScale=Vector3.one*Mathf.Lerp(.20f,1.4f,arrive);
                yield return null;
            }
            overlay.SetAsLastSibling();menuContent.alpha=hudAlpha;
            if(voyage && !skip())harbor.HoldSky();
            overlay.GetComponent<Image>().color=MailInk;
            var filmInk=film.gameObject.AddComponent<CanvasGroup>();
            Color priorDye=EquipmentCodex.TierColors[first.tier];
            float clock=landing;
            for(int n=0;n<featured.Count && !skip();n++){
                int slot=featured[n];
                var reward=rewards[slot];
                Color dye=EquipmentCodex.TierColors[reward.tier];
                float strength=reward.tier*.25f;
                float wait=reward.tier>=3 ? .88f+.17f*(reward.tier-3) : .40f+.065f*reward.tier;
                if(n>0)wait+=.18f;
                letter.stamp=dye;foil.grade=reward.tier;foil.stamp=dye;
                item.sprite=reward.icon;rarity.text=EquipmentCodex.TierNames[reward.tier];
                if(reward.icon)
                {
                    float nativeSide=Mathf.Max(reward.icon.rect.width,reward.icon.rect.height);
                    float screenScale=Mathf.Max(.01f,item.canvas.scaleFactor);
                    item.rectTransform.sizeDelta=Vector2.one*Mathf.Clamp(nativeSide*1.12f/screenScale,192,270);
                }
                rarity.color=Color.Lerp(dye,Color.white,.53f);
                name.text=reward.name;
                step.text=bundle ? "희귀 이상   ·   "+(n+1)+" / "+featured.Count : PoolNames[summonPool]+"   ·   1 / 1";
                if(rewards.Count==ExpeditionProfile.BundleDraws && slot==ExpeditionProfile.BundleKeys)step.text+="   ·   보너스";
                hint.text=n+1<featured.Count?"터치하여 다음 아이템 보기":"터치하여 결과 보기";
                advance=false;next.interactable=false;
                bool broke=false;
                float leave=-1;
                for(float t=0;!skip();t+=Time.unscaledDeltaTime){
                    float age=t-wait;
                    if(age>=0 && !broke){
                        broke=true;
                        if(crack)audio.PlayOneShot(crack,volume*(.65f+.18f*strength));
                        if(reward.tier>=EquipmentCodex.RareTier && chime)audio.PlayOneShot(chime,volume*(.36f+.46f*strength));
                    }
                    if(age>.78f && !next.interactable && leave<0){
                        next.interactable=true;
                        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(next.gameObject);
                    }
                    if(advance && leave<0){leave=t;next.interactable=false;}
                    float outBeat=leave<0?0:Beat(t,leave,.19f);
                    float charge=Beat(t,n==0?0:.12f,wait-(n==0?0:.12f));
                    float emerge=Beat(age,0,.28f);
                    float exit=Beat(age,.12f,.36f);
                    float entry=n==0?1:Beat(t,0,.17f);
                    float heat=charge*(1-emerge);
                    letter.heat=heat;
                    letter.flap=Beat(age,0,.18f);
                    letter.canvasRenderer.SetAlpha(voyage?entry*(1-exit):0);
                    letter.rectTransform.anchoredPosition=new Vector2(-30*(1-entry),57-53*(1-entry)-174*exit);
                    letter.rectTransform.localEulerAngles=new Vector3(0,0,-4+4*charge-9*exit);
                    letter.rectTransform.localScale=Vector3.one*(1.4f*(.76f+.24f*entry)-.13f*charge+.21f*emerge-.38f*exit);
                    if(exit<1)letter.SetVerticesDirty();

                    theater.Paint(Color.Lerp(priorDye,dye,Beat(t,0,.19f)),charge,age,strength,clock);
                    foil.revealAge=age;foil.SetVerticesDirty();
                    var rt=item.rectTransform;
                    float launch=1-Mathf.Pow(1-Mathf.Clamp01(age/.28f),3);
                    float settle=Beat(age,.25f,.19f);
                    rt.anchoredPosition=new Vector2(0,57-72*(1-launch)+18*(launch-settle)+22*outBeat);
                    float prizeScale=(.48f+.66f*launch-.14f*settle)*(1-.12f*outBeat);
                    rt.localScale=Vector3.one*prizeScale;
                    rt.localEulerAngles=new Vector3(0,0,-8*(1-launch)+2*(launch-settle));
                    item.canvasRenderer.SetAlpha(Beat(age,.045f,.13f)*(1-outBeat));
                    captionInk.alpha=Beat(age,.18f,.21f)*(1-outBeat);
                    caption.anchoredPosition=new Vector2(0,-167-11*(1-captionInk.alpha));
                    bottomInk.alpha=Beat(age,.62f,.22f)*(1-outBeat);
                    if(n==featured.Count-1)
                    {
                        filmInk.alpha=1-outBeat;
                        shade.canvasRenderer.SetAlpha(.78f*outBeat);
                    }
                    if(outBeat>=1)break;
                    yield return null;clock+=Time.unscaledDeltaTime;
                }
                priorDye=dye;
            }
            if(skip())
            {
                float fromShade=shade.canvasRenderer.GetAlpha();
                float fromFilm=filmInk.alpha;
                for(float age=0;age<.13f;age+=Time.unscaledDeltaTime)
                {
                    float t=Beat(age,0,.13f);
                    shade.canvasRenderer.SetAlpha(Mathf.Lerp(fromShade,.78f,t));
                    filmInk.alpha=fromFilm*(1-t);
                    yield return null;
                }
                shade.canvasRenderer.SetAlpha(.78f);
            }
            film.gameObject.SetActive(false);Destroy(film.gameObject);
        }
    }
}
