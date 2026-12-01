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
        async Task PresentSpell(int id,int[] cells){
            int element=id/10,shape=id%10;
            spellCaption.text=RaidCodex.SpellNames[id];spellCaption.color=MangaImpact.Inks[element];spellCaption.enabled=true;
            var cancellation=destroyCancellationToken;
            try{
                await court.PlayWorldSpell(element,shape,cells,BellBattle.Columns/2,1f,cancellation);
            }finally{if(this)spellCaption.enabled=false;}
        }
        internal void BreachFlash(int cell,bool shield){
            InkTransition.Strike(spellLayer,shield);
            MangaImpact.Play(spellLayer,CellUI(cell),250,shield?4:0,8,.62f,true);
            var target=spellLayer.InverseTransformPoint(gateHealth.fill.parent.position);
            MangaImpact.Play(spellLayer,target,190,shield?4:0,5,.48f,true);
            GameSfx.Play(shield ? "Board/shield_block" : "Board/breach", .78f, priority: 122);
        }
    }
}
