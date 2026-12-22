using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    public sealed partial class GladeBattlefield
    {
        sealed class Treasure
        {
            internal Transform root,model,glint,shadow;
            internal MeshFilter shape;
            internal Vector3 start,landing;
            internal float born,size,angle;
            internal int slot,item;
        }

        readonly List<Treasure> onGround=new();
        readonly Stack<Treasure> recycled=new();
        readonly Mesh[] models=new Mesh[4];
        Material enamel,sparkle;
        Mesh star;
        Transform dropRoot;
        float lastClink=-1;
        internal bool HasTreasure=>onGround.Count!=0;
        internal int GroundCount(int slot){
            int count=0;
            foreach(var entry in onGround)if(entry.slot==slot)count++;
            return count;
        }
        internal void ScatterLoot(Foe foe,int gold,int stones,GearItem item)
        {
            var start=FoePoint(foe);
            // Strike feedback moves the defeated actor out of the live dictionary first.
            for(int i=departing.Count-1;i>=0;i--)
                if(departing[i].foe==foe){start=departing[i].start;break;}
            start.y=0;
            int seed=foe.Cell*37+foe.dropIndex*7;
            for(int i=0;i<gold;i++)Toss(0,-1,start,seed+i);
            if(stones>0)Toss(1,-1,start,seed+gold);
            if(item!=null)Toss(3,item.id,start,seed+gold+stones);
        }

        Treasure CreateTreasure()
        {
            if(!dropRoot){
                dropRoot=new GameObject("RoundLoot").transform;
                dropRoot.SetParent(transform,true);
                enamel=new Material(field3d.solid){name="Treasure enamel"};
                enamel.SetFloat("_Detail",0);enamel.SetFloat("_CloudShadow",0);
                enamel.SetFloat("_RimStrength",.18f);enamel.SetFloat("_Cull",0);
                enamel.SetFloat("_OutlineWidth",.018f*CellWidth);
                enamel.SetColor("_EmissionColor",new Color(.33f,.29f,.26f));
                sparkle=new Material(field3d.glowAdd){name="Treasure glints",mainTexture=Texture2D.whiteTexture};
                sparkle.SetColor("_Color",new Color(1.6f,1.35f,1.15f));
                star=new Mesh{name="Four point sparkle"};
                var v=new Vector3[9];var triangles=new int[24];
                for(int i=0;i<8;i++){
                    float a=i*Mathf.PI/4;
                    v[i]=new Vector3(Mathf.Cos(a)*.78f,Mathf.Sin(a),0)*(i%2==0?1:.25f);
                    triangles[i*3]=8;triangles[i*3+1]=i;triangles[i*3+2]=(i+1)%8;
                }
                star.vertices=v;star.triangles=triangles;
                var colors=new Color[v.Length];
                System.Array.Fill(colors,Color.white);
                star.colors=colors;
            }
            int layer=groundCells[0].gameObject.layer;
            var root=new GameObject("GroundDrop"){layer=layer}.transform;
            root.SetParent(dropRoot,false);
            Transform Draw(string id,Material material,Mesh mesh){
                var part=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer)){layer=layer};
                part.transform.SetParent(root,false);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                return part.transform;
            }
            field3d.Shadow(root,CellWidth);
            var body=Draw("Treasure",enamel,null);
            return new Treasure{root=root,model=body,shape=body.GetComponent<MeshFilter>(),
                shadow=root.GetChild(0),glint=Draw("Glint",sparkle,star)};
        }

        void Toss(int slot,int item,Vector3 start,int seed)
        {
            var p=recycled.Count>0?recycled.Pop():CreateTreasure();
            p.slot=slot;p.item=item;p.start=start;p.born=Time.time;
            p.size=CellWidth*(slot==3?.56f:slot==1?.39f:.355f);
            p.angle=(seed*137.5f)%360;
            // Pick a landing on the paving, with clearance from other drops and live actors.
            var first=CellPoint(0);var last=CellPoint(BellBattle.Cells-1);
            float best=-1;
            for(int i=0;i<16;i++){
                float a=(p.angle+137.5f*i)*Mathf.Deg2Rad;
                var pos=start+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*CellWidth*(.50f+.14f*(i%5));
                pos.x=Mathf.Clamp(pos.x,first.x-.16f*CellWidth,last.x+.16f*CellWidth);
                pos.z=Mathf.Clamp(pos.z,first.z-.16f*CellWidth,last.z+.16f*CellWidth);
                float space=1;
                foreach(var other in onGround)
                    space=Mathf.Min(space,(pos-other.landing).sqrMagnitude/Mathf.Pow((p.size+other.size)*.64f,2));
                foreach(var actor in Battle.foes)
                    space=Mathf.Min(space,(pos-FoePoint(actor)).sqrMagnitude/Mathf.Pow(CellWidth*.7f*actor.size,2));
                if(space>best){p.landing=pos;best=space;}
                if(space>=1)break;
            }
            if(!models[slot])models[slot]=Battlefield3D.TreasureModel(slot);
            p.shape.sharedMesh=models[slot];
            p.model.localScale=Vector3.one*p.size;
            p.root.gameObject.SetActive(true);
            onGround.Add(p);
            PoseTreasure(p,0);
        }

        void PoseTreasure(Treasure p,float age)
        {
            // Piecewise ballistic arcs. Each rebound has less airtime and height.
            bool motion=GuildSettings.Motion;
            float t=motion?age:1;
            float first=Mathf.Clamp01(t/.37f),second=Mathf.Clamp01((t-.37f)/.17f),third=Mathf.Clamp01((t-.54f)/.09f);
            float bounce=4*(first*(1-first)*1.08f+second*(1-second)*.23f+third*(1-third)*.064f);
            float lift=(1-first)*.45f+bounce;
            p.root.position=Vector3.Lerp(p.start,p.landing,.83f*first+.13f*second+.04f*third);
            float seat=p.slot==0?.117f:.34f;
            p.model.localPosition=Vector3.up*(p.size*seat+CellWidth*(.034f+lift));
            float twist=1-.84f*first-.12f*second-.04f*third;
            p.model.localRotation=Quaternion.Euler((p.slot==3?40:520)*twist,
                (p.slot==3?-21:p.angle)+185*twist,twist*28);
            p.shadow.localPosition=new Vector3(.025f,.024f,-.04f)*CellWidth;
            p.shadow.localScale=new Vector3(p.size*1.43f,1,p.size*1.19f)*(1+lift*.28f);
            float flash=motion?Mathf.Max(0,Mathf.Sin(7*t+p.angle)):.58f;
            p.glint.position=p.model.position+lens.transform.up*p.size*.32f+
                lens.transform.right*p.size*.27f-lens.transform.forward*p.size*.63f;
            p.glint.rotation=lens.transform.rotation;
            p.glint.localScale=Vector3.one*p.size*(p.slot==3?.42f:.31f)*flash;
            if(motion && age>=.37f && age-Time.deltaTime<.37f && Time.time>lastClink+.075f){
                lastClink=Time.time;
                GameSfx.Play(p.slot==1?"Guild/stone":p.slot==3?"Guild/claim":"Guild/coin",.23f,1.27f);
            }
        }

        void LateUpdate()
        {
            foreach(var p in onGround)PoseTreasure(p,Time.time-p.born);
        }
        internal IEnumerator CollectTreasure()
        {
            if(!HasTreasure)yield break;
            var view=game.progression;
            while(game.hud.IsPaused || (GuildSettings.Motion && Time.time-onGround[onGround.Count-1].born<.83f))
                yield return null;
            // Keep the actual mesh on the ground until that particular pickup launches.
            onGround.Sort((a,b)=>b.slot.CompareTo(a.slot));
            float start=Time.time;
            float step=Mathf.Min(.066f,.5f/onGround.Count);
            int released=0;
            if(GuildSettings.Motion)GameSfx.Play("Guild/wind",.39f,1.16f);
            while(HasTreasure){
                if(game.hud.IsPaused || (GuildSettings.Motion && Time.time-start<released*step)){yield return null;continue;}
                int last=onGround.Count-1;
                var piece=onGround[last];
                var point=lens.WorldToViewportPoint(piece.model.position);
                var area=viewport.rectTransform;
                var origin=area.TransformPoint(Rect.NormalizedToPoint(area.rect,new Vector2(point.x,point.y)));
                view.CollectTreasure(piece.slot,piece.item,origin,released++);
                piece.root.gameObject.SetActive(false);
                recycled.Push(piece);onGround.RemoveAt(last);
            }
            while(view.CollectingDrops || game.hud.IsPaused)yield return null;
        }
        void DisposeTreasure()
        {
            if(dropRoot)Destroy(dropRoot.gameObject);
            foreach(var mesh in models)if(mesh)Destroy(mesh);
            if(star)Destroy(star);
            if(enamel)Destroy(enamel);
            if(sparkle)Destroy(sparkle);
        }
    }
}
