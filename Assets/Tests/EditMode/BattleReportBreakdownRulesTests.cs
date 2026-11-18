using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleReportBreakdownRulesTests
    {
        static List<ReportEntry> Sample() => new List<ReportEntry>
        {
            new ReportEntry { Id = "a", Name = "Asra", Damage = 120f, Injury = 30f, Heal = 0f },
            new ReportEntry { Id = "m", Name = "Magki", Damage = 480.4f, Injury = 10f, Heal = 0f },
            new ReportEntry { Id = "s", Name = "Sernia", Damage = 120f, Injury = 60f, Heal = 75f },
        };

        [Test]
        public void Rows_SortHighestFirst_TiesKeepBoardOrder()
        {
            var rows = BattleReportBreakdownRules.Rows(Sample(), ReportStat.Damage);
            CollectionAssert.AreEqual(new[] { "m", "a", "s" }, rows.ConvertAll(r => r.Id));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, rows.ConvertAll(r => r.Rank));
        }

        [Test]
        public void Fraction_IsRelativeToTop_ShareToTotal()
        {
            var rows = BattleReportBreakdownRules.Rows(Sample(), ReportStat.Injury);
            Assert.AreEqual("s", rows[0].Id);
            Assert.AreEqual(1f, rows[0].Fraction, 1e-5f);
            Assert.AreEqual(0.5f, rows[1].Fraction, 1e-5f);
            Assert.AreEqual(0.6f, rows[0].Share, 1e-5f);
        }

        [Test]
        public void AllZero_IsEmpty_WithZeroBars()
        {
            var rows = BattleReportBreakdownRules.Rows(new List<ReportEntry>
            {
                new ReportEntry { Id = "a", Heal = 0f },
                new ReportEntry { Id = "b", Heal = -5f },
            }, ReportStat.Heal);
            Assert.IsTrue(BattleReportBreakdownRules.IsEmpty(rows));
            Assert.AreEqual(0f, rows[0].Fraction);
            Assert.AreEqual(0f, rows[1].Value, "negative totals clamp to zero");
            Assert.IsFalse(BattleReportBreakdownRules.IsEmpty(BattleReportBreakdownRules.Rows(Sample(), ReportStat.Heal)));
        }

        [Test]
        public void Rows_CapAtFiveAndHandleNull()
        {
            var many = new List<ReportEntry>();
            for (int i = 0; i < 7; i++) many.Add(new ReportEntry { Id = "c" + i, Damage = i });
            Assert.AreEqual(BattleReportBreakdownRules.MaxRows, BattleReportBreakdownRules.Rows(many, ReportStat.Damage).Count);
            Assert.AreEqual(0, BattleReportBreakdownRules.Rows(null, ReportStat.Damage).Count);
        }

        [Test]
        public void Formatting()
        {
            Assert.AreEqual("480", BattleReportBreakdownRules.FormatValue(480.4f));
            Assert.AreEqual("24,027", BattleReportBreakdownRules.FormatValue(24026.6f));
            Assert.AreEqual("0", BattleReportBreakdownRules.FormatValue(-3f));
            Assert.AreEqual("62%", BattleReportBreakdownRules.FormatShare(0.6249f));
        }

        [Test]
        public void Tabs_ThreeStats_DistinctPaletteColours_AndStringIds()
        {
            Assert.AreEqual(3, BattleReportBreakdownRules.Tabs.Length);
            Assert.AreEqual(ReportStat.Damage, BattleReportBreakdownRules.DefaultTab);
            var colours = new HashSet<string>();
            var ids = new HashSet<string>();
            foreach (var t in BattleReportBreakdownRules.Tabs)
            {
                colours.Add(BattleReportBreakdownRules.StatColorHex(t));
                ids.Add(BattleReportBreakdownRules.TabLabelId(t));
            }
            Assert.AreEqual(3, colours.Count);
            Assert.AreEqual(3, ids.Count);
        }

        [Test]
        public void Layout_FiveRowsFitTheDetailsBox()
        {
            // Details box 600x400: padding + tabs + gap + rows must fit.
            float used = BattleReportBreakdownRules.Padding * 2f + BattleReportBreakdownRules.TabHeight + 12f
                         + BattleReportBreakdownRules.RowsHeight(BattleReportBreakdownRules.MaxRows);
            Assert.LessOrEqual(used, 400f);
            Assert.LessOrEqual(BattleReportBreakdownRules.TabSegmentWidth * 3f + 4f, 600f - 2f * BattleReportBreakdownRules.Padding);
            Assert.AreEqual(0f, BattleReportBreakdownRules.FillDelay(0, 0.05f));
            Assert.AreEqual(0.1f, BattleReportBreakdownRules.FillDelay(2, 0.05f), 1e-6f);
            Assert.AreEqual(BattleReportBreakdownRules.RowHeight + BattleReportBreakdownRules.RowGap, BattleReportBreakdownRules.RowTop(1));
            Assert.GreaterOrEqual(BattleReportBreakdownRules.PortraitZoom, 1f, "portrait crop never shrinks the art");
            Assert.Greater(BattleReportBreakdownRules.FallenRowAlpha, 0.3f, "fallen allies stay readable");
            Assert.Less(BattleReportBreakdownRules.FallenRowAlpha, 1f);
            Assert.Less(BattleReportBreakdownRules.PortraitTopTrim, BattleReportBreakdownRules.PortraitZoom - 1f + 0.5f);
        }

        [Test]
        public void ResultMotionDefaults_AreSane()
        {
            Assert.Greater(UiMotionRules.ResultBarFillSeconds, 0.1f);
            Assert.Less(UiMotionRules.ResultBarFillSeconds, 1f);
            Assert.Greater(UiMotionRules.ResultTabSlideSeconds, 0.05f);
            Assert.Less(UiMotionRules.ResultBarStaggerSeconds * BattleReportBreakdownRules.MaxRows, 0.5f);
        }
    }
}
