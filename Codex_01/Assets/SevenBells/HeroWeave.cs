using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    public enum WeaveAction { Forge, Dye, Enchant }
    public enum WeaveReach { Nearest, Lane, Row, Farthest }

    public sealed class HeroWeave
    {
        public readonly string Name;
        public readonly WeaveAction Action;
        public readonly WeaveReach Reach;
        public readonly int Form, Period;
        HeroWeave(string name, WeaveAction action, int form, int period, WeaveReach reach=WeaveReach.Nearest)
        {
            Name=name; Action=action; Form=form; Period=period; Reach=reach;
        }

        // Form is the slot of the spell an essence casts, within the weapon's school. In every school the ten
        // weapons cast ten different spells this way, and none repeats its own starting spell.
        // Forge leaves a core in the matched group. Dye changes surviving pieces.
        // Enchant rewards building a reservoir of the hero's own colour.
        static HeroWeave Forge(string n,int form,int period) => new HeroWeave(n,WeaveAction.Forge,form,period);
        static HeroWeave Dye(string n,int form,int period,WeaveReach reach) => new HeroWeave(n,WeaveAction.Dye,form,period,reach);
        static HeroWeave Enchant(string n,int form,int period,WeaveReach reach) => new HeroWeave(n,WeaveAction.Enchant,form,period,reach);
        public static readonly HeroWeave[] All={
            Dye("화염 방사",3,3,WeaveReach.Nearest),
            Forge("서리 고리",4,2),
            Enchant("체인 라이트닝",5,2,WeaveReach.Lane),
            Dye("포자 폭발",4,2,WeaveReach.Row),
            Forge("신성 보호막",7,2),
            Enchant("눈사태",8,2,WeaveReach.Farthest),
            Forge("인페르노",9,3),
            Enchant("얼음 창",3,2,WeaveReach.Row),
            Forge("낙뢰",4,2),
            Dye("가시 울타리",7,2,WeaveReach.Nearest),
            Enchant("빛의 검",6,1,WeaveReach.Farthest),
            Forge("연쇄 폭풍",8,2),
            Dye("번지는 불",5,2,WeaveReach.Farthest),
            Forge("빙하 강타",6,2),
            Dye("전도",3,2,WeaveReach.Lane),
            Forge("맹독",5,2),
            Enchant("심판의 빛",2,2,WeaveReach.Lane),
            Forge("기생 씨앗",3,2),
            Dye("메테오",2,2,WeaveReach.Lane),
            Enchant("블리자드",9,2,WeaveReach.Nearest),
            Forge("축전",6,2),
            Dye("자연의 분노",9,2,WeaveReach.Row),
            Forge("치유의 빛",1,2),
            Enchant("축복",8,2,WeaveReach.Farthest),
            Forge("불바다",8,2),
            Dye("고드름 낙하",5,2,WeaveReach.Farthest),
            Enchant("썬더스톰",9,2,WeaveReach.Lane),
            Dye("생명 흡수",2,2,WeaveReach.Nearest),
            Forge("낙인",3,2),
            Enchant("불의 장막",7,2,WeaveReach.Row),
            Dye("파이어볼",0,3,WeaveReach.Row),
            Forge("아이스 볼트",0,2),
            Enchant("갈래 번개",1,2,WeaveReach.Lane),
            Forge("꽃잎 폭풍",8,3),
            Dye("빛의 화살",0,4,WeaveReach.Farthest),
            Enchant("불기둥",6,2,WeaveReach.Farthest),
            Forge("얼음 족쇄",1,2),
            Dye("과부하",2,2,WeaveReach.Row),
            Enchant("독 구름",6,2,WeaveReach.Nearest),
            Forge("홀리 노바",9,3),
            Forge("화염 폭발",4,2),
            Dye("얼음 감옥",2,3,WeaveReach.Lane),
            Forge("라이트닝 볼트",0,2),
            Dye("가시 덫",1,3,WeaveReach.Row),
            Enchant("단죄",5,2,WeaveReach.Farthest),
            Forge("화염병",1,2),
            Enchant("빙벽",7,2,WeaveReach.Row),
            Dye("감전",7,3,WeaveReach.Nearest),
            Forge("독침",0,2),
            Enchant("응징의 빛",4,2,WeaveReach.Lane)
        };
        static readonly string[] Directions={"가까운","같은 세로줄을 우선해","같은 가로줄을 우선해","가장 먼"};
        public static readonly string[] Elements={"화염","얼음","번개","자연","빛"};
        public static int Spell(int hero) => RaidCodex.Element(hero)*10+All[hero].Form;
        public static string ImpactText(int hero,int power=0) => RaidCodex.SpellBody(Spell(hero),RaidCodex.EssenceBoost+power,true);
        public static string CreationRule(int hero)
        {
            var w=All[hero];string colour=Elements[RaidCodex.Element(hero)];
            string match=colour+" 보석을 ";
            string when=match+(w.Period==1?"맞출 때마다":w.Period+"번 맞출 때마다");
            string direction=Directions[(int)w.Reach];
            if(w.Action==WeaveAction.Dye)
                return match+"맞출 때마다 "+direction+" 일반 보석 1개를 "+colour+" 보석으로 바꿉니다. "+w.Period+"번째 변환마다 정수가 됩니다.";
            if(w.Action==WeaveAction.Forge)
                return when+" 맞춘 자리에 "+colour+" 정수를 만듭니다.";
            return when+" "+direction+" "+colour+" 보석 1개를 정수로 바꿉니다.";
        }
        public static string Description(int hero) => CreationRule(hero)+" 정수를 깨면 "+ImpactText(hero)+"."
            +(All[hero].Period>1?" 모은 횟수는 다음 라운드로 이어집니다.":"");
    }

    public sealed partial class BellBattle
    {
        readonly int[] weaveCounts=new int[50];
        public int WeaveProgress => weaveCounts[hero];
        internal Func<IReadOnlyList<int>,HashSet<int>,Task> PresentTransmutation;
        int OtherSocket(int origin,int element,WeaveReach reach,bool? same,HashSet<int> removed,Dictionary<int,Rune> replacements)
        {
            int x=origin%RuneBoard.Width,y=origin/RuneBoard.Width;
            int Distance(int i)=>Math.Abs(i%RuneBoard.Width-x)+Math.Abs(i/RuneBoard.Width-y);
            return Enumerable.Range(0,RuneBoard.Count)
                .Where(i=>!board.Fixed(i) && !removed.Contains(i) && !replacements.ContainsKey(i) && board.runes[i].Plain && (!same.HasValue || (board.runes[i].color==element)==same.Value))
                .OrderBy(i=>reach==WeaveReach.Lane?Math.Abs(i%RuneBoard.Width-x):reach==WeaveReach.Row?Math.Abs(i/RuneBoard.Width-y):0)
                .ThenBy(i=>reach==WeaveReach.Farthest?-Distance(i):Distance(i)).ThenBy(i=>i).DefaultIfEmpty(-1).First();
        }
        async Task<string> ResolveWeave(List<RuneMatch> matches,HashSet<int> removed,Dictionary<int,Rune> replacements)
        {
            var notes=new List<string>();var created=new int[HeroWeave.Elements.Length];bool allCreated=true;
            foreach(int member in Party.Where(SkillReady)){
                ActiveHero=member;
                var note=await ResolveMember(member,matches,removed,replacements);
                if(note.text==null)continue;
                notes.Add(note.text);
                if(note.created>0)created[RaidCodex.Element(member)]+=note.created;
                else allCreated=false;
            }
            ActiveHero=hero;
            if(notes.Count>1 && allCreated)
                return "정수 생성  "+string.Join("  ",Enumerable.Range(0,created.Length).Where(i=>created[i]>0).Select(i=>HeroWeave.Elements[i]+"×"+created[i]));
            return notes.Count==0?null:string.Join(" · ",notes);
        }
        async Task<(string text,int created)> ResolveMember(int hero,List<RuneMatch> matches,HashSet<int> removed,Dictionary<int,Rune> replacements)
        {
            var w=HeroWeave.All[hero];
            int element=RaidCodex.Element(hero), born=0, popped=0, unused=-1;
            var changed=new List<int>();
            void Place(int index,bool essence)
            {
                if(index<0)return;
                var piece=new Rune(element){essence=essence,owner=hero};
                replacements[index]=piece;
                changed.Add(index);
                if(essence)born++;
            }

            // Snapshot matches before any replacements. A newly forged gem can only fire on a later match.
            foreach(var m in matches)
            foreach(int cell in m.cells.Where(i=>board.runes[i].essence && (board.runes[i].owner==hero || board.runes[i].owner<0 && hero==this.hero)))
            {
                int lane=LaneForRune(cell);
                var target=foes.OrderBy(f=>Math.Abs(f.x-lane)).ThenBy(f=>f.y).FirstOrDefault();
                // The volley or an earlier core can clear the field. Light still
                // shields the gate, but an empty attack must not hold the board.
                if(target==null && element!=4){unused=cell;continue;}
                var snap=new Snapshot(this);
                await CastSpell(HeroWeave.Spell(hero),target,RaidCodex.EssenceBoost+essencePower[hero],
                    sourceRune:cell,extraEssence:popped++>0);
                snap.Report(this,EffectKind.Essence,hero);
            }
            foreach(var m in matches)
            {
                if(m.glass || m.color!=element)continue;
                if(w.Action!=WeaveAction.Dye)
                {
                    weaveCounts[hero]=Math.Min(w.Period,weaveCounts[hero]+1);
                    if(weaveCounts[hero]<w.Period)continue;
                }

                int slot;
                if(w.Action==WeaveAction.Forge)
                {
                    // A four- or five-gem reward and other weapons' cores keep their own positions.
                    slot=!board.Fixed(m.origin) && !replacements.ContainsKey(m.origin)?m.origin:
                        m.cells.Where(i=>!board.Fixed(i) && !replacements.ContainsKey(i)).DefaultIfEmpty(-1).First();
                    if(slot<0)slot=OtherSocket(m.origin,element,WeaveReach.Nearest,null,removed,replacements);
                }
                else slot=OtherSocket(m.origin,element,w.Reach,w.Action==WeaveAction.Enchant,removed,replacements);
                if(slot<0)continue;
                if(w.Action==WeaveAction.Dye)weaveCounts[hero]++;
                bool charged=weaveCounts[hero]>=w.Period;
                Place(slot,charged);
                if(charged)weaveCounts[hero]=0;
            }
            // Keep one missed core per weapon if a matching plain gem survived.
            // It settles with the board, without another pause or a new charge receipt.
            if(unused>=0 && born==0 && !RankedRules && !GuardianDefeated){
                int slot=OtherSocket(unused,element,WeaveReach.Nearest,true,removed,replacements);
                if(slot>=0)replacements[slot]=new Rune(element){essence=true,owner=hero};
            }
            if(changed.Count>0)
            {
                if(born>0)EffectResolved?.Invoke(new BattleEffect(EffectKind.Charge,hero,bonus:born));
                if(PresentTransmutation!=null){
                    var before=changed.Distinct().ToDictionary(cell=>cell,cell=>board.runes[cell]);
                    try{foreach(var pair in before)board.runes[pair.Key]=replacements[pair.Key];await PresentTransmutation(changed,removed);}
                    finally{foreach(var pair in before)board.runes[pair.Key]=pair.Value;}
                }
            }
            string name=HeroWeave.Elements[element];
            if(popped>0)return (w.Name+" · 정수 "+popped+"개 파열"+(born>0?" · 새 정수 "+born+"개":""),0);
            if(born>0)return (name+" 정수 "+born+"개 생성",born);
            return (changed.Count>0?name+" 보석 변환 · "+weaveCounts[hero]+"/"+w.Period:null,0);
        }
    }
}
