using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // The figures on both receipts come from the change in the saved wallet.
    internal sealed class SupplyReceipt : MonoBehaviour
    {
        Text gold, stones, keys;
        PickupFlight flight;

        internal void Celebrate(SupplyAmounts before,SupplyAmounts after,RectTransform source=null)
        {
            if(flight)flight.Settle();
            if(!GuildSettings.Motion){UpdateTotals(after);return;}
            var row=(RectTransform)transform;
            if(!flight)flight=PickupFlight.Make(row);
            Vector2 start=source?(Vector2)row.InverseTransformPoint(source.TransformPoint(source.rect.center)):Vector2.up*154;
            void Stream(Text label,int slot,int prior,int total)
            {
                if(!label || total<=prior)return;
                var icon=label.transform.parent.Find("Icon").GetComponent<Image>();
                int parts=Mathf.Min(total-prior,5);
                for(int i=0;i<parts;i++){
                    int value=prior+(int)((long)(total-prior)*(i+1)/parts);
                    flight.Send(slot,icon.sprite,start,icon.rectTransform,(source?0:.14f)+.045f*slot+.055f*i,
                        new Vector2((i%2==0?1:-1)*(42+7*i),source?-28:50),()=>{
                            label.text="+"+value.ToString("N0");
                            if(value==total)GuildGlint.Scatter(icon.rectTransform);
                        });
                }
            }
            UpdateTotals(before);
            Stream(gold,0,before.Gold,after.Gold);
            Stream(stones,1,before.Stones,after.Stones);
            Stream(keys,2,before.Keys,after.Keys);
        }

        internal static SupplyReceipt Draw(GuildPostcard card, string id, SupplyAmounts paid)
        {
            int count = (paid.Gold > 0 ? 1 : 0) + (paid.Stones > 0 ? 1 : 0) + (paid.Keys > 0 ? 1 : 0);
            var row = card.Row(id, count == 1 ? 130 : 176);
            var receipt = row.gameObject.AddComponent<SupplyReceipt>();
            int position = 0;
            Text Item(string name, string caption, string art, Color32 light)
            {
                var cell = UiKit.Rect(name, row);
                UiKit.Place(cell, new Vector2((float)position/count,0), new Vector2((float)(position+1)/count,1), Vector2.zero, Vector2.zero);
                if (position++ > 0)
                {
                    var rule = UiKit.Panel("Divider",cell,new Color32(196,175,141,140),0);
                    UiKit.Place(rule.rectTransform, Vector2.zero, Vector2.up, new Vector2(0,17), new Vector2(1.5f,-17));
                }
                bool solo = count == 1;
                var centre = Vector2.one*.5f;
                var at = solo ? new Vector2(-83,0) : new Vector2(0,40);
                var halo = GuildPostcardGraphic.Make("Light",cell,GuildPostcardGraphic.Print.Display,light);
                var lightSize = new Vector2(solo?116:90, solo?74:56);
                UiKit.Place(halo.rectTransform,centre,centre,at-lightSize,at+lightSize);
                var icon = UiKit.Rect("Icon", cell).gameObject.AddComponent<Image>();
                icon.sprite = WatermillArt.Get("GuildUI/" + art);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                float half = solo ? 61 : 48;
                UiKit.Place(icon.rectTransform,centre,centre,at-Vector2.one*half,at+Vector2.one*half);
                var align = solo ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                var currency = card.Words("Currency",cell,caption,24,GuildPostcard.Muted,align);
                var number = card.Words("Amount",cell,"",solo?50:37,GuildPostcard.Wine,align);
                if (solo)
                {
                    UiKit.Place(currency.rectTransform,centre,centre,new Vector2(8,6),new Vector2(200,40));
                    UiKit.Place(number.rectTransform,centre,centre,new Vector2(8,-55),new Vector2(232,6));
                }
                else
                {
                    UiKit.Place(currency.rectTransform,Vector2.zero,Vector2.right,new Vector2(5,44),new Vector2(-5,77));
                    UiKit.Place(number.rectTransform,Vector2.zero,Vector2.right,new Vector2(5,0),new Vector2(-5,44));
                }
                float wait=.085f+(position-1)*.062f;
                GuildMotion.Enter(halo.rectTransform,Vector2.zero,.53f,wait,.31f,true);
                GuildMotion.Enter(icon.rectTransform,Vector2.down*12,.55f,wait+.03f,.285f);
                GuildGlint.Scatter(icon.rectTransform,wait+.14f);
                number.resizeTextMinSize = 15;
                return number;
            }

            if (paid.Gold > 0) receipt.gold = Item("Gold", "금화", "CoinStack", new Color32(202,147,53,255));
            if (paid.Stones > 0) receipt.stones = Item("Stones", "각인석", "SealStones", new Color32(153,109,168,255));
            if (paid.Keys > 0) receipt.keys = Item("Keys", "황동 열쇠", "ShopKey", new Color32(187,136,63,255));
            receipt.UpdateTotals(paid);
            return receipt;
        }

        internal void UpdateTotals(SupplyAmounts paid)
        {
            void Set(Text amount,int value)
            {
                if(!amount)return;
                string next="+"+value.ToString("N0");
                if(amount.text.Length>0 && amount.text!=next)
                    GuildMotion.Pulse(amount.rectTransform,.102f);
                amount.text=next;
            }
            Set(gold,paid.Gold);
            Set(stones,paid.Stones);
            Set(keys,paid.Keys);
        }
    }
}
