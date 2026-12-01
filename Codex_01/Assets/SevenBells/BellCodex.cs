using System.Linq;
namespace SevenBells
{
    public static class BellCodex
    {
        public static readonly string[] Heroes = {"불꽃기사 레오니스","서리술사 세레나","폭풍궁수 라이라","숲지기 베르단","여명기사 발레리아","별술사 루시엘"};
        public static readonly string[] HeroSkills, Talents;
        public static readonly string[] Colors={"화염","얼음","번개","자연","빛"};
        internal static readonly AugmentDefinition[] Augments=AugmentDefinition.Build();
        public static readonly string[] Names=Augments.Select(a=>a.Name).ToArray();
        public static readonly string[] Rules=Augments.Select(a=>a.Rule).ToArray();
        public static string Family(int id)=>Augments[id].Family;
        public static string AugmentCondition(int id)=>Augments[id].Condition;
        public static string AugmentEffect(int id)=>Augments[id].Effect;
        public static string AugmentAtSize(int id,int gems)=>Augments[id].AtSize(gems);
        // IDs below 42 are also the keys of existing discovery records.
        public const int AttackStart=42;
        public const int WeaveStart = AttackStart + RaidCodex.CommonCount;
        public const int Chisel=WeaveStart, Aegis=WeaveStart+1, Prism=WeaveStart+2, Nectar=WeaveStart+3, Twins=WeaveStart+4, Spool=WeaveStart+5;
        public const int Sharpen=Spool+1, Bulwark=Sharpen+1, Plating=Sharpen+2, Study=Sharpen+3, Renewal=Sharpen+4;
        // The starting augment whose battlefield drawing and contact sound an augment shares.
        internal static int AugmentLook(int id)
        {
            if(AugmentUnlocks.RequiredChapter(id)==0)return id;
            switch(Augments[id].Action){
                case AugmentAction.Missile:case AugmentAction.Push:return 0;
                case AugmentAction.DoubleShot:return 36;
                case AugmentAction.Pierce:return 22;
                case AugmentAction.Sweep:return 17;
                case AugmentAction.Wave:return 24;
                case AugmentAction.Break:return 25;
                case AugmentAction.Root:return 40;
                case AugmentAction.Focus:return 43;
                case AugmentAction.Splash:return 54;
                case AugmentAction.Drain:return 65;
                case AugmentAction.Snipe:case AugmentAction.Rear:case AugmentAction.Hunt:return 73;
                case AugmentAction.Scatter:return 88;
                default:return id;
            }
        }
        public static bool IsTraining(int id)=>id>=Sharpen && id<=Renewal;
        public static bool IsWeave(int id) => id>=WeaveStart && id<=Spool;
        public static bool IsAttack(int id) => id>=AttackStart && id<WeaveStart;
        public static bool IsEvolution(int id) => id>=36 && id<AttackStart;
        // The two ingredients and the result retain their original discovery IDs.
        public static int EvolutionFor(int card)
        {
            if(IsEvolution(card))return card;
            return card>=0 && card<36 && card%6<2 ? 36+card/6 : -1;
        }
        public static int FirstIngredient(int evolution) => (evolution-36)*6;
        public static int PartnerOf(int ingredient) => FirstIngredient(EvolutionFor(ingredient))+1-ingredient%6;
        public static string IngredientNames(int evolution)
        {
            int first=FirstIngredient(evolution);
            return Names[first]+" + "+Names[first+1];
        }
        public static int School(int id) => IsTraining(id)?id-Sharpen:IsWeave(id)?id-WeaveStart:IsAttack(id)?(id-AttackStart)/10:id<36?id/6:id-36;
        static BellCodex()
        {
            Heroes=Heroes.Concat(RaidCodex.NewHeroes).ToArray();
            HeroSkills=HeroWeave.All.Select(w=>w.Name).ToArray();
            Talents=Enumerable.Range(0,Heroes.Length).Select(HeroWeave.Description).ToArray();
        }
    }
}
