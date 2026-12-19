using UnityEngine;
using UnityEngine.Rendering;
using static SevenBells.SpellParticleArt;

namespace SevenBells
{
    // Combat owns the clock. Simulate leaves Shuriken paused between ticks, including while the battle menu is open.
    internal sealed class SpellParticleEmitter
    {
        readonly SpellParticleArt art;
        readonly ParticleSystem[] systems=new ParticleSystem[4];
        readonly ParticleSystemRenderer[] renderers=new ParticleSystemRenderer[4];
        readonly Transform parent;
        int lastSchool=-1;
        internal SpellParticleEmitter(Transform parent,SpellParticleArt art){this.parent=parent;this.art=art;}
        internal void Begin(int school,bool impactsOnly=false)
        {
            if(lastSchool==school)return;
            for(int i=0;i<systems.Length;i++){
                var layer=(Layer)i;
                if(impactsOnly && layer!=Layer.Glint && layer!=Layer.Fragment)continue;
                if(layer==Layer.Arc && school!=2){
                    if(systems[i])systems[i].gameObject.SetActive(false);
                    continue;
                }
                if(!systems[i]){
                    var obj=new GameObject(layer.ToString());obj.layer=parent.gameObject.layer;
                    obj.transform.SetParent(parent,false);
                    systems[i]=obj.AddComponent<ParticleSystem>();renderers[i]=obj.GetComponent<ParticleSystemRenderer>();
                    Initialise(systems[i],renderers[i],layer);
                    if(impactsOnly){var main=systems[i].main;main.maxParticles=192;}
                }
                else if(!systems[i].gameObject.activeSelf)systems[i].gameObject.SetActive(true);
                Configure(systems[i],renderers[i],school,layer);
            }
            lastSchool=school;
        }
        static void Initialise(ParticleSystem ps,ParticleSystemRenderer r,Layer layer)
        {
            ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=false;main.playOnAwake=false;main.duration=1;
            main.startSpeed=0;main.startLifetime=.4f;main.startSize=1;main.maxParticles=layer==Layer.Vapour?44:72;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;main.scalingMode=ParticleSystemScalingMode.Shape;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            bool meshLayer=layer==Layer.Fragment || layer==Layer.Arc;
            main.startRotation3D=meshLayer;main.startSize3D=layer==Layer.Arc;
            ps.useAutoRandomSeed=false;ps.randomSeed=(uint)layer+17;
            // Cast paths and swept contact points emit explicitly in local space.
            var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
            var color=ps.colorOverLifetime;color.enabled=true;color.color=Fade;
            var size=ps.sizeOverLifetime;size.enabled=layer!=Layer.Arc;size.size=new ParticleSystem.MinMaxCurve(1,layer==Layer.Vapour?PuffSize:ChipSize);
            r.renderMode=meshLayer?ParticleSystemRenderMode.Mesh:ParticleSystemRenderMode.Billboard;
            if(meshLayer){r.alignment=ParticleSystemRenderSpace.Local;r.enableGPUInstancing=false;}
            r.sortMode=ParticleSystemSortMode.Distance;r.sortingFudge=layer==Layer.Glint?.025f:0;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;r.SetActiveVertexStreams(Streams);
        }
        void Configure(ParticleSystem ps,ParticleSystemRenderer r,int school,Layer layer)
        {
            r.sharedMaterial=art.Get(school,layer);
            if(layer==Layer.Arc){r.mesh=art.discharge;return;}
            if(layer==Layer.Fragment)r.mesh=art.fragments[school];
            var main=ps.main;
            bool heavy=layer==Layer.Fragment && (school==0 || school==1);
            main.gravityModifier=heavy?(school==1?.70f:.27f):0;
            var force=ps.forceOverLifetime;force.enabled=layer==Layer.Vapour || school==3;
            if(force.enabled){force.y=school switch{0=>1.48f,1=>-.38f,3=>.41f,_=>.12f};force.space=ParticleSystemSimulationSpace.Local;}
            var noise=ps.noise;noise.enabled=(school==0 || school==3) && layer!=Layer.Glint;
            if(noise.enabled){noise.quality=ParticleSystemNoiseQuality.Low;noise.strength=school==0?.27f:.43f;noise.frequency=1.32f;noise.scrollSpeed=.57f;noise.damping=true;}
            var rotation=ps.rotationOverLifetime;rotation.enabled=true;rotation.separateAxes=layer==Layer.Fragment;
            float spin=school==3?3.8f:school==1?2.5f:1.85f;
            rotation.z=new ParticleSystem.MinMaxCurve(-spin,spin);
            if(rotation.separateAxes){rotation.x=new ParticleSystem.MinMaxCurve(-spin,spin);rotation.y=new ParticleSystem.MinMaxCurve(-spin*.52f,spin*.52f);}
            var drag=ps.limitVelocityOverLifetime;drag.enabled=true;drag.limit=school==2?11:8;drag.dampen=.14f;
            drag.drag=layer==Layer.Vapour?2.4f:1.7f;
            var trails=ps.trails;trails.enabled=layer==Layer.Glint;
            if(trails.enabled){
                trails.mode=ParticleSystemTrailMode.PerParticle;trails.worldSpace=false;trails.ratio=school==3?.38f:school==1?.56f:1f;
                trails.lifetime=school==2?.19f:.36f;trails.minVertexDistance=.045f;trails.dieWithParticles=true;
                trails.sizeAffectsWidth=true;trails.sizeAffectsLifetime=false;trails.inheritParticleColor=true;
                trails.widthOverTrail=new ParticleSystem.MinMaxCurve(school==2?.79f:.47f,RibbonWidth);
                trails.colorOverTrail=Fade;r.trailMaterial=art.Get(school,Layer.Ribbon);
            }
        }
        internal void Emit(Layer layer,Vector3 position,Vector3 velocity,float size,float lifetime,Color32 tint,Vector3 angles,uint seed)
        {
            var birth=new ParticleSystem.EmitParams{position=position,velocity=velocity,startSize=size,startLifetime=lifetime,startColor=tint,randomSeed=seed};
            if(layer==Layer.Fragment)birth.rotation3D=angles;
            else birth.rotation=angles.z;
            systems[(int)layer].Emit(birth,1);
        }
        internal void Arc(Vector3 start,Vector3 end,float width,float twist,float life,uint seed)
        {
            var delta=end-start;float length=delta.magnitude;
            if(length<.06f)return;
            var face=Quaternion.FromToRotation(Vector3.up,delta/length)*Quaternion.AngleAxis(twist,Vector3.up);
            var birth=new ParticleSystem.EmitParams{position=start,velocity=Vector3.zero,
                startSize3D=new Vector3(width,length,width),rotation3D=face.eulerAngles,startLifetime=life,
                startColor=Palette[2].body,randomSeed=seed};
            systems[(int)Layer.Arc].Emit(birth,1);
        }
        internal bool Advance(float dt)
        {
            bool live=false;
            foreach(var ps in systems){
                if(!ps || ps.particleCount==0)continue;
                ps.Simulate(dt,false,false,false);
                live|=ps.particleCount>0;
            }
            return live;
        }
        internal void Clear(){foreach(var ps in systems)if(ps)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);}
    }
}
