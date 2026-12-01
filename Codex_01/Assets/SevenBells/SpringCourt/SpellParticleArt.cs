using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    // Shared by the battlefield, including simultaneous casts. No material or mesh is cloned per burst.
    internal sealed class SpellParticleArt
    {
        internal enum Layer { Vapour, Glint, Fragment, Arc, Ribbon }
        internal readonly struct Pigments
        {
            public readonly Color32 shade, body, edge;
            public Pigments(Color32 shade,Color32 body,Color32 edge){this.shade=shade;this.body=body;this.edge=edge;}
        }
        internal static readonly Pigments[] Palette={
            new(new(124,39,47,255),new(239,90,47,255),new(255,189,99,255)),
            new(new(42,95,153,255),new(111,213,243,255),new(229,255,254,255)),
            new(new(65,45,111,255),new(143,104,211,255),new(227,212,255,255)),
            new(new(34,79,70,255),new(80,158,91,255),new(178,205,121,255)),
            new(new(138,86,40,255),new(235,165,53,255),new(255,225,148,255))
        };
        readonly Material[,] materials=new Material[5,5];
        internal readonly Mesh discharge;
        internal readonly Mesh[] fragments=new Mesh[5];
        internal static readonly List<ParticleSystemVertexStream> Streams=new(){
            ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,ParticleSystemVertexStream.AgePercent
        };
        internal static readonly AnimationCurve PuffSize=new(new Keyframe(0,.17f),new Keyframe(.22f,.95f),new Keyframe(.53f,1),new Keyframe(1,.38f));
        internal static readonly AnimationCurve ChipSize=new(new Keyframe(0,.56f),new Keyframe(.12f,1),new Keyframe(.64f,.97f),new Keyframe(1,.07f));
        internal static readonly AnimationCurve RibbonWidth=AnimationCurve.EaseInOut(0,.88f,1,0);
        internal static readonly Gradient Fade=FadeGradient();
        static Gradient FadeGradient()
        {
            var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.85f,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.90f,.55f),new GradientAlphaKey(0,1)});
            return grad;
        }
        public SpellParticleArt()
        {
            var shader=Resources.Load<Shader>("Expedition/SpellParticles");
            for(int i=0;i<5;i++){
                for(int j=0;j<5;j++){
                    if(j==(int)Layer.Arc && i!=2)continue;
                    var mat=new Material(shader){name=$"Spell {i} {(Layer)j}"};
                    mat.SetFloat("_School",i);mat.SetFloat("_Layer",j);
                    mat.SetColor("_Ink",Palette[i].shade);mat.SetColor("_Light",Palette[i].edge);
                    materials[i,j]=mat;
                }
            }
            discharge=BranchedArc();
            fragments[0]=Folded("Flame rind",new[]{new Vector3(-.13f,-.54f,0),new Vector3(.07f,-.14f,.07f),new Vector3(.03f,.14f,.10f),new Vector3(.19f,.55f,0)},new[]{0f,.23f,.14f,0f},.085f);
            fragments[1]=Folded("Cleaved ice",new[]{new Vector3(-.10f,-.57f,0),new Vector3(-.06f,-.26f,0),new Vector3(.03f,.22f,0),new Vector3(.17f,.60f,0)},new[]{0f,.21f,.17f,0f},.17f);
            fragments[2]=Folded("Ion splinter",new[]{new Vector3(.24f,-.58f,0),new Vector3(-.05f,-.10f,0),new Vector3(.07f,.04f,.03f),new Vector3(-.19f,.56f,0)},new[]{0f,.10f,.07f,0f},.045f);
            fragments[3]=Folded("Curled leaf",new[]{new Vector3(-.16f,-.51f,.07f),new Vector3(-.04f,-.22f,0),new Vector3(.05f,.14f,.14f),new Vector3(.22f,.49f,.22f)},new[]{0f,.21f,.265f,0f},.12f);
            fragments[4]=Folded("Bevelled gold foil",new[]{new Vector3(0,-.56f,0),new Vector3(0,-.10f,0),Vector3.zero,new Vector3(0,.12f,0),new Vector3(0,.56f,0)},new[]{0f,.10f,.38f,.10f,0f},.11f);
        }
        static Mesh Folded(string label,Vector3[] centers,float[] widths,float depth)
        {
            var verts=new List<Vector3>();var faces=new List<int>();
            for(int i=0;i<centers.Length;i++){
                var c=centers[i];float w=widths[i],d=w>0?depth:0;
                verts.Add(c-Vector3.right*w);verts.Add(c+Vector3.forward*d);
                verts.Add(c+Vector3.right*w);verts.Add(c-Vector3.forward*d*.65f);
                if(i==0)continue;
                for(int k=0;k<4;k++){
                    int a=(i-1)*4+k,b=(i-1)*4+(k+1)%4;
                    faces.Add(a);faces.Add(b+4);faces.Add(b);
                    faces.Add(a);faces.Add(a+4);faces.Add(b+4);
                }
            }
            var mesh=new Mesh{name=label};mesh.SetVertices(verts);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
            mesh.uv=new Vector2[verts.Count];mesh.RecalculateBounds();
            return mesh;
        }
        static Mesh BranchedArc()
        {
            var verts=new List<Vector3>();var uvs=new List<Vector2>();var indices=new List<int>();
            void Stroke(Vector3[] points,float width){
                for(int i=0;i<points.Length;i++){
                    float u=i/(points.Length-1f),w=width*Mathf.Lerp(1,.15f,u);
                    int first=verts.Count;
                    for(int k=0;k<4;k++){
                        var spoke=k switch{0=>Vector3.left,1=>Vector3.forward,2=>Vector3.right,_=>Vector3.back};
                        verts.Add(points[i]+spoke*w);uvs.Add(new Vector2(u,k%2));
                    }
                    if(i==0)continue;
                    for(int k=0;k<4;k++){
                        int a=first-4+k,b=first-4+(k+1)%4;
                        indices.Add(a);indices.Add(b);indices.Add(a+4);indices.Add(b);indices.Add(b+4);indices.Add(a+4);
                    }
                }
            }
            var knee=new Vector3(.085f,.43f,.038f);
            Stroke(new[]{Vector3.zero,new(.026f,.22f,.019f),new(-.078f,.34f,-.016f),knee,
                new Vector3(-.031f,.45f,.02f),new Vector3(.045f,.68f,-.032f),new Vector3(-.065f,.72f,.018f),Vector3.up},.046f);
            Stroke(new[]{knee,new Vector3(.18f,.54f,.08f),new Vector3(.15f,.55f,.11f),new Vector3(.28f,.70f,.15f)},.027f);
            var mesh=new Mesh{name="Forked lightning channel"};mesh.SetVertices(verts);mesh.SetUVs(0,uvs);
            mesh.SetTriangles(indices,0);mesh.RecalculateBounds();return mesh;
        }
        internal Material Get(int school,Layer layer)=>materials[school,(int)layer];
        public void Dispose(){foreach(var mat in materials)if(mat)Object.Destroy(mat);foreach(var mesh in fragments)Object.Destroy(mesh);Object.Destroy(discharge);}
    }
}
