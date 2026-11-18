using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Scripts.Utils;
using LitMotion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Dark sci-fi battle result breakdown inside ReportPanel/Player/Details: a code-drawn segmented
    /// tab pill (damage / damage taken / healing, same look as the battle 1X|2X pill) over one row per
    /// placed ally (portrait, name, palette bar, value, share). Replaces the white XCharts panels and the
    /// old art tab buttons, which stay in the scene but are hidden. Pure uGUI + LitMotion (GfUiMotionTheme).
    /// </summary>
    public sealed class GfBattleReportView : MonoBehaviour
    {
        public const string ViewName = "GfReportBreakdown";

        public struct Ally
        {
            public ReportEntry Entry;
            public Sprite Portrait;
            public bool Fallen;
        }

        sealed class Segment
        {
            public ReportStat Stat;
            public RectTransform Rect;
            public TextMeshProUGUI Label;
        }

        readonly List<Ally> allies = new List<Ally>();
        readonly List<Segment> segments = new List<Segment>();
        readonly List<MotionHandle> motions = new List<MotionHandle>();
        RectTransform chip;
        Image chipImage;
        Image chipUnderline;
        RectTransform rowsRoot;
        TextMeshProUGUI emptyLabel;
        MotionHandle chipMotion;
        float width;

        public ReportStat Selected { get; private set; } = BattleReportBreakdownRules.DefaultTab;
        public int RowCount
        {
            get
            {
                if (rowsRoot == null) return 0;
                int n = 0;
                for (int i = 0; i < rowsRoot.childCount; i++)
                    if (rowsRoot.GetChild(i).gameObject.activeSelf) n++;
                return n;
            }
        }

        static GfUiMotionTheme Theme => GfUiMotion.Theme;
        static float FillSeconds => Theme != null ? Theme.ResultBarFillSeconds : UiMotionRules.ResultBarFillSeconds;
        static float StaggerSeconds => Theme != null ? Theme.ResultBarStaggerSeconds : UiMotionRules.ResultBarStaggerSeconds;
        static float SlideSeconds => Theme != null ? Theme.ResultTabSlideSeconds : UiMotionRules.ResultTabSlideSeconds;
        static float HoverSeconds => Theme != null ? Theme.HoverLiftSeconds : UiMotionRules.HoverLiftSeconds;

        /// <summary>
        /// Builds (once) and fills the breakdown under <paramref name="details"/>. Idempotent; hides the
        /// legacy tab buttons / chart panels and the TabSwitcher that drives them.
        /// </summary>
        public static GfBattleReportView Show(RectTransform details, IList<Ally> data)
        {
            if (details == null)
                return null;
            HideLegacy(details);

            var bg = details.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.type = Image.Type.Simple;
                bg.color = NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.95f);
            }

            var existing = details.Find(ViewName);
            GfBattleReportView view;
            if (existing != null && existing.GetComponent<GfBattleReportView>() != null)
            {
                view = existing.GetComponent<GfBattleReportView>();
            }
            else
            {
                var go = new GameObject(ViewName, typeof(RectTransform));
                go.transform.SetParent(details, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                view = go.AddComponent<GfBattleReportView>();
                view.Build(details.rect.width > 1f ? details.rect.width : 600f);
            }
            view.transform.SetAsLastSibling();
            view.allies.Clear();
            if (data != null)
                view.allies.AddRange(data);
            view.Select(BattleReportBreakdownRules.DefaultTab, animateChip: false);
            return view;
        }

        static void HideLegacy(RectTransform details)
        {
            foreach (var name in new[] { "TabButtons", "TabPanels" })
            {
                var t = details.Find(name);
                if (t != null && t.gameObject.activeSelf)
                    t.gameObject.SetActive(false);
            }
            foreach (var behaviour in details.GetComponents<MonoBehaviour>())
            {
                if (behaviour != null && behaviour.GetType().Name == "TabSwitcher")
                    behaviour.enabled = false;
            }
        }

        void Build(float detailsWidth)
        {
            width = detailsWidth;
            float pad = BattleReportBreakdownRules.Padding;
            float h = BattleReportBreakdownRules.TabHeight;
            float segW = BattleReportBreakdownRules.TabSegmentWidth;
            var tabs = BattleReportBreakdownRules.Tabs;
            float pillW = segW * tabs.Length + 4f;

            var pill = NexusUiFactory.CreateBox(transform, "Tabs", new Vector2(pad, pad),
                new Vector2(pillW, h), NexusTheme.Background, NexusTheme.Border);
            var c = NexusUiFactory.CreateBox(pill.transform, "Selected", new Vector2(2f, 2f),
                new Vector2(segW, h - 4f), NexusTheme.WithAlpha(NexusTheme.Red, 0.18f));
            chip = (RectTransform)c.transform;
            chipImage = c.GetComponent<Image>();
            chipUnderline = NexusUiFactory.CreateBox(c.transform, "Underline", new Vector2(6f, h - 7f),
                new Vector2(segW - 12f, 2f), NexusTheme.Red).GetComponent<Image>();

            for (int i = 0; i < tabs.Length; i++)
            {
                var stat = tabs[i];
                var seg = NexusUiFactory.CreateBox(pill.transform, "Tab " + stat,
                    new Vector2(2f + i * segW, 2f), new Vector2(segW, h - 4f), Color.white);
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
                colors.fadeDuration = HoverSeconds;
                button.colors = colors;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Select(stat, animateChip: true));
                seg.AddComponent<NexusUiMotion>().Press = true;

                var label = NexusUiFactory.CreateText(seg.transform, "Label",
                    LocalizationUtil.Get(BattleReportBreakdownRules.TabLabelId(stat)),
                    Vector2.zero, new Vector2(segW, h - 4f), 16f, NexusTheme.DimText,
                    TextAlignmentOptions.Center, FontStyles.Bold);
                Stretch(label.rectTransform);
                label.overflowMode = TextOverflowModes.Overflow;
                segments.Add(new Segment { Stat = stat, Rect = (RectTransform)seg.transform, Label = label });
            }
            c.transform.SetSiblingIndex(0);

            float top = pad + h + 12f;
            var rows = new GameObject("Rows", typeof(RectTransform));
            rows.transform.SetParent(transform, false);
            rowsRoot = (RectTransform)rows.transform;
            rowsRoot.anchorMin = rowsRoot.anchorMax = rowsRoot.pivot = new Vector2(0f, 1f);
            rowsRoot.anchoredPosition = new Vector2(pad, -top);
            rowsRoot.sizeDelta = new Vector2(width - 2f * pad,
                BattleReportBreakdownRules.RowsHeight(BattleReportBreakdownRules.MaxRows));

            emptyLabel = NexusUiFactory.CreateText(transform, "Empty",
                LocalizationUtil.Get(BattleReportBreakdownRules.EmptyLabelId),
                new Vector2(pad, top + 40f), new Vector2(width - 2f * pad, 40f), 18f,
                NexusTheme.MutedText, TextAlignmentOptions.Center);
        }

        /// <summary>Switches the stat tab: slides the chip and rebuilds the sorted rows with staggered bar fills.</summary>
        public void Select(ReportStat stat, bool animateChip)
        {
            Selected = stat;
            Color accent = StatColor(stat);
            float targetX = 2f;
            foreach (var seg in segments)
            {
                bool on = seg.Stat == stat;
                seg.Label.color = on ? accent : NexusTheme.DimText;
                if (on) targetX = seg.Rect.anchoredPosition.x;
            }
            if (chipImage != null) chipImage.color = NexusTheme.WithAlpha(accent, 0.18f);
            if (chipUnderline != null) chipUnderline.color = accent;
            SlideChip(targetX, animateChip);
            RebuildRows(stat, accent);
        }

        void SlideChip(float targetX, bool animate)
        {
            if (chip == null) return;
            if (chipMotion.IsActive()) chipMotion.Cancel();
            var to = new Vector2(targetX, chip.anchoredPosition.y);
            float seconds = SlideSeconds;
            if (!animate || seconds <= 0f)
            {
                chip.anchoredPosition = to;
                return;
            }
            var rect = chip;
            chipMotion = LMotion.Create(chip.anchoredPosition.x, targetX, seconds)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(x => { if (rect != null) rect.anchoredPosition = new Vector2(x, to.y); })
                .AddTo(gameObject);
        }

        void RebuildRows(ReportStat stat, Color accent)
        {
            foreach (var m in motions)
                if (m.IsActive()) m.Cancel();
            motions.Clear();
            for (int i = rowsRoot.childCount - 1; i >= 0; i--)
            {
                var child = rowsRoot.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            var entries = new List<ReportEntry>(allies.Count);
            foreach (var a in allies) entries.Add(a.Entry);
            var rows = BattleReportBreakdownRules.Rows(entries, stat);
            bool empty = BattleReportBreakdownRules.IsEmpty(rows);
            emptyLabel.gameObject.SetActive(empty);
            if (empty)
                return;

            float rowW = rowsRoot.sizeDelta.x;
            float rh = BattleReportBreakdownRules.RowHeight;
            float ps = BattleReportBreakdownRules.PortraitSize;
            string shareFormat = LocalizationUtil.Get(BattleReportBreakdownRules.ShareLabelId);
            foreach (var row in rows)
            {
                var ally = allies[row.SourceIndex];
                var rowGo = NexusUiFactory.CreateBox(rowsRoot, "Row " + row.Rank,
                    new Vector2(0f, BattleReportBreakdownRules.RowTop(row.Rank)), new Vector2(rowW, rh),
                    NexusTheme.WithAlpha(NexusTheme.Surface, 0.9f));
                var rowGroup = rowGo.AddComponent<CanvasGroup>();
                float rowAlpha = ally.Fallen ? BattleReportBreakdownRules.FallenRowAlpha : 1f;

                // Rank accent strip on the left edge (top row gets the stat colour).
                NexusUiFactory.CreateBox(rowGo.transform, "Edge", Vector2.zero, new Vector2(3f, rh),
                    row.Rank == 0 ? accent : NexusTheme.Border);

                float py = (rh - ps) * 0.5f;
                var frame = NexusUiFactory.CreateBox(rowGo.transform, "Portrait", new Vector2(10f, py),
                    new Vector2(ps, ps), NexusTheme.Background, NexusTheme.WithAlpha(accent, row.Rank == 0 ? 0.9f : 0.35f));
                frame.AddComponent<RectMask2D>();
                if (ally.Portrait != null)
                {
                    var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
                    face.transform.SetParent(frame.transform, false);
                    var fr = (RectTransform)face.transform;
                    var sprite = ally.Portrait;
                    float aspect = sprite.rect.width > 0f ? sprite.rect.height / sprite.rect.width : 1f;
                    // Full-body art with transparent margins: zoom on the upper body so the face reads.
                    float zoom = BattleReportBreakdownRules.PortraitZoom;
                    fr.anchorMin = fr.anchorMax = fr.pivot = new Vector2(0.5f, 1f);
                    fr.sizeDelta = new Vector2(ps * zoom, ps * zoom * Mathf.Max(1f, aspect));
                    fr.anchoredPosition = new Vector2(0f, ps * BattleReportBreakdownRules.PortraitTopTrim);
                    var img = face.GetComponent<Image>();
                    img.sprite = sprite;
                    img.preserveAspect = false;
                    img.raycastTarget = false;
                }
                else
                {
                    var initial = NexusUiFactory.CreateText(frame.transform, "Initial",
                        string.IsNullOrEmpty(row.Name) ? "?" : row.Name.Substring(0, 1),
                        Vector2.zero, new Vector2(ps, ps), 18f, accent, TextAlignmentOptions.Center, FontStyles.Bold);
                    Stretch(initial.rectTransform);
                }

                float textX = 10f + ps + 12f;
                float valueW = 96f;
                float shareW = 64f;
                float barW = rowW - textX - valueW - shareW - 20f;
                var nameText = NexusUiFactory.CreateText(rowGo.transform, "Name", row.Name, new Vector2(textX, 5f),
                    new Vector2(barW, 22f), 16f, NexusTheme.Text, TextAlignmentOptions.Left, FontStyles.Bold);
                if (ally.Fallen)
                {
                    nameText.text = row.Name + "  <size=12><color=#F87171>" +
                                    LocalizationUtil.Get(BattleReportBreakdownRules.FallenLabelId) + "</color></size>";
                }

                var track = NexusUiFactory.CreateBox(rowGo.transform, "Track", new Vector2(textX, 31f),
                    new Vector2(barW, BattleReportBreakdownRules.BarHeight), NexusTheme.Background);
                var fill = NexusUiFactory.CreateBox(track.transform, "Fill", Vector2.zero,
                    new Vector2(0f, BattleReportBreakdownRules.BarHeight), accent);
                var fillRect = (RectTransform)fill.transform;

                NexusUiFactory.CreateText(rowGo.transform, "Value",
                    BattleReportBreakdownRules.FormatValue(row.Value),
                    new Vector2(rowW - valueW - shareW - 10f, 0f), new Vector2(valueW, rh), 20f, accent,
                    TextAlignmentOptions.Right, FontStyles.Bold);
                NexusUiFactory.CreateText(rowGo.transform, "Share",
                    string.Format(shareFormat, BattleReportBreakdownRules.FormatShare(row.Share)),
                    new Vector2(rowW - shareW - 6f, 0f), new Vector2(shareW, rh), 14f, NexusTheme.DimText,
                    TextAlignmentOptions.Right);

                float target = barW * Mathf.Clamp01(row.Fraction);
                float delay = BattleReportBreakdownRules.FillDelay(row.Rank, StaggerSeconds);
                float seconds = FillSeconds;
                rowGroup.alpha = rowAlpha;
                if (seconds <= 0f)
                {
                    fillRect.sizeDelta = new Vector2(target, fillRect.sizeDelta.y);
                    continue;
                }
                rowGroup.alpha = 0f;
                var fr2 = fillRect;
                var grp = rowGroup;
                motions.Add(LMotion.Create(0f, 1f, seconds)
                    .WithEase(Ease.OutCubic)
                    .WithDelay(delay)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(t =>
                    {
                        if (fr2 != null) fr2.sizeDelta = new Vector2(target * t, fr2.sizeDelta.y);
                        if (grp != null) grp.alpha = Mathf.Clamp01(t * 2f) * rowAlpha;
                    })
                    .AddTo(rowGo));
            }
        }

        public static Color StatColor(ReportStat stat) =>
            ColorUtility.TryParseHtmlString(BattleReportBreakdownRules.StatColorHex(stat), out var c) ? c : NexusTheme.Text;

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
