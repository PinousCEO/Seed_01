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
        SpellVfx Vfx => vfx ? vfx : (vfx = SpellVfx.Create(lens, field3d.glowAdd, groundCells[0].gameObject.layer, transform));
        sealed class Actor
        {
            public Foe foe;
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
        void ClearActors()
        {
            foreach(var actor in actors.Values)Remove(actor);
            foreach(var actor in departing)Remove(actor);
            departing.Clear();actors.Clear();
        }
        public void Deploy(BellBattle battle)
        {
            if(vfx) vfx.Spells.ClearAfterglow();
            ClearStarterAugments();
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
            if(field3d){field3d.Build(battle.Scenery,battle.Night,battle.InBelfry?Battlefield3D.BelfryProps:battle.Dungeon==1?Battlefield3D.VaultProps:Battlefield3D.NoProps);field3d.SkinHud(game);}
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
            a.pulse=1;Tint(a,1,0);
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
                float moving=a.travel<1?1:0;
                a.root.position=TravelPosition(a,a.travel);
                int kind=a.foe.kind;
                float beat=now*(kind==1?4.8f:kind==3?1.75f:2.6f)+a.phase;
                float stride=Mathf.Sin(a.travel*Mathf.PI)*moving;
                float hop=stride*(kind==4?.23f:kind==3?.025f:.13f);
                float flutter=kind==1?.085f:kind==2?.05f:.012f;
                float squash=(kind==0?.052f:kind==3?.022f:.032f)*Mathf.Sin(beat)+.06f*stride;
                float kick=Mathf.Sin(a.pulse*Mathf.PI*.82f);
                a.sculpt.localPosition=lens.transform.up*(hop+flutter*(1+Mathf.Sin(beat))+.14f*kick)+lens.transform.right*(Mathf.Sin(beat)*.018f+kick*.07f);
                a.sculpt.localRotation=Quaternion.Euler(-10*kick,0,Mathf.Sin(beat)*(moving*8+(kind==1?5:2.6f))+kick*12);
                a.sculpt.localScale=new Vector3(1+.17f*kick-squash,1-.17f*kick+squash,1+.1f*kick);
                if(a.rig)
                {
                    a.rig.Step(a.travel);
                    // Keep the feet planted. Weight shifts along the facing direction as the boss advances.
                    a.sculpt.localPosition=Vector3.up*(stride*.035f+kick*.09f);
                    a.sculpt.localRotation=Quaternion.Euler(-5*stride-6*kick,0,1.4f*stride+3*kick);
                    float breath=.010f*Mathf.Sin(beat);
                    a.sculpt.localScale=new Vector3(1-breath*.3f,1+breath,1+.04f*kick);
                }
                if(a.pulse>0){a.pulse=Mathf.MoveTowards(a.pulse,0,dt*4.5f);Tint(a,Mathf.SmoothStep(0,1,(a.pulse-.52f)/.48f),0);}
                var point=lens.WorldToViewportPoint(a.root.position-lens.transform.up*(a.foe.size>1?1.0f:.32f));
                var label=(RectTransform)a.hp.transform;label.anchorMin=label.anchorMax=new Vector2(point.x,point.y);label.anchoredPosition=Vector2.zero;
                a.hp.gameObject.SetActive(point.y<.99f);
            }
            TickReadouts(dt);
            for(int i=departing.Count-1;i>=0;i--){
                var a=departing[i];bool slain=a.foe.hp<=0;a.age+=dt/(slain?(a.rig?.76f:.43f):AttackTravelTime);
                if(a.age>=1){Remove(a);departing.RemoveAt(i);continue;}
                if(a.foe.hp>0)a.root.position=Vector3.Lerp(a.start,GatePoint(a.foe.x),a.age);
                a.sculpt.localPosition=lens.transform.up*(Mathf.Sin(a.age*Mathf.PI)*.24f);
                if(slain){
                    if(a.rig)a.rig.Fold(a.age);
                    float recoil=Mathf.Sin(Mathf.Min(1,a.age/.35f)*Mathf.PI);
                    float exit=Mathf.SmoothStep(0,1,(a.age-.22f)/.78f);
                    a.sculpt.localRotation=Quaternion.Euler(0,0,(a.foe.x%2==0?1:-1)*(12*recoil+25*exit));
                    a.sculpt.localScale=a.rig?Vector3.one:new Vector3(1+.18f*recoil-.52f*exit,1-.18f*recoil-.72f*exit,1);
                    Tint(a,Mathf.Clamp01(1-a.age*4),exit);
                }else a.sculpt.localScale=Vector3.one*(1-a.age*a.age);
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
            float size=first?(m.cells.Count>=4?.94f:.76f):.34f;
            Vfx.Spells.Cast(m.color,-1,a.root.position,a.root.position,size,0,0,first);
            a.pulse=1;Contacts++;
            return InOrder(() => Battle.SpellContact(target,m));
        }
        internal Task ReleaseHeroSpell(int hero,int cell,CancellationToken token)
        {
            return PlayWeaponCast(RaidCodex.Element(hero),HeroWeave.All[hero].Form,Battle.ImpactCells,cell,1.22f,token,WeaponSpellSound.Essence(hero));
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

        internal Task PlayWorldSpell(int element,int form,int[] cells,int fallback,float size,CancellationToken token)
        {
            var sound = form < 0 ? default : WeaponSpellSound.Spell(element * 10 + form);
            return PlayWeaponCast(element,form,cells,fallback,size,token,sound);
        }

        async Task PlayWeaponCast(int element,int form,int[] cells,int fallback,float size,CancellationToken token,WeaponSpellSound sound)
        {
            while(game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
            if(cells.Length==0)
            {
                if(form==7)
                {
                    var gateOnly=GatePoint(fallback%BellBattle.Columns);
                    Vfx.Spells.Cast(element,10,gateOnly,gateOnly,size,0,0,true);
                    sound.Contact(fallback);
                }
                return;
            }
            int first=cells[0];
            sound.Launch(first);
            if(form==3 || form==8)
            {
                var shape=form==3?AugmentImpact.Column:AugmentImpact.Row;
                await DrawMatchImpact(element,first,shape,0,token,sound);
                for(int i=0;i<cells.Length;i++)
                {
                    var at=SpellTarget(cells[i],0);
                    Vfx.Spells.Cast(element,form,at,at,size*(i==0?1:.72f),0,0,i==0);
                }
                return;
            }
            var gate=GatePoint(first%BellBattle.Columns);
            float baseTravel=form switch {2=>element==0?.54f:.37f,6=>.34f,9=>.32f,4=>.18f,7=>.32f,_=>.24f};
            var lead=SpellTarget(first,baseTravel);
            var previous=gate;
            bool chain=form==1 || form==5;
            float lastHit=0;
            WorldSpell last=null;
            uint castNumber=0;
            WorldSpell primary=null;
            uint primaryNumber=0;
            for(int i=0;i<cells.Length;i++)
            {
                var end=i==0?lead:SpellTarget(cells[i],baseTravel);
                Vector3 start=chain?previous:gate;
                float delay=chain?lastHit:0;
                float travel=baseTravel;
                if(i>0 && chain)travel=Mathf.Clamp((end-start).magnitude*.038f,.085f,.19f);
                if((form==0 || form==-1) && cells.Length>1)
                {
                    float progress=i/(cells.Length-1f);
                    delay=progress*.18f;
                    start+=lens.transform.right*((progress-.5f)*.90f);
                    end=SpellTarget(cells[i],delay+travel);
                }else if(form==4 || form==9){
                    delay=.036f*Mathf.Min(5,(end-lead).magnitude);
                    if(i>0){end=SpellTarget(cells[i],delay+travel);start=lead;}
                }else if(i>0 && chain)end=SpellTarget(cells[i],delay+travel);
                var cast=Vfx.Spells.Cast(element,form,start,end,size*(i==0?1:.72f),delay,travel,i==0);
                if(i==0){primary=cast;primaryNumber=cast.CastNumber;}
                if(delay+travel>=lastHit){lastHit=delay+travel;last=cast;castNumber=cast.CastNumber;}
                previous=end;
            }
            // Let the renderer reach contact before the battle resolves this cast.
            while(!primary.Landed(primaryNumber))await Awaitable.NextFrameAsync(token);
            sound.Contact(first);
            while(!last.Landed(castNumber))await Awaitable.NextFrameAsync(token);
        }

        public void Cast(List<RuneMatch> matches)
        {
            // Read the board state for the whole cascade before its first shot can kill a target or heal the gate.
            foreach(var match in matches)Battle.CaptureAugmentConditions(match);
            foreach(var match in matches)StartCoroutine(Send(match));
        }
        IEnumerator Send(RuneMatch m)
        {
            ActiveCasts++;
            int lane=BellBattle.LaneForRune(m.origin);
            var target=Battle.GemTarget(m.origin);
            var hits=new List<Foe>();
            int echoes=m.cells.Count(i=>Battle.board.runes[i].engraved);
            if(target!=null){
                int amount=m.cells.Count+echoes;
                var bolts=new WorldSpell[amount];
                Vector3 origin=GatePoint(lane)+lens.transform.up*.18f;
                Burst(origin,Colors[m.color],10);
                for(int i=0;i<amount;i++){bolts[i]=Vfx.Spells.Missile(m.color,.78f);Shots++;}
                float launchTime=m.color switch {0=>.27f,1=>.20f,2=>.14f,3=>.30f,_=>.23f};
                float flight=launchTime+Mathf.Clamp01((target.y+1f)/BellBattle.Rows)*.08f;
                int flying = amount;
                for(float elapsed=0;flying>0;elapsed+=Time.deltaTime){
                    for(int i=0;i<amount;i++){
                        var bolt=bolts[i];if(bolt==null)continue;
                        while(game.skillPanel.Busy || game.hud.IsPaused)yield return null;
                        if(target.hp<=0)target=Battle.GemTarget(m.origin)??target;
                        var end=actors.TryGetValue(target,out var a)?a.root.position:FoePoint(target);
                        float t=Mathf.Clamp01(elapsed/(flight+i*.022f));
                        bolt.Volley(origin,end,t,(i-(amount-1)*.5f)*.42f);
                        if(t>=1){
                            Vfx.Spells.Release(bolt);bolts[i]=null;flying--;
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
            if(landingTiles.Count>0 && !Battle.enemyActions.Any(a=>a.action==BellBattle.ActionKind.Technique))game.message.text="몬스터 한 칸 전진";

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
                if(step.kind==3 && actors.TryGetValue(step.source,out var boss)){
                    if(step.ranged)Burst(boss.ink.bounds.center,Colors[RaidCodex.Weakness(boss.foe.species)],12);
                    else StartCoroutine(CrossGate(boss,step.from));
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
                    foreach(var step in attacks)Burst(GatePoint(step.from%BellBattle.Columns),Colors[4],18);
                    game.BreachFlash(last.from%BellBattle.Columns,attacks.All(a=>a.hpLost==0));
                    game.gateHealth.Hit(last.hpAfter,last.shieldAfter,attacks.Sum(a=>a.hpLost),attacks.Sum(a=>a.absorbed));
                    game.archive.Threat(Battle);
                    pendingHit=false;
                }
                SetLandingGlow(Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/.48f)));
                yield return null;
            }while(actors.Values.Any(a=>a.travel<1)||departing.Any(a=>a.foe.hp>0)||incoming>0||pendingHit);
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
        const float AttackTravelTime = .26f;
        int incoming;
        IEnumerator CrossGate(Actor boss,int cell)
        {
            incoming++;boss.breaching=true;boss.hp.gameObject.SetActive(false);
            Vector3 start=boss.root.position,end=GatePoint(cell%BellBattle.Columns);
            for(float t=0;t<1;t+=Time.deltaTime/AttackTravelTime){
                boss.root.position=Vector3.Lerp(start,end,t);yield return null;
            }
            boss.root.position=end;
            if(Battle.hp>0){
                boss.end=CellPoint(boss.foe.Cell);boss.start=EntryPoint(boss.foe.Cell);
                boss.root.position=boss.start;boss.travel=0;boss.breaching=false;
            }else{boss.travel=1;}
            incoming--;
        }
    }
}
