using System;
using System.Collections;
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

        internal static void Play(Motif design, CanvasGroup menu, Action covered, bool enterBattle = false)
        {
            if (Playing) return;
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
            if (!wipe.ReadDesign(design) && (design == Motif.Chart || !wipe.ReadDesign(Motif.Chart)))
            {
                Debug.LogError("Missing tab transition artwork in " + Folder);
                covered();
                if (enterBattle) SceneManager.LoadSceneAsync("SevenBells");
                Destroy(screen);
                return;
            }
            wipe.sound = sheet.gameObject.AddComponent<AudioSource>();
            wipe.sound.playOnAwake = false;
            wipe.sound.clip = Resources.Load<AudioClip>(Folder + "PaperSweep");
            wipe.StartCoroutine(wipe.Run(covered, enterBattle));
        }

        bool ReadDesign(Motif design)
        {
            var image = Resources.Load<TextAsset>(Folder + design);
            var order = Resources.Load<TextAsset>(Folder + design + "Timing");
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

        IEnumerator Run(Action covered, bool enterBattle)
        {
            try
            {
                float duration = enterBattle ? .65f : .28f;
                yield return Sweep(false, duration);
                // Render a fully opaque frame before constructing a page or activating the battle scene.
                yield return null;
                covered();
                if (enterBattle)
                {
                    var load = SceneManager.LoadSceneAsync("SevenBells");
                    float earliestReveal = Time.unscaledTime + .4f;
                    yield return load;
                    while (Time.unscaledTime < earliestReveal) yield return null;
                }
                else yield return new WaitForSecondsRealtime(.06f);
                yield return Sweep(true, duration);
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
