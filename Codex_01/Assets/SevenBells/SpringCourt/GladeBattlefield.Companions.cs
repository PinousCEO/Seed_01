using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class GladeBattlefield
    {
        CanvasGroup assist,letterInk;
        RectTransform cutFrame,printArea;
        LightningInk arc;
        Image petFace;
        Text assistTitle,assistRule,assistName;
        Coroutine assistFade;
        int lastAssistTurn=-10,assistIndex;
        int lastPetSoundTurn=-1, offscreenPetIndex;

        static RectTransform ComicBox(Transform parent,string name,float x,float y,float w,float h)
        {
            var box=UiKit.Rect(name,parent);
            box.anchorMin=box.anchorMax=Vector2.one*.5f;box.sizeDelta=new Vector2(w,h);box.anchoredPosition=new Vector2(x,y);
            return box;
        }
        static LightningInk DrawInk(RectTransform box,LightningInk.Layer layer,Color32 color)
        {
            var ink=box.gameObject.AddComponent<LightningInk>();ink.layer=layer;ink.raycastTarget=false;ink.color=color;return ink;
        }
        Text ComicType(Transform parent,string name,int size,Color color,float y,float width,float height)
        {
            var text=UiKit.Label(name,parent,game.roomTitle.font,size,color);
            var rt=text.rectTransform;rt.anchorMin=rt.anchorMax=Vector2.one*.5f;
            rt.sizeDelta=new Vector2(width,height);rt.anchoredPosition=new Vector2(74,y);
            text.resizeTextForBestFit=true;text.resizeTextMaxSize=size;text.resizeTextMinSize=size-4;
            return text;
        }
        void BuildCutIn()
        {
            cutFrame=UiKit.Rect("CompanionAssist",viewport.transform);
            cutFrame.anchorMin=cutFrame.anchorMax=cutFrame.pivot=Vector2.zero;
            cutFrame.sizeDelta=new Vector2(540,161);
            assist=cutFrame.gameObject.AddComponent<CanvasGroup>();assist.blocksRaycasts=false;assist.interactable=false;
            DrawInk(ComicBox(cutFrame,"InkDrop",1,-3,540,159),LightningInk.Layer.Silhouette,new Color32(22,27,45,249));
            DrawInk(ComicBox(cutFrame,"PaperKeyline",0,1,534,155),LightningInk.Layer.Silhouette,new Color32(255,238,181,255));
            printArea=ComicBox(cutFrame,"LightningStencil",0,1,519,144);
            DrawInk(printArea,LightningInk.Layer.Silhouette,new Color32(31,46,66,255));
            printArea.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var page=ComicBox(printArea,"HandInkedFlash",0,0,519,144).gameObject.AddComponent<RawImage>();
            page.texture=GameContent.Load<Texture2D>("Watermill/Atelier/SparkPanel");page.raycastTarget=false;
            arc=DrawInk(ComicBox(printArea,"ForkedArc",0,0,519,144),LightningInk.Layer.Discharge,Color.white);
            petFace=ComicBox(printArea,"Portrait",-126,0,135,135).gameObject.AddComponent<Image>();
            petFace.preserveAspect=true;petFace.raycastTarget=false;
            var letters=ComicBox(printArea,"Lettering",0,0,519,144);
            letterInk=letters.gameObject.AddComponent<CanvasGroup>();
            assistName=ComicType(letters,"PetName",17,new Color32(255,211,133,255),35,226,23);
            assistTitle=ComicType(letters,"Skill",31,new Color32(255,249,229,255),5,229,40);
            assistRule=ComicType(letters,"Effect",17,new Color32(216,236,234,255),-32,225,33);
        }
        void ShowCompanionAssist()
        {
            var pets=Battle.PetActivations;
            if(pets.Count==0 || lastPetSoundTurn==Battle.ExpeditionTurn)return;
            bool featured=Battle.ExpeditionTurn-lastAssistTurn>=3;
            // The cut-in gets the lead voice. Between cut-ins rotate through the pets that actually fired.
            var pet=pets[(featured?assistIndex++:offscreenPetIndex++)%pets.Count];
            lastPetSoundTurn=Battle.ExpeditionTurn;
            ExpeditionSkillSounds.Companion(pet.id,featured);
            if(!featured)return;
            if(!assist)BuildCutIn();
            HideCompanionAssist();
            lastAssistTurn=Battle.ExpeditionTurn;
            petFace.sprite=GuildCollection.Portrait(pet.id);
            arc.color=pet.effect switch {
                "Ward" or "StoredWard" or "Heal" or "Drain" or "Rally" => new Color32(135,255,247,255),
                "Slow" or "Mark" or "Venom" or "SeedTrap" or "Silence" => new Color32(226,198,255,255),
                _ => new Color32(255,195,109,255)
            };
            if(pet.effect is "Ward" or "StoredWard" or "Heal" or "Drain" or "Rally"){
                var glow=pet.effect is "Ward" or "StoredWard"?new Color(.54f,.84f,1f):new Color(.62f,1f,.76f);
                Burst(GatePoint(2),glow,8);Burst(GatePoint(3),glow,8);
            }
            assistName.text=pet.name+(pets.Count>1?"   +"+(pets.Count-1):"");
            assistTitle.text=pet.skill;assistRule.text=pet.AssistCaption;
            assist.gameObject.SetActive(true);cutFrame.SetAsLastSibling();
            assistFade=StartCoroutine(PrintAssist());
        }
        IEnumerator PrintAssist()
        {
            float size=Mathf.Min(1,viewport.rectTransform.rect.width*.93f/540f);
            for(float age=0;age<1.92f;age+=Time.deltaTime){
                float enter=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.19f));
                float pose=1-Mathf.Pow(1-Mathf.Clamp01((age-.055f)/.25f),3);
                float leave=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-1.67f)/.25f));
                cutFrame.localScale=new Vector3(size,size*(.19f+.81f*enter)*(1-.78f*leave),1);
                cutFrame.anchoredPosition=new Vector2(5-83*(1-enter)+40*leave,9+(1-enter)*48+leave*43);
                assist.alpha=(.3f+.7f*enter)*(1-leave);
                letterInk.alpha=Mathf.Clamp01((age-.12f)/.15f);
                petFace.rectTransform.anchoredPosition=new Vector2(-126-56*(1-pose),3-19*(1-pose));
                petFace.rectTransform.localEulerAngles=new Vector3(0,0,-11*(1-pose));
                arc.canvasRenderer.SetAlpha(.15f+.85f*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.20f)/.36f))));
                arc.rectTransform.anchoredPosition=new Vector2(88*pose-84,0);
                yield return null;
            }
            assist.gameObject.SetActive(false);assistFade=null;
        }
        void HideCompanionAssist()
        {
            if(assistFade!=null){StopCoroutine(assistFade);assistFade=null;}
            if(assist)assist.gameObject.SetActive(false);
        }
    }
}
