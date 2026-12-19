using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // The same field notes can be read at the mill and during an expedition.
    public sealed class FieldGuide : MonoBehaviour
    {
        static readonly Color Ink=GuildTheme.Ink, Moss=GuildTheme.SecondaryInk;
        RectTransform leaf;
        Font font;
        int[] rooms, cards;
        BellBattle run;
        int[] equippedWeapons;
        Func<int,Sprite> weaponIcon;
        Func<int,Texture> portrait;
        Func<int,Sprite> relic;
        int region, species, section, cardIndex, augmentProgress, unlockChapter;
        bool currentRun;
        Text count, chapter, nameLabel, facts, notes, entryIndex;
        RawImage figure;
        Image relicImage;
        readonly Image[] thumbWells=new Image[5];
        readonly RawImage[] thumbs=new RawImage[5];
        readonly Text[] hidden=new Text[5];
        readonly Button[] arrows=new Button[2];
        Button[] tabs;
        GameObject thumbRow;
        Text question;

        public static FieldGuide Show(RectTransform parent,Font font,int[] rooms,Func<int,Texture> portraits,int[] cards,
            Func<int,Sprite> relic,int region,int section,int selected,Action close=null,bool currentRun=false,int augmentProgress=0,
            BellBattle run=null,Func<int,Sprite> weaponIcon=null)
        {
            var root=UiKit.Rect("FieldGuide",parent);UiKit.Fill(root);
            var book=root.gameObject.AddComponent<FieldGuide>();
            book.font=font;book.rooms=rooms;book.portrait=portraits;book.cards=cards;
            book.relic=relic;
            book.currentRun=currentRun;
            book.run=run;book.weaponIcon=weaponIcon;
            book.equippedWeapons=run==null?Array.Empty<int>():run.Party.Where(run.HasWeapon).ToArray();
            book.augmentProgress=augmentProgress;
            book.unlockChapter=augmentProgress==0?0:Math.Min(augmentProgress+1,RaidCodex.Routes.Length);
            book.region=selected>=0?selected/5:region;book.species=selected>=0?selected%5:0;book.section=section;
            if(close!=null){var dim=root.gameObject.AddComponent<Image>();dim.color=new Color(.025f,.075f,.073f,.76f);dim.raycastTarget=true;}
            var paper=UiKit.Panel("FieldNotes",root,GuildTheme.Ivory,12);paper.raycastTarget=true;
            book.leaf=paper.rectTransform;book.leaf.sizeDelta=new Vector2(650,955);
            book.Build(close);book.Fit();book.Paint();
            GuildMotion.Open(root,book.leaf);return book;
        }
        void Fit()
        {
            if(!leaf)return;
            var size=((RectTransform)transform).rect.size;
            leaf.localScale=Vector3.one*Mathf.Min((size.x-12)/650f,(size.y-10)/955f,1.22f);
        }
        void OnRectTransformDimensionsChange()=>Fit();
        static void Place(RectTransform rt,float x,float y,float w,float h)
        {
            rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;rt.anchoredPosition=new Vector2(x,y);rt.sizeDelta=new Vector2(w,h);
        }
        Text Label(string title,int size,float x,float y,float w,float h,TextAnchor alignment=TextAnchor.MiddleCenter,bool bold=false)
        {
            var t=UiKit.Label(title,leaf,font,size,Ink,alignment,bold?FontStyle.Bold:FontStyle.Normal);Place(t.rectTransform,x,y,w,h);
            return t;
        }
        Button Tab(Transform parent,string objectName,string title,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
        {
            var face=UiKit.Panel(objectName,parent,new Color32(221,220,218,255),8);face.raycastTarget=true;
            Place(face.rectTransform,x,y,w,h);
            var b=face.gameObject.AddComponent<Button>();b.targetGraphic=face;b.onClick.AddListener(action);GuildPress.Bind(b);
            var text=UiKit.Label("Name",face.transform,font,21,Ink,TextAnchor.MiddleCenter);UiKit.Fill(text.rectTransform);text.text=title;
            return b;
        }
        void Build(Action close)
        {
            var title=Label("BookTitle",40,0,391,420,63,TextAnchor.MiddleCenter,true);title.text="원정 도감";
            count=Label("CollectionCount",20,0,348,408,43);
            if(close!=null){
                var dismiss=Tab(leaf,"CloseButton","닫기",233,396,96,54,()=>close());
                dismiss.GetComponent<Image>().color=Color.clear;
                dismiss.targetGraphic=GuildTheme.Inlay(dismiss.transform,GuildPostcardGraphic.Print.Dismiss);
                GuildTheme.CloseLettering(dismiss.GetComponentInChildren<Text>());
            }
            tabs=new Button[currentRun && run==null?2:3];
            tabs[0]=Tab(leaf,"MonsterTab","마물",tabs.Length==2?-98:-185,282,178,55,()=>{section=0;Paint();});
            tabs[1]=Tab(leaf,"AugmentTab","증강 기록",tabs.Length==2?98:0,282,178,55,()=>{section=1;Paint();});
            if(!currentRun)tabs[2]=Tab(leaf,"UnlockTab","해금 일정",185,282,178,55,()=>{section=2;Paint();});
            else if(run!=null)tabs[2]=Tab(leaf,"WeaponTab","무기 스킬",185,282,178,55,()=>{section=2;Paint();});
            chapter=Label("Location",24,0,208,416,49,TextAnchor.MiddleCenter,true);chapter.color=Moss;
            arrows[0]=Tab(leaf,"PreviousPage","◀",-239,208,68,54,()=>Flip(-1));
            arrows[1]=Tab(leaf,"NextPage","▶", 239,208,68,54,()=>Flip(1));
            foreach(var arrow in arrows){arrow.image.color=Color.clear;TabText(arrow).fontSize=29;}
            figure=UiKit.Rect("MonsterArt",leaf).gameObject.AddComponent<RawImage>();figure.raycastTarget=false;
            relicImage=UiKit.Rect("AugmentArt",leaf).gameObject.AddComponent<Image>();relicImage.preserveAspect=true;relicImage.raycastTarget=false;
            Place(relicImage.rectTransform,0,53,188,188);
            question=Label("UnknownMark",78,0,56,190,155);question.text="?";question.color=new Color32(127,120,91,230);
            nameLabel=Label("Name",37,0,-99,530,66,TextAnchor.MiddleCenter,true);
            facts=Label("Facts",22,0,-155,546,64);facts.color=Moss;
            notes=Label("Notes",22,0,-247,530,124,TextAnchor.MiddleLeft);
            notes.resizeTextForBestFit=true;notes.resizeTextMinSize=18;notes.resizeTextMaxSize=22;
            var row=UiKit.Rect("RegionMonsters",leaf);Place(row,0,-352,555,84);thumbRow=row.gameObject;
            for(int i=0;i<5;i++)
            {
                int index=i;
                var well=UiKit.Panel("Specimen"+(i+1),row,Moss,40);thumbWells[i]=well;
                Place(well.rectTransform,(i-2)*97,0,78,78);well.raycastTarget=true;
                var b=well.gameObject.AddComponent<Button>();b.targetGraphic=well;GuildPress.Bind(b);b.onClick.AddListener(()=>{species=index;Paint();});
                var thumb=UiKit.Rect("SpecimenArt",well.transform).gameObject.AddComponent<RawImage>();thumb.raycastTarget=false;thumbs[i]=thumb;
                var mark=UiKit.Label("Unknown",well.transform,font,24,GuildTheme.SecondaryInk,TextAnchor.MiddleCenter);
                UiKit.Fill(mark.rectTransform);mark.text="?";hidden[i]=mark;
            }
            entryIndex=Label("PageNumber",18,0,-417,495,42);entryIndex.color=Moss;
        }
        void Flip(int step)
        {
            if(section==0){region=Mathf.Clamp(region+step,0,RaidCodex.Routes.Length-1);species=0;}
            else if(section==2 && currentRun)weaponIndex=Mathf.Clamp(weaponIndex+step,0,Mathf.Max(0,equippedWeapons.Length-1));
            else if(section==2)unlockChapter=Mathf.Clamp(unlockChapter+step,0,RaidCodex.Routes.Length);
            else cardIndex=Mathf.Clamp(cardIndex+step,0,Mathf.Max(0,cards.Length-1));
            Paint();
        }
        Text TabText(Button b)=>b.GetComponentInChildren<Text>();
        int weaponIndex;
        void Paint()
        {
            bool beasts=section==0;int id=region*5+species;bool known=rooms[id]>0;
            for(int i=0;i<tabs.Length;i++)
            {
                tabs[i].image.color=i==section?GuildTheme.Berry:new Color32(221,220,218,255);
                TabText(tabs[i]).color=i==section?GuildTheme.White:Ink;
            }
            bool weapons=section==2 && currentRun;
            bool schedule=section==2 && !currentRun;
            bool startingPool=schedule && unlockChapter==0;
            Place(nameLabel.rectTransform,0,startingPool?102:-99,530,66);
            Place(facts.rectTransform,0,startingPool?38:-155,546,64);
            Place(notes.rectTransform,0,startingPool?-163:-247,530,startingPool?270:124);
            int index=weapons?weaponIndex:schedule?unlockChapter:beasts?region:cardIndex;
            int max=weapons?equippedWeapons.Length:schedule?RaidCodex.Routes.Length+1:beasts?RaidCodex.Routes.Length:cards.Length;
            arrows[0].interactable=index>0;arrows[1].interactable=index+1<max;
            foreach(var arrow in arrows)TabText(arrow).color=arrow.interactable?Moss:new Color(.31f,.31f,.22f,.25f);
            thumbRow.SetActive(beasts);figure.enabled=beasts&&known;
            relicImage.enabled=!beasts&&cards.Length>0;question.enabled=beasts?!known:cards.Length==0;
            GuildMotion.Enter(figure.enabled?figure.rectTransform:relicImage.rectTransform,Vector2.up*9,.87f,0,.21f,true);
            GuildMotion.Enter(nameLabel.rectTransform,Vector2.down*7,1,0,.18f,true);
            if(weapons)
            {
                chapter.text="이번 원정";count.text="장착 중인 무기 스킬  "+max;
                relicImage.enabled=max>0;question.enabled=false;
                if(max==0)
                {
                    nameLabel.text="장착한 무기가 없습니다";
                    facts.text="무기를 장착하면 같은 속성 매치로 주문이 발동합니다.";
                    notes.text="";entryIndex.text="";return;
                }
                int owner=equippedWeapons[index],spell=RaidCodex.Starter(owner);
                relicImage.sprite=weaponIcon?.Invoke(spell);relicImage.enabled=relicImage.sprite!=null;
                nameLabel.text=RaidCodex.SpellNames[spell];
                facts.text=BellCodex.Colors[spell/10]+" 매치"+(run.SkillReady(owner)?" · 정수 스킬 "+HeroWeave.All[owner].Name:"");
                if(owner==5)facts.text+=" · 방마다 실 고정 1회";
                notes.text=RaidCodex.SpellRule(spell,run.WeaponPower(owner));entryIndex.text=$"{index+1} / {max}";return;
            }
            if(schedule)
            {
                var batch=AugmentUnlocks.AtChapter(unlockChapter);
                relicImage.enabled=!startingPool;relicImage.sprite=relic(batch[0]);question.enabled=false;
                count.text=$"해금된 증강 {AugmentUnlocks.AvailableCount(augmentProgress)} / {BellCodex.Names.Length}";
                if(startingPool)
                {
                    chapter.text="첫 원정";
                    nameLabel.text="첫 레벨업에서 하나 선택";
                    facts.text=string.Join("  ·  ",AugmentUnlocks.FirstDraft.Select(card=>BellCodex.Names[card]));
                    var normal=batch.Where(card=>!BellCodex.IsEvolution(card));
                    var evolutions=batch.Where(BellCodex.IsEvolution);
                    notes.text="레벨업 후보\n"+string.Join(" · ",normal.Select(card=>BellCodex.Names[card]))+
                        "\n\n두 재료를 모으면 등장\n"+string.Join("\n",evolutions.Select(card=>BellCodex.IngredientNames(card)+" → "+BellCodex.Names[card]));
                    entryIndex.text="출발할 때 보유한 증강은 0개입니다.";
                    return;
                }
                chapter.text=$"{unlockChapter}장 · {RaidCodex.Routes[unlockChapter-1]}";
                nameLabel.text=unlockChapter<=augmentProgress?"해금 완료":"첫 클리어 보상";
                facts.text=unlockChapter<=augmentProgress?"다음 원정의 레벨업 후보에 포함됩니다":"이 지역의 최종 보스를 처치하면 열립니다";
                notes.text=string.Join("  ·  ",batch.Select(card=>BellCodex.Names[card]));
                entryIndex.text=$"이번 해금 {batch.Count}종   ·   누적 {AugmentUnlocks.AvailableCount(unlockChapter)}종";
                return;
            }
            if(!beasts)
            {
                count.text="기록된 증강  "+cards.Length;chapter.text="증강 기록";
                if(cards.Length==0){nameLabel.text="아직 획득한 증강이 없습니다";facts.text="레벨이 오르면 증강 하나를 선택합니다.";notes.text=augmentProgress==0?"첫 레벨업 선택지\n"+string.Join(" · ",AugmentUnlocks.FirstDraft.Select(card=>BellCodex.Names[card])):"선택한 증강과 효과를 여기서 확인할 수 있습니다.";entryIndex.text="";return;}
                int card=cards[cardIndex];relicImage.sprite=relic(card);nameLabel.text=BellCodex.Names[card];
                facts.text=BellCodex.Family(card);
                int evolution=BellCodex.EvolutionFor(card);
                if(evolution>=0)
                {
                    int first=BellCodex.FirstIngredient(evolution);
                    int owned=(cards.Contains(first)?1:0)+(cards.Contains(first+1)?1:0);
                    facts.text=currentRun ? $"이번 원정 재료 {owned}/2" : "진화 조합";
                    facts.text+=" · "+BellCodex.Names[evolution]+"\n"+BellCodex.IngredientNames(evolution);
                }
                notes.text=BellCodex.Rules[card];entryIndex.text=$"{cardIndex+1} / {cards.Length}";return;
            }
            count.text=$"발견한 마물  {rooms.Count(r=>r>0)} / {rooms.Length}";
            chapter.text=RaidCodex.Routes[region];
            if(known)
            {
                var tex=WatermillArt.Specimen(id,portrait(id));figure.texture=tex;
                if(tex){float ar=(float)tex.width/tex.height;Place(figure.rectTransform,0,60,Mathf.Min(250,204*ar),Mathf.Min(204,250/ar));}
                nameLabel.text=RaidCodex.Species[id];facts.text=RaidCodex.CombatStats(id)+"   ·   "+RaidCodex.ExperienceFor(id)+" XP";
                var ability=id%5>=3?BossTechnique.For(region,id%5==3):null;
                notes.text=ability==null ? RaidCodex.Stories[id]+"\n"+RaidCodex.Behavior(id)
                    : $"{ability.Name}  ·  {ability.Period}턴마다\n{ability.Tell}";
            }
            else{nameLabel.text="미발견 마물";facts.text="";notes.text="이 지역에서 처음 조우하면 관찰 기록이 열립니다.";}
            entryIndex.text=$"표본 {id+1:000} / {rooms.Length}"+(known?$"    ·    첫 발견 {rooms[id]}라운드":"");
            for(int i=0;i<5;i++)
            {
                bool seen=rooms[region*5+i]>0;thumbWells[i].color=i==species?new Color32(225,170,80,255):new Color32(189,182,143,200);
                hidden[i].enabled=!seen;thumbs[i].enabled=seen;
                if(!seen)continue;
                var t=WatermillArt.Specimen(region*5+i,portrait(region*5+i));thumbs[i].texture=t;
                if(t){float ratio=(float)t.width/t.height;Place(thumbs[i].rectTransform,0,0,Mathf.Min(62,60*ratio),Mathf.Min(60,62/ratio));}
            }
        }
    }
}
