using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class ExpeditionProgressView
    {
        RectTransform draftTools;
        GuildPostcardGraphic[] locks;
        bool ShowDraftLocks => game.Removing || (battle.Rerolls>0 && showing.Count>1);
        internal void RefreshDraftTools()
        {
            EndDeal();
            ArrangeOffers();
        }

        void ClearTools()
        {
            if(draftTools){draftTools.gameObject.SetActive(false); Destroy(draftTools.gameObject); draftTools=null;}
            if(locks!=null)foreach(var pin in locks)if(pin){pin.gameObject.SetActive(false);Destroy(pin.gameObject);}
            locks=null;
            foreach(var card in cards)card.comic.MarkChoice(false,false);
        }

        void DraftActions(bool enabled,float y)
        {
            ClearTools();
            bool removing=enabled && game.Removing;
            draftTitle.text=removing?"제외할 증강 선택":"증강 선택";
            draftTitle.color=removing?new Color32(255,170,153,255):GuildTheme.White;
            selectionHint.text="";
            if(!enabled)return;
            draftTools=UiKit.Rect("DraftActions",sheet);
            Place(draftTools,0,y,635,92);
            bool redraw=!removing && battle.Rerolls>0,ban=battle.Exiles>0;
            if(ShowDraftLocks)
            {
                locks=new GuildPostcardGraphic[showing.Count];
                for(int i=0;i<showing.Count;i++)
                {
                    int slot=i;
                    var mark=locks[i]=GuildPostcardGraphic.Make(removing?"Remove":"Keep",cards[i].frame.transform,
                        removing?GuildPostcardGraphic.Print.Banish:GuildPostcardGraphic.Print.Keep);
                    Place(mark.rectTransform,267,RestHeight(cards[i])*.5f-49,92,92);
                    if(removing)continue;
                    GuildPostcard.Press(mark.rectTransform,"DraftLock"+i,()=>{
                        if(accepting)game.PinOffer(slot);
                    });
                }
            }
            void Action(int mode,int count,float x,float width)
            {
                bool reroll=mode==0;
                var face=GuildPostcardGraphic.Make("Action",draftTools,reroll?GuildPostcardGraphic.Print.Primary:GuildPostcardGraphic.Print.Slate);
                Place(face.rectTransform,x,0,width,84);
                if(removing)
                {
                    var cancel=UiKit.Label("Cancel",face.transform,UiKit.SemiBold,28,GuildTheme.White,TextAnchor.MiddleCenter);
                    Place(cancel.rectTransform,0,2,width-36,47);
                    cancel.text="취소";
                    GuildPostcard.Press(face.rectTransform,"DraftTool2",()=>{if(accepting)game.EditRewards(2,selectionHint);});
                    return;
                }
                var icon=GuildPostcardGraphic.Make("Glyph",face.transform,reroll?GuildPostcardGraphic.Print.Reroll:GuildPostcardGraphic.Print.Banish);
                Place(icon.rectTransform,-width*.5f+48,2,60,60);
                var caption=UiKit.Label("Title",face.transform,UiKit.SemiBold,28,reroll?new Color32(81,40,21,255):GuildTheme.White,TextAnchor.MiddleCenter);
                Place(caption.rectTransform,9,2,width-148,47);
                caption.text=reroll?"다시 뽑기":"제외";
                var badge=GuildPostcardGraphic.Make("Remaining",face.transform,GuildPostcardGraphic.Print.CountSeal,
                    reroll?new Color32(128,69,27,255):new Color32(25,41,59,255));
                Place(badge.rectTransform,width*.5f-37,2,46,46);
                var n=UiKit.Label("Count",badge.transform,UiKit.SemiBold,24,GuildTheme.White,TextAnchor.MiddleCenter);
                UiKit.Fill(n.rectTransform);n.text=count.ToString();
                GuildPostcard.Press(face.rectTransform,"DraftTool"+mode,()=>{if(accepting)game.EditRewards(mode,selectionHint);});
            }
            if(redraw)Action(0,battle.Rerolls,ban?-126:0,310);
            if(ban)Action(2,battle.Exiles,redraw?165:0,232);
            MarkDraft(game.Held,game.Removing);
        }

        internal void MarkDraft(int hold,bool removing)
        {
            for(int i=0;i<showing.Count;i++)
            {
                bool keep=i==hold && !removing;
                cards[i].button.ResetPresses();
                cards[i].comic.MarkChoice(keep,removing);
                if(locks==null || removing)continue;
                var pin=locks[i];
                pin.ink=keep?new Color32(255,195,64,255):default;
                pin.SetVerticesDirty();
                if(keep)GuildMotion.Enter(pin.rectTransform,Vector2.zero,.74f,0,.18f);
            }
        }
    }

    public sealed partial class SevenBellsGame
    {
        int editDraft,heldCard=-1;
        internal int Held=>heldCard;
        internal bool Removing=>editDraft==2;
        bool CanEdit=>phase==Phase.Draft && offers!=null && !RankedRun && !Battle.FirstDraft && !hud.IsPaused && !archive.IsOpen;
        Text draftNote;
        internal void PinOffer(int slot)
        {
            if(!CanEdit || Removing || slot<0 || slot>=offers.Count || Battle.Rerolls<=0)return;
            heldCard=heldCard==slot?-1:slot;
            progression.MarkDraft(heldCard,false);
        }
        internal void EditRewards(int mode,Text note)
        {
            if(!CanEdit)return;
            draftNote=note;
            if(mode==0 && !Removing && Battle.Rerolls>0){ReplaceRewards(-1);return;}
            if(mode!=2 || Battle.Exiles<=0)return;
            editDraft=Removing?0:2;
            progression.RefreshDraftTools();
        }
        bool HandleChoice(int index)
        {
            if(!Removing)return false;
            ReplaceRewards(index);return true;
        }
        void ReplaceRewards(int exile)
        {
            var previous=offers.ToArray();
            if(!Battle.Redraw(offers,heldCard,exile)){
                editDraft=0;
                progression.RefreshDraftTools();
                draftNote.text="교체할 증강이 없습니다";return;
            }
            editDraft=0;
            if(exile==heldCard || Battle.Rerolls==0)heldCard=-1;
            progression.ShowCards(Battle.Level-Battle.rewards+1,offers,previous);
        }
    }

    internal sealed partial class GuildPostcardGraphic
    {
        void DraftMark()
        {
            Vector2 c=bounds.center;
            void Dot(Vector2 centre,float radius,Color col)=>Disc(centre,radius,radius,col,col);
            if(pattern==Print.CountSeal){Dot(c,21,ink);return;}
            if(pattern==Print.Reroll){
                var edge=new Color32(102,54,28,255);
                for(int dir=-1;dir<=1;dir+=2){
                    Vector2 P(float angle,float r)=>c+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*dir*r;
                    for(int i=0;i<18;i++)
                        Line(P(.15f+i*.126f,18),P(.15f+(i+1)*.126f,18),7,edge);
                    Quad(P(2.23f,8),P(2.21f,28),P(3.14f,18),P(3.14f,18),edge,edge);
                    Dot(P(.15f,18),3.5f,edge);
                }
                return;
            }
            if(pattern==Print.Banish){
                Dot(c,24,new Color32(255,221,184,255));Dot(c,21,new Color32(224,88,82,255));
                Line(c+new Vector2(-10,0),c+new Vector2(10,0),6,Paper);return;
            }
            bool locked=ink.a>0;
            Color32 rim=locked?new Color32(123,70,26,255):new Color32(103,124,144,255);
            Dot(c,33,locked?rim:new Color32(208,216,219,255));
            Dot(c+Vector2.up,30,locked?ink:new Color32(240,244,243,255));
            Vector2 arch=c+new Vector2(locked?0:9,7);
            Vector2 Pt(float t)=>arch+new Vector2(Mathf.Cos(t),Mathf.Sin(t))*10;
            for(int i=0;i<20;i++)Line(Pt(i*Mathf.PI/20),Pt((i+1)*Mathf.PI/20),4,rim);
            Line(arch+Vector2.left*10,arch+new Vector2(-10,-9),4,rim);
            Line(arch+Vector2.right*10,arch+new Vector2(10,locked?-7:-2),4,rim);
            RoundedPanel(new Rect(c.x-15,c.y-17,30,22),5,rim,rim,rim);
            Dot(c+Vector2.down*4,4,Paper);Line(c+Vector2.down*4,c+Vector2.down*12,3,Paper);
        }
    }
}
