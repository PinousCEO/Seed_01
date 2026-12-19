using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // The illustrated plate, cast and highlights use the same camera all the way to the receipt.
    public sealed class SummonFilm : RawImage
    {
        static readonly string[] Plates={"Smithy","Bench","Nest"};
        static readonly string[] Subjects={"Sleeve","Goldsmith","Friends"};
        // Only the scenery goes in the narrow rates banner.
        internal Texture2D Poster=>texture as Texture2D;
        internal Vector2 Origin=>stage.Release;
        SummonStageArt stage,shadows,contacts;
        SummonCast actors;
        SummonOverlap foreground,prop;
        bool showcase;
        int pool;
        Vector2 drag;
        float zoom=1,clock,age=-1,nextFrame;
        AudioSource sound,hammer;
        AudioClip contact,unlock,chime;

        static Texture2D Painting(string key)
        {
            var art=GameContent.Load<Texture2D>("Watermill/Summons/"+key);
#if UNITY_STANDALONE && !UNITY_EDITOR
            // Older desktop players package the new illustrations alongside the films.
            if(!art)art=DesktopPainting(key);
#endif
            return art;
        }

#if UNITY_STANDALONE && !UNITY_EDITOR
        static readonly System.Collections.Generic.Dictionary<string,Texture2D> paintings=new();
        static Texture2D DesktopPainting(string key)
        {
            if(paintings.TryGetValue(key,out var cached) && cached)return cached;
            string path=System.IO.Path.Combine(Application.streamingAssetsPath,"Summons",key+".png");
            if(!System.IO.File.Exists(path))return null;
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false){name=key,wrapMode=TextureWrapMode.Clamp};
            if(tex.LoadImage(System.IO.File.ReadAllBytes(path),true))return paintings[key]=tex;
            Destroy(tex);
            return null;
        }
#endif

        T Layer<T>(string id) where T:Graphic
        {
            var layer=UiKit.Rect(id,transform).gameObject.AddComponent<T>();
            layer.raycastTarget=false;
            UiKit.Fill(layer.rectTransform);
            return layer;
        }
        internal static Texture2D Interior(int index)=>Painting(Plates[index]);

        internal static void Workshop(RectTransform window,int index)
        {
            window.gameObject.AddComponent<RectMask2D>();
            var scene=UiKit.Rect("WorkshopScene",window).gameObject.AddComponent<SummonFilm>();
            UiKit.Fill(scene.rectTransform);
            scene.showcase=true;
            scene.Bind(index);
        }

        public void Bind(int index)
        {
            pool=index;
            texture=Interior(index);
            var rig=Painting(Subjects[index]);
            var baseArt=index==0?Painting("Blacksmith"):index==2?Painting("Roost"):Painting("Worktable");
            var front=index==0?Painting("Smith"):baseArt;
            if(!rig || !texture || !front || !baseArt)
            {
                Debug.LogError("Missing summon art for "+Subjects[index]);
                if(!texture)texture=Interior(0);
                rig=null;
            }
            shadows=Layer<SummonStageArt>("Shadows");
            if(rig)
            {
                prop=Layer<SummonOverlap>(pool==0?"Anvil":pool==1?"JewelerDesk":"HatcheryStand");
                prop.Bind(pool,baseArt,true);
                contacts=Layer<SummonStageArt>("ContactShadows");
                if(pool==0)
                {
                    foreground=Layer<SummonOverlap>("Smith");
                    foreground.Bind(pool,front,false);
                }
            }
            actors=Layer<SummonCast>("Artisans");
            actors.Bind(index,rig);
            if(rig && pool!=0)
            {
                foreground=Layer<SummonOverlap>("Worktop");
                foreground.Bind(pool,front,false);
            }
            stage=Layer<SummonStageArt>("Summoning");
            Crop();
            RenderStage();
            if(showcase)return;
            sound=GuildSettings.Source(gameObject);
            if(pool==0)
            {
                hammer=GuildSettings.Source(gameObject);
                hammer.pitch=.86f;
            }
            contact=pool==1?GameSfx.Clip("Guild/cut"):Clip(pool==0?"HammerContact":"FernRustle");
            unlock=pool==2?GameSfx.Clip("Guild/shell"):Clip("Unseal");
            chime=Clip("MailOvertone");
            SyncGain();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GuildSettings.EffectsChanged+=SyncGain;
            SyncGain();
        }

        protected override void OnDisable()
        {
            GuildSettings.EffectsChanged-=SyncGain;
            base.OnDisable();
        }

        void SyncGain()
        {
            float gain=GuildSettings.Gain(SoundChannel.Effects);
            if(sound){sound.volume=gain;if(gain<=0)sound.Stop();}
            if(hammer){hammer.volume=gain;if(gain<=0)hammer.Stop();}
        }

        static AudioClip Clip(string id)=>GameContent.Load<AudioClip>("Watermill/Atelier/"+id);

        // A short upward sweep ending on the workshop chime's B-flat. Build it once
        // during the wind-up, without consuming any randomness from the actual draw.
        static AudioClip prismSound;
        static AudioClip PrismSweep()
        {
            const int rate=24000;
            const float step=2*Mathf.PI/rate;
            float rise=SummonStageArt.ForgeReveal(EquipmentCodex.MaxTier)-SummonStageArt.PrismLaunch;
            var samples=new float[Mathf.CeilToInt(rate*(rise+.24f))];
            float phase=0,air=0;
            uint seed=173;
            for(int i=0;i<samples.Length;i++)
            {
                float time=(float)i/rate;
                float u=SummonStageArt.Ease(time,0,rise);
                float swell=SummonStageArt.Ease(time,0,.056f)*(1-SummonStageArt.Ease(time,rise-.045f,rise+.16f));
                phase+=step*291.35f*(1+3*u*u);
                seed=unchecked(1664525u*seed+1013904223u);
                air=.78f*air+.22f*((seed>>16)/32768f-1);
                float tone=Mathf.Sin(phase)+.42f*Mathf.Sin(phase*1.004f)+.25f*Mathf.Sin(2*phase);
                float ring=Mathf.Max(0,time-rise+.035f);
                float tail=Mathf.Min(1,ring*115)*Mathf.Exp(-15*ring)*(1-SummonStageArt.Ease(ring,.19f,.275f));
                samples[i]=swell*(.225f*tone+.48f*air)+.28f*tail*Mathf.Sin(2*Mathf.PI*1746.14f*ring);
            }
            var clip=AudioClip.Create("PrismSweep",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        void Play(AudioClip clip,float volume)
        {
            if(clip && sound && sound.volume>0 && !AudioListener.pause)sound.PlayOneShot(clip,volume);
        }

        static AudioClip RarityCue(int tier,bool reveal)=>GameSfx.Clip(tier switch {
            EquipmentCodex.MaxTier=>reveal?"Guild/prism_open":"Guild/prism_rise",
            EquipmentCodex.SupportTier=>reveal?"Guild/orbit_open":"Guild/orbit_rise",
            _=>reveal?"Guild/crystal_open":"Guild/crystal_rise"
        });

        internal void Aim(Vector2 offset)
        {
            if(age>=0 || !stage || (pool==0 && !GuildSettings.Motion))return;
            drag=offset;
            RenderStage();
        }

        void Update()
        {
            if(!stage || age>=0 || !GuildSettings.Motion)return;
            clock+=Time.unscaledDeltaTime;
            if(showcase && clock<nextFrame)return;
            if(showcase)nextFrame=Mathf.Max(nextFrame+1f/40,clock);
            RenderStage();
        }

        internal void Advance(float seconds,int tier)
        {
            bool forge=pool==0;
            float first=forge?SummonCast.StrikeTime:pool==1?.34f:.16f;
            // A slow frame can span the entire brief contact pose. Show it once
            // on that frame so the hammer, sparks and sound share the same instant.
            float strike=-1;
            bool Cross(float beat)=>seconds>=beat && age<beat;
            bool special=tier>=EquipmentCodex.RareTier;
            if(special && seconds<.99f && Cross(forge?.35f:pool==1?.52f:.44f))
                Play(RarityCue(tier,false),.42f);
            if(Cross(first))
            {
                if(forge)
                {
                    strike=first;
                    if(contact && hammer.volume>0 && !AudioListener.pause)hammer.PlayOneShot(contact,.90f);
                }
                else Play(contact,pool==1?.5f:.55f);
            }
            bool prism=tier==EquipmentCodex.MaxTier;
            float release=prism?SummonStageArt.PrismStart(pool):forge?SummonStageArt.PrismLaunch:pool==1?.65f:1.08f;
            if(prism && !prismSound && GuildSettings.Gain(SoundChannel.Effects)>0)prismSound=PrismSweep();
            if(pool==2 && Cross(1.08f))Play(unlock,.53f);
            if(prism && Cross(release))Play(prismSound,.45f);
            else if(!prism && pool!=2 && Cross(release))Play(unlock,special?.25f:.38f);
            if(Cross(SummonStageArt.RevealTime(pool,tier)+.02f))
                Play(special?RarityCue(tier,true):chime,special?.55f:.32f);
            age=seconds;
            stage.Highlight=tier;
            if(contacts)contacts.Highlight=tier;
            if(forge)
            {
                float dt=seconds-first;
                float kick=dt<0?0:Mathf.Exp(-13*dt)*Mathf.Cos(31*dt);
                zoom=1+.124f*SummonStageArt.Ease(seconds,0,first-.18f)
                    +.043f*kick-.079f*SummonStageArt.Ease(dt,.1f,.88f);
            }
            else zoom=1+.112f*SummonStageArt.Ease(seconds,.02f,1.26f)-.067f*SummonStageArt.Ease(seconds,1.29f,2.17f);
            Crop();
            RenderStage(strike>=0 && seconds-strike>=SummonCast.ContactHold?strike:-1);
        }

        internal void ToGallery(bool skip)
        {
            if(skip){sound.Stop();if(hammer)hammer.Stop();}
            age=3;
            stage.enabled=false;
            zoom=1.045f;
            Crop();
            RenderStage();
        }

        internal void Settle(float progress)
        {
            zoom=Mathf.Lerp(1.045f,1,progress);
            Crop();
            RenderStage();
        }

        void RenderStage(float contactTime=-1)
        {
            if(uvRect.width<=0 || uvRect.height<=0)return;
            bool gallery=age>=3;
            float seconds=gallery?-1:contactTime>=0?contactTime:age;
            actors.Pose(uvRect,gallery?0:clock,seconds,gallery?Vector2.zero:drag,showcase);
            if(prop)prop.Match(uvRect,actors);
            if(foreground)foreground.Match(uvRect,actors);
            shadows.Pose(pool,clock,seconds,actors,SummonStageArt.Plane.Room);
            if(contacts)contacts.Pose(pool,clock,seconds,actors,SummonStageArt.Plane.Worktop);
            if(!gallery)stage.Pose(pool,clock,seconds,actors,SummonStageArt.Plane.Effects);
        }
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Crop();
            if(stage)RenderStage();
        }
        void Crop()
        {
            var size=rectTransform.rect.size;
            if(!texture || texture.height<=0 || size.x<=0 || size.y<=0)return;
            float aspect=size.x/size.y/((float)texture.width/texture.height);
            float width=Mathf.Min(1,aspect)/zoom,height=Mathf.Min(1,1/aspect)/zoom;
            float left=(1-width)*.5f;
            float bottom=(1-height)*(showcase?.39f:pool==2?.40f:.20f);
            uvRect=new Rect(left,bottom,width,height);
        }
    }
}
