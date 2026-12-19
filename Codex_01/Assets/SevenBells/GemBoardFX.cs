using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public enum CombatCue { Swap, Return, Fire, Frost, Storm, Thorn, Light, Chain, Hit, Defeat, Discover, Level, Skill }
    public sealed class GemBoardFX : MonoBehaviour
    {
        public SevenBellsGame game;
        public Texture2D[] inkImpacts;
        public Texture2D elementalBreaks;
        [SerializeField] AudioClip matchChime;
        public AudioClip[] sounds;
        float nextContact, nextDefeat;
        int swaps, hits, defeats;
        public AudioSource chime;
        public Text combo;
        float captionEnd;
        public void Shatter(RuneMatch match,int chain)
        {
            if(!game.watermill || !GuildSettings.Motion)return;
            foreach(int cell in match.cells)
            {
                if(game.Battle.board.IceLayers(cell)>1)continue;
                game.watermill.Crack(cell,match.color,match.horizontal,cell==match.origin && match.cells.Count>=4);
            }
        }
        AudioClip CueClip(CombatCue cue)
        {
            int index = (int)cue;
            return sounds != null && (uint)index < (uint)sounds.Length ? sounds[index] : null;
        }
        public void PlayCue(CombatCue cue)
        {
            AudioClip clip = CueClip(cue);
            switch (cue)
            {
                case CombatCue.Swap:
                    int swap = swaps++ % 3;
                    if (swap == 0) GameSfx.Play(clip, .61f, priority: 145);
                    else GameSfx.Play(swap == 1 ? "Board/swap_b" : "Board/swap_c", .61f, priority: 145);
                    return;
                case CombatCue.Hit:
                    if (!ContactReady()) return;
                    int hit = hits++ % 3;
                    if (hit == 0) GameSfx.Play(clip, .44f, priority: 184);
                    else GameSfx.Play(hit == 1 ? "Board/hit_b" : "Board/hit_c", .44f, priority: 184);
                    return;
                case CombatCue.Defeat:
                    if (Time.unscaledTime < nextDefeat) return;
                    nextDefeat = Time.unscaledTime + .10f;
                    if (defeats++ % 2 == 0) GameSfx.Play(clip, .61f, priority: 146);
                    else GameSfx.Play("Board/defeat_b", .61f, priority: 146);
                    return;
            }
            GameSfx.Play(clip, .72f, priority: 147);
        }
        bool ContactReady()
        {
            if (Time.unscaledTime < nextContact) return false;
            nextContact = Time.unscaledTime + .085f;
            return true;
        }
        public void ArmorContact()
        {
            if (ContactReady()) GameSfx.Play("Board/armor", .56f, priority: 174);
        }
        public void Announce(int chain,int matched,int element=0,bool wildcard=false)
        {
            if (wildcard) GameSfx.Play("Board/wildcard", .70f, priority: 130);
            else if (matched >= 4) GameSfx.Play(matched >= 5 ? "Board/match_5" : "Board/match_4", .66f, priority: 142);
            else if (chain > 1)
            {
                // The cascade stays in the same chord as it climbs.
                float pitch = chain == 2 ? 1 : chain == 3 ? 1.125f : chain == 4 ? 1.25f : 1.5f;
                GameSfx.Play(CueClip(CombatCue.Chain), .62f, pitch, priority: 143);
            }
            else GameSfx.Play(matchChime,.47f,priority:160);
            combo.text=chain>1?chain+"연쇄":matched>=5?"대폭발":matched==4?"각인":"";
            captionEnd=Time.time+.68f;
        }
        public void Transmutation(BellBattle battle,IReadOnlyList<int> changed)
        {
            bool forged=false;
            foreach(int i in changed)forged|=battle.board.runes[i].essence;
            combo.text=HeroWeave.Elements[RaidCodex.Element(battle.ActiveHero)]+(forged?" 정수 생성":" 보석 변환");
            captionEnd=Time.time+.58f;
            if(forged)GameSfx.Play("Board/essence", .62f, priority: 142);
        }
        void Update()
        {
            bool showCombo = Time.time < captionEnd && !string.IsNullOrEmpty(combo.text);
            combo.enabled = showCombo;
            game.message.enabled = !showCombo;
            if (showCombo) combo.transform.localScale = Vector3.one * (1f + .5f * Mathf.Max(0, captionEnd - Time.time - .48f));
        }
    }
}
