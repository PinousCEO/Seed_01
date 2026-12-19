using System;
using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    internal readonly struct StoreProof
    {
        internal readonly string Product,Transaction;
        internal readonly bool Revoked;
        internal StoreProof(string product,string transaction,bool revoked=false)
        { Product=product;Transaction=transaction;Revoked=revoked; }
    }

    // A real adapter must verify the current account and transactions on the server.
    // Return on Unity's thread: null means pending, an empty array means cancelled/empty.
    // Replay unacknowledged deliveries and permanent entitlements, never spent consumables.
    internal interface IVerifiedShop
    {
        string Price(string product);
        void Purchase(string id,Action<StoreProof[]> complete);
        void Restore(Action<StoreProof[]> complete);
        void Acknowledge(string transaction);
    }

    internal sealed class StoreProduct
    {
        internal readonly string Id,Title,Terms;
        internal readonly int ProposedWon;
        internal readonly bool Candidate;
        internal readonly SupplyAmounts Contents;

        internal StoreProduct(string id,string title,int proposedWon,string terms,bool candidate,SupplyAmounts contents=default)
        {
            Id=id;Title=title;ProposedWon=proposedWon;Terms=terms;Candidate=candidate;Contents=contents;
        }

        internal bool Owned(ExpeditionProfile profile)=>Id switch {
            StoreBridge.Starter=>profile.HasStarter,
            StoreBridge.Silk=>profile.HasSilk,
            StoreBridge.Pass=>profile.HasPass,
            _=>false
        };

        // The development price is never a fallback for a missing platform price.
        internal string Quote(IVerifiedShop shop,ExpeditionProfile profile)
        {
            if(shop==null || !Candidate || !profile.HasAccess(JourneyFeature.Summon) || profile.StorePending || Owned(profile))return null;
            if(Id==StoreBridge.Pass && (!StoreBridge.PassSalesEnabled || !RewardedAds.HasLiveProvider))return null;
            try {
                string price=shop.Price(Id);
                return string.IsNullOrWhiteSpace(price)?null:price;
            }
            catch(Exception){return null;}
        }
    }

    internal static class StoreBridge
    {
        internal const string Starter="sevenbells.expedition_starter", Forge="sevenbells.forge_supplies",
            Pass="sevenbells.reward_pass", Silk="sevenbells.starry_silk";
        // The legacy bundles remain recognizable on restore while new sales are on hold.
        internal static readonly StoreProduct[] Catalog={
            new(Silk,GuildLife.Trims[GuildLife.StarrySilk],3300,"영구 소장 · 전투 효과 없음",true),
            new(Pass,"광고 보상 즉시 받기",9900,"영구 적용 · 자동 갱신 없음",true),
            new(Starter,"첫 출정 꾸러미",3300,"계정당 1회",false,new SupplyAmounts(120,6,10)),
            new(Forge,"대장간 보급함",5500,"반복 구매",false,new SupplyAmounts(750,27,0))
        };
        internal static StoreProduct Find(string id)=>Array.Find(Catalog,p=>p.Id==id);
        internal static IVerifiedShop Provider {get;set;}
        // Explicit launch gate, independent of SDK availability and permanent ownership.
        internal static bool PassSalesEnabled {get;set;}
        internal static bool Ready=>Provider!=null;
    }

    internal enum StoreOutcome { Pending, Retry, Empty, Unchanged, Updated, Refunded, PriceChanged }

    // One outstanding request per menu. Late deliveries are picked up by Restore.
    internal sealed class StoreRequest
    {
        Action<StoreProof[]> finish;
        internal bool Busy=>finish!=null;
        internal void Timeout()=>finish?.Invoke(null);

        internal void Begin(IVerifiedShop shop,ExpeditionProfile profile,StoreProduct product,string quote,
            Func<bool> active,Action<StoreOutcome> complete)
        {
            if(Busy)return;
            if(shop==null || !active()){complete(StoreOutcome.Retry);return;}
            if(product!=null && profile.StorePending){complete(StoreOutcome.Pending);return;}
            if(product!=null && (StoreBridge.Find(product.Id)!=product || quote==null || quote!=product.Quote(shop,profile))){
                complete(StoreOutcome.PriceChanged);return;
            }
            // Record intent before handing control to the platform, including a possible process exit.
            if(product!=null && !profile.SetStorePending(true)){complete(StoreOutcome.Retry);return;}
            bool finished=false;
            void Done(StoreProof[] order)
            {
                if(finished)return;
                finished=true;
                finish=null;
                if(!active())return;
                var result=Deliver(shop,profile,product,order);
                if(!profile.SetStorePending(result==StoreOutcome.Pending || result==StoreOutcome.Retry))
                    result=StoreOutcome.Retry;
                complete(result);
            }
            finish=Done;
            try {
                if(product==null)shop.Restore(Done);
                else shop.Purchase(product.Id,Done);
            }
            catch(Exception) when(!finished){Done(null);}
        }

        static StoreOutcome Deliver(IVerifiedShop shop,ExpeditionProfile profile,StoreProduct requested,StoreProof[] order)
        {
            if(order==null)return StoreOutcome.Pending;
            if(order.Length==0)return StoreOutcome.Empty;
            // Coalesce duplicate callbacks within a batch. A refund wins in either order.
            var unique=new Dictionary<string,StoreProof>(StringComparer.Ordinal);
            var conflicts=new HashSet<string>(StringComparer.Ordinal);
            bool retry=false,updated=false,revoked=false;
            foreach(var proof in order){
                if(string.IsNullOrWhiteSpace(proof.Transaction)){retry=true;continue;}
                if(unique.TryGetValue(proof.Transaction,out var prior)){
                    if(prior.Product!=proof.Product)conflicts.Add(proof.Transaction);
                    if(prior.Revoked)continue;
                }
                unique[proof.Transaction]=proof;
            }
            foreach(var proof in unique.Values){
                if(conflicts.Contains(proof.Transaction) || requested!=null && requested.Id!=proof.Product){
                    retry=true;continue;
                }
                try {
                    if(!profile.Apply(proof,out bool changed)){retry=true;continue;}
                    updated|=changed;
                    revoked|=changed && proof.Revoked;
                    shop.Acknowledge(proof.Transaction);
                }
                catch(Exception){retry=true;} // Keep the order pending if persistence or acknowledgement failed.
            }
            if(retry)return StoreOutcome.Retry;
            return revoked?StoreOutcome.Refunded:updated?StoreOutcome.Updated:StoreOutcome.Unchanged;
        }
    }

    public sealed partial class ExpeditionProfile
    {
        // Preserve the v1 product/transaction format, including already refunded transactions.
        [SerializeField] List<string> receipts,refunds;
        [SerializeField] bool starterReceived,ownsPass,storePending;
        internal bool StorePending=>storePending;
        internal bool SetStorePending(bool pending)
        {
            if(storePending==pending)return true;
            storePending=pending;
            try { Save();return true; }
            catch(Exception){storePending=!pending;return false;}
        }
        internal bool HasStarter=>starterReceived;
        internal bool HasPass=>ownsPass;
        internal bool HasSilk=>Village.Owned(GuildLife.StarrySilk);

        static bool Matches(string token,string id)=>token!=null && token.StartsWith(id+"/",StringComparison.Ordinal)
            && !string.IsNullOrWhiteSpace(token.Substring(id.Length+1)) && token.Length<=id.Length+257;
        void RestoreStore()
        {
            bool Active(string id)=>receipts?.Exists(x=>Matches(x,id) && refunds?.Contains(x)!=true)==true;
            starterReceived|=receipts?.Exists(x=>Matches(x,StoreBridge.Starter))==true;
            ownsPass=Active(StoreBridge.Pass);
            Village.SetSilk(Active(StoreBridge.Silk));
        }

        internal bool Apply(StoreProof proof)=>Apply(proof,out _);
        internal bool Apply(StoreProof proof,out bool changed)
        {
            changed=false;
            var product=StoreBridge.Find(proof.Product);
            if(product==null || string.IsNullOrWhiteSpace(proof.Transaction) || proof.Transaction.Length>256)return false;
            receipts??=new List<string>();refunds??=new List<string>();
            foreach(var other in StoreBridge.Catalog){
                if(other==product)continue;
                string alternate=other.Id+"/"+proof.Transaction;
                if(receipts.Contains(alternate) || refunds.Contains(alternate))return false;
            }
            string token=product.Id+"/"+proof.Transaction;
            if(refunds.Contains(token) || !proof.Revoked && receipts.Contains(token))return true;

            var before=Wallet;
            int trim=Village.Trim;
            bool starter=starterReceived;
            var ledger=proof.Revoked?refunds:receipts;
            if(!proof.Revoked && !product.Owned(this)){
                var amount=product.Contents;
                if(silver>int.MaxValue-amount.Gold || seals>int.MaxValue-amount.Stones || tickets>int.MaxValue-amount.Keys)return false;
                silver+=amount.Gold;seals+=amount.Stones;tickets+=amount.Keys;
                changed=true;
            }
            // Never create a negative wallet for a spent bundle. A refund permanently blocks replay.
            ledger.Add(token);
            RestoreStore();
            try { Save(); }
            catch {
                ledger.Remove(token);
                silver=before.Gold;seals=before.Stones;tickets=before.Keys;
                starterReceived=starter;
                RestoreStore();Village.Wear(trim);
                throw;
            }
            changed|=proof.Revoked;
            RewardedAds.AdFree=ownsPass;
            return true;
        }
    }
}
