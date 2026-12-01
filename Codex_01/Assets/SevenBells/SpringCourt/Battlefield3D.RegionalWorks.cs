using UnityEngine;

namespace SevenBells
{
    public sealed partial class Battlefield3D
    {
        Transform movingWork;
        Vector3 workPivot, workAxis;
        enum Motion { Turn, Swing, Lift, Breathe, Travel }
        Motion workMotion;
        float workSpeed, workAmplitude;

        void LateUpdate()
        {
            if(!movingWork)return;
            float t=Time.time*workSpeed;
            switch(workMotion)
            {
                case Motion.Turn: movingWork.localRotation=Quaternion.AngleAxis(t,workAxis);break;
                case Motion.Swing: movingWork.localRotation=Quaternion.AngleAxis(Mathf.Sin(t)*workAmplitude,workAxis);break;
                case Motion.Lift: movingWork.localPosition=workPivot+workAxis*((.5f+.5f*Mathf.Sin(t))*workAmplitude);break;
                case Motion.Travel: movingWork.localPosition=workPivot+workAxis*(Mathf.Sin(t)*workAmplitude);break;
                case Motion.Breathe:
                    movingWork.localScale=new Vector3(1,1+(.58f*Mathf.Sin(t)+.42f*Mathf.Sin(t*2.37f))*workAmplitude,1);
                    break;
            }
        }

        // Each shoulder holds a working miniature. Fixed masonry is batched with
        // the court; all moving parts share one mesh and a pivot at their axle.
        void RegionalWorkshop(MB set,int region)
        {
            var moving=new MB();
            bool left=region%3!=0;
            float x=left?minX-.98f:maxX+.98f;
            float z=Mathf.Lerp(minZ,maxZ,region%2==0?.68f:.33f);
            var origin=new Vector3(x,Height(new Vector2(x,z)),z);
            var palette=H(LightTones[region]);
            var bronze=H(0xC29250);var brass=H(0xF2CE83);var iron=H(0x354451);
            var wood=H(0x855739);var oak=H(0xC08C57);var cream=H(0xEFDFC0);
            var dark=P.stoneDark;var face=P.stone;
            Vector3 V(float a,float b,float c)=>new Vector3(a,b,c);
            MB batch=set;
            void Block(Vector3 center,Vector3 size,Color col,float bevel=.06f)=>
                Bevel(batch,center,size,col,Color.Lerp(col,cream,.3f),.10f,bevel);
            void Shaft(Vector3 a,Vector3 b,float r,float r2,Color tone,int sides=12)=>
                Taper(batch,a,b,r,r2,tone,sides);
            void Band(float y,float r,float h,Color c,int sides=16)=>
                Shaft(V(0,y,0),V(0,y+h,0),r,r,c,sides);
            void Hoop(float radius,int sides,float thick,Color c,float depth=0,int spokes=0)
            {
                Vector3 Rim(float a)=>V(radius*Mathf.Sin(a),radius*Mathf.Cos(a),depth);
                for(int i=0;i<sides;i++){
                    float a=i*2*Mathf.PI/sides;
                    Shaft(Rim(a),Rim((i+1)*2*Mathf.PI/sides),thick,thick,c,8);
                    if(spokes>0 && i%(sides/spokes)==0)Shaft(V(0,0,depth),Rim(a),thick*.62f,thick*.53f,c,7);
                }
            }
            // A solid foundation, deep shadows at the foot, and two stepped rims
            // make the size and direction of light visible from the game camera.
            int start=set.v.Count;
            Block(V(0,.09f,0),V(1.35f,.22f,1.52f),dark,.085f);
            Block(V(0,.215f,0),V(1.22f,.115f,1.38f),face,.045f);
            void Uprights(float height)
            {
                foreach(int side in new[]{-1,1}){
                    Block(V(side*.46f,height*.5f+.21f,.13f),V(.19f,height,.31f),wood);
                    Block(V(side*.46f,height+.20f,.13f),V(.34f,.12f,.46f),bronze);}
                Block(V(0,height+.33f,.13f),V(1.26f,.18f,.38f),oak);
            }
            void MotionAt(float height,float depth,Motion motion,Vector3 axis,float speed,float amplitude=1)
            {
                workPivot=origin+V(0,height,depth);
                workMotion=motion;workAxis=axis;workSpeed=speed;workAmplitude=amplitude;
                batch=moving;
            }
            void Crystal(Vector3 foot,Vector3 direction,float r,Color body,Color tip)
            {
                var shoulder=foot+direction*.71f;
                Shaft(foot,shoulder,r*.59f,r,body,6);
                Shaft(shoulder,foot+direction,r,0,tip,6);
            }
            void Sail(float angle,float radius,Color cloth)
            {
                var dir=V(Mathf.Sin(angle),Mathf.Cos(angle),0);
                var cross=V(dir.y,-dir.x,0);
                var a=dir*radius*.26f;var b=dir*radius;
                Shaft(Vector3.zero,b,.032f,.025f,bronze,7);
                for(int j=0;j<5;j++){
                    var place=Vector3.Lerp(a,b,j*.18f);
                    Shaft(place,place+cross*(.11f+j*.027f),.052f,.047f,cloth,4);}
            }
            void Bell(float size,Color tone)
            {
                Shaft(Vector3.zero,V(0,-.17f*size,0),.09f*size,.24f*size,brass);
                Shaft(V(0,-.17f*size,0),V(0,-.48f*size,0),.24f*size,.32f*size,tone);
                Shaft(V(0,-.48f*size,0),V(0,-.60f*size,0),.32f*size,.43f*size,tone);
                Band(-.63f*size,.43f*size,.06f*size,brass);
                Shaft(V(0,-.58f*size,0),V(0,-.75f*size,0),.076f*size,.095f*size,dark);
            }
            switch(region)
            {
                case 1: // Crucible with an open firebox and three tongues of flame
                    Band(.25f,.56f,.12f,iron,10);
                    Shaft(V(0,.36f,0),V(0,.91f,0),.45f,.62f,H(0x914B37),10);
                    Band(.88f,.65f,.12f,bronze,10);Band(.99f,.53f,.035f,H(0xF06A30),12);
                    foreach(int side in new[]{-1,1})Block(V(side*.57f,.66f,0),V(.21f,.22f,.36f),iron);
                    MotionAt(1.02f,0,Motion.Breathe,Vector3.up,3.5f,.20f);
                    for(int i=0;i<7;i++){float a=i*2.40f;var foot=V(Mathf.Cos(a)*.29f,0,Mathf.Sin(a)*.27f);
                        Crystal(foot,V(.09f,.39f+(i%3)*.12f,.08f),.15f,H(0xF47132),H(0xFFCD55));}
                    Crystal(V(0,0,0),V(-.10f,.89f,.08f),.17f,H(0xFFE06F),H(0xFFF3A7));break;
                case 2: // A moon dial turns inside its fixed stone cradle
                case 19: // Inclined astronomical armillary and its counterweight
                    Shaft(V(0,.23f,0),V(0,.78f,0),.48f,.21f,dark);
                    Band(.71f,.32f,.13f,bronze);
                    MotionAt(1.29f,0,Motion.Turn,region==2?Vector3.up:V(.17f,1,.24f).normalized,region==2?15:21);
                    Hoop(.59f,32,.047f,region==2?cream:brass);
                    for(int i=0;i<28;i++){
                        float a=i*2*Mathf.PI/28,b=(i+1)*2*Mathf.PI/28;
                        Vector3 Arc(float t)=>V(.47f*Mathf.Sin(t),.15f*Mathf.Cos(t),.42f*Mathf.Cos(t));
                        Shaft(Arc(a),Arc(b),.031f,.031f,bronze,8);}
                    if(region==2){
                        for(int j=0;j<20;j++){float a=(67+j*11.3f)*Mathf.Deg2Rad,b=a+.197f;
                            Shaft(V(.36f*Mathf.Cos(a),.36f*Mathf.Sin(a),0),V(.36f*Mathf.Cos(b),.36f*Mathf.Sin(b),0),
                                .014f+.11f*Mathf.Sin(j*Mathf.PI/20),.014f+.11f*Mathf.Sin((j+1)*Mathf.PI/20),cream,9);}
                    }else{Crystal(V(0,-.24f,0),V(0,.48f,0),.17f,H(0x5C84AA),H(0xADCDED));Shaft(V(-.44f,-.38f,0),V(.44f,.38f,0),.037f,.037f,brass);}
                    break;
                case 3: case 13: case 17: // Ore bucket, rail trolley or opal cage
                    if(region==13){
                        for(int i=-5;i<=5;i++)Block(V(0,.31f,i*.28f),V(1.06f,.12f,.13f),wood);
                        foreach(int side in new[]{-1,1})Block(V(side*.34f,.42f,0),V(.08f,.09f,3.23f),iron);
                        MotionAt(.50f,0,Motion.Travel,Vector3.forward,.83f,.77f);
                    }else{Uprights(1.76f);MotionAt(1.25f,0,Motion.Lift,Vector3.up,.91f,.31f);
                        Shaft(V(0,-.44f,0),V(0,.72f,0),.033f,.033f,bronze);}
                    float cy=region==13?.25f:-.54f;
                    Block(V(0,cy,0),V(.80f,.37f,.83f),region==3?oak:iron);
                    Block(V(0,cy+.18f,0),V(.88f,.09f,.92f),bronze);
                    for(int j=-1;j<=1;j++)Crystal(V(j*.22f,cy+.21f,.08f*j),V(j*.09f,.36f-.08f*Mathf.Abs(j),-.06f),.134f,
                        region==17?H(0x5BAAA2):region==3?bronze:H(0x648094),region==17?H(0xCDACDB):brass);break;
                case 4:case 11: // Ice chime or a conservatory flower opening to the sun
                    Shaft(V(0,.22f,0),V(0,.71f,0),.38f,.25f,face,8);
                    MotionAt(.71f,0,Motion.Swing,Vector3.forward,1.04f,region==4?4:7);
                    for(int j=0;j<7;j++){
                        float a=j*2.40f;var d=V(Mathf.Cos(a),0,Mathf.Sin(a));
                        Crystal(d*.09f,d*(region==4?.28f:.44f)+Vector3.up*(.67f+.24f*Mathf.Cos(a)),.16f,
                            region==4?H(0x7CBACD):H(0xAA72AE),region==4?H(0xDCF5FA):H(0xEACDCD));}
                    Crystal(Vector3.zero,V(.02f,1.05f,0),.17f,region==4?H(0x8ED1DE):bronze,cream);break;
                case 5:case 10:case 16:
                    Uprights(1.53f);
                    MotionAt(1.72f,0,Motion.Swing,region==16?Vector3.right:Vector3.forward,region==10?.87f:1.42f,region==10?8:14);
                    if(region==10){
                        Shaft(Vector3.zero,V(0,-.21f,0),.024f,.024f,bronze);
                        Shaft(V(0,-.21f,0),V(0,-.33f,0),.20f,.33f,bronze);
                        Shaft(V(0,-.33f,0),V(0,-.81f,0),.32f,.29f,H(0xFFA963),10);
                        Band(-.84f,.31f,.075f,bronze,10);Shaft(V(0,-.84f,0),V(0,-1.10f,0),.029f,.062f,H(0xB55F4C));
                    }else{Bell(region==5?1.38f:1.04f,region==5?H(0x799488):H(0xB987A4));
                        if(region==16)for(int j=-2;j<=2;j++)Shaft(V(j*.16f,-.18f,.09f),V(j*.16f,-.65f-Mathf.Abs(j)*.086f,.09f),.052f,.055f,brass);}
                    break;
                case 6:case 15:
                    Shaft(V(0,.22f,.05f),V(0,1.36f,.05f),.52f,.31f,region==6?iron:cream,8);
                    Shaft(V(0,1.30f,.05f),V(0,1.68f,.05f),.44f,.07f,region==6?bronze:H(0x578CA2),8);
                    MotionAt(1.25f,-.33f,Motion.Turn,Vector3.forward,region==6?19:34);
                    if(region==6){Hoop(.58f,24,.095f,brass,0,6);
                        for(int j=0;j<12;j++){float a=j*Mathf.PI/6;var n=V(Mathf.Cos(a),Mathf.Sin(a),0);
                            Shaft(n*.53f,n*.71f,.094f,.085f,bronze,4);}}
                    else for(int j=0;j<4;j++)Sail(j*Mathf.PI*.5f,.97f,cream);
                    Shaft(V(0,0,-.15f),V(0,0,.10f),.12f,.15f,bronze);break;
                case 7: // Suspended folio pages, turning on their spine
                    Shaft(V(0,.20f,0),V(0,.96f,0),.41f,.19f,wood);
                    Block(V(0,.98f,0),V(1.2f,.11f,.9f),oak);
                    Block(V(.24f,1.07f,0),V(.53f,.11f,.79f),cream);
                    MotionAt(1.14f,0,Motion.Swing,Vector3.forward,.96f,31);
                    for(int j=0;j<6;j++){
                        Block(V(-.048f-j*.082f,.023f*j,0),V(.094f,.025f,.78f),cream,.009f);
                        if(j>1)for(int k=-1;k<=1;k++)Block(V(-.048f-j*.082f,.023f*j+.015f,k*.15f),V(.073f,.008f,.014f),bronze,.002f);}
                    break;
                case 8:case 14: // Hanging skep or a basket of apples on a balance
                    Uprights(1.54f);MotionAt(1.72f,0,Motion.Swing,Vector3.right,1.05f,9);
                    Shaft(Vector3.zero,V(0,-.45f,0),.027f,.027f,wood);
                    if(region==8){
                        for(int j=0;j<6;j++)Band(-.49f-j*.10f,.19f+Mathf.Sin(j*Mathf.PI/6)*.20f,.113f,j%2==0?brass:bronze);
                        Block(V(0,-.83f,-.375f),V(.12f,.12f,.036f),dark,.019f);
                    }else{
                        foreach(int side in new[]{-1,1})Shaft(V(0,-.23f,0),V(side*.37f,-.67f,0),.025f,.025f,wood);
                        Shaft(V(0,-.96f,0),V(0,-.69f,0),.29f,.46f,oak,12);
                        for(int j=0;j<6;j++){float a=j*2.4f;Rock(moving,V(.24f*Mathf.Cos(a),-.67f,.23f*Mathf.Sin(a)),V(.14f,.15f,.14f),H(j%2==0?0xD06350:0xDE9849));}}
                    break;
                case 9: // Revolving lighthouse lantern with fresnel lens
                    Shaft(V(0,.22f,0),V(0,1.38f,0),.51f,.28f,cream);
                    Band(.76f,.42f,.16f,H(0xBD795F));Band(1.39f,.40f,.12f,bronze);
                    MotionAt(1.53f,0,Motion.Turn,Vector3.up,36);
                    Band(0,.24f,.36f,H(0xF3CE7A));for(int j=0;j<4;j++)Band(j*.085f,.26f,.023f,cream);
                    Block(V(0,.17f,.22f),V(.36f,.36f,.083f),iron);
                    Shaft(V(0,.38f,0),V(0,.61f,0),.41f,.045f,H(0x7F5951));break;
                case 12:case 18: // Caravan pennant or a silk shuttle on a miniature loom
                    Uprights(1.23f);
                    if(region==18){
                        for(int j=-5;j<=5;j++)Shaft(V(j*.09f,.34f,-.05f),V(j*.09f,1.51f,-.05f),.018f,.018f,j%2==0?cream:H(0xC883A6),6);
                        MotionAt(.88f,-.14f,Motion.Travel,Vector3.right,1.7f,.37f);
                        Crystal(V(-.30f,0,0),V(.60f,.04f,0),.089f,oak,brass);
                    }else{
                        MotionAt(1.45f,-.07f,Motion.Swing,Vector3.right,1.43f,12);
                        for(int j=0;j<6;j++)Block(V((j-2.5f)*.17f,-.29f,.026f*Mathf.Cos(j)),V(.174f,.56f,.067f),j%2==0?H(0x4D9293):cream,.016f);
                        for(int j=-2;j<=2;j++)Shaft(V(j*.18f,-.57f,0),V(j*.18f,-.72f,0),.052f,.008f,brass,6);}
                    break;
            }
            for(int i=start;i<set.v.Count;i++)set.v[i]+=origin;
            movingWork=Emit("WorkingLandmark",moving,solid,true).transform;
            movingWork.localPosition=workPivot;
        }
    }
}