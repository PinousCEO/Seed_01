using System;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.PlazaVillage;
using static UnityEngine.Mathf;

namespace SevenBells
{
    // Local site coordinates sit on the plot. The label is scaled back to UI units.
    internal sealed class VillageWorksite : MonoBehaviour
    {
        static readonly Color Gold=new Color32(255,205,101,255);
        RectTransform pad,bar,clock,mallet;
        VillageAssembly assembly;
        Image plate;
        CanvasGroup frame;
        VillageSite plot;
        Text label;
        float w,t,age;
        long deadline;
        int left=-1,promptLevel=-1;
        bool available,constructionUnlocked;

        static VillageWorksite Root(RectTransform parent,string key,int id,Action<int> visit)
        {
            var target=UiKit.Panel(key,parent,Color.clear,0);
            target.raycastTarget=true;
            var button=target.gameObject.AddComponent<Button>();
            button.targetGraphic=target;button.transition=Selectable.Transition.None;
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(()=>visit(id));
            var host=target.gameObject.AddComponent<VillageWorksite>();
            host.pad=target.rectTransform;
            return host;
        }

        internal static VillageWorksite MakeMarker(RectTransform parent,Action<int> visit,bool unlocked)
        {
            var m=Root(parent,"VisitPlaza",TownBook.Plaza,visit);
            m.constructionUnlocked=unlocked;
            m.Badge(false);
            m.mallet=Part(m.plate.transform,"Build",Works,Hammer).rectTransform;
            Spot(m.mallet,28,23,23,23*Hammer.height/Hammer.width);
            m.mallet.localRotation=Quaternion.Euler(0,0,-27);
            return m;
        }
        internal void Prompt(bool show,int level,bool canUpgrade)
        {
            if(gameObject.activeSelf!=show)gameObject.SetActive(show);
            if(!show || (level==promptLevel && canUpgrade==available))return;
            promptLevel=level;available=canUpgrade;
            bool empty=level==0;
            Spot(pad,543,empty?758:965,empty?530:174,empty?495:85);
            if(empty && !constructionUnlocked){
                Spot(clock,265,279,398,54);
                plate.color=GuildPostcard.Night;
                label.text="광장 건설  ·  <color=#FFD77A>"+JourneyGuide.RoundLabel(JourneyFeature.Construction)+"</color> 돌파 후 개방";
                label.fontSize=22;
                label.color=GuildPostcardGraphic.IvoryType;
                mallet.gameObject.SetActive(false);
                return;
            }
            Spot(clock,empty?265:87,empty?279:43,empty?175:108,empty?52:36);
            plate.color=empty?Gold:canUpgrade?new Color32(28,121,81,255):GuildPostcardGraphic.Tide;
            label.text=empty?"광장 건설":"Lv."+level+(canUpgrade?"  ↑":"");
            mallet.gameObject.SetActive(empty);
            label.rectTransform.anchoredPosition=empty?Vector2.right*15:Vector2.zero;
            label.fontSize=empty?26:20;
            label.color=empty?GuildPostcardGraphic.WalnutInk:GuildPostcardGraphic.IvoryType;
        }
        void Badge(bool timer)
        {
            var rim=UiKit.Panel("Rim",pad,new Color32(67,41,25,241),18);
            clock=rim.rectTransform;
            var edge=UiKit.Panel("Brass",clock,new Color32(255,222,145,255),16);
            UiKit.Place(edge.rectTransform,Vector2.zero,Vector2.one,new Vector2(1.5f,4),new Vector2(-1.5f,-1.5f));
            plate=UiKit.Panel("Enamel",edge.transform,GuildPostcardGraphic.Tide,15);
            plate.raycastTarget=true;UiKit.Fill(plate.rectTransform,1.7f);
            label=UiKit.Label(timer?"Remaining":"PlotName",plate.transform,UiKit.SemiBold,timer?22:24,
                GuildPostcardGraphic.IvoryType,TextAnchor.MiddleCenter);
            label.alignByGeometry=true;
            if(!timer){UiKit.Fill(label.rectTransform);return;}
            label.resizeTextForBestFit=true;label.resizeTextMinSize=18;label.resizeTextMaxSize=22;
            Spot(clock,w*.5f,-55,134,52);
            UiKit.Place(label.rectTransform,Vector2.zero,Vector2.one,new Vector2(27,6),new Vector2(-2,0));
            DecorAt(plate.transform,"Hourglass",Hourglass,17,18,16);
            var gutter=UiKit.Panel("Track",plate.transform,new Color32(7,51,53,255),3);
            GuildPostcard.Pin(gutter.rectTransform,0,7,102,6,.5f,0);
            bar=UiKit.Panel("Progress",gutter.transform,new Color32(255,202,97,255),3).rectTransform;
            UiKit.Fill(bar);bar.pivot=new Vector2(0,.5f);
        }

        internal static VillageWorksite Make(RectTransform parent,VillageSite plot,Action<int> visit)
        {
            var m=Root(parent,"Worksite"+plot.Index,plot.Index,visit);
            m.plot=plot;
            m.w=plot.Index==TownBook.Plaza?SquareTable.WidthFor(4):plot.Width;
            m.t=plot.Index*.79f;
            m.Assemble();return m;
        }
        void Assemble()
        {
            var stage=UiKit.Rect("Scaffold",pad);
            UiKit.Fill(stage);frame=stage.gameObject.AddComponent<CanvasGroup>();
            frame.blocksRaycasts=false;
            if(plot.Index==TownBook.Plaza)
            {
                // The top of the work pad extends over the wharf. Keep its tap area
                // below the landing, even while the canopy and tools are visible.
                pad.GetComponent<Image>().raycastTarget=false;
                var touch=UiKit.Panel("PlazaTap",pad,Color.clear,0);
                UiKit.Place(touch.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(0,-94));
                touch.raycastTarget=true;
            }
            assembly=new VillageAssembly(stage,plot.Index,w);
            Badge(true);
        }
        internal void FitLabel(float scale,float rightLimit)
        {
            clock.localScale=Vector3.one/scale;
            if(!plot)return;
            var position=clock.anchoredPosition;
            float shift=plot.Index==7?86:0;
            if(plot.Index==6)
                shift=Min(0,rightLimit-plot.Foot.x-clock.sizeDelta.x*.5f/scale);
            // Keep the timer over the lab, clear of the carpenters on the pier.
            if(plot.Index==3)
                position.y=plot.Height-pad.rect.height+(MainMenu.LaboratoryClearance(scale)-8-clock.sizeDelta.y*.5f)/scale;
            position.x=w*.5f+shift;
            clock.anchoredPosition=position;
        }
        internal void StartWork(TownBook town)
        {
            long due=town.constructionDue[plot.Index];
            if(gameObject.activeSelf && deadline==due)return;
            deadline=due;
            gameObject.SetActive(true);
            float reach=plot.Index==TownBook.Plaza?1.1f*w:Max(1.1f*w,plot.Height);
            Spot(pad,plot.Foot.x,plot.Foot.y,w,reach,.5f,0);
            Spot(assembly.Root,w*.5f,reach,w,1.1f*w,.5f,0);
            // Leave space for the expedition strip, the northern clocks and the pier.
            float clearance=plot.Index switch {2 or 5=>.86f*w,_=>reach};
            clock.anchoredPosition=new Vector2(clock.anchoredPosition.x,
                plot.Index==TownBook.Plaza?-w*1.1f-80:56+clearance-reach);
            frame.alpha=1;clock.gameObject.SetActive(true);
            age=town.Fraction(plot.Index,TownBook.ClockMs)<.005f?0:1;
            left=-1;
            Draw(town,TownBook.ClockMs,true,!GuildSettings.Motion,0);
        }
        internal void Draw(TownBook book,long now,bool visible,bool reduced,float dt)
        {
            int id=plot.Index;
            if(!book.Working(id))
            {
                clock.gameObject.SetActive(false);
                if(plot.Pending)return;
                frame.alpha=1-SmoothStep(0,1,InverseLerp(.14f,.69f,plot.Progress));
                if(frame.alpha<=0)gameObject.SetActive(false);
                return;
            }
            int remaining=book.TimeLeft(id,now);
            if(remaining!=left){left=remaining;label.text=TownBook.Timer(left);}
            float progress=book.Fraction(id,now);
            bar.localScale=new Vector3(Max(.025f,progress),1,1);
            if(!visible && dt>0)return;
            if(!reduced){t+=dt;age+=dt;}
            else age=1;
            assembly.Draw(book,now,reduced?0:t,age,reduced);
        }
    }
}
