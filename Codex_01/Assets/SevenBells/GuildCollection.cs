using System;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    [Serializable]
    public sealed class GuildItem
    {
        public int id, slot, grade, prototype, variant, attack, health;
        public bool reserve;
        public string key, name, description, lore;
    }

    [Serializable]
    public sealed class GuildPet
    {
        public int id, grade, species, period, power;
        public bool reserve;
        public string name, skill, effect;
        internal GuildPet Copy()=>(GuildPet)MemberwiseClone();
        public string AssistCaption => effect switch
        {
            "Lead" => $"선두 적에게 공격력 {power}% 피해",
            "Rear" => $"후열 적에게 공격력 {power}% 피해",
            "Strong" => $"최고 체력 적에게 공격력 {power}% 피해",
            "Pair" => $"선두 적 둘에 각각 공격력 {power}% 피해",
            "Row" => $"선두 행에 각각 공격력 {power}% 피해",
            "Ward" => $"최대 체력 {power}% 보호막",
            "Heal" => $"최대 체력 {power}% 회복",
            "Peel" => $"공격력 {power}%만큼 방어도 제거",
            "Mark" => $"최고 체력 적에 표식 {power}턴",
            "Venom" => $"선두 적에게 중독 {power}턴",
            "Slow" => $"선두 적 최대 {power}마리 이동 지연",
            "Push" => $"선두 적 최대 {power}마리 밀치기",
            "Rally" => $"최대 체력 {power}% 회복·보호막",
            "Finish" => $"공격력 {power}% 피해 · 처치 시 추가 공격",
            "Drain" => "깎은 체력만큼 성문 회복",
            "Silence" => $"사격·소환 {power}턴 지연",
            "SeedTrap" => "가시 덫 · 속박과 중독",
            "StarFire" => $"불길 {power}턴 · 매 턴 공격력 {BellBattle.StatusPercent}%",
            "MeteorDive" => $"직격 {power}% · 주변 {power/2}%",
            "StoredWard" => $"최대 체력 {power}% 보호막 · 2%까지 유지",
            _ => Rule
        };
        public string Rule => effect switch
        {
            "Lead" => $"성문에 가장 가까운 적에게 공격력 {power}% 피해",
            "Rear" => $"맨 뒤의 적 하나에게 공격력 {power}% 피해",
            "Strong" => $"남은 체력이 가장 높은 적에게 공격력 {power}% 피해",
            "Pair" => $"맨 앞의 적 둘에게 각각 공격력 {power}% 피해",
            "Row" => $"가장 앞쪽 가로줄의 모든 적에게 공격력 {power}% 피해",
            "Ward" => $"성문 최대 체력의 {power}%만큼 보호막을 얻습니다.",
            "Heal" => $"성문 최대 체력의 {power}%를 회복합니다.",
            "Peel" => $"방어도가 가장 높은 적의 방어도를 공격력의 {power}%만큼 깎습니다.",
            "Mark" => $"체력이 가장 높은 적에게 {power}턴간 표식. 표식이 있는 적은 속성 공격으로 받는 피해가 20% 증가합니다.",
            "Venom" => $"맨 앞 적을 중독시켜 {power}턴간 매 턴 공격력 {BellBattle.StatusPercent}% 피해",
            "Slow" => $"맨 앞의 적 {power}마리가 이번 이동을 쉼",
            "Push" => $"맨 앞의 적 {power}마리를 한 칸 밀침. 밀리지 않으면 공격력 75% 피해",
            "Rally" => $"성문 최대 체력의 {power}%를 회복하고 같은 양의 보호막을 얻습니다.",
            "Finish" => $"체력이 가장 낮은 적에게 공격력 {power}% 피해. 처치하면 다음 적에게 한 번 더 공격",
            "Drain" => $"맨 앞 적에게 공격력 {power}% 피해. 실제로 깎은 체력만큼 성문 회복",
            "Silence" => $"가장 먼저 행동할 사수나 소환사 하나의 특수 행동을 {power}턴 늦춤",
            "SeedTrap" => $"적 앞 빈칸에 덫 설치. 밟으면 다음 이동을 쉬고 2턴간 매 턴 공격력 {BellBattle.StatusPercent}% 중독 피해",
            "StarFire" => $"맨 앞 적의 칸을 {power}턴간 불태웁니다. 그 칸에 있는 적에게 매 턴 공격력 {BellBattle.StatusPercent}% 피해",
            "MeteorDive" => $"체력이 가장 높은 적에게 공격력 {power}% 피해, 바로 상하좌우의 적에게 공격력 {power/2}% 피해",
            "StoredWard" => $"성문 최대 체력의 {power}%만큼 보호막을 얻습니다. 같은 라운드의 다음 턴까지 최대 체력의 2%만큼 유지합니다.",
            _ => throw new InvalidOperationException(effect)
        };
    }

    [Serializable]
    public sealed class GuildCollection
    {
        public GuildItem[] items;
        public GuildPet[] pets;
        static GuildCollection current;
        public static GuildCollection Data => current ??= JsonUtility.FromJson<GuildCollection>(Resources.Load<TextAsset>("GuildCollection").text);
        static readonly GuildItem[][] itemPools=new GuildItem[2*(EquipmentCodex.MaxTier+1)][];
        static readonly GuildPet[][] petPools=new GuildPet[EquipmentCodex.MaxTier+1][];
        internal static GuildItem[] ItemPool(bool jewelry, int grade)
        {
            int index=grade+(jewelry ? EquipmentCodex.MaxTier+1 : 0);
            return itemPools[index]??=BuildItemPool(jewelry,grade);
        }
        internal static GuildPet[] PetPool(int grade) => petPools[grade]??=BuildPetPool(grade);
        public static int DrawItem(bool jewelry, int grade)
        {
            var pool=ItemPool(jewelry,grade);
            return pool[UnityEngine.Random.Range(0,pool.Length)].id;
        }
        public static GuildPet DrawPet(int grade)
        {
            var pool=PetPool(grade);
            return pool[UnityEngine.Random.Range(0,pool.Length)];
        }
        static GuildItem[] BuildItemPool(bool jewelry,int grade) =>
            Data.items.Where(x=>!x.reserve && (x.slot>=5)==jewelry && x.grade==grade).ToArray();
        static GuildPet[] BuildPetPool(int grade) => Data.pets.Where(x=>!x.reserve && x.grade==grade).ToArray();

        static Sprite[] portraits;
        internal static void ReleasePortraits()
        {
            if(portraits==null)return;
            foreach(var portrait in portraits)if(portrait)UnityEngine.Object.Destroy(portrait);
            portraits=null;
        }

        public static Sprite Portrait(int id)
        {
            portraits ??= new Sprite[Data.pets.Length];
            if (!portraits[id])
            {
                var atlas=GameContent.Load<Texture2D>("PetPortraits");
                int size=atlas.width/6;
                portraits[id]=Sprite.Create(atlas,new Rect(id%6*size,atlas.height-(id/6+1)*size,size,size),
                    Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            }
            return portraits[id];
        }
    }
}
