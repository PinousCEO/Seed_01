#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SevenBells
{
    internal static class DungeonMenuLayoutRegression
    {
#if UNITY_EDITOR
        [MenuItem("Seven Bells/검증/커스텀 UI 렌더러")]
        internal static void CheckGraphicRenderers()
        {
            int count = 0;
            foreach (var type in TypeCache.GetTypesDerivedFrom<MaskableGraphic>())
            {
                if (type.IsAbstract || type.Assembly != typeof(MainMenu).Assembly) continue;
                bool required = false;
                foreach (RequireComponent attr in type.GetCustomAttributes(typeof(RequireComponent), true))
                    required |= attr.m_Type0 == typeof(CanvasRenderer) || attr.m_Type1 == typeof(CanvasRenderer)
                        || attr.m_Type2 == typeof(CanvasRenderer);
                Require(required, type.FullName + " missing CanvasRenderer requirement");
                count++;
            }
            Debug.Log($"커스텀 UI {count}종의 CanvasRenderer 의존성을 확인했습니다.");
        }

        const string Command = "Seven Bells/검증/열린 던전 지도 또는 설정창";
        [MenuItem(Command, true)]
        static bool CanCheck() => Application.isPlaying && (GameObject.Find("DungeonHall") || GameObject.Find("GuildSettings"));

        [MenuItem(Command)]
        static void CheckOpenPanel()
        {
            if (GameObject.Find("SweepReward") is GameObject reward)
            {
                CheckSweep(reward.GetComponentInParent<GuildPostcard>());
                return;
            }
            var settings = GameObject.Find("GuildSettings");
            if (settings) CheckSettings((RectTransform)settings.transform);
            else if (GameObject.Find("ChallengeSheet") is GameObject sheet) CheckSheet((RectTransform)sheet.transform);
            else CheckMap((RectTransform)GameObject.Find("Destinations").transform);
            Debug.Log("메뉴의 글자, 줄 간격, 안쪽 여백을 확인했습니다.");
        }

        const string JourneyCommand = "Seven Bells/검증/열린 원정 길잡이 또는 광장 건설";
        [MenuItem(JourneyCommand, true)]
        static bool CanCheckJourney() => Application.isPlaying && (GameObject.Find("JourneyGo") || GameObject.Find("SquareHeader"));

        [MenuItem(JourneyCommand)]
        static void CheckOpenJourney()
        {
            var view = GameObject.Find("JourneyGo") ?? GameObject.Find("SquareHeader");
            CheckJourney(view.GetComponentInParent<GuildPostcard>());
            Debug.Log("길잡이와 건설 화면의 배너 너비, 버튼 간격과 텍스트를 확인했습니다.");
        }

        const string PlazaCommand = "Seven Bells/검증/광장 배경 원본 비율";
        [MenuItem(PlazaCommand, true)]
        static bool CanCheckPlaza() => Application.isPlaying && GameObject.Find("RiverbankArt");

        [MenuItem(PlazaCommand)]
        static void CheckOpenPlaza()
        {
            CheckPlazaArt(GameObject.Find("RiverbankArt").transform);
            Debug.Log("광장의 그림 비율, 공사 시계와 부두 터치 범위를 확인했습니다.");
        }

        const string AmountCommand = "Seven Bells/검증/현재 메뉴 재화와 시계";
        [MenuItem(AmountCommand, true)]
        static bool CanCheckAmounts() => Application.isPlaying && UnityEngine.Object.FindFirstObjectByType<MainMenu>();

        [MenuItem(AmountCommand)]
        static void CheckOpenAmounts()
        {
            CheckAmounts();
            Debug.Log("현재 메뉴의 재화 수치, 시계, 아이콘과 영역을 확인했습니다.");
        }

        const string ResultCommand = "Seven Bells/검증/현재 원정 결과와 지급액";
        [MenuItem(ResultCommand, true)]
        static bool CanCheckResult() => Application.isPlaying && GameObject.Find("ExpeditionResult");

        [MenuItem(ResultCommand)]
        static void CheckOpenResult()
        {
            CheckResult(UnityEngine.Object.FindFirstObjectByType<SevenBellsGame>(),
                (RectTransform)GameObject.Find("ExpeditionResult").transform);
            Debug.Log("원정 결과의 단계, 목표, 지급액과 화면 여백을 확인했습니다.");
        }
#endif
        // Checking the outer rectangle alone missed a vertical stretch inside the roof strip.
        internal static void CheckPlazaArt(Transform bank)
        {
            Canvas.ForceUpdateCanvases();
            foreach(string name in new[]{"Skyline","UnbuiltRiverbank","RuinedBank","VillagePath"})
            {
                var layer=name=="Skyline"?GameObject.Find(name).transform:bank.Find(name);
                var image=layer.GetComponent<RawImage>();
                if(name=="VillagePath" && !image.enabled)continue;
                var mesh=image.canvasRenderer.GetMesh();
                Require(mesh && mesh.vertexCount>=4 && image.texture,name+" missing painting");
                var points=mesh.vertices;
                var uv=mesh.uv;
                var rt=image.rectTransform;
                var rect=rt.rect;
                var crop=image.uvRect;
                float sx=rt.TransformVector(Vector3.right*rect.width).magnitude/(image.texture.width*crop.width);
                float sy=rt.TransformVector(Vector3.up*rect.height).magnitude/(image.texture.height*crop.height);
                Require(sx>0 && Mathf.Abs(sx-sy)<sx*.001f,name+" nonuniform scale");
                for(int i=0;i<points.Length;i++)
                {
                    var target=Rect.NormalizedToPoint(rect,Rect.PointToNormalized(crop,uv[i]));
                    if(Vector2.Distance(target,(Vector2)points[i])>.5f)
                        throw new InvalidOperationException(name+" warped at "+uv[i]);
                }
            }
            var page=(RectTransform)GameObject.Find("PageContent").transform;
            var jobs=(RectTransform)bank.parent.Find("Construction");
            var blocked=new System.Collections.Generic.List<RectTransform>();
            foreach(string key in new[]{"PlazaMenu","DailyOrders","VillageBook","Weekend","TravelPass","JourneyGuideButton"})
            {
                var control=GameObject.Find(key);
                Require(control,"missing "+key);
                blocked.Add((RectTransform)control.transform);
            }
            var crystal=bank.parent.Find("Plot3/Fittings/RuneCrystal");
            if(crystal && crystal.GetComponent<RawImage>().isActiveAndEnabled)
                Require(!BoundsIn(page,(RectTransform)crystal).Overlaps(BoundsIn(page,(RectTransform)GameObject.Find("TravelPass").transform)),
                    "season pass covers rune crystal");
            var pier=jobs.Find("Worksite4");
            if(pier && pier.gameObject.activeInHierarchy)
                foreach(var actor in pier.GetComponentsInChildren<RawImage>())
                    if(actor.name.StartsWith("Carpenter"))blocked.Add(actor.rectTransform);
            foreach(RectTransform job in jobs)
            {
                var clock=(RectTransform)job.Find("Rim");
                if(!clock || !clock.gameObject.activeInHierarchy)continue;
                var bounds=BoundsIn(page,clock);
                Require(Inside(page.rect,bounds),job.name+" clock outside the page");
                foreach(var other in blocked)
                    Require(!bounds.Overlaps(BoundsIn(page,other)),job.name+" clock overlaps "+other.name);
                blocked.Add(clock);
            }
            var wharf=GameObject.Find("Visit4");
            var plaza=GameObject.Find("Visit8");
            if(wharf && plaza)
                Require(!BoundsIn(page,(RectTransform)plaza.transform).Overlaps(BoundsIn(page,(RectTransform)wharf.transform)),
                    "plaza intercepts wharf taps");
        }

        // Catch a return to hand-written prices even when the caller bypasses GuildIcons.
        internal static void CheckAmounts()
        {
            Canvas.ForceUpdateCanvases();
            var plain=new Regex(@"(?:금화|각인석|열쇠)\s*[+:×x−-]?\s*\d[\d,]*(?![\d,%])|\d[\d,]*\s*개?\s*(?:금화|각인석|열쇠)(?!금고)|/\s*시간|시간당");
            foreach(var label in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None)){
                if(!label.isActiveAndEnabled || label.canvasRenderer.GetInheritedAlpha()<.05f)continue;
                string copy=Regex.Replace(label.text??"","<[^>]+>","");
                Require(!copy.Contains("[[") && !plain.IsMatch(copy),label.name+" plain amount "+copy);
                if(!label.TryGetComponent<GuildIcons>(out _) || copy.Length!=0)continue;
                CheckLine(label);
                var row=label.transform.Find("Amounts");
                bool hasIcon=false;
                foreach(var art in row.GetComponentsInChildren<Graphic>()){
                    if(art is Text number){CheckLine(number);continue;}
                    hasIcon=true;
                    if(art is Image image)Require(image.sprite,art.name+" missing sprite");
                    if(art is RawImage clock)Require(clock.texture,art.name+" missing texture");
                }
                Require(hasIcon,label.name+" has no artwork");
            }
        }

        internal static void CheckResult(SevenBellsGame game, RectTransform result)
        {
            Canvas.ForceUpdateCanvases();
            var frame = (RectTransform)result.Find("Return");
            Require(Inside(result.rect, BoundsIn(result, frame)), "result outside safe area");
            var earned = game.PaidSupplies;
            var receipt = frame.Find("EarnedSupplies");
            Require((receipt != null) == earned.Any, "earned supplies visibility");
            if (earned.Any)
            {
                void Amount(string id, int expected)
                {
                    var cell = receipt.Find(id);
                    if (expected == 0) { Require(!cell, id + " shows an empty amount"); return; }
                    Require(cell && cell.Find("Icon").GetComponent<Image>().sprite, id + " missing icon");
                    Require(cell.Find("Amount").GetComponent<Text>().text == "+" + expected.ToString("N0"), id + " differs from payout");
                }
                Amount("Gold", earned.Gold);
                Amount("Stones", earned.Stones);
                Amount("Keys", earned.Keys);
            }
            var battle = game.Battle;
            if (battle.Dungeon > 0)
            {
                Require(frame.Find("ResultBanner/Result").GetComponent<Text>().text.StartsWith(battle.DungeonStage + "단계"), "wrong result stage");
                Require(frame.Find("RoomObjective/Progress").GetComponent<Text>().text == battle.RoomProgress, "lost puzzle progress");
            }
            foreach (var label in frame.GetComponentsInChildren<Text>()) CheckLine(label, label.name == "CardName" ? 2 : 1);
        }

        internal static void CheckSweep(GuildPostcard card)
        {
            Canvas.ForceUpdateCanvases();
            var frame = card.Sheet;
            var root = (RectTransform)card.transform;
            Require(Inside(root.rect,BoundsIn(root,frame)), "sweep outside safe area");
            var art = frame.Find("ResultBanner/Mask/Destination").GetComponent<RawImage>();
            Require(art.texture && art.uvRect.width > 0 && art.uvRect.height > 0, "missing sweep illustration");
            var rewards = (RectTransform)frame.Find("SweepReward");
            var actions = (RectTransform)frame.Find("Actions");
            var area = BoundsIn(frame,rewards);
            var bar = BoundsIn(frame,actions);
            Require(Mathf.Abs(area.xMin-bar.xMin)<.2f && Mathf.Abs(area.xMax-bar.xMax)<.2f, "reward and footer margins differ");
            Require(Mathf.Abs(bar.yMin-frame.rect.yMin-GuildPostcard.Margin)<.2f,"sweep bottom margin");
            Rect previous = new Rect();
            int index = 0;
            foreach (RectTransform cell in rewards)
            {
                var icon = BoundsIn(rewards,(RectTransform)cell.Find("Icon"));
                var count = BoundsIn(rewards,(RectTransform)cell.Find("Amount"));
                var name = BoundsIn(rewards,(RectTransform)cell.Find("Currency"));
                Require(Inside(rewards.rect,icon) && Inside(rewards.rect,count) && Inside(rewards.rect,name), "sweep item outside row");
                Require(name.yMin >= count.yMax-.2f, "reward name overlaps quantity");
                Require(index++==0 || previous.xMax <= icon.xMin, "reward art overlaps");
                previous=icon;
            }
            Require(index>0 && actions.Find("CloseButton").GetComponent<Button>().IsInteractable(), "missing supplies or confirmation");
            foreach(var label in frame.GetComponentsInChildren<Text>())CheckLine(label);
        }
        internal static void CheckMap(RectTransform list)
        {
            Canvas.ForceUpdateCanvases();
            var scroll=list.parent.GetComponent<ScrollRect>();
            Require(scroll && scroll.verticalScrollbar && scroll.verticalScrollbar.handleRect,
                "missing dungeon scroll indicator");
            var viewport=scroll.viewport;
            var bar=(RectTransform)scroll.verticalScrollbar.transform;
            Require(scroll.verticalScrollbarVisibility==ScrollRect.ScrollbarVisibility.AutoHide &&
                    BoundsIn(viewport,bar).xMin>=viewport.rect.xMax, "dungeon scrollbar overlaps destinations");
            var buttons = list.GetComponentsInChildren<Button>();
            Require(buttons.Length > 0 && buttons.Length <= DungeonChallenge.Count, "dungeon count");
            if (list.Find("KeyCache") || list.Find("KeyTower"))
                Require(buttons.Length == 3 && list.Find("KeyCache") && list.Find("KeyTower") && list.Find("SilentBelfry"),
                    "key route list incomplete");
            var prints = new System.Collections.Generic.HashSet<Texture>();
            Rect previous = default;
            foreach (var button in buttons)
            {
                var site = (RectTransform)button.transform;
                Rect area = BoundsIn(list, site);
                Require(Inside(list.rect, area) && area.height >= 88 && area.width >= 88, site.name + " touch area");
                Require(previous == default || previous.yMin >= area.yMax + 8, site.name + " card spacing");
                previous = area;
                var print = site.Find("Card/Banner/Print").GetComponent<RawImage>();
                Require(print.texture && prints.Add(print.texture), site.name + " missing or repeated illustration");
                var banner = BoundsIn(site, (RectTransform)site.Find("Card/Banner"));
                var footer = BoundsIn(site, (RectTransform)site.Find("Card/CardFoot"));
                Require(Inside(site.rect, banner) && Mathf.Abs(banner.yMin - footer.yMax) < .2f, site.name + " footer");
                var blocked=site.Find("Card/Banner/EntryBlocked");
                var challenge=site.Find("Card/CardFoot/Challenge");
                if(blocked){
                    var veil=blocked.GetComponent<Image>();
                    var caption=blocked.Find("LockCaption");
                    Require(veil && veil.color.a>.7f && caption && caption.Find("Locked") && caption.Find("Unavailable")
                            && !challenge,site.name+" lock state");
                    var name=BoundsIn(site,(RectTransform)caption.Find("DestinationName"));
                    var icon=BoundsIn(site,(RectTransform)caption.Find("Locked"));
                    var condition=caption.Find("Unavailable").GetComponent<Text>();
                    Require(name.xMax<=icon.xMin && icon.xMax<=BoundsIn(site,condition.rectTransform).xMin,
                        site.name+" lock caption overlap");
                    Require(System.Array.Exists(JourneyGuide.Route,step=>condition.text==JourneyGuide.Condition(step.Feature)),
                        site.name+" missing unlock condition");
                }else Require(!site.Find("Card/CardFoot/Dim") && !site.Find("Card/Banner/LockNotice"), site.name+" stale lock");
                foreach (var label in site.GetComponentsInChildren<Text>()) CheckLine(label);
            }
            var filters = list.parent.parent.Find("DungeonHeader/RewardFilters");
            foreach (var filter in filters.GetComponentsInChildren<Button>())
            {
                Require(((RectTransform)filter.transform).rect.height >= 88, filter.name + " filter target");
                CheckLine(filter.GetComponentInChildren<Text>());
            }
        }

        internal static void CheckSheet(RectTransform sheet)
        {
            Canvas.ForceUpdateCanvases();
            var body = (RectTransform)sheet.Find("StageInfo");
            foreach (var label in sheet.GetComponentsInChildren<Text>()) CheckLine(label, label.name == "StageRule" ? 2 : 1);
            Require(sheet.Find("DestinationView/Print").GetComponent<RawImage>().texture, "missing dungeon preview");
            foreach (var button in body.GetComponentsInChildren<Button>())
            {
                var area = BoundsIn(body, (RectTransform)button.transform);
                Require(Inside(body.rect, area) && area.height >= 87.9f, button.name + " stage control");
            }
            var actions = (RectTransform)sheet.parent.Find("ChallengeActions");
            foreach (var label in actions.GetComponentsInChildren<Text>()) CheckLine(label);
            Rect sweep = BoundsIn(actions, (RectTransform)actions.Find("SweepDungeon"));
            Rect enter = BoundsIn(actions, (RectTransform)actions.Find("EnterDestination"));
            Require(Inside(actions.rect,sweep) && Inside(actions.rect,enter) && sweep.xMax + 8 <= enter.xMin &&
                    sweep.height >= 88 && enter.height >= 88, "challenge action targets");
        }

        static bool Inside(Rect outer, Rect inner) => inner.xMin >= outer.xMin - .1f && inner.xMax <= outer.xMax + .1f &&
                                                     inner.yMin >= outer.yMin - .1f && inner.yMax <= outer.yMax + .1f;

        internal static void CheckSettings(RectTransform frame)
        {
            Canvas.ForceUpdateCanvases();
            var body = (RectTransform)frame.Find("SettingsBody");
            var title = BoundsIn(frame, (RectTransform)frame.Find("Title"));
            var close = BoundsIn(frame, (RectTransform)body.Find("Footer/CloseButton"));
            Require(Mathf.Abs(frame.rect.yMax-title.yMax - (close.yMin-frame.rect.yMin)) < .2f, "settings top and bottom padding");
            var documents = (RectTransform)body.Find("Documents");
            float above = BoundsIn(documents, (RectTransform)documents.Find("DocumentsHeading")).yMin;
            foreach (var document in new[] { "ReplayPrologue", "PrivacyPolicy", "SupportEmail", "TermsOfService" })
            {
                var row = (RectTransform)documents.Find(document);
                var bounds = BoundsIn(documents, row);
                Require(Inside(documents.rect, bounds) && bounds.yMax <= above && bounds.height >= 63.9f, document + " bounds");
                above = bounds.yMin;
                if (document != "TermsOfService")
                    Require(row.GetComponent<Button>().interactable, document + " inactive");
                var name = BoundsIn(frame, (RectTransform)row.Find("Name"));
                var status = BoundsIn(frame, (RectTransform)row.Find("Status"));
                Require(name.xMax + 15.9f <= status.xMin, document + " spacing");
                Require(Mathf.Abs(name.xMin-title.xMin) < .2f && Mathf.Abs(status.xMax-close.xMax) < .2f, document + " alignment");
            }
            foreach (var label in frame.GetComponentsInChildren<Text>()) CheckLine(label);
        }

        internal static void CheckJourney(GuildPostcard card)
        {
            Canvas.ForceUpdateCanvases();
            var sheet=card.Sheet;
            Rect Area(string path)=>BoundsIn(sheet,(RectTransform)sheet.Find(path));
            void Edges(Rect area,float padding,string label)
            {
                Require(Mathf.Abs(area.xMin-sheet.rect.xMin-padding)<.3f &&
                        Mathf.Abs(sheet.rect.xMax-area.xMax-padding)<.3f,label+" side margins");
            }
            void Gap(float value)=>Require(value>=12,"action gap "+value);
            Require(Inside(((RectTransform)card.transform).rect,BoundsIn((RectTransform)card.transform,sheet)),
                "journey sheet outside safe area");
            bool plaza=sheet.Find("SquareHeader");
            var banner=Area(plaza?"SquareHeader":"ResultBanner");
            Edges(banner,GuildPostcard.BannerInset,"banner");
            var title=Area(plaza?"SquareHeader/Square":"ResultBanner/Result");
            Require(Mathf.Abs(title.xMin-banner.xMin-GuildPostcard.Margin)<.3f,"title inset");
            if(plaza){
                if(sheet.Find("SquareHeader/Tag"))
                    Require(Mathf.Abs(title.xMin-Area("SquareHeader/Tag").xMin)<.3f,"plaza subtitle");
                Edges(Area("Bottom"),GuildPostcard.Margin,"construction footer");
                var build=sheet.Find("BuildFacilityLine/BuildFacility");
                if(build){
                    var timer=build.Find("Duration");
                    var clock=build.Find("Clock");
                    Require(clock && clock.GetComponent<RawImage>().texture && timer &&
                            timer.GetComponent<Text>().text.Contains(":"),"missing construction clock");
                    Require(BoundsIn(sheet,(RectTransform)clock).xMax<=BoundsIn(sheet,(RectTransform)timer).xMin,
                            "clock overlaps construction duration");
                }
            }else{
                var main=Area("JourneyGoLine/JourneyGo");
                var left=Area("BrowseLessons/Link0/Lesson0");
                var right=Area("BrowseLessons/Link1/Lesson1");
                var close=Area("Dismiss/CloseButton");
                Edges(main,GuildPostcard.Margin,"journey");
                Edges(Rect.MinMaxRect(left.xMin,left.yMin,right.xMax,right.yMax),GuildPostcard.Margin,"navigation");
                Edges(close,GuildPostcard.Margin,"dismiss");
                Require(Mathf.Abs(left.width-right.width)<.3f && Mathf.Abs(left.center.y-right.center.y)<.3f,
                    "navigation alignment");
                Gap(main.yMin-left.yMax);
                Gap(right.xMin-left.xMax);
                Gap(left.yMin-close.yMax);
                var background=sheet.Find("Dismiss/CloseButton").GetComponent<GuildPostcardGraphic>();
                Require(background && background.IsDismiss,"dismiss button style");
            }
            foreach(var label in sheet.GetComponentsInChildren<Text>())
                if(label.text.Length!=0)CheckLine(label,label.name=="JourneyLesson"?2:1);
        }

        // A Text rect can fit while its glyphs wrap or spill into the next control.
        static void CheckLine(Text label, int maxLines = 1)
        {
            var box = label.rectTransform.rect;
            // The measured row is checked as a unit here. The caller also checks every child value.
            if(label.TryGetComponent<GuildIcons>(out _) && label.text.Length==0){
                var amounts=(RectTransform)label.transform.Find("Amounts");
                Require(amounts && amounts.childCount>0 && amounts.localScale.x>0 &&
                    Inside(box,BoundsIn(label.rectTransform,amounts)),label.name+" amount outside label");
                return;
            }
            using (var generator = new TextGenerator(label.text.Length))
            {
                generator.Populate(label.text, label.GetGenerationSettings(box.size));
                Require(generator.lineCount >= 1 && generator.lineCount <= maxLines, $"{label.text} lines={generator.lineCount} box={box.size} type={label.fontSize}");
                int expected = 0, drawn = 0;
                var visible=label.supportRichText
                    ? System.Text.RegularExpressions.Regex.Replace(label.text,@"<color=#[0-9a-fA-F]{6}(?:[0-9a-fA-F]{2})?>|</color>|</?b>","")
                    : label.text;
                foreach (char ch in visible) if (!char.IsWhiteSpace(ch)) expected++;
                var verts = generator.verts;
                // The atlas leaves a sampling border around each glyph, measured in physical pixels.
                float pixelPadding = 2f / label.pixelsPerUnit;
                for (int i = 0; i + 3 < verts.Count; i += 4)
                {
                    Vector2 min = verts[i].position, max = min;
                    for (int j = 1; j < 4; j++)
                    {
                        min = Vector2.Min(min, verts[i+j].position);
                        max = Vector2.Max(max, verts[i+j].position);
                    }
                    if (max.x <= min.x || max.y <= min.y) continue;
                    drawn++;
                    min /= label.pixelsPerUnit;
                    max /= label.pixelsPerUnit;
                    Require(min.x >= box.xMin - pixelPadding && max.x <= box.xMax + pixelPadding &&
                            min.y >= box.yMin - pixelPadding && max.y <= box.yMax + pixelPadding, $"{label.text} glyph {min}/{max} outside {box}");
                }
                Require(drawn >= expected, label.text + " missing glyphs " + drawn + "/" + expected);
            }
        }

        static Rect BoundsIn(RectTransform parent, RectTransform child)
        {
            var corners = new Vector3[4];
            child.GetWorldCorners(corners);
            // The crystal rotates and a worker facing left has a negative X scale.
            Vector2 low=parent.InverseTransformPoint(corners[0]),high=low;
            for(int i=1;i<corners.Length;i++){
                Vector2 point=parent.InverseTransformPoint(corners[i]);
                low=Vector2.Min(low,point);
                high=Vector2.Max(high,point);
            }
            return Rect.MinMaxRect(low.x,low.y,high.x,high.y);
        }

        static void Require(bool success, string message)
        {
            if (!success) throw new InvalidOperationException("Menu layout: " + message);
        }
    }
}
#endif
