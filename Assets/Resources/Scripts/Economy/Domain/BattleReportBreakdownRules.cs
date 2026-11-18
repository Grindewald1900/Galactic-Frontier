using System;
using System.Collections.Generic;
using System.Globalization;

namespace Assets.Resources.Scripts.Economy.Domain
{
    public enum ReportStat
    {
        Damage = 0,
        Injury = 1,
        Heal = 2
    }

    /// <summary>One placed ally's battle totals.</summary>
    public struct ReportEntry
    {
        public string Id;
        public string Name;
        public float Damage;
        public float Injury;
        public float Heal;
    }

    /// <summary>One breakdown row for the selected stat (sorted, with bar fraction and share).</summary>
    public struct ReportRow
    {
        public int SourceIndex;
        public string Id;
        public string Name;
        public float Value;
        /// <summary>Bar fill 0..1 relative to the top value.</summary>
        public float Fraction;
        /// <summary>Share of the stat total 0..1.</summary>
        public float Share;
        public int Rank;
    }

    /// <summary>
    /// Battle result per-character breakdown (dark sci-fi report): stat tabs, ordering, bar fractions,
    /// colours and layout numbers. Engine-free so EditMode locks the math.
    /// </summary>
    public static class BattleReportBreakdownRules
    {
        public static readonly ReportStat[] Tabs = { ReportStat.Damage, ReportStat.Injury, ReportStat.Heal };
        public const ReportStat DefaultTab = ReportStat.Damage;

        // Layout (report Details box is 600x400).
        public const float Padding = 14f;
        public const float TabHeight = 34f;
        public const float TabSegmentWidth = 120f;
        public const float RowHeight = 50f;
        public const float RowGap = 8f;
        public const float PortraitSize = 40f;
        /// <summary>Portrait crop: full-body art is scaled up and shifted up so the head fills the frame.</summary>
        public const float PortraitZoom = 2.2f;
        public const float PortraitTopTrim = 0.25f;
        public const float BarHeight = 8f;
        public const int MaxRows = 5;

        /// <summary>UiStrings ids for the tab labels, same order as <see cref="Tabs"/>.</summary>
        public static string TabLabelId(ReportStat stat) => stat switch
        {
            ReportStat.Injury => "ui.battle.report.tab_injury",
            ReportStat.Heal => "ui.battle.report.tab_heal",
            _ => "ui.battle.report.tab_damage"
        };

        public const string EmptyLabelId = "ui.battle.report.empty";
        public const string ShareLabelId = "ui.battle.report.share";
        public const string FallenLabelId = "ui.battle.report.fallen";
        /// <summary>Fallen allies stay listed (defeat reports would otherwise be empty), dimmed.</summary>
        public const float FallenRowAlpha = 0.6f;

        /// <summary>Palette accent per stat: damage red, damage taken cyan, healing green (NexusTheme).</summary>
        public static string StatColorHex(ReportStat stat) => stat switch
        {
            ReportStat.Injury => "#38BDF8",
            ReportStat.Heal => "#34D399",
            _ => "#F87171"
        };

        public static float Value(ReportEntry entry, ReportStat stat)
        {
            float v = stat switch
            {
                ReportStat.Injury => entry.Injury,
                ReportStat.Heal => entry.Heal,
                _ => entry.Damage
            };
            return float.IsNaN(v) || v < 0f ? 0f : v;
        }

        /// <summary>Rows for one stat: highest first, ties keep board order; fraction vs top, share vs total.</summary>
        public static List<ReportRow> Rows(IList<ReportEntry> entries, ReportStat stat)
        {
            var rows = new List<ReportRow>();
            if (entries == null)
                return rows;
            float max = 0f, total = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                float v = Value(entries[i], stat);
                max = Math.Max(max, v);
                total += v;
                rows.Add(new ReportRow { SourceIndex = i, Id = entries[i].Id, Name = entries[i].Name ?? "", Value = v });
            }
            rows.Sort((a, b) =>
            {
                int byValue = b.Value.CompareTo(a.Value);
                return byValue != 0 ? byValue : a.SourceIndex.CompareTo(b.SourceIndex);
            });
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                r.Rank = i;
                r.Fraction = max > 0f ? r.Value / max : 0f;
                r.Share = total > 0f ? r.Value / total : 0f;
                rows[i] = r;
            }
            if (rows.Count > MaxRows)
                rows.RemoveRange(MaxRows, rows.Count - MaxRows);
            return rows;
        }

        public static bool IsEmpty(IList<ReportRow> rows)
        {
            if (rows == null) return true;
            foreach (var r in rows)
                if (r.Value > 0f) return false;
            return true;
        }

        /// <summary>Whole number with thousands separators (combat totals are fractional internally).</summary>
        public static string FormatValue(float value) =>
            Math.Round(Math.Max(0f, value), MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture);

        public static string FormatShare(float share) =>
            Math.Round(Math.Max(0f, Math.Min(1f, share)) * 100f, MidpointRounding.AwayFromZero)
                .ToString("0", CultureInfo.InvariantCulture) + "%";

        /// <summary>Rows fill top to bottom: rank r starts r * stagger seconds after the tab opens.</summary>
        public static float FillDelay(int rank, float staggerSeconds) => Math.Max(0, rank) * Math.Max(0f, staggerSeconds);

        /// <summary>Y offset (from the top of the rows area) of row <paramref name="rank"/>.</summary>
        public static float RowTop(int rank) => Math.Max(0, rank) * (RowHeight + RowGap);

        /// <summary>Rows area height needed for <paramref name="count"/> rows.</summary>
        public static float RowsHeight(int count) =>
            count <= 0 ? 0f : count * RowHeight + (count - 1) * RowGap;
    }
}
