using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CombatHudGraphic : MaskableGraphic
    {
        public enum Symbol { Location, Turn, Pause, Heart, Augments }
        public Symbol symbol;
        static readonly Color32 Ink=GuildTheme.Slate, Edge=GuildTheme.Rule, Brass=GuildTheme.Muted, White=GuildTheme.White;

        void Polygon(VertexHelper mesh,Color32 tint,params Vector2[] points)
        {
            var r=GetPixelAdjustedRect();
            int start=mesh.currentVertCount;
            foreach(var point in points)
                mesh.AddVert(new Vector2(r.xMin+r.width*point.x,r.yMax-r.height*point.y),tint,Vector2.zero);
            for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(start,start+i,start+i+1);
        }
        static Vector2 P(float x,float y)=>new Vector2(x,y);
        void Box(VertexHelper mesh,Color32 c,float l,float t,float r,float b) =>
            Polygon(mesh,c,P(l,t),P(r,t),P(r,b),P(l,b));
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            switch(symbol){
                case Symbol.Location:
                    Box(mesh,Ink,0,0,1,1);
                    Box(mesh,Edge,0,.983f,1,1);
                    break;
                case Symbol.Turn:
                    Box(mesh,Ink,0,0,1,1);
                    Box(mesh,Edge,0,.25f,.012f,.75f);
                    break;
                case Symbol.Pause:
                    Box(mesh,White,.30f,.23f,.44f,.77f);Box(mesh,White,.56f,.23f,.70f,.77f);
                    break;
                case Symbol.Augments:
                    Polygon(mesh,Edge,P(.02f,.26f),P(.64f,.10f),P(.83f,.80f),P(.20f,.96f));
                    Polygon(mesh,Brass,P(.31f,.13f),P(.88f,.13f),P(.97f,.23f),P(.97f,.86f),P(.31f,.86f));
                    Polygon(mesh,Ink,P(.38f,.21f),P(.85f,.21f),P(.90f,.26f),P(.90f,.79f),P(.38f,.79f));
                    Polygon(mesh,Brass,P(.64f,.32f),P(.78f,.50f),P(.64f,.68f),P(.50f,.50f));
                    break;
                case Symbol.Heart:
                    var red=new Color32(245,102,113,255);
                    Polygon(mesh,red,P(.5f,.85f),P(.07f,.44f),P(.08f,.28f),P(.20f,.17f),P(.34f,.16f),P(.5f,.30f));
                    Polygon(mesh,red,P(.5f,.85f),P(.5f,.30f),P(.66f,.16f),P(.80f,.17f),P(.92f,.28f),P(.93f,.44f));
                    break;
            }
        }
    }
}
