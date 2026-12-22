using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Print = SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        void ShowMergeResults(int steps, List<GearItem> items)
        {
            if (items.Count == 0 || overlay) return;
            Refresh();
            ClearExit();
            menuContent.interactable = menuContent.blocksRaycasts = false;
            var shade = UiKit.Rect("Result", root).gameObject.AddComponent<SummonResultShade>();
            overlay = shade.rectTransform;
            UiKit.Fill(overlay);
            shade.raycastTarget = true;

            bool single = items.Count == 1;
            int columns = items.Count == 2 || items.Count == 4 ? 2 : 3;
            int rows = (items.Count + columns - 1) / columns;
            const float pitch = 250;
            float bodyHeight = single ? 460 : Mathf.Min(2,rows)*pitch;
            float height = 142 + bodyHeight + 130;
            var sheet = GuildPostcardGraphic.Make("LootJournal", overlay, Print.SettingsPaper).rectTransform;
            Anchor(sheet, Middle, Vector2.down*12, new Vector2(620, height));
            var crest = GuildPostcardGraphic.Make("Crest", sheet, Print.SettingsBezel).rectTransform;
            Anchor(crest, new Vector2(.5f,1), Vector2.zero, Vector2.one*88);
            var emblem = GuildNavigationEmblem.Make(crest, tab);
            Anchor(emblem.rectTransform, Middle, Vector2.up, Vector2.one*60);
            string title = steps > 1 ? $"합성 {steps}회 완료" : "합성 완료";
            var heading = SummonLabel(sheet, "ResultTitle", title, 0, height*.5f-72, 198, 38, GuildPostcardGraphic.IvoryType);
            FitLine(heading, 182, 56, 22);
            RewardShadow(heading, 2);
            var body = UiKit.Rect("MergeResults", sheet);
            Anchor(body, Middle, Vector2.down*6, new Vector2(578, bodyHeight));
            if (single)
            {
                var hero = BuildMergeSlot(body, true);
                BindMergeSlot(hero, items[0], 0);
                if(GuildSettings.Motion){
                    var landed=hero.icon.rectTransform;
                    hero.icon.enabled=false;
                    PickupFlight.Make(body).Send(3,hero.icon.sprite,Vector2.down*120,landed,.06f,new Vector2(-94,30),()=>{
                        hero.icon.enabled=true;
                        GuildGlint.Scatter(landed);
                    });
                }
                GuildMotion.Enter(hero.ribbon.rectTransform, Vector2.down*12, .78f, .18f, .24f, true);
            }
            else BuildMergeGrid(body, items, rows, columns, pitch);

            var confirm = Button(sheet, "ConfirmButton", "확인", Gold, Vector2.up*77,
                new Vector2(326, 78), 32, DismissPlaza, Bottom);
            GuildMotion.Open(overlay, sheet);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(confirm.gameObject);
        }

        sealed class MergeSlot
        {
            public RectTransform root;
            public Image icon;
            public GuildPostcardGraphic stage, ribbon;
            public Text grade, name, level;
            public int index = -1;
        }

        MergeSlot BuildMergeSlot(RectTransform parent, bool hero, float width = 548)
        {
            var slot = new MergeSlot { root = UiKit.Rect("Reward", parent) };
            Anchor(slot.root, Middle, Vector2.zero, new Vector2(width, hero ? 460 : 250));
            slot.stage = GuildPostcardGraphic.Make("Setting", slot.root, Print.MergeStage);
            Anchor(slot.stage.rectTransform, Middle, Vector2.up*(hero ? 56 : 39), new Vector2(width,hero ? 344 : 164));
            slot.icon = Exhibit(slot.stage.transform, "LootItem", null, 0, hero ? 7 : 6, hero ? 202 : 96);
            RewardShadow(slot.icon, hero ? 6 : 3);
            if (!hero)
            {
                slot.level = SummonLabel(slot.stage.transform, "Level", "", 28-width*.5f, 58, 47, 20, GuildTheme.Amber);
                RewardShadow(slot.level, 2);
            }
            slot.ribbon = GuildPostcardGraphic.Make("Rarity", slot.root, Print.MergeRibbon);
            Anchor(slot.ribbon.rectTransform, Middle, Vector2.down*(hero ? 104 : 39),
                hero ? new Vector2(308,74) : new Vector2(148,45));
            slot.grade = SummonLabel(slot.ribbon.transform, "Grade", "", 0, 1, hero ? 120 : 60,
                hero ? 31 : 21, Color.white);
            RewardShadow(slot.grade, 2);
            slot.name = SummonLabel(slot.root, "ItemName", "", 0, hero ? -184 : -89,
                width-12, hero ? 37 : 22, GuildPostcardGraphic.WalnutInk);
            FitLine(slot.name, width-12, hero ? 66 : 36, hero ? 24 : 15);
            slot.name.lineSpacing = .94f;
            return slot;
        }

        static void BindMergeSlot(MergeSlot slot, GearItem item, int index)
        {
            if (slot.index == index) return;
            if (slot.index >= 0) GuildMotion.Stop(slot.icon.rectTransform);
            slot.index = index;
            var tint = EquipmentCodex.TierColors[item.tier];
            slot.stage.ink = slot.ribbon.ink = tint;
            slot.stage.SetVerticesDirty();
            slot.ribbon.SetVerticesDirty();
            slot.grade.text = EquipmentCodex.TierNames[item.tier];
            slot.icon.name = "LootItem" + index;
            slot.icon.sprite = EquipmentIcon(item.id);
            string level = item.level > 0 ? "+" + item.level : "";
            slot.name.text = EquipmentCodex.Name(item.id);
            if (slot.level) slot.level.text = level;
            else if (level.Length > 0) slot.name.text += $" <color=#126164>{level}</color>";
        }

        void BuildMergeGrid(RectTransform view, List<GearItem> items, int rows, int columns, float pitch)
        {
            float cellWidth = columns == 2 ? 230 : 178;
            var list = UiKit.Rect("ItemList", view);
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(.5f, 1);
            list.sizeDelta = new Vector2(view.sizeDelta.x, rows*pitch);
            list.anchoredPosition = Vector2.zero;
            // Allow for partial rows at both edges of the viewport.
            int poolRows = Mathf.CeilToInt(view.sizeDelta.y/pitch) + 2;
            int capacity = Mathf.Min(items.Count, poolRows*columns);
            var slots = new MergeSlot[capacity];
            for (int i=0; i<capacity; i++) slots[i] = BuildMergeSlot(list, false, cellWidth);
            int first = -1;
            void BindRows()
            {
                int start = Mathf.Clamp(Mathf.FloorToInt(list.anchoredPosition.y/pitch)-1, 0, Mathf.Max(0,rows-poolRows));
                if (first == start) return;
                bool opening = first < 0;
                first = start;
                for (int i=start*columns; i<start*columns+capacity; i++)
                {
                    var slot = slots[i%capacity];
                    slot.root.gameObject.SetActive(i < items.Count);
                    if (i >= items.Count) continue;
                    int row = i / columns;
                    int rowCount = Mathf.Min(columns, items.Count-row*columns);
                    float x = (i%columns - (rowCount-1)*.5f)*(cellWidth+10);
                    Anchor(slot.root,new Vector2(.5f,1),new Vector2(x,-(row+.5f)*pitch),slot.root.sizeDelta);
                    BindMergeSlot(slot,items[i],i);
                    if (opening && i<6)
                    {
                        GuildMotion.Enter(slot.icon.rectTransform,Vector2.down*12,.73f,.06f+i*.035f,.22f,true);
                        if (items[i].tier >= EquipmentCodex.RareTier) GuildGlint.Scatter(slot.icon.rectTransform,.22f+i*.035f);
                    }
                }
            }
            BindRows();
            if (rows <= 2) return;
            var surface = view.gameObject.AddComponent<Image>();
            surface.color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            var track = Block(view, "ScrollTrack", 286, 0, 5, view.sizeDelta.y-12, new Color32(140,90,45,60), 2);
            var thumb = UiKit.Panel("ScrollThumb", track.transform, GuildPostcardGraphic.Tide, 2);
            UiKit.Fill(thumb.rectTransform);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = thumb.rectTransform;
            bar.targetGraphic = thumb;
            scroll.verticalScrollbar = bar;
            if (items.Count > capacity) scroll.onValueChanged.AddListener(_ => BindRows());
        }
    }
}
