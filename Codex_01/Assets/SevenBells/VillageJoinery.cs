using UnityEngine;
using UnityEngine.UI;
using static SevenBells.PlazaVillage;

namespace SevenBells
{
    // Follow the eaves in the original site paintings. Drawing the lower courses with
    // the same UVs and anchor as the completed site keeps windows and doors in place.
    internal sealed class VillageJoinery : RawImage
    {
        internal enum Piece { Paving, Rim, Lumber, Logs, Scaffold, Ridge, Walls, Shingles }
        Piece part;
        int site;
        bool raised;
        internal void RaiseRoof(bool up)
        {
            if(up==raised)return;
            raised=up;SetVerticesDirty();
        }
        internal static VillageJoinery Cut(Transform parent,Piece part,float x,float bottom,float width,int site=0)
        {
            var item=UiKit.Rect(part.ToString(),parent).gameObject.AddComponent<VillageJoinery>();
            item.part=part;item.site=site;item.raycastTarget=false;
            item.texture=part==Piece.Paving?River:(part==Piece.Walls || part==Piece.Shingles)?Atlas(false):Works;
            var uv=part switch {
                Piece.Paving=>new Rect(.335f,1-911f/1536,.33f,210f/1536),
                Piece.Rim=>MapTable,
                Piece.Lumber=>UV(237,309,139,76),
                Piece.Logs=>UV(46,299,120,81),
                Piece.Scaffold=>UV(542,241,157,134),
                _=>VillageSite.Portrait(site)
            };
            item.uvRect=uv;
            float height=width*uv.height/uv.width*item.texture.height/item.texture.width;
            Spot(item.rectTransform,x,bottom,width,height,.5f,0);
            return item;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            var uv=uvRect;
            // The centre inlay is laid on the stone curb before the furniture arrives.
            if(part==Piece.Paving){
                for(int i=0;i<=48;i++){
                    float a=i*(Mathf.PI/24);
                    var xy=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.5f;
                    if(i==0)vh.AddVert(r.center,color,uv.center);
                    vh.AddVert(r.center+xy*r.size,color,uv.center+xy*uv.size);
                    if(i>0)vh.AddTriangle(0,i+1,i);
                }
                return;
            }
            float left=uv.x*1254,top=(1-uv.yMax)*1254;
            float right=left+uv.width*1254,bottom=top+uv.height*1254;
            void Strip(float x,float y,float end)
            {
                float u=x/1254,v=1-y/1254,z=1-end/1254;
                float at=r.xMin+r.width*(u-uv.xMin)/uv.width;
                int n=vh.currentVertCount;
                vh.AddVert(new Vector2(at,r.yMin+r.height*(v-uv.yMin)/uv.height),color,new Vector2(u,v));
                vh.AddVert(new Vector2(at,r.yMin+r.height*(z-uv.yMin)/uv.height),color,new Vector2(u,z));
                if(n==0)return;
                vh.AddTriangle(n-2,n,n-1);vh.AddTriangle(n-1,n,n+1);
            }
            void Edge(float x,float y)=>Strip(x,y,bottom);
            switch(part){
                case Piece.Rim:
                    Edge(23,647);Edge(65,678);Edge(82,716);Edge(136,722);
                    Edge(181,732);Edge(215,746);Edge(254,749);Edge(278,743);
                    Edge(298,723);Edge(347,719);Edge(367,694);Edge(405,650);
                    break;
                case Piece.Logs:
                    Strip(46,311,346);Strip(68,299,359);Strip(125,325,380);
                    Strip(154,331,362);Strip(166,341,353);break;
                case Piece.Lumber:
                    Strip(237,356,370);Strip(246,353,374);Strip(247,340,375);Strip(280,329,385);
                    Strip(338,309,364);Strip(363,318,355);Strip(365,330,352);Strip(376,334,349);break;
                case Piece.Scaffold:
                    Strip(542,277,290);Strip(549,274,291);Strip(550,274,356);Strip(594,262,375);
                    Strip(668,242,337);Strip(684,247,331);Strip(685,248,265);Strip(699,251,260);break;
                case Piece.Ridge:
                    Timber(vh,uv,r);
                    break;
                // Only the first slope is tiled. The last slope and fittings are
                // installed by the completed plot when the deadline is reached.
                case Piece.Shingles:
                    switch(site){
                        case 0:
                            Strip(125,89,121);Strip(164,79,154);Strip(164,12,154);
                            Strip(224,12,216);Strip(243,41,220);Strip(402,41,161);break;
                        case 1:
                            Strip(479,47,158);Strip(541,42,183);Strip(541,10,183);
                            Strip(623,10,211);Strip(717,69,91);break;
                        case 2:
                            Strip(1043,104,113);Strip(1112,52,193);Strip(1191,52,156);break;
                        case 3:
                            Strip(57,513,593);Strip(152,472,621);Strip(152,426,621);Strip(210,426,622);break;
                        case 4:
                            Strip(430,506,570);Strip(543,466,608);
                            Strip(611,467,641);Strip(652,558,660);break;
                        case 5:
                            Strip(875,472,525);Strip(904,463,544);
                            Strip(978,461,607);Strip(1075,450,575);break;
                        case 6:
                            Strip(53,811,935);Strip(150,811,936);Strip(217,811,934);break;
                        case 7:
                            Strip(532,846,936);Strip(617,846,950);Strip(629,846,950);break;
                    }
                    break;
                case Piece.Walls:
                    switch(site){
                        case 0:
                            Edge(left,184);Edge(84,172);Edge(233,217);Edge(385,156);Edge(right,156);break;
                        case 1:
                            Edge(left,137);Edge(491,154);Edge(614,202);Edge(648,174);
                            Edge(751,146);Edge(right,168);break;
                        case 2:
                            Edge(left,54);Edge(989,54);Edge(989,157);Edge(1112,190);
                            Edge(1187,152);Edge(1187,54);Edge(right,54);break;
                        case 3:
                            Edge(left,580);Edge(79,588);Edge(138,612);Edge(211,620);
                            Edge(302,609);Edge(353,580);Edge(right,570);break;
                        case 4:
                            Edge(left,572);Edge(508,568);Edge(610,608);Edge(748,576);
                            Edge(768,570);Edge(right,573);break;
                        case 5:
                            Edge(left,527);Edge(914,552);Edge(983,593);Edge(1161,532);Edge(right,496);break;
                        case 6:
                            Edge(left,925);Edge(110,937);Edge(213,932);Edge(311,940);Edge(right,926);break;
                        case 7:
                            Edge(left,917);Edge(562,939);Edge(627,949);Edge(694,938);Edge(right,916);break;
                    }
                    break;
            }
        }

        // Build the open top with the same timber used on the little scaffold.
        // Endpoints are measured on the facade atlas. They share the cut lines above.
        void Timber(VertexHelper mesh,Rect uv,Rect r)
        {
            Vector2 Point(float x,float y)=>new Vector2(r.xMin+(x/1254f-uv.x)*r.width/uv.width,
                r.yMin+(1-y/1254f-uv.y)*r.height/uv.height);
            void Plank(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            {
                int n=mesh.currentVertCount;
                mesh.AddVert(a,tint,new Vector2(524/1254f,1-131/1254f));
                mesh.AddVert(b,tint,new Vector2(639/1254f,1-96/1254f));
                mesh.AddVert(c,tint,new Vector2(639/1254f,1-118/1254f));
                mesh.AddVert(d,tint,new Vector2(524/1254f,1-153/1254f));
                mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
            }
            void Beam(Vector2 a,Vector2 b,float thickness)
            {
                Vector2 v=(b-a).normalized;
                Vector2 side=new Vector2(-v.y,v.x)*(thickness*.5f*r.width/(uv.width*1254));
                Plank(a+side,b+side,b-side,a-side,color);
            }
            void Gable(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Vector2 high,Vector2 far,float width)
            {
                Plank(a,d,c,b,new Color32(140,103,83,255));
                Beam(a,d,width);Beam(d,c,width);
                if(raised){
                    Beam(d,far,width);Beam(far,c,width);Beam(high,far,width);
                    Beam((b+c)*.5f,(high+far)*.5f,width);
                    Beam(a,high,width);Beam(high,b,width);
                    Beam((a+b)*.5f,high,width*.74f);
                }
                Beam(a,b,width);Beam(b,c,width);
            }
            void Round(Vector2 center,float rx,float ry,float h)
            {
                var peak=center+Vector2.up*(h*r.height/(uv.height*1254));
                for(int i=0;i<10;i++){
                    Vector2 End(int j){
                        float a=j*Mathf.PI*.2f;
                        return center+new Vector2(rx*Mathf.Cos(a)*r.width/uv.width,ry*Mathf.Sin(a)*r.height/uv.height)/1254;
                    }
                    var a=End(i);var b=End(i+1);
                    Plank(a,b,center,center,new Color32(121,91,79,255));
                    Beam(a,b,18);
                }
                if(raised)for(int i=0;i<5;i++){
                    float a=i*Mathf.PI*.4f;
                    Beam(center+new Vector2(rx*Mathf.Cos(a)*r.width/uv.width,ry*Mathf.Sin(a)*r.height/uv.height)/1254,peak,14);
                }
            }
            switch(site){
                case 0:Gable(Point(77,169),Point(232,213),Point(382,155),Point(218,111),Point(145,118),Point(302,61),20);break;
                case 1:Gable(Point(752,148),Point(612,199),Point(492,152),Point(630,105),Point(701,99),Point(563,54),20);break;
                case 2:Gable(Point(1001,154),Point(1110,187),Point(1184,151),Point(1071,120),Point(1051,109),Point(1127,73),13);break;
                case 3:Round(Point(212,574),134,43,112);break;
                case 4:
                    Beam(Point(465,563),Point(642,630),22);
                    Beam(Point(642,630),Point(789,578),22);
                    if(raised){
                        Beam(Point(485,555),Point(642,612),18);
                        Beam(Point(535,544),Point(679,599),18);
                        Beam(Point(575,531),Point(722,586),18);
                    }
                    break;
                case 5:Gable(Point(865,528),Point(980,591),Point(1164,534),Point(1060,486),Point(904,490),Point(1095,439),19);break;
                case 6:Round(Point(114,924),44,11,88);Round(Point(307,925),44,11,88);break;
                case 7:Round(Point(629,923),79,23,91);break;
            }
        }
    }
}
