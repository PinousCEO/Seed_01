using System;
using Print = SevenBells.GuildPostcardGraphic.Print;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static SevenBells.GuildSettings;

namespace SevenBells
{
    internal sealed partial class BellPrologue : MonoBehaviour
    {
        const int PerPage = 5, Pages = 3;
        const float Width = 720, SheetHeight = 1040, Controls = 210, Beat = 1.72f;
        enum Style { Speech, Voice, Note, Sound, Strip }

        // Caption centres are measured from the lower left. Negative y anchors to the top.
        static readonly (string ko, string en, string sound, int width, int koSize, int enSize, Style style, int x, int y)[] Story = {
            ("일곱 종탑이 울리면 보석들이\n마을 둘레에 결계를 펼쳤어요.", "When all seven bells rang, the gems\ncast a shield around the village.", null, 420, 26, 22, Style.Note, 239, 77),
            ("하나, 둘, 셋!", "One, two, three!", null, 230, 28, 23, Style.Speech, 159, 62),
            ("넷, 다섯, 여섯!", "Four, five, six!", null, 238, 28, 24, Style.Speech, 183, 69),
            ("…일곱 번째는?", "…Only six?", null, 209, 26, 22, Style.Voice, 132, 62),
            ("그날은 마지막 종이 울리지 않아\n결계가 사라졌어요.", "That day the last bell fell silent.\nThe shield vanished.", "wind", 357, 24, 21, Style.Note, 231, 67),

            ("강가에서 다급한\n북소리가 들렸어요.", "A drum sounded\ndown by the river.", "stamp", 248, 24, 21, Style.Note, 151, 77),
            ("물레방아 쪽이야!", "By the mill!", "water", 258, 27, 25, Style.Voice, 197, 70),
            ("맷돌가재가 물레방앗간의\n수문을 열어젖혔어요.", "The Millstone Crayfish pried\nopen the mill’s floodgate.", "sweep", 334, 24, 21, Style.Note, 190, 81),
            ("다들 성문 안으로!", "Get inside the gates!", "latch", 264, 26, 22, Style.Voice, 156, 62),
            ("번뜩!", "GLARE!", "cut", 184, 39, 33, Style.Sound, 116, -86),

            ("성문이 무너진다!", "The gate’s giving way!", "stone", 298, 28, 23, Style.Voice, 509, 52),
            ("길드장님, 이 보석엔\n종의 힘이 남아 있어요!", "Guildmaster! These gems\nstill hold the bells’ magic!", null, 302, 25, 21, Style.Strip, 168, 48),
            ("같은 색 보석 세 개를\n한 줄로 맞춰요!", "Line up three gems\nof the same color!", "prism_rise", 302, 25, 21, Style.Strip, 168, 48),
            ("콰앙!", "BOOM!", "sweep", 194, 44, 36, Style.Sound, 155, 61),
            ("놈이 물러났다! 어서 수문을 잠그자!", "It’s retreating! Let’s close the floodgate!", "depart", 538, 26, 23, Style.Voice, 342, 49)
        };

        static readonly Color Ink = new Color32(53,32,30,255), Night = new Color32(14,48,58,255),
            Gold = new Color32(255,213,96,255), Cream = new Color32(255,248,217,255);
        static BellPrologue active;
        internal static bool IsPlaying => active;
        readonly CanvasGroup[] panels = new CanvasGroup[PerPage], bubbles = new CanvasGroup[PerPage];
        readonly Vector2[] resting = new Vector2[PerPage];
        static readonly float[] Pitches = { 1, 1.26f, 1.498f, 1.122f, 1.335f, 1.498f };
        int page, revealed, notes;
        float elapsed, lastPose;
        bool replay, turning;
        RawImage backdrop;
        RectTransform canvas, frame, sheet, header, footer, previous, advance;
        Text number, action;
        Action<bool> onClose;
        Vector2 lastSize, lastScreen;
        Rect lastSafe;

        internal static void Show(Transform parent, Action<bool> finished, bool replay)
        {
            if (IsPlaying) return;
            var root = UiKit.Panel("BellPrologue",parent,Night,0);
            UiKit.Fill(root.rectTransform);
            root.raycastTarget = true;
            active = root.gameObject.AddComponent<BellPrologue>();
            active.onClose = finished;
            try { active.Build((RectTransform)parent,replay); }
            catch (Exception e)
            {
                Debug.LogWarning("프롤로그를 열 수 없어 메뉴로 돌아갑니다. " + e.Message);
                active?.Finish(false);
            }
        }

        void Skip() => Finish(true,skipped:true);
        void Finish(bool read,bool skipped=false)
        {
            if (active != this) return;
            if(read && !replay)PlayJournal.Reach(PlayJournal.First.StoryDone,skipped);
            active = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
            onClose?.Invoke(read);
        }

        void OnDestroy()
        {
            if (active == this) active = null;
        }

        static RectTransform Box(RectTransform r, float x, float y, float w, float h)
        {
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,y);
            return r;
        }

        static Text Words(RectTransform parent,string name,string line,int size,Color color,float width,float height)
        {
            var label = UiKit.Label(name,parent,UiKit.SemiBold,size,color,TextAnchor.MiddleCenter);
            label.alignByGeometry = true;
            label.lineSpacing = .99f;
            label.text = line;
            Box(label.rectTransform,0,0,width,height);
            return label;
        }

        static RectTransform ButtonFace(string id,RectTransform parent,float x,float width,float height,
            Print print,UnityEngine.Events.UnityAction click)
        {
            var hit = UiKit.Panel(id,parent,Color.clear,0);
            hit.raycastTarget = true;
            Box(hit.rectTransform,x,0,width,height);
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = GuildTheme.Inlay(hit.transform,print);
            button.onClick.AddListener(click);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return hit.rectTransform;
        }

        void Build(RectTransform parent,bool isReplay)
        {
            canvas = parent;
            replay = isReplay;
            backdrop = UiKit.Rect("Hills",transform).gameObject.AddComponent<RawImage>();
            backdrop.texture = PlazaVillage.Ruins;
            backdrop.raycastTarget = false;
            backdrop.color = new Color32(57,83,89,255);
            UiKit.Fill(backdrop.rectTransform);
            frame = UiKit.Rect("Reader",transform);
            var paper = GuildPostcardGraphic.Make("Paper",frame,Print.Header);
            sheet = UiKit.Rect("Page",paper.transform);

            header = Box(UiKit.Rect("Chapter",frame),0,0,Width,92);
            var band = Box(UiKit.Rect("Ribbon",header),0,0,Width-12,78);
            GuildTheme.Inlay(band,Print.GuildTag);
            number = Words(header,"Number","",26,Gold,116,54);
            number.rectTransform.anchoredPosition = new(-282,1);
            Words(header,"Title",Copy("일곱 개의 종탑","The Seven Bell Towers"),English?31:38,Cream,404,70);
            var skip = ButtonFace("SkipPrologue",header,278,132,58,Print.Secondary,Skip);
            Words(skip,"SkipLabel",replay?Copy("닫기","Close"):Copy("건너뛰기","Skip"),23,Ink,126,54);

            footer = Box(UiKit.Rect("Reading",frame),0,0,Width,108);
            previous = ButtonFace("PreviousPrologue",footer,-220,216,82,Print.Secondary,Previous);
            Words(previous,"Earlier",Copy("이전 장","Previous"),29,Ink,196,66);
            advance = ButtonFace("AdvancePrologue",footer,0,414,84,Print.Primary,Advance);
            action = Words(advance,"Finish","",32,GuildTheme.BrassInk,316,68);
            action.rectTransform.anchoredPosition = new(-12,3);
            var arrow = Box(UiKit.Rect("Chevron",advance),153,3,28,36);
            PrologueInk.Layer(arrow,PrologueInk.Kind.Arrow).color = GuildTheme.BrassInk;
            Fit();
        }

        void Advance()
        {
            if (turning) { ShowAll(); return; }
            if (page == Pages-1) { Finish(true); return; }
            Turn(page+1,false);
        }

        void Previous()
        {
            if (page>0) Turn(page-1,true);
        }

        void Turn(int to,bool revisit)
        {
            page = to;
            try { DrawPage(revisit); }
            catch (Exception e)
            {
                Debug.LogWarning("프롤로그 페이지를 열 수 없습니다. " + e.Message);
                Finish(false);
            }
        }

        void DrawPage(bool revisit,bool refit=false)
        {
            for (int i=0;i<PerPage;i++)
            {
                if (panels[i])
                {
                    panels[i].gameObject.SetActive(false);
                    Destroy(panels[i].gameObject);
                }
                BuildPanel(i);
            }
            if (refit)
            {
                for (int i=0;i<revealed;i++) Pose(i,turning?elapsed-i*Beat:1);
                return;
            }
            number.text = (page+1)+" / "+Pages;
            previous.gameObject.SetActive(page>0);
            advance.anchoredPosition = new(page==0?0:121,0);
            if (revisit || !GuildSettings.Motion) { ShowAll(); return; }
            action.text = Copy("한 번에 보기","Show all");
            lastPose = -1;
            elapsed = 0;
            notes = 0;
            revealed = 0;
            turning = true;
            Step();
        }

        void ShowAll()
        {
            turning = false;
            revealed = PerPage;
            for (int i=0;i<PerPage;i++) Pose(i,1);
            action.text = page<Pages-1 ? Copy("다음 장","Next page")
                : replay ? Copy("돌아가기","Return") : Copy("광장으로","To the plaza");
        }

        void Pose(int i,float t)
        {
            var cut = panels[i];
            float enter = Mathf.Clamp01(t/.32f);
            float lift = Mathf.Pow(1-enter,3);
            cut.alpha = Mathf.SmoothStep(0,1,enter);
            var r = (RectTransform)cut.transform;
            // The three impacts land from above, settling into the same frame as a skipped reveal.
            bool strike = (page*PerPage+i) is 7 or 10 or 13;
            r.anchoredPosition = resting[i]+Vector2.down*((strike ? -3 : 16)*lift);
            r.localScale = Vector3.one*(1+(strike ? .04f : -.065f)*lift);
            var speech = bubbles[i];
            float pop = Mathf.Clamp01((t-.16f)/.25f);
            speech.alpha = Mathf.SmoothStep(0,1,pop);
            speech.transform.localScale = Vector3.one*(.76f+.24f*UiKit.Back(pop));
        }

        void Step()
        {
            if (revealed<PerPage && elapsed>=revealed*Beat)
            {
                var story = Story[page*PerPage+revealed];
                ++revealed;
                if (story.sound!=null) GameSfx.Play("Guild/"+story.sound,.28f);
            }
            // Only six bells ring. The gems still hold a charge, but the seventh tower stays silent.
            if (page==0 && notes<6 && elapsed>=Beat*(1+notes/3)+.14f+notes%3*.41f)
            {
                GameSfx.Play("Guild/prologue_bell",.26f,Pitches[notes],(notes-2.5f)*.09f);
                notes++;
            }
            float t = elapsed-(revealed-1)*Beat;
            if (revealed==PerPage && t>=.41f) ShowAll();
            else if (lastPose < (revealed-1)*Beat+.41f) Pose(revealed-1,t);
            lastPose = elapsed;
        }

        void Fit()
        {
            Rect safe = Screen.safeArea;
            Vector2 size = canvas.rect.size, screen = new Vector2(Screen.width,Screen.height);
            if (size.x<=0 || size.y<=0 || screen.x<=0 || screen.y<=0 || safe.width<=0 || safe.height<=0) return;
            if (safe==lastSafe && size==lastSize && screen==lastScreen) return;
            lastSize = size; lastScreen = screen; lastSafe = safe;
            backdrop.uvRect = WatermillArt.Cover(backdrop.texture,size.x/size.y);
            var unit = size / screen;
            var space = Vector2.Scale(safe.size,unit);
            float scale = Mathf.Min(space.x/Width,space.y/(SheetHeight+Controls+24));
            float height = Mathf.Min(space.y/scale,1490);
            frame.localScale = Vector3.one*scale;
            Box(frame,0,0,Width,height);
            frame.anchoredPosition = Vector2.Scale(safe.center-screen*.5f,unit);
            header.anchoredPosition = Vector2.up*(height*.5f-46);
            footer.anchoredPosition = Vector2.down*(height*.5f-59);
            float h = height-Controls-24;
            Box((RectTransform)sheet.parent,0,13,Width,h+24);
            Box(sheet,0,0,Width-36,h);
            DrawPage(false,panels[0]!=null);
        }

        void Update()
        {
            Fit();
            var keyboard = Keyboard.current;
            if (keyboard!=null)
            {
            if (keyboard.escapeKey.wasPressedThisFrame) { Skip(); return; }
                if (keyboard.leftArrowKey.wasPressedThisFrame) { Previous(); return; }
                if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.rightArrowKey.wasPressedThisFrame) { Advance(); return; }
            }
            if (!turning) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime,.10f);
            Step();
        }
    }
}
