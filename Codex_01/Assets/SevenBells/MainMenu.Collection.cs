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
        static readonly string[] PoolNames={"장비","장신구","펫"};
        static readonly string[] PoolIcons={"GuildUI/Gear","GuildUI/Jewelry","GuildUI/Paw"};

        Image Shelf(Transform parent,string name,float x,float y,float w,float h)
        {
            var board=UiKit.Panel(name,parent,GuildTheme.Tile,10);
            Anchor(board.rectTransform,Bottom,new Vector2(x,y),new Vector2(w,h));
            return board;
        }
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
            bool owned=profile.Pets.Contains(pet.id);
            var field=UiKit.Rect("CompanionView",pages);
            UiKit.Place(field,Vector2.zero,Vector2.one,new Vector2(0,782),Vector2.zero);
            SummonFilm.Workshop(field,2);
            var mat=UiKit.Panel("RegisterSurface",pages,GuildTheme.Slate,0);
            UiKit.Place(mat.rectTransform,Vector2.zero,Vector2.right,Vector2.zero,Vector2.up*782);
            var total=UiKit.Label("CompanionCount",mat.transform,font,22,Muted,TextAnchor.MiddleCenter);
            FromTop(total.rectTransform,0,0,8,48);
            total.text=$"펫 도감   {profile.Pets.Count} / {pets.Length}";
            var stage=Shelf(pages,"CompanionProfile",0,596,660,239);
            var burst=GuildPostcardGraphic.Make("PortraitGlow",stage.transform,Print.Display,GuildTheme.Amber);
            Anchor(burst.rectTransform,Middle,new Vector2(-191,34),new Vector2(226,172));
            var portrait=Exhibit(stage.transform,"Portrait",GuildCollection.Portrait(pet.id),-191,35,152);
            GuildMotion.Enter(portrait.rectTransform,Vector2.down*15,.76f,PageDelay,.29f);
            GuildMotion.Enter(burst.rectTransform,Vector2.zero,.65f,PageDelay,.33f,true);
            if(enteringPage)GuildMotion.Row(stage.rectTransform,0,PageDelay);
            Text(stage.transform,EquipmentCodex.TierNames[pet.grade]+"  ·  "+(owned?"보유 중":"미보유"),21,pet.grade==0?Muted:EquipmentCodex.TierColors[pet.grade],new Vector2(91,83),TextAnchor.MiddleLeft,340);
            Text(stage.transform,pet.name,38,Cream,new Vector2(91,38),TextAnchor.MiddleLeft,340);
            Text(stage.transform,pet.skill+"   ·   "+pet.period+"턴",25,GuildTheme.Amber,new Vector2(91,-14),TextAnchor.MiddleLeft,340);
            Text(stage.transform,pet.Rule,21,Cream,new Vector2(91,-73),TextAnchor.MiddleLeft,340);
            var shelf=Shelf(pages,"CompanionRegister",0,233,660,438);
            for(int i=0;i<EquipmentCodex.TierNames.Length;i++)
            {
                int grade=i;
                var filter=Button(shelf.transform,"Grade"+i,EquipmentCodex.TierNames[i],PanelLight,
                    new Vector2(-252+i*126,169),new Vector2(116,63),22,()=>{petGrade=grade;selectedPet=pets.First(p=>p.grade==grade).id;Refresh();},ink:petGrade==i?GuildTheme.Amber:Muted);
                filter.color=Color.clear;
                if(petGrade==i)GuildTheme.Inlay(filter.transform,Print.Selected);
            }
            const int pageSize=8;
            int page=Array.IndexOf(catalog,pet)/pageSize;
            int start=page*pageSize;
            for(int i=0;i<Math.Min(pageSize,catalog.Length-start);i++)
            {
                var entry=catalog[start+i];
                var face=UiKit.Panel("Pet"+entry.id,shelf.transform,entry.id==pet.id?GuildTheme.Sea:GuildTheme.Slate,13);
                Anchor(face.rectTransform,Vector2.one*.5f,new Vector2(-231+(i%4)*154,64-(i/4)*123),new Vector2(141,112));
                var art=Exhibit(face.transform,"Portrait",GuildCollection.Portrait(entry.id),0,14,74);
                if(enteringPage || previousPetGrade!=petGrade || previousPetPage!=page)
                    GuildMotion.Enter(art.rectTransform,Vector2.down*12,.7f,PageDelay+i*.022f,.21f,true);
                else if(entry.id==pet.id)GuildMotion.Pulse(art.rectTransform);
                Text(face.transform,entry.name,17,profile.Pets.Contains(entry.id)?Cream:Muted,new Vector2(0,-37),TextAnchor.MiddleCenter,138);
                var border=UiKit.Panel("Rarity",face.transform,entry.id==pet.id?GuildTheme.Amber:EquipmentCodex.TierColors[entry.grade],13,entry.id==pet.id?3:1);
                UiKit.Fill(border.rectTransform);Click(face,()=>{
                    if(selectedPet==entry.id)return;
                    GameSfx.Play("Guild/pet",.39f,.94f+entry.grade*.05f,priority:162);
                    selectedPet=entry.id;Refresh();
                },tap:false);
            }
            previousPetGrade=petGrade;previousPetPage=page;
            if(catalog.Length>pageSize)
            {
                int last=(catalog.Length-1)/pageSize;
                void Go(int target){selectedPet=catalog[target*pageSize].id;Refresh();}
                if(page>0) Button(shelf.transform,"PreviousPets","이전",PanelLight,new Vector2(-198,-149),new Vector2(100,48),20,()=>Go(page-1));
                Text(shelf.transform,$"{page+1} / {last+1}",19,Cream,new Vector2(0,-149),TextAnchor.MiddleCenter,120);
                if(page<last) Button(shelf.transform,"NextPets","다음",PanelLight,new Vector2(198,-149),new Vector2(100,48),20,()=>Go(page+1));
            }
            Text(shelf.transform,"출전한 펫만 발동   ·   5종 수집마다 성문 체력 +1",19,Cream,new Vector2(0,catalog.Length>pageSize?-192:-157),TextAnchor.MiddleCenter,616);
            if(owned)Button(stage.transform,"PetTeam","펫 관리",Gold,new Vector2(-191,-78),new Vector2(158,60),22,()=>{petChoice=pet.id;petRoute=0;OpenDesk(Desk.Pets);});
            else Button(stage.transform,"VisitPetSummons","펫 소환",Gold,new Vector2(-191,-78),new Vector2(158,60),22,()=>{summonPool=2;Open(Page.Summon);});
        }
        void BuyButton(Transform parent,int index,int x,int y,int width)
        {
            var offer=ExpeditionProfile.Offers[index];
            bool sold=profile.ExchangeLeft(index)==0;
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
                if(profile.BuyOffer(index)){
                    GameSfx.Play("Interface/purchase", .68f, priority: 139);
                    receipt=OfferContents(offer)+" 획득";Refresh();
                }
            }, tap: false);
            if(affordable)button.targetGraphic=GuildTheme.Inlay(buy.transform,Print.Primary);
            button.interactable=affordable;
        }
        void Pull(int amount)
        {
            if(tab!=Page.Summon || overlay || leaving || MenuTileWipe.Playing ||
                !profile.HasAccess(SummonGate(summonPool)) || !profile.CanOpen(amount))return;
            List<Loot> rewards;
            if(summonPool==2)
                rewards=profile.OpenPets(amount).Select(r=>new Loot(r.pet.name,r.pet.grade,GuildCollection.Portrait(r.pet.id),
                    r.stones==0?"신규":$"{GuildIcons.Stones} +{r.stones}")).ToList();
            else
                rewards=profile.OpenChest(amount,summonPool==1).Select(GearLoot).ToList();
            if(rewards.Count==0)return;
            PlayJournal.Update(d=>{
                if(summonPool==2)d.petDraws+=rewards.Count;
                else if(summonPool==1)d.accessoryDraws+=rewards.Count;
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
