namespace SevenBells
{
    internal readonly struct WeaponSpellSound
    {
        static readonly WeaponSpellSound[] spells = Catalog("");
        static readonly WeaponSpellSound[] essences = Catalog("essence_");
        readonly string launch, contact;
        readonly float gain;

        WeaponSpellSound(string prefix, int id)
        {
            launch = $"Spells/{prefix}cast_{id:D2}";
            contact = $"Spells/{prefix}hit_{id:D2}";
            // The fireball fly-by peaks as its explosion starts. Leave room for both voices.
            gain = prefix.Length == 0 && id == 0 ? .70f : 1f;
        }

        static WeaponSpellSound[] Catalog(string prefix)
        {
            var voices = new WeaponSpellSound[RaidCodex.SpellNames.Length];
            for (int i = 0; i < voices.Length; i++) voices[i] = new WeaponSpellSound(prefix, i);
            return voices;
        }

        internal static WeaponSpellSound Spell(int id) => spells[id];
        internal static WeaponSpellSound Essence(int hero) => essences[hero];

        internal void Warm()
        {
            GameSfx.Warm(launch);
            GameSfx.Warm(contact);
        }

        static float Pan(int cell) => ((cell % BellBattle.Columns) / (BellBattle.Columns - 1f) * 2f - 1f) * .22f;
        internal void Launch(int cell)
        {
            if (launch != null) GameSfx.Play(launch, .82f * gain, 1f, Pan(cell) * .45f, 70);
        }

        internal void Contact(int cell)
        {
            if (contact != null) GameSfx.Play(contact, .92f * gain, 1f, Pan(cell), 65);
        }
    }
}
