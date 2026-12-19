using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MenuTileWipe : MaskableGraphic
    {
        internal enum Motif { Chart, Compass, Watermill, Forge, Sluice, Summon, Market }

        const string Folder = "TabTransitions/";
        const float ArtAspect = 9f / 16f;
        static MenuTileWipe active;
        internal static bool Playing => active;

        Texture2D illustration;
        AudioSource sound;
        CanvasGroup sourceMenu;
        bool menuWasInteractive;
        Motif motif;
        byte[] timing;
        int columns, rows;
        bool opening;
        float clock, tileDuration;
        public override Texture mainTexture => illustration ? illustration : base.mainTexture;

        internal static void Play(Motif design, CanvasGroup menu, Task prepare, Action<bool> onFailure, Action covered = null)
        {
            if (Playing) return;
            bool enterBattle = covered == null;
            var screen = new GameObject("TabTransitionCanvas", typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            if (enterBattle) DontDestroyOnLoad(screen);

            var sheet = UiKit.Rect("TileCurtain", screen.transform);
            UiKit.Fill(sheet);
            var wipe = sheet.gameObject.AddComponent<MenuTileWipe>();
            active = wipe;
            wipe.sourceMenu = menu;
            wipe.menuWasInteractive = menu.interactable;
            menu.interactable = false;
            wipe.maskable = false;
            wipe.raycastTarget = true;
            bool animated = wipe.ReadDesign(design) || (design != Motif.Chart && wipe.ReadDesign(Motif.Chart));
            if (!animated)
            {
                Debug.LogWarning("Missing tab transition artwork in " + Folder);
                wipe.enabled = false;
            }
            wipe.sound = sheet.gameObject.AddComponent<AudioSource>();
            wipe.sound.playOnAwake = false;
            wipe.sound.clip = GameContent.Load<AudioClip>(Folder + "PaperSweep");
            wipe.StartCoroutine(wipe.Run(prepare, onFailure, covered, animated));
        }

        bool ReadDesign(Motif design)
        {
            var image = GameContent.Load<TextAsset>(Folder + design);
            var order = GameContent.Load<TextAsset>(Folder + design + "Timing");
            if (!image || !order) return false;
            // One column count followed by (close, open) phase bytes per tile, starting at top left.
            timing = order.bytes;
            if (timing.Length < 3 || timing[0] == 0) return false;
            columns = timing[0];
            rows = (timing.Length - 1) / (columns * 2);
            if (rows == 0 || timing.Length != 1 + rows * columns * 2) return false;
            if (!illustration) illustration = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!ImageConversion.LoadImage(illustration, image.bytes, true)) return false;
            illustration.name = design.ToString();
            illustration.wrapMode = TextureWrapMode.Clamp;
            illustration.filterMode = FilterMode.Bilinear;
            motif = design;
            tileDuration = design switch
            {
                Motif.Chart => .23f,
                Motif.Watermill => .20f,
                Motif.Sluice => .20f,
                Motif.Forge => .21f,
                Motif.Market => .22f,
                _ => .24f
            };
            SetAllDirty();
            return true;
        }

        IEnumerator Run(Task prepare, Action<bool> onFailure, Action covered, bool animated)
        {
            try
            {
                bool enterBattle = covered == null;
                float duration = enterBattle ? .65f : .28f;
                if (animated) yield return Sweep(false, duration);
                yield return null;
                while (!prepare.IsCompleted) yield return null;
                if (prepare.IsFaulted || prepare.IsCanceled)
                {
                    if (prepare.IsFaulted) Debug.LogWarning("Content load failed: " + prepare.Exception.GetBaseException().Message);
                    if (animated) yield return Sweep(true, duration);
                    if (sourceMenu)
                    {
                        sourceMenu.interactable = menuWasInteractive;
                        sourceMenu = null;
                        onFailure(prepare.IsCanceled);
                    }
                    yield break;
                }
                if (enterBattle)
                {
                    var load = SceneManager.LoadSceneAsync("SevenBells");
                    float earliestReveal = Time.unscaledTime + .4f;
                    yield return load;
                    while (Time.unscaledTime < earliestReveal) yield return null;
                }
                else
                {
                    covered();
                    yield return new WaitForSecondsRealtime(.06f);
                }
                if (animated) yield return Sweep(true, duration);
            }
            finally
            {
                if (this && transform.parent) Destroy(transform.parent.gameObject);
            }
        }

        IEnumerator Sweep(bool reveal, float seconds)
        {
            opening = reveal;
            clock = 0;
            if (sound.clip && !GuildSettings.EffectsMuted)
            {
                sound.pitch = seconds > .5f ? 1f : 1.65f;
                sound.volume = (seconds > .5f ? .78f : .34f) * GuildSettings.Gain(SoundChannel.Effects);
                sound.Play();
            }
            float start = Time.unscaledTime;
            do
            {
                float t = Mathf.Clamp01((Time.unscaledTime - start) / seconds);
                clock = Mathf.Lerp(t, Mathf.SmoothStep(0, 1, t), .26f);
                SetVerticesDirty();
                if (t >= 1) break;
                yield return null;
            } while (true);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!illustration || (!opening && clock <= 0) || (opening && clock >= 1)) return;
            Rect area = GetPixelAdjustedRect();
            if (area.width < 1 || area.height < 1) return;
            float artWidth = Mathf.Min(area.width, area.height * ArtAspect);
            var artSize = new Vector2(artWidth, artWidth / ArtAspect);
            var paper = new Rect(area.center - artSize * .5f, artSize);
            if ((!opening && clock >= 1) || (opening && clock <= 0))
            {
                Quad(mesh, area, paper);
                return;
            }
            float unit = Mathf.Max(artWidth / columns, Mathf.Max(area.width, area.height) / 100f);
            int across = Mathf.CeilToInt(area.width / unit), down = Mathf.CeilToInt(area.height / unit);
            float left = area.center.x - across * unit * .5f, top = area.center.y + down * unit * .5f;
            for (int r = 0; r < down; r++)
            for (int c = 0; c < across; c++)
            {
                int col = Mathf.Min(columns - 1, (int)((c + .5f) * columns / across));
                int row = Mathf.Min(rows - 1, (int)((r + .5f) * rows / down));
                int index = 1 + 2 * (row * columns + col);
                float start = timing[index + (opening ? 1 : 0)] / 255f;
                float t = Mathf.Clamp01((clock - start * (1 - tileDuration)) / tileDuration);
                float amount = Mathf.SmoothStep(0, 1, t);
                if (opening) amount = 1 - amount;
                if (amount < .0004f) continue;
                float x = left + c * unit, y = top - r * unit, side = unit;
                if (amount < .9996f)
                {
                    side *= amount;
                    Vector2 pivot = new Vector2(.5f, .5f);
                    switch (motif)
                    {
                        case Motif.Chart:
                            pivot.Set(col < columns / 2 ? .18f : .82f, row < rows / 2 ? .18f : .82f); break;
                        case Motif.Watermill:
                            float angle = timing[index] * (2 * Mathf.PI / 255);
                            pivot += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .25f; break;
                        case Motif.Sluice: pivot.y = opening ? .24f : .81f; break;
                        case Motif.Market: pivot.x = col < columns / 2 ? .8f : .2f; break;
                    }
                    x += (unit - side) * pivot.x;
                    y -= (unit - side) * pivot.y;
                }
                Quad(mesh, new Rect(x, y - side, side, side), paper);
            }
        }

        static void Quad(VertexHelper mesh, Rect rect, Rect paper)
        {
            // UVs may extend beyond the paper on a wide or extra-tall display. Clamp sampling extends its edges.
            Vector2 lo = (rect.min - paper.min) / paper.size, hi = (rect.max - paper.min) / paper.size;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(rect.xMin, rect.yMin), Color.white, lo);
            mesh.AddVert(new Vector3(rect.xMin, rect.yMax), Color.white, new Vector2(lo.x, hi.y));
            mesh.AddVert(new Vector3(rect.xMax, rect.yMax), Color.white, hi);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMin), Color.white, new Vector2(hi.x, lo.y));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        protected override void OnDestroy()
        {
            if (sourceMenu) sourceMenu.interactable = menuWasInteractive;
            if (active == this) active = null;
            if (illustration) Destroy(illustration);
            base.OnDestroy();
        }
    }
}
