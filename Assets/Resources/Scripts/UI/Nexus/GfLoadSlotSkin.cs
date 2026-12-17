using System;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Main;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Utils;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Runtime restyle of a legacy save slot (GameLoadItem prefab): dark Nexus row, circular portrait with
    /// cyan rim, save name, Lv chip, combat power and last-saved time, gold selection bar.
    /// </summary>
    internal static class GfLoadSlotSkin
    {
        const float PortraitSize = 92f;
        const float LeftPad = 18f;
        const float TierReserve = 60f;

        public static void Apply(GameLoadSlot slot, int index)
        {
            if (slot == null)
                return;
            var root = slot.transform as RectTransform;
            root.sizeDelta = new Vector2(root.sizeDelta.x, GfLoadPanelSkin.SlotHeight);
            var le = slot.GetComponent<LayoutElement>() ?? slot.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = GfLoadPanelSkin.SlotHeight;
            le.minHeight = GfLoadPanelSkin.SlotHeight;

            var bg = slot.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.color = NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.92f);
            }

            StylePortrait(slot);
            StyleInfo(slot);

            var font = NexusUiFactory.GetRuntimeFont();
            foreach (var tmp in slot.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (font != null)
                    tmp.font = font;
            }

            if (slot.GetComponent<NexusUiMotion>() == null)
            {
                var motion = slot.gameObject.AddComponent<NexusUiMotion>();
                motion.Press = false;
                motion.Hover = true;
            }

            var group = slot.GetComponent<CanvasGroup>();
            if (group == null)
                group = slot.gameObject.AddComponent<CanvasGroup>();
            // Fade only: the slot sits in a VerticalLayoutGroup, and ListItemEnter animates anchoredPosition,
            // which would fight the layout and leave rows stacked at the top.
            FadeIn(group, index);
        }

        static void FadeIn(CanvasGroup group, int index)
        {
            if (group == null)
                return;
            var t = GfUiFeedback.Theme;
            float sec = GfUiMotionPolicy.Seconds(t.ListItemEnterSeconds);
            if (sec <= 0f)
            {
                group.alpha = 1f;
                return;
            }
            group.alpha = 0f;
            LitMotion.LMotion.Create(0f, 1f, sec)
                .WithDelay(index * t.ListStaggerSeconds)
                .WithEase(LitMotion.Ease.OutQuad)
                .WithScheduler(LitMotion.MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(a => { if (group != null) group.alpha = a; })
                .AddTo(group.gameObject);
        }

        static void StylePortrait(GameLoadSlot slot)
        {
            var mask = slot.transform.Find("ImageMask") as RectTransform;
            if (mask == null)
                return;
            mask.anchorMin = mask.anchorMax = new Vector2(0f, 0.5f);
            mask.pivot = new Vector2(0f, 0.5f);
            mask.anchoredPosition = new Vector2(LeftPad, 0f);
            mask.sizeDelta = new Vector2(PortraitSize, PortraitSize);

            var maskImg = mask.GetComponent<Image>();
            Sprite circle = NexusCardVisual.UiIcon("circle");
            if (maskImg != null)
            {
                if (circle != null)
                    maskImg.sprite = circle;
                maskImg.color = NexusTheme.Background;
            }

            var portrait = slot.portraitImage;
            if (portrait != null)
            {
                portrait.preserveAspect = true;
                var pr = portrait.rectTransform;
                pr.anchorMin = Vector2.zero;
                pr.anchorMax = Vector2.one;
                pr.offsetMin = new Vector2(-6f, -6f);
                pr.offsetMax = new Vector2(6f, 6f);
            }

            var rim = slot.transform.Find("Portrait Rim") as RectTransform;
            if (rim == null)
            {
                var rimGo = new GameObject("Portrait Rim", typeof(RectTransform), typeof(Image));
                rimGo.transform.SetParent(slot.transform, false);
                rim = rimGo.GetComponent<RectTransform>();
                var rimImg = rimGo.GetComponent<Image>();
                rimImg.sprite = circle;
                rimImg.color = NexusTheme.WithAlpha(NexusTheme.Cyan, 0.55f);
                rimImg.raycastTarget = false;
                // Ring = circle behind the masked portrait, slightly larger.
                rim.SetSiblingIndex(mask.GetSiblingIndex());
            }
            rim.anchorMin = rim.anchorMax = new Vector2(0f, 0.5f);
            rim.pivot = new Vector2(0f, 0.5f);
            rim.anchoredPosition = new Vector2(LeftPad - 3f, 0f);
            rim.sizeDelta = new Vector2(PortraitSize + 6f, PortraitSize + 6f);
        }

        static void StyleInfo(GameLoadSlot slot)
        {
            var info = slot.transform.Find("InformationPanel") as RectTransform;
            if (info == null)
                return;
            info.anchorMin = Vector2.zero;
            info.anchorMax = Vector2.one;
            info.pivot = new Vector2(0.5f, 0.5f);
            info.offsetMin = new Vector2(LeftPad + PortraitSize + 22f, 10f);
            info.offsetMax = new Vector2(-16f, -10f);
            var infoImg = info.GetComponent<Image>();
            if (infoImg != null)
                infoImg.color = Color.clear;

            float w = GfLoadPanelSkin.PanelWidth - 2 * GfLoadPanelSkin.SidePad - 8f - (LeftPad + PortraitSize + 22f) - 16f;
            // Right edge is reserved for the tier badge so text never runs under it.
            float textW = w - TierReserve;

            // Three stacked rows inside the 108px info area: name, level/chapter, last played.
            Place(slot.nameText, 0f, 8f, textW, 32f, 22f, NexusTheme.Text, TextAlignmentOptions.Left);
            if (slot.nameText != null)
                slot.nameText.fontStyle = FontStyles.Bold;

            Place(slot.levelText, 0f, 46f, textW, 24f, 15f, NexusTheme.Cyan, TextAlignmentOptions.Left);
            if (slot.levelText != null && slot.playerEntity != null)
            {
                int chapter = ResolveChapter(slot.playerEntity.playerID);
                slot.levelText.text = SaveSlotDisplayRules.FormatProgress(
                    UiText.LoadSlotLevel(slot.playerEntity.level),
                    chapter > 0 ? UiText.QuestChapterShort(chapter) : null);
            }

            Place(slot.dateText, 0f, 76f, textW, 22f, 13f, NexusTheme.DimText, TextAlignmentOptions.Left);
            if (slot.dateText != null && slot.playerEntity != null)
            {
                long utc = 0;
                try { utc = DataUtil.Instance != null ? DataUtil.Instance.GetPlayerLastSavedUtc(slot.playerEntity.playerID) : 0; }
                catch (Exception) { utc = 0; }
                string when = utc > 0
                    ? SaveSlotDisplayRules.FormatLastPlayed(
                        utc, TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.FromUnixTimeSeconds(utc)))
                    : string.Empty;
                slot.dateText.text = string.IsNullOrEmpty(when) ? string.Empty : UiText.LoadLastPlayed(when);
            }

            // Tier badge: small, vertically centred on the right.
            var tier = slot.transform.Find("InformationPanel/TierFrame") as RectTransform;
            if (tier != null)
            {
                tier.anchorMin = tier.anchorMax = new Vector2(1f, 0.5f);
                tier.pivot = new Vector2(1f, 0.5f);
                tier.anchoredPosition = new Vector2(-8f, 0f);
                tier.sizeDelta = new Vector2(44f, 44f);
            }
        }

        /// <summary>Furthest chapter the save reached, read from its quests_v2 file; 0 when unknown.</summary>
        static int ResolveChapter(string playerId)
        {
            if (DataUtil.Instance == null || string.IsNullOrWhiteSpace(playerId))
                return 0;
            try
            {
                var state = DataUtil.Instance.ReadQuestStateV2FromDirectory(DataUtil.Instance.GetPlayerSavePath(playerId));
                return QuestChapterRules.HighestReachedChapter(QuestServiceV2.PeekCatalog(), state);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SAVE] Could not read chapter for save '{playerId}': {ex.Message}");
                return 0;
            }
        }

        static void Place(TextMeshProUGUI tmp, float x, float y, float w, float h, float size, Color color, TextAlignmentOptions align)
        {
            if (tmp == null)
                return;
            var rt = tmp.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            tmp.alignment = align;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            GfScaledText.Attach(tmp, size);
        }

        /// <summary>Selected state: gold left bar and gold border; scale stays 1 (layout-safe).</summary>
        public static void SetSelected(GameLoadSlot slot, bool selected)
        {
            if (slot == null)
                return;
            slot.transform.localScale = Vector3.one;
            var bg = slot.GetComponent<Image>();
            if (bg != null)
                bg.color = selected
                    ? new Color(0.075f, 0.165f, 0.275f, 1f)
                    : NexusTheme.SurfaceRaised;

            var bar = slot.transform.Find("Selected Bar") as RectTransform;
            if (bar == null)
            {
                var go = new GameObject("Selected Bar", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(slot.transform, false);
                bar = go.GetComponent<RectTransform>();
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, 0.5f);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(4f, -16f);
                go.GetComponent<Image>().raycastTarget = false;
            }
            bar.gameObject.SetActive(selected);
            bar.GetComponent<Image>().color = NexusTheme.Gold;
        }
    }
}
