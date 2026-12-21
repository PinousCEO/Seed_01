using System;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    // Values are persistent flags. New milestones get a new bit, even if shown earlier.
    internal enum JourneyFeature { Gear, Construction, Gold, Summon, Trial, Accessories, Pets, Quarry, Belfry, Glasshouse, Tower, Lampworks, Garden, Ferry }

    internal static class JourneyGuide
    {
        internal const string GearBonus="주문 피해 계수 +5%";
        internal readonly struct Step
        {
            internal readonly JourneyFeature Feature;
            internal readonly int Chapter, Room;
            internal readonly string Name, Lesson;
            internal Step(JourneyFeature feature,int chapter,int room,string name,string lesson)
            { Feature=feature; Chapter=chapter; Room=room; Name=name; Lesson=lesson; }
            internal int Bit=>1<<(int)Feature;
        }
        internal static readonly Step[] Route={
            new(JourneyFeature.Gear,1,3,"장비 강화","무기 첫 강화  ·  "+GearBonus+"\n강화 효과는 다음 원정부터 적용돼요."),
            new(JourneyFeature.Construction,1,5,"광장 건설","광장의 공사 터를 눌러 첫 광장을 무료로 지어 보세요."),
            new(JourneyFeature.Gold,1,8,"금화금고","금화 아래의 보석을 맞춰 금화를 맨 아래로 내리세요."),
            new(JourneyFeature.Summon,1,12,"장비 소환","열쇠로 무기를 뽑아요."),
            new(JourneyFeature.Trial,1,15,"각인의 시련","보석 4개 이상을 맞춰 각인을 새기세요. 장비 강화에 쓸 각인석을 얻어요."),
            new(JourneyFeature.Accessories,1,20,"장신구","1장을 처음 돌파하면 장신구를 얻어요. 장신구 탭에서 공격력과 성문 체력을 확인하세요."),
            new(JourneyFeature.Pets,2,5,"펫","펫 탭에서 동료를 편성하세요. 다음 원정부터 함께 싸워요."),
            new(JourneyFeature.Quarry,2,10,"강돌 석공소","바위 옆의 보석을 맞추세요. 두 겹 바위는 두 번 깨야 해요."),
            new(JourneyFeature.Belfry,2,20,"침묵의 종탑","사슬 옆을 맞춰 봉인을 풀고 종을 울리세요. 승리와 소탕이 입장 횟수를 함께 써요."),
            new(JourneyFeature.Glasshouse,3,10,"서리등 온실","얼음 속 보석을 맞춰 두 칸을 녹이세요. 구근이 피면 적이 느려져요."),
            new(JourneyFeature.Tower,3,20,"나선탑","조합 본부에서 특별 도전을 여세요. 층마다 규칙과 수호자가 달라져요."),
            new(JourneyFeature.Lampworks,4,10,"반딧불 유리공방","유리구슬 셋을 합쳐 등불을 켜면 성문에 보호막이 생겨요."),
            new(JourneyFeature.Garden,5,10,"물냉이 정원","젖은 칸과 마른 칸을 같이 맞춰 꽃밭까지 물길을 이으세요."),
            new(JourneyFeature.Ferry,6,10,"바람개비 나루","네 보석 사이의 축을 눌러 돌리세요. 회전 직후 보석을 맞추면 돛이 펴져요.")
        };
        static readonly JourneyFeature[] Destinations={default,JourneyFeature.Gold,JourneyFeature.Trial,JourneyFeature.Belfry,
            JourneyFeature.Quarry,JourneyFeature.Glasshouse,JourneyFeature.Lampworks,JourneyFeature.Garden,JourneyFeature.Ferry};
        internal static JourneyFeature Dungeon(int mode)=>mode>0 && mode<Destinations.Length?Destinations[mode]:throw new ArgumentOutOfRangeException(nameof(mode));
        internal static Step At(JourneyFeature feature)
        {
            foreach(var step in Route)if(step.Feature==feature)return step;
            throw new ArgumentOutOfRangeException(nameof(feature));
        }
        internal static string Target(JourneyFeature f){var step=At(f);return step.Chapter+"-"+step.Room;}
        internal static string RoundLabel(JourneyFeature f){var step=At(f);return $"{step.Chapter}장 {step.Room}라운드";}
        internal static string Condition(JourneyFeature f)=>"원정 "+Target(f)+" 돌파 후 개방";
        internal static string Title(JourneyFeature f)=>At(f).Name;
    }

    public sealed partial class ExpeditionProfile
    {
        [SerializeField] int retainedFeatures,readLessons;
        internal bool HasAccess(JourneyFeature f)
        {
            var step=JourneyGuide.At(f);
            return (retainedFeatures&step.Bit)!=0 || unlocked>=step.Chapter ||
                   (bestGates!=null && bestGates.Length>=step.Chapter && bestGates[step.Chapter-1]>=step.Room);
        }
        internal bool HasDungeon(int mode)=>mode>0 && mode<=DungeonChallenge.Count && HasAccess(JourneyGuide.Dungeon(mode));
        internal bool CanUseGear(int id)=>HasAccess(EquipmentCodex.IsAccessory(id)?JourneyFeature.Accessories:JourneyFeature.Gear);
        internal JourneyGuide.Step? NextLesson(bool unlockedOnly)
        {
            foreach(var step in JourneyGuide.Route)
                if(unlockedOnly ? HasAccess(step.Feature) && (readLessons&step.Bit)==0 : !HasAccess(step.Feature))return step;
            return null;
        }
        internal bool NeedsLesson(JourneyFeature f)=>HasAccess(f) && (readLessons&JourneyGuide.At(f).Bit)==0;
        internal void ReadLesson(JourneyFeature f)
        {
            if(!NeedsLesson(f))return;
            readLessons|=JourneyGuide.At(f).Bit;
            Save();
        }

        // Previously accessible activities with durable evidence of use stay open.
        // The five starter weapons and the free pet by themselves are not such evidence.
        void RestoreJourney(bool legacy)
        {
            if(legacy)
            {
                void Keep(JourneyFeature feature)=>retainedFeatures|=JourneyGuide.At(feature).Bit;
                if(gear.Count>PartyLimit || gear.Any(g=>g.level>0 || g.locked) || town.outfit.Any(x=>x>0))Keep(JourneyFeature.Gear);
                if(gear.Any(g=>EquipmentCodex.IsAccessory(g.id)))Keep(JourneyFeature.Accessories);
                if(town.plazaLevel>0 || town.constructionDue.Any(d=>d>0))Keep(JourneyFeature.Construction);
                if(town.draws>0 || town.wishes>0 || pets.Count>1 || gear.Count(g=>!EquipmentCodex.IsAccessory(g.id))>PartyLimit || HasPass || HasSilk || HasStarter)Keep(JourneyFeature.Summon);
                if(pets.Count>1 || town.petRanks.Any(x=>x>0))Keep(JourneyFeature.Pets);
                if(town.tower>0)Keep(JourneyFeature.Tower);
                for(int m=1;m<=DungeonChallenge.Count;m++)
                    if(DungeonBest(m)>0 || m==Belfry.Mode && Belfry.Passes>0)Keep(JourneyGuide.Dungeon(m));
                foreach(var step in JourneyGuide.Route)if(HasAccess(step.Feature))readLessons|=step.Bit;
            }
            revision=Math.Max(revision,6);
        }
    }
}
