using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleLayoutRulesTests
    {
        static readonly float[] Widths = { 640f, 760f, 848f, 1000f, 1200f, 1488f, 1663f, 1920f, 2400f, 2560f };
        static readonly float[] Heights = { 560f, 700f, 874f, 1000f, 1201f };

        [Test]
        public void LogOpenWidth_IsAboutAFifthOfTheScreen_Clamped()
        {
            Assert.AreEqual(432f, BattleLayoutRules.LogOpenWidth(1920f), 0.01f);
            Assert.AreEqual(BattleLayoutRules.LogMinWidth, BattleLayoutRules.LogOpenWidth(1000f));
            Assert.AreEqual(BattleLayoutRules.LogMaxWidth, BattleLayoutRules.LogOpenWidth(3840f));
        }

        [Test]
        public void BoardWidth_ClosedIsFull_OpenShrinks()
        {
            Assert.AreEqual(1920f, BattleLayoutRules.BoardWidth(1920f, 0f));
            Assert.AreEqual(1488f, BattleLayoutRules.BoardWidth(1920f, 432f), 0.01f);
            Assert.AreEqual(0f, BattleLayoutRules.BoardWidth(300f, 432f));
        }

        [Test]
        public void SlotFromName_ParsesSceneCardNames()
        {
            Assert.AreEqual(0, BattleLayoutRules.SlotFromName("PlayerCard_1"));
            Assert.AreEqual(4, BattleLayoutRules.SlotFromName("EnermyCard_5"));
            Assert.AreEqual(-1, BattleLayoutRules.SlotFromName("EnermyCard_6"));
            Assert.AreEqual(-1, BattleLayoutRules.SlotFromName("Card"));
            Assert.AreEqual(-1, BattleLayoutRules.SlotFromName(null));
        }

        [Test]
        public void FrontColumnIsNearerTheCentreLine()
        {
            var l = BattleLayoutRules.Solve(1920f, 874f);
            Assert.Less(l.FrontX, l.BackX);
            for (int s = 0; s < 2; s++) Assert.IsTrue(BattleLayoutRules.IsFrontSlot(s));
            for (int s = 2; s < 5; s++) Assert.IsFalse(BattleLayoutRules.IsFrontSlot(s));
        }

        [Test]
        public void EnemySlotsMirrorAllySlots()
        {
            var l = BattleLayoutRules.Solve(1488f, 874f);
            for (int s = 0; s < BattleLayoutRules.SlotsPerSide; s++)
            {
                BattleLayoutRules.SlotPosition(l, true, s, out float ax, out float ay);
                BattleLayoutRules.SlotPosition(l, false, s, out float ex, out float ey);
                Assert.AreEqual(-ax, ex, 1e-4f);
                Assert.AreEqual(ay, ey, 1e-4f);
                Assert.Less(ax, 0f);
            }
        }

        [Test]
        public void Scale_IsUniformAndClamped()
        {
            foreach (var w in Widths)
            foreach (var h in Heights)
            {
                var l = BattleLayoutRules.Solve(w, h);
                Assert.GreaterOrEqual(l.Scale, BattleLayoutRules.MinCardScale - 1e-4f, $"{w}x{h}");
                Assert.LessOrEqual(l.Scale, BattleLayoutRules.MaxCardScale + 1e-4f, $"{w}x{h}");
            }

            Assert.AreEqual(BattleLayoutRules.MaxCardScale, BattleLayoutRules.Solve(1920f, 874f).Scale, 1e-4f);
            Assert.Less(BattleLayoutRules.Solve(900f, 874f).Scale, BattleLayoutRules.MaxCardScale);
        }

        [Test]
        public void OpeningTheLog_MovesCardsTowardTheCentre_WithoutShrinkingAt16x9()
        {
            var closed = BattleLayoutRules.Solve(1920f, 874f);
            var open = BattleLayoutRules.Solve(BattleLayoutRules.BoardWidth(1920f, 432f), 874f);
            Assert.Less(open.BackX, closed.BackX);
            Assert.AreEqual(closed.Scale, open.Scale, 1e-4f);
        }

        [Test]
        public void NoOverlap_AcrossBoardSizes()
        {
            foreach (var w in Widths)
            foreach (var h in Heights)
            {
                var l = BattleLayoutRules.Solve(w, h);
                float cardW = BattleLayoutRules.CardWidth * l.Scale;
                float cardH = BattleLayoutRules.CardHeight * l.Scale;
                // Allies and enemies never touch across the centre line.
                Assert.Greater(l.FrontX - cardW * 0.5f, 0f, $"{w}x{h} centre");
                // Front and back columns never overlap.
                Assert.GreaterOrEqual(l.PitchX, cardW, $"{w}x{h} columns");
                // Back-column rows (pitch apart) and the straddling front rows never overlap.
                Assert.GreaterOrEqual(l.PitchY, cardH, $"{w}x{h} rows");
            }
        }

        [Test]
        public void Cards_StayInsideTheBoard_WhenThereIsRoom()
        {
            foreach (var w in new[] { 1000f, 1200f, 1488f, 1920f })
            {
                var l = BattleLayoutRules.Solve(w, 874f);
                float cardW = BattleLayoutRules.CardWidth * l.Scale;
                float cardH = BattleLayoutRules.CardHeight * l.Scale;
                Assert.LessOrEqual(l.BackX + cardW * 0.5f, w * 0.5f - BattleLayoutRules.EdgeMargin + 1e-3f, $"{w}");
                Assert.LessOrEqual(2f * l.PitchY + cardH, 874f - 2f * BattleLayoutRules.EdgeMargin + 1e-3f, $"{w}");
            }
        }

        [Test]
        public void TopBarRow_PacksRightToLeftWithoutOverlap()
        {
            // Return, Flee, Speed pill, Mode (the Log button moved to the right-edge pull tab).
            var widths = new[] { 150f, 110f, 64f, 150f };
            var offsets = BattleLayoutRules.RightToLeftOffsets(widths);
            Assert.AreEqual(BattleLayoutRules.TopBarMargin, offsets[0]);
            for (int i = 1; i < widths.Length; i++)
                Assert.AreEqual(offsets[i - 1] + widths[i - 1] + BattleLayoutRules.TopBarGap, offsets[i], 1e-4f);
            float total = BattleLayoutRules.RowWidth(widths);
            Assert.AreEqual(offsets[3] + widths[3], total, 1e-4f);
            // Right group stays clear of a centred 220px round label at 1920 wide.
            Assert.Less(total, 1920f * 0.5f - 110f);
        }

        [Test]
        public void LogHandle_RidesTheDrawerEdge_AndChevronTurnsWithTheSlide()
        {
            Assert.AreEqual(36f, BattleLayoutRules.LogHandleWidth);
            Assert.AreEqual(120f, BattleLayoutRules.LogHandleHeight);
            float open = BattleLayoutRules.LogOpenWidth(1920f);
            Assert.AreEqual(0f, BattleLayoutRules.LogHandleOffset(0f), "closed: flush with the screen edge");
            Assert.AreEqual(open, BattleLayoutRules.LogHandleOffset(open), "open: on the drawer's left edge");
            Assert.AreEqual(0f, BattleLayoutRules.LogHandleOffset(-5f));
            Assert.AreEqual(0f, BattleLayoutRules.LogHandleArrowDegrees(0f, open), "closed shows ‹");
            Assert.AreEqual(180f, BattleLayoutRules.LogHandleArrowDegrees(open, open), "open shows ›");
            Assert.AreEqual(90f, BattleLayoutRules.LogHandleArrowDegrees(open * 0.5f, open), 1e-3f);
            Assert.AreEqual(180f, BattleLayoutRules.LogHandleArrowDegrees(open * 2f, open));
            Assert.AreEqual(0f, BattleLayoutRules.LogHandleArrowDegrees(10f, 0f));
            Assert.AreEqual(0.25f, BattleLayoutRules.LogSlideSeconds, "handle moves with the same slide");
            // Fits between the top bar and the status bar on a 4:3 (1440x1080 -> 1920x1440 ref) and 16:9 screen.
            Assert.Less(BattleLayoutRules.LogHandleHeight, 1080f - BattleLayoutRules.TopBarHeight - BattleLayoutRules.StatusBarHeight);
        }

        [Test]
        public void LogHandle_UnreadDotAndVerticalLabel()
        {
            Assert.IsTrue(BattleLayoutRules.ShowUnreadDot(false, 3));
            Assert.IsFalse(BattleLayoutRules.ShowUnreadDot(true, 3), "open log has nothing unread");
            Assert.IsFalse(BattleLayoutRules.ShowUnreadDot(false, 0));
            Assert.AreEqual("日\n志", BattleLayoutRules.VerticalLabel("日志"));
            Assert.AreEqual("L\nO\nG", BattleLayoutRules.VerticalLabel("LOG"));
            Assert.AreEqual("", BattleLayoutRules.VerticalLabel(null));
            Assert.AreEqual("ui.battle.log_tab", BattleLayoutRules.LogHandleLabelId);
        }

        [Test]
        public void SpeedToggle_IsOneTwo()
        {
            Assert.AreEqual(2f, BattleLayoutRules.NextSpeed(1f));
            Assert.AreEqual(1f, BattleLayoutRules.NextSpeed(2f));
            Assert.AreEqual(1f, BattleLayoutRules.NextSpeed(0.2f));
            Assert.AreEqual("1X", BattleLayoutRules.SpeedLabel(1f));
            Assert.AreEqual("2X", BattleLayoutRules.SpeedLabel(2f));
        }

        [Test]
        public void SpeedPill_TwoSegments_ExactlyOneSelected()
        {
            CollectionAssert.AreEqual(new[] { 1f, 2f }, BattleLayoutRules.SpeedSegments);
            foreach (var speed in new[] { 1f, 2f, 0.2f })
            {
                int selected = 0;
                foreach (var seg in BattleLayoutRules.SpeedSegments)
                    if (BattleLayoutRules.IsSpeedSelected(speed, seg)) selected++;
                Assert.AreEqual(1, selected, "speed " + speed);
            }
            Assert.IsTrue(BattleLayoutRules.IsSpeedSelected(2f, 2f));
            Assert.IsTrue(BattleLayoutRules.IsSpeedSelected(0.2f, 1f));
        }

        [Test]
        public void Vignette_DarkEdges_ClearCentre_Symmetric()
        {
            Assert.AreEqual(BattleLayoutRules.VignetteEdgeAlpha, BattleLayoutRules.VignetteAlpha(0f), 1e-4f);
            Assert.AreEqual(0f, BattleLayoutRules.VignetteAlpha(0.5f), 1e-4f);
            Assert.AreEqual(BattleLayoutRules.VignetteAlpha(0.1f), BattleLayoutRules.VignetteAlpha(0.9f), 1e-4f);
            Assert.Greater(BattleLayoutRules.VignetteAlpha(0.05f), BattleLayoutRules.VignetteAlpha(0.2f));
        }

        [Test]
        public void Veil_PeaksInTheMiddle_FadesToTheRim()
        {
            Assert.AreEqual(BattleLayoutRules.AstronautVeilAlpha, BattleLayoutRules.VeilAlpha(0.5f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, BattleLayoutRules.VeilAlpha(0f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, BattleLayoutRules.VeilAlpha(1f, 1f), 1e-4f);
        }
    }
}
