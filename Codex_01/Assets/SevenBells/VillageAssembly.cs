using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.PlazaVillage;
using static SevenBells.VillageJoinery;
using static UnityEngine.Mathf;

namespace SevenBells
{
    // The map and the open town book assemble the same pieces from the saved clock.
    // Only the crew and the pulley use local animation time.
    internal sealed class VillageAssembly
    {
        static readonly float[] Stages={0,.14f,.27f,.40f,.53f,.61f,.76f,.82f,.85f,.90f,.95f};
        static readonly Rect Footing=UV(22,156,383,237),Timbers=UV(428,56,394,338);
        readonly int id;
        readonly float w;
        readonly RawImage footing,frame,cart,bench,stack,logs,tiles;
        readonly VillageJoinery paving,rim,lower,rafters;
        readonly SquareTable square;
        readonly RectTransform crane,cable,bundle;
        readonly VillageBuilders team;
        int stage=-1,level=-1;
        internal readonly RectTransform Root;
        readonly List<RawImage> pieces=new();
        readonly HashSet<RawImage> installed=new();
        readonly List<(RectTransform part,Vector2 seat)> lowering=new();
        float placedAt;

        void Settle(float amount)
        {
            foreach(var item in lowering)item.part.anchoredPosition=item.seat+Vector2.up*(amount*w*.065f);
            if(amount==0)lowering.Clear();
        }

        readonly bool portrait;
        internal VillageAssembly(Transform parent,int id,float width,bool portrait=false)
        {
            this.id=id;this.portrait=portrait;
            w=width;
            Root=UiKit.Rect("InProgress",parent);
            Spot(Root,0,0,w,w*1.1f,0,1);
            RawImage Wood(string name,Rect uv,float span,float x,float foot)
            {
                var piece=Part(Root,name,Works,uv);
                Spot(piece.rectTransform,x*w,foot*w,w*span,w*span*uv.height/uv.width,.5f,0);
                return piece;
            }
            bool plaza=id==TownBook.Plaza;
            var shade=UiKit.Rect("BaseShadow",Root).gameObject.AddComponent<VillageAccents>();
            shade.raycastTarget=false;
            Spot(shade.rectTransform,.5f*w,.897f*w,w*.98f,w*.42f);
            shade.SetShade();
            if(plaza){
                cart=Part(Root,"TimberCart",Crew,Frame(1044,136,476,330));
                Spot(cart.rectTransform,.735f*w,.603f*w,.455f*w,.315f*w,.5f,0);
                crane=Wood("Derrick",UV(33,850,373,394),.54f,.255f,.762f).rectTransform;
                cable=UiKit.Panel("Cable",Root,new Color32(93,57,32,255),0).rectTransform;
                cable.GetComponent<Image>().raycastTarget=false;
                Spot(cable,.456f*w,.327f*w,.008f*w,.15f*w,.5f,1);
                bundle=Part(cable,"Timber",Works,UV(469,856,303,358)).rectTransform;
                Spot(bundle,.004f*w,0,.211f*w,.249f*w,.5f,.94f);
            }
            footing=Wood("Footing",Footing,.83f,.5f,1.053f);
            if(plaza){
                // The stone lip and the desk share the exact coordinates of the finished porch.
                float s=SquareTable.WidthFor(1)/416f;
                float x=w*.5f;
                paving=Cut(Root,Piece.Paving,x,1.1f*w-65*s,322*s);
                rim=Cut(Root,Piece.Rim,x,1.1f*w-27*s,382*s);
                square=new SquareTable(Root,"SquareUnderConstruction");
                cable.SetAsLastSibling();
            }
            else {
                frame=Wood("Framing",Timbers,.935f,.5f,1.082f);
                lower=Cut(Root,Piece.Walls,.5f*w,1.1f*w,w,id);
                rafters=Cut(Root,Piece.Ridge,.5f*w,1.1f*w,w,id);
                tiles=Cut(Root,Piece.Shingles,.5f*w,1.1f*w,w,id);
            }
            bench=Cut(Root,Piece.Scaffold,w*.326f,1.092f*w,w*.311f);
            // The mill's front corner is occupied by the river wheel.
            stack=id==0?Cut(Root,Piece.Lumber,.868f*w,.79f*w,.224f*w):
                Cut(Root,Piece.Lumber,.691f*w,1.067f*w,.247f*w);
            if(plaza)logs=Cut(Root,Piece.Logs,.88f*w,.79f*w,.194f*w);
            if(!portrait || plaza)team=VillageBuilders.Make(Root,w,id);
        }

        internal static int StageAt(float p)
        {
            int next=0;
            while(next+1<Stages.Length && p>=Stages[next+1])next++;
            return next;
        }

        internal void Draw(TownBook book,long now,float time,float arrival,bool reduced)
        {
            float p=book.Fraction(id,now);
            int next=StageAt(p);
            int target=book.Level(id)+1;
            if(next!=stage || level!=target){
                // Never replay earlier steps after a resume or a time skip.
                bool place=!reduced && level==target && next==stage+1;
                Settle(0);
                if(place){
                    installed.Clear();
                    Root.GetComponentsInChildren(false,pieces);
                    foreach(var piece in pieces)if(piece.enabled)installed.Add(piece);
                }
                level=target;stage=next;
                Fit(Stages[stage]);
                if(place){
                    placedAt=time;
                    Root.GetComponentsInChildren(false,pieces);
                    foreach(var piece in pieces)
                        if(piece.enabled && !installed.Contains(piece) && piece.transform!=bundle)
                            lowering.Add((piece.rectTransform,piece.rectTransform.anchoredPosition));
                }
            }
            if(lowering.Count!=0){
                float fall=reduced?1:Clamp01((time-placedAt)/.23f);
                Settle(1-SmoothStep(0,1,fall));
            }
            if(crane && crane.gameObject.activeSelf){
                float length=(.035f+.11f*(.5f+.5f*Sin(2.32f*time)))*w;
                cable.sizeDelta=new Vector2(.008f*w,length);
                bundle.anchoredPosition=new Vector2(.004f*w,-length);
                bundle.localRotation=Quaternion.Euler(0,0,3.6f*Sin(2.32f*time+.7f));
            }
            team?.Tick(time,arrival,reduced,p);
        }

        void Fit(float p)
        {
            bool upgrade=level>1;
            footing.enabled=!upgrade && p<.14f;
            stack.enabled=!footing.enabled && p<.95f;
            bench.enabled=!footing.enabled && p<.9f;
            if(square!=null){
                cart.enabled=p<.4f;
                bool lifting=!footing.enabled && p<.61f;
                crane.gameObject.SetActive(lifting);
                cable.gameObject.SetActive(lifting);
                logs.enabled=p<.82f;
                paving.enabled=rim.enabled=!upgrade && !footing.enabled && p<.61f;
                // On the map the existing site stays in place under the scaffold.
                square.Root.gameObject.SetActive(!upgrade || portrait);
                if(upgrade && !portrait)return;
                int rank=upgrade && p<.85f?level-1:level;
                float span=SquareTable.WidthFor(rank);
                Spot(square.Root,.5f*w,1.1f*w,span,span/SquareTable.Aspect(rank),.5f,0);
                square.Dress(rank,span,upgrade?1:p);
                return;
            }
            // Extensions keep the old masonry. New plots must first put up the timber frame.
            frame.enabled=!upgrade && p>=.14f && p<.4f;
            lower.enabled=upgrade?portrait:p>=.4f;
            rafters.enabled=lower.enabled;
            rafters.RaiseRoof(upgrade || p>=.61f);
            tiles.enabled=upgrade?portrait:p>=.85f;
        }
    }
}
