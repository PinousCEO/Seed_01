using System.Collections;
using UnityEngine;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        StoreRequest storeRequest;
        GuildPostcard storePage;
        const string SilkDescription="수첩·엽서 도장 · 깃발은 3장 돌파 후";

        static void SilkSample(Transform parent,float x,float y)
        {
            var sample=Box(parent,"Silk",x,y,168,136,.5f);
            PaintLandmark(sample,Painting("Plaza"),2,GuildLife.StarrySilk,168,136);
            var stamp=TrimStamp("SilkStamp",sample,GuildLife.StarrySilk);
            Anchor(stamp.rectTransform,Middle,new Vector2(55,-37),new Vector2(57,66));
            stamp.rectTransform.localRotation=Quaternion.Euler(0,0,-9);
        }
        static string DailyAdLimits()=>
            $"하루 소환 {RewardedAds.Cap(AdPlacement.FreeSummon)}회 · 원정 승리 보상 2배 {RewardedAds.Cap(AdPlacement.DoubleReward)}회";
        static string OtherAdLimits()=>
            "소환 횟수는 무기·장신구·펫이 함께 사용해요.";

        void Provisions(GuildPostcard c)
        {
            storePage=c;
            var shop=StoreBridge.Provider;
            if(shop==null){BookNote(c,"NoStore","스토어에 연결할 수 없어요.");return;}
            if(storeRequest?.Busy==true){
                BookNote(c,"Waiting","거래 확인 중입니다. 창을 닫아도 괜찮아요.");
                return;
            }
            if(profile.StorePending)BookNote(c,"RestoreFirst","다시 구매하기 전에 구매 내역을 복원해 주세요.");
            else foreach(var item in StoreBridge.Catalog){
                if(!item.Candidate)continue;
                c.Section("Package",item.Title+"  ·  "+item.Terms);
                if(item.Id==StoreBridge.Silk){
                    var preview=c.Row("Preview",154);
                    SilkSample(preview,-180,0);
                    c.Line(preview,"Details",SilkDescription,90,22,351,44,22,GuildPostcard.Ink,TextAnchor.MiddleCenter,.5f);
                    c.Line(preview,"Equip","조합 수첩의 복원 탭에서 착용",90,-22,351,44,21,GuildPostcard.Muted,TextAnchor.MiddleCenter,.5f);
                }else if(item.Id==StoreBridge.Pass){
                    BookNote(c,"How","영상 없이 보상을 받아요. 원정별 횟수 제한은 그대로예요.");
                    BookNote(c,"Limits",DailyAdLimits()+"\n"+OtherAdLimits(),76);
                }
                if(item.Owned(profile))BookNote(c,"Owned","보유 중");
                else {
                    var price=item.Quote(shop,profile);
                    if(price==null)BookNote(c,"Unavailable","현재 구매할 수 없어요.");
                    else BookAction(c,"Buy"+item.Id,price+"  ·  스토어에서 확인",()=>Request(item,price));
                }
            }
            BookAction(c,"Restore","구매 내역 복원",()=>Request(null,null),false);

            void Request(StoreProduct item,string price)
            {
                if(storeRequest?.Busy==true || !c || overlay!=c.transform)return;
                var request=storeRequest=new StoreRequest();
                bool Current()=>this && !leaving && StoreBridge.Provider==shop;
                request.Begin(shop,profile,item,price,Current,result=>{
                    string message=result switch {
                        StoreOutcome.Pending=>"거래 확인이 지연되고 있어요.",
                        StoreOutcome.Retry=>"일부 거래를 확인하지 못했어요.",
                        StoreOutcome.Empty=>item==null?"복원할 내역이 없어요.":"구매를 취소했어요.",
                        StoreOutcome.PriceChanged=>"상품 정보가 바뀌었어요. 다시 확인해 주세요.",
                        StoreOutcome.Unchanged=>"이미 처리한 거래입니다.",
                        StoreOutcome.Refunded=>"환불 내역을 반영했어요.",
                        _=>item==null?"구매 내역을 복원했어요.":item.Title+" 구매를 완료했어요."
                    };
                    if(storePage && overlay==storePage.transform)OpenDesk(Desk.Pass,message);
                    else RefreshWallet();
                });
                if(request.Busy){
                    OpenDesk(Desk.Pass);
                    StartCoroutine(WaitForStore(request));
                }
            }
        }

        static IEnumerator WaitForStore(StoreRequest request)
        {
            yield return new WaitForSecondsRealtime(60);
            request.Timeout();
        }
    }
}
