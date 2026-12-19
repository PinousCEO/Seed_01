using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    internal sealed partial class GuildPostcard
    {
        internal static readonly Color32 Jade=new(29,101,97,255), Wine=new(129,49,72,255),
            Warm=new(255,220,136,255), Night=new(29,48,63,255);
        internal static void Pin(RectTransform r,float x,float y,float w,float h,float u=0,float v=.5f)
        {
            r.anchorMin=r.anchorMax=new Vector2(u,v);
            r.pivot=new Vector2(.5f,.5f);
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,y);
        }
        internal Text Line(Transform p,string name,string value,float x,float y,float w,float h,int size,Color color,
            TextAnchor align=TextAnchor.MiddleLeft,float u=0)
        {
            var t=Words(name,p,value,size,color,align);
            Pin(t.rectTransform,x,y,w,h,u);
            t.horizontalOverflow=HorizontalWrapMode.Overflow;
            t.verticalOverflow=VerticalWrapMode.Overflow;
            // Explicit single-line boxes fit both four-digit scores and localized equipment names.
            if(t.preferredWidth>w-1){
                t.horizontalOverflow=HorizontalWrapMode.Wrap;
                t.verticalOverflow=VerticalWrapMode.Truncate;
                t.resizeTextMinSize=16;
            }
            return t;
        }
        internal static Image Badge(Transform p,Sprite sprite,float x,float y,float side,float u=0,string id="Badge")
        {
            var icon=UiKit.Rect(id,p).gameObject.AddComponent<Image>();
            icon.raycastTarget=false;icon.sprite=sprite;icon.preserveAspect=true;
            icon.enabled=sprite!=null;
            Pin(icon.rectTransform,x,y,side,side,u);
            return icon;
        }
        internal static RawImage Scene(RectTransform parent,Texture texture,float width,float height,float x=.5f,float y=.5f,bool shadow=true)
        {
            var clip=UiKit.Panel("ArtMask",parent,Color.white,10);
            UiKit.Fill(clip.rectTransform);clip.raycastTarget=false;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var art=UiKit.Rect("Scene",clip.transform).gameObject.AddComponent<RawImage>();
            art.texture=texture;art.raycastTarget=false;UiKit.Fill(art.rectTransform);
            art.uvRect=WatermillArt.Cover(texture,width/height,x,y);
            if(shadow){
                var shade=UiKit.Rect("Shade",clip.transform).gameObject.AddComponent<CatalogGradient>();
                shade.postcard=true;shade.raycastTarget=false;UiKit.Fill(shade.rectTransform);
            }
            return art;
        }
        internal static RectTransform Plate(Transform p,string id,float x,float y,float w,float h,Color ink,float u=0)
        {
            var img=UiKit.Panel(id,p,ink,10);
            img.raycastTarget=false;Pin(img.rectTransform,x,y,w,h,u);
            return img.rectTransform;
        }
        internal static Button Press(RectTransform on,string id,UnityEngine.Events.UnityAction go)
        {
            var buttonFace=UiKit.Panel(id,on,Color.white,10);
            UiKit.Fill(buttonFace.rectTransform);buttonFace.raycastTarget=true;
            buttonFace.color=new Color(1,1,1,.005f);
            var button=buttonFace.gameObject.AddComponent<Button>();
            button.targetGraphic=buttonFace;
            button.transition=Selectable.Transition.None;
            GuildPress.Bind(button,on);
            button.onClick.AddListener(go);
            return button;
        }
        internal void More(RectTransform host,string id,string title,string content,string reward=null)
        {
            var face=UiKit.Panel("GuideDot",host,new Color32(14,31,48,213),18);
            Pin(face.rectTransform,0,0,45,45,.5f);
            Words("Question",face.transform,"?",30,Ivory,TextAnchor.MiddleCenter);
            Press(host,id,()=>{
                var info=Open(transform,Font,"HelpCurtain","Details");
                var entry=info.Words("Title",info.Row("Caption",84),title,35,Wine,TextAnchor.MiddleCenter);
                info.TearLine();info.Space(18);
                if(!string.IsNullOrEmpty(reward)){
                    info.Words("Reward",info.Row("HelpReward",52),reward,25,Jade,TextAnchor.MiddleCenter);
                    info.Space(12);
                }
                var body=info.Row("Content",1);
                var desc=info.Words("Copy",body,content,25,Ink,TextAnchor.MiddleLeft,false);
                desc.resizeTextForBestFit=false;desc.lineSpacing=1.2f;
                var settings=desc.GetGenerationSettings(new Vector2(Width-2*Margin,0));
                settings.verticalOverflow=VerticalWrapMode.Overflow;
                float h=Mathf.Ceil(desc.cachedTextGeneratorForLayout.GetPreferredHeight(content,settings)/desc.pixelsPerUnit)+20;
                body.offsetMin-=Vector2.up*(h-1);info.Space(h+14);
                var close=info.Button(info.Row("Done",80),"DismissDetails","확인",true);
                close.onClick.AddListener(()=>Destroy(info.gameObject));info.Finish(close);
            });
        }
    }
}
