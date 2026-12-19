using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    public sealed class MonsterDamageLedger : MonoBehaviour
    {
        // References are serialized in the original player scene.
        public Button open,close;
        public GameObject sheet;
        public Text heading,total,empty;
        public Text[] names,values;
        public RectTransform[] bars;
        public RawImage[] portraits;
        SevenBellsGame game;

        public void Initialize(SevenBellsGame owner)
        {
            game=owner;
            open.onClick.AddListener(Show);
        }

        public void Hide()=>game.hud.BackToPause();

        Texture Portrait(BellBattle battle,int id)
        {
            int kind=id%5;
            if(battle.Workshop!=null)return GameContent.Load<Texture2D>(battle.Workshop.Route.TexturePath("guard"+kind));
            if(battle.Dungeon==1)return GameContent.Load<Texture2D>("Watermill/VaultGuard"+kind);
            return WatermillArt.Specimen(id,game.court.chapterArt.monsterRosters[id/5].roles[kind].material.mainTexture);
        }

        void Show()
        {
            var b=game.Battle;
            if(!game.hud.IsPaused || b==null || !open.gameObject.activeInHierarchy)return;
            var entries=b.damageBySpecies;
            // Workshops use a three-member roster. The other two slots have no
            // portrait or name even though the combat table reserves all five.
            var ranking=Enumerable.Range(b.Scenery*5,5)
                .Where(id=>entries[id].hits>0 && (b.Workshop==null || (id%5 is 0 or 1 or 3)))
                .OrderByDescending(id=>entries[id].hp).ThenByDescending(id=>entries[id].hits).ToArray();
            names=new Text[ranking.Length];values=new Text[ranking.Length];
            bars=new RectTransform[ranking.Length];portraits=new RawImage[ranking.Length];
            long sum=ranking.Sum(id=>(long)entries[id].hp);
            var c=game.hud.Page(open,"DamageLedger","마물별 피해");
            sheet=c.gameObject;
            heading=c.Sheet.Find("ResultBanner/Heading").GetComponent<Text>();
            c.Space(22);
            var report=c.Row("Report",86);
            Plate(report,"Ink",0,0,560,86,Night,.5f);
            c.Line(report,"Label","누적 피해",86,0,122,48,23,Color.white);
            total=c.Line(report,"Total",sum.ToString("N0"),273,0,281,60,37,Warm);
            c.Line(report,"Hits",ranking.Sum(id=>entries[id].hits).ToString("N0")+"회 적중",454,0,163,40,22,Color.white,TextAnchor.MiddleRight);
            c.Space(12);
            if(ranking.Length==0)
            {
                var blank=c.Row("NoDamage",190);
                var motif=GuildPostcardGraphic.Make("Emblem",blank,GuildPostcardGraphic.Print.Cup);
                Pin(motif.rectTransform,0,32,95,95,.5f);
                empty=c.Line(blank,"Empty","첫 타격 후 피해 기록이 표시돼요.",0,-51,534,52,24,Muted,TextAnchor.MiddleCenter,.5f);
            }
            for(int i=0;i<ranking.Length;i++)
            {
                int id=ranking[i];
                var hit=entries[id];
                var line=c.Row("Enemy"+id,118);
                var rim=Plate(line,"Frame",50,0,94,94,i==0?Warm:new Color32(215,211,193,255));
                Plate(rim,"Mat",0,0,86,86,new Color32(255,249,229,255),.5f);
                var tex=Portrait(b,id);
                var icon=portraits[i]=UiKit.Rect("Portrait",rim).gameObject.AddComponent<RawImage>();
                icon.texture=tex;
                icon.enabled=tex;
                icon.raycastTarget=false;
                if(tex)
                {
                    float k=79f/Mathf.Max(tex.width,tex.height);
                    Pin(icon.rectTransform,0,0,k*tex.width,k*tex.height,.5f);
                }
                names[i]=c.Line(line,"Name",b.EnemyName(id%5),244,33,246,41,25,Night);
                values[i]=c.Line(line,"Damage",hit.hp.ToString("N0"),457,33,195,45,30,Jade,TextAnchor.MiddleRight);
                float share=sum>0?hit.hp/(float)sum:0;
                var track=Plate(line,"Track",338,0,432,14,new Color32(221,212,192,255));
                var fill=UiKit.Panel("Share",track,i==0?new Color32(23,148,140,255):new Color32(75,158,169,255),6);
                bars[i]=fill.rectTransform;
                UiKit.Place(bars[i],Vector2.zero,new Vector2(share,1),Vector2.zero,Vector2.zero);
                fill.enabled=hit.hp>0;
                string info=$"{hit.hits:N0}회 적중"+(hit.armor>0?$"   ·   방어 흡수 {hit.armor:N0}":"");
                c.Line(line,"Hits",info,283,-31,324,36,21,Muted);
                c.Line(line,"Percent",sum==0?"—":$"{share*100:0.#}%",500,-31,105,36,21,Jade,TextAnchor.MiddleRight);
                GuildMotion.Row(line,i);
                GuildMotion.Fill(bars[i],.07f+.04f*i);
            }
            c.Space(12);
            c.TearLine();
            c.Space(22);
            close=c.Button(c.Row("Back",78),"CloseDamage","돌아가기",true);
            close.onClick.AddListener(Hide);
            c.Finish(close);
        }
    }
}
