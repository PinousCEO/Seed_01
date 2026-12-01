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
        public AudioClip[] sounds;
        float nextContact, nextDefeat;
        int swaps, hits, defeats;
        public AudioSource chime;
        public Text combo;
        readonly List<Burst> pool = new List<Burst>();
        float captionEnd;
        sealed class Burst
        {
            public RectTransform root;
            public RawImage flash, stamp;
            public readonly RawImage[] chips = new RawImage[4];
            public int row, element;
            public bool origin;
            public float age, strength;
        }
        RawImage Layer(Transform parent,string label,float size)
        {
            var obj=new GameObject(label,typeof(RectTransform),typeof(RawImage));
            obj.transform.SetParent(parent,false);
            var image=obj.GetComponent<RawImage>();
            image.rectTransform.sizeDelta=Vector2.one*size;image.raycastTarget=false;
            return image;
        }
        Burst Acquire()
        {
            foreach(var item in pool) if(!item.root.gameObject.activeSelf)return item;
            var burst=new Burst();
            var obj=new GameObject("GemBurst",typeof(RectTransform));
            burst.root=(RectTransform)obj.transform;burst.root.SetParent(transform,false);
            for(int i=0;i<4;i++)burst.chips[i]=Layer(burst.root,"CrystalShard",36);
            burst.flash=Layer(burst.root,"Flash",120);burst.flash.texture=elementalBreaks;
            burst.stamp=Layer(burst.root,"InkStreak",95);
            pool.Add(burst);return burst;
        }
        public void Shatter(RuneMatch match,int chain)
        {
            foreach(int cell in match.cells)
            {
                var b=Acquire();b.age=0;b.root.gameObject.SetActive(true);
                b.root.position=game.tiles[cell].transform.position;
                b.strength=match.cells.Count>=4 || chain>=2 ? 1.32f : 1;
                b.row=cell!=match.origin?match.color:match.wildcard || match.cells.Count>=5?5:match.cells.Count==4?7:match.color;
                b.element=match.color;
                b.origin=cell==match.origin;
                if (b.origin && (chain > 1 || match.cells.Count >= 4))
                {
                    var origin=(Vector2)((RectTransform)transform).InverseTransformPoint(b.root.position);
                    origin-=((RectTransform)transform).rect.center;
                    MangaImpact.Play(transform, origin, 172*b.strength, match.color, 4, .47f, echo:true);
                }
                b.stamp.texture=inkImpacts[b.row];
                b.stamp.rectTransform.localRotation=Quaternion.Euler(0,0,((cell*13)%27)-13);
                b.stamp.rectTransform.sizeDelta=Vector2.one*(cell==match.origin?174f:77f)*b.strength;
                SetFrame(b,0);
                b.flash.rectTransform.sizeDelta=Vector2.one*(cell==match.origin?155:101)*b.strength;
                var piece=game.runeIcons[cell].sprite;
                for(int i=0;i<4;i++)
                {
                    var chip=b.chips[i];chip.texture=piece.texture;
                    Rect source=piece.textureRect;
                    chip.uvRect=new Rect((source.x+(i%2)*source.width*.5f)/piece.texture.width,(source.y+(i/2)*source.height*.5f)/piece.texture.height,source.width*.5f/piece.texture.width,source.height*.5f/piece.texture.height);
                    chip.color=Color.white;chip.rectTransform.localScale=Vector3.one;
                    chip.rectTransform.localRotation=Quaternion.identity;
                    chip.rectTransform.anchoredPosition=new Vector2(i%2==0?-16:16,i<2?-16:16);
                }
            }
        }
        void SetFrame(Burst b,float t)
        {
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, 1, t));
            b.flash.color = new Color(1,1,1,fade * (b.origin ? 1f : .74f));
            b.flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(.78f, 1.2f, 1-(1-t)*(1-t));
            b.flash.uvRect=new Rect(Mathf.Min(5,(int)(t*6))/6f,(4-b.element)/5f,1f/6f,1f/5f);
            float pop=t<.22f?Mathf.Lerp(.22f,1.12f,t/.22f):Mathf.Lerp(1.12f,.93f,(t-.22f)/.78f);
            b.stamp.rectTransform.localScale=Vector3.one*pop;
            b.stamp.color=new Color(1,1,1,1-Mathf.InverseLerp(.34f,.93f,t));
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
            PlayCue((CombatCue)((int)CombatCue.Fire+element));
            if (wildcard) GameSfx.Play("Board/wildcard", .70f, priority: 130);
            else if (matched >= 4) GameSfx.Play(matched >= 5 ? "Board/match_5" : "Board/match_4", .66f, priority: 142);
            else if (chain > 1)
            {
                // The cascade stays in the same chord as it climbs.
                float pitch = chain == 2 ? 1 : chain == 3 ? 1.125f : chain == 4 ? 1.25f : 1.5f;
                GameSfx.Play(CueClip(CombatCue.Chain), .62f, pitch, priority: 143);
            }
            combo.text=chain>1?chain+"연쇄":matched>=5?"대폭발":matched==4?"각인":"";
            captionEnd=Time.time+.68f;
        }
        public void Transmutation(BellBattle battle,IReadOnlyList<int> changed)
        {
            bool forged=false;
            int element=RaidCodex.Element(battle.ActiveHero);
            var layer=(RectTransform)transform;
            foreach(int i in changed)
            {
                bool essence=battle.board.runes[i].essence;
                forged|=essence;
                var point=(Vector2)layer.InverseTransformPoint(game.tiles[i].transform.position)-layer.rect.center;
                MangaImpact.Play(layer,point,essence?132:88,element,7,.39f,echo:!essence);
            }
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
            foreach(var b in pool)
            {
                if(!b.root.gameObject.activeSelf)continue;
                b.age+=Time.deltaTime;float t=b.age/.44f;
                if(t>=1){b.root.gameObject.SetActive(false);continue;}
                SetFrame(b,t);
                for(int i=0;i<4;i++)
                {
                    float side=i%2==0?-1:1,lift=i<2?29:72;
                    var chip=b.chips[i];var rt=chip.rectTransform;
                    rt.anchoredPosition=new Vector2(side*(15+57*t*b.strength), (i<2?-12:12)+lift*t-88*t*t);
                    rt.localRotation=Quaternion.Euler(0,0,side*t*(55+20*i));
                    rt.localScale=Vector3.one*(1-.66f*t);
                    chip.color=new Color(1,1,1,Mathf.Clamp01((1-t)*2.7f));
                }
            }
        }
    }
}
