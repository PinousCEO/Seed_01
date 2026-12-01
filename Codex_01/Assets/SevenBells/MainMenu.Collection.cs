using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        int petGrade, selectedPet, summonPool;
        static readonly string[] PoolNames={"장비","장신구","펫"};
        static readonly string[] PoolIcons={"Plaza/gear","Plaza/accessories","Plaza/pets"};

        Image Shelf(Transform parent,string name,float x,float y,float w,float h)
        {
            var board=UiKit.Panel(name,parent,new Color32(25,50,57,246),16);
            Anchor(board.rectTransform,Bottom,new Vector2(x,y),new Vector2(w,h));
            var edge=UiKit.Panel("BrassEdge",board.transform,new Color32(195,161,100,255),16,2);
            UiKit.Fill(edge.rectTransform);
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
            Header("동행 수첩",$"원정 동행   ·   {profile.Pets.Count} / {pets.Length}");
            var stage=Shelf(pages,"CompanionProfile",0,625,644,261);
            Exhibit(stage.transform,"Portrait",GuildCollection.Portrait(pet.id),-191,3,198);
            Text(stage.transform,EquipmentCodex.TierNames[pet.grade]+"  ·  "+(owned?"보유 중":"미보유"),21,EquipmentCodex.TierColors[pet.grade],new Vector2(91,83),TextAnchor.MiddleLeft,340);
            Text(stage.transform,pet.name,38,Cream,new Vector2(91,38),TextAnchor.MiddleLeft,340);
            Text(stage.transform,pet.skill+"   ·   "+pet.period+"턴",25,Gold,new Vector2(91,-14),TextAnchor.MiddleLeft,340);
            Text(stage.transform,pet.Rule,21,Cream,new Vector2(91,-73),TextAnchor.MiddleLeft,340);
            var shelf=Shelf(pages,"CompanionRegister",0,262,660,438);
            for(int i=0;i<EquipmentCodex.TierNames.Length;i++)
            {
                int grade=i;
                Button(shelf.transform,"Grade"+i,EquipmentCodex.TierNames[i],petGrade==i?Gold:PanelLight,
                    new Vector2(-252+i*126,169),new Vector2(116,63),22,()=>{petGrade=grade;selectedPet=pets.First(p=>p.grade==grade).id;Refresh();});
            }
            const int pageSize=8;
            int page=Array.IndexOf(catalog,pet)/pageSize;
            int start=page*pageSize;
            for(int i=0;i<Math.Min(pageSize,catalog.Length-start);i++)
            {
                var entry=catalog[start+i];
                var face=UiKit.Panel("Pet"+entry.id,shelf.transform,entry.id==pet.id?new Color32(85,104,87,255):new Color32(45,74,79,255),13);
                Anchor(face.rectTransform,Vector2.one*.5f,new Vector2(-231+(i%4)*154,64-(i/4)*123),new Vector2(141,112));
                Exhibit(face.transform,"Portrait",GuildCollection.Portrait(entry.id),0,14,74);
                Text(face.transform,entry.name,17,profile.Pets.Contains(entry.id)?Cream:Muted,new Vector2(0,-37),TextAnchor.MiddleCenter,138);
                var border=UiKit.Panel("Rarity",face.transform,EquipmentCodex.TierColors[entry.grade],13,entry.id==pet.id?4:1);
                UiKit.Fill(border.rectTransform);Click(face,()=>{selectedPet=entry.id;Refresh();});
            }
            if(catalog.Length>pageSize)
            {
                int last=(catalog.Length-1)/pageSize;
                void Go(int target){selectedPet=catalog[target*pageSize].id;Refresh();}
                if(page>0) Button(shelf.transform,"PreviousPets","이전",PanelLight,new Vector2(-198,-149),new Vector2(100,48),20,()=>Go(page-1));
                Text(shelf.transform,$"{page+1} / {last+1}",19,Cream,new Vector2(0,-149),TextAnchor.MiddleCenter,120);
                if(page<last) Button(shelf.transform,"NextPets","다음",PanelLight,new Vector2(198,-149),new Vector2(100,48),20,()=>Go(page+1));
            }
            Text(shelf.transform,"보유하면 자동 발동 · 라운드가 바뀌어도 턴을 이어 셉니다",19,Cream,new Vector2(0,catalog.Length>pageSize?-192:-157),TextAnchor.MiddleCenter,616);
            Button(stage.transform,"VisitPetSummons","펫 소환",Gold,new Vector2(-191,-113),new Vector2(146,51),20,()=>{summonPool=2;Open(Page.Summon);});
        }
        void BuyButton(Transform parent,int index,int x,int y,int width)
        {
            var offer=ExpeditionProfile.Offers[index];
            bool affordable=profile.Gold>=offer.silver;
            var buy=Block(parent,"Purchase"+index,x,y,width,69,affordable?Vellum:Denim,12);
            Exhibit(buy.transform,"Silver",WatermillArt.Get("silver"),-width*.27f,0,37);
            Caption(buy.transform,offer.silver.ToString(),-width*.15f,0,width*.55f,25,affordable?Midnight:FinePrint,TextAnchor.MiddleCenter);
            Click(buy,()=>{
                if(profile.BuyOffer(index)){
                    GameSfx.Play("Interface/purchase", .68f, priority: 139);
                    receipt=offer.Contents+" 획득";Refresh();
                }
            }, tap: false).interactable=affordable;
        }
        void Pull(int amount)
        {
            if(overlay || leaving || !profile.CanOpen(amount))return;
            List<Loot> rewards;
            if(summonPool==2)
                rewards=profile.OpenPets(amount).Select(r=>new Loot(r.pet.name,r.pet.grade,GuildCollection.Portrait(r.pet.id),
                    r.stones==0?"신규":"각인석 +"+r.stones)).ToList();
            else
                rewards=profile.OpenChest(amount,summonPool==1).Select(GearLoot).ToList();
            if(rewards.Count==0)return;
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
