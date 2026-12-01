using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static readonly Vector2 TopLeft = new Vector2(0, 1), Bottom = new Vector2(.5f, 0);
        static readonly Color32 ParchmentInk = new Color32(41, 60, 54, 255);
        static readonly Color32 TealInk = new Color32(37, 93, 85, 255);
        static readonly Color32 NavyInk = new Color32(28, 60, 78, 255);
        static readonly float[] DockCenters = { 49.33f, 144f, 240f, 360f, 480f, 576f, 670.67f };
        static readonly float[] PaperAngles = { 3f, -1.5f, 1f };
        RectTransform homeEmblem;
        Outline homeLabelEdge;

        void BuildPlazaChrome()
        {
            var content = UiKit.Rect("MenuContent", root);
            UiKit.Fill(content);
            menuContent = content.gameObject.AddComponent<CanvasGroup>();
            pages = UiKit.Rect("PageContent", content);

            var header = PlazaArt("Header", content, "header", TopLeft, 360, -62.5f, 720, 125);
            PlazaLabel(header.transform, "현재 위치", 17, new Color32(233,216,161,255), 106, -42, 176);
            currentLocation = PlazaLabel(header.transform, "", 26, new Color32(255,245,214,255), 106, -71, 174);
            gold = WalletValue(header.transform, "Silver", 438, 74);
            stones = WalletValue(header.transform, "Stones", 550, 54);
            keys = WalletValue(header.transform, "Keys", 661, 61);

            var dock = UiKit.Rect("NavigationDock", content);
            UiKit.Place(dock, Vector2.zero, new Vector2(1,0), Vector2.zero, new Vector2(0,162));
            for (int i=0; i<Navigation.Length; i++)
            {
                var page = (Page)i;
                var entry = Navigation[i];
                float x = DockCenters[i];
                float left = i == 0 ? 0 : (DockCenters[i-1] + x)*.5f;
                float right = i+1 == Navigation.Length ? 720 : (DockCenters[i+1] + x)*.5f;
                var face = UiKit.Rect("Nav" + page, dock).gameObject.AddComponent<Image>();
                face.color = Color.clear;
                Anchor(face.rectTransform, Vector2.zero, new Vector2((left+right)*.5f,81), new Vector2(right-left,162));
                var mount = UiKit.Rect("Artwork", face.transform);
                Anchor(mount, Vector2.zero, new Vector2(x-left,0), Vector2.zero);
                bool home = page == Page.Expedition;
                var iconParent = mount;
                if (home)
                {
                    homeEmblem = UiKit.Rect("ExpeditionEmblem", mount);
                    Anchor(homeEmblem, Bottom, Vector2.zero, Vector2.zero);
                    iconParent = homeEmblem;
                }
                else
                {
                    int pair = Mathf.Min(i, Navigation.Length-1-i);
                    var paper = PlazaArt("FoldedStationery", mount, "navigationPaper", Bottom, 0,
                        pair == 1 ? 57.33f : 60f, 93.33f, 85.33f);
                    bool mirror = i > (int)Page.Expedition;
                    paper.rectTransform.localEulerAngles = Vector3.forward * (mirror ? -PaperAngles[pair] : PaperAngles[pair]);
                    if (mirror) paper.rectTransform.localScale = new Vector3(-1,1,1);
                    var shadow = paper.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color32(47,40,33,92);
                    shadow.effectDistance = new Vector2(0,-2);
                    var mark = UiKit.Panel("CurrentPage", mount, TealInk, 2);
                    Anchor(mark.rectTransform, Bottom, new Vector2(0,26), new Vector2(24,2.5f));
                    tabMarks[i] = mark;
                }
                var light = UiKit.Rect(home ? "MapSelectionGlow" : "SelectionLight", iconParent).gameObject.AddComponent<Image>();
                light.material = home ? mapLight : selectionLight;
                light.raycastTarget = false;
                Anchor(light.rectTransform, Bottom, new Vector2(0,home ? 0 : 89),
                    home ? new Vector2(116,92) : new Vector2(94,88));
                tabLights[i] = light;
                var glyph = Picture("Icon", iconParent, entry.icon);
                Anchor(glyph.rectTransform, Bottom, Vector2.zero, Vector2.one*61);
                glyph.preserveAspect = true;
                var label = Text(mount, entry.label, 20, ParchmentInk, new Vector2(0,42),
                    TextAnchor.MiddleCenter, right-left, Bottom);
                label.rectTransform.sizeDelta = new Vector2(right-left,36);
                var edge = label.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color32(255,243,211,230);
                edge.effectDistance = new Vector2(.8f,-.8f);
                if (home) homeLabelEdge = edge;
                tabIcons.Add(glyph);
                tabLabels.Add(label);
                var button = Click(face, () => Open(page), tap: false);
                button.targetGraphic = glyph;
            }
        }

        static Image PlazaArt(string name, Transform parent, string key, Vector2 anchor,
            float x, float y, float width, float height)
        {
            var image = Picture(name, parent, "Plaza/" + key);
            Anchor(image.rectTransform, anchor, new Vector2(x, y), new Vector2(width, height));
            return image;
        }

        Text WalletValue(Transform parent, string name, float x, float width)
        {
            var text = Text(parent, "", 26, new Color32(255,244,206,255), new Vector2(x,-46),
                TextAnchor.MiddleCenter, width, TopLeft);
            text.name = name;
            FitLine(text, width, 38, 11);
            TextEdge(text, NavyInk, 1.4f);
            return text;
        }

        Text PlazaLabel(Transform parent, string copy, int size, Color color, float x, float y, float width)
        {
            var label = Text(parent, copy, size, color, new Vector2(x,y), TextAnchor.MiddleLeft,
                width, TopLeft, leftPivot:true);
            FitLine(label, width, size*1.55f, Mathf.Max(14, size-12));
            return label;
        }

        static void FitLine(Text text, float width, float height, int minimum)
        {
            text.rectTransform.sizeDelta = new Vector2(width,height);
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = minimum;
        }

        static void TextEdge(Text text, Color color, float size)
        {
            var edge = text.gameObject.AddComponent<Outline>();
            edge.effectColor = color;
            edge.effectDistance = new Vector2(size,-size);
        }

        void UpdatePlazaChrome(Page page)
        {
            currentLocation.text = Navigation[(int)page].location;
            if (page == Page.Expedition || page == Page.Gear || page == Page.Accessories || page == Page.Summon) UiKit.Fill(pages);
            else UiKit.Place(pages, Vector2.zero, Vector2.one, new Vector2(0,150), new Vector2(0,-102));

            for (int i=0; i<tabIcons.Count; i++)
            {
                bool selected = i == (int)page;
                bool home = i == (int)Page.Expedition;
                tabLights[i].gameObject.SetActive(selected);
                if (tabMarks[i]) tabMarks[i].gameObject.SetActive(selected);
                if (home)
                {
                    var map = tabIcons[i];
                    float width = selected ? 81 : 70.5f;
                    float height = width * map.sprite.rect.height / map.sprite.rect.width;
                    map.rectTransform.sizeDelta = new Vector2(width,height);
                    homeEmblem.anchoredPosition = Vector2.up * (66.67f + height*.5f);
                    tabLabels[i].rectTransform.anchoredPosition = new Vector2(0,46);
                    tabLabels[i].fontSize = selected ? 24 : 21;
                    tabLabels[i].color = selected ? new Color32(255,242,191,255) : Cream;
                    homeLabelEdge.effectColor = new Color32(48,56,58,255);
                    homeLabelEdge.effectDistance = new Vector2(1.65f,-1.65f);
                    continue;
                }
                tabIcons[i].rectTransform.anchoredPosition = new Vector2(0,selected ? 89 : 85.5f);
                tabIcons[i].rectTransform.sizeDelta = Vector2.one * (selected ? 66 : 61);
                tabLabels[i].fontSize = selected ? 21 : 20;
                tabLabels[i].color = selected ? new Color32(18,78,78,255) : new Color32(40,62,64,255);
            }
        }

        Text PlaqueLabel(Image button, string copy, int size, float x, float y, float width)
        {
            var label = Text(button.transform, copy, size, Cream, new Vector2(x,-y),
                TextAnchor.MiddleCenter, width, TopLeft);
            FitLine(label,width,size*1.6f,size-2);
            TextEdge(label,NavyInk,.8f);
            return label;
        }

        void Adventure()
        {
            int region = profile.Region;
            var supplies = PlazaArt("ExpeditionSupplies", pages, "supplies", TopLeft, 72,-180,136,136);
            var settings = PlazaArt("SettingsButton", pages, "settings", TopLeft, 662,-144,108,120);
            var ranking = PlazaArt("RankingButton", pages, "ranking", TopLeft, 662,-264,108,120);
            var tag = PlaqueLabel(supplies,"특가",18,33,26.5f,43);
            tag.rectTransform.localRotation = Quaternion.Euler(0,0,9);
            tag.GetComponent<Outline>().effectColor = new Color32(153,65,49,255);
            PlaqueLabel(supplies,"원정 보급",22,70,108,106);
            PlaqueLabel(settings,"설정",20,52,91,71);
            PlaqueLabel(ranking,"랭킹",20,52,89,71);
            Click(supplies, () => { shopSection=0; Open(Page.Shop); });
            Click(settings, ShowPlazaSettings);
            Click(ranking, ShowExpeditionRecords);
            var guide = PlazaArt("FieldGuideButton", pages, "guideFrame", TopLeft, 662,-384,108,120);
            var book = PlazaArt("GuideBook", guide.transform, "guide", TopLeft, 52,-44,64,64);
            book.preserveAspect = true;
            PlaqueLabel(guide,"도감",20,52,89,71);
            Click(guide, OpenGuide);

            var card = DestinationPhoto(region);
            var note = PlazaArt("DestinationNote", pages, "routeNote", Vector2.zero,477.5f,366,365,164);
            PlazaLabel(note.transform, $"다음 목적지 · {region+1}장", 20, TealInk,31,-30,306);
            PlazaLabel(note.transform, RaidCodex.Routes[region], 39, ParchmentInk,29,-69,310);
            int reward=region>=profile.AugmentProgress?ExpeditionProfile.FirstClearAccessory(region):-1;
            float lineY=reward>=0?-105:-121;
            PlazaLabel(note.transform, $"라운드 1 / {RaidCodex.Rounds(region)}", 23, TealInk,31,lineY,151);
            PlazaLabel(note.transform, "·  "+RegionalEncounter.Get(region,1).Phase, 21, new Color32(80,89,73,255),190,lineY,128);
            if(reward>=0)PlazaLabel(note.transform,"첫 클리어 · "+EquipmentCodex.Name(reward),19,TealInk,31,-134,299);
            StartCoroutine(SettlePostcard(card));
            if (region > 0) RegionArrow(region-1, "PreviousRegion", "‹", 33);
            if (region < profile.Unlocked) RegionArrow(region+1, "NextRegion", "›", 686);

            startButton = PlazaArt("DepartButton", pages, "depart", Bottom,0,213,340,110);
            var label = Text(startButton.transform, "원정 시작", 39, new Color32(255,251,230,255),
                new Vector2(0,12), TextAnchor.MiddleCenter, 300);
            TextEdge(label,new Color32(53,113,58,255),2);
            var stats=Text(startButton.transform,$"공격력 {profile.Attack(profile.Equipped)}  ·  성문 체력 {BellBattle.MaxHealth+profile.GearVitality}",
                17,Cream,new Vector2(0,-23),TextAnchor.MiddleCenter,265);
            stats.name="ExpeditionStats";
            FitLine(stats,265,25,15);TextEdge(stats,NavyInk,1);
            Click(startButton, () => Depart(0));
        }

        RectTransform DestinationPhoto(int region)
        {
            var photo = UiKit.Rect("DestinationPostcard", pages);
            Anchor(photo,Vector2.zero,new Vector2(200.5f,369),new Vector2(265,160));
            photo.localRotation = Quaternion.Euler(0,0,4);
            if (region == 0)
            {
                var illustration = Picture("Watermill",photo,"Plaza/watermillPostcard");
                UiKit.Fill(illustration.rectTransform);
                illustration.preserveAspect = true;
                var shadow = illustration.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color32(68,59,45,94);
                shadow.effectDistance = new Vector2(1,-4);
            }
            else
            {
                var paper = UiKit.Panel("PhotoFrame",photo,new Color32(255,241,206,255),6);
                UiKit.Fill(paper.rectTransform);
                var view = UiKit.Rect("RegionArt",paper.transform).gameObject.AddComponent<RawImage>();
                UiKit.Fill(view.rectTransform,8);
                view.raycastTarget = false;
                var art = destinations[region];
                view.texture = art;
                float aspect = (float)art.width/art.height;
                float frame = (265f-16)/(160f-16);
                var crop = aspect > frame ? new Vector2(frame/aspect,1) : new Vector2(1,aspect/frame);
                view.uvRect = new Rect((Vector2.one-crop)*.5f,crop);
            }
            return photo;
        }

        static IEnumerator SettlePostcard(RectTransform photo)
        {
            Vector2 end = photo.anchoredPosition;
            for (float t=0; t<1 && photo && photo.gameObject.activeInHierarchy; t+=Time.unscaledDeltaTime/.26f)
            {
                float rest = (1-t)*(1-t);
                photo.anchoredPosition = end + new Vector2(-10,4)*rest;
                photo.localRotation = Quaternion.Euler(0,0,4+3*rest);
                yield return null;
            }
            if (!photo) yield break;
            photo.anchoredPosition = end;
            photo.localRotation = Quaternion.Euler(0,0,4);
        }

        void RegionArrow(int region, string name, string mark, int x)
        {
            var face = UiKit.Panel(name,pages,NavyInk,24);
            Anchor(face.rectTransform,Vector2.zero,new Vector2(x,364),new Vector2(56,70));
            Text(face.transform,mark,40,Cream,new Vector2(0,3),TextAnchor.MiddleCenter,48);
            Click(face,() => { profile.SelectRegion(region); Refresh(); });
        }

        void ShowExpeditionRecords()
        {
            var ranked = Enumerable.Range(0,RaidCodex.Routes.Length).Where(i=>profile.Best(i)>0)
                .OrderByDescending(i=>profile.Best(i)).ThenBy(i=>i).Take(5).ToArray();
            float height = 234 + Mathf.Max(1,ranked.Length)*61;
            var panel = PlazaDialog("내 원정 랭킹",height);
            if (!panel) return;
            if (ranked.Length == 0)
                Text(panel,"아직 돌파 기록이 없습니다.",23,Cream,new Vector2(0,4),TextAnchor.MiddleCenter,480);
            for (int i=0;i<ranked.Length;i++)
            {
                int region = ranked[i];
                float y = -114-i*61;
                PlazaLabel(panel,$"{i+1}",22,Gold,38,y,45);
                PlazaLabel(panel,RaidCodex.Routes[region],24,Cream,90,y,260);
                var score=Text(panel,$"{profile.Best(region)}라운드",22,Muted,new Vector2(403,y),TextAnchor.MiddleRight,126,TopLeft);
                FitLine(score,126,40,17);
            }
        }

        RectTransform PlazaDialog(string title, float height)
        {
            if (overlay || leaving) return null;
            var dim = UiKit.Panel("ModalOverlay",root,new Color32(15,32,40,174),0);
            overlay = dim.rectTransform;
            UiKit.Fill(overlay);
            dim.raycastTarget = true;
            menuContent.interactable = false;
            menuContent.blocksRaycasts = false;
            var edge = UiKit.Panel("MetalTrim",overlay,new Color32(228,198,138,255),24);
            Anchor(edge.rectTransform,Vector2.one*.5f,Vector2.zero,new Vector2(510,height));
            var panel = UiKit.Panel("Panel",edge.transform,new Color32(39,69,79,255),22).rectTransform;
            UiKit.Fill(panel,4);
            Text(panel,title,33,Cream,new Vector2(0,-49),TextAnchor.MiddleCenter,450,new Vector2(.5f,1));
            var close = DialogButton(panel,"CloseButton","닫기", -height/2+58, ClosePlazaDialog);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(close.gameObject);
            return panel;
        }

        Button DialogButton(RectTransform parent, string name, string copy, float y, UnityAction action)
        {
            var face = UiKit.Panel(name,parent,new Color32(55,112,115,255),20);
            Anchor(face.rectTransform,Vector2.one*.5f,new Vector2(0,y),new Vector2(266,66));
            Text(face.transform,copy,26,Cream,Vector2.zero,TextAnchor.MiddleCenter,245);
            return Click(face,action);
        }

        void ClosePlazaDialog()
        {
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            overlay = null;
            menuContent.interactable = true;
            menuContent.blocksRaycasts = true;
        }
    }
}
