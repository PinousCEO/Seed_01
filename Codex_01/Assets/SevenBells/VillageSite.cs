using System;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.PlazaVillage;
using static UnityEngine.Mathf;

namespace SevenBells
{
    // A site owns a fixed facade, independent moving props and a small mesh for light and particles.
    internal sealed class VillageSite : MonoBehaviour
    {
        // Authoring coordinates in the original 1086px-wide landscape, in TownBook order.
        // These are the individual rectangles within the 1254px atlases, measured from top left.
        static readonly (string name,Rect uv,float x,float foot,float width)[] Layout={
            ("GrainMill",UV(34,12,378,399),157,282,267),
            ("Forge",UV(431,10,391,381),131,803,283),
            ("Garden",UV(827,49,421,333),898,1254,351),
            ("Laboratory",UV(31,425,365,373),960,818,278),
            ("Wharf",UV(430,464,402,304),664,454,190),
            ("Market",UV(844,423,402,374),207,1254,350),
            ("TownGate",UV(34,811,357,427),828,79,160),
            ("Observatory",UV(481,806,294,431),412,127,148),
            ("GuildSquare",default,543,885,408)
        };
        static readonly Rect
            Ship=UV(856,822,380,400),Glass=UV(16,626,303,170),Pennant=UV(350,636,269,175),
            Crystal=UV(704,591,165,250),Box=UV(17,947,276,214),
            Wheat=UV(336,885,258,298),Stones=UV(616,934,311,233),Flowers=UV(950,938,289,218);

        TownBook town;
        int id,rank,requested,previousRank;
        Action<int> visit;
        float width,height;
        Rect uv;
        RectTransform pad;
        SquareTable square;
        CanvasGroup squareGroup;
        CanvasGroup fittings,trail;
        VillageLights lights,shade;
        RectTransform propRoot,paths;
        RawImage boat,sack,crate,companion,orb,telescope,flag,flag2,trim,master,gear,sign,pendant;
        Button hit;
        float age,elapsed=-1,untilTick,untilState;
        float away,departing;
        bool newSite,still,present,delivery,stocked;
        internal bool Pending=>requested!=rank;
        internal bool Building=>elapsed>=0;
        internal int Rank=>rank;
        internal int Index=>id;
        internal Vector2 Foot=>new(Layout[id].x,Layout[id].foot);
        internal float Height=>height;
        internal float Width=>width;
        internal float Clock=>age;
        internal float Reveal{get;private set;}
        internal float Progress=>elapsed<0?1:Clamp01(elapsed/(id==TownBook.Plaza?.36f:newSite?1.22f:1.02f));
        internal float BoatAway=>away;
        internal Vector2 Waterline=>boat.rectTransform.anchoredPosition;
        internal float BoatOpacity=>boat.color.a;
        internal bool HasFlour=>id==0 && stocked;
        internal bool HasDelivery=>delivery;
        internal float Accent=>rank>=8?1:rank>=4?.63f:.28f;

        internal void Bind(int index,TownBook book,Action<int> onVisit)
        {
            id=index;town=book;visit=onVisit;
            age=.49f+2.137f*id;
            pad=(RectTransform)transform;
            requested=book.Level(id);
            SizeForRank(requested);
            if(requested>0)Begin(true);
        }

        internal static Rect Portrait(int id)=>Layout[id].uv;
        internal static float LowestFoot=>Max(Layout[2].foot,Layout[5].foot);
        // The transparent corners above the upgraded hall overlap the wharf.
        // Keep the wharf's landing tappable when the roof changes at rank 7.
        Vector2 VisitLimit=>new(.9f,id==TownBook.Plaza
            ? Min(.91f,(Layout[id].foot-Layout[4].foot)/height) : .91f);
        internal static float LaboratoryRoof
        {
            get{
                var lab=Layout[3];
                return lab.foot-lab.width*lab.uv.height/lab.uv.width;
            }
        }
        void SizeForRank(int level)
        {
            var place=Layout[id];
            width=id==TownBook.Plaza?SquareTable.WidthFor(level):place.width;
            uv=place.uv;
            height=id==TownBook.Plaza?width/SquareTable.Aspect(level):width*uv.height/uv.width;
            Spot(pad,place.x,place.foot,width,height,.5f,0);
            if(hit)hit.image.rectTransform.anchorMax=VisitLimit;
        }
        internal void SetVisible(bool visible)=>gameObject.SetActive(visible && (!present || rank>0));
        internal void SetRank(int next)
        {
            requested=next;
            if(next<=0 && rank>0)
            {
                rank=0;elapsed=-1;
                gameObject.SetActive(false);
            }
            if(present)ReadTown();
        }

        internal void Begin(bool immediately)
        {
            newSite=rank==0;
            previousRank=rank;
            rank=requested;
            if(id==TownBook.Plaza){SizeForRank(rank);Reveal=-1;}
            if(!present)Build();
            square?.Dress(rank,width);
            gameObject.SetActive(true);
            elapsed=immediately?-1:0;
            still=false;
            ReadTown();
            if(immediately)away=departing;
            Render();
        }

        void Build()
        {
            present=true;
            paths=UiKit.Rect("Ground",pad);UiKit.Fill(paths);
            trail=paths.gameObject.AddComponent<CanvasGroup>();
            trail.blocksRaycasts=false;
            void Path(float x,float y,float w,bool invert=false)
            {
                var stone=Prop(paths,"SteppingStones",Stones,w,x,y);
                if(invert)stone.rectTransform.localScale=new Vector3(-1,1,1);
            }
            switch(id)
            {
                case 1:Path(1.04f,1.03f,126,true);break;
                case 2:Path(.06f,.85f,128,true);break;
                case 3:Path(.025f,.99f,118);break;
                case 4:Path(.42f,1.10f,92);break;
                case 5:Path(.93f,.46f,135);break;
                case 6:Path(.2f,1.09f,98);break;
            }
            shade=LightLayer("Contact",true);
            if(id==4)
            {
                // The hull sits behind the piles, with its pivot at the waterline.
                boat=Part(pad,"Courier",Atlas(false),Ship);
                Spot(boat.rectTransform,.08f*width,.21f*height,110,116,.52f,.16f);
            }
            if(id==TownBook.Plaza){
                square=new SquareTable(pad,Layout[id].name);
                UiKit.Fill(square.Root);
                squareGroup=square.Root.gameObject.AddComponent<CanvasGroup>();
                squareGroup.blocksRaycasts=false;
            }
            else {
                var body=Part(pad,Layout[id].name,Atlas(false),uv);
                UiKit.Fill(body.rectTransform);
                Reveal=1;
            }
            propRoot=UiKit.Rect("Fittings",pad);UiKit.Fill(propRoot);
            fittings=propRoot.gameObject.AddComponent<CanvasGroup>();
            fittings.blocksRaycasts=false;
            RawImage AccentPart(string name,Rect area,float w,float x,float y,float py=.5f)
            {
                var item=Part(propRoot,name,Trim,area);
                Spot(item.rectTransform,x*width,y*height,w,w*area.height/area.width,.5f,py);
                return item;
            }
            switch(id)
            {
                case 0:
                    sack=Prop(propRoot,"Flour",Wheat,53,.23f,.91f);
                    trim=Prop(propRoot,"MillDaisies",Flowers,53,.09f,.76f);
                    master=AccentPart("HarvestCart",UV(602,541,341,285),98,.47f,.78f);
                    break;
                case 1:
                    AccentPart("ForgeShrubs",UV(6,310,614,194),158,.252f,.978f);
                    AccentPart("ForgeHedge",UV(636,308,609,184),208,.286f,1.069f);
                    gear=AccentPart("BeltDrive",UV(36,553,234,259),53,.217f,.64f);
                    master=AccentPart("ToolBench",UV(28,852,355,352),86,.25f,.89f);
                    trim=Prop(propRoot,"ForgeBloom",Flowers,45,.91f,.87f);
                    break;
                case 2:
                    companion=Prop(propRoot,"Bluebird",Bluebird,51,.69f,.11f,.49f,.075f);
                    trim=Prop(propRoot,"Meadow",Flowers,59,.29f,.92f);
                    break;
                case 3:
                    orb=Prop(propRoot,"RuneCrystal",Crystal,50,.49f,.03f,.5f,.05f);
                    trim=Prop(propRoot,"Garden",Flowers,58,.25f,.94f);
                    master=AccentPart("TerracottaPots",UV(387,853,282,341),72,.11f,.78f);
                    break;
                case 4:
                    crate=Prop(propRoot,"Arrivals",Box,58,.55f,.40f);
                    trim=Prop(propRoot,"PierFlowers",Flowers,54,.74f,.88f);
                    break;
                case 5:
                    sign=AccentPart("ShopSign",UV(325,550,267,265),62,.728f,.31f,.88f);
                    crate=Prop(propRoot,"Delivery",Box,66,.51f,.82f);
                    trim=Prop(propRoot,"Daisies",Flowers,61,.90f,.74f);
                    break;
                case 6:
                    flag=Prop(propRoot,"EastPennant",Pennant,65,.79f,.062f,.06f,.77f);
                    flag2=Prop(propRoot,"WestPennant",Pennant,52,.24f,.062f,.06f,.77f);
                    trim=Prop(propRoot,"GateDaisies",Flowers,40,.24f,.92f);
                    pendant=AccentPart("GateBanner",UV(989,864,250,325),47,.49f,.212f,.895f);
                    break;
                case 7:
                    telescope=Prop(propRoot,"Spyglass",Glass,87,.42f,.39f,.13f,.24f);
                    flag=Prop(propRoot,"Beacon",Pennant,52,.50f,.049f,.06f,.76f);
                    trim=Prop(propRoot,"TowerDaisies",Flowers,40,.71f,.93f);
                    break;
            }
            if(id==2)master=Prop(propRoot,"Fledgling",Bluebird,35,.73f,.87f,.5f,.09f);
            else if(id==4 || id==5)master=Prop(propRoot,"Wheat",Wheat,45,id==4?.77f:.68f,id==4?.57f:.83f);
            else if(!master && id!=TownBook.Plaza)master=AccentPart("TowerLamp",UV(1025,543,165,280),32,.22f,.515f,.90f);
            lights=LightLayer("Lamplight",false);
            var touch=UiKit.Panel("Visit"+id,pad,Color.clear,0);
            touch.raycastTarget=true;
            UiKit.Place(touch.rectTransform,new Vector2(.10f,.063f),VisitLimit,Vector2.zero,Vector2.zero);
            hit=touch.gameObject.AddComponent<Button>();
            hit.targetGraphic=touch;
            hit.transition=Selectable.Transition.None;
            hit.navigation=new Navigation{mode=Navigation.Mode.None};
            hit.onClick.AddListener(()=>visit(id));
        }
        VillageLights LightLayer(string label,bool under)
        {
            var graphic=UiKit.Rect(label,pad).gameObject.AddComponent<VillageLights>();
            UiKit.Fill(graphic.rectTransform);graphic.raycastTarget=false;graphic.Bind(this,under);
            return graphic;
        }
        RawImage Prop(RectTransform parent,string label,Rect area,float w,float x,float y,float px=.5f,float py=.5f)
        {
            var image=Part(parent,label,Atlas(true),area);
            Spot(image.rectTransform,x*width,y*height,w,w*area.height/area.width,px,py);
            return image;
        }

        void ReadTown()
        {
            // Keep the old building visible, but leave its tap area to the worksite.
            bool working=town.Working(id);
            hit.gameObject.SetActive(!working);
            if(orb)orb.enabled=!working;
            if(id==0)stocked=town.MillGold>0;
            if(id==4)
            {
                delivery=town.Ready;
                departing=town.dispatchDue>0 && !delivery?1:0;
            }
            if(id==5)stocked=town.visitorDay<town.day;
            untilState=1;
            still=false;
        }

        internal void Tick(float dt,bool visible,bool reduced)
        {
            if(!present || rank==0 || !gameObject.activeSelf)return;
            if((id==0 || id==4 || id==5) && (untilState-=dt)<=0)ReadTown();
            if(reduced)
            {
                if(still)return;
                elapsed=-1;away=departing;still=true;
                Render();return;
            }
            still=false;
            age+=dt;
            if(visible)
            {
                away=MoveTowards(away,departing,dt*.42f);
                if(Building)
                {
                    untilTick=0;
                    elapsed+=dt;
                    if(Progress>=1)elapsed=-1;
                }
            }
            untilTick-=dt;
            if(untilTick>0 && !Building)return;
            untilTick=visible?0:.10f;
            Render();
        }

        void Render()
        {
            float p=Progress;
            if(square!=null)
            {
                // The construction crew leaves as the final fittings light up.
                Reveal=newSite?SmoothStep(0,1,InverseLerp(.08f,.22f,p)):1;
                squareGroup.alpha=Reveal;
                square.Tick(GuildSettings.Motion?age:0);
            }
            float props=newSite?SmoothStep(0,1,Clamp01((p-.67f)/.21f)):1;
            trail.alpha=newSite?SmoothStep(0,1,p/.33f):1;
            fittings.alpha=props;
            hit.interactable=p>.83f;
            if(square==null){
                RevealExtra(trim,4,p);
                RevealExtra(master,8,p);
            }
            if(crate)crate.enabled=id==5?stocked:delivery;
            if(sack)sack.enabled=stocked;
            if(boat && (away<1 || boat.enabled))
            {
                boat.enabled=away<1;
                float u=SmoothStep(0,1,away);
                // Follow the near side of the channel past the mill.
                boat.rectTransform.anchoredPosition=new Vector2(width*.04f-703*u,
                    -height*.165f-168*u-12*Sin(PI*u)+3.8f*Sin(age*2.21f));
                boat.rectTransform.localRotation=Quaternion.Euler(0,0,2.9f*Sin(age*2.21f+.6f)+.9f*Sin(age*3.57f));
                boat.color=new Color(1,1,1,props);
            }
            if(orb)
            {
                orb.rectTransform.anchoredPosition=new Vector2(.49f*width,-height*.035f+9+7*Sin(age*2.42f));
                orb.rectTransform.localRotation=Quaternion.Euler(0,0,4.5f*Sin(age*1.53f));
            }
            if(telescope)
            {
                float angle=-3+10f*Sin(age*.82f)+2.9f*Sin(age*1.45f);
                telescope.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
            }
            if(gear)gear.rectTransform.localRotation=Quaternion.Euler(0,0,-age*32);
            if(sign)sign.rectTransform.localRotation=Quaternion.Euler(0,0,Sin(age*2.96f)*5.7f+Sin(age*1.22f)*3.1f);
            if(pendant)pendant.rectTransform.localRotation=Quaternion.Euler(0,0,Sin(age*2.29f)*4.5f);
            if(companion)Bird();
            if(flag)Wave(flag,age);
            if(flag2)Wave(flag2,age-.58f);
            lights.SetVerticesDirty();
            if(Building || shade.Fading || boat)shade.SetVerticesDirty();
        }
        void RevealExtra(RawImage extra,int level,float p)
        {
            extra.enabled=rank>=level;
            if(!extra.enabled)return;
            // A new fitting appears in the glow of the upgrade. Existing ones stay in place.
            float alpha=newSite || previousRank>=level?1:SmoothStep(0,1,(p-.28f)/.23f);
            if(extra.color.a!=alpha)extra.color=new Color(1,1,1,alpha);
        }
        static void Wave(RawImage pennant,float seconds)
        {
            float gust=Sin(seconds*3.12f)+.45f*Sin(seconds*5.22f+.7f);
            pennant.rectTransform.localRotation=Quaternion.Euler(0,0,6.2f*gust-2);
        }
        void Bird()
        {
            // Fly down to the water dish, pause there and hop back to the ridge.
            float t=Repeat(age,10.4f);
            bool back=t>=6.75f;
            float flight=Clamp01((t-(back?6.75f:3.2f))/(back?.94f:.79f));
            float travel=SmoothStep(0,1,back?1-flight:flight);
            float up=4*flight*(1-flight);
            float hop=Max(0,Sin(age*4.05f)-.82f)*29;
            companion.rectTransform.anchoredPosition=new Vector2(width*Lerp(.68f,.31f,travel),
                -height*Lerp(.096f,.49f,travel)+up*61+hop);
            companion.rectTransform.localScale=new Vector3(back && t<9.4f?-1:1,1,1);
            companion.rectTransform.localRotation=Quaternion.Euler(0,0,up*12-7*Sin(age*3.45f));
            if(master.enabled)
                master.rectTransform.anchoredPosition=new Vector2(.75f*width,-.86f*height+Max(0,Sin(age*4.5f)-.76f)*37);
        }
    }
}
