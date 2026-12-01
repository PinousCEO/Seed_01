using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class GladeBattlefield
    {
        CanvasGroup arrival;
        Camera portraitCamera;
        RenderTexture portraitTarget;
        readonly System.Collections.Generic.List<Renderer> portraitExtras=new();
        Coroutine arrivalSequence;
        Actor arrivalActor;

        // Start from the flank on bosses with a back-mounted landmark. Wing fans,
        // lowered tusks and paired hooks open toward the camera instead.
        static readonly Vector2[] GuardianAngles={
            new(-30,25),new(-56,24),new(24,32),new(-59,18),new(32,21),
            new(-54,27),new(43,22),new(-38,31),new(22,16),new(-22,37),
            new(19,21),new(-12,14),new(32,33),new(-57,20),new(37,23),
            new(-25,22),new(-53,18),new(54,27),new(32,20),new(-33,24)
        };
        BellBattle introducedBattle;
        int introducedRoom;
        public bool IntroducingBoss => arrival!=null;

        void IntroduceBoss(BellBattle battle)
        {
            if(introducedBattle==battle && introducedRoom==battle.room)return;
            CancelArrival();
            var boss=battle.FeaturedFoe;
            if(boss==null || !actors.TryGetValue(boss,out var actor))return;
            introducedBattle=battle;introducedRoom=battle.room;
            arrivalSequence=StartCoroutine(BossPortrait(battle,actor));
        }

        Text ArrivalLabel(RectTransform parent,string name,string value,float y,int size,Color tint)
        {
            var label=UiKit.Label(name,parent,game.roomTitle.font,size,tint,TextAnchor.MiddleCenter);
            UiKit.Place(label.rectTransform,new Vector2(.04f,y),new Vector2(.96f,y),
                new Vector2(0,-size*.77f),new Vector2(0,size*.77f));
            label.resizeTextForBestFit=true;label.resizeTextMinSize=Mathf.Max(12,size*2/3);label.resizeTextMaxSize=size;
            label.text=value;label.raycastTarget=false;
            var shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(0,0,0,.85f);shadow.effectDistance=new Vector2(1.5f,-2);
            return label;
        }

        IEnumerator BossPortrait(BellBattle battle,Actor actor)
        {
            arrivalActor=actor;
            float duration=battle.FinalRound?2.85f:1.95f;
            var info=BossTechnique.For(battle.BossRegion,battle.FinalRound,battle.Dungeon);
            GameSfx.Warm(info.SoundKey);
            int rgb=info.Tint==0 ? BossTechnique.For(battle.BossRegion).Tint : info.Tint;
            Color tint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            var panel=UiKit.Rect("BossArrival",viewport.transform);
            UiKit.Fill(panel);
            arrival=panel.gameObject.AddComponent<CanvasGroup>();
            bool guardian=battle.FinalRound && battle.Dungeon==0 && actor.foe.species>=5;
            var film=UiKit.Rect("BossPortrait",panel).gameObject.AddComponent<RawImage>();
            UiKit.Fill(film.rectTransform);
            var skip=film.gameObject.AddComponent<Button>();skip.targetGraphic=film;skip.transition=Selectable.Transition.None;
            skip.navigation=new Navigation{mode=Navigation.Mode.None};
            skip.onClick.AddListener(CancelArrival);

            Canvas.ForceUpdateCanvases();
            float ratio=Mathf.Max(.25f,panel.rect.width/Mathf.Max(1,panel.rect.height));
            portraitTarget=RenderTexture.GetTemporary(768,Mathf.Clamp(Mathf.RoundToInt(768/ratio),256,1200),24,RenderTextureFormat.ARGB32);
            portraitTarget.filterMode=FilterMode.Bilinear;
            var cameraObject=new GameObject("BossPortraitCamera");
            portraitCamera=cameraObject.AddComponent<Camera>();
            portraitCamera.CopyFrom(lens);
            var cameraData=portraitCamera.GetUniversalAdditionalCameraData();
            cameraData.SetRenderer(1);cameraData.renderPostProcessing=false;
            portraitCamera.targetTexture=portraitTarget;portraitCamera.aspect=ratio;
            portraitCamera.clearFlags=CameraClearFlags.SolidColor;
            portraitCamera.backgroundColor=Color.Lerp(new Color(.035f,.045f,.08f),tint,.09f);
            portraitCamera.nearClipPlane=.08f;portraitCamera.farClipPlane=32;portraitCamera.depth=lens.depth-1;
            film.texture=portraitTarget;
            Renderer subject=actor.ink;
            var silhouette=guardian?PortraitEdges(subject,battle.Region):null;
            if(guardian)
            {
                foreach(var pawn in actors.Values)
                    if(pawn!=actor)
                        foreach(var renderer in pawn.root.GetComponentsInChildren<Renderer>())
                            if(renderer.enabled && !renderer.forceRenderingOff)portraitExtras.Add(renderer);
                UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=BeforePortrait;
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=AfterPortrait;
            }

            var border=UiKit.Rect("Heraldry",panel).gameObject.AddComponent<BossArrivalFrame>();
            UiKit.Fill(border.rectTransform);border.raycastTarget=false;border.accent=tint;border.Region=guardian?battle.Region:0;
            var caption=UiKit.Rect("BossInscription",panel);UiKit.Fill(caption);
            ArrivalLabel(caption,"Rank",battle.Dungeon!=0?"던전 수호자":battle.FinalRound?"지역 수호자":"중간 보스",.272f,19,tint);
            ArrivalLabel(caption,"Name",battle.EnemyName(actor.foe.kind),.204f,50,new Color32(255,248,226,255));
            string technique=info.Name,tell=info.Tell;
            ArrivalLabel(caption,"Technique",technique,.117f,26,tint);
            ArrivalLabel(caption,"Telegraph",tell,.061f,20,new Color32(235,229,216,255));
            GameSfx.Play("Board/boss_arrival", guardian ? .85f : .70f, guardian ? .94f : 1.05f, priority: 112);
            float age=0;
            bool heralded=false;
            bool performed=false;
            while(age<duration)
            {
                if(!performed && actor.rig && age>=.18f){actor.rig.Cast(true);performed=true;}
                var bounds=subject.bounds;
                if(subject is SkinnedMeshRenderer skinned){
                    var rest=skinned.sharedMesh.bounds;var mat=skinned.localToWorldMatrix;
                    bounds=new Bounds(mat.MultiplyPoint3x4(rest.center),Vector3.zero);
                    for(int k=0;k<8;k++)bounds.Encapsulate(mat.MultiplyPoint3x4(rest.center+Vector3.Scale(rest.extents,
                        new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1))));
                }
                if(!heralded && age>=(guardian?.52f:.23f)){
                    heralded=true;
                    Vfx.HeraldBoss(FoePoint(actor.foe),tint,Mathf.Max(bounds.extents.x,bounds.extents.z),guardian?battle.Region:0);
                }
                float u=Mathf.Clamp01(age/duration),sweep=Mathf.SmoothStep(0,1,u);
                var rotation=guardian?GuardianView(battle.Region,sweep):
                    Quaternion.Euler(Mathf.Lerp(26,20,sweep),Mathf.Lerp(-30,-13,sweep),0);
                portraitCamera.transform.rotation=rotation;
                float halfHeight=Mathf.Max(bounds.extents.y+.35f,Mathf.Max(bounds.extents.x,bounds.extents.z)*1.22f/ratio);
                float zoom=Mathf.SmoothStep(0,1,age/.83f);
                float span=halfHeight*Mathf.Lerp(1.89f,1.54f,zoom);
                var centre=bounds.center;
                if(silhouette!=null)
                {
                    var right=portraitCamera.transform.right;var up=portraitCamera.transform.up;
                    var min=Vector2.one*float.PositiveInfinity;var max=Vector2.one*float.NegativeInfinity;
                    foreach(var vertex in silhouette){
                        var d=subject.transform.TransformPoint(vertex)-centre;
                        var p=new Vector2(Vector3.Dot(d,right),Vector3.Dot(d,up));
                        min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
                    var middle=(min+max)*.5f;var half=(max-min)*.5f;
                    centre+=right*middle.x+up*middle.y;
                    span=Mathf.Max(.16f,Mathf.Max(half.y/.54f,half.x/(ratio*.78f)))*Mathf.Lerp(1.17f,1,zoom);
                }
                portraitCamera.orthographic=true;portraitCamera.orthographicSize=span;
                var aim=centre-portraitCamera.transform.up*span*(guardian?.21f:.15f);
                portraitCamera.transform.position=aim-portraitCamera.transform.forward*8;
                arrival.alpha=Mathf.SmoothStep(0,1,age/.23f)*Mathf.SmoothStep(0,1,(duration-age)/.30f);
                border.TimeIntoShot=age;
                caption.anchoredPosition=Vector2.down*(1-Mathf.SmoothStep(0,1,age/.50f))*21;
                yield return null;
                age+=Time.deltaTime;
            }
            arrivalSequence=null;ReleasePortrait();
        }

        static Quaternion GuardianView(int stage,float progress)
        {
            var angle=GuardianAngles[stage];
            float startYaw = Mathf.Clamp(angle.x * .72f, -32f, 32f);
            return Quaternion.Euler(Mathf.Lerp(23f + (angle.y-24f)*.20f, 18f, progress),
                Mathf.Lerp(startYaw, startYaw*.68f, progress), 0f);
        }

        // Find real screen extrema on the mesh at three points along the camera arc.
        // Following these few vertices also follows the actor if it moves during its shot.
        static Vector3[] PortraitEdges(Renderer subject,int stage)
        {
            var mesh=subject is SkinnedMeshRenderer skinned?skinned.sharedMesh:subject.GetComponent<MeshFilter>()?.sharedMesh;
            if(!mesh || !mesh.isReadable)return null;
            var vertices=mesh.vertices;
            if(vertices.Length==0)return null;
            var edges=new Vector3[12];
            var axes=subject.transform.localToWorldMatrix.transpose;
            for(int i=0;i<3;i++){
                var view=GuardianView(stage,i*.5f);
                for(int j=0;j<2;j++){
                    var axis=axes.MultiplyVector(view*(j==0?Vector3.right:Vector3.up));
                    int start=i*4+j*2;
                    float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
                    foreach(var vertex in vertices){
                        float d=Vector3.Dot(vertex,axis);
                        if(d<lo){lo=d;edges[start]=vertex;}
                        if(d>hi){hi=d;edges[start+1]=vertex;}
                    }
                }
            }
            return edges;
        }

        void BeforePortrait(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)
        {
            if(camera==portraitCamera)foreach(var extra in portraitExtras)if(extra)extra.forceRenderingOff=true;
        }
        void AfterPortrait(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)
        {
            if(camera==portraitCamera)foreach(var extra in portraitExtras)if(extra)extra.forceRenderingOff=false;
        }

        void CancelArrival()
        {
            if(arrivalSequence!=null){StopCoroutine(arrivalSequence);arrivalSequence=null;}
            ReleasePortrait();
        }
        void ReleasePortrait()
        {
            if(arrivalActor!=null && arrivalActor.ink){
                if(arrivalActor.rig)arrivalActor.rig.EndEntrance();
                arrivalActor.ink.transform.localRotation=arrivalActor.restRotation;
                arrivalActor.ink.transform.localPosition=arrivalActor.restPosition;
            }
            arrivalActor=null;
            if(arrival){arrival.gameObject.SetActive(false);Destroy(arrival.gameObject);arrival=null;}
            if(portraitCamera){portraitCamera.enabled=false;portraitCamera.targetTexture=null;Destroy(portraitCamera.gameObject);portraitCamera=null;}
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=BeforePortrait;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=AfterPortrait;
            foreach(var extra in portraitExtras)if(extra)extra.forceRenderingOff=false;
            portraitExtras.Clear();
            if(portraitTarget){RenderTexture.ReleaseTemporary(portraitTarget);portraitTarget=null;}
        }
        void OnDisable(){CancelArrival();HideCompanionAssist();}
    }
}
