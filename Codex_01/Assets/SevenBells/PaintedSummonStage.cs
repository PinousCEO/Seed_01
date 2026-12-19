using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Paint directly into the canvas at its display resolution.
    public sealed class PaintedSummonStage : RawImage
    {
        const string Art = "Watermill/Atelier/";
        const float FirstHit = .97f, SecondHit = 2.08f;
        static readonly int Clock = Shader.PropertyToID("_Clock"), Age = Shader.PropertyToID("_Age");
        Material paint;
        AudioSource sound;
        AudioClip cue;
        bool smith;
        float elapsed, opened;
        int cuesPlayed;

        public float Duration => smith ? 3.85f : 7.6f;

        public void Rig(bool forge)
        {
            smith = forge;
            opened = Time.unscaledTime;
            raycastTarget = false;
            texture = GameContent.Load<Texture2D>(Art + (smith ? "SummonForge" : "SummonGrove"));
            paint = new Material(Resources.Load<Shader>(Art + (smith ? "PaintedForge" : "PaintedManor")));
            material = paint;
            if (smith)
                paint.SetTexture("_Tool", GameContent.Load<Texture2D>(Art + "SmithHammerGrip"));
            else
            {
                paint.SetTexture("_Garden", GameContent.Load<Texture2D>(Art + "ManorOrchard"));
                paint.SetTexture("_Residents", GameContent.Load<Texture2D>(Art + "ManorResidents"));
            }
            sound = GuildSettings.Source(gameObject);
            cue = GameContent.Load<AudioClip>(Art + (smith ? "HammerContact" : "FernRustle"));
            UpdatePaint();
        }

        public void Perform(float seconds)
        {
            elapsed = seconds;
            float nextCue = cuesPlayed == 0 ? (smith ? FirstHit : 1.08f) : (smith ? SecondHit : 2.74f);
            if (cuesPlayed < 2 && elapsed >= nextCue)
            {
                cuesPlayed++;
                sound.pitch = cuesPlayed == 1 ? .96f : 1.035f;
                if (cue) sound.PlayOneShot(cue, GuildSettings.Gain(SoundChannel.Effects) * (smith ? .58f : .19f));
            }
        }

        void LateUpdate() { if (paint) UpdatePaint(); }
        void UpdatePaint()
        {
            Vector2 size = rectTransform.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            float crop = size.x / size.y / ((float)texture.width / texture.height);
            float width = Mathf.Min(1, crop), height = Mathf.Min(1, 1 / crop);
            uvRect = new Rect((1-width)*.5f, (1-height)*.5f, width, height);
            paint.SetFloat(Clock, Time.unscaledTime - opened);
            paint.SetFloat(Age, elapsed);
        }

        protected override void OnDestroy()
        {
            if (paint) Destroy(paint);
            base.OnDestroy();
        }
    }
}
