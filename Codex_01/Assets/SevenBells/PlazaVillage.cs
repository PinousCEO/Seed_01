using System;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Cut the staircase, flagstaff and canopy out of the existing painted atlas.
    // Each strip runs from the previous edge to the next, without resampling the art.
    internal sealed class SquareJoinery : RawImage
    {
        internal enum Part { Steps, Post, Pedestal, Canopy, Hall }
        internal Part Piece;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            var uv=uvRect;
            int Pin(float x,float y)
            {
                float u=x/1254f,v=1-y/1254f;
                var p=new Vector3(r.xMin+r.width*(u-uv.xMin)/uv.width,r.yMin+r.height*(v-uv.yMin)/uv.height);
                int index=vh.currentVertCount;
                vh.AddVert(p,color,new Vector2(u,v));
                return index;
            }
            void Strip(float x,float top,float bottom)
            {
                int n=Pin(x,top);
                Pin(x,bottom);
                if(n==0)return;
                vh.AddTriangle(n-2,n,n-1);
                vh.AddTriangle(n-1,n,n+1);
            }
            switch(Piece)
            {
                case Part.Steps:
                    Strip(512,777,813);Strip(537,732,813);Strip(573,738,813);
                    Strip(625,741,813);Strip(681,738,813);Strip(716,732,813);Strip(741,777,813);
                    break;
                case Part.Post:
                    Strip(503,518,536);Strip(509,514,536);Strip(511,500,611);
                    Strip(536,500,611);Strip(538,515,536);Strip(544,520,536);
                    break;
                case Part.Pedestal:
                    Strip(498,626,641);Strip(503,615,643);Strip(512,605,646);
                    Strip(537,605,646);Strip(548,618,642);Strip(551,625,641);
                    break;
                case Part.Canopy:
                    Strip(856,400,544);Strip(876,400,599);Strip(878,400,654);Strip(920,400,654);
                    Strip(938,400,664);Strip(938,400,627);Strip(966,400,621);Strip(989,400,594);
                    Strip(1004,400,594);Strip(1064,400,594);Strip(1078,400,594);Strip(1099,400,621);
                    Strip(1127,400,627);Strip(1127,400,664);Strip(1143,400,654);Strip(1185,400,654);
                    Strip(1188,400,599);Strip(1207,400,544);
                    break;
                case Part.Hall:
                    Strip(418,589,815);Strip(499,589,815);Strip(499,474,815);Strip(761,474,815);
                    Strip(761,589,815);Strip(836,589,815);
                    break;
            }
        }
    }

    // The mill, its water shader and the illustration use the same paper coordinates.
    // Keep this layer alive through wallet refreshes and open/close cycles of the town book.
    internal sealed class PlazaVillage : MonoBehaviour
    {
        const float Width=1086, Height=1448;
        static readonly Vector2 TopLeft=new(0,1);
        static readonly Texture2D[] Textures=new Texture2D[EntryContent.Plaza.Count];
        internal static Texture2D River=>Sheet(3);
        internal static Texture2D Works=>Sheet(4);
        internal static Texture2D Decor=>Sheet(5);
        readonly VillageWorksite[] sitesInProgress=new VillageWorksite[TownBook.Plaza+1];
        VillageWorksite marker;
        VillageMeadow ruins;
        VillageApproach approach;
        VillageAccents current,petals;
        RawImage skiff;
        float sailing;
        internal static Texture2D Crew=>Sheet(6);
        internal static Texture2D Ruins=>Sheet(7);
        internal static Rect Frame(float x,float y,float width,float height)=>
            new(x/1536f,1-(y+height)/1024f,width/1536f,height/1024f);
        internal static readonly Rect MapTable=UV(23,514,382,283), Bluebird=UV(987,622,227,187);
        RawImage bridge,gateWalk,west,east;
        GameObject wheel,accents;
        CanvasGroup wheelGroup;
        Action<int> onVisit;
        bool restored=true;
        Image mill;
        readonly VillageSite[] plots=new VillageSite[TownBook.Plaza+1];
        readonly System.Collections.Generic.Queue<VillageSite> changes=new();
        RectTransform view,paper,jobs;
        Vector2 viewport;
        Func<bool> covered;
        float quiet;
        TownBook town;
        internal bool PlazaReady {get;set;}

        internal static Texture2D Atlas(bool details)=>Sheet(details?1:0);
        internal static Texture2D Trim=>Sheet(2);
        static Texture2D Sheet(int sheet)
        {
            ref Texture2D cached=ref Textures[sheet];
            if(cached)return cached;
            cached=EntryContent.Get<Texture2D>(EntryContent.Plaza[sheet]);
            return cached;
        }

        internal static Rect UV(float x,float y,float w,float h)
            =>new(x/1254f,1f-(y+h)/1254f,w/1254f,h/1254f);

        // All plot artwork has an independent transform. X and Y locate its pivot from top left.
        internal static void Spot(RectTransform rect,float x,float y,float w,float h,float px=.5f,float py=.5f)
        {
            rect.anchorMin=rect.anchorMax=TopLeft;
            rect.pivot=new Vector2(px,py);
            rect.sizeDelta=new Vector2(w,h);
            rect.anchoredPosition=new Vector2(x,-y);
        }
        internal static RawImage Part(Transform parent,string id,Texture2D texture,Rect uv)
        {
            var image=UiKit.Rect(id,parent).gameObject.AddComponent<RawImage>();
            image.texture=texture;image.uvRect=uv;image.raycastTarget=false;
            return image;
        }

        // Map coordinates stay fixed as the guild installs the porch and then its roof.
        internal sealed class SquareTable
        {
            static readonly Rect Arcade=UV(418,475,418,340);
            // Bounds include the fittings. Only the painted core changes at the arcade upgrade.
            static Rect Bounds(int level)=>level>=7?new Rect(409,303,436,512):
                level>=4?new Rect(409,475,436,340):level>0?new Rect(6,485,416,339):new Rect(23,514,382,283);
            internal static float Aspect(int level)=>Bounds(level).width/Bounds(level).height;
            internal static float WidthFor(int level)=>level>=4?463:level>0?444:408;
            internal readonly RectTransform Root;
            readonly RawImage table;
            readonly VillageAccents lamp;
            readonly RectTransform bird;
            RawImage westPot,eastPot,westLamp,eastLamp,pennant;
            RawImage westBanner,eastBanner;
            SquareJoinery steps,postL,postR,baseL,baseR,canopy,hall;

            internal SquareTable(Transform parent,string name)
            {
                Root=UiKit.Rect(name,parent);
                table=Part(Root,"RoundTable",Works,MapTable);
                lamp=UiKit.Rect("ReadingLight",Root).gameObject.AddComponent<VillageAccents>();
                lamp.raycastTarget=false;
                bird=Part(Root,"Lookout",Atlas(true),Bluebird).rectTransform;
            }

            internal void Dress(int level,float width,float progress=1)
            {
                var bounds=Bounds(level);
                float scale=width/bounds.width;
                float X(float x)=>(x-bounds.x)*scale;
                float Y(float y)=>(y-bounds.y)*scale;
                bool done=progress>=1,roof=level>=7 && progress>=.85f,arcade=level>=4,porch=level>0 && !arcade;
                bool furnished=progress>=.61f;
                bird.gameObject.SetActive(done);
                lamp.enabled=done;
                float k=scale*(arcade?.83f:1);
                table.enabled=furnished && !roof;
                table.uvRect=arcade?Arcade:MapTable;
                Spot(table.rectTransform,X(arcade?418:23),Y(arcade?475:514),
                    scale*(arcade?418:382),scale*(arcade?340:283),0,1);
                Spot(lamp.rectTransform,X(arcade?593:173),Y(arcade?588:576),100*k,104*k);
                Spot(bird,X(arcade?672:274),Y(arcade?581:565),72*k,72*k*Bluebird.height/Bluebird.width,.36f,.065f);

                void Mount(ref SquareJoinery item,bool show,SquareJoinery.Part piece,Rect source,float x,float y,float factor)
                {
                    if(show && !item){
                        item=UiKit.Rect(piece.ToString(),Root).gameObject.AddComponent<SquareJoinery>();
                        item.Piece=piece;item.texture=Works;item.uvRect=source;item.raycastTarget=false;
                    }
                    if(!item)return;
                    item.enabled=show;
                    if(show)Spot(item.rectTransform,X(x),Y(y),source.width*1254*scale*factor,source.height*1254*scale*factor,0,1);
                }
                void Detail(ref RawImage item,bool visible,string key,Texture2D sheet,Rect cell,
                    float x,float y,float span,float px=.5f,float py=.5f)
                {
                    if(visible && !item)item=Part(Root,key,sheet,cell);
                    if(!item)return;
                    item.enabled=visible;
                    if(visible)Spot(item.rectTransform,X(x),Y(y),span*scale,span*scale*cell.height/cell.width,px,py);
                }

                Mount(ref steps,level>0 && !arcade && progress>=.27f,SquareJoinery.Part.Steps,UV(512,732,229,81),117,754,.85f);
                Mount(ref postL,porch && progress>=.4f,SquareJoinery.Part.Post,UV(503,500,42,111),48,486,1.6f);
                Mount(ref postR,porch && progress>=.53f,SquareJoinery.Part.Post,UV(503,500,42,111),311,486,1.6f);
                var foot=UV(498,605,53,41);
                Mount(ref baseL,porch && !furnished && progress>=.4f,SquareJoinery.Part.Pedestal,foot,40,654,1.6f);
                Mount(ref baseR,porch && !furnished && progress>=.53f,SquareJoinery.Part.Pedestal,foot,303,654,1.6f);
                var banner=UV(989,864,250,325);
                Detail(ref westBanner,porch && progress>=.76f,"WestStandard",Trim,banner,80,527,70,.5f,1);
                Detail(ref eastBanner,porch && progress>=.90f,"EastStandard",Trim,banner,344,527,70,.5f,1);
                if(porch){
                    if(westBanner)westBanner.transform.SetAsFirstSibling();
                    if(eastBanner)eastBanner.transform.SetAsFirstSibling();
                    if(postL)postL.transform.SetAsFirstSibling();
                    if(postR)postR.transform.SetAsFirstSibling();
                }
                var pot=UV(388,855,280,329);
                Detail(ref westPot,progress>=.82f && level>=2 && !arcade,"WestPot",Trim,pot,45,717,80);
                Detail(ref eastPot,progress>=.95f && level>=2 && !arcade,"EastPot",Trim,pot,383,717,80);
                if(eastPot)eastPot.rectTransform.localScale=new Vector3(-1,1,1);

                Mount(ref hall,roof,SquareJoinery.Part.Hall,Arcade,418,475,1);
                if(roof)hall.transform.SetAsFirstSibling();
                Mount(ref canopy,roof,SquareJoinery.Part.Canopy,UV(856,400,351,264),426,303,1.165f);
                var light=UV(1025,543,165,280);
                Detail(ref westLamp,progress>=.95f && level>=13,"WestEave",Trim,light,530,520,38,.5f,.90f);
                Detail(ref eastLamp,progress>=.95f && level>=13,"EastEave",Trim,light,728,520,38,.5f,.90f);
                Detail(ref pennant,done && level>=17,"GuildPennant",Atlas(true),UV(350,636,269,175),622,323,86,.06f,.63f);
                if(pennant){
                    pennant.rectTransform.localScale=new Vector3(-1,1,1);
                    pennant.transform.SetAsFirstSibling();
                }
                bird.SetAsLastSibling();
                Tick(0);
            }

            internal void Tick(float t)
            {
                float look=Mathf.Repeat(t,6.8f);
                float nod=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.82f,2.19f,look))*
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.5f,3.06f,look)));
                bird.localRotation=Quaternion.Euler(0,0,6f*nod+1.25f*Mathf.Sin(t*2.13f));
                lamp.SetLamp(.38f+.095f*Mathf.Sin(t*2.6f)+.044f*Mathf.Sin(t*5.3f));
                if(westLamp && westLamp.enabled){
                    westLamp.rectTransform.localRotation=Quaternion.Euler(0,0,2.3f*Mathf.Sin(t*1.8f));
                    eastLamp.rectTransform.localRotation=Quaternion.Euler(0,0,2.1f*Mathf.Sin(t*1.8f+.7f));
                }
                if(pennant && pennant.enabled)
                    pennant.rectTransform.localRotation=Quaternion.Euler(0,0,2.5f*Mathf.Sin(t*2.4f));
            }
        }

        internal static readonly Rect Hourglass=UV(759,651,360,568);
        internal static readonly Rect Hammer=UV(904,853,267,384);
        // Both riverbank textures are 1024 x 1536. The original 1086-wide site
        // drawing registers their row 278 at y=68, with x=512 at x=543.
        internal const float WorldWidth=1336, UnitsPerPixel=WorldWidth/1024f;
        internal const float WorldHeight=1536*UnitsPerPixel, PaperTop=278*UnitsPerPixel-68;
        internal static float MapScale(float width,float height)
        {
            // Leave room for the guide above the departure strip. The market and
            // garden share the lowest baseline. Limit the zoom to retain outer plots.
            float fullWidth=width/WorldWidth;
            float available=height-MainMenu.GuideDepth-6;
            return Mathf.Clamp(available/(PaperTop+VillageSite.LowestFoot),fullWidth,1.14f*fullWidth);
        }
        internal static RawImage DecorAt(Transform parent,string name,Rect uv,float x,float y,float width)
        {
            var item=Part(parent,name,Decor,uv);
            Spot(item.rectTransform,x,y,width,width*uv.height/uv.width);
            return item;
        }
        VillageCelebration celebration;
        ExpeditionProfile owner;
        internal void Bind(Image painting,ExpeditionProfile profile,Func<bool> blocked,Action<int> visit)
        {
            owner=profile;
            var book=profile.Town;
            covered=blocked;
            view=(RectTransform)transform;
            paper=painting.rectTransform;
            mill=painting;
            if(!River || !Ruins || !Crew || !Works || !Decor || !Atlas(true) || !Atlas(false) || !Trim)
            {
                Debug.LogWarning("Plaza artwork unavailable");
                enabled=false;return;
            }
            var fit=painting.GetComponent<AspectRatioFitter>();
            if(fit)fit.enabled=false;
            paper.anchorMin=paper.anchorMax=paper.pivot=new Vector2(.5f,1);
            paper.sizeDelta=new Vector2(Width,Height);
            // The painting, ruins, ferry, building sites and touch targets travel together.
            var bank=UiKit.Rect("RiverbankArt",paper);
            Spot(bank,Width*.5f,-PaperTop,WorldWidth,WorldHeight,.5f,1);
            var grass=Part(bank,"UnbuiltRiverbank",River,new Rect(0,0,1,1));
            UiKit.Fill(grass.rectTransform);
            ruins=VillageMeadow.Cover(grass);
            approach=UiKit.Rect("VillagePath",bank).gameObject.AddComponent<VillageApproach>();
            approach.texture=Ruins;
            approach.raycastTarget=false;
            mill.enabled=false;
            accents=paper.Find("VillageAccents").gameObject;
            current=UiKit.Rect("RiverGlints",paper).gameObject.AddComponent<VillageAccents>();
            UiKit.Fill(current.rectTransform);current.raycastTarget=false;current.SetRiver();
            current.transform.SetAsFirstSibling();
            bank.SetAsFirstSibling();
            bridge=DecorAt(paper,"Bridge",UV(34,53,593,532),844,176,330);
            bridge.rectTransform.localScale=new Vector3(-1,1,1);
            skiff=Part(paper,"SpringFerry",Crew,Frame(550,30,459,460));
            Spot(skiff.rectTransform,735,192,150,150,.5f,.14f);

            var lamp=UV(105,622,380,607);
            west=DecorAt(paper,"WestLight",lamp,314,912,92);
            east=DecorAt(paper,"EastLight",lamp,772,912,92);
            east.rectTransform.localScale=new Vector3(-1,1,1);
            gateWalk=Part(paper,"TownWalk",Atlas(true),UV(616,934,311,233));
            Spot(gateWalk.rectTransform,869,343,131,99);
            foreach(int id in new[]{0,7,6,4,1,3,TownBook.Plaza,5,2})
            {
                var plot=UiKit.Rect("Plot"+id,paper);
                plots[id]=plot.gameObject.AddComponent<VillageSite>();
                plots[id].Bind(id,book,visit);
            }
            // The ferry passes the mill on the near side, then sails under the bridge.
            skiff.transform.SetSiblingIndex(plots[0].transform.GetSiblingIndex());
            bridge.transform.SetSiblingIndex(skiff.transform.GetSiblingIndex());
            west.transform.SetAsLastSibling();east.transform.SetAsLastSibling();
            petals=UiKit.Rect("CherryBlossoms",paper).gameObject.AddComponent<VillageAccents>();
            petals.raycastTarget=false;UiKit.Fill(petals.rectTransform);
            petals.SetSpring();
            celebration=UiKit.Rect("VillageCelebration",paper).gameObject.AddComponent<VillageCelebration>();
            Spot(celebration.rectTransform,0,0,Width,Height,0,1);
            celebration.Setup();
            marker=VillageWorksite.MakeMarker(paper,visit,profile.HasAccess(JourneyFeature.Construction));
            jobs=UiKit.Rect("Construction",paper);UiKit.Fill(jobs);
            onVisit=visit;
            Layout();
            SetTown(book);
            Landmarks();
        }

        void Landmarks()
        {
            var center=plots[TownBook.Plaza];
            int level=restored && center.Reveal>.54f?center.Rank:0;
            Show(accents,level>0);
            bridge.enabled=level>=3;
            gateWalk.enabled=level>=3;
            west.enabled=level>=5;east.enabled=level>=6;
            bool working=town.Working(TownBook.Plaza);
            marker.Prompt(restored && !working && !center.Pending && !center.Building,level,
                PlazaReady && level==town.plazaLevel);
            var millSite=plots[0];
            bool running=restored && millSite.Rank>0;
            if(running && !wheel)
            {
                // Anchor the spindle at the side of the mill, in paper coordinates.
                var rig=UiKit.Rect("RiverWheel",paper);
                Spot(rig,224,271,Width,Height);
                rig.localScale=Vector3.one*.74f;
                wheel=rig.gameObject;
                wheelGroup=wheel.AddComponent<CanvasGroup>();
                wheelGroup.blocksRaycasts=false;
                PlazaMillwheel.Attach(mill,rig);
                rig.SetSiblingIndex(skiff.transform.GetSiblingIndex());
            }
            if(wheel){
                Show(wheel,running);
                wheelGroup.alpha=millSite.Rank==1?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.38f,millSite.Progress)):1;
            }
        }

        static void Show(GameObject obj,bool visible){if(obj.activeSelf!=visible)obj.SetActive(visible);}
        internal void SetTown(TownBook book)
        {
            if(!enabled)return;
            town=book;
            ruins.Restore(town,TownBook.ClockMs,!restored);
            for(int i=0;i<plots.Length;i++)
            {
                var plot=plots[i];
                bool queued=plot.Pending;
                plot.SetRank(book.Level(i));
                if(plot.Pending && !queued)changes.Enqueue(plot);
                plot.SetVisible(restored && (plot.Rank>0 || !book.Working(i)));
                if(!book.Working(i))continue;
                if(!sitesInProgress[i])sitesInProgress[i]=VillageWorksite.Make(jobs,plot,onVisit);
                sitesInProgress[i].StartWork(book);
                FitLabel(sitesInProgress[i]);
            }
        }

        void FitLabel(VillageWorksite site)
        {
            float scale=paper.localScale.x;
            float rightLimit=Width*.5f+(viewport.x*.5f-MainMenu.PlazaShortcutDepth-8)/scale;
            site.FitLabel(scale,rightLimit);
        }

        void Layout()
        {
            viewport=view.rect.size;
            if(viewport.x<2 || viewport.y<2)return;
            float scale=MapScale(viewport.x,viewport.y);
            paper.localScale=Vector3.one*scale;
            paper.anchoredPosition=Vector2.down*PaperTop*scale;
            approach.Fit(viewport.y/scale);
            FitLabel(marker);
            foreach(var site in sitesInProgress)if(site)FitLabel(site);
        }

        void LateUpdate()
        {
            if(!paper || town==null)return;
            if(view.rect.size!=viewport)Layout();
            bool visible=!covered();
            float dt=Mathf.Min(Time.unscaledDeltaTime,.08f);
            bool reduced=!GuildSettings.Motion;
            if(visible)quiet-=dt;
            // The regular dispatch ship takes over once the wharf opens.
            bool afloat=restored && plots[4].Rank==0 && !town.Working(4);
            skiff.enabled=afloat;
            if(afloat && visible && !reduced)sailing+=dt;
            float time=reduced?0:sailing;
            float x=1335-Mathf.Repeat(600+time*72,1584);
            float y=461-.298f*x+3*Mathf.Sin(2.7f*time);
            y+=36*Mathf.SmoothStep(0,1,Mathf.InverseLerp(245,82,Mathf.Abs(x-224)));
            skiff.rectTransform.anchoredPosition=new Vector2(x,-y);
            skiff.rectTransform.localRotation=Quaternion.Euler(0,0,2.6f*Mathf.Sin(2.7f*time+.8f));
            current.Ferry(afloat,x,y);
            petals.enabled=restored && !reduced;
            while(changes.Count>0 && (reduced || visible && quiet<=0))
            {
                var plot=changes.Dequeue();
                if(!plot.Pending)continue;
                plot.Begin(reduced);
                plot.SetVisible(restored && (plot.Rank>0 || !town.Working(plot.Index)));
                quiet=reduced?0:.25f;
            }
            long now=TownBook.ClockMs;
            foreach(var plot in plots)
            {
                plot.Tick(dt,visible,reduced);
                var site=sitesInProgress[plot.Index];
                if(site && site.gameObject.activeSelf)site.Draw(town,now,visible,reduced,dt);
            }
            Landmarks();
            ruins.Restore(town,now,!restored);
            // Wait for the crew to clear the site. Only announce while the map can be seen.
            if(!celebration.Advance(dt,visible && restored,reduced))return;
            foreach(var plot in plots)
            {
                int id=plot.Index;
                if(town.pendingCompletions[id]==0 || plot.Pending || plot.Progress<.69f || town.Working(id))continue;
                int rank=owner.AnnounceCompletion(id);
                if(rank==0)continue;
                celebration.Play(plot,rank,reduced);
                break;
            }
        }
        internal void Compare(bool after)
        {
            restored=after;
            if(ruins)ruins.Restore(town,TownBook.ClockMs,!after);
            foreach(var plot in plots)if(plot)plot.SetVisible(after && (plot.Rank>0 || !town.Working(plot.Index)));
            if(jobs)Show(jobs.gameObject,after);
        }
    }
}
