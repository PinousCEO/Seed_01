using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        void Backpack()
        {
            float k=Mathf.Min(bounds.width,bounds.height)/48;
            Color ink=new Color32(50,27,33,255), shade=new Color32(110,49,25,255);
            Color hide=new Color32(193,90,39,255), amber=new Color32(255,178,74,255);
            Color light=new Color32(255,243,165,255), gold=new Color32(251,187,42,255);
            Color sea=new Color32(28,102,109,255),foam=new Color32(107,231,207,255);
            void Patch(float x,float y,float w,float h,float cut,Color low,Color high)
                =>Bevel(new Rect((x-w*.5f)*k,(y-h*.5f)*k,w*k,h*k),cut*k,low,high);
            Patch(0,16,17,14,5,ink,ink);
            Patch(0,16,13,10,4,hide,amber);
            Patch(0,15,8,7,3,ink,ink);
            Patch(0,-8,46,23,5,ink,ink);
            Patch(0,-8,43,19,4,shade,amber);
            Patch(0,-2,38,40,8,ink,ink);
            Patch(0,-2,34,36,6,shade,hide);
            Patch(0,-10,28,17,4,ink,shade);
            Patch(0,-10,25,13,3,sea,foam);
            Patch(0,6,37,19,6,ink,ink);
            Patch(0,7,34,16,5,hide,amber);
            for(int i=-1;i<=1;i+=2){
                Patch(i*11,5,4,20,1,shade,shade);
                Patch(i*11,2,6,5,1,gold,light);
            }
            Patch(0,0,13,14,4,ink,ink);
            Patch(0,0,10,11,3,gold,light);
            Patch(0,0,5,6,1,shade,amber);
            Patch(0,-14,17,1.5f,0,sea,sea);
        }
    }

    public sealed partial class ExpeditionHud
    {
        RectTransform purse;
        readonly RectTransform[] purseIcons=new RectTransform[4];
        readonly Text[] purseAmounts=new Text[4];
        readonly int[] collected=new int[4];
        internal RectTransform PurseIcon(int slot)=>purseIcons[slot];
        static RectTransform Backpack(Transform parent,float x)
        {
            var bag=GuildPostcardGraphic.Make("Backpack",parent,GuildPostcardGraphic.Print.Backpack);
            Pin(bag.rectTransform,x,0,45,45);
            return bag.rectTransform;
        }

        // Leave the right-hand controls, pin action and the chapter title in their own spaces.
        float PurseMargin(bool pin)
        {
            float edge=pin?-264:-159;
            if(!purse)return edge;
            for(int i=0;i<2;i++)purseIcons[i].parent.gameObject.SetActive(!pin);
            purse.anchoredPosition=new Vector2(edge-123,0);
            return edge-(pin?94:256);
        }
        internal void BuildPurse()
        {
            purse=UiKit.Rect("ExpeditionPurse",header);
            Pin(purse,0,0,246,56,1);
            var loot=game.Loot;
            void Slot(int slot,int x,int amount,string art)
            {
                bool bag=slot==3;
                var cell=Plate(purse,bag?"LootBag":"LootBalance"+slot,x,0,bag?82:76,54,
                    bag?new Color32(41,80,82,255):new Color32(24,39,52,255));
                purseIcons[slot]=bag?Backpack(cell,25):Badge(cell,WatermillArt.Get("GuildUI/"+art),21,0,38).rectTransform;
                var count=purseAmounts[slot]=UiKit.Label("Count",cell,UiKit.SemiBold,23,slot==0?Warm:Color.white,TextAnchor.MiddleCenter);
                Pin(count.rectTransform,bag?61:55,0,38,42);
                count.resizeTextForBestFit=true;count.resizeTextMinSize=13;count.resizeTextMaxSize=23;
                count.raycastTarget=false;count.text=amount.ToString();
                collected[slot]=amount;
                if(bag)Press(cell,"OpenLootBag",OpenLootBag);
            }
            Slot(0,38,loot.Gold,"CoinStack");
            Slot(1,120,loot.Stones,"SealStones");
            Slot(3,205,loot.Items.Count,null);
            if(game.Battle.Dungeon>0){
                game.roomTitle.resizeTextMinSize=22;
                chapter.resizeTextMinSize=14;
            }
            ReservePinSpace(game.threadButton.gameObject.activeSelf,true);
        }

        internal void StoreTreasure(int slot)
        {
            purseAmounts[slot].text=(++collected[slot]).ToString();
            GuildGlint.Scatter(purseIcons[slot]);
            GuildMotion.Pulse(purseAmounts[slot].rectTransform,.24f);
        }

        void OpenLootBag()
        {
            if(!game.CanPause || paused || game.archive.IsOpen || game.progression.CollectingDrops)return;
            Pause();
            if(!paused)return;
            var c=Page(null,"TreasureList","전리품 가방");
            c.Space(18);
            void Balances(string title,int gold,int stones,int gear,Color color){
                var row=c.Row(title,72);
                var band=Plate(row,"Background",0,0,560,68,color,.5f);
                c.Line(band,"Title",title,91,0,160,52,25,Warm);
                c.Line(band,"Money",$"{GuildIcons.Gold} {gold}    {GuildIcons.Stones} {stones}",274,0,205,50,25,Color.white);
                Backpack(band,422);
                c.Line(band,"Items",gear+"개",493,0,79,48,24,Color.white);
            }
            Balances("가방에 담김",collected[0],collected[1],collected[3],Night);
            var loot=game.Loot;
            int pending=loot.Items.Count-collected[3];
            Balances("바닥에 남음",loot.Gold-collected[0],loot.Stones-collected[1],pending,new Color32(48,89,95,255));
            c.Space(10);
            c.Words("Hint",c.Row("Timing",64),"바닥의 전리품은 라운드가 끝나면 자동으로 담깁니다.",22,Muted,TextAnchor.MiddleCenter);
            c.TearLine();c.Space(12);
            c.Section("Gear","이번 원정의 장비");
            if(loot.Items.Count==0){
                c.Words("Empty",c.Row("NoItems",82),"아직 발견한 장비가 없습니다.",24,Muted,TextAnchor.MiddleCenter);
            }else{
                for(int i=loot.Items.Count-1;i>=0;i--){
                    int id=loot.Items[i];
                    var row=c.Row("Item"+i,72);
                    Badge(row,WatermillArt.ItemIcon(id)??game.progression.EquipmentIcon(id),42,0,60);
                    c.Line(row,"Name",EquipmentCodex.Name(id),254,0,334,54,25,Night,TextAnchor.MiddleLeft);
                    bool stored=i<collected[3];
                    c.Line(row,"State",stored?"보관 완료":"회수 대기",489,0,137,50,23,stored?Jade:Wine);
                }
            }
            c.Space(20);
            var back=c.Button(c.Row("Bottom",84),"LeaveBag","전투 계속",true);
            back.onClick.AddListener(Resume);c.Finish(back);
        }
    }
}
