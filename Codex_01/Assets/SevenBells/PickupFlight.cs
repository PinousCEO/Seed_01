using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    // Small, non-modal variant for combat and receipts. It never grants items.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PickupFlight : MaskableGraphic
    {
        sealed class Piece
        {
            internal Vector2 start,bend,end;
            internal RectTransform face,goal;
            internal float time;
            internal int slot;
            internal Color tint;
            internal Action arrive;
        }
        const float Travel=.48f;
        readonly List<Piece> pieces=new();
        readonly Stack<RectTransform> idle=new();
        float nextSound;
        internal bool InFlight=>pieces.Count>0;
        internal static PickupFlight Make(RectTransform parent)
        {
            var layer=UiKit.Rect("Pickups",parent);
            UiKit.Fill(layer);
            var fx=layer.gameObject.AddComponent<PickupFlight>();
            fx.raycastTarget=false;
            return fx;
        }
        internal void Send(int slot,Sprite art,Vector2 origin,RectTransform target,float delay,Vector2 arc,Action arrive,Supply? material=null)
        {
            if(!GuildSettings.Motion){arrive();return;}
            float size=slot==3?74:54;
            RectTransform face;
            if(material.HasValue){
                face=Goods(transform,material.Value,0,0,size);
                Pin(face,0,0,size,size,.5f);
            }else if(idle.Count>0){
                face=idle.Pop();face.GetComponent<Image>().sprite=art;
                Pin(face,0,0,size,size,.5f);
                face.gameObject.SetActive(true);
            }else face=Badge(transform,art,0,0,size,.5f,"Pickup").rectTransform;
            face.localScale=Vector3.zero;
            pieces.Add(new Piece{face=face,goal=target,slot=slot,start=origin,time=-delay,
                tint=slot==1?new Color32(223,136,255,255):slot==3?new Color32(106,255,222,255):new Color32(255,196,65,255),
                bend=arc,arrive=arrive});
        }
        internal void Settle()
        {
            foreach(var p in pieces){
                p.arrive?.Invoke();
                Recycle(p);
            }
            pieces.Clear();SetVerticesDirty();
        }
        void Recycle(Piece p)
        {
            p.face.gameObject.SetActive(false);
            if(p.face.GetComponent<Image>())idle.Push(p.face);
            else Destroy(p.face.gameObject);
        }
        void Update()
        {
            if(pieces.Count==0)return;
            if(!GuildSettings.Motion){Settle();return;}
            for(int i=0;i<pieces.Count;){
                var p=pieces[i];
                p.time+=Time.deltaTime;
                if(p.time<0){i++;continue;}
                p.end=rectTransform.InverseTransformPoint(p.goal.position);
                float t=p.time/Travel;
                p.face.anchoredPosition=OrderRewardFlight.Path(p.start,p.end,p.bend,Mathf.Min(1,t));
                p.face.localRotation=Quaternion.Euler(0,0,Mathf.Sign(p.bend.x)*30*Mathf.Sin(t*Mathf.PI));
                float scale=p.goal.rect.width>p.face.rect.width
                    ? Mathf.SmoothStep(.53f,p.goal.rect.width/p.face.rect.width,t):1.23f-.62f*t*t;
                p.face.localScale=Vector3.one*(t>=1?0:Mathf.Min(1,t*8)*scale);
                if(t>=1 && p.arrive!=null){
                    p.arrive();p.arrive=null;
                    GuildMotion.Pulse(p.goal,.24f,0,.2f);
                    if(Time.time>=nextSound || p.slot==3){
                        nextSound=Time.time+.055f;
                        GameSfx.Play(p.slot==3?"Guild/claim":p.slot==1?"Guild/stone":"Guild/coin",
                            p.slot==3?.53f:.31f,1.04f+.035f*i,Mathf.Clamp(p.end.x/720,-.5f,.5f));
                    }
                }
                if(t<1.43f){i++;continue;}
                Recycle(p);pieces.RemoveAt(i);
            }
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach(var p in pieces){
                float t=p.time/Travel;
                if(t<0)continue;
                if(t<.67f)OrderRewardFlight.Spray(mesh,p.start,t*1.5f,55,p.tint);
                if(t<1.24f)OrderRewardFlight.Trail(mesh,p.start,p.end,p.bend,t,p.tint,p.slot==3?1.1f:.79f);
                if(t>=1)OrderRewardFlight.Spray(mesh,p.end,(t-1)*2.32f,40,p.tint);
            }
        }
    }

    public sealed partial class ExpeditionProgressView
    {
        PickupFlight sweep;
        RectTransform roomPrize;
        // Only the new room payment is shown. Loading the saved camp cannot replay it.
        internal void ShowRoomPayout(int room,SupplyAmounts paid,int boosts)
        {
            if(!paid.Any && boosts<=0)return;
            if(roomPrize)Destroy(roomPrize.gameObject);
            int count=(paid.Gold>0?1:0)+(paid.Stones>0?1:0)+(paid.Keys>0?1:0)+(boosts>0?1:0);
            float width=166+count*100;
            var safe=game.hud.safeContent;
            var center=(Vector2)pickupLayer.InverseTransformPoint(safe.TransformPoint(new Vector2(safe.rect.center.x,
                safe.rect.yMax-game.hud.HeaderDepth-30)));
            center.x+=Mathf.Min(0,safe.rect.width*.5f-188-width*.5f);
            var row=roomPrize=Plate(pickupLayer,"RoomPrize",center.x,center.y,width,50,new Color32(23,40,53,245),.5f);
            Text Label(float x,float span,Color tint,string initial){
                var label=UiKit.Label("Caption",row,UiKit.SemiBold,23,tint,TextAnchor.MiddleCenter);
                label.raycastTarget=false;label.text=initial;
                Pin(label.rectTransform,x,0,span,42);
                return label;
            }
            Label(83,155,Warm,room+"라운드 돌파");
            var fx=PickupFlight.Make(row);
            int index=0;
            void Reward(int slot,int amount,string sprite)
            {
                if(amount<=0)return;
                float x=184+100*index;
                var art=slot==3?null:WatermillArt.Get("GuildUI/"+sprite);
                var icon=slot==3?Goods(row,Supply.Speed,x,0,42):Badge(row,art,x,0,42).rectTransform;
                var value=Label(x+47,58,Color.white,"0");
                int parts=Mathf.Min(3,amount);
                for(int j=0;j<parts;j++){
                    int shown=amount*(j+1)/parts;
                    fx.Send(slot,art,Vector2.down*93,icon,index*.065f+j*.07f,new Vector2(55-52*j,-36),
                        ()=>value.text="+"+shown,slot==3?Supply.Speed:null);
                }
                index++;
            }
            Reward(0,paid.Gold,"CoinStack");Reward(1,paid.Stones,"SealStones");
            Reward(2,paid.Keys,"ShopKey");Reward(3,boosts,null);
            fx.transform.SetAsLastSibling();
            StartCoroutine(HidePrize(row));
        }
        System.Collections.IEnumerator HidePrize(RectTransform row)
        {
            var group=row.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts=false;
            yield return new WaitForSeconds(1.36f);
            if(GuildSettings.Motion)
                for(float t=0;row && t<.24f;t+=Time.deltaTime){group.alpha=1-t/.24f;yield return null;}
            if(row)Destroy(row.gameObject);
        }
        internal bool CollectingDrops=>sweep && sweep.InFlight;
        internal void CollectTreasure(int slot,int item,Vector3 origin,int sequence)
        {
            if(!sweep)sweep=PickupFlight.Make(pickupLayer);
            var target=game.hud.PurseIcon(slot);
            var art=slot==3?WatermillArt.ItemIcon(item)??EquipmentIcon(item):target.GetComponent<Image>().sprite;
            Vector2 point=sweep.rectTransform.InverseTransformPoint(origin);
            float arc=Mathf.Abs(point.x)>220?-Mathf.Sign(point.x):sequence%2==0?1:-1;
            sweep.Send(slot,art,point,target,0,new Vector2(arc*(56+sequence%4*17),-42),
                ()=>game.hud.StoreTreasure(slot));
        }
    }
}
