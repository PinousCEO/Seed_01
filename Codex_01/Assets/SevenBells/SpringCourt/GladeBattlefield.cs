using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class GladeBattlefield : MonoBehaviour
    {
        public SevenBellsGame game;
        public Camera lens;
        public RawImage viewport;
        public GameObject[] heroes, enemyPrefabs;
        public Transform pieces;
        public ParticleSystem sparks;
        public Text hpTemplate, hitCount;
        public MeshRenderer[] groundCells;
        public Transform garden;
        public Texture2D[] regionalFields;
        public JrpgBattleArt chapterArt;
        public int Shots {get; private set;}
        public int Contacts {get; private set;}
        public int Advances {get; private set;}
        public int ActiveCasts {get; private set;}

        static readonly Color[] Colors = {new Color(1,.44f,.19f),new Color(.33f,.95f,1),new Color(.93f,.46f,1),new Color(.35f,.94f,.44f),new Color(1,.82f,.33f)};
        float breachDistance = 1.1f;
        Vector3 GatePoint(int lane) => CellPoint(lane) - (CellPoint(lane + BellBattle.Columns) - CellPoint(lane)) * breachDistance;
        Vector3 GateCenter => (GatePoint(0)+GatePoint(BellBattle.Columns-1))*.5f;
        readonly Dictionary<Foe,Actor> actors = new Dictionary<Foe,Actor>();
        readonly List<Foe> removedFoes = new List<Foe>();
        readonly List<Actor> departing = new List<Actor>();
        readonly HashSet<int> landingTiles = new HashSet<int>();
        MaterialPropertyBlock tileProperties;
        public RegionalCourtFloor floor;
        public Battlefield3D field3d;
        BellBattle observed;
        MaterialPropertyBlock figureTint;
        static readonly int HitFlash=Shader.PropertyToID("_HitFlash"),Vanishing=Shader.PropertyToID("_Vanishing");
        static readonly int Glow = Shader.PropertyToID("_StepGlow");
        BellBattle Battle => game.Battle;
        SpellVfx vfx;
        SpellVfx Vfx
        {
            get
            {
                if(vfx)return vfx;
                vfx=SpellVfx.Create(lens, field3d.glowAdd, groundCells[0].gameObject.layer, transform);
                vfx.Spells.Tile=CellWidth;
                var art=vfx.Spells.Art;
                if(art!=null){
                    art.Row=CellPoint(BellBattle.Columns)-CellPoint(0);
                    art.Col=CellPoint(1)-CellPoint(0);
                    art.BackLine=CellPoint(BellBattle.BackRow*BellBattle.Columns);
                }
                return vfx;
            }
        }
        sealed class Actor
        {
            public Foe foe;
            public GuildPostcardGraphic intent,heart;
            public Image counter;
            public Transform root, sculpt;
            public Renderer ink;
            public GuardianRig rig;
            public Quaternion restRotation;
            public Vector3 restPosition;
            public Slider hp;
            public RectTransform chip;
            public float chipValue,chipHold;
            public Vector3 start, end;
            public float travel, duration, pulse, age, phase;
            public bool breaching;
        }
        void Start(){Fit();}
        Vector2 fittedSize;
        RawImage fittedView;
        float fittedPitch;
        bool fittedGuardian;
        void Fit()
        {
            var up = lens.transform.up;
            var rowStep = CellPoint(BellBattle.Columns) - CellPoint(0);
            float rowHeight = Vector3.Dot(rowStep, up);
            float columnWidth = Vector3.Dot(CellPoint(1) - CellPoint(0), lens.transform.right);
            float pitch = game.hud.FitBoards(rowHeight / columnWidth);
            var view = viewport;
            var rect = view.rectTransform.rect;
            if (rect.width < 1 || rect.height < 1 || pitch <= 0) return;
            bool guardianFight = observed != null && observed.Region > 0 && observed.Dungeon == 0 && observed.FinalRound;
            if (rect.size == fittedSize && fittedView == view && fittedPitch == pitch && fittedGuardian == guardianFight) return;
            fittedGuardian = guardianFight;
            fittedSize = rect.size;
            fittedView = view;
            fittedPitch = pitch;
            float gridHeight = rowHeight * BellBattle.Rows;
            // The scenery extends behind the floating title. Keep the back row below its text.
            float fieldSpace = Mathf.Max(1f, rect.height - game.hud.HeaderDepth - view.rectTransform.offsetMax.y);
            float pixelsPerUnit = Mathf.Min(pitch / columnWidth, fieldSpace / (gridHeight + rowHeight * (guardianFight ? 1.72f : .7f)));
            lens.aspect = rect.width / rect.height;
            float height = rect.height / pixelsPerUnit;
            lens.orthographicSize = height * .5f;
            float spare = fieldSpace - gridHeight * pixelsPerUnit;
            float bottom = guardianFight ? Mathf.Min(20f, spare * .25f) : Mathf.Min(56f, spare * .5f);
            breachDistance = Mathf.Clamp(.5f + (bottom - 6f) / (rowHeight * pixelsPerUnit), .5f, 1.1f);
            var frontCenter = (CellPoint(0) + CellPoint(BellBattle.Columns - 1) - rowStep) * .5f;
            var relative = frontCenter - lens.transform.position;
            lens.transform.position += lens.transform.right * Vector3.Dot(relative, lens.transform.right)
                + up * (Vector3.Dot(relative, up) + height * .5f - bottom / pixelsPerUnit);
            garden.localScale = new Vector3(height * lens.aspect, height, 1);
            if(field3d)field3d.FrameWorkshopCourt();
        }
        Vector3 CellPoint(int cell) => groundCells[cell].transform.position;
        // 큰 몬스터는 차지한 칸들의 가운데에 섭니다.
        Vector3 FoePoint(Foe f) => f.size<=1 ? CellPoint(f.Cell) : (CellPoint(f.Cell)+CellPoint(f.Cell+(f.size-1)*(BellBattle.Columns+1)))*.5f;
        Vector3 EntryPoint(int cell)
        {
            var rowStep = CellPoint(BellBattle.Columns) - CellPoint(0);
            float lead = cell / BellBattle.Columns == BellBattle.BackRow ? .22f : 1f;
            return CellPoint(cell) + rowStep * lead;
        }
        static void Remove(Actor actor){Destroy(actor.hp.gameObject);Destroy(actor.root.gameObject);}
        LaneSignals signals;
        internal void ShowIntents(Foe target,bool show)
        {
            if(observed==null)return;
            if(!signals){
                signals=UiKit.Rect("LaneSignals",viewport.transform).gameObject.AddComponent<LaneSignals>();
                UiKit.Fill(signals.rectTransform);signals.raycastTarget=false;
                signals.transform.SetAsFirstSibling();
            }
            signals.Bind(this,observed,show);
            foreach(var pair in actors){
                var symbol=pair.Value.intent;
                symbol.enabled=show;
                if(pair.Value.counter){
                    var badge=pair.Value.counter;
                    int element=show && observed.FeaturedFoe==pair.Key?observed.CounterColor:-1;
                    badge.transform.parent.gameObject.SetActive(element>=0);
                    if(element>=0)badge.sprite=WatermillArt.Rune(element);
                }
                if(pair.Value.heart){
                    var mark=pair.Value.heart;
                    mark.enabled=show && observed.FeaturedFoe==pair.Key;
                    if(mark.enabled){
                        float lane=(observed.HeartLane-pair.Key.x+.5f)/pair.Key.size;
                        mark.rectTransform.anchorMin=mark.rectTransform.anchorMax=new Vector2(lane,.5f);
                    }
                }
                if(!show)continue;
                var intent=observed.NextIntent(pair.Key);
                symbol.enabled=target==pair.Key || intent!=Intent.Walk;
                symbol.Mark(10+(int)intent,target==pair.Key);
                symbol.rectTransform.localScale=Vector3.one*(target==pair.Key?1.32f:1);
            }
        }
        void ClearActors()
        {
            foreach(var actor in actors.Values)Remove(actor);
            foreach(var actor in departing)Remove(actor);
            departing.Clear();actors.Clear();
        }
        public void Deploy(BellBattle battle)
        {
            GuildMusic.Room(battle,game.Festival.Active);
            // Made here, not at the first cast, so the art sheets load before the fight starts.
            Vfx.Spells.ClearAfterglow();
            ClearStarterAugments();
            ClearStandingStates();
            if(observed!=battle)
            {
                HideCompanionAssist();lastAssistTurn=-10;assistIndex=0;lastPetSoundTurn=-1;offscreenPetIndex=0;
                foreach(int hero in battle.Party)
                {
                    WeaponSpellSound.Spell(RaidCodex.Starter(hero)).Warm();
                    WeaponSpellSound.Essence(hero).Warm();
                }
            }
            if(observed!=null)observed.FoeStruck-=OnStrike;
            viewport.gameObject.SetActive(true);
            observed=battle;observed.FoeStruck+=OnStrike;
            var picture=new MaterialPropertyBlock();picture.SetTexture("_MainTex",regionalFields[battle.Scenery]);picture.SetTexture("_BaseMap",regionalFields[battle.Scenery]);
            garden.GetComponent<MeshRenderer>().SetPropertyBlock(picture);
            chapterArt.SetRoster(battle.Scenery);
            int props=battle.Workshop?.Route.Mode ?? (battle.InBelfry?Battlefield3D.BelfryProps:battle.Dungeon==1?Battlefield3D.VaultProps:Battlefield3D.NoProps);
            if(field3d){field3d.Build(battle.Scenery,battle.Night,props,battle.Dungeon);field3d.SkinHud(game);}
            if(tileProperties==null)tileProperties=new MaterialPropertyBlock();
            floor.Show(battle.Scenery);
            game.skillPanel.Bind(battle);
            game.gateHealth.Bind(battle);
            ClearReadouts();ClearActors();
            hitCount.enabled=false;RefreshActors();
            IntroduceBoss(battle);
        }
        Actor Create(Foe f)
        {
            var root=Instantiate(enemyPrefabs[f.kind],pieces).transform;
            if(chapterArt)chapterArt.DressEnemy(root,f.kind,f.species/5);
            root.name="Monster"+f.species;var end=FoePoint(f);
            var begin=EntryPoint(f.Cell)+(end-CellPoint(f.Cell));
            var hp=MonsterHealth(f,out var chip);
            var actor=new Actor{foe=f,root=root,sculpt=root.GetChild(0),hp=hp,chip=chip,chipValue=(float)f.hp/f.maxHp,start=begin,end=end,duration=.48f,phase=.81f*f.x+.48f*f.y};
            actor.intent=GuildPostcardGraphic.Make("EnemyIntent",hp.transform,GuildPostcardGraphic.Print.Tactic);
            if(observed.MovingHeart && f==observed.FeaturedFoe){
                actor.heart=GuildPostcardGraphic.Make("VulnerableLane",hp.transform,GuildPostcardGraphic.Print.Tactic);
                actor.heart.Mark(5,true);
                actor.heart.rectTransform.sizeDelta=Vector2.one*29;
                actor.heart.rectTransform.anchoredPosition=Vector2.zero;
                actor.heart.enabled=false;
            }
            if(f==observed.FeaturedFoe){
                var badgeRing=GuildPostcard.Plate(hp.transform,"Interrupt",13,0,37,37,GuildPostcard.Night,1);
                actor.counter=GuildPostcard.Badge(badgeRing,null,0,0,32,.5f,"CounterRune");
                actor.counter.enabled=true;badgeRing.gameObject.SetActive(false);
            }
            var badge=actor.intent.rectTransform;
            badge.anchorMin=badge.anchorMax=new Vector2(0,.5f);
            badge.sizeDelta=Vector2.one*26;badge.anchoredPosition=Vector2.left*9;
            actor.ink=actor.sculpt.GetComponentInChildren<MeshRenderer>(true);
            root.position=begin;actors.Add(f,actor);
            if(f.size>1)root.localScale*=1.8f; // 3D 모델이 없는 지역의 그림도 크게
            float body=f.size>1?2.1f:f.kind>=3?1.12f:1f;
            if(field3d)field3d.Shadow(root,body*1.05f);
            var model=field3d?field3d.Sculpt(f.species,actor.sculpt,body,observed.FeaturedFoe==f):null;
            if(model){actor.ink.enabled=false;actor.ink=model;actor.rig=model.GetComponent<GuardianRig>();model.transform.position=root.position+Vector3.up*.005f;}
            actor.restRotation=actor.ink.transform.localRotation;actor.restPosition=actor.ink.transform.localPosition;
            return actor;
        }
        Slider MonsterHealth(Foe foe,out RectTransform chip){
            var root=new GameObject("MonsterHealth"+foe.species,typeof(RectTransform),typeof(Slider));
            var rect=(RectTransform)root.transform;rect.SetParent(viewport.transform,false);rect.sizeDelta=new Vector2(foe.size>1?130:foe.kind==3?71:49,foe.size>1?13:foe.kind==3?10:7);
            RectTransform Layer(Transform parent,string label,Color color,float inset){
                var g=new GameObject(label,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));var r=(RectTransform)g.transform;r.SetParent(parent,false);
                r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.one*inset;r.offsetMax=-Vector2.one*inset;
                var image=g.GetComponent<Image>();image.sprite=UiKit.Rounded(4);image.type=Image.Type.Sliced;image.color=color;image.raycastTarget=false;return r;
            }
            Layer(rect,"InkOutline",new Color32(25,22,35,248),0);
            var track=Layer(rect,"HealthTrack",new Color32(99,54,66,245),1.5f);
            chip=Layer(track,"DamageTrail",new Color32(255,222,159,255),0);
            var fill=Layer(track,"RemainingHealth",foe.kind==3?new Color32(255,176,71,255):new Color32(249,104,113,255),0);
            var slider=root.GetComponent<Slider>();slider.transition=Selectable.Transition.None;slider.navigation=new Navigation{mode=Navigation.Mode.None};
            slider.fillRect=fill;slider.interactable=false;slider.maxValue=foe.maxHp;slider.value=foe.hp;return slider;
        }
        void OnDestroy()
        {
            DisposeTreasure();
            if(observed!=null)observed.FoeStruck-=OnStrike;
            if(impactGrid)Destroy(impactGrid);
            if(impactInk)Destroy(impactInk);
            augmentInk?.Dispose();
        }
        void Tint(Actor a,float hit,float fade)
        {
            if(figureTint==null)figureTint=new MaterialPropertyBlock();
            figureTint.Clear();figureTint.SetFloat(HitFlash,hit);figureTint.SetFloat(Vanishing,fade);
            a.ink.SetPropertyBlock(figureTint);
        }
        void OnStrike(Foe foe,int element)
        {
            actors.TryGetValue(foe,out var a);
            ShowDamage(foe,element,a);
            if(a==null)return;
            if(foe.lastHpLoss>0)a.chipHold=.36f;
            else if(foe.lastAbsorbed>0)Vfx.Guard(a.ink.bounds.center);
            a.pulse=1;Tint(a,.47f,0);
            if(a.rig)a.rig.Hit();
            if(foe.hp<=0)
            {
                actors.Remove(foe);a.hp.gameObject.SetActive(false);a.start=a.root.position;a.age=0;departing.Add(a);
                Vfx.Defeat(a.start,element>=0?element:4,foe.kind==3);
                game.gemFx.PlayCue(CombatCue.Defeat);
            }
            else
            {
                UpdateHealth(a);
                if (foe.lastAbsorbed > 0 && foe.lastHpLoss == 0) game.gemFx.ArmorContact();
                // Fireball already plays its own impact when the projectile reaches the target.
                else if (foe.lastHpLoss > 0 && foe.lastBaseSpellId != 0) game.gemFx.PlayCue(CombatCue.Hit);
            }
        }
        void UpdateHealth(Actor a)
        {
            var f=a.foe;
            a.hp.value=f.hp;
        }
        void RefreshActors()
        {
            removedFoes.Clear();
            foreach (var foe in actors.Keys)
                if (!Battle.foes.Contains(foe)) removedFoes.Add(foe);
            foreach (var foe in removedFoes) {
                var a=actors[foe];actors.Remove(foe);a.hp.gameObject.SetActive(false);a.start=a.root.position;a.age=0;departing.Add(a);
            }
            foreach(var f in Battle.foes){
                if(!actors.TryGetValue(f,out var a))a=Create(f);
                var dest=FoePoint(f);
                if((a.end-dest).sqrMagnitude>.001f){a.start=a.root.position;a.end=dest;a.travel=0;a.duration=.48f;}
                UpdateHealth(a);
            }
        }
        void Update()
        {
            Fit();float dt=Time.deltaTime,now=Time.time;
            DrawStarterAugments();
            DrawLastingStates();
            foreach(var a in actors.Values){
                if(a.breaching)continue;
                float health=(float)a.foe.hp/a.foe.maxHp;
                a.chipHold=Mathf.Max(0,a.chipHold-dt);
                if(a.chipValue<health)a.chipValue=health;
                if(a.chipHold==0)a.chipValue=Mathf.MoveTowards(a.chipValue,health,dt*1.35f);
                a.chip.anchorMax=new Vector2(a.chipValue,1);
                a.travel=Mathf.Min(1,a.travel+dt/a.duration);
                a.root.position=TravelPosition(a,a.travel);
                if(a.rig)a.rig.Step(a.travel);
                else a.sculpt.localPosition=Vector3.up*(.013f*Mathf.Sin(now*2+a.phase));
                if(a.pulse>0){a.pulse=Mathf.MoveTowards(a.pulse,0,dt*4.5f);Tint(a,.47f*Mathf.SmoothStep(0,1,(a.pulse-.52f)/.48f),0);}
                var point=lens.WorldToViewportPoint(a.root.position-lens.transform.up*(a.foe.size>1?1.0f:.32f));
                var label=(RectTransform)a.hp.transform;label.anchorMin=label.anchorMax=new Vector2(point.x,point.y);label.anchoredPosition=Vector2.zero;
                a.hp.gameObject.SetActive(point.y<.99f);
            }
            DrawStandingStates();
            TickReadouts(dt);
            for(int i=departing.Count-1;i>=0;i--){
                var a=departing[i];bool slain=a.foe.hp<=0;a.age+=dt/(slain?(a.foe.size>1?.72f:.47f):AttackTravelTime);
                if(a.age>=1){Remove(a);departing.RemoveAt(i);continue;}
                if(!slain)
                {
                    float dash=EaseRush(a.age);
                    a.root.position=Vector3.LerpUnclamped(a.start,GatePoint(a.foe.x),dash);
                    if(a.rig)a.rig.Step(dash);
                    a.sculpt.localScale=Vector3.one*(1-.43f*Mathf.SmoothStep(0,1,(a.age-.77f)/.23f));
                    continue;
                }
                if(a.rig)a.rig.Fold(a.age);
                float exit=Mathf.SmoothStep(0,1,(a.age-.24f)/.76f);
                a.root.position=a.start+Vector3.down*(.13f*exit);
                a.sculpt.localRotation=Quaternion.Euler(0,0,(a.foe.x%2==0?1:-1)*9*exit);
                Tint(a,.51f*Mathf.Clamp01(1-a.age*4),exit);
            }
        }
        void Burst(Vector3 point,Color tint,int count)
        {
            var emission=new ParticleSystem.EmitParams{position=point,startColor=tint};
            sparks.Emit(emission,count);
        }
        readonly SemaphoreSlim ruleOrder = new SemaphoreSlim(1, 1);
        async Task InOrder(System.Func<Task> resolve)
        {
            await ruleOrder.WaitAsync();
            try { await resolve(); }
            finally { ruleOrder.Release(); }
        }

        Task Impact(Foe target,RuneMatch m,List<Foe> hits)
        {
            if(target==null || !actors.TryGetValue(target,out var a) || target.hp<=0)return Task.CompletedTask;
            bool first=!hits.Contains(target);
            if(first)hits.Add(target);
            if(first)Burst(a.ink.bounds.center,Colors[m.color],3);
            a.pulse=1;Contacts++;
            return InOrder(() => Battle.SpellContact(target,m));
        }
        internal Task ReleaseHeroSpell(int hero,int[] cells,int fallback,CancellationToken token,System.Func<int,Task> contact)
        {
            return PlayWeaponCast(RaidCodex.Element(hero),HeroWeave.All[hero].Form,cells,fallback,1.22f,token,WeaponSpellSound.Essence(hero),contact);
        }

        static Vector3 TravelPosition(Actor actor,float progress) =>
            Vector3.Lerp(actor.start,actor.end,Mathf.SmoothStep(0,1,progress));

        Vector3 SpellTarget(int cell,float secondsToImpact)
        {
            var foe=Battle.foes.Find(f=>f.Cell==cell);
            if(foe==null || !actors.TryGetValue(foe,out var actor))return CellPoint(cell);
            if(actor.breaching || actor.travel>=1 || actor.duration<=0)return actor.root.position;
            return TravelPosition(actor,actor.travel+secondsToImpact/actor.duration);
        }

        internal Task PlayWorldSpell(int element,int form,int[] cells,int fallback,float size,CancellationToken token,System.Func<int,Task> contact=null)
        {
            var sound = form < 0 ? default : WeaponSpellSound.Spell(element * 10 + form);
            return PlayWeaponCast(element,form,cells,fallback,size,token,sound,contact);
        }

        // How each of the fifty spells leaves the gate.
        //   Fan     a volley, side by side
        //   Single  one cast at one target
        //   Chain   each link springs from where the last one landed
        //   Burst   the first lands and the rest follow out of it
        //   Rain    each falls on its own, a beat after the last
        //   Fork    the first lands and splits
        //   Sweep   one picture over real tiles (see Sweep)
        enum Launch {Fan,Single,Chain,Burst,Rain,Fork,Sweep}
        static class Casting
        {
            const Launch F=Launch.Fan,S=Launch.Single,C=Launch.Chain,B=Launch.Burst,N=Launch.Rain,K=Launch.Fork,W=Launch.Sweep;
            // In RaidCodex.SpellNames order.
            internal static readonly Launch[] Modes={
                F,S,B,W,B,S,S,W,W,B,    // fire
                F,F,S,W,W,N,S,W,W,B,    // ice
                C,K,S,W,N,C,S,S,C,N,    // lightning
                F,S,S,S,S,S,W,W,B,B,    // nature
                F,S,S,S,S,N,C,S,S,B};   // light
            // Seconds from the cast to its first contact.
            internal static readonly float[] Travels={
                .265f,.44f,.5f,.2f,.24f,.26f,.32f,.12f,.26f,.34f,
                .265f,.24f,.3f,.2f,.1f,.3f,.32f,.2f,.1f,.34f,
                .2f,.2f,.37f,.2f,.16f,.24f,.45f,.2f,.2f,.3f,
                .265f,.34f,.26f,.36f,.3f,.26f,.3f,.22f,.22f,.34f,
                .265f,.26f,.37f,.2f,.3f,.3f,.2f,.27f,.24f,.34f};
        }

        async Task PlayWeaponCast(int element,int form,int[] cells,int fallback,float size,CancellationToken token,WeaponSpellSound sound,System.Func<int,Task> contact=null)
        {
            while(game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
            // An augment's missiles are plain bolts of their school, with no spell of their own.
            int id=form<0?-1:element*10+form;
            if(cells.Length==0)
            {
                if(id==47)
                {
                    Vfx.Spells.Cast(element,10,GateCenter,GateCenter,size,0,0,true);
                    sound.Contact(fallback);
                }
                if(contact!=null)await contact(-1);
                return;
            }
            int first=cells[0];
            sound.Launch(first);
            var art=Vfx.Spells.Art;
            var mode=id<0?Launch.Fan:Casting.Modes[id];
            if(mode==Launch.Sweep)
            {
                if(art!=null){await Sweep(art,id,cells,size,token,sound,contact);return;}
                mode=Launch.Fan;
            }
            float tile=CellWidth,baseTravel=id<0?.24f:Casting.Travels[id];
            Vector3 right=lens.transform.right,up=lens.transform.up;
            var gate=GatePoint(first%BellBattle.Columns);
            bool body=ClassicVfx.StrikesBody(id);
            Vector3 Aim(int cell,float after)
            {
                if(id==1)return CellPoint(cell); // The bottle breaks on the same tile the three embers leave from.
                var dest=SpellTarget(cell,after);
                if(!body)return dest;
                var foe=Battle.foes.Find(f=>f.Cell==cell);
                if(foe!=null && actors.TryGetValue(foe,out var target))
                    dest+=Vector3.up*Mathf.Clamp(target.ink.bounds.center.y-target.root.position.y,.18f,.85f);
                return dest;
            }
            // 썬더스톰: the cloud is there before its first stroke, and stays for as long as the storm does.
            if(id==29 && art!=null){art.StormAt=StormPoint();stormHold=baseTravel+1f;}
            var lead=Aim(first,baseTravel);
            var previous=gate;
            int previousCell=-1;
            float lastHit=0;
            var sequence=new (WorldSpell shot,uint version)[cells.Length];
            for(int i=0;i<cells.Length;i++)
            {
                int cell=cells[i];
                Vector3 start=gate,end=i==0?lead:Aim(cell,baseTravel);
                float delay=0,travel=baseTravel,scale=size;
                switch(mode)
                {
                    case Launch.Fan:
                        if(id==11)
                        {
                            // 얼음 족쇄: stagger the two locks.
                            start=GatePoint(cell%BellBattle.Columns);delay=i*.09f;
                            if(i>0)scale*=.91f;
                            break;
                        }
                        if(cells.Length>1)
                        {
                            float progress=i/(cells.Length-1f);
                            delay=progress*.144f;
                            start+=right*((progress-.5f)*.90f);
                        }
                        if(i>0)scale*=id<0?.62f:.83f;
                        break;
                    case Launch.Chain:
                    {
                        if(i==0)break;
                        delay=lastHit;
                        scale*=id==20?.83f:.9f;
                        bool again=cell==previousCell;
                        float reach;
                        if(id==20)
                        {
                            // 라이트닝 볼트 hops on from where it landed. Striking the same one twice running, the next bolt leaves the gate again.
                            start=again?gate+right*(((i&1)==0?.3f:-.3f)*tile):previous;
                            reach=(end-start).magnitude/tile;
                            travel=again?.085f:Mathf.Clamp(reach*.038f,.085f,.19f);
                            break;
                        }
                        if(again && id==28 && art!=null){
                            travel=.12f;
                            start=art.VoltTurn(form,previous,cell,i,tile,scale,ref delay,ref travel);
                            break;
                        }
                        start=again?previous+up*(tile*1.15f)+right*((i&1)==0?tile*.7f:-tile*.7f):previous;
                        reach=(end-start).magnitude/tile;
                        travel=id==25?Mathf.Clamp(reach*.038f,.085f,.19f):Mathf.Clamp(reach*(id==28?.05f:.045f),.12f,.26f);
                        break;
                    }
                    case Launch.Burst:
                        if(i==0)
                        {
                            // 블리자드: the wind crosses the whole field, whichever lane its first target stands in.
                            if(id==19)start=(GatePoint(BellBattle.Columns/2-1)+GatePoint(BellBattle.Columns/2))*.5f;
                            break;
                        }
                        // 꽃잎 폭풍 reaches each of them as its spiral opens that far; the others follow the blast out.
                        delay=Mathf.Max(lastHit-travel,id==38?Vector3.ProjectOnPlane(end-lead,lens.transform.forward).magnitude/(ClassicVfx.PetalSpeed*tile):
                            .026f*Mathf.Min(5,(end-lead).magnitude));
                        start=lead;
                        scale*=.62f;
                        break;
                    case Launch.Rain:
                        delay=i*(id==15?.07f:id==45?.08f:id==24?.17f:.2f);
                        break;
                    case Launch.Fork:
                        if(i==0)break;
                        // The branches leave the first one in the instant the bolt lands. With no one else to seek they turn back on it.
                        delay=baseTravel;travel=.07f;
                        scale*=.8f;
                        start=lead;
                        if(cell==first)
                            start=art!=null?art.VoltTurn(form,lead,cell,i,tile,scale,ref delay,ref travel)
                                :lead+up*(tile*.8f)+right*((i&1)==0?tile*.95f:-tile*.95f);
                        break;
                    default:
                        if(i>0)delay=lastHit;
                        break;
                }
                if(i>0)end=Aim(cell,delay+travel);
                var cast=Vfx.Spells.Cast(element,form,start,end,scale,delay,travel,i==0);
                sequence[i]=(cast,cast.CastNumber);
                lastHit=delay+travel;
                previous=end;previousCell=cell;
            }
            // Damage is resolved in deterministic targeting order. Latch the
            // cast number because a released projectile can already be reused.
            for(int i=0;i<sequence.Length;i++)
            {
                var hit=sequence[i];
                while(!hit.shot.Landed(hit.version) || game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
                if(i==0){
                    sound.Contact(first);
                    // 신성 보호막: the shield comes to stand at the gate.
                    if(id==47)Vfx.Spells.Cast(element,10,GateCenter,GateCenter,size,0,0,true);
                }
                if(contact!=null)await contact(i);
            }
        }

        // The spells that cover ground. Each is one picture over real tiles, and every target is struck as the picture reaches it.
        async Task Sweep(ClassicVfx art,int id,int[] cells,float size,CancellationToken token,WeaponSpellSound sound,System.Func<int,Task> contact)
        {
            const int columns=BellBattle.Columns,back=BellBattle.BackRow;
            int element=id/10,form=id%10,first=cells[0],x=first%columns,y=first/columns;
            float tile=CellWidth,T=Casting.Travels[id];
            Vector3 origin=CellPoint(0),col=CellPoint(1)-origin,row=CellPoint(columns)-origin;
            Vector3 Point(float tx,float ty)=>origin+col*tx+row*ty;
            // Where something stands, in columns and rows; a big monster stands between tiles.
            float Across(Vector3 p)=>Vector3.Dot(p-origin,col)/col.sqrMagnitude;
            float Away(Vector3 p)=>Vector3.Dot(p-origin,row)/row.sqrMagnitude;
            int Size(int cell){var foe=Battle.foes.Find(f=>f.Cell==cell);return foe!=null?foe.size:1;}
            int span=Size(first);
            // The rules choose the anchor column/row of a large foe. Only its impact burst belongs at its centre.
            var at=span>1 && id is 13 or 18 or 23 ? CellPoint(first) : SpellTarget(first,T);
            float ax=Across(at),ay=Away(at),gateRow=Away(GatePoint(x));
            // The gate straight below the first target, and the far end of its lane.
            Vector3 gate=Point(ax,gateRow),far=Point(ax,back+.5f);
            var spots=new Vector3[cells.Length];
            for(int i=0;i<cells.Length;i++)spots[i]=i==0?at:SpellTarget(cells[i],T);
            var when=new float[cells.Length];
            Vector3[] pts;
            switch(id)
            {
                case 3:{    // 화염 방사: up the lane to the first, then the fan of tiles behind it
                    int behind=y+span;
                    pts=behind>back?new[]{at,at}:new[]{Point(Mathf.Max(0,x-1),behind),Point(Mathf.Min(columns-1,x+span),behind)};
                    for(int i=0;i<when.Length;i++)when[i]=i==0?T:T+ClassicVfx.FanSpread;
                    break;}
                case 7:     // 불의 장막: drawn across the whole front row, from its first tile to its last
                    pts=new[]{Point(0,y),Point(columns-1,y)};
                    for(int i=0;i<when.Length;i++)when[i]=(Across(spots[i])+.5f)/ClassicVfx.CurtainSpeed+.05f;
                    break;
                case 8:{    // 불바다: the block of tiles round the first
                    var block=new List<Vector3>();
                    for(int ty=Mathf.Max(0,y-1);ty<=Mathf.Min(back,y+span);ty++)
                    for(int tx=Mathf.Max(0,x-1);tx<=Mathf.Min(columns-1,x+span);tx++)block.Add(Point(tx,ty));
                    pts=block.ToArray();
                    for(int i=0;i<when.Length;i++)when[i]=i==0?T:T+ClassicVfx.SeaStep;
                    break;}
                case 13:{   // 얼음 창: down the whole lane, through the first and on to the far end
                    pts=new[]{far};
                    float near=Mathf.Max(.01f,ay-gateRow),beyond=back+.5f-ay;
                    float rest=beyond*row.magnitude>.4f*tile?Mathf.Clamp(beyond*row.magnitude/(16f*tile),.05f,.3f):0;
                    for(int i=0;i<when.Length;i++)
                    {
                        float d=Away(spots[i])-gateRow;
                        when[i]=d<=near?T*Mathf.Clamp01(d/near):T+rest*Mathf.Clamp01((d-near)/Mathf.Max(.01f,beyond));
                    }
                    break;}
                case 14:{   // 서리 고리: out from the middle of the gate over the first two rows that anyone stands in
                    gate=(GatePoint(0)+GatePoint(columns-1))*.5f;
                    int next=Mathf.Min(back,y+1);
                    pts=new[]{Point(0,y),Point(columns-1,y),Point(0,next),Point(columns-1,next)};
                    for(int i=0;i<when.Length;i++)when[i]=Mathf.Max(0,Away(spots[i])-gateRow)/ClassicVfx.RingSpeed;
                    break;}
                case 17:    // 빙벽: driven up through the whole front row, slab after slab
                    pts=new[]{Point(0,y),Point(columns-1,y)};
                    for(int i=0;i<when.Length;i++)when[i]=T+Mathf.Max(0,Across(spots[i]))*ClassicVfx.WallStep;
                    break;
                case 18:    // 눈사태: up the lane from the gate to its far end
                    pts=new[]{far};
                    for(int i=0;i<when.Length;i++)when[i]=Mathf.Max(0,Away(spots[i])-gateRow)/ClassicVfx.SlideSpeed;
                    break;
                case 23:    // 전도: from the first, along its whole row and its whole lane
                    pts=new[]{Point(-.5f,ay),Point(columns-.5f,ay),Point(ax,-.5f),far};
                    for(int i=0;i<when.Length;i++){
                        var offset=spots[i]-at;
                        // A 2x2 target's centre may be to the side of the current's actual path.
                        var along=(cells[i]%columns<=x && x<cells[i]%columns+Size(cells[i]))?row:col;
                        when[i]=T+Vector3.Project(offset,along).magnitude/(ClassicVfx.CurrentSpeed*tile);
                    }
                    break;
                case 36:{   // 독 구름: bursts over the first and rolls both ways along the back row that anyone stands in
                    int last=0;
                    foreach(int cell in cells)last=Mathf.Max(last,cell/columns+Size(cell)-1);
                    at=Point(ax,last);
                    pts=new[]{Point(0,last),Point(columns-1,last)};
                    for(int i=0;i<when.Length;i++)when[i]=T+Mathf.Abs(Across(spots[i])-ax)/ClassicVfx.MiasmaSpeed;
                    break;}
                default:    // 가시 울타리: a whip at the nearest, and a hedge along the row in front of the gate
                    pts=new[]{Point(-.5f,0),Point(columns-.5f,0)};
                    for(int i=0;i<when.Length;i++)when[i]=T;
                    break;
            }
            art.Sweep(id,gate,at,pts,tile,T);
            var order=BellBattle.LaneOrder(id,cells);
            var timers=new (WorldSpell shot,uint version)[cells.Length];
            for(int i=0;i<cells.Length;i++)
            {
                var timer=Vfx.Spells.Timer(spots[i],when[i]);
                timers[i]=(timer,timer.CastNumber);
            }
            for(int j=0;j<timers.Length;j++)
            {
                int i=order==null?j:order[j];
                var hit=timers[i];
                while(!hit.shot.Landed(hit.version) || game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
                if(j==0)sound.Contact(cells[i]);
                var spot=SpellTarget(cells[i],0);
                Vfx.Spells.Cast(element,form,spot,spot,size*(i==0?.77f:.52f),0,0,i==0);
                if(contact!=null)await contact(i);
            }
        }

        public void Cast(List<RuneMatch> matches)
        {
            // Read the board state for the whole cascade before its first shot can kill a target or heal the gate.
            foreach(var match in matches)Battle.CaptureAugmentConditions(match);
            if(game.RankedRun && matches.Count>1)StartCoroutine(SendScored(matches));
            else foreach(var match in matches)StartCoroutine(Send(match));
        }
        IEnumerator SendScored(List<RuneMatch> groups)
        {
            ActiveCasts++;
            try{foreach(var match in groups)yield return Send(match);}
            finally{ActiveCasts--;}
        }
        IEnumerator Send(RuneMatch m)
        {
            ActiveCasts++;
            int lane=BellBattle.LaneForRune(m.origin);
            var target=Battle.VolleyTarget(m);
            var hits=new List<Foe>();
            int echoes=m.cells.Count(i=>Battle.board.runes[i].engraved);
            if(target!=null){
                int amount=m.cells.Count+echoes;
                var bolts=new WorldSpell[amount];
                Vector3 origin=GatePoint(lane)+lens.transform.up*.18f;
                for(int i=0;i<amount;i++){bolts[i]=Vfx.Spells.Missile(m.color,.78f);Shots++;}
                float launchTime=m.color switch {0=>.27f,1=>.20f,2=>.14f,3=>.30f,_=>.23f};
                float flight=launchTime+Mathf.Clamp01((target.y+1f)/BellBattle.Rows)*.08f;
                int flying = amount;
                for(float elapsed=0;flying>0;elapsed+=Time.deltaTime){
                    for(int i=0;i<amount;i++){
                        var bolt=bolts[i];if(bolt==null)continue;
                        while(game.skillPanel.Busy || game.hud.IsPaused)yield return null;
                        if(target.hp<=0)target=Battle.VolleyTarget(m)??target;
                        var end=actors.TryGetValue(target,out var a)?a.ink.bounds.center:FoePoint(target);
                        float t=Mathf.Clamp01(elapsed/(flight+i*.022f));
                        bolt.Volley(origin,end,t,(i-(amount-1)*.5f)*.42f);
                        if(t>=1){
                            Vfx.Spells.Release(bolt);bolts[i]=null;flying--;
                            Vfx.Spells.Art?.Splash(m.color,end,CellWidth);
                            var hit=Impact(target,m,hits);
                            if(!hit.IsCompleted)yield return SevenBellsGame.WaitForRule(hit);
                            else hit.GetAwaiter().GetResult();
                            RefreshActors();
                        }
                    }
                    yield return null;
                }
            }
            yield return SevenBellsGame.WaitForRule(InOrder(() => Battle.FinishVolley(m,hits,false)));
            RefreshActors();ActiveCasts--;
        }
        public IEnumerator Advance()
        {
            Advances++;RefreshActors();
            ShowCompanionAssist();
            landingTiles.Clear();
            foreach(var step in Battle.enemyActions)
                if(step.action==BellBattle.ActionKind.Move)landingTiles.Add(step.to);


            var attacks=Battle.enemyActions.Where(a=>a.action==BellBattle.ActionKind.Attack).ToArray();
            var techniques=Battle.enemyActions.Where(a=>a.action==BellBattle.ActionKind.Technique).Select(a=>a.source).ToArray();
            foreach(var foe in techniques)
                if(actors.TryGetValue(foe,out var caster))
                {
                    if(caster.rig)caster.rig.Cast(true);
                    var technique=BossTechnique.For(Battle.BossRegion,Battle.FinalRound,Battle.Dungeon);
                    GameSfx.Play(technique.SoundKey, .83f, priority: 60);
                    int rgb=technique.Tint;
                    var tint=rgb==0 ? new Color32(255,204,118,255) : new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                    Vfx.CastCrown(caster.root.position,tint,foe.size*.58f);
                }
            foreach(var step in attacks){
                if(step.source!=null && actors.TryGetValue(step.source,out var striker) && striker.rig && !techniques.Contains(step.source))
                    striker.rig.Cast(false);
                if(step.source!=null && actors.TryGetValue(step.source,out var attacker)){
                    if(step.ranged)StartCoroutine(GateShot(attacker,step.from,techniques.Contains(step.source)));
                    else if(step.kind==3)StartCoroutine(CrossGate(attacker,step.from));
                }
            }
            bool pendingHit=attacks.Length>0;
            float elapsed=0;
            do{
                elapsed+=Time.deltaTime;
                if(pendingHit && elapsed>=AttackTravelTime)
                {
                    // Simultaneous enemy impacts share one readout. The final snapshot includes ward rescues.
                    var last=attacks[attacks.Length-1];
                    int struck=0;
                    foreach(var step in attacks)
                    {
                        int lane=step.from%BellBattle.Columns;
                        Burst(GatePoint(lane),Colors[4],18);
                        if((struck & 1<<lane)==0)Vfx.Spells.Art?.GateStruck(GatePoint(lane),CellWidth);
                        struck|=1<<lane;
                    }
                    game.BreachFlash(last.from%BellBattle.Columns,attacks.All(a=>a.hpLost==0));
                    game.gateHealth.Hit(last.hpAfter,last.shieldAfter,attacks.Sum(a=>a.hpLost),attacks.Sum(a=>a.absorbed));

                    pendingHit=false;
                }
                SetLandingGlow(Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/.48f)));
                yield return null;
            }while((techniques.Length>0 && elapsed<.49f) || actors.Values.Any(a=>a.travel<1)||departing.Any(a=>a.foe.hp>0)||incoming>0||pendingHit);
            game.gateHealth.Sync(Battle.hp,Battle.shield);
            SetLandingGlow(0);
        }
        void SetLandingGlow(float amount){
            foreach(var cell in landingTiles){
                if(field3d)field3d.Glow(cell,amount);
                var tile=groundCells[cell];
                tile.GetPropertyBlock(tileProperties);tileProperties.SetFloat(Glow,amount);tile.SetPropertyBlock(tileProperties);
            }
        }
        const float AttackTravelTime = .43f;
        static float EaseRush(float t)
        {
            float dash=Mathf.Clamp01((t-.28f)/.72f);
            return dash*(.2f+.8f*dash)-.065f*Mathf.Sin(Mathf.Min(1,t/.56f)*Mathf.PI);
        }
        IEnumerator GateShot(Actor caster,int cell,bool technique)
        {
            // Track the actual gate HP clock. Attacks from the back line should
            // not look like damage from the player's latest gem volley.
            float release=technique?.26f:.19f;
            var end=GatePoint(cell%BellBattle.Columns);
            WorldSpell bolt=null;
            Vector3 start=default;
            try{
                for(float elapsed=0;elapsed<AttackTravelTime;elapsed+=Time.deltaTime){
                    if(elapsed>=release){
                        if(bolt==null){
                            start=caster.ink.bounds.center;
                            bolt=Vfx.Spells.Missile(Vfx.Spells.Drawn?WorldSpellBank.Foe:0,technique?1.4f:1);
                        }
                        float t=Mathf.InverseLerp(release,AttackTravelTime,elapsed);
                        bolt.Volley(start,end,t*(.75f+.25f*t),.11f);
                    }
                    yield return null;
                }
            }
            finally{if(bolt!=null && this && isActiveAndEnabled)Vfx.Spells.Release(bolt);}
        }
        int incoming;
        IEnumerator CrossGate(Actor boss,int cell)
        {
            incoming++;boss.breaching=true;boss.hp.gameObject.SetActive(false);
            Vector3 start=boss.root.position,end=GatePoint(cell%BellBattle.Columns);
            for(float t=0;t<1;t+=Time.deltaTime/AttackTravelTime){
                boss.root.position=Vector3.LerpUnclamped(start,end,EaseRush(t));yield return null;
            }
            boss.root.position=end;
            if(Battle.hp>0)ReturnFromGate(boss,true);
            else boss.travel=1;
            incoming--;
        }
        void ReturnFromGate(Actor actor,bool animate)
        {
            int cell=actor.foe.Cell;
            actor.end=FoePoint(actor.foe);
            actor.start=animate?actor.end+EntryPoint(cell)-CellPoint(cell):actor.end;
            actor.root.position=actor.start;actor.travel=animate?0:1;
            actor.breaching=false;actor.hp.gameObject.SetActive(true);
        }
        internal void ResumeAfterRevive()
        {
            RefreshActors();
            foreach(var actor in actors.Values)
                if(actor.breaching)ReturnFromGate(actor,false);
        }
    }
}
