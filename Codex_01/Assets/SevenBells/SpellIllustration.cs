using UnityEngine;

namespace SevenBells
{
    // Emblems are indexed by the spell actually cast. Weapon and accessory art is separate.
    internal static class SpellIllustration
    {
        const int Columns=8, Cell=256;
        static readonly Sprite[] cache=new Sprite[RaidCodex.SpellNames.Length];
        static Texture2D atlas;
        static bool missing;

        static byte[] ReadAtlas()
        {
            var packed=EntryContent.Get<TextAsset>("SpellEmblems");
            if(packed)return packed.bytes;
#if (UNITY_STANDALONE || UNITY_STANDALONE_WIN) && !UNITY_EDITOR
            // Standalone builds made before this resource was added ship it beside SpellStickers.
            var path=System.IO.Path.Combine(Application.streamingAssetsPath,"Stickers","SpellEmblems.png");
            try{if(System.IO.File.Exists(path))return System.IO.File.ReadAllBytes(path);}
            catch(System.IO.IOException e){Debug.LogWarning(e.Message);}
            catch(System.UnauthorizedAccessException e){Debug.LogWarning(e.Message);}
#endif
            return null;
        }

        static Texture2D LoadAtlas()
        {
            var bytes=ReadAtlas();
            if(bytes==null)return null;
            var image=new Texture2D(2,2,TextureFormat.RGBA32,true,false){
                name="SpellEmblems",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            int rows=(cache.Length+Columns-1)/Columns;
            if(image.LoadImage(bytes,true) && image.width==Columns*Cell && image.height==rows*Cell)return image;
            Object.Destroy(image);
            return null;
        }

        internal static Sprite Get(int id)
        {
            if((uint)id>=cache.Length)return null;
            if(cache[id])return cache[id];
            if(!atlas && !missing){
                atlas=LoadAtlas();
                missing=!atlas;
                if(missing)Debug.LogWarning("SpellEmblems unavailable. Using legacy spell icons.");
            }
            if(!atlas)return cache[id]=Fallback(id);
            // The PNG starts in the top left. Unity sprite coordinates start in the bottom left.
            var rect=new Rect(id%Columns*Cell,atlas.height-(1+id/Columns)*Cell,Cell,Cell);
            var sprite=Sprite.Create(atlas,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            sprite.name=RaidCodex.SpellNames[id];
            return cache[id]=sprite;
        }

        // Preserve readable icons for older standalone packages without the PNG.
        static readonly int[] shadows={0x8B2331,0x165789,0x52238C,0x12624C,0xAC5327};
        static readonly int[] hues={0xFF531E,0x17C9F7,0x9F60F9,0x65CE49,0xFFBC20};
        static readonly int[] edges={0xFFCC38,0x9AFFFF,0xE4BDFF,0xDCFB55,0xFFF697};
        const int ink=0x102334,white=0xFFFADE;
        static Sprite Fallback(int id)
        {
            var sheet=new Print(id/10);
            sheet.Draw(id%10);
            var image=new Texture2D(Print.Width,Print.Width,TextureFormat.RGBA32,true){
                name=RaidCodex.SpellNames[id],wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            image.SetPixels32(sheet.pixels);image.Apply(true,true);
            var sprite=Sprite.Create(image,new Rect(0,0,image.width,image.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            sprite.name=image.name;
            return sprite;
        }

        sealed class Print
        {
            public const int Width=256;
            public readonly Color32[] pixels=new Color32[Width*Width];
            readonly int school,shade,face,rim;
            readonly float[] cross=new float[64];
            public Print(int s){school=s;shade=shadows[s];face=hues[s];rim=edges[s];}
            static Color32 Tint(int c)=>new((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            void Span(int start,int stop,int row,int color,bool dots=false)
            {
                if(row<0 || row>=Width)return;
                var c=Tint(color);
                int end=Mathf.Min(Width,stop);
                for(int x=Mathf.Max(0,start);x<end;x++)
                    if(!dots || (x+(row/6%2)*3)%6<2 && row%6<2)pixels[(Width-1-row)*Width+x]=c;
            }
            void Disc(float x,float y,float r,int color,bool dots=false)
            {
                for(int j=(int)((y-r)*2);j<=(y+r)*2;j++){
                    float v=j+.5f-2*y,dx=Mathf.Sqrt(Mathf.Max(0,4*r*r-v*v));
                    Span(Mathf.RoundToInt(2*x-dx),Mathf.RoundToInt(2*x+dx),j,color,dots);
                }
            }
            void Poly(int color,params float[] xy)
            {
                float lo=128,hi=0;
                for(int i=1;i<xy.Length;i+=2){lo=Mathf.Min(lo,xy[i]);hi=Mathf.Max(hi,xy[i]);}
                for(int row=(int)(lo*2);row<hi*2;row++){
                    float y=(row+.5f)*.5f;
                    int n=0;
                    for(int i=0,j=xy.Length-2;i<xy.Length;j=i,i+=2){
                        float a=xy[i+1],b=xy[j+1];
                        if((a>y)==(b>y))continue;
                        float x=xy[i]+(y-a)*(xy[j]-xy[i])/(b-a);
                        int k=n++;
                        while(k>0 && cross[k-1]>x){cross[k]=cross[k-1];k--;}
                        cross[k]=x;
                    }
                    for(int i=1;i<n;i+=2)Span(Mathf.RoundToInt(2*cross[i-1]),Mathf.RoundToInt(2*cross[i]),row,color);
                }
            }
            void Spark(float x,float y,float r,int color)
            {
                Poly(color,x,y-r,x+r*.23f,y-r*.22f,x+r*.77f,y,x+r*.2f,y+r*.2f,x,y+r,x-r*.22f,y+r*.2f,x-r*.77f,y,x-r*.22f,y-r*.2f);
            }
            void Orb(float x,float y,float r)
            {
                Disc(x,y,r+2,ink);Disc(x,y,r,shade);
                Disc(x+1,y-1,r*.93f,face);
                Disc(x,y,r*.89f,shade,true);
                Disc(x+r*.18f,y-r*.18f,r*.69f,rim);
                Disc(x+r*.28f,y-r*.18f,r*.49f,white);
                Disc(x-r*.49f,y-r*.45f,r*.14f,white);
                Disc(x-r*.63f,y-r*.18f,r*.06f,white);
            }
            void Flight(float x,float y,float r)
            {
                Poly(ink,x-r,y-r*.53f,x-r*2,y-r*.22f,x-r*1.52f,y-r*.05f,x-r*2.74f,y+r*.94f,
                    x-r*1.6f,y+r*.71f,x-r*2.7f,y+r*2.56f,x-r*.37f,y+r*1.42f,x-r*.6f,y+r*1.84f,x+r*.68f,y+r*.86f,x,y);
                Poly(face,x,y-r*.72f,x-r*1.62f,y-r*.18f,x-r*.95f,y-r*.14f,x-r*2.26f,y+r*.72f,
                    x-r*.96f,y+r*.37f,x-r*2.08f,y+r*2.02f,x+r*.53f,y+r*.78f);
                Poly(rim,x-r*.55f,y,x-r*1.51f,y+r*.44f,x-r*.53f,y+r*.16f,x-r*1.27f,y+r*1.21f,x+r*.34f,y+r*.69f,x,y);
                Orb(x,y,r);
            }
            void Shard(float x,float y,float d,float w)
            {
                Poly(ink,x,y-d-4,x+w+3,y+d*.22f,x,y+d+3,x-w-3,y+d*.22f);
                Poly(face,x,y-d,x+w,y+d*.22f,x,y+d,x-w,y+d*.22f);
                Poly(rim,x,y-d,x+w,y+d*.22f,x,y+d*.39f);
                Poly(white,x,y-d,x,y+d*.4f,x-w*.64f,y+d*.08f);
            }
            void Bolt()
            {
                Poly(ink,69,10,117,9,80,48,107,43,21,121,49,70,17,76);
                Poly(face,71,14,108,13,72,53,95,49,35,104,57,64,26,70);
                Poly(rim,81,17,98,16,58,59,82,56,46,92,63,60,40,65);
                Poly(white,84,19,95,17,57,59,49,61);
            }
            public void Draw(int form)
            {
                switch(form){
                    case 0:
                        if(school==2)Bolt();
                        else if(school==0){
                            Poly(ink,8,110,24,79,11,82,29,47,51,36,38,38,62,18,85,14,109,34,114,65,97,89,76,94,84,84,49,108,57,92);
                            Poly(shade,24,97,40,71,17,78,33,49,71,28,98,46,96,81,65,93,73,79);
                            Flight(81,46,32);Spark(103,20,13,white);
                            Poly(face,10,96,34,78,23,92);Poly(rim,43,26,62,12,56,23);
                        }else if(school==1){Shard(53,71,40,17);Shard(84,48,38,17);}
                        else if(school==3){
                            Poly(ink,6,122,49,57,60,28,101,17,122,6,111,44,88,70,64,76);
                            Poly(face,16,112,57,51,81,27,115,14,98,50,75,65,61,69);
                            Poly(rim,55,56,79,30,110,18,77,52);
                            Poly(white,36,92,103,28,73,65);Disc(94,87,7,ink);Disc(94,87,5,face);
                        }else{Flight(82,47,25);Spark(82,47,42,white);}
                        break;
                    case 1: Flight(57,33,19);Flight(93,66,20);break;
                    case 2:
                        Poly(ink,9,7,54,22,52,9,97,41,115,89,68,107,27,79,41,81);
                        Poly(face,16,14,65,40,58,21,95,45,101,90,49,84);
                        Poly(rim,27,26,86,55,68,79);Orb(79,77,34);break;
                    case 3: Shard(64,59,49,20);Shard(35,75,26,8);Shard(93,75,26,8);break;
                    case 4: case 9:
                        for(int i=0;i<10;i++){
                            float a=i*Mathf.PI/5+.2f;
                            float u=Mathf.Cos(a),v=Mathf.Sin(a),r=i%2==0?60:48;
                            Poly(ink,64-v*24,64+u*24,64+u*r,64+v*r,64+v*24,64-u*24);
                            Poly(i%2==0?face:rim,64-v*15,64+u*15,64+u*(r-8),64+v*(r-8),64+v*15,64-u*15);
                        }
                        Orb(64,64,form==9?34:21);
                        if(form==9)Spark(64,64,49,white);break;
                    case 5:
                        Poly(ink,13,80,66,11,105,69,97,86,63,45,27,101);
                        Poly(rim,15,90,64,24,103,72,99,79,64,38);
                        Orb(24,88,16);Orb(63,29,20);Orb(101,82,16);break;
                    case 6: Bolt();Orb(55,94,20);Spark(27,103,19,rim);break;
                    case 7:
                        Poly(ink,64,6,116,27,110,78,97,99,64,122,31,99,18,78,12,27);
                        Poly(face,64,11,111,30,106,77,94,95,64,116,34,95,22,77,17,30);
                        Poly(shade,64,22,100,35,93,78,64,105,35,78,28,35);
                        Poly(rim,64,11,64,116,34,95,22,77,17,30);
                        Spark(64,59,37,ink);Spark(64,59,29,white);break;
                    case 8:
                        for(int i=0;i<3;i++){
                            int y=39+i*27;
                            Poly(ink,4,y+13,76,y-16,120,y-5,91,y+7,103,y+13,31,y+14,55,y+5);
                            Poly(face,22,y+6,76,y-13,109,y-5,82,y+7,52,y+12,72,y);
                            Poly(white,34,y+3,76,y-10,97,y-6);
                        }
                        break;
                }
                Spark(23,31,12,ink);Spark(23,31,9,rim);
                Spark(102,97,13,ink);Spark(102,97,10,rim);
                Spark(114,83,6,white);
            }
        }
    }
}
