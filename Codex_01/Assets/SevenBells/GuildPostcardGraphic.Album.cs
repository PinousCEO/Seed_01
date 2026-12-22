using UnityEngine;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        internal void SetTrayColor(Color32 grade,bool active)
        {
            Color32 next=active?new Color32(255,201,93,255):grade;
            if(ink.Equals(next))return;
            ink=next;
            SetVerticesDirty();
        }

        void TrayCell()
        {
            Color edge=Color.Lerp(WalnutInk,ink,.38f);
            Color high=Color.Lerp(new Color32(255,253,247,255),ink,.07f);
            Color low=Color.Lerp(new Color32(245,235,218,255),ink,.21f);
            RoundedPanel(bounds,10,edge,edge,edge);
            RoundedPanel(Inset(2),9,low,Color.white,high);
            RoundedPanel(Inset(5),7,low,high,high);
        }

        // The shaded edge sits behind the text. The opposite side stays clear for the portrait.
        void RoomShade()
        {
            Color At(float t) => new Color32(ink.r,ink.g,ink.b,
                (byte)(ink.a*(1-Mathf.SmoothStep(0,1,(t-.265f)/.34f))));
            for(int i=0;i<16;i++){
                float start=i/16f, end=(i+1)/16f;
                float x=bounds.xMin+start*bounds.width, y=bounds.xMin+end*bounds.width;
                Quad(new(x,bounds.yMax),new(y,bounds.yMax),new(y,bounds.yMin),new(x,bounds.yMin),At(start),At(end));
            }
        }

        // A slanted falloff in vertex colours follows the brass lamp without a per-item texture.
        void LampGlow()
        {
            const int sides=24, rings=10;
            int first=mesh.currentVertCount;
            mesh.AddVert(bounds.center,ink,Vector2.zero);
            for(int i=1;i<=rings;i++){
                float r=(float)i/rings;
                Color32 c=ink;
                c.a=(byte)(ink.a*Mathf.Exp(-4.1f*r*r)*Mathf.Clamp01((1-r*r)*4));
                int ring=mesh.currentVertCount;
                for(int j=0;j<sides;j++){
                    float a=2*Mathf.PI*j/sides;
                    float y=r*Mathf.Sin(a), x=r*Mathf.Cos(a)-.25f*y;
                    mesh.AddVert(bounds.center+new Vector2(x*bounds.width,y*bounds.height)*.5f,c,Vector2.zero);
                }
                for(int j=0;j<sides;j++){
                    int a=ring+j, b=ring+(j+1)%sides;
                    if(i==1)mesh.AddTriangle(first,b,a);
                    else{
                        mesh.AddTriangle(a-sides,b,a);
                        mesh.AddTriangle(a-sides,b-sides,b);
                    }
                }
            }
        }

        void PriceWell()
        {
            // A dark upper lip and a thin catchlight below recess the cost into the brass button.
            var lip=new Color32(88,40,18,255);
            RoundedPanel(bounds,19,new Color32(255,239,155,255),lip,lip);
            RoundedPanel(Inset(2),17,new Color32(124,65,30,255),new Color32(80,39,22,255),new Color32(88,43,24,255));
        }
    }
}
