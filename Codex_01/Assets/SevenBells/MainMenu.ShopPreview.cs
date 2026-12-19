#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;
using UnityEngine;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        // The preview uses only catalog data and the real cosmetic artwork. No provider or save access.
        void ShowProductPreview(RectTransform parent)
        {
            static string Price(StoreProduct item)=>item.ProposedWon.ToString("N0",CultureInfo.InvariantCulture)+"원";

            var silk=StoreBridge.Find(StoreBridge.Silk);
            var cloth=Block(parent,silk.Id,0,162,656,190,Vellum,13);
            SilkSample(cloth.transform,-217,0);
            Caption(cloth.transform,silk.Title,-103,55,244,31,Ink);
            Caption(cloth.transform,Price(silk),157,55,143,26,GuildTheme.BrassInk,TextAnchor.MiddleRight);
            Caption(cloth.transform,SilkDescription,-103,4,402,23,Ink);
            Caption(cloth.transform,silk.Terms,-103,-46,402,21,GuildTheme.SecondaryInk);

            var pass=StoreBridge.Find(StoreBridge.Pass);
            var row=Block(parent,pass.Id,0,-40,656,184,Denim,13);
            Exhibit(row.transform,"Item",WatermillArt.Get("GuildUI/SupplyPass"),-255,0,104);
            Caption(row.transform,pass.Title,-176,56,332,29,Letter);
            Caption(row.transform,Price(pass),157,56,143,26,Vellum,TextAnchor.MiddleRight);
            Caption(row.transform,pass.Terms+" · 횟수 제한 유지",-176,14,478,21,Letter);
            Caption(row.transform,DailyAdLimits(),-176,-24,478,20,FinePrint);
            Caption(row.transform,OtherAdLimits(),-176,-55,478,20,FinePrint);

            var held=Block(parent,"HeldProducts",0,-221,656,150,Denim,13);
            Caption(held.transform,"판매 보류",-301,44,595,23,GuildTheme.Amber);
            int y=0;
            foreach(var item in StoreBridge.Catalog){
                if(item.Candidate)continue;
                var amount=item.Contents;
                string reward=$"{GuildIcons.Gold} {amount.Gold:N0} · {GuildIcons.Stones} {amount.Stones:N0}";
                if(amount.Keys>0)reward+=$" · {GuildIcons.Keys} {amount.Keys:N0}";
                Caption(held.transform,item.Title,-301,y,181,22,Letter);
                Caption(held.transform,reward,-112,y,304,20,FinePrint);
                Caption(held.transform,Price(item),194,y,106,21,FinePrint,TextAnchor.MiddleRight);
                y-=42;
            }
            Caption(parent,"개발용 가격안 · 실제 결제나 지급은 없습니다",-316,-326,632,20,FinePrint,TextAnchor.MiddleCenter);
        }
    }
}
#endif
