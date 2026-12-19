using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    // Playable faces sit at board coordinates so their edges follow the moves and landings.
    internal static class DungeonInterior
    {
        static readonly string[] Rooms = { "", "vault", "trial", "belfry", "quarry", "frost", "glass", "garden", "ferry" };

        internal static Material Paint(int dungeon, bool puzzle)
        {
            var material = new Material(Resources.Load<Shader>("Watermill/DungeonSurface"));
            material.name = Rooms[dungeon] + (puzzle ? " rune sockets" : " paving");
            string painting = dungeon==WorkshopDungeon.Glasshouse && puzzle ? "frost-bench" : Rooms[dungeon];
            material.mainTexture = GameContent.Load<Texture2D>("Watermill/Dungeons/" + painting);
            material.SetFloat("_Mode", dungeon);
            material.SetFloat("_Puzzle", puzzle ? 1 : 0);
            return material;
        }

        internal static void FramePainting(Material paint,SevenBellsGame game,RectTransform part)
        {
            if(part==game.hud.PuzzleTray && game.Battle?.Dungeon==WorkshopDungeon.Glasshouse)
            {
                paint.SetVector("_Picture",new Vector4(0,0,1,1));
                return;
            }
            // Crop one painting to the combined play area. Both views share the
            // same scale, including behind the status rail, on every aspect ratio.
            var upper=game.court.viewport.rectTransform;
            var lower=game.hud.PuzzleTray;
            var reference=game.hud.safeContent;
            Vector2 Corner(RectTransform rect,Vector2 local) =>
                reference.InverseTransformPoint(rect.TransformPoint(local));
            Vector2 top=Corner(upper,upper.rect.max),bottom=Corner(lower,lower.rect.min);
            var size=top-bottom;
            if(size.x<=0 || size.y<=0)return;
            var texture=paint.mainTexture;
            // A headless device has no material texture binding. Keep the default crop until one is available.
            if(!texture || texture.width<=0 || texture.height<=0)return;
            var imageSize=new Vector2(texture.width,texture.height);
            imageSize*=Mathf.Max(size.x/imageSize.x,size.y/imageSize.y);
            Vector2 origin=bottom-Vector2.Scale(imageSize-size,new Vector2(.5f,.22f));
            var lo=Corner(part,part.rect.min);var hi=Corner(part,part.rect.max);
            paint.SetVector("_Picture",new Vector4((lo.x-origin.x)/imageSize.x,(lo.y-origin.y)/imageSize.y,
                (hi.x-lo.x)/imageSize.x,(hi.y-lo.y)/imageSize.y));
        }

        internal static Mesh Floor(int dungeon, int columns, int rows, bool puzzle)
        {
            var positions = new List<Vector3>();
            var coordinates = new List<Vector2>();
            var surface = new List<Vector2>();
            var triangles = new List<int>();
            bool bench=puzzle && dungeon==WorkshopDungeon.Glasshouse;
            float cut=dungeon switch {1=>.83f,2=>.63f,3=>.91f,4=>.89f,5=>bench ? .88f : .76f,6=>.81f,7=>.87f,_=>.97f};
            Vector2[] outline={new(-cut,-1),new(cut,-1),new(1,-cut),new(1,cut),
                new(cut,1),new(-cut,1),new(-1,cut),new(-1,-cut)};
            float faceZ = puzzle ? .18f : 0;
            int Vertex(Vector2 grid, float z, float part, float shade)
            {
                int i = positions.Count;
                positions.Add(new Vector3(grid.x - columns*.5f, grid.y - rows*.5f, z));
                coordinates.Add(grid);
                surface.Add(new Vector2(part,shade));
                return i;
            }
            void Quad(int a,int b,int c,int d)
            {
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(a);triangles.Add(c);triangles.Add(d);
            }
            // The plaster, sand or planks surrounding the paving extend right
            // past both camera edges on short tablets and tall phones.
            Quad(Vertex(new(-36,-36),faceZ+.075f,0,1), Vertex(new(columns+36,-36),faceZ+.075f,0,1),
                Vertex(new(columns+36,rows+36),faceZ+.075f,0,1), Vertex(new(-36,rows+36),faceZ+.075f,0,1));
            for (int y=0;y<rows;y++)
            for (int x=0;x<columns;x++)
            {
                var center = new Vector2(x+.5f,y+.5f);
                int cap = Vertex(center,faceZ,2,1);
                float radius=puzzle && !bench ? .448f : .472f;
                // A slightly irregular cut rim catches light from the same side
                // as the room illustration. The footprint stays inside one cell.
                for(int edge=0;edge<8;edge++)
                {
                    Vector2 a=outline[edge], b=outline[(edge+1)%8];
                    float light=Vector2.Dot((a+b).normalized,new Vector2(-.64f,.77f));
                    int i=Vertex(center+a*radius,faceZ,2,1);
                    int j=Vertex(center+b*radius,faceZ,2,1);
                    triangles.Add(cap);triangles.Add(i);triangles.Add(j);
                    float lip=1+.29f*light;
                    Quad(Vertex(center+a*radius,faceZ,1,lip),Vertex(center+b*radius,faceZ,1,lip),
                        Vertex(center+b*.493f,faceZ+.041f,1,lip*.86f),Vertex(center+a*.493f,faceZ+.041f,1,lip*.86f));
                }
            }
            var mesh = new Mesh {name=puzzle ? "Inlaid rune sockets" : "Dungeon paving"};
            mesh.SetVertices(positions);mesh.SetUVs(0,coordinates);mesh.SetUVs(1,surface);
            mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            return mesh;
        }

        internal static Mesh QuarryChip()
        {
            var mesh=new Mesh{name="Limestone splinter"};
            Vector3 a=new(-.6f,-.2f,0),b=new(-.26f,.42f,0),c=new(.55f,.26f,0),d=new(.27f,-.41f,0),tip=new(.09f,.03f,-.33f);
            mesh.vertices=new[]{a,b,tip,b,c,tip,c,d,tip,d,a,tip};
            Color32 shade=new(129,102,77,255),light=new(236,208,160,255),sand=new(192,159,120,255);
            mesh.colors32=new[]{sand,sand,sand,light,light,light,sand,sand,sand,shade,shade,shade};
            mesh.triangles=new[]{0,1,2,3,4,5,6,7,8,9,10,11};
            mesh.RecalculateBounds();return mesh;
        }
    }
}
