using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class MonsterDamageLedger : MonoBehaviour
    {
        public Button open,close;
        public GameObject sheet;
        public Text heading,total,empty;
        public Text[] names,values;
        public RectTransform[] bars;
        public RawImage[] portraits;
        SevenBellsGame game;
        public void Initialize(SevenBellsGame owner){
            game=owner;open.onClick.AddListener(Show);close.onClick.AddListener(Hide);Hide();
        }
        public void Hide(){sheet.SetActive(false);open.transform.parent.gameObject.SetActive(true);}
        static void SetHeightPosition(RectTransform item,float y){
            item.anchoredPosition=new Vector2(item.anchoredPosition.x,y);
        }
        void Show(){
            var battle=game.Battle;if(!game.hud.IsPaused || battle==null)return;
            int sum=0,biggest=1,count=0;
            foreach(var entry in battle.damageBySpecies){sum+=entry.hp;biggest=Mathf.Max(biggest,entry.hp);}
            for(int kind=0;kind<5;kind++){
                int id=battle.Scenery*5+kind;var entry=battle.damageBySpecies[id];
                if(entry.hits==0)continue;
                int i=count++;names[i].transform.parent.gameObject.SetActive(true);
                names[i].text=battle.EnemyName(kind);
                values[i].text=entry.hp+" 피해    "+entry.hits+"타"+(entry.armor>0?"    방어도 흡수 "+entry.armor:"");
                bars[i].anchorMax=new Vector2(entry.hp/(float)biggest,1);
                var tex=battle.Dungeon==1?Resources.Load<Texture2D>("Watermill/VaultGuard"+kind):WatermillArt.Specimen(id,game.court.chapterArt.monsterRosters[battle.Scenery].roles[kind].material.mainTexture);
                portraits[i].texture=tex;
                float scale=Mathf.Min(62f/tex.width,58f/tex.height);
                portraits[i].rectTransform.sizeDelta=new Vector2(tex.width,tex.height)*scale;
            }
            for(int i=count;i<names.Length;i++)names[i].transform.parent.gameObject.SetActive(false);
            // Fit the pause sheet to the number of species encountered this expedition.
            int slots=Mathf.Max(1,count);
            float inset=(names.Length-slots)*42.5f;
            var rect=(RectTransform)sheet.transform;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,724-2*inset);
            SetHeightPosition(heading.rectTransform,284-inset);
            SetHeightPosition(total.rectTransform,216-inset);
            SetHeightPosition((RectTransform)close.transform,-282+inset);
            for(int i=0;i<count;i++)SetHeightPosition((RectTransform)names[i].transform.parent,144-inset-i*85);
            SetHeightPosition(empty.rectTransform,144-inset);
            empty.enabled=count==0;total.text="이번 원정   ·   누적 HP 피해   "+sum;
            open.transform.parent.gameObject.SetActive(false);
            sheet.SetActive(true);sheet.transform.SetAsLastSibling();
        }
    }
}
