using System;
using System.Collections.Generic;
using System.Linq;
using Print = SevenBells.GuildPostcardGraphic.Print;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        int petGrade, selectedPet, summonPool;
        int previousPetGrade=-1,previousPetPage=-1;
        static readonly string[] PoolNames={"무기","장신구","펫"};
        static readonly string[] PoolIcons={"GuildUI/Gear","GuildUI/Jewelry","GuildUI/Paw"};

        Image Exhibit(Transform parent,string name,Sprite sprite,float x,float y,float size)
        {
            var face=UiKit.Rect(name,parent).gameObject.AddComponent<Image>();
            face.sprite=sprite;face.preserveAspect=true;face.raycastTarget=false;
            Anchor(face.rectTransform,Vector2.one*.5f,new Vector2(x,y),Vector2.one*size);
            return face;
        }
        void Pets()
        {
            var pets=GuildCollection.Data.pets.Where(p=>!p.reserve || profile.Pets.Contains(p.id)).ToArray();
            var catalog=pets.Where(p=>p.grade==petGrade).ToArray();
            var pet=catalog.FirstOrDefault(p=>p.id==selectedPet) ?? catalog[0];
            selectedPet=pet.id;
            bool owned=profile.Pets.Contains(pet.id);
            var surface=UiKit.Rect("CompanionView",pages);UiKit.Fill(surface);
            AlbumDesk(surface,512);
            var stage=AlbumLayer(surface,"CompanionProfile",0,512,0,0);
            AlbumSpread(stage);
            ShowPortrait(stage,"SelectedPet",GuildCollection.Portrait(pet.id));
            var team=profile.PartyPets(0);
            var companion=profile.Companion(pet.id,team.Length>0 && team[0]==pet.id);
            PetProfile(SceneLayer(stage),companion,owned);
            PetFormation(stage,team,pet.id,owned);

            int index=Array.IndexOf(catalog,pet);
            AlbumText(surface,"CompanionCount","펫 도감",-59,0,472,100,40,26,Cream);
            AlbumText(surface,"ActiveCount",profile.Pets.Count.ToString(),18,0,472,44,40,25,GuildTheme.Amber);
            AlbumText(surface,"TotalCount","/ "+pets.Length,76,0,472,66,40,24,Cream);
            var shelf=UiKit.Panel("CompanionRegister",surface,TrayRail,14);
            Anchor(shelf.rectTransform,Bottom,new Vector2(0,233),new Vector2(650,433));
            for(int i=0;i<EquipmentCodex.TierNames.Length;i++)
            {
                int grade=i;
                var filter=Button(shelf.transform,"Grade"+i,EquipmentCodex.TierNames[i],PanelLight,
                    new Vector2(-252+i*126,169),new Vector2(116,63),22,()=>{petGrade=grade;selectedPet=pets.First(p=>p.grade==grade).id;Refresh();},ink:petGrade==i?GuildTheme.Amber:Muted);
                filter.color=Color.clear;
                if(petGrade==i)GuildTheme.Inlay(filter.transform,Print.Selected);
            }
            const int pageSize=8;
            int page=index/pageSize;
            int start=page*pageSize;
            for(int i=0;i<Math.Min(pageSize,catalog.Length-start);i++)
            {
                var entry=catalog[start+i];
                var face=UiKit.Panel("Pet"+entry.id,shelf.transform,entry.id==pet.id?GuildTheme.Sea:GuildTheme.Slate,13);
                Anchor(face.rectTransform,Vector2.one*.5f,new Vector2(-231+(i%4)*154,64-(i/4)*123),new Vector2(141,112));
                var enamel=GuildPostcardGraphic.Make("Inlay",face.transform,Print.TrayCell);
                UiKit.Fill(enamel.rectTransform);
                enamel.SetTrayColor(EquipmentCodex.TierColors[entry.grade],entry.id==pet.id);
                var art=Exhibit(face.transform,"Portrait",GuildCollection.Portrait(entry.id),0,14,74);
                if(enteringPage || previousPetGrade!=petGrade || previousPetPage!=page)
                    GuildMotion.Enter(art.rectTransform,Vector2.down*12,.7f,PageDelay+i*.022f,.21f,true);
                else if(entry.id==pet.id)GuildMotion.Pulse(art.rectTransform);
                if(!profile.Pets.Contains(entry.id))art.color=new Color(1,1,1,.80f);
                else {
                    var check=GuildPostcardGraphic.Make("Owned",face.transform,Print.SealCheck,AlbumTeal);
                    Anchor(check.rectTransform,Middle,new Vector2(-51,37),Vector2.one*26);
                }
                Text(face.transform,entry.name,17,AlbumInk,new Vector2(0,-37),TextAnchor.MiddleCenter,138);
                var border=UiKit.Panel("Rarity",face.transform,entry.id==pet.id?GuildTheme.Amber:EquipmentCodex.TierColors[entry.grade],13,entry.id==pet.id?3:1);
                UiKit.Fill(border.rectTransform);
                Click(face,()=>SelectCompanion(entry),tap:false);
            }
            previousPetGrade=petGrade;previousPetPage=page;
            if(catalog.Length>pageSize)
            {
                int last=(catalog.Length-1)/pageSize;
                void Go(int target){selectedPet=catalog[target*pageSize].id;Refresh();}
                if(page>0) Button(shelf.transform,"PreviousPets","이전",PanelLight,new Vector2(-198,-149),new Vector2(100,48),20,()=>Go(page-1)).color=TrayTab;
                Text(shelf.transform,$"{page+1} / {last+1}",19,Cream,new Vector2(0,-149),TextAnchor.MiddleCenter,120);
                if(page<last) Button(shelf.transform,"NextPets","다음",PanelLight,new Vector2(198,-149),new Vector2(100,48),20,()=>Go(page+1)).color=TrayTab;
            }
            Text(shelf.transform,"출전한 펫만 발동   ·   5종 수집마다 성문 체력 +1",19,Cream,new Vector2(0,catalog.Length>pageSize?-192:-157),TextAnchor.MiddleCenter,616);
        }

        void PetProfile(RectTransform scene,GuildPet pet,bool owned)
        {
            const float left=-317;
            float height=SceneHeight(scene);
            float nameY=Mathf.Min(height*.5f+95,height-104);
            var tag=GuildPostcardGraphic.Make("Ownership",scene,Print.GuildTag);
            Anchor(tag.rectTransform,Bottom,new Vector2(left+81,nameY+65),new Vector2(166,45));
            string state=EquipmentCodex.TierNames[pet.grade]+(owned?"  ·  보유 중":"  ·  미보유");
            AlbumText(tag.transform,"PetOwned",state,0,.5f,0,152,34,21,Cream);
            Caption(scene,"ItemName",pet.name,left+129,nameY,258,41,Cream,true,true);
            Line(scene,left+100,nameY-42,178,new Color32(255,212,134,189));
            Caption(scene,"PetSkill",pet.skill+"   ·   "+pet.period+"턴",left+135,nameY-82,268,27,GuildTheme.Amber,true,true);
            var rule=Caption(scene,"PetRule",pet.AssistCaption,left+146,nameY-128,292,23,Cream,false,true);
            if(rule.preferredWidth>292){
                // Let the longest two-part skill descriptions wrap below the first line.
                FitLine(rule,292,71,18);
                rule.rectTransform.anchoredPosition+=Vector2.down*17;
            }
        }

        void PetFormation(RectTransform stage,int[] team,int selected,bool owned)
        {
            void Manage(int id){petChoice=id;petRoute=0;OpenDesk(Desk.Pets);}
            void Summon(){summonPool=2;Open(Page.Summon);}
            void Invite(){
                // Only the management screen changes assignments.
                if(owned && !team.Contains(selected)){Manage(selected);return;}
                foreach(int id in profile.Pets)
                    if(!team.Contains(id)){Manage(id);return;}
                Summon();
            }
            for(int i=0;i<3;i++){
                bool filled=i<team.Length;
                float x=i*130-244;
                var edge=UiKit.Panel("ActivePet"+i,stage,filled?GuildTheme.Amber:new Color32(116,159,143,255),49);
                Anchor(edge.rectTransform,Bottom,new Vector2(x,111),Vector2.one*101);
                var face=UiKit.Panel("Face",edge.transform,filled?new Color32(255,237,197,255):new Color32(17,45,44,255),47);
                UiKit.Fill(face.rectTransform,3);
                if(filled){
                    int id=team[i];
                    var portrait=Exhibit(edge.transform,"Member",GuildCollection.Portrait(id),0,0,85);
                    if(enteringPage)GuildMotion.Enter(portrait.rectTransform,Vector2.down*8,.8f,PageDelay+i*.035f,.22f,true);
                    Click(edge,()=>Manage(id));
                }else{
                    AlbumText(edge.transform,"Invite","+",0,.5f,4,68,68,44,new Color32(180,216,193,255));
                    Click(edge,Invite);
                }
                AlbumText(stage,"Role",i==0?"리더":"지원 "+i,x,0,34,116,34,22,i==0?GuildTheme.Amber:Cream);
            }
            if(owned)AlbumButton(stage,"PetTeam","펫 관리",215,Print.Cog,()=>Manage(selected),Page.Pets,y:100);
            else AlbumButton(stage,"VisitPetSummons","펫 소환",215,Print.Hall,Summon,Page.Summon,y:100);
        }

        void SelectCompanion(GuildPet entry)
        {
            if(selectedPet==entry.id)return;
            GameSfx.Play("Guild/pet",.39f,.94f+entry.grade*.05f,priority:162);
            selectedPet=entry.id;
            Refresh();
        }

        void BuyButton(Transform parent,int index,int x,int y,int width)
        {
            var offer=ExpeditionProfile.Offers[index];
            int remaining=profile.ExchangeLeft(index);
            bool sold=remaining==0;
            var day=lastDungeonDay;
            bool affordable=!sold && profile.Gold>=offer.silver;
            var buy=Block(parent,"Purchase"+index,x,y,width,69,affordable?Color.clear:new Color32(235,218,188,255),8);
            if(sold){
                var stamp=GuildPostcardGraphic.Make("SoldStamp",buy.transform,Print.SoldStamp);
                Anchor(stamp.rectTransform,Middle,new Vector2(-35,0),Vector2.one*49);
                GuildMotion.Seal(stamp.rectTransform,false);
                Caption(buy.transform,"매진",-3,0,67,23,GuildPostcard.Wine,TextAnchor.MiddleCenter);
            }else Caption(buy.transform,GuildIcons.GoldCost(offer.silver,profile.Gold),-width*.5f,0,width,25,
                affordable?GuildTheme.BrassInk:GuildTheme.SecondaryInk,TextAnchor.MiddleCenter);
            var button=Click(buy,()=>{
                if(!affordable || !buy || !buy.gameObject.activeInHierarchy || tab!=Page.Shop || leaving || overlay || MenuTileWipe.Playing)return;
                // A stale card must not draw on tomorrow's stock if midnight passed during a press.
                if(day!=DateTime.Today || profile.ExchangeLeft(index)!=remaining){
                    receipt="교환 횟수가 갱신됐어요. 다시 선택하세요.";
                }else if(profile.BuyOffer(index)){
                    GameSfx.Play("Interface/purchase", .68f, priority: 139);
                    receipt=OfferContents(offer)+" 획득";
                }else receipt="교환할 수 없어요. 보유량을 확인하세요.";
                Refresh();
            }, tap: false);
            if(affordable)button.targetGraphic=GuildTheme.Inlay(buy.transform,Print.Primary);
            button.interactable=affordable;
        }
        void Pull(int amount,int pool)
        {
            if(tab!=Page.Summon || pool!=summonPool || overlay || leaving || MenuTileWipe.Playing ||
                !profile.HasAccess(SummonGate(pool)) || !profile.CanOpen(amount))return;
            List<Loot> rewards;
            if(pool==2)
                rewards=profile.OpenPets(amount).Select(r=>new Loot(r.pet.name,r.pet.grade,GuildCollection.Portrait(r.pet.id),
                    r.stones==0?"신규":$"{GuildIcons.Stones} +{r.stones}")).ToList();
            else
                rewards=profile.OpenChest(amount,pool==1).Select(GearLoot).ToList();
            if(rewards.Count==0)return;
            PlayJournal.Update(d=>{
                if(pool==2)d.petDraws+=rewards.Count;
                else if(pool==1)d.accessoryDraws+=rewards.Count;
                else d.weaponDraws+=rewards.Count;
                if(amount==ExpeditionProfile.BundleDraws)d.bundles++;
            });
            RefreshWallet();
            BeginSummonReveal(rewards);
        }

        Loot GearLoot(GearItem g) => new Loot(EquipmentCodex.Name(g.id),g.tier,EquipmentIcon(g.id));

        readonly struct Loot
        {
            public readonly string name,detail;
            public readonly int tier;
            public readonly Sprite icon;
            public Loot(string name,int tier,Sprite icon,string detail=""){this.name=name;this.tier=tier;this.icon=icon;this.detail=detail;}
        }
    }
}
