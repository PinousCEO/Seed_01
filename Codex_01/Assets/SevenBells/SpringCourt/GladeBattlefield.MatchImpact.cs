using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    public sealed partial class GladeBattlefield
    {
        Mesh impactGrid;
        Material impactInk;
        readonly List<MeshRenderer> impactLayers=new();
        static readonly int ImpactOrigin=Shader.PropertyToID("_Origin");
        static readonly int ImpactBand=Shader.PropertyToID("_Band");
        static readonly int ImpactTint=Shader.PropertyToID("_Tint");

        MeshRenderer RentImpactLayer()
        {
            foreach(var layer in impactLayers)if(!layer.enabled)return layer;
            if(!impactGrid)
            {
                var x=CellPoint(1)-CellPoint(0);
                var y=CellPoint(BellBattle.Columns)-CellPoint(0);
                var front=CellPoint(0)-(x+y)*.5f+Vector3.up*.055f;
                var right=x*BellBattle.Columns;
                var back=y*BellBattle.Rows;
                impactGrid=new Mesh{name="Combat impact footprint"};
                impactGrid.vertices=new[]{transform.InverseTransformPoint(front),transform.InverseTransformPoint(front+right),
                    transform.InverseTransformPoint(front+back),transform.InverseTransformPoint(front+right+back)};
                impactGrid.uv=new[]{Vector2.zero,new Vector2(BellBattle.Columns,0),new Vector2(0,BellBattle.Rows),new Vector2(BellBattle.Columns,BellBattle.Rows)};
                impactGrid.triangles=new[]{0,2,1,1,2,3};
                impactGrid.UploadMeshData(true);
                impactInk=new Material(Resources.Load<Shader>("Expedition/MatchImpact")){name="Combat impact ink"};
            }
            var go=new GameObject("Match impact",typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=groundCells[0].gameObject.layer;
            go.transform.SetParent(transform,false);
            go.GetComponent<MeshFilter>().sharedMesh=impactGrid;
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=impactInk;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            impactLayers.Add(renderer);
            return renderer;
        }

        internal Task PlayAugmentImpact(int element,int cell,AugmentImpact shape,int radius,CancellationToken token)
        {
            return DrawMatchImpact(element,cell,shape,radius,token,default);
        }

        internal Task PlayAugmentWithContact(int element,int cell,AugmentImpact shape,int radius,CancellationToken token,System.Action onContact)
        {
            return DrawMatchImpact(element,cell,shape,radius,token,default,onContact);
        }

        async Task DrawMatchImpact(int element,int cell,AugmentImpact shape,int radius,CancellationToken token,WeaponSpellSound sound,System.Action onContact=null)
        {
            while(game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
            int x=cell%BellBattle.Columns, y=cell/BellBattle.Columns;
            var end=CellPoint(cell)+Vector3.up*.12f;
            var art=Vfx.Spells.Art;
            var shot=Vfx.Spells.Cast(element,-1,GatePoint(x),end,.76f,0,.20f,true);
            uint cast=shot.CastNumber;
            while(!shot.Landed(cast))await Awaitable.NextFrameAsync(token);
            sound.Contact(cell);
            onContact?.Invoke();

            int axis=shape==AugmentImpact.Wave?0:shape==AugmentImpact.Row?1:2;
            float reach=axis==0?radius:axis==1?Mathf.Max(x,BellBattle.Columns-1-x):Mathf.Max(y,BellBattle.Rows-1-y);
            if(art!=null)
            {
                footprintBuffer.Clear();
                for(int i=0;i<groundCells.Length;i++)
                {
                    int dx=Mathf.Abs(i%BellBattle.Columns-x),dy=Mathf.Abs(i/BellBattle.Columns-y);
                    if(axis==0?dx+dy<=radius:axis==1?dy==0:dx==0)footprintBuffer.Add(CellPoint(i));
                }
                art.Footprint(element,CellPoint(cell),footprintBuffer.ToArray(),CellWidth,0);
                // Hold for as long as the painted band took to cross, so damage still follows the sweep.
                for(float elapsed=0;elapsed<.18f;)
                {
                    await Awaitable.NextFrameAsync(token);
                    if(!game.hud.IsPaused)elapsed+=Time.deltaTime;
                }
                return;
            }
            var layer=RentImpactLayer();
            var ink=new MaterialPropertyBlock();
            ink.SetVector(ImpactOrigin,new Vector4(x+.5f,y+.5f,0,0));
            ink.SetColor(ImpactTint,Colors[element]);
            layer.enabled=true;
            bool fading=false;
            try
            {
                for(float elapsed=0;elapsed<.18f;)
                {
                    float t=elapsed/.18f;
                    ink.SetVector(ImpactBand,new Vector4((reach+.46f)*(1-(1-t)*(1-t)),1,axis,reach));
                    layer.SetPropertyBlock(ink);
                    await Awaitable.NextFrameAsync(token);
                    if(!game.hud.IsPaused)elapsed+=Time.deltaTime;
                }
                StartCoroutine(FadeImpact(layer,ink,axis,reach));
                fading=true;
            }
            finally {if(!fading && layer)layer.enabled=false;}
        }

        IEnumerator FadeImpact(MeshRenderer layer,MaterialPropertyBlock ink,int axis,float reach)
        {
            for(float time=0;time<.16f;time+=game.hud.IsPaused?0:Time.deltaTime)
            {
                ink.SetVector(ImpactBand,new Vector4(reach+.46f,1-time/.16f,axis,reach));
                layer.SetPropertyBlock(ink);
                yield return null;
            }
            layer.enabled=false;
        }
    }
}
