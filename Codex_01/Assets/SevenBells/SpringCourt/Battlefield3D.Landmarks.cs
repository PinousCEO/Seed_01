using UnityEngine;

namespace SevenBells
{
    public sealed partial class Battlefield3D
    {
        // Ground and trim follow the route order in RaidCodex.
        static readonly int[] GroundTones = {
            0x317975,0x794C44,0x3E577A,0x947044,0x567990,0x516F59,0x77684C,0x55566E,0x827743,0x36777C,
            0x4D6578,0x56867F,0x877A63,0x4E5D79,0x637A50,0x708995,0x516B87,0x655D84,0x685B77,0x444F70
        };
        static readonly int[] LightTones = {
            0xD7B96C,0xECA177,0xADC8DE,0xE4C583,0xCDDDE3,0xB7CA83,0xE4BD72,0xC2AD96,0xE3C566,0xE4A38F,
            0xE7A864,0xD6B9D4,0x93CDCB,0xCDB476,0xD89079,0xE2CE94,0xD1A9B1,0x98CDBC,0xC89CBE,0xD7BA79
        };
        internal static Color GroundTone(int region) => H(GroundTones[Mathf.Clamp(region,0,GroundTones.Length-1)]);
        static Palette RegionPalette(int region)
        {
            if (region == 0) return Meadow;
            var ground = GroundTone(region);
            var trim = H(LightTones[region]);
            var p = Meadow;
            p.stone = Color.Lerp(ground,trim,.27f);
            p.stoneDark = ground*.66f;
            p.soil = Color.Lerp(ground,p.soil,.13f);
            p.sand = Color.Lerp(ground,trim,.65f);
            p.moss = Color.Lerp(ground,p.moss,.20f);
            p.grassLow = ground*.76f;
            p.grassHigh = Color.Lerp(ground,trim,.24f);
            p.grassTip = Color.Lerp(ground,trim,.57f);
            p.leafDark = Color.Lerp(ground*.58f,p.leafDark,.20f);
            p.leafLight = Color.Lerp(p.grassHigh,trim,.22f);
            p.trunk = Color.Lerp(p.trunk,ground,.47f);
            p.rock = Color.Lerp(p.stone,p.stoneDark,.18f);
            p.flowers = new[]{trim,Color.Lerp(trim,Color.white,.6f),p.grassTip};
            return p;
        }

        // One miniature at the outer shoulder. All geometry is baked into the terrain draw call.
        void RegionLandmark(MB mesh, int region)
        {
            var ground = GroundTone(region);
            var trim = H(LightTones[region]);
            var foot = new Vector2(maxX + .53f, Mathf.Lerp(minZ,maxZ,.66f));
            var origin = new Vector3(foot.x,Height(foot),foot.y);
            Vector3 Pnt(float x,float y,float z=0) => origin+new Vector3(x,y,z)*.86f;
            void Rod(Vector3 a,Vector3 b,float thickness,Color color) =>
                Taper(mesh,a,b,thickness,thickness,color,8);
            void Pole(float x,float y,float h,float baseR,float topR,Color color,int faces=8,float z=0) =>
                Taper(mesh,Pnt(x,y,z),Pnt(x,y+h,z),baseR,topR,color,faces);
            void Hoop(float x,float y,float rx,float ry,Color color,int sides=16,float depth=0,float tilt=0)
            {
                Vector3 Point(int i)
                {
                    float a=2*Mathf.PI*i/sides, dx=rx*Mathf.Cos(a);
                    return Pnt(x+dx,y+ry*Mathf.Sin(a),depth+tilt*dx);
                }
                for(int i=0;i<sides;i++)Rod(Point(i),Point(i+1),.038f,color);
            }
            void Box(float x,float y,float z,float w,float h,float d,Color color) =>
                Bevel(mesh,Pnt(x,y,z),new Vector3(w,h,d)*.86f,color,trim,.12f,.045f);
            void Spokes(int count,float y,float radius)
            {
                for(int i=0;i<count;i++)
                {
                    float a=i*2*Mathf.PI/count;
                    Rod(Pnt(0,y),Pnt(radius*Mathf.Cos(a),y+radius*Mathf.Sin(a)),.034f,trim);
                }
            }
            Box(0,.08f,0,.99f,.16f,.65f,ground);
            switch(region)
            {
                case 0: // Brass sluice wheel
                    Pole(0,.1f,.62f,.12f,.09f,ground); Hoop(0,.78f,.47f,.47f,trim); Spokes(8,.78f,.47f); break;
                case 1: // Split crucible and glowing core
                    Pole(0,.15f,.48f,.24f,.48f,ground); Pole(0,.6f,.09f,.49f,.47f,trim);
                    Pole(-.12f,.66f,.45f,.17f,.015f,H(0xE19061),5); Pole(.15f,.65f,.27f,.13f,.01f,trim,5); break;
                case 2: // Crescent lock, two tapered chains of facets
                    for(int i=0;i<12;i++){
                        float a=(68+i*19)*Mathf.Deg2Rad,b=a+19*Mathf.Deg2Rad;
                        Taper(mesh,Pnt(.48f*Mathf.Cos(a),.69f+.54f*Mathf.Sin(a)),Pnt(.48f*Mathf.Cos(b),.69f+.54f*Mathf.Sin(b)),
                            .018f+.098f*Mathf.Sin(i*Mathf.PI/12),.018f+.098f*Mathf.Sin((i+1)*Mathf.PI/12),trim,8);}
                    break;
                case 3: // Sandstone caravan arch
                    Box(-.34f,.51f,0,.23f,.92f,.39f,ground); Box(.34f,.51f,0,.23f,.92f,.39f,ground);
                    Box(0,1.04f,0,.96f,.20f,.44f,trim); Box(0,1.19f,0,.28f,.17f,.49f,ground); break;
                case 4: case 17: // Ice spires and low branching opal seam
                    for(int j=-1;j<=1;j++){
                        float h=(j==0?1.23f:.70f)*(region==4?1:.78f);
                        var tip=Pnt(j*(region==4?.34f:.49f),h+.16f,j*.09f);
                        var shoulder=Vector3.Lerp(Pnt(j*.23f,.14f),tip,.65f);
                        Taper(mesh,Pnt(j*.23f,.14f),shoulder,.12f,.17f,j==0?trim:ground,5);
                        Taper(mesh,shoulder,tip,.17f,0,Color.Lerp(ground,trim,.79f),5);}
                    if(region==17)Box(0,.35f,-.13f,.89f,.14f,.28f,trim);break;
                case 5: // Root-bound sarcophagus
                    Box(0,.38f,0,.87f,.49f,.56f,ground); Box(0,.69f,0,.99f,.15f,.64f,trim);
                    for(int j=-1;j<=1;j++)Rod(Pnt(j*.25f-.11f,.13f,-.31f),Pnt(j*.25f+.12f,.76f,-.31f),.047f,H(0x83875A));break;
                case 6: // Clock escapement and pendulum
                    Box(0,.73f,.10f,.17f,1.22f,.16f,ground); Hoop(-.17f,1.04f,.26f,.26f,trim,10);
                    Hoop(.22f,.88f,.18f,.18f,trim,8); Rod(Pnt(0,.98f,-.12f),Pnt(.14f,.33f,-.12f),.032f,trim);
                    Pole(.14f,.23f,.14f,.105f,.08f,trim);break;
                case 7: // Open book on a lectern
                    Pole(0,.13f,.57f,.20f,.10f,ground);for(int j=-1;j<=1;j+=2){
                        for(int k=0;k<4;k++)Box(j*(.08f+k*.091f),.66f+.065f*k,0,.12f,.095f,.55f,trim);}
                    break;
                case 8: // Wax lantern
                    Hoop(-.21f,.53f,.25f,.27f,trim,6); Hoop(.23f,.53f,.25f,.27f,trim,6);
                    Hoop(.01f,.93f,.25f,.27f,trim,6);break;
                case 9: case 10: // Reef lighthouse or suspended harbour lantern
                    if(region==9){Pole(0,.14f,.73f,.30f,.17f,ground);Pole(0,.86f,.25f,.15f,.15f,trim);
                        Pole(0,1.11f,.22f,.28f,.015f,ground);}
                    else{Box(-.33f,.73f,.04f,.11f,1.16f,.12f,ground);Box(-.07f,1.26f,.04f,.65f,.12f,.14f,ground);
                        Rod(Pnt(.19f,1.23f),Pnt(.19f,1.05f),.028f,trim);Pole(.19f,.63f,.38f,.14f,.22f,trim,6);
                        Pole(.19f,1.01f,.10f,.23f,.07f,ground,6);}break;
                case 11: // Three glazed greenhouse petals
                    Hoop(0,.77f,.17f,.47f,trim); Hoop(-.27f,.64f,.17f,.32f,ground,12,0,.75f);
                    Hoop(.27f,.64f,.17f,.32f,ground,12,0,-.75f);break;
                case 12: // Canvas awning
                    for(int j=-1;j<=1;j+=2)Pole(j*.35f,.14f,.68f,.05f,.045f,ground);
                    Pole(0,.79f,.40f,.49f,.04f,trim,4);break;
                case 13: // Rail switch and semaphore
                    for(int j=-1;j<=1;j+=2)Box(j*.25f,.19f,0,.07f,.12f,.78f,trim);
                    Box(.2f,.72f,0,.09f,1.14f,.13f,ground);Rod(Pnt(.17f,1.14f),Pnt(-.36f,.94f),.079f,trim);break;
                case 14: // Grafted orchard bough
                    Pole(0,.15f,.64f,.12f,.067f,ground);
                    for(int j=-1;j<=1;j+=2){Rod(Pnt(0,.56f),Pnt(j*.35f,1.03f),.062f,ground);
                        Pole(j*.33f,.87f,.20f,.10f,.067f,trim,8);}break;
                case 15: // Mill tower with four broad sails
                    Pole(0,.14f,.87f,.27f,.15f,ground);
                    for(int i=0;i<4;i++){float a=.51f+i*Mathf.PI*.5f;var tip=Pnt(.54f*Mathf.Cos(a),.87f+.54f*Mathf.Sin(a),-.13f);
                        Taper(mesh,Pnt(0,.87f,-.13f),tip,.036f,.093f,trim,4);}break;
                case 16: // Opera shell, fan ribs
                    for(int i=0;i<7;i++){float a=(25+22*i)*Mathf.Deg2Rad;
                        Taper(mesh,Pnt(0,.31f),Pnt(.51f*Mathf.Cos(a),.4f+.68f*Mathf.Sin(a)),.049f,.079f,trim,6);}break;
                case 18: // Weaver's loom and shuttle
                    for(int j=-1;j<=1;j+=2)Box(j*.39f,.65f,0,.12f,1.04f,.21f,ground);
                    Box(0,1.16f,0,.93f,.15f,.21f,ground);
                    for(int j=-2;j<=2;j++)Rod(Pnt(j*.11f,.29f),Pnt(j*.11f,1.09f),.015f,trim);
                    Rod(Pnt(-.36f,.44f,-.13f),Pnt(.36f,.72f,-.13f),.060f,trim);break;
                case 19: // Armillary sphere
                    Pole(0,.1f,.39f,.23f,.10f,ground);Hoop(0,.83f,.42f,.42f,trim,20);
                    Hoop(0,.83f,.21f,.42f,ground,20,0,1.6f);Hoop(0,.83f,.42f,.11f,trim,20,0,-.45f);break;
            }
        }

        static void Taper(MB mesh,Vector3 a,Vector3 b,float bottom,float top,Color color,int sides)
        {
            var axis=(b-a).normalized;
            var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized;
            var y=Vector3.Cross(axis,x);
            color.a=0;
            for(int i=0;i<sides;i++){
                float t=2*Mathf.PI*i/sides,u=2*Mathf.PI*(i+1)/sides;
                var p=x*Mathf.Cos(t)+y*Mathf.Sin(t);var q=x*Mathf.Cos(u)+y*Mathf.Sin(u);
                Quad(mesh,a+p*bottom,a+q*bottom,b+q*top,b+p*top,(p+q).normalized,color);
                if(top>0)Quad(mesh,b,b+p*top,b+q*top,b,axis,color);
            }
        }
    }
}
