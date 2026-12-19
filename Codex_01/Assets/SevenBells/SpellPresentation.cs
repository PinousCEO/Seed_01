using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class SevenBellsGame
    {
        public RectTransform spellLayer;
        public Text spellCaption;
        internal Vector2 CellUI(int cell){
            var point=court.lens.WorldToViewportPoint(court.groundCells[cell].transform.position);
            var view=court.viewport.rectTransform;var local=Rect.NormalizedToPoint(view.rect,new Vector2(point.x,point.y));
            return spellLayer.InverseTransformPoint(view.TransformPoint(local));
        }
        async Task PresentSpell(int id,int[] cells,System.Func<int,Task> contact){
            int element=id/10,shape=id%10;
            spellCaption.enabled=false;
            var cancellation=destroyCancellationToken;
            try{
                await court.PlayWorldSpell(element,shape,cells,BellBattle.Columns/2,1f,cancellation,contact);
            }finally{if(this)spellCaption.enabled=false;}
        }
        void GuideOpeningVolley(RuneMatch match)
        {
            var target=Battle.VolleyTarget(match);
            if(target==null)return;
            int lane=BellBattle.LaneForRune(match.origin);
            Vector2 start=spellLayer.InverseTransformPoint(tiles[match.origin].transform.position);
            var gate=CellUI(lane);
            var stop=CellUI(target.Cell);
            var ink=MangaImpact.Inks[match.color];
            StartCoroutine(OpeningTrace(start,gate,stop,ink));
        }
        System.Collections.IEnumerator OpeningTrace(Vector2 start,Vector2 gate,Vector2 stop,Color ink)
        {
            var trace=UiKit.Rect("OpeningVolley",spellLayer);
            var dots=new Image[9];
            for(int i=0;i<dots.Length;i++){
                var dot=UiKit.Panel("Trail",trace,ink,6);
                dot.raycastTarget=false;
                dots[i]=dot;
            }
            for(float elapsed=0;elapsed<.54f;elapsed+=Time.deltaTime){
                for(int i=0;i<dots.Length;i++){
                    float t=Mathf.Clamp01((elapsed-i*.016f)/.32f);
                    var dot=dots[i];
                    dot.rectTransform.anchoredPosition=t<.42f?Vector2.Lerp(start,gate,t/.42f):Vector2.Lerp(gate,stop,(t-.42f)/.58f);
                    dot.rectTransform.sizeDelta=Vector2.one*(12-i*.82f);
                    ink.a=.80f*Mathf.Sin(Mathf.PI*t);
                    dot.color=ink;
                }
                yield return null;
            }
            Destroy(trace.gameObject);
        }
        internal void BreachFlash(int cell,bool shield){
            InkTransition.Strike(spellLayer,shield);

            GameSfx.Play(shield ? "Board/shield_block" : "Board/breach", .78f, priority: 122);
        }
    }
}
