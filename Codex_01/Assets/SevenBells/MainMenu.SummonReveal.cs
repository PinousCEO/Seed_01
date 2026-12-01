using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        void BeginSummonReveal(List<Loot> rewards)
        {
            var dim=Block(root,"SummonReveal",0,0,720,1280,Color.clear);
            overlay=dim.rectTransform;UiKit.Fill(overlay);dim.raycastTarget=true;
            dispatchWindow.SetParent(overlay,false);
            UiKit.Fill(dispatchWindow);
            menuContent.interactable=false;menuContent.blocksRaycasts=false;
            var shade = UiKit.Rect("ResultShade", dispatchWindow).gameObject.AddComponent<SummonResultShade>();
            UiKit.Fill(shade.rectTransform);
            shade.raycastTarget = false;
            shade.canvasRenderer.SetAlpha(0);
            StartCoroutine(RevealSequence(rewards, shade));
        }
        static float Beat(float time,float start,float length) => Mathf.SmoothStep(0,1,Mathf.Clamp01((time-start)/length));

        RectTransform ResultPanel(int count, RectTransform foreground, UnityEngine.Events.UnityAction onConfirm)
        {
            float side = count == 1 ? 474 : 656;
            var page = UiKit.Rect("RewardGallery", foreground);
            Anchor(page, Middle, Vector2.zero, Vector2.one * side);
            var emblem = Exhibit(foreground, "PoolEmblem", WatermillArt.Get(PoolIcons[summonPool]), 0, 0, 49);
            Anchor(emblem.rectTransform, TopLeft, new Vector2(52, -55), Vector2.one * 49);
            PlazaLabel(foreground, PoolNames[summonPool] + " 소환 결과", 32, PaperInk, 89, -55, 390).name = "ResultTitle";
            var total = Caption(foreground, count + "개 획득", 0, 0, 130, 21, FinePrint, TextAnchor.MiddleRight);
            Anchor(total.rectTransform, Vector2.one, new Vector2(-94, -55), new Vector2(130, 40));
            var confirm = Block(foreground, "ConfirmButton", 0, 0, 224, 72, Color.white);
            Anchor(confirm.rectTransform, Bottom, new Vector2(0, 74), new Vector2(224, 72));
            WatermillArt.Plate(confirm, "enamel");
            var label = Caption(confirm.transform, "확인", -90, 0, 180, 27, Color.white, TextAnchor.MiddleCenter);
            WatermillArt.Lettering(label);
            Click(confirm, onConfirm, tap: false);
            return page;
        }

        CanvasGroup ResultCard(RectTransform page, Loot reward, int index, int count)
        {
            bool single = count == 1;
            int row = index / 4;
            int columns = Mathf.Min(4, count - row * 4);
            float x = (index % 4 - (columns - 1) * .5f) * 153;
            float y = single ? 0 : 154 - row * 153;
            float side = single ? 229 : 143;
            float half = side * .5f;
            Color tier = EquipmentCodex.TierColors[reward.tier];
            var card = Block(page, "LootItem" + index, x, y, side, side, tier, 10);
            var inset = Block(card.transform, "Face", 0, 0, side - 5, side - 5, Color.Lerp(tier, PaperInk, .65f), 8);
            var art = Exhibit(inset.transform, "RewardIcon", reward.icon, 0, single ? 1 : -1, single ? 148 : 85);
            var shadow = art.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(27, 36, 45, 70);
            shadow.effectDistance = new Vector2(0, -2);

            float pad = single ? 13 : 7;
            float top = half - (single ? 23 : 16);
            float badgeWidth = single ? 52 : 38;
            var badge = Block(inset.transform, "GradePlate", pad + badgeWidth / 2 - half, top,
                badgeWidth, single ? 27 : 20, Color.Lerp(Midnight, tier, .19f), 5);
            Caption(badge.transform, EquipmentCodex.TierNames[reward.tier], -25, 0, 50,
                single ? 19 : 15, Color.Lerp(tier, Color.white, .68f), TextAnchor.MiddleCenter);
            var title = Caption(inset.transform, reward.name, 5 - half, (single ? 28 : 20) - half, side - 10,
                single ? 29 : 20, Midnight, TextAnchor.MiddleCenter);
            title.resizeTextMinSize = single ? 18 : 14;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            if (!string.IsNullOrEmpty(reward.detail))
                Caption(inset.transform, reward.detail, single ? -22 : -24, top, half + (single ? 22 : 24) - pad,
                    single ? 20 : 16, MailInk, TextAnchor.MiddleRight);
            return card.gameObject.AddComponent<CanvasGroup>();
        }

        IEnumerator RevealSequence(List<Loot> rewards, SummonResultShade shade)
        {
            float hudAlpha = menuContent.alpha;
            bool skip=false;
            var skipButton=Block(overlay,"SkipReveal",0,0,160,55,MailInk,9);
            Anchor(skipButton.rectTransform,Vector2.one,new Vector2(-103,-66),new Vector2(160,55));
            Caption(skipButton.transform,"건너뛰기",-76,0,152,21,PaperInk,TextAnchor.MiddleCenter);
            Click(skipButton,()=>{skip=true;skipButton.gameObject.SetActive(false);});
            yield return FlyMail(rewards,()=>skip,shade);
            skipButton.gameObject.SetActive(false);Destroy(skipButton.gameObject);

            // The final painted frame and its partly raised shade travel together to the full screen.
            var scene = UiKit.Rect("ResultScene", safe.parent);
            UiKit.Fill(scene);
            scene.SetSiblingIndex(safe.GetSiblingIndex());
            dispatchWindow.SetParent(scene, false);
            UiKit.Fill(dispatchWindow);
            menuContent.alpha = 0;
            overlay.GetComponent<Image>().color = Color.clear;

            var front = UiKit.Rect("ResultForeground", overlay);
            UiKit.Fill(front);
            var ink = front.gameObject.AddComponent<CanvasGroup>();
            ink.alpha = 0;
            var page = ResultPanel(rewards.Count, front, () =>
            {
                if (ink.interactable)
                    StartCoroutine(DismissSummonResults(scene, ink, hudAlpha));
            });
            GameSfx.Play(rewards.Count == 1 ? "Interface/receipt_single" : "Interface/receipt_bundle", .63f, priority: 140);
            var cards = new CanvasGroup[rewards.Count];
            for (int i = 0; i < cards.Length; i++)
                cards[i] = ResultCard(page, rewards[i], i, cards.Length);

            float fromShade = shade.canvasRenderer.GetAlpha();
            float stagger = skip ? 0 : .036f;
            float rise = skip ? .13f : .23f;
            float settle = skip ? .13f : .28f;
            float duration = Mathf.Max(settle, (cards.Length - 1) * stagger + rise);
            for (float age = 0; ; age += Time.unscaledDeltaTime)
            {
                if (!ink || !ink.interactable) yield break;
                shade.canvasRenderer.SetAlpha(Mathf.Lerp(fromShade, 1, Beat(age, 0, settle)));
                ink.alpha = Beat(age, 0, skip ? .09f : .15f);
                for (int i = 0; i < cards.Length; i++)
                {
                    float t = Mathf.Clamp01((age - stagger * i) / rise);
                    float remaining = (1 - t) * (1 - t) * (1 - t);
                    cards[i].alpha = t;
                    cards[i].transform.localScale = Vector3.one * (1 - remaining * (skip ? .025f : .10f));
                }
                if (age >= duration) yield break;
                yield return null;
            }
        }

        IEnumerator DismissSummonResults(RectTransform scene, CanvasGroup foreground, float hudAlpha)
        {
            foreground.interactable = false;
            GameSfx.Play("Interface/close", .53f, priority: 169);
            float fromInk = foreground.alpha;
            var background = scene.gameObject.AddComponent<CanvasGroup>();
            // Rebuild under the modal while input is still locked, then dissolve into the live summon desk.
            Refresh();
            for (float age = 0; age < .28f; age += Time.unscaledDeltaTime)
            {
                foreground.alpha = fromInk * (1 - Beat(age, 0, .14f));
                float desk = Beat(age, .045f, .235f);
                menuContent.alpha = hudAlpha * desk;
                background.alpha = 1 - desk;
                yield return null;
            }
            menuContent.alpha = hudAlpha;
            scene.gameObject.SetActive(false);
            Destroy(scene.gameObject);
            ClosePlazaDialog();
        }
    }
}
