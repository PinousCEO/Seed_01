using UnityEngine;

namespace SevenBells
{
    internal enum SoundChannel { Music, Effects }

    internal static class GuildSettings
    {
        const string MuteKey = "SevenBells.MuteEffects";
        const string LanguageKey = "SevenBells.SettingsLanguage";
        const string Folder = "Watermill/Settings/";
        static readonly string[] VolumeKeys = { "SevenBells.MusicVolume", "SevenBells.EffectsVolume" };
        static readonly int[] Defaults = { 65, 100 };
        internal static event System.Action EffectsChanged;

        internal static bool English => PlayerPrefs.GetString(LanguageKey, "ko") == "en";
        internal static string Copy(string korean, string english) => English ? english : korean;

        internal static void SetEnglish(bool english)
        {
            PlayerPrefs.SetString(LanguageKey, english ? "en" : "ko");
            PlayerPrefs.Save();
        }

        internal static bool EffectsMuted
        {
            get => PlayerPrefs.GetInt(MuteKey, 0) != 0;
            set { PlayerPrefs.SetInt(MuteKey, value ? 1 : 0); PlayerPrefs.Save(); EffectsChanged?.Invoke(); }
        }

        internal static int Percent(SoundChannel channel)
        {
            if (channel == SoundChannel.Effects && EffectsMuted) return 0;
            int index = (int)channel;
            return Mathf.Clamp(PlayerPrefs.GetInt(VolumeKeys[index], Defaults[index]), 0, 100);
        }

        internal static void SetPercent(SoundChannel channel, int value)
        {
            value = Mathf.Clamp(value, 0, 100);
            if (channel == SoundChannel.Effects)
            {
                // Keep the last audible value for the battle pause menu's unmute button.
                PlayerPrefs.SetInt(MuteKey, value == 0 ? 1 : 0);
                if (value > 0) PlayerPrefs.SetInt(VolumeKeys[(int)channel], value);
                EffectsChanged?.Invoke();
                return;
            }
            PlayerPrefs.SetInt(VolumeKeys[(int)channel], value);
        }

        internal static float Gain(SoundChannel channel) => Percent(channel) * .01f;

        internal static AudioSource Source(GameObject host)
        {
            var audio = host.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            return audio;
        }

        internal static AudioClip Clip(string name) => Resources.Load<AudioClip>(Folder + name);
    }
}
