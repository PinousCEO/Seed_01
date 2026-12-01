using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        // Layout coordinates follow the approved 390 × 694 portrait. Render text at twice that resolution.
        const float GearPixels = 2f;
        static readonly Color32 Paper = new Color32(244, 230, 197, 255);
        static readonly Color32 SelectedPaper = new Color32(248, 215, 143, 255);
        static readonly Color32 LightInk = new Color32(234, 242, 239, 255);
        static readonly Color32 LevelBlue = new Color32(180, 222, 255, 255);
        static readonly Color32 Brass = new Color32(255, 221, 158, 255);
        static readonly string[] GearSorts = { "기본순", "등급순", "레벨순" };
        RectTransform gearStage, gearDetail, sortMenu;
        ScrollRect gearScroll;
        const int AllCategories = -1;
        int weaponFilter, accessoryFilter, gearSort;
        int CurrentFilter
        {
            get => tab == Page.Accessories ? accessoryFilter : weaponFilter;
            set { if (tab == Page.Accessories) accessoryFilter = value; else weaponFilter = value; }
        }

        static readonly string[] CategoryMarks = {
            "markFire", "markIce", "markStorm", "markLeaf", "markSun",
            "markEarrings", "markNecklace", "markBracelet", "markRing", "markBelt"
        };
        static readonly string[] SocketKeys = { "Fire", "Ice", "Storm", "Leaf", "Sun", "Earrings", "Necklace", "Bracelet", "Ring", "Belt" };
        static readonly Vector2[] SocketCenters = { new(91, 109), new(51, 184), new(299, 109), new(339, 184), new(195, 79) };
        float gearScrollPosition = 1;
        readonly Image[] socketFaces = new Image[EquipmentCodex.Slots];
        sealed class InventoryTile
        {
            public GearItem item;
            public RectTransform rect;
            public Image backing, enamel;
            public Slider progress;
            public Text level, quantity;
        }

        readonly Dictionary<int, InventoryTile> gearTiles = new Dictionary<int, InventoryTile>();
        Button upgradeButton;
        int inspectedWeaponUid = -1;
        bool showingStarter;
        Image upgradeLock;
        Text upgradeCaption;

        static void GearBox(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = TopLeft;
            rt.anchoredPosition = GearPixels * new Vector2(x, -y);
            rt.sizeDelta = GearPixels * new Vector2(w, h);
        }

        static Image GearImage(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, bool fit = false)
        {
            var img = UiKit.Rect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = fit;
            img.raycastTarget = false;
            GearBox(img.rectTransform, x, y, w, h);
            return img;
        }

        static Sprite GearSkin(string key) => WatermillArt.Get("GearUI/" + key);

        static Image GearPanel(Transform parent, string name, Color color, float x, float y, float w, float h, int radius = 0)
        {
            var img = UiKit.Panel(name, parent, color, radius * 2);
            GearBox(img.rectTransform, x, y, w, h);
            return img;
        }

        Text GearLabel(Transform parent, string copy, float x, float y, float w, float h, float size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var t = UiKit.Label("Label", parent, font, Mathf.RoundToInt(size * GearPixels), color, align,
                bold ? FontStyle.Bold : FontStyle.Normal);
            GearBox(t.rectTransform, x, y, w, h);
            t.text = copy;
            t.supportRichText = true;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        void GearArt(Transform parent, string name, GearItem item, float cx, float cy, float size)
        {
            GearImage(parent, name, EquipmentIcon(item.id), cx - size * .5f, cy - size * .5f, size, size, true);
        }

        static Sprite SlotMark(int slot) => GearSkin(CategoryMarks[slot]);

        static Image CenterMark(Transform parent, int slot, float cx, float cy, float size)
        {
            return GearImage(parent, "CategoryMark", SlotMark(slot), cx - size / 2, cy - size / 2, size, size, true);
        }

        int DefaultSocket(Page page)
        {
            if (page == Page.Gear) return Mathf.Max(0, weaponFilter);
            if (accessoryFilter >= 0 && profile.InSlot(accessoryFilter) != null) return accessoryFilter;
            var worn = profile.EquippedAccessories.FirstOrDefault();
            if (accessoryFilter < 0 && worn != null) return EquipmentCodex.Slot(worn.id);
            // Show an owned candidate in the inspector when its setting is still empty.
            return -1;
        }

        void Equipment()
        {
            bool jewelry = tab == Page.Accessories;
            PrepareGearStage(jewelry ? "JewelryWorkshop" : "WeaponWorkshop");
            GearImage(gearStage, "ItemLight", GearSkin("aura"), 148, 99, 94, 90);
            int firstSlot = jewelry ? EquipmentCodex.WeaponSlots : 0;
            int slotCount = jewelry ? EquipmentCodex.AccessorySlots : EquipmentCodex.WeaponSlots;
            for (int i = 0; i < slotCount; i++) BuildSocket(firstSlot + i, SocketCenters[i]);
            GearImage(gearStage, "SkillPanel", GearSkin("skillPanel"), 4, 240, 382, 155);
            BuildGearInventoryAndDetail();
        }

        void PrepareGearStage(string name)
        {
            var fade = Picture("WorkshopShade", pages, "GearUI/fade");
            UiKit.Fill(fade.rectTransform);
            if (tab == Page.Accessories) fade.color = new Color(1, 1, 1, .84f);
            gearStage = UiKit.Rect(name, pages);
            Anchor(gearStage, Vector2.one * .5f, Vector2.zero, GearPixels * new Vector2(390, 694));
            gearStage.localScale = Vector3.one * (720f / (390 * GearPixels));
            gearDetail = null;
            upgradeButton = null;
            sortMenu = null;
            gearTiles.Clear();
            System.Array.Clear(socketFaces, 0, socketFaces.Length);
        }

        void BuildGearInventoryAndDetail()
        {

            if (selectedSocket >= 0) focus = profile.InSlot(selectedSocket);
            else if (!profile.Gear.Contains(focus)) focus = null;
            var items = profile.Gear.Where(InGearFilter);
            if (gearSort == 1) items = items.OrderByDescending(g => g.tier).ThenBy(g => g.uid);
            if (gearSort == 2) items = items.OrderByDescending(g => g.level).ThenBy(g => g.uid);
            var visible = items.ToList();
            if (selectedSocket < 0 && (focus == null || !InGearFilter(focus)))
                focus = visible.FirstOrDefault();

            GearImage(gearStage, "InventoryPanel", GearSkin("inventoryPanel"), 3, 390, 384, 218);
            BuildInventory(visible);
            ShowGearSelection();
        }

        bool InGearFilter(GearItem g)
        {
            return EquipmentCodex.IsAccessory(g.id) == (tab == Page.Accessories)
                && (CurrentFilter < 0 || EquipmentCodex.Slot(g.id) == CurrentFilter);
        }

        void RebuildGear(bool keepScroll)
        {
            gearScrollPosition = keepScroll && gearScroll ? gearScroll.verticalNormalizedPosition : 1;
            Refresh();
        }

        void SelectSocket(int slot)
        {
            CurrentFilter = slot;
            Open(tab, slot);
        }

        void BuildSocket(int slot, Vector2 center)
        {
            var g = profile.InSlot(slot);
            var face = GearImage(gearStage, SocketKeys[slot] + "Socket", GearSkin("slot"), center.x - 28, center.y - 28, 56, 56);
            socketFaces[slot] = face;
            if (g != null) GearArt(face.transform, "EquippedItem", g, 28, 28, 27);
            else GearLabel(face.transform, "+", 0, 0, 56, 56, 18, Muted, TextAnchor.MiddleCenter);
            var rim = GearPanel(face.transform, "CategoryRim", Brass, 19, -2, 18, 18, 9);
            var seat = GearPanel(rim.transform, "Enamel", NavyInk, 1, 1, 16, 16, 8);
            CenterMark(seat.transform, slot, 8, 8, 15);
            rim.raycastTarget = true;
            var label = GearLabel(face.transform, g != null ? EquipmentCodex.Name(g.id) : (tab == Page.Accessories ? EquipmentCodex.SlotNames[slot] : "빈 칸"),
                -20, 52, 96, 15, 10, Cream, TextAnchor.MiddleCenter, true);
            label.raycastTarget = true;
            label.name="SocketName";
            FitLine(label, 96 * GearPixels, 15 * GearPixels, 15);
            TextEdge(label, NavyInk, 1.8f);
            Click(face, () => SelectSocket(slot));
        }

        void ShowGearSelection()
        {
            if (gearDetail)
            {
                gearDetail.gameObject.SetActive(false);
                Destroy(gearDetail.gameObject);
            }
            for (int i = 0; i < socketFaces.Length; i++)
            {
                var socket = socketFaces[i];
                if (!socket) continue;
                socket.sprite = GearSkin(i == selectedSocket ? "slotSelected" : "slot");
            }
            foreach (var pair in gearTiles)
                pair.Value.backing.color = selectedSocket < 0 && focus != null && pair.Key == focus.uid ? SelectedPaper : Paper;

            gearDetail = UiKit.Rect("ItemInspector", gearStage);
            UiKit.Fill(gearDetail);
            if (focus == null)
            {
                if (upgradeButton) upgradeButton.gameObject.SetActive(false);
                bool jewelry = tab == Page.Accessories;
                int emptySlot = selectedSocket >= 0 ? selectedSocket : CurrentFilter;
                string empty = jewelry ? "선택한 장신구 없음" : "선택한 무기 없음";
                if (jewelry && emptySlot >= EquipmentCodex.WeaponSlots)
                {
                    CenterMark(gearDetail, emptySlot, 195, 142, 35).color = new Color(.84f, .87f, .87f, .64f);
                    empty = EquipmentCodex.SlotNames[emptySlot] + " 미착용";
                }
                GearLabel(gearDetail, empty, 116, jewelry ? 169 : 144, 158, 37, 15, Cream, TextAnchor.MiddleCenter, true).name = "EmptySetting";
                string hint = "보유 무기를 선택하세요";
                if (jewelry) hint = profile.Gear.Any(item => EquipmentCodex.IsAccessory(item.id))
                    ? "보관함에서 장신구를 선택하세요" : "1~5장을 클리어하면 장신구를 하나씩 얻습니다";
                GearLabel(gearDetail, hint,
                    25, 303, 340, 54, 14, LightInk, TextAnchor.MiddleCenter);
                return;
            }

            var g = focus;
            bool accessory = EquipmentCodex.IsAccessory(g.id);
            ShowItemDetails(g, accessory);

            bool locked = !accessory && g.tier < EquipmentCodex.SkillTier;
            if(!accessory && inspectedWeaponUid!=g.uid)
            {
                inspectedWeaponUid=g.uid;
                showingStarter=locked;
            }
            bool starter=!accessory && showingStarter;
            BuildSkillIcon(g,starter);
            string category = accessory ? "착용 보너스" : starter ? "기본 주문 · "+EquipmentCodex.SlotNames[EquipmentCodex.Slot(g.id)]+" 매치" : locked ? "희귀 등급에서 해금" : "정수 스킬";
            if(!accessory && !starter && !locked && HeroWeave.All[EquipmentCodex.Prototype(g.id)].Period>1)
                category+=" · 다음 라운드에도 충전 유지";
            GearLabel(gearDetail, category, 70, 252, 162, 16, 10, LightInk).name = "SkillCategory";
            var title = GearLabel(gearDetail, starter ? EquipmentCodex.SpellName(g.id) : EquipmentCodex.SkillName(g.id), 70, 264, 161, 24, 17, Brass, TextAnchor.MiddleLeft, true);
            title.name = "SkillName";
            FitLine(title, 322, 48, 22);
            GearLabel(gearDetail, "Lv." + g.level, 232, 256, 45, 30, 13, LevelBlue, TextAnchor.MiddleRight, true).name = "ItemLevel";
            UpdateUpgradeButton();
            if(starter)
            {
                int hero=EquipmentCodex.Prototype(g.id);
                int power=EquipmentCodex.SpellPower(g,false);
                bool support=g.tier>=EquipmentCodex.SupportTier;
                string rule=RaidCodex.SpellRule(RaidCodex.Starter(hero),power+(support && hero==18?20:0));
                string passive=EquipmentCodex.SupportRule(g.id);
                if(passive.Length>0)rule+="\n"+(support?"영웅 효과 · ":"영웅 등급 해금 · ")+passive;
                ShowWeaponRule(rule);
            }
            else GearSkillRule(g);
            if(!accessory)
                GearAction(gearDetail,"SwitchWeaponSkill",starter ? "정수 스킬 보기  ›" : "기본 주문 보기  ›",24,362,168,24,
                    ()=>{showingStarter=!showingStarter;ShowGearSelection();},true);
            GearAction(gearDetail,"ItemStoryButton","장비 이야기  ›",accessory?24:198,362,accessory?342:168,24,()=>ShowItemStory(g),true);
        }

        void ShowItemStory(GearItem gear)
        {
            var item=EquipmentCodex.Definition(gear.id);
            var panel=PlazaDialog(item.name,600);
            if(!panel)return;
            var top=new Vector2(.5f,1);
            var icon=UiKit.Rect("ItemArt",panel).gameObject.AddComponent<Image>();
            icon.sprite=EquipmentIcon(gear.id);icon.preserveAspect=true;icon.raycastTarget=false;
            Anchor(icon.rectTransform,top,new Vector2(0,-138),Vector2.one*108);
            var category=EquipmentCodex.TierNames[gear.tier]+"  ·  "+EquipmentCodex.SlotNames[item.slot];
            Text(panel,category,20,Brass,new Vector2(0,-216),TextAnchor.MiddleCenter,422,top);
            var description=Text(panel,item.description,24,Cream,new Vector2(0,-283),TextAnchor.MiddleCenter,430,top);
            description.name="ItemDescription";FitLine(description,430,96,21);
            var divider=UiKit.Panel("Rule",panel,new Color32(151,151,114,200),0);
            Anchor(divider.rectTransform,top,new Vector2(0,-345),new Vector2(390,2));
            var story=UiKit.Label("ItemLore",panel,font,24,LightInk,TextAnchor.MiddleLeft,FontStyle.Normal);
            Anchor(story.rectTransform,top,new Vector2(0,-422),new Vector2(424,138));
            story.text=item.lore;FitLine(story,424,138,20);
        }

        void UpdateUpgradeButton()
        {
            if (!upgradeButton)
            {
                var face = GearImage(gearStage, "UpgradeButton", null, 282, 253, 84, 37);
                upgradeButton = Click(face, UpgradeSelected, tap: false);
                upgradeButton.transition = Selectable.Transition.None;
                upgradeLock = GearImage(face.transform, "Lock", GearSkin("lock"), 12, 12, 12, 12);
                upgradeCaption = GearLabel(face.transform, "강화", 0, 1, 84, 34, 15, Cream, TextAnchor.MiddleCenter, true);
            }

            bool ready = profile.CanUpgrade(focus);
            upgradeButton.gameObject.SetActive(true);
            upgradeButton.transform.SetAsLastSibling();
            upgradeButton.interactable = ready;
            upgradeButton.image.sprite = WatermillArt.Get(ready ? "enamel" : "slate");
            upgradeButton.image.color = ready ? Color.white : new Color32(169, 176, 173, 255);
            upgradeLock.gameObject.SetActive(!ready);
            upgradeCaption.color = ready ? Cream : Muted;
            GearBox(upgradeCaption.rectTransform, ready ? 0 : 7, 1, 84, 34);
        }

        void UpgradeSelected()
        {
            if (!profile.Upgrade(focus)) return;
            GameSfx.Play("Interface/upgrade", .77f, priority: 123);
            RefreshWallet();
            foreach (var tile in gearTiles.Values) UpdateTile(tile);
            if (gearSort == 2)
            {
                int index = 0;
                foreach (var tile in gearTiles.Values.OrderByDescending(t => t.item.level).ThenBy(t => t.item.uid))
                {
                    PositionTile(tile.rect, index++);
                    tile.rect.SetAsLastSibling();
                }
            }
            ShowGearSelection();
        }

        void ShowItemDetails(GearItem g, bool accessory)
        {
            GearArt(gearDetail, "SelectedItem", g, 195, 142, 44);
            CenterMark(gearDetail, EquipmentCodex.Slot(g.id), 195, 170, 14);
            var itemName = GearLabel(gearDetail, EquipmentCodex.Name(g.id), 109, 176, 172, 23, 18, Cream, TextAnchor.MiddleCenter, true);
            itemName.name = "ItemName";
            FitLine(itemName, 172 * GearPixels, 23 * GearPixels, 24);
            float left = accessory ? 152 : 130;
            GearPanel(gearDetail, "RarityBackground", NavyInk, left, 200, 32, 17, 4);
            GearLabel(gearDetail, EquipmentCodex.TierNames[g.tier], left, 199, 32, 18, 11,
                EquipmentCodex.TierColors[g.tier], TextAnchor.MiddleCenter, true).name = "Rarity";
            string stat = accessory ? $"공격 +{EquipmentCodex.AttackStat(g)}  ·  체력 +{EquipmentCodex.HealthStat(g)}" : $"주문 계수 +{EquipmentCodex.SpellPower(g,false)}%p";
            GearLabel(gearDetail,stat,left+36,199,115,18,11,LightInk).name="ItemBonus";
            if (!profile.IsEquipped(g)) GearAction(gearDetail, "EquipButton", "장착", 169, 218, 52, 21, EquipFocusedItem, true, tap: false);
        }

        void EquipFocusedItem()
        {
            if (!profile.Equip(focus)) return;
            GameSfx.Play("Interface/equip", .71f, priority: 142);
            RebuildGear(true);
        }

        void BuildSkillIcon(GearItem item,bool starter)
        {
            bool accessory = EquipmentCodex.IsAccessory(item.id);
            int slot = EquipmentCodex.Slot(item.id);
            var icon = accessory ? EquipmentIcon(item.id) : spellIcons[starter ? RaidCodex.Starter(EquipmentCodex.Prototype(item.id)) : slot * 10 + HeroWeave.All[EquipmentCodex.Prototype(item.id)].Form];
            // Both the metal lip and the stencil use the same silhouette. The stencil clips the artwork only.
            var bezel = GearPanel(gearDetail, "SkillFrame", new Color32(96, 77, 49, 255), 24, 252, 39, 39, 7);
            var rim = GearPanel(bezel.transform, "BrassTrim", new Color32(230, 196, 132, 255), 0.8f, 0.8f, 37.4f, 37.4f, 6);
            var seat = GearPanel(rim.transform, "Liner", NavyInk, 1.4f, 1.4f, 34.6f, 34.6f, 5);
            var aperture = GearPanel(seat.transform, "SkillMask",
                Color.Lerp(new Color32(23, 39, 51, 255), EquipmentCodex.SlotColors[slot], .18f),
                .8f, .8f, 33, 33, 4);
            aperture.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            const float artworkSize = 33;

            GearImage(aperture.transform, "SkillIcon", icon, 0, 0, artworkSize, artworkSize, true);
        }

        void ShowWeaponRule(string rule)
        {
            var label=GearLabel(gearDetail,rule,25,293,340,67,13,LightInk,TextAnchor.UpperLeft);
            label.name="GearRule";
            label.horizontalOverflow=HorizontalWrapMode.Wrap;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=20;
            label.resizeTextMaxSize=26;
        }

        void GearSkillRule(GearItem g)
        {
            if (EquipmentCodex.IsAccessory(g.id))
            {
                var rule = $"공격력 +{EquipmentCodex.AttackStat(g)} · 성문 최대 체력 +{EquipmentCodex.HealthStat(g)}\n공격력이 오르면 기본탄, 무기 주문, 공격형 증강이 더 큰 피해를 줍니다.";
                string rich = System.Text.RegularExpressions.Regex.Replace(rule, @"[+−]?\d+", "<color=#ffd197><b>$0</b></color>");
                GearLabel(gearDetail, rich, 25, 296, 340, 62, 13, LightInk, TextAnchor.UpperLeft).name="GearRule";
                return;
            }

            int hero=EquipmentCodex.Prototype(g.id);
            ShowWeaponRule(HeroWeave.CreationRule(hero)+"\n정수를 깨면 "+HeroWeave.ImpactText(hero,EquipmentCodex.SpellPower(g,true)));
        }

        void BuildInventory(List<GearItem> items)
        {
            bool jewelry = tab == Page.Accessories;
            GearLabel(gearStage, jewelry ? "장신구 보관함" : "인벤토리", 21, 396, 107, 27, 16, ParchmentInk, TextAnchor.MiddleLeft, true);
            GearLabel(gearStage, "보유 " + items.Count, jewelry ? 127 : 92, 398, 51, 24, 11, ParchmentInk);
            GearAction(gearStage, "SortButton", GearSorts[gearSort] + " ▼", 302, 396, 67, 27, ToggleGearSort);
            GearAction(gearStage, "AutoEquipButton", "자동 장착", 177, 396, 63, 27, () => {
                profile.AutoEquip(InGearFilter);
                GameSfx.Play("Interface/equip", .71f, priority: 142);
                RebuildGear(true);
            }, tap: false);
            int merge = ExpeditionProfile.CountMerges(items);
            var fuse = GearAction(gearStage, "MergeButton", "합성" + (merge > 0 ? " " + merge : ""), 242, 396, 57, 27, () => {
                var made = profile.MergeAll(InGearFilter);
                if (made.Count > 0)
                {
                    GameSfx.Play("Interface/fuse", .80f, priority: 120);
                    ShowResults("합성 완료", made);
                }
            }, tap: false);
            fuse.interactable = merge > 0;
            if (merge == 0) fuse.GetComponentInChildren<Text>().color = new Color32(125, 115, 89, 255);

            var rail = GearPanel(gearStage, "CategoryRail", new Color32(228, 210, 171, 255), 21, 425, 338, 26, 6);
            BuildCategoryFilter(rail.rectTransform, AllCategories, 0);
            int firstSlot = jewelry ? EquipmentCodex.WeaponSlots : 0;
            int count = jewelry ? EquipmentCodex.AccessorySlots : EquipmentCodex.WeaponSlots;
            for (int i = 0; i < count; i++) BuildCategoryFilter(rail.rectTransform, firstSlot + i, i + 1);

            var view = UiKit.Rect("InventoryViewport", gearStage);
            GearBox(view, 21, 461, 339, 134);
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            gearScroll = view.gameObject.AddComponent<ScrollRect>();
            gearScroll.horizontal = false;
            gearScroll.movementType = ScrollRect.MovementType.Clamped;
            gearScroll.scrollSensitivity = 35;
            var inner = UiKit.Rect("InventoryContent", view);
            float height = Mathf.Max(134, Mathf.CeilToInt(items.Count / 6f) * 57 - 4);
            GearBox(inner, 0, 0, 339, height);
            gearScroll.viewport = view;
            gearScroll.content = inner;
            for (int i = 0; i < items.Count; i++) BuildTile(inner, items[i], i);
            if (items.Count == 0)
            {
                string category = CurrentFilter >= 0 ? EquipmentCodex.SlotNames[CurrentFilter] : tab == Page.Accessories ? "장신구" : "무기";
                GearLabel(inner, category + " 보관함이 비어 있습니다", 0, 31, 339, 60, 13, TealInk, TextAnchor.MiddleCenter).name = "EmptyInventory";
            }

            if (height > 134)
            {
                var track = GearPanel(gearStage, "ScrollTrack", new Color32(215, 198, 156, 255), 362, 461, 5, 134, 2);
                var thumb = UiKit.Panel("ScrollThumb", track.transform, new Color32(166, 141, 92, 255), 4);
                UiKit.Fill(thumb.rectTransform);
                track.raycastTarget = thumb.raycastTarget = true;
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = thumb.rectTransform;
                bar.targetGraphic = thumb;
                gearScroll.verticalScrollbar = bar;
            }
            gearScroll.verticalNormalizedPosition = Mathf.Clamp01(gearScrollPosition);
        }

        void BuildCategoryFilter(RectTransform rail, int slot, int column)
        {
            bool active = CurrentFilter == slot;
            bool all = slot == AllCategories;
            // Six equal-pitch columns line up with the six inventory tiles underneath.
            var hit = GearPanel(rail, all ? "AllFilter" : SocketKeys[slot] + "Filter", Color.clear, column * 57 - 2, -2, 57, 30);
            if (column > 0) GearPanel(hit.transform, "Divider", new Color32(192, 170, 127, 255), 0, 8, 1, 14);
            if (active) GearImage(hit.transform, "SelectedTab", WatermillArt.Get("enamel"), 2, 2, 53, 26);
            if (all)
                GearLabel(hit.transform, "전체", 2, 2, 53, 26, 12, active ? Cream : ParchmentInk, TextAnchor.MiddleCenter, true);
            else
                CenterMark(hit.transform, slot, 28.5f, 15, 22);
            Click(hit, () => {
                if (CurrentFilter == slot) return;
                CurrentFilter = slot;
                if (selectedSocket != slot) selectedSocket = -1;
                RebuildGear(false);
            });
        }

        Button GearAction(Transform parent, string name, string label, float x, float y, float w, float h, UnityAction action, bool selected = false, bool tap = true)
        {
            var face = GearPanel(parent, name, selected ? NavyInk : Color.clear, x, y, w, h, 5);
            GearLabel(face.transform, label, 0, 0, w, h, 11, selected ? Cream : ParchmentInk, TextAnchor.MiddleCenter, selected);
            return Click(face, action, tap);
        }

        void ToggleGearSort()
        {
            if (sortMenu) { Destroy(sortMenu.gameObject); sortMenu = null; return; }
            var skin = GearPanel(gearStage, "SortMenu", Paper, 285, 425, 83, 87, 6);
            skin.raycastTarget = true;
            sortMenu = skin.rectTransform;
            for (int i = 0; i < GearSorts.Length; i++)
            {
                int sort = i;
                GearAction(sortMenu, "SortOption" + i, GearSorts[i], 3, 3 + 27 * i, 77, 27, () => {
                    gearSort = sort; RebuildGear(false);
                }, gearSort == sort);
            }
        }

        void BuildTile(RectTransform inner, GearItem g, int index)
        {
            const int size = 53;
            var edge = GearPanel(inner, "InventoryItem" + g.uid, EquipmentCodex.TierColors[g.tier],
                0, 0, size, size, 6);
            PositionTile(edge.rectTransform, index);
            var backing = GearPanel(edge.transform, "TileBacking", Paper, 2, 2, size - 4, size - 4, 5);
            var tile = new InventoryTile { item = g, rect = edge.rectTransform, backing = backing };
            gearTiles.Add(g.uid, tile);
            GearArt(edge.transform, "ItemArt", g, size * .5f, 19.5f, 34);
            if (profile.IsEquipped(g)) GearImage(edge.transform, "EquippedMark", GearSkin("equipped"), 1, 1, 14, 14);
            tile.level = GearLabel(edge.transform, "", 21, 1, 29, 11, 8, Ink, TextAnchor.MiddleRight, true);
            tile.level.name = "Level";
            GearMeter(tile);
            UpdateTile(tile);
            Click(edge, () => { focus = g; selectedSocket = -1; ShowGearSelection(); });
        }

        static void PositionTile(RectTransform rect, int index)
        {
            GearBox(rect, index % 6 * 57, index / 6 * 57, 53, 53);
        }

        void GearMeter(InventoryTile tile)
        {
            var track = GearImage(tile.rect, "UpgradeProgress", GearSkin("upgradeTrack"), 2, 36, 49, 15);
            var well = UiKit.Rect("FillArea", track.transform);
            // The inset follows the inner lip of the painted brass frame.
            GearBox(well, 1.85f, 2.55f, 45.3f, 10.05f);
            var enamel = GearImage(well, "Enamel", GearSkin("upgradeEnamel"), 0, 0, 0, 0);
            UiKit.Fill(enamel.rectTransform);
            enamel.type = Image.Type.Filled;
            enamel.fillMethod = Image.FillMethod.Horizontal;
            enamel.fillOrigin = (int)Image.OriginHorizontal.Left;
            tile.enamel = enamel;

            var slider = track.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            slider.interactable = false;
            slider.fillRect = enamel.rectTransform;
            slider.wholeNumbers = true;
            tile.progress = slider;

            // The slash descends below the digits in the game font. Leave room above the lower bevel.
            var quantity = GearLabel(track.transform, "", 3, -1, 43, 15,
                10, Cream, TextAnchor.MiddleCenter, true);
            WatermillArt.Lettering(quantity);
            FitLine(quantity, 43 * GearPixels, 15 * GearPixels, 10);
            quantity.name = "Quantity";
            tile.quantity = quantity;
        }

        void UpdateTile(InventoryTile tile)
        {
            var g = tile.item;
            bool max = g.level >= EquipmentCodex.LevelCap(g.tier);
            int stonesNeeded = EquipmentCodex.StoneCost(g.level), silverNeeded = EquipmentCodex.GoldCost(g.level);
            bool showStones = (long)profile.Stones * silverNeeded <= (long)profile.Gold * stonesNeeded;
            int have = showStones ? profile.Stones : profile.Gold, need = showStones ? stonesNeeded : silverNeeded;
            tile.level.text = g.level > 0 ? "Lv." + g.level : "";
            tile.enamel.color = max ? Brass : profile.CanUpgrade(g)
                ? new Color32(57, 216, 172, 255) : new Color32(237, 166, 78, 255);
            tile.progress.maxValue = need;
            tile.progress.SetValueWithoutNotify(max ? need : have);
            tile.quantity.text = max ? "MAX" : have + "/" + need;
        }
    }
}
