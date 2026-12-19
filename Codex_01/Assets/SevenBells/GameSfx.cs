using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    // One short-lived sound bank per scene. Music and cinematic sources have their own lifetimes.
    internal sealed class GameSfx : MonoBehaviour
    {
        const int MaxVoices = 12;
        const string Folder = "Audio/SFX/";
        struct Voice
        {
            public AudioSource source;
            public double started;
            public float level;
        }

        static GameSfx bank;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Voice[] voices = new Voice[MaxVoices];
        int count;
        float gain;

        static GameSfx Bank => bank ? bank : bank = new GameObject("Game sound effects").AddComponent<GameSfx>();

        internal static void Warm(string key) => Bank.LoadClip(key);
        internal static AudioClip Clip(string key) => Bank.LoadClip(key);

        // The installed desktop player can also pick up the new short PCM sounds
        // before its Resources archive is rebuilt. Only the bank owns these clips.
#if (UNITY_STANDALONE || UNITY_STANDALONE_WIN) && !UNITY_EDITOR
        readonly List<AudioClip> localClips = new();

        AudioClip DesktopEffect(string key)
        {
            if (!key.StartsWith("Guild/", System.StringComparison.Ordinal)) return null;
            string name = key.Substring(6);
            if (name != System.IO.Path.GetFileName(name)) return null;
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "GuildSFX", name + ".wav");
            if (!System.IO.File.Exists(path)) return null;
            try
            {
                // Exact format produced by Tools/Audio/bake_guild.py, mono S16LE.
                using var file = System.IO.File.OpenRead(path);
                if (file.Length <= 44 || file.Length > 262144 || file.Length % 2 != 0) return null;
                using var reader = new System.IO.BinaryReader(file);
                if (reader.ReadUInt32() != 0x46464952 || reader.ReadInt32() != file.Length - 8 ||
                    reader.ReadUInt32() != 0x45564157 || reader.ReadUInt32() != 0x20746d66 ||
                    reader.ReadInt32() != 16 || reader.ReadInt16() != 1 || reader.ReadInt16() != 1 ||
                    reader.ReadInt32() != 32000 || reader.ReadInt32() != 64000 ||
                    reader.ReadInt16() != 2 || reader.ReadInt16() != 16 ||
                    reader.ReadUInt32() != 0x61746164 || reader.ReadInt32() != file.Length - 44) return null;
                var samples = new float[(file.Length - 44) / 2];
                for (int i=0; i<samples.Length; ++i) samples[i] = reader.ReadInt16() / 32768f;
                var clip = AudioClip.Create(name, samples.Length, 1, 32000, false);
                if (!clip.SetData(samples, 0)) { Destroy(clip); return null; }
                localClips.Add(clip);
                return clip;
            }
            catch (System.Exception e) when (e is System.IO.IOException || e is System.UnauthorizedAccessException)
            {
                Debug.LogWarning("Cannot load " + key + " " + e.Message);
                return null;
            }
        }

        void OnDestroy()
        {
            foreach (var clip in localClips) if (clip) Destroy(clip);
        }
#endif

        AudioClip LoadClip(string key)
        {
            if (!clips.TryGetValue(key, out var clip))
            {
                clip = GameContent.Load<AudioClip>(Folder + key);
#if (UNITY_STANDALONE || UNITY_STANDALONE_WIN) && !UNITY_EDITOR
                if (!clip) clip = DesktopEffect(key);
#endif
                clips.Add(key, clip);
                if (!clip) Debug.LogWarning("Missing sound effect: " + key, this);
            }
            return clip;
        }

        internal static void Play(string key, float volume = 1f, float pitch = 1f, float pan = 0f, int priority = 128)
        {
            var current = Bank;
            if (current.gain > 0 && volume > 0)
                current.StartVoice(current.LoadClip(key), volume, pitch, pan, priority);
        }

        internal static void Play(AudioClip clip, float volume = 1f, float pitch = 1f, float pan = 0f, int priority = 128)
        {
            if (!clip || volume <= 0) return;
            var current = Bank;
            if (current.gain > 0) current.StartVoice(clip, volume, pitch, pan, priority);
        }

        void OnEnable()
        {
            gain = GuildSettings.Gain(SoundChannel.Effects);
            GuildSettings.EffectsChanged += UpdateGain;
        }

        void OnDisable() => GuildSettings.EffectsChanged -= UpdateGain;

        void UpdateGain()
        {
            gain = GuildSettings.Gain(SoundChannel.Effects);
            for (int i = 0; i < count; i++)
            {
                var source = voices[i].source;
                source.volume = voices[i].level * gain;
                if (gain == 0) source.Stop();
            }
        }

        void StartVoice(AudioClip clip, float volume, float pitch, float pan, int priority)
        {
            if (!clip || AudioListener.pause) return;
            int free = -1, replace = -1, busy = 0, repeats = 0;
            double now = AudioSettings.dspTime;
            for (int i = 0; i < count; i++)
            {
                var voice = voices[i];
                if (!voice.source.isPlaying)
                {
                    if (free < 0) free = i;
                    continue;
                }
                busy++;
                if (voice.source.clip == clip && (++repeats >= 2 || now - voice.started < .055)) return;
                if (replace < 0 || voice.source.priority > voices[replace].source.priority ||
                    (voice.source.priority == voices[replace].source.priority && voice.started < voices[replace].started))
                    replace = i;
            }
            if (free < 0)
            {
                if (count < MaxVoices)
                {
                    free = count++;
                    voices[free].source = GuildSettings.Source(gameObject);
                }
                else
                {
                    if (voices[replace].source.priority < priority) return;
                    free = replace;
                    voices[free].source.Stop();
                }
            }
            ref var next = ref voices[free];
            var source = next.source;
            // Leave transient headroom as the board, impact and companion layers accumulate.
            next.level = Mathf.Clamp01(volume) * .88f / Mathf.Sqrt(1f + busy * .33f);
            next.started = now;
            source.clip = clip;
            source.priority = Mathf.Clamp(priority, 0, 256);
            source.pitch = Mathf.Clamp(pitch, .5f, 2f);
            source.panStereo = Mathf.Clamp(pan, -1f, 1f);
            source.volume = next.level * gain;
            source.Play();
        }
    }
}
