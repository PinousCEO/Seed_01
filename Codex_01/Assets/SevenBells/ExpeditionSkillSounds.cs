using UnityEngine;

namespace SevenBells
{
    internal sealed class ExpeditionSkillSounds
    {
        static readonly string[] augments = Keys("Augments/augment_", BellCodex.Names.Length);
        static readonly string[] impacts = ContactKeys();
        static readonly string[] pets = Keys("Pets/pet_", GuildCollection.Data.pets.Length);
        float windowEnd;
        int voices;

        static string[] Keys(string prefix, int count)
        {
            var keys = new string[count];
            for (int i = 0; i < count; i++) keys[i] = prefix + i.ToString("D3");
            return keys;
        }

        // Augments drawn with a starting augment's effect land with that augment's contact sound.
        static string[] ContactKeys()
        {
            var keys = Keys("Augments/contact_", BellCodex.Names.Length);
            var own = new System.Collections.Generic.HashSet<int> {0,4,5,6,10,11,12,16,17,22,23,24,25,30,36,40,42,43,52,54,62,65,72,73,82,88};
            for (int i = 0; i < keys.Length; i++)
                if (!own.Contains(i)) keys[i] = "Augments/contact_" + BellCodex.AugmentLook(i).ToString("D3");
            return keys;
        }

        internal void Bind(BellBattle battle)
        {
            battle.AugmentActivated += Activate;
            battle.AugmentLanded += Land;
        }

        void Activate(int id)
        {
            // Several unrelated instant augments can resolve on the same rule tick.
            float now = Time.unscaledTime;
            if (now >= windowEnd) { windowEnd = now + .055f; voices = 0; }
            if (voices >= 2) return;
            float gain = voices++ == 0 ? .62f : .31f;
            if (BellCodex.Augments[id].Trigger == AugmentTrigger.Passive) gain *= .66f;
            GameSfx.Play(augments[id], gain, priority:112);
        }

        static void Land(int id) => GameSfx.Play(impacts[id], .49f, priority:110);
        internal static void AcquireStat(int id) => GameSfx.Play(augments[id], .85f, priority:86);
        internal static void Companion(int id, bool featured)
        {
            GameSfx.Play(pets[id], featured ? .79f : .54f, priority:88);
        }
    }
}
