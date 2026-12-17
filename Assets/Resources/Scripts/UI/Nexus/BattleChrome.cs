using System.Collections;
using System.Collections.Generic;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Main;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Scene;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World.Domain;
using Assets.Scripts.Utils;
using LitMotion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Figma-style chrome for BattleScene under Option A: keep Unity auto-combat,
    /// add the app frame, round HUD, battle log strip, and return navigation.
    /// </summary>
    public sealed class BattleChrome : MonoBehaviour
    {
        private TextMeshProUGUI roundLabel;
        private TextMeshProUGUI modeLabel;
        private TextMeshProUGUI logLabel;
        private TextMeshProUGUI logHeader;
        private RectTransform logHandle;
        private RectTransform logHandleArrow;
        private GameObject logHandleDot;
        private CanvasGroup logHandleGroup;
        private readonly List<SpeedSegment> speedSegments = new List<SpeedSegment>();
        private RectTransform speedChip;
        private Image speedChipImage;
        private Image speedChipUnderline;
        private MotionHandle speedChipMotion;
        private float shownSpeed = -1f;
        private TextMeshProUGUI intentLabel;
        private TextMeshProUGUI energyLabel;
        // P1 #4 win-rate bar (replaces the two side-total HP bars).
        private RectTransform winBar;
        private Image winAllyFill;
        private Image winEnemyFill;
        private RectTransform winDivider;
        private Image winDividerImage;
        private Image winFlash;
        private RectTransform winTagPill;
        private bool winPreviewHold;
        private TextMeshProUGUI winAllyCaption;
        private TextMeshProUGUI winEnemyCaption;
        private TextMeshProUGUI winAllyPct;
        private TextMeshProUGUI winEnemyPct;
        private TextMeshProUGUI winTag;
        private float winShownFill = 0.5f;
        private MotionHandle winFillMotion;
        private MotionHandle winFlashMotion;
        private BattleWinRateTracker winTracker;
        private RectTransform chromeRect;
        private RectTransform logPanel;
        private RectTransform logContent;
        private RectTransform battleBoard;
        private MotionHandle logMotion;
        private float logWidth;
        private float lastChromeWidth = -1f;
        private ScrollRect logScroll;
        private bool logOpen;
        private bool logDirty;
        private bool scrollToEnd;
        private bool barsStyled;
        private int unread;
        private int lastRound = -1;

        private const string LogOpenPrefKey = "gf_battle_log_open";

        private sealed class SpeedSegment
        {
            public float Speed;
            public RectTransform Rect;
            public TextMeshProUGUI Label;
        }

        public static BattleChrome Instance { get; private set; }

        /// <summary>True while the log drawer is open (or opening).</summary>
        public bool LogOpen => logOpen;

        private IEnumerator Start()
        {
            LocalizationUtil.Initialize();
            yield return null;
            Build();
            LoadingOverlay.NotifySceneReady();
            StartCoroutine(PollRound());
        }

        private void Build()
        {
            Instance = this;
            Canvas chrome = NexusUiFactory.CreateCanvas("Battle Chrome", 120, true);
            chrome.transform.SetParent(transform, false);
            chromeRect = chrome.GetComponent<RectTransform>();

            BuildTopBar(chrome.transform);
            BuildStatusBar(chrome.transform);
            BuildTeamStrip(chrome.transform);
            BuildBattleLayout(chrome.transform);
            BuildNameplates(battleBoard);

            string formationHint = QuestService.FormationBattleHint();
            if (!string.IsNullOrEmpty(formationHint))
                BattleLog.Add($"<color=#E8A832>{formationHint}</color>");

            StyleBattleInfoIfPresent();
            StyleCardBars();
            RefreshSpeedLabel();
        }

        /// <summary>
        /// One continuous dark strip: breadcrumb + stage on the left, the round centred,
        /// and mode · 1X/2X · flee · return packed from the right edge (the log opens from its right-edge pull tab).
        /// </summary>
        private void BuildTopBar(Transform chrome)
        {
            float h = BattleLayoutRules.TopBarHeight;
            var top = NexusUiFactory.CreatePanel(
                chrome,
                "Top Bar",
                NexusTheme.WithAlpha(NexusTheme.Background, 0.95f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0f, -h),
                Vector2.zero,
                true);
            NexusUiFactory.CreatePanel(
                top.transform, "Rule", NexusTheme.Border,
                Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 1f), false);

            NexusUiFactory.CreateText(
                top.transform,
                "Brand",
                UiText.BattleBreadcrumb,
                new Vector2(18f, 9f),
                new Vector2(560f, 18f),
                NexusTheme.FontCaption,
                NexusTheme.Gold,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            var stage = NexusUiFactory.CreateText(
                top.transform,
                "Region",
                StageTitle(),
                new Vector2(18f, 27f),
                new Vector2(560f, 22f),
                NexusTheme.FontBody,
                NexusTheme.Text);
            stage.overflowMode = TextOverflowModes.Overflow;

            roundLabel = NexusUiFactory.CreateText(
                top.transform,
                "Round",
                UiText.Turn(0),
                Vector2.zero,
                new Vector2(240f, 34f),
                BattleLayoutRules.RoundFontSize,
                NexusTheme.Gold,
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            var roundRect = roundLabel.rectTransform;
            roundRect.anchorMin = roundRect.anchorMax = roundRect.pivot = new Vector2(0.5f, 0.5f);
            roundRect.anchoredPosition = Vector2.zero;

            // Right to left: Return, Flee, Speed, Mode. The log opens from the right-edge pull tab.
            float bh = BattleLayoutRules.TopButtonHeight;
            float[] widths = { 150f, 104f, SpeedPillWidth, 150f };
            float[] right = BattleLayoutRules.RightToLeftOffsets(widths);

            var back = NexusUiFactory.CreateRoleButton(
                top.transform, "Pause Return", UiText.ReturnToBridge,
                Vector2.zero, new Vector2(widths[0], bh), ReturnToBridge, NexusButtonRole.Primary, 13f);
            PlaceRight(back.transform as RectTransform, right[0]);

            var flee = NexusUiFactory.CreateRoleButton(
                top.transform, "Flee", UiText.BattleFlee,
                Vector2.zero, new Vector2(widths[1], bh), FleeBattle, NexusButtonRole.Danger, 13f);
            PlaceRight(flee.transform as RectTransform, right[1]);

            BuildSpeedPill(top.transform, right[2], bh);

            modeLabel = NexusUiFactory.CreateText(
                top.transform,
                "Mode",
                BattleController.PendingSpectateAutoCombat
                    ? UiText.BattleSpectateAuto
                    : UiText.AutoBattle,
                Vector2.zero,
                new Vector2(widths[3], bh),
                NexusTheme.FontBodySmall,
                NexusTheme.Cyan,
                TextAlignmentOptions.Right,
                FontStyles.Bold);
            PlaceRight(modeLabel.rectTransform, right[3]);
        }

        private static void PlaceRight(RectTransform rect, float right)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-right, 0f);
        }

        private static void PlaceTopRight(RectTransform rect, float right, float top)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-right, -top);
        }

        private static string StageTitle()
        {
            int region = Mathf.Clamp(PlayerPrefs.GetInt("nexus_last_region", 2), 0, 4);
            string sector = UiText.SectorName(region);
            var encounter = EncounterCatalog.Get(BattleController.PendingEncounterId);
            if (encounter == null)
                return sector;
            string stage = UiText.T(
                string.IsNullOrEmpty(encounter.displayName) ? "" : encounter.displayName,
                string.IsNullOrEmpty(encounter.displayNameZh) ? encounter.displayName : encounter.displayNameZh);
            return string.IsNullOrEmpty(stage) ? sector : $"{sector}  <color=#64748B>·</color>  {stage}";
        }

        private static float SpeedPillWidth =>
            BattleLayoutRules.SpeedPillSegmentWidth * BattleLayoutRules.SpeedSegments.Length + 4f;

        /// <summary>
        /// Two-segment 1X | 2X pill in the top-bar style: dark track, one sliding chip on the live speed
        /// (cyan for 1X, gold for 2X), hover tint + press scale on each segment. Pure uGUI, no sprites.
        /// </summary>
        private void BuildSpeedPill(Transform parent, float right, float height)
        {
            float segW = BattleLayoutRules.SpeedPillSegmentWidth;
            var pill = NexusUiFactory.CreateBox(
                parent, "Speed Pill", Vector2.zero, new Vector2(SpeedPillWidth, height),
                NexusTheme.Background, NexusTheme.Border);
            var pillRect = pill.transform as RectTransform;
            PlaceRight(pillRect, right);

            // uGUI Outline copies the whole quad, so a translucent chip gets an accent underline instead.
            var chip = NexusUiFactory.CreateBox(
                pill.transform, "Selected", new Vector2(2f, 2f), new Vector2(segW, height - 4f),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.18f));
            speedChip = chip.transform as RectTransform;
            speedChipImage = chip.GetComponent<Image>();
            var underline = NexusUiFactory.CreateBox(
                chip.transform, "Underline", new Vector2(6f, height - 7f), new Vector2(segW - 12f, 2f), NexusTheme.Cyan);
            speedChipUnderline = underline.GetComponent<Image>();

            float hoverSeconds = GfUiMotion.Theme != null ? GfUiMotion.Theme.HoverLiftSeconds : 0.12f;
            var speeds = BattleLayoutRules.SpeedSegments;
            for (int i = 0; i < speeds.Length; i++)
            {
                float value = speeds[i];
                var seg = NexusUiFactory.CreateBox(
                    pill.transform, "Speed " + BattleLayoutRules.SpeedLabel(value),
                    new Vector2(2f + i * segW, 2f), new Vector2(segW, height - 4f), Color.white);
                var image = seg.GetComponent<Image>();
                image.raycastTarget = true;
                var button = seg.AddComponent<Button>();
                button.targetGraphic = image;
                var colors = button.colors;
                colors.normalColor = new Color(1f, 1f, 1f, 0f);
                colors.highlightedColor = NexusTheme.WithAlpha(NexusTheme.Text, 0.08f);
                colors.selectedColor = new Color(1f, 1f, 1f, 0f);
                colors.pressedColor = NexusTheme.WithAlpha(NexusTheme.Cyan, 0.22f);
                colors.colorMultiplier = 1f;
                colors.fadeDuration = hoverSeconds;
                button.colors = colors;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => SetBattleSpeed(value));
                seg.AddComponent<NexusUiMotion>().Press = true;

                var label = NexusUiFactory.CreateText(
                    seg.transform, "Label", BattleLayoutRules.SpeedLabel(value),
                    Vector2.zero, new Vector2(segW, height - 4f), 15f, NexusTheme.DimText,
                    TextAlignmentOptions.Center, FontStyles.Bold);
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = lr.offsetMax = Vector2.zero;
                label.raycastTarget = false;
                label.overflowMode = TextOverflowModes.Overflow;
                speedSegments.Add(new SpeedSegment { Speed = value, Rect = seg.transform as RectTransform, Label = label });
            }
            chip.transform.SetSiblingIndex(0);
        }

        private static float LiveSpeed =>
            SpeedController.Instance != null ? SpeedController.Instance.CurrentSpeed : Time.timeScale;

        private void ToggleSpeed()
        {
            SetBattleSpeed(BattleLayoutRules.NextSpeed(LiveSpeed));
        }

        private void SetBattleSpeed(float speed)
        {
            var controller = SpeedController.Instance;
            if (controller != null)
                controller.SetSpeed(speed);
            else
                Time.timeScale = speed;
            RefreshSpeedLabel();
        }

        private void RefreshSpeedLabel()
        {
            if (speedSegments.Count == 0) return;
            float speed = LiveSpeed;
            bool changed = !Mathf.Approximately(speed, shownSpeed);
            bool animate = shownSpeed >= 0f && changed;
            shownSpeed = speed;
            bool fast = BattleLayoutRules.IsSpeedSelected(speed, BattleLayoutRules.FastSpeed);
            Color accent = fast ? NexusTheme.Gold : NexusTheme.Cyan;

            float targetX = 2f;
            foreach (var seg in speedSegments)
            {
                bool on = BattleLayoutRules.IsSpeedSelected(speed, seg.Speed);
                seg.Label.color = on ? accent : NexusTheme.DimText;
                if (on && seg.Rect != null)
                    targetX = seg.Rect.anchoredPosition.x;
            }

            if (speedChipImage != null)
                speedChipImage.color = NexusTheme.WithAlpha(accent, 0.18f);
            if (speedChipUnderline != null)
                speedChipUnderline.color = accent;

            if (speedChip == null || !changed && !animate) return;
            if (speedChipMotion.IsActive())
                speedChipMotion.Cancel();
            var from = speedChip.anchoredPosition;
            var to = new Vector2(targetX, from.y);
            float seconds = GfUiMotion.Theme != null ? GfUiMotion.Theme.HoverLiftSeconds : 0.12f;
            if (!animate || seconds <= 0f)
            {
                speedChip.anchoredPosition = to;
                return;
            }
            var chip = speedChip;
            speedChipMotion = LMotion.Create(from.x, to.x, seconds)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(x => { if (chip != null) chip.anchoredPosition = new Vector2(x, to.y); })
                .AddTo(gameObject);
        }

        private void BuildStatusBar(Transform chrome)
        {
            var status = NexusUiFactory.CreatePanel(
                chrome,
                "Status Bar",
                NexusTheme.WithAlpha(NexusTheme.Background, 0.95f),
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                Vector2.zero,
                new Vector2(0f, BattleLayoutRules.StatusBarHeight),
                true);
            NexusUiFactory.CreateText(
                status.transform,
                "Hints",
                UiText.BattleStatusHint,
                new Vector2(16f, 2f),
                new Vector2(1600f, 18f),
                BattleLayoutRules.HintFontSize,
                NexusTheme.MutedText);
        }

        /// <summary>
        /// P1 #4 win-rate bar: green ally share from the left, red enemy share from the right, percentages at both
        /// ends, a divider at the split that flashes on a reversal. Stretches with the strip (log open/closed, 4:3).
        /// </summary>
        private void BuildTeamStrip(Transform chrome)
        {
            float h = BattleLayoutRules.TeamStripHeight;
            float bottom = BattleLayoutRules.StatusBarHeight;
            var strip = NexusUiFactory.CreatePanel(
                chrome,
                "Team Strip",
                NexusTheme.WithAlpha(NexusTheme.Background, 0.95f),
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, bottom),
                new Vector2(0f, bottom + h),
                false);
            NexusUiFactory.CreatePanel(
                strip.transform, "Rule", NexusTheme.Border,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -1f), Vector2.zero, false);

            Color ally = Hex(WinRateBarRules.AllyHex, NexusTheme.Green);
            Color enemy = Hex(WinRateBarRules.EnemyHex, NexusTheme.Red);
            winAllyCaption = NexusUiFactory.CreateText(
                strip.transform, "AllyCaption", UiText.BattleTeamAlly,
                Vector2.zero, new Vector2(44f, h), WinRateBarRules.CaptionFontSize, ally,
                TextAlignmentOptions.Left, FontStyles.Bold);
            winAllyPct = NexusUiFactory.CreateText(
                strip.transform, "AllyWinRate", "--",
                Vector2.zero, new Vector2(64f, h), WinRateBarRules.PercentFontSize, ally,
                TextAlignmentOptions.Left, FontStyles.Bold);
            winEnemyCaption = NexusUiFactory.CreateText(
                strip.transform, "EnemyCaption", UiText.BattleTeamEnemy,
                Vector2.zero, new Vector2(44f, h), WinRateBarRules.CaptionFontSize, enemy,
                TextAlignmentOptions.Right, FontStyles.Bold);
            winEnemyPct = NexusUiFactory.CreateText(
                strip.transform, "EnemyWinRate", "--",
                Vector2.zero, new Vector2(64f, h), WinRateBarRules.PercentFontSize, enemy,
                TextAlignmentOptions.Right, FontStyles.Bold);

            var barGo = new GameObject("WinRate Bar", typeof(RectTransform));
            barGo.transform.SetParent(strip.transform, false);
            winBar = (RectTransform)barGo.transform;
            winBar.anchorMin = new Vector2(0f, 0.5f);
            winBar.anchorMax = new Vector2(1f, 0.5f);
            winBar.pivot = new Vector2(0.5f, 0.5f);
            winBar.sizeDelta = new Vector2(0f, WinRateBarRules.BarHeight);

            winEnemyFill = StretchImage(winBar, "Enemy", enemy);
            winAllyFill = StretchImage(winBar, "Ally", ally);
            // Sprite-less Image ignores Filled mode, so the ally share is the fill rect's right anchor.
            winAllyFill.rectTransform.anchorMax = new Vector2(winShownFill, 1f);
            var frame = NexusUiFactory.CreatePanel(winBar, "Frame", new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, new Vector2(-1f, -1f), new Vector2(1f, 1f), false);
            var outline = frame.AddComponent<Outline>();
            outline.effectColor = NexusTheme.WithAlpha(NexusTheme.Border, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);

            var dividerGo = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            dividerGo.transform.SetParent(winBar, false);
            winDivider = (RectTransform)dividerGo.transform;
            winDivider.pivot = new Vector2(0.5f, 0.5f);
            winDivider.sizeDelta = new Vector2(WinRateBarRules.DividerWidth, WinRateBarRules.BarHeight + 8f);
            winDividerImage = dividerGo.GetComponent<Image>();
            winDividerImage.color = NexusTheme.Background;
            winDividerImage.raycastTarget = false;
            var flashGo = new GameObject("Swing Flash", typeof(RectTransform), typeof(Image));
            flashGo.transform.SetParent(winDivider, false);
            var flashRt = (RectTransform)flashGo.transform;
            flashRt.anchorMin = flashRt.anchorMax = new Vector2(0.5f, 0.5f);
            flashRt.sizeDelta = new Vector2(WinRateBarRules.FlashWidth, WinRateBarRules.BarHeight + 16f);
            winFlash = flashGo.GetComponent<Image>();
            winFlash.color = new Color(1f, 1f, 1f, 0f);
            winFlash.raycastTarget = false;

            // Dark pill so EST. / VICTORY / DEFEAT stay legible on top of either fill colour.
            var pillGo = new GameObject("Tag Pill", typeof(RectTransform), typeof(Image), typeof(Outline));
            pillGo.transform.SetParent(winBar, false);
            winTagPill = (RectTransform)pillGo.transform;
            winTagPill.anchorMin = winTagPill.anchorMax = winTagPill.pivot = new Vector2(0.5f, 0.5f);
            winTagPill.anchoredPosition = Vector2.zero;
            winTagPill.sizeDelta = new Vector2(64f, WinRateBarRules.BarHeight + 6f);
            var pillImg = pillGo.GetComponent<Image>();
            pillImg.color = NexusTheme.WithAlpha(NexusTheme.Background, 0.92f);
            pillImg.raycastTarget = false;
            pillGo.GetComponent<Outline>().effectDistance = new Vector2(1f, -1f);
            winTag = NexusUiFactory.CreateText(
                winTagPill, "Tag", "", Vector2.zero, new Vector2(160f, WinRateBarRules.BarHeight + 6f),
                WinRateBarRules.TagFontSize, NexusTheme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            var tagRt = winTag.rectTransform;
            tagRt.anchorMin = Vector2.zero;
            tagRt.anchorMax = Vector2.one;
            tagRt.offsetMin = tagRt.offsetMax = Vector2.zero;
            pillGo.SetActive(false);

            SetWinFill(winShownFill);
            ApplyWinBarLayout();
            UiFontScale.Changed += ApplyWinBarLayout;
            BindWinRateTracker();
        }

        private static Image StretchImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Color Hex(string hex, Color fallback) =>
            ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;

        /// <summary>End blocks widen with the global font scale; the bar takes whatever the strip leaves.</summary>
        private void ApplyWinBarLayout()
        {
            if (winBar == null)
                return;
            float scale = UiFontScale.Current;
            float width = chromeRect != null && chromeRect.rect.width > 0f ? chromeRect.rect.width : 1920f;
            float inset = WinRateBarRules.BarInset(width, scale);
            winBar.offsetMin = new Vector2(inset, winBar.offsetMin.y);
            winBar.offsetMax = new Vector2(-inset, winBar.offsetMax.y);
            winBar.sizeDelta = new Vector2(-2f * inset, WinRateBarRules.BarHeight);
            winBar.anchoredPosition = Vector2.zero;

            float block = inset - WinRateBarRules.SideMargin - WinRateBarRules.SideGap;
            float captionW = Mathf.Round(block * 0.4f);
            float pctW = block - captionW;
            float h = BattleLayoutRules.TeamStripHeight;
            PlaceLeft(winAllyCaption, WinRateBarRules.SideMargin, captionW, h);
            PlaceLeft(winAllyPct, WinRateBarRules.SideMargin + captionW, pctW, h);
            PlaceRight(winEnemyCaption, WinRateBarRules.SideMargin, captionW, h);
            PlaceRight(winEnemyPct, WinRateBarRules.SideMargin + captionW, pctW, h);
        }

        private static void PlaceLeft(TextMeshProUGUI text, float x, float w, float h)
        {
            if (text == null) return;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void PlaceRight(TextMeshProUGUI text, float right, float w, float h)
        {
            if (text == null) return;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-right, 0f);
            rt.sizeDelta = new Vector2(w, h);
        }

        private void SetWinFill(float fill)
        {
            winShownFill = fill;
            if (winAllyFill != null)
                winAllyFill.rectTransform.anchorMax = new Vector2(fill, 1f);
            if (winDivider != null)
            {
                winDivider.anchorMin = winDivider.anchorMax = new Vector2(fill, 0.5f);
                winDivider.anchoredPosition = Vector2.zero;
            }
        }

        /// <summary>Subscribe to the live tracker (it appears when BattleController starts the fight).</summary>
        private void BindWinRateTracker()
        {
            var tracker = BattleWinRateTracker.Instance;
            if (winTracker == tracker && winTracker != null)
                return;
            UnbindWinRateTracker();
            if (tracker == null)
                return;
            winTracker = tracker;
            winTracker.WinRateChanged += OnWinRateChanged;
            OnWinRateChanged(winTracker.CurrentWinRate);
        }

        private void UnbindWinRateTracker()
        {
            if (!ReferenceEquals(winTracker, null))
                winTracker.WinRateChanged -= OnWinRateChanged;
            winTracker = null;
        }

        private void OnEnable() => BindWinRateTracker();

        private void OnDisable() => UnbindWinRateTracker();

        /// <summary>Captures/review: push a snapshot as if the tracker had published it.</summary>
        /// <summary>Capture/debug: show a snapshot and hold it (live tracker updates are ignored until released).</summary>
        public void PreviewWinRate(BattleWinRateSnapshot snapshot)
        {
            winPreviewHold = true;
            ApplyWinRate(snapshot);
        }

        /// <summary>Drop a <see cref="PreviewWinRate"/> hold and show the live tracker value again.</summary>
        public void ReleaseWinRatePreview()
        {
            winPreviewHold = false;
            if (winTracker != null)
                ApplyWinRate(winTracker.CurrentWinRate);
        }

        private void OnWinRateChanged(BattleWinRateSnapshot s)
        {
            if (!winPreviewHold)
                ApplyWinRate(s);
        }

        private void ApplyWinRate(BattleWinRateSnapshot s)
        {
            if (winBar == null)
                return;
            bool has = WinRateBarRules.HasData(s.AllyWinRate, s.IsPriorEstimate, s.IsFinal, s.SampleCount, s.TurnIndex);
            float target = WinRateBarRules.AllyFill(s.AllyWinRate, s.IsFinal, has);
            int allyPct = s.IsFinal || !has ? WinRateBarRules.AllyPercent(target) : Mathf.Clamp(s.AllyPercent, 1, 99);
            winAllyPct.text = WinRateBarRules.PercentLabel(allyPct, s.IsPriorEstimate, has);
            winEnemyPct.text = WinRateBarRules.PercentLabel(100 - allyPct, s.IsPriorEstimate, has);

            float alpha = WinRateBarRules.FillAlpha(s.IsPriorEstimate, has);
            winAllyFill.color = NexusTheme.WithAlpha(winAllyFill.color, alpha);
            winEnemyFill.color = NexusTheme.WithAlpha(winEnemyFill.color, alpha);
            winDivider.gameObject.SetActive(WinRateBarRules.ShowDivider(s.IsFinal));

            var tag = WinRateBarRules.Tag(s.IsPriorEstimate, s.IsFinal, s.AllyWinRate, has);
            Color tagColor = NexusTheme.Text;
            switch (tag)
            {
                case WinRateBarTag.Estimate: winTag.text = UiText.BattleWinRateEstimate; break;
                case WinRateBarTag.Victory: winTag.text = UiText.BattleWinRateVictory; tagColor = Hex(WinRateBarRules.AllyHex, NexusTheme.Green); break;
                case WinRateBarTag.Defeat: winTag.text = UiText.BattleWinRateDefeat; tagColor = Hex(WinRateBarRules.EnemyHex, NexusTheme.Red); break;
                default: winTag.text = ""; break;
            }
            winTag.color = tagColor;
            if (winTagPill != null)
            {
                winTagPill.gameObject.SetActive(tag != WinRateBarTag.None);
                winTagPill.GetComponent<Outline>().effectColor = NexusTheme.WithAlpha(tagColor, 0.7f);
                winTagPill.sizeDelta = new Vector2(Mathf.Max(48f, winTag.GetPreferredValues(winTag.text).x + 16f),
                    WinRateBarRules.BarHeight + 6f);
            }

            if (winFillMotion.IsActive())
                winFillMotion.Cancel();
            float seconds = GfUiMotion.Theme != null ? GfUiMotion.Theme.WinRateFillSeconds : UiMotionRules.WinRateFillSeconds;
            if (Mathf.Approximately(winShownFill, target) || seconds <= 0f)
                SetWinFill(target);
            else
                winFillMotion = LMotion.Create(winShownFill, target, seconds)
                    .WithEase(Ease.OutCubic)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(SetWinFill)
                    .AddTo(gameObject);

            if (WinRateBarRules.ShouldFlash(s.IsSwing, s.Delta, s.IsFinal, s.IsPriorEstimate))
                PlaySwingFlash();
        }

        private void PlaySwingFlash()
        {
            if (winFlash == null)
                return;
            if (winFlashMotion.IsActive())
                winFlashMotion.Cancel();
            float seconds = GfUiMotion.Theme != null ? GfUiMotion.Theme.WinRateFlashSeconds : UiMotionRules.WinRateFlashSeconds;
            winFlashMotion = LMotion.Create(0f, 1f, seconds)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(u => { if (winFlash != null) winFlash.color = new Color(1f, 1f, 1f, WinRateBarRules.FlashAlpha(u)); })
                .AddTo(gameObject);
        }

        /// <summary>Freeze the reversal flash at its peak (captures).</summary>
        public void PreviewSwingFlashPeak()
        {
            if (winFlashMotion.IsActive())
                winFlashMotion.Cancel();
            if (winFlash != null)
                winFlash.color = Color.white;
        }

        private void StyleCardBars()
        {
            barsStyled = true;
            foreach (var card in Object.FindObjectsByType<Card>(FindObjectsSortMode.None))
            {
                if (card == null) continue;
                // One HP colour for allies and normal enemies; the boss card keeps its boss bar.
                if (card.healthBar != null)
                    card.healthBar.color = GfBattleHpBar.FillColor(card);
                if (card.energyBar != null)
                    card.energyBar.color = NexusTheme.Cyan;
            }
        }

        private void RefreshTeamHud()
        {
            float allyCur = 0f, allyMax = 0f, enemyCur = 0f, enemyMax = 0f;
            int energyReady = 0, enemySpecial = 0;
            foreach (var card in Object.FindObjectsByType<Card>(FindObjectsSortMode.None))
            {
                if (card == null || !card.gameObject.activeInHierarchy || card.cardEntity == null)
                    continue;
                float max = Mathf.Max(1f, card.cardEntity.Health);
                float cur = Mathf.Clamp(card.currentHealth, 0f, max);
                if (card.isPlayerCard)
                {
                    allyCur += cur;
                    allyMax += max;
                    if (card.cardEntity.maxEnergy > 0f
                        && card.currentEnergy >= card.cardEntity.maxEnergy - 0.01f)
                        energyReady++;
                }
                else
                {
                    enemyCur += cur;
                    enemyMax += max;
                    if (card.cardEntity.maxEnergy > 0f
                        && card.currentEnergy >= card.cardEntity.maxEnergy - 0.01f)
                        enemySpecial++;
                }
            }

            // Side totals now feed only energy/intent; the strip shows the live win rate (P1 #4).
            if (winTracker == null)
                BindWinRateTracker();
            if (energyLabel != null)
                energyLabel.text = UiText.BattleEnergyReady(energyReady);
            if (intentLabel != null)
            {
                intentLabel.text = enemySpecial > 0
                    ? UiText.BattleIntentSpecial(enemySpecial)
                    : UiText.BattleIntentIdle;
            }

            if (!barsStyled)
                StyleCardBars();
        }

        /// <summary>
        /// Symmetric nameplates over each half of the board (48px avatar, name, level, intent line),
        /// VS on top at the board centre, and a faint centre line. They follow the board when the log opens.
        /// </summary>
        private void BuildNameplates(RectTransform board)
        {
            if (board == null)
                return;

            var player = DataUtil.Instance != null ? DataUtil.Instance.GetCurrentPlayer() : null;
            string playerName = player != null && !string.IsNullOrEmpty(player.playerName) ? player.playerName : "Player";
            int playerLevel = player != null ? Mathf.Max(1, player.level) : 1;

            var encounter = EncounterCatalog.Get(BattleController.PendingEncounterId);
            string enemyName = encounter == null
                ? UiText.T("Enemy", "敌方")
                : UiText.T(
                    string.IsNullOrEmpty(encounter.displayName) ? "Enemy" : encounter.displayName,
                    string.IsNullOrEmpty(encounter.displayNameZh) ? encounter.displayName : encounter.displayNameZh);
            int enemyLevel = 1;
            if (encounter?.enemies != null)
            {
                foreach (var slot in encounter.enemies)
                {
                    if (slot != null && slot.level > enemyLevel)
                        enemyLevel = slot.level;
                }
            }

            float band = BattleLayoutRules.NameplateBand;
            NexusUiFactory.CreatePanel(
                board, "CenterLine", NexusTheme.WithAlpha(NexusTheme.Border, 0.45f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(-0.5f, 16f), new Vector2(0.5f, -(band + 6f)), false);

            var plates = NexusUiFactory.CreatePanel(
                board, "Nameplates", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -band), Vector2.zero, false);

            energyLabel = BuildPlate(plates.transform, true, playerName, playerLevel, "PlayerBannerPlaceholder");
            energyLabel.text = UiText.BattleEnergyReady(0);
            intentLabel = BuildPlate(plates.transform, false, enemyName, enemyLevel, "EnemyBannerPlaceholder");
            intentLabel.text = UiText.BattleIntentIdle;

            var vs = NexusUiFactory.CreateText(
                plates.transform, "VS", "VS",
                Vector2.zero, new Vector2(120f, 48f),
                38f, NexusTheme.Red, TextAlignmentOptions.Center, FontStyles.Bold | FontStyles.Italic);
            var vsRect = vs.rectTransform;
            vsRect.anchorMin = vsRect.anchorMax = vsRect.pivot = new Vector2(0.5f, 1f);
            vsRect.anchoredPosition = new Vector2(0f, -14f);
            vs.outlineWidth = 0.18f;
            vs.outlineColor = new Color32(0, 0, 0, 200);
            vs.transform.SetAsLastSibling();
            plates.transform.SetAsLastSibling();
        }

        /// <summary>One side's plate; returns its intent line.</summary>
        private static TextMeshProUGUI BuildPlate(Transform parent, bool ally, string title, int level, string portraitName)
        {
            float w = BattleLayoutRules.NameplateWidth;
            float avatar = BattleLayoutRules.NameplateAvatar;
            var plateObject = new GameObject(ally ? "AllyNameplate" : "EnemyNameplate", typeof(RectTransform));
            plateObject.transform.SetParent(parent, false);
            var plate = plateObject.GetComponent<RectTransform>();
            plate.anchorMin = plate.anchorMax = new Vector2(ally ? 0.25f : 0.75f, 1f);
            plate.pivot = new Vector2(0.5f, 1f);
            plate.sizeDelta = new Vector2(w, BattleLayoutRules.NameplateBand - 12f);
            plate.anchoredPosition = new Vector2(0f, -8f);

            var align = ally ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            Color side = ally ? NexusTheme.Cyan : NexusTheme.Red;
            float Mirror(float x, float width) => ally ? x : w - x - width;

            var frame = NexusUiFactory.CreateBox(
                plate, "Avatar", new Vector2(Mirror(0f, avatar + 4f), 0f), new Vector2(avatar + 4f, avatar + 4f),
                NexusTheme.SurfaceRaised, NexusTheme.WithAlpha(side, 0.8f));
            var portrait = UnityEngine.Resources.Load<Sprite>(ImageUtil.UIImagePath + portraitName);
            if (portrait != null)
            {
                var imageObject = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                imageObject.transform.SetParent(frame.transform, false);
                var imageRect = imageObject.GetComponent<RectTransform>();
                imageRect.anchorMin = imageRect.anchorMax = imageRect.pivot = new Vector2(0.5f, 0.5f);
                imageRect.sizeDelta = new Vector2(avatar, avatar);
                var image = imageObject.GetComponent<Image>();
                image.sprite = portrait;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            float textX = avatar + 16f;
            float textW = w - textX;
            var name = NexusUiFactory.CreateText(
                plate, "Name", title ?? "",
                new Vector2(Mirror(textX, textW), 2f), new Vector2(textW, 26f),
                BattleLayoutRules.NameFontSize, Color.white, align, FontStyles.Bold);
            // Ellipsis drops CJK on the first mesh build, before the dynamic fallback atlas has the glyphs.
            name.overflowMode = TextOverflowModes.Overflow;
            name.ForceMeshUpdate();
            NexusUiFactory.CreateText(
                plate, "Level", "Lv." + level,
                new Vector2(Mirror(textX, textW), 30f), new Vector2(textW, 18f),
                13f, NexusTheme.Gold, align);

            var intent = NexusUiFactory.CreateText(
                plate, "Intent", "",
                new Vector2(0f, avatar + 10f), new Vector2(w, 18f),
                BattleLayoutRules.IntentFontSize, ally ? NexusTheme.DimText : NexusTheme.Gold, align);
            intent.overflowMode = TextOverflowModes.Overflow;
            return intent;
        }

        private static void StyleBattleInfoIfPresent()
        {
            if (BattleInfo.Instance == null)
                return;

            foreach (TextMeshProUGUI text in BattleInfo.Instance.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                text.font = NexusUiFactory.GetRuntimeFont();
                text.color = NexusTheme.Gold;
            }
        }

        /// <summary>Keeps polling after a fight ends: idle spectate starts the next fight in the same scene.</summary>
        private IEnumerator PollRound()
        {
            bool ended = false;
            while (enabled)
            {
                bool inBattle = GameStatusManager.Instance != null && GameStatusManager.Instance.IsBattle;
                if (ended && inBattle)
                {
                    ended = false;
                    lastRound = -1;
                    if (modeLabel != null)
                        modeLabel.text = BattleController.PendingSpectateAutoCombat
                            ? UiText.BattleSpectateAuto
                            : UiText.AutoBattle;
                }

                int round = BattleController.Instance != null ? BattleController.Instance.CurrentRound : 0;
                if (!ended && round != lastRound && round > 0)
                {
                    lastRound = round;
                    if (roundLabel != null)
                        roundLabel.text = UiText.Turn(round);
                }

                if (!ended && !inBattle && GameStatusManager.Instance != null && lastRound > 0)
                {
                    ended = true;
                    if (modeLabel != null)
                        modeLabel.text = UiText.BattleEnd;
                }

                RefreshTeamHud();
                RefreshSpeedLabel();
                yield return new WaitForSeconds(0.25f);
            }
        }

        private static float LayoutTop => BattleLayoutRules.TopBarHeight;

        private static float LayoutBottom => BattleLayoutRules.StatusBarHeight + BattleLayoutRules.TeamStripHeight;

        /// <summary>
        /// One parent for the board and the log: BattleBoard (cards, nameplates, VS) fills the width
        /// the log drawer leaves free; the world-space card panels follow its card area.
        /// </summary>
        private void BuildBattleLayout(Transform chrome)
        {
            var root = NexusUiFactory.CreatePanel(
                chrome,
                "Battle Layout",
                new Color(0f, 0f, 0f, 0f),
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, LayoutBottom),
                new Vector2(0f, -LayoutTop),
                false);

            battleBoard = NexusUiFactory.CreatePanel(
                root.transform,
                "BattleBoard",
                new Color(0f, 0f, 0f, 0f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                false).GetComponent<RectTransform>();

            var cardArea = NexusUiFactory.CreatePanel(
                battleBoard,
                "CardArea",
                new Color(0f, 0f, 0f, 0f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(0f, -BattleLayoutRules.NameplateBand),
                false).GetComponent<RectTransform>();

            BuildLogPanel(root.transform);
            BuildLogHandle(root.transform);

            var layout = gameObject.GetComponent<BattleBoardLayout>();
            if (layout == null)
                layout = gameObject.AddComponent<BattleBoardLayout>();
            layout.Bind(cardArea);
            layout.ApplyBackdrop(BattleBackdrop.ResolveCurrent());

            // First entry defaults collapsed; an explicit prior player choice still wins.
            logOpen = PlayerPrefs.GetInt(LogOpenPrefKey, 0) == 1;
            OnChromeResized();
            ApplyLogWidth(logOpen ? BattleLayoutRules.LogOpenWidth(ChromeWidth) : 0f);

            BattleLog.Appended += OnLogAppended;
            BattleLog.Cleared += OnLogCleared;
            logDirty = true;
            scrollToEnd = true;
            RefreshTab();
            PlayLogHandleHint();
        }

        private float ChromeWidth => chromeRect != null && chromeRect.rect.width > 1f ? chromeRect.rect.width : 1920f;

        /// <summary>Right-side drawer whose width animates 0 ↔ open; content is clipped, not squeezed.</summary>
        private void BuildLogPanel(Transform root)
        {
            var panelObject = NexusUiFactory.CreatePanel(
                root,
                "LogPanel",
                NexusTheme.WithAlpha(NexusTheme.Surface, 0.94f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero,
                true);
            logPanel = panelObject.GetComponent<RectTransform>();
            logPanel.pivot = new Vector2(1f, 0.5f);
            logPanel.anchoredPosition = Vector2.zero;
            logPanel.sizeDelta = new Vector2(0f, 0f);
            panelObject.AddComponent<RectMask2D>();

            var content = new GameObject("LogContent", typeof(RectTransform));
            content.transform.SetParent(panelObject.transform, false);
            logContent = content.GetComponent<RectTransform>();
            logContent.anchorMin = new Vector2(0f, 0f);
            logContent.anchorMax = new Vector2(0f, 1f);
            logContent.pivot = new Vector2(0f, 0.5f);
            logContent.anchoredPosition = Vector2.zero;
            logContent.sizeDelta = new Vector2(BattleLayoutRules.LogMinWidth, 0f);

            var edge = NexusUiFactory.CreatePanel(
                content.transform,
                "Edge",
                NexusTheme.Border,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                Vector2.zero,
                new Vector2(1f, 0f),
                false);
            edge.transform.SetAsFirstSibling();

            logHeader = NexusUiFactory.CreateText(
                content.transform,
                "Header",
                UiText.BattleLogHeader,
                new Vector2(16f, 10f),
                new Vector2(BattleLayoutRules.LogMinWidth - 32f, 22f),
                14f,
                NexusTheme.Gold,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            var headerRect = logHeader.rectTransform;
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.sizeDelta = new Vector2(-32f, 22f);

            var viewport = new GameObject("LogScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewport.transform.SetParent(content.transform, false);
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(16f, 10f);
            viewportRect.offsetMax = new Vector2(-10f, -42f);
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0f);
            viewportImage.raycastTarget = true;

            logLabel = NexusUiFactory.CreateText(
                viewport.transform,
                "Body",
                "",
                Vector2.zero,
                new Vector2(BattleLayoutRules.LogMinWidth - 26f, 0f),
                BattleLayoutRules.LogFontSize,
                NexusTheme.Text);
            logLabel.richText = true;
            logLabel.textWrappingMode = TextWrappingModes.Normal;
            logLabel.overflowMode = TextOverflowModes.Overflow;
            logLabel.lineSpacing = BattleLayoutRules.LogLineSpacing;
            logLabel.paragraphSpacing = 6f;
            var bodyRect = logLabel.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 1f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.anchoredPosition = Vector2.zero;
            bodyRect.sizeDelta = new Vector2(-6f, 0f);
            var fitter = logLabel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            logScroll = viewport.GetComponent<ScrollRect>();
            logScroll.content = bodyRect;
            logScroll.viewport = viewportRect;
            logScroll.horizontal = false;
            logScroll.vertical = true;
            logScroll.movementType = ScrollRect.MovementType.Clamped;
            logScroll.scrollSensitivity = 28f;
        }

        /// <summary>
        /// Opens or closes the log drawer. <paramref name="instant"/> skips the slide (debug captures);
        /// <paramref name="remember"/> false leaves the player's saved open/closed choice untouched.
        /// </summary>
        public void SetLogOpen(bool open, bool instant = false, bool remember = true)
        {
            logOpen = open;
            if (remember)
                PlayerPrefs.SetInt(LogOpenPrefKey, open ? 1 : 0);
            if (open)
            {
                unread = 0;
                scrollToEnd = true;
                logDirty = true;
            }

            float target = open ? BattleLayoutRules.LogOpenWidth(ChromeWidth) : 0f;
            if (logMotion.IsActive())
                logMotion.Cancel();
            float seconds = GfUiMotion.Theme != null ? GfUiMotion.Theme.BattleLogSlideSeconds : BattleLayoutRules.LogSlideSeconds;
            if (instant || seconds <= 0f || Mathf.Approximately(logWidth, target))
            {
                ApplyLogWidth(target);
            }
            else
            {
                logMotion = LMotion.Create(logWidth, target, seconds)
                    .WithEase(Ease.OutCubic)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(ApplyLogWidth).AddTo(gameObject);
            }

            RefreshTab();
        }

        private void ApplyLogWidth(float width)
        {
            logWidth = Mathf.Max(0f, width);
            if (logPanel != null)
                logPanel.sizeDelta = new Vector2(logWidth, 0f);
            if (battleBoard != null)
                battleBoard.offsetMax = new Vector2(-logWidth, 0f);
            // The pull tab rides the drawer's left edge and its chevron turns with the same slide.
            if (logHandle != null)
                logHandle.anchoredPosition = new Vector2(-BattleLayoutRules.LogHandleOffset(logWidth), 0f);
            if (logHandleArrow != null)
                logHandleArrow.localEulerAngles = new Vector3(0f, 0f,
                    BattleLayoutRules.LogHandleArrowDegrees(logWidth, BattleLayoutRules.LogOpenWidth(ChromeWidth)));
        }

        /// <summary>
        /// ~36x120 vertical pull tab at the right-edge midline, attached to the drawer's left edge:
        /// chevron (Lucide chevron-left, ‹ glyph fallback) that rotates 180° while the drawer slides,
        /// vertical 「日志」 label and a red unread dot. Click toggles the drawer like the L key.
        /// </summary>
        private void BuildLogHandle(Transform root)
        {
            float w = BattleLayoutRules.LogHandleWidth, h = BattleLayoutRules.LogHandleHeight;
            var handle = NexusUiFactory.CreateBox(root, "Log Handle", Vector2.zero, new Vector2(w, h),
                NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.96f), NexusTheme.Border);
            logHandle = handle.transform as RectTransform;
            logHandle.anchorMin = logHandle.anchorMax = new Vector2(1f, 0.5f);
            logHandle.pivot = new Vector2(1f, 0.5f);
            logHandle.anchoredPosition = Vector2.zero;
            logHandleGroup = handle.AddComponent<CanvasGroup>();

            var image = handle.GetComponent<Image>();
            image.raycastTarget = true;
            var button = handle.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.35f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.9f, 1f);
            colors.selectedColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = GfUiMotion.Theme != null ? GfUiMotion.Theme.HoverLiftSeconds : 0.12f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(ToggleLog);
            handle.AddComponent<NexusUiMotion>().Press = true;

            // Gold accent on the outer (left) edge, like the drawer's edge rule.
            NexusUiFactory.CreateBox(handle.transform, "Accent", new Vector2(0f, 10f), new Vector2(2f, h - 20f),
                NexusTheme.WithAlpha(NexusTheme.Gold, 0.85f));

            var arrowHolder = new GameObject("Chevron", typeof(RectTransform));
            arrowHolder.transform.SetParent(handle.transform, false);
            logHandleArrow = arrowHolder.transform as RectTransform;
            logHandleArrow.anchorMin = logHandleArrow.anchorMax = new Vector2(0.5f, 1f);
            logHandleArrow.pivot = new Vector2(0.5f, 0.5f);
            logHandleArrow.anchoredPosition = new Vector2(1f, -22f);
            logHandleArrow.sizeDelta = new Vector2(20f, 20f);
            var chevron = LoadLucide("chevron-left");
            if (chevron != null)
            {
                var icon = arrowHolder.AddComponent<Image>();
                icon.sprite = chevron;
                icon.preserveAspect = true;
                icon.color = NexusTheme.Gold;
                icon.raycastTarget = false;
            }
            else
            {
                var glyph = NexusUiFactory.CreateText(arrowHolder.transform, "Glyph", "‹", Vector2.zero,
                    new Vector2(20f, 20f), 22f, NexusTheme.Gold, TextAlignmentOptions.Center, FontStyles.Bold);
                var gr = glyph.rectTransform;
                gr.anchorMin = Vector2.zero; gr.anchorMax = Vector2.one; gr.offsetMin = gr.offsetMax = Vector2.zero;
                glyph.overflowMode = TextOverflowModes.Overflow;
            }

            var label = NexusUiFactory.CreateText(handle.transform, "Label",
                BattleLayoutRules.VerticalLabel(LocalizationUtil.Get(BattleLayoutRules.LogHandleLabelId)),
                new Vector2(0f, 40f), new Vector2(w, h - 48f), 16f, NexusTheme.Text,
                TextAlignmentOptions.Top, FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.lineSpacing = 0f;

            logHandleDot = NexusUiFactory.CreateBox(handle.transform, "Unread Dot", new Vector2(w - 13f, 5f),
                new Vector2(9f, 9f), NexusTheme.Red);
            var dotImage = logHandleDot.GetComponent<Image>();
            dotImage.sprite = DotSprite();
            logHandleDot.SetActive(false);
            handle.transform.SetAsLastSibling();
        }

        private static Sprite LoadLucide(string name)
        {
            var sprites = UnityEngine.Resources.LoadAll<Sprite>("UI/Icons/Lucide/" + name);
            return sprites != null && sprites.Length > 0 ? sprites[0] : null;
        }

        private static Sprite dotSprite;

        /// <summary>Anti-aliased filled circle for the unread dot (procedural, no asset).</summary>
        private static Sprite DotSprite()
        {
            if (dotSprite != null) return dotSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GfUnreadDot", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(r - d) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            dotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            dotSprite.hideFlags = HideFlags.DontSave;
            return dotSprite;
        }

        /// <summary>First battle ever: the pull tab breathes twice so players find the log (skipped in captures).</summary>
        private void PlayLogHandleHint()
        {
            if (logHandleGroup == null || Assets.Resources.Scripts.Utils.CaptureDeterminism.Active)
                return;
            if (PlayerPrefs.GetInt(BattleLayoutRules.LogHandleHintPrefKey, 0) == 1)
                return;
            PlayerPrefs.SetInt(BattleLayoutRules.LogHandleHintPrefKey, 1);
            float seconds = (GfUiMotion.Theme != null ? GfUiMotion.Theme.PanelEnterSeconds : 0.22f) * 2f;
            var group = logHandleGroup;
            LMotion.Create(0f, BattleLayoutRules.LogHandleHintPulses * Mathf.PI * 2f, seconds * BattleLayoutRules.LogHandleHintPulses)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() => { if (group != null) group.alpha = 1f; })
                .Bind(t => { if (group != null) group.alpha = 0.55f + 0.45f * Mathf.Cos(t); })
                .AddTo(gameObject);
        }

        /// <summary>Keeps the drawer at ~22% of the current screen when the Game view or window resizes.</summary>
        private void OnChromeResized()
        {
            lastChromeWidth = chromeRect != null ? chromeRect.rect.width : 1920f;
            float open = BattleLayoutRules.LogOpenWidth(ChromeWidth);
            if (logContent != null)
                logContent.sizeDelta = new Vector2(open, 0f);
            if (logOpen && !logMotion.IsActive())
                ApplyLogWidth(open);
            ApplyWinBarLayout();
        }

        private void ToggleLog()
        {
            SetLogOpen(!logOpen);
        }

        private void OnLogAppended(string line)
        {
            if (logOpen && IsLogNearBottom())
                scrollToEnd = true;
            if (!logOpen)
                unread++;
            logDirty = true;
            RefreshTab();
        }

        /// <summary>Follow new lines unless the player scrolled up to read older ones.</summary>
        private bool IsLogNearBottom()
        {
            if (logScroll == null || logScroll.content == null || logScroll.viewport == null)
                return true;
            float overflow = logScroll.content.rect.height - logScroll.viewport.rect.height;
            return overflow <= 1f || logScroll.verticalNormalizedPosition * overflow <= 24f;
        }

        private void OnLogCleared()
        {
            unread = 0;
            logDirty = true;
            scrollToEnd = true;
            RefreshTab();
        }

        private void RefreshTab()
        {
            if (logHandleDot != null)
            {
                bool dot = BattleLayoutRules.ShowUnreadDot(logOpen, unread);
                if (logHandleDot.activeSelf != dot)
                    logHandleDot.SetActive(dot);
            }

            if (logHeader != null)
                logHeader.text = $"{UiText.BattleLogHeader}  <size=11><color=#64748B>{BattleLog.Entries.Count}/{BattleLog.MaxEntries}</color></size>";
        }

        private void RedrawLog()
        {
            logDirty = false;
            if (logLabel == null) return;
            var entries = BattleLog.Entries;
            logLabel.text = entries.Count == 0 ? UiText.BattleLogStart : string.Join("\n", entries);
            if (!scrollToEnd || logScroll == null) return;
            scrollToEnd = false;
            LayoutRebuilder.ForceRebuildLayoutImmediate(logLabel.rectTransform);
            logScroll.verticalNormalizedPosition = 0f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (logMotion.IsActive())
                logMotion.Cancel();
            if (speedChipMotion.IsActive())
                speedChipMotion.Cancel();
            if (winFillMotion.IsActive())
                winFillMotion.Cancel();
            if (winFlashMotion.IsActive())
                winFlashMotion.Cancel();
            UiFontScale.Changed -= ApplyWinBarLayout;
            UnbindWinRateTracker();
            BattleLog.Appended -= OnLogAppended;
            BattleLog.Cleared -= OnLogCleared;
        }

        private static void ReturnToBridge()
        {
            BattleSceneExit.ReturnToBridge();
        }

        private static void FleeBattle()
        {
            BattleSceneExit.Flee();
        }

        private void Update()
        {
            if (chromeRect != null && !Mathf.Approximately(chromeRect.rect.width, lastChromeWidth))
                OnChromeResized();
            if (logDirty && (logOpen || scrollToEnd))
                RedrawLog();

            if (Input.GetKeyDown(KeyCode.L))
                ToggleLog();

            if (Input.GetKeyDown(KeyCode.S))
                ToggleSpeed();

            if (Input.GetKeyDown(KeyCode.Escape))
                FleeBattle();
        }
    }
}
