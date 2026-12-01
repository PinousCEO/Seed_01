using UnityEngine;

namespace SevenBells
{
    internal sealed partial class WorldSpell
    {
        // The accents follow the attack footprint. Narrow and travelling strikes leave
        // the space beside the target clear; enclosing spells open around its silhouette.
        void FlightAccents(Vector3 head,Vector3 dir,float t)
        {
            var wing=Vector3.Cross(dir,Mathf.Abs(dir.y)>.90f?Right:Up).normalized;
            var cross=Vector3.Cross(dir,wing);
            float s=size,w=s*Window(t,.12f,.84f);
            switch(element){
                case 1:
                    // Two angled glints travel down the edges and part before the impact.
                    for(int h=-1;h<=1;h+=2){
                        var edge=head+wing*h*(.13f+.11f*t)*s;
                        Brush(edge-dir*.85f*s,edge+wing*h*.24f*w-dir*.37f*s,head,wing,
                            (form==1?.13f:.086f)*w,Dark,Mid,FrostWhite);
                    }
                    break;
                case 2:
                    if(form!=5 && form!=6){
                        var behind=FlightPoint(Mathf.Max(0,t-.32f),0);
                        IonStroke(behind,head,.078f*w,form*3+1);
                    }
                    break;
                case 3:
                    for(int h=-1;h<=1;h+=2){
                        var offset=(wing*Mathf.Cos(5.5f*t)+cross*Mathf.Sin(5.5f*t))*h;
                        var stem=head-dir*.42f*s;
                        Brush(stem,stem+offset*.34f*w+dir*.13f*s,head+offset*.22f*w,wing+cross,
                            .105f*w,Dark,Mid,Lit);
                    }
                    break;
                case 4:
                    // A travelling aperture frames the front and closes before contact.
                    for(int h=0;h<2;h++)
                        Crescent(head-dir*.32f*s,wing,cross,h*Mathf.PI+2.8f*t,1.94f,(.32f+.15f*(1-t))*s,
                            .096f*w,Dark,Mid,Lit);
                    break;
            }
        }


        // A low ice shelf crosses the ground. Its leading face lifts, fractures and settles.
        void IceSurge(float t)
        {
            float advance=1-Mathf.Pow(1-Unit(t/.69f),2);
            float release=1-Smooth((t-.47f)/.53f);
            int arms=primary?4:1;
            for(int i=0;i<arms;i++){
                var d=primary?Rad(i*Tau/4):Incoming;
                var across=Vector3.Cross(Up,d);
                for(int k=-1;k<=1;k++){
                    float offset=k*.15f;
                    var foot=(d*(.18f+advance*(.90f-.17f*Mathf.Abs(k)))+across*offset+Up*.07f)*size;
                    float w=size*release*Smooth(t/.15f)*(primary?1:.69f);
                    var lip=foot+(d*.28f+Up*(.39f-.11f*Mathf.Abs(k)))*w;
                    g.Gem(foot-d*w*.43f,lip,w*.22f,IceDepth,IceFace,.67f,.54f,4);
                    var edge=(Up*.015f+d*.01f)*size;
                    Brush(lip+edge-across*.14f*w,lip+edge,lip+edge+across*.14f*w,d+Up,.031f*w,IceFace,IceEdge,FrostWhite);
                }
            }
        }

        void IceCuts(float t)
        {
            float s=size,w=Window(t,.13f,.64f)*s;
            var d=Incoming;var side=Vector3.Cross(Up,d);
            var p=Up*.18f*s;
            if(form==0 || form==3 || form==8){
                int cuts=form==0?1:form==3?4:6;
                for(int i=0;i<cuts;i++){
                    float offset=(i-(cuts-1)*.5f)*.42f;
                    var foot=p+d*(offset+.56f*t)*s;
                    var edge=form==8?((i%2==0?side:-side)*.6f+Up*.75f):d;
                    Brush(foot-edge*.65f*w,foot+Up*.18f*w,foot+edge*.67f*w,side+Up*.42f,.16f*w,Dark,Mid,FrostWhite);
                }
            }else if(form==1 || form==5 || form==9){
                int sheets=form==9?4:2;
                for(int i=0;i<sheets;i++){
                    float a=i*Tau/sheets+(form==5?4.8f*t:1.35f*t);
                    var incline=form==1?Up*.94f+Forward*.35f:Forward+Up*(i%2==0?.62f:-.18f);
                    float r=form==9?(.30f+1.0f*t):form==1?.80f:.93f;
                    Crescent(p+Up*.21f*s,Right,incline,a,form==1?2.55f:1.92f,r*s,.17f*w,Dark,Mid,FrostWhite);
                }
            }else{
                int arms=form==2?3:form==4?4:form==7?3:6;
                for(int i=0;i<arms;i++){
                    var radial=form==7?Forward:Rad(i*Tau/arms+.24f);
                    var origin=form==7?from+Right*(i-1)*.36f*s+p:p;
                    float extent=(form==6?1-Smooth(t/.62f):Smooth(t/.55f))*.95f*s;
                    var end=origin+radial*(.12f*s+extent);
                    var tangent=Vector3.Cross(Up,radial);
                    Brush(origin,end+Up*.11f*s,end+Up*.15f*s,tangent,.094f*w,Dark,Mid,FrostWhite);
                    for(int h=-1;h<=1;h+=2){
                        var branch=Vector3.Lerp(origin,end,.56f);
                        var tip=end+tangent*(h*.31f*w);
                        Brush(branch,branch+tangent*(h*.16f*w),tip,tangent,.068f*w,Dark,Mid,FrostWhite);
                    }
                }
            }
        }

        void IonStroke(Vector3 start,Vector3 end,float width,int seed)
        {
            var d=end-start;
            if(width<.005f || d.sqrMagnitude<.0003f)return;
            var side=Vector3.Cross(Mathf.Abs(d.normalized.y)>.9f?Forward:Up,d).normalized;
            // A stepped leader has corners and short forks rather than a smooth spline.
            for(int i=0;i<7;i++){
                float u=i/6f;
                float swing=(i%2==0?-1:1)*(.11f+.21f*Noise(seed+i))*Mathf.Sin(u*Mathf.PI);
                sweep[i]=start+d*u+side*(swing*size);
                breadth[i]=width*(.15f+.85f*Mathf.Sin(u*Mathf.PI));
            }
            g.PaintedBand(sweep,breadth,7,side,Dark,Mid,Lit);
        }

        void StormStrike(float t)
        {
            float s=size;
            float first=1-Smooth(t/.43f),returnStroke=Window(Unit((t-.38f)/.58f),.18f,.50f);
            float width=(first+.9f*returnStroke)*.115f*s;
            var p=Up*.30f*s;var d=Incoming;var side=Vector3.Cross(Up,d);
            if(form==5){
                var mid=from*.55f+Up*.26f*s;
                IonStroke(from,mid,width,9);
                IonStroke(mid,p,width,17);
                if(returnStroke>.1f)IonStroke(mid,mid+side*.60f*s+Up*.25f*s,width*.65f,5);
            }else if(form==2 || form==6 || form==9){
                int count=form==2?2:form==6?1:5;
                for(int i=0;i<count;i++){
                    var ray=Rad(i*Tau/count+.42f);
                    var foot=p+ray*((form==9?.64f:.20f)*s);
                    var apex=foot+(ray*(.39f+returnStroke*.43f)+Up*(form==6?2.55f:1.71f))*s;
                    IonStroke(apex,foot,width*(form==6?1.7f:1.1f),i*7);
                    IonStroke(Vector3.Lerp(apex,foot,.52f),foot+Vector3.Cross(Up,ray)*.60f*s,width*.48f,i);
                }
            }else{
                int count=form==4?4:form==1?2:form==7?3:1;
                for(int i=0;i<count;i++){
                    var dir=form==4?Rad(i*Tau/4):form==1?(d+side*(i==0?.70f:-.70f)).normalized:d;
                    var center=form==7?from+p+Right*(i-1)*.38f*s:p;
                    var start=form==7?center+Up*.84f*s:center-dir*(form==8?1.21f:.62f)*s;
                    var end=center+dir*((form==0?.82f:1.20f)*s);
                    IonStroke(start,end,width,i+form);
                    if(form==3 || form==8)IonStroke((start+end)*.5f,end+side*.58f*s,width*.59f,i+12);
                }
            }
        }

        static readonly Color32 BudInk=new(114,41,72,90),PetalPink=new(234,101,137,180),PetalLight=new(255,202,171,229);
        void Flower(Vector3 foot,float radius,float t,int petals)
        {
            float open=Smooth(t/.45f),fall=1-Smooth((t-.63f)/.37f);
            for(int i=0;i<petals;i++){
                var radial=Rad(i*Tau/petals+.4f);
                var side=Vector3.Cross(Up,radial);
                var tip=foot+(radial*(.24f+.8f*open)+Up*(.96f-.79f*open))*radius;
                Brush(foot,tip+Up*.39f*radius,tip,side,radius*.30f*fall,BudInk,PetalPink,PetalLight);
            }
        }

        void GardenStrike(float t)
        {
            float s=size,w=s*Window(t,.18f,.63f);
            var p=Up*.14f*s;var d=Incoming;
            if(form==1 || form==2 || form==5 || form==6 || form==9){
                int buds=form==9?4:form==5?3:form==1?2:1;
                for(int i=0;i<buds;i++){
                    var dir=Rad(i*Tau/buds+t*(form==5?1.45f:.30f));
                    var rootAt=p+dir*((buds==1?.12f:.53f)*s);
                    var tip=rootAt+Up*(form==2?1.28f:form==6?.89f:.58f)*w+dir*.24f*w;
                    Brush(rootAt,tip-dir*.43f*w,tip,Right,.11f*w,Dark,Mid,Lit);
                    Flower(tip,(form==6?.69f:form==2?.47f:.37f)*w,t,form==6?6:4);
                }
            }else{
                int count=form==0?1:form==4?4:form==7?3:5;
                for(int i=0;i<count;i++){
                    var dir=form==4?Rad(i*Tau/count):d;
                    var foot=form==7?from+p+Right*(i-1)*.34f*s:p;
                    if(form==3 || form==8)foot+=dir*(i-2)*.39f*s;
                    var tip=foot+(dir*(form==0?.95f:.35f)+Up*(.37f+.55f*Noise(i)))*w;
                    Brush(foot,tip-dir*.62f*w,tip,Vector3.Cross(Up,dir),.13f*w,Dark,Mid,Lit);
                    if(form==0 || form==8)Flower(tip,.28f*w,t,4);
                    else LeafBlade(tip,(dir+Up*.56f).normalized,.42f*w,1);
                }
            }
        }

        // Three edges of the same sunbeam open over the targets, then retreat upwards.
        // The moving foot reaches the actor on the same frame as the combat hit.
        void DrawDaybreak()
        {
            lightGeometry.Clear();
            float elapsed=age-travel;
            float arrival=travel>0?Smooth(age/travel):1;
            float fade=Smooth(elapsed/.49f);
            float strength=Smooth(age/.11f)*(1-fade);
            float flash=elapsed<0?0:1-Smooth(elapsed/.15f);
            var axis=new Vector3(-.66f,1.82f,.69f)*size;
            var across=new Vector3(.91f,.16f,.17f).normalized;
            var foot=Up*(.14f*size);
            int rays=primary?3:1;
            for(int i=0;i<rays;i++){
                float offset=i==0?0:i==1?-.29f:.23f;
                float breadthScale=(i==0?.32f:i==1?.14f:.066f)*size*strength;
                float low=Mathf.Max(1-arrival,fade*.88f);
                for(int j=0;j<8;j++){
                    float u=j/7f,h=Mathf.Lerp(low,1,u);
                    sweep[j]=foot+axis*h+across*offset*(.61f+h*.88f)*size;
                    breadth[j]=breadthScale*(.43f+.96f*h)*Mathf.Sin(u*Mathf.PI);
                }
                var sun=i==1?new Color32(182,119,52,171):new Color32(254,210,136,164);
                lightGeometry.LightBand(sweep,breadth,8,across,sun);
                if(i==0){
                    // The rim catches the light on one edge of the widening shaft.
                    // Its base remains pinned to the struck tile as the upper edge retreats.
                    for(int j=0;j<8;j++){
                        sweep[j]+=across*breadth[j]*.47f;
                        breadth[j]*=.19f;
                    }
                    lightGeometry.LightBand(sweep,breadth,8,across,new Color32(255,244,196,238));
                }
                if(i==0 && arrival>.06f){
                    var head=foot+axis*low;
                    float span=(.16f+.48f*flash)*strength;
                    g.Ray(head,-axis,span*size,.048f*size*strength,Mid,Lit,Dark);
                }
            }
            if(elapsed>=0){
                // A short flattened reflection runs across the struck tile.
                float spread=size*(.19f+.48f*Smooth(elapsed/.16f));
                var d=new Vector3(1,0,.19f).normalized;
                Beam(foot-d*spread,foot+d*spread,(.08f+.11f*flash)*size*strength,Forward,new Color32(255,202,92,211));
            }
            Illuminate(foot,.16f*strength+.83f*flash);
            g.Upload(mesh);UploadWake();
        }

        void SolarStrike(float t)
        {
            float s=size,w=Window(t,.095f,.55f)*s;
            var p=Up*.29f*s;var d=Incoming;
            if(form==1 || form==4 || form==5 || form==6 || form==9){
                int arcs=form==4?4:form==6?1:form==9?3:2;
                for(int i=0;i<arcs;i++){
                    var plane=Quaternion.Euler(form==4?5:27+i*36,form==6?0:t*49+i*31,form==6?0:i*20);
                    float a=i*Tau/arcs+(form==6?-t*3.3f:t*3.0f);
                    var u=plane*Right;var v=plane*Forward;
                    Crescent(p+Up*.28f*w,u,v,a,form==6?Tau*.89f:Tau/(arcs+.45f),
                        (form==4?.28f+.98f*t:.78f)*s,.13f*w,Dark,Mid,Lit);
                    var tip=p+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*.77f*s;
                    g.Ray(tip+Up*.29f*w,Up,.55f*w,.082f*w,Mid,Lit,Dark);
                }
            }else{
                int count=form==2?1:form==7?3:form==0?1:5;
                for(int i=0;i<count;i++){
                    var foot=form==7?from+p+Right*(i-1)*.41f*s:p+d*((i-(count-1)*.5f)*.41f*s);
                    var axis=form==0?d:form==8?(Up+d*.70f):Up;
                    float height=form==2?2.13f:1.0f;
                    var apex=foot+axis*(height*w);
                    Brush(apex,foot+axis*.24f*w,foot,Right+Forward,.18f*w,Dark,Mid,Lit);
                    var side=Vector3.Cross(axis,Right+Forward).normalized;
                    Brush(foot-side*.34f*w,foot+axis*.13f*w,foot+side*.34f*w,axis,.061f*w,Dark,Mid,Lit);
                }
            }
        }
    }
}
