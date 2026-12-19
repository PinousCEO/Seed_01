using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SevenBells
{
    public sealed partial class Battlefield3D
    {
        [SerializeField] Volume fieldPost;
        float workshopFloorY;
        Material dungeonPaint;

        void SetWorkshopGrading(bool workshop)
        {
            if(!fieldPost || (!workshop && !fieldPost.HasInstantiatedProfile()))return;
            // The two halves of the map share authoring colours. Keep bloom and
            // shadows on the court without the regional saturation pass.
            if(fieldPost.profile.TryGet<ColorAdjustments>(out var grade) &&
                fieldPost.sharedProfile.TryGet<ColorAdjustments>(out var original))
                grade.active=!workshop && original.active;
        }

        internal void FrameWorkshopCourt()
        {
            bool reef=builtRegion==9 && builtDungeon==0 && regionalGround;
            if(!reef && !dungeonPaint)return;
            var plane=new Plane(Vector3.up,new Vector3(0,reef?GroundY:workshopFloorY,0));
            var lower=court.lens.ViewportPointToRay(Vector3.zero);
            var upper=court.lens.ViewportPointToRay(new Vector3(1,1,0));
            if(!plane.Raycast(lower,out var near) || !plane.Raycast(upper,out var far))return;
            var a=lower.GetPoint(near);var b=upper.GetPoint(far);
            if(reef){
                var v=court.viewport.rectTransform;
                float height=v.rect.height;
                if(height<1 || b.x<=a.x || b.z<=a.z)return;
                float hidden=Mathf.Clamp01((court.game.hud.HeaderDepth+v.offsetMax.y)/height);
                float visible=Mathf.Max(.5f,1-hidden);
                var crop=WatermillArt.Cover(regionalGround.mainTexture,v.rect.width/(height*visible),.62f,.70f);
                float spanX=(b.x-a.x)/crop.width,spanZ=(b.z-a.z)*visible/crop.height;
                regionalGround.SetVector("_CourtRect",new Vector4(a.x-spanX*crop.x,a.z-spanZ*crop.y,1f/spanX,1f/spanZ));
                return;
            }
            dungeonPaint.SetVector("_View",new Vector4((a.x-minX)/cw,(a.z-minZ)/ch,(b.x-minX)/cw,(b.z-minZ)/ch));
            DungeonInterior.FramePainting(dungeonPaint,court.game,court.viewport.rectTransform);
        }

        void BuildDungeonFloor(int dungeon,float y)
        {
            workshopFloorY=y;
            var mesh=DungeonInterior.Floor(dungeon,BellBattle.Columns,BellBattle.Rows,false);
            terrainMeshes.Add(mesh);
            dungeonPaint=DungeonInterior.Paint(dungeon,false);
            var go=new GameObject("Dungeon paving",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root,false);
            go.transform.position=new Vector3(midX,y,(minZ+maxZ)*.5f);
            go.transform.rotation=Quaternion.Euler(90,0,0);
            go.transform.localScale=new Vector3(cw,ch,1);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=dungeonPaint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=true;
            FrameWorkshopCourt();
        }
    }
}
