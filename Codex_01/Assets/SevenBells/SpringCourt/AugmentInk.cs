using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    // One dynamic mesh for all active augment illustrations on this battlefield.
    internal sealed class AugmentInk
    {
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer renderer;
        readonly List<Vector3> vertices=new(2048);
        readonly List<Color32> colors=new(2048);
        readonly List<int> indices=new(2048);
        Matrix4x4 toLocal;
        public Vector3 Right {get; private set;}
        public Vector3 Up {get; private set;}
        public Vector3 Forward {get; private set;}

        public AugmentInk(Transform parent,int layer)
        {
            var node=new GameObject("Starter augment ink",typeof(MeshFilter),typeof(MeshRenderer));
            node.layer=layer;
            node.transform.SetParent(parent,false);
            mesh=new Mesh{name="Starter augment brushwork"};
            mesh.MarkDynamic();
            node.GetComponent<MeshFilter>().sharedMesh=mesh;
            material=new Material(Resources.Load<Shader>("Expedition/AugmentInk")){name="Starter augment ink"};
            renderer=node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.enabled=false;
        }

        public void Begin(Camera camera)
        {
            Right=camera.transform.right;
            Up=camera.transform.up;
            Forward=camera.transform.forward;
            toLocal=renderer.transform.worldToLocalMatrix;
            vertices.Clear();
            colors.Clear();
        }

        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            Color32 pigment=color;
            vertices.Add(toLocal.MultiplyPoint3x4(a));
            vertices.Add(toLocal.MultiplyPoint3x4(b));
            vertices.Add(toLocal.MultiplyPoint3x4(c));
            colors.Add(pigment);colors.Add(pigment);colors.Add(pigment);
        }

        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        {
            Tri(a,b,c,color); Tri(a,c,d,color);
        }

        public void Stroke(Vector3 a,Vector3 b,float width,Color color)
        {
            var side=Vector3.Cross(b-a,Forward).normalized*(width*.5f);
            Quad(a-side,b-side,b+side,a+side,color);
        }

        public void Gem(Vector3 start,Vector3 tip,float radius,Color body)
        {
            var axis=(tip-start).normalized;
            if(radius<=0 || axis.sqrMagnitude<.01f)return;
            var side=Vector3.Cross(axis,Forward);
            if(side.sqrMagnitude<.01f)side=Vector3.Cross(axis,Up);
            side.Normalize();
            var depth=Vector3.Cross(side,axis).normalized;
            var belly=Vector3.Lerp(start,tip,.37f);
            var outline=Color.Lerp(body,new Color(.07f,.09f,.17f,body.a),.83f);
            var back=Forward*radius*.13f;
            Quad(start-axis*radius*.12f+back,belly+side*radius*1.16f+back,
                tip+axis*radius*.12f+back,belly-side*radius*1.16f+back,outline);
            var facet=side*radius;
            for(int i=0;i<4;i++)
            {
                var next=i==0?depth*radius:i==1?-side*radius:i==2?-depth*radius:side*radius;
                var light=Vector3.Dot((facet+next).normalized,(-Right+Up-Forward).normalized);
                var face=light>.38f?Color.Lerp(body,new Color(1f,.98f,.88f,body.a),.54f):
                    light<-.12f?Color.Lerp(body,outline,.42f):body;
                Tri(belly+facet,belly+next,tip,face);
                Tri(belly+next,belly+facet,start,Color.Lerp(face,outline,.26f));
                facet=next;
            }
        }

        public void Flush()
        {
            if(vertices.Count==0){renderer.enabled=false;return;}
            // Indices are sequential because the individual facets have their own pigment.
            for(int i=indices.Count;i<vertices.Count;i++)indices.Add(i);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0,vertices.Count,0,true);
            renderer.enabled=true;
        }

        public void Hide(){if(renderer.enabled)renderer.enabled=false;}
        public void Dispose(){Object.Destroy(mesh);Object.Destroy(material);}
    }
}
