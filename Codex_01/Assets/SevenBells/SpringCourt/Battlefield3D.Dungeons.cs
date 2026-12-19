using UnityEngine;

namespace SevenBells
{
    // Each dungeon stands its own props beside the court, in place of the region's workshop and
    // landmark: a treasury for the Silver Vault, a rack of bells for the Silent Belfry.
    // The court is seen from above, so everything leans back towards the top of the screen to show its side.
    public sealed partial class Battlefield3D
    {
        public const int NoProps = 0, VaultProps = 1, BelfryProps = 2;

        // A recessed bullion-vault door forms the centre of the walkable floor.
        void VaultChamber(MB m, float level)
        {
            Color iron=H(0x11251f), jade=H(0x344c39), brass=H(0xac7730), bullion=H(0xefb448);
            float centerZ=(minZ+maxZ)*.5f;
            void Block(float x,float y,float z,float w,float h,float depth,Color c) =>
                Bevel(m,new Vector3(x,level+y,z),new Vector3(w,h,depth),c,c,0,.045f);
            // The vault's painted timber alcoves sit outside the playable stone apron.
            var surround=new MB();
            Bevel(surround,new Vector3(midX,level-.33f,centerZ),new Vector3(maxX-minX+24,.42f,maxZ-minZ+24),iron,iron,0,.045f);
            for(int i=0;i<surround.uv.Count;i++)surround.uv[i]=new Vector2(-1,0);
            if(!regionalGround)regionalGround=new Material(Resources.Load<Shader>("Watermill/RegionalGround"));
            regionalGround.mainTexture=GameContent.Load<Texture2D>("Watermill/Regions/vault-workbench");
            regionalGround.SetVector("_CourtRect",new Vector4(minX-.88f*cw,minZ-.55f*ch,
                1/(maxX-minX+1.76f*cw),1/(maxZ-minZ+1.48f*ch)));
            Emit("VaultTimberGallery",surround,regionalGround,true);
            for(int row=0;row<BellBattle.Rows;row++)
            for(int col=0;col<BellBattle.Columns;col++)
            {
                float x=minX+(col+.5f)*cw,z=minZ+(row+.5f)*ch;
                Block(x,-.095f,z,cw*.975f,.11f,ch*.974f,(row+col)%2==0?jade:H(0x43583d));
                foreach(float sign in new[]{-1f,1f})
                    Disk(m,new Vector3(x+cw*.40f*sign,level-.038f,z+ch*.40f*sign),.023f,brass,false);
            }
            var center=new Vector3(midX,level-.032f,centerZ);
            // The recessed panel, hinge pins and sliding dogs make a flush floor safe.
            Taper(m,center-Vector3.up*.014f,center+Vector3.up*.003f,cw*1.66f,cw*1.62f,H(0x283f3b),64);
            center.y+=.011f;
            for(int side=-1;side<=1;side+=2)
            {
                float hingeZ=centerZ+side*.58f*ch;
                Block(midX-1.52f*cw,-.005f,hingeZ,.48f,.078f,.32f,iron);
                var axis=new Vector3(midX-1.55f*cw,level+.048f,hingeZ);
                Taper(m,axis-Vector3.forward*.20f,axis+Vector3.forward*.20f,.078f,.078f,brass,12);
                Block(midX+1.46f*cw,-.005f,hingeZ,.45f,.07f,.19f,brass);
            }
            void Ring(float radius,float width,Color c)
            {
                for(int n=0;n<64;n++)
                {
                    float a=n*Mathf.PI/32,b=(n+1)*Mathf.PI/32;
                    Vector3 u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),v=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                    Quad(m,center+u*(radius-width),center+v*(radius-width),center+v*radius,center+u*radius,Vector3.up,c);
                }
            }
            Ring(cw*1.67f,.075f,brass);Ring(cw*1.54f,.03f,bullion);Ring(cw*.43f,.085f,brass);
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4;
                var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var at=center+dir*(cw*1.60f);
                Disk(m,at+Vector3.up*.002f,.046f,bullion,false);
                Taper(m,center+dir*(cw*.45f),center+dir*(cw*.83f),.045f,.065f,brass,8);
            }
            Block(midX,-.025f,centerZ,cw*.38f,.032f,cw*.38f,iron);
            foreach(float side in new[]{-1f,1f})
            {
                float edge=side<0?minX:maxX;
                Block(edge+side*.065f,-.005f,centerZ,.095f,.09f,maxZ-minZ+.28f,brass);
            }
            foreach(float z in new[]{minZ-.17f,maxZ+.17f})
                Block(midX,.005f,z,maxX-minX+.28f,.12f,.145f,brass);
        }

        void DungeonProps(MB mesh, int kind)
        {
            Vector3 Foot(float x, float along)
            {
                var p = new Vector2(x, Mathf.Lerp(minZ, maxZ, along));
                return new Vector3(p.x, Height(p), p.y);
            }
            Vector3 Back(float x)
            {
                var p = new Vector2(midX + x, maxZ + 1.35f);
                return new Vector3(p.x, Height(p), p.y);
            }
            if (kind == VaultProps)
            {
                Treasury(mesh, Foot(maxX + .66f, .62f), .78f);
                Treasury(mesh, Foot(minX - .66f, .26f), .66f);
                CoinStack(mesh, Foot(maxX + .5f, .2f), 5, .17f);
                CoinStack(mesh, Foot(maxX + .82f, .3f), 3, .15f);
                CoinStack(mesh, Foot(minX - .55f, .78f), 4, .16f);
                Treasury(mesh, Back(-2.3f), 1.05f);
                Treasury(mesh, Back(2.5f), .9f);
                CoinStack(mesh, Back(.4f), 6, .2f);
                CoinStack(mesh, Back(-.5f), 4, .18f);
            }
            else if (kind == BelfryProps)
            {
                BellRack(mesh, Foot(maxX + .72f, .6f), .7f, 2);
                BellRack(mesh, Foot(minX - .72f, .3f), .62f, 2);
                BellRack(mesh, Back(-2.2f), 1.0f, 3);
                BellRack(mesh, Back(2.3f), .9f, 3);
            }
        }

        // An open chest heaped with coins.
        void Treasury(MB mesh, Vector3 foot, float s)
        {
            Color wood = H(0x7a4a24), band = H(0xf2b63a), dark = H(0x4a2a12), gold = H(0xffd24a), deep = H(0xd9951c);
            var body = foot + new Vector3(0, .28f * s, 0);
            Bevel(mesh, body, new Vector3(1.25f, .56f, .82f) * s, wood, dark, .1f, .06f);
            // brass bands and lock
            foreach (float x in new[] { -.42f, .42f })
                Bevel(mesh, body + new Vector3(x * s, .01f, 0), new Vector3(.12f, .6f, .86f) * s, band, deep, .1f, .03f);
            Bevel(mesh, body + new Vector3(0, .02f, -.42f * s), new Vector3(.2f, .26f, .08f) * s, band, deep, .1f, .03f);
            // the lid stands open behind, leaning back
            var hinge = foot + new Vector3(0, .56f * s, .41f * s);
            var up = new Vector3(0, .5f, .86f).normalized;
            Taper(mesh, hinge - Vector3.right * (.62f * s), hinge + Vector3.right * (.62f * s), .1f * s, .1f * s, dark, 6);
            for (int i = 0; i < 5; i++)
            {
                var a = hinge + up * (i * .15f * s);
                Bevel(mesh, a + up * (.07f * s), new Vector3(1.25f - .05f * i, .1f, .16f) * s, i % 2 == 0 ? wood : band, dark, .1f, .03f);
            }
            // the heap
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, r = .12f + .045f * (i % 4);
                var at = foot + new Vector3(Mathf.Cos(a) * r * 2.6f * s, (.56f + .05f * (i % 3)) * s, Mathf.Sin(a) * r * 1.7f * s);
                Cyl(mesh, at, .13f * s, .05f * s, i % 3 == 0 ? deep : gold, 1);
            }
            Cyl(mesh, foot + new Vector3(0, .62f * s, 0), .2f * s, .1f * s, gold, 1);
        }

        void CoinStack(MB mesh, Vector3 foot, int coins, float radius)
        {
            Color gold = H(0xffd24a), deep = H(0xd9951c);
            for (int i = 0; i < coins; i++)
                Cyl(mesh, foot + new Vector3((i % 2 == 0 ? .015f : -.02f), i * radius * .3f, (i % 3 - 1) * .012f), radius, radius * .26f, i % 2 == 0 ? gold : deep, 1);
        }

        // Bells hanging from a timber beam between two posts. Each bell leans its mouth towards the viewer.
        void BellRack(MB mesh, Vector3 foot, float s, int bells)
        {
            Color timber = H(0x3f3550), iron = H(0x23233a), bronze = H(0x6d7fa8), rim = H(0xcfdaf0), clapper = H(0xe9c46a);
            float span = (.62f * bells + .3f) * s, top = 1.5f * s;
            var back = new Vector3(0, 0, .5f * s);
            foreach (float side in new[] { -1f, 1f })
            {
                var post = foot + Vector3.right * (side * span * .5f) + back;
                Taper(mesh, post, post + Vector3.up * top, .12f * s, .09f * s, timber, 6);
                Bevel(mesh, post + Vector3.up * (.06f * s), new Vector3(.34f, .12f, .34f) * s, iron, timber, .1f, .03f);
            }
            var beamA = foot + Vector3.right * (-span * .5f - .12f * s) + back + Vector3.up * top;
            var beamB = foot + Vector3.right * (span * .5f + .12f * s) + back + Vector3.up * top;
            Taper(mesh, beamA, beamB, .11f * s, .11f * s, timber, 6);
            for (int i = 0; i < bells; i++)
            {
                float x = (i - (bells - 1) * .5f) * .62f * s, size = (i % 2 == 0 ? 1f : .82f) * s;
                var hang = foot + Vector3.right * x + back + Vector3.up * top;
                // crown at the beam, mouth swung forward and down
                var axis = new Vector3(0, -.62f, -.78f).normalized;
                var crown = hang + axis * (.1f * size);
                Taper(mesh, hang, crown, .035f * size, .035f * size, iron, 5);
                Taper(mesh, crown, crown + axis * (.16f * size), .07f * size, .2f * size, bronze, 10);
                Taper(mesh, crown + axis * (.16f * size), crown + axis * (.5f * size), .2f * size, .27f * size, bronze, 10);
                Taper(mesh, crown + axis * (.5f * size), crown + axis * (.64f * size), .27f * size, .37f * size, bronze, 10);
                Taper(mesh, crown + axis * (.64f * size), crown + axis * (.7f * size), .39f * size, .39f * size, rim, 10);
                Taper(mesh, crown + axis * (.5f * size), crown + axis * (.8f * size), .05f * size, .09f * size, clapper, 6);
            }
        }
    }
}
