using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Battle-scene layout numbers: chrome bands, the responsive log drawer, and the mirrored
    /// front/back card slots on the board. Engine-free so EditMode can lock the math.
    /// Chrome values are 1920x1080 overlay reference units; slot values are world-canvas units
    /// (CardBase is 140x200).
    /// </summary>
    public static class BattleLayoutRules
    {
        // Chrome bands
        public const float TopBarHeight = 56f;
        public const float TeamStripHeight = 32f;
        public const float StatusBarHeight = 22f;
        public const float NameplateBand = 96f;

        // Top bar / bottom bar / nameplates
        public const float RoundFontSize = 22f;
        public const float TopButtonHeight = 34f;
        public const float TopBarGap = 10f;
        public const float TopBarMargin = 16f;
        public const float TeamBarHeight = 12f;
        public const float TeamBarWidth = 300f;
        public const float TeamNumberFontSize = 14f;
        public const float HintFontSize = 12f;
        public const float NameplateAvatar = 48f;
        public const float NameplateWidth = 380f;
        public const float NameFontSize = 18f;
        public const float IntentFontSize = 12f;

        // Backdrop
        /// <summary>Default dim (Settings → 战斗画面 overrides it; see BattleVisualSettingsRules).</summary>
        public const float BackdropDim = BattleVisualSettingsRules.DefaultDimPercent / 100f;
        public const float RegionTintAlpha = 0.18f;
        public const float VignetteEdgeAlpha = 0.78f;
        public const float VignetteReach = 0.32f;
        public const float AstronautVeilAlpha = 0.9f;

        // Speed toggle
        public const float NormalSpeed = 1f;
        public const float FastSpeed = 2f;

        // Log drawer
        public const float LogOpenFraction = 0.225f;
        public const float LogMinWidth = 340f;
        public const float LogMaxWidth = 480f;
        public const float LogSlideSeconds = 0.25f;
        public const float LogFontSize = 13f;
        public const float LogLineSpacing = 14f;

        // Card slots
        public const int SlotsPerSide = 5;
        public const float CardWidth = 140f;
        public const float CardHeight = 200f;
        public const float ColumnPitch = 290f;
        public const float RowPitch = 250f;
        public const float CenterGap = 60f;
        public const float EdgeMargin = 24f;
        public const float MinColumnGap = 16f;
        public const float MinRowGap = 10f;
        public const float MinCardScale = 0.8f;
        public const float MaxCardScale = 1.1f;
        public const float ActiveCardScale = 1.08f;
        public const float RestCardScale = 1f;

        public struct SideLayout
        {
            public float Scale;
            public float FrontX;
            public float BackX;
            public float PitchX;
            public float PitchY;
        }

        /// <summary>Open drawer width for a chrome canvas width: ~22% of the screen, clamped.</summary>
        // Log pull tab: a vertical handle on the drawer's left edge at the right-edge midline (replaces the
        // top-bar Log button). Closed it hugs the screen edge; open it rides the drawer's left edge.
        public const float LogHandleWidth = 36f;
        public const float LogHandleHeight = 120f;
        public const string LogHandleLabelId = "ui.battle.log_tab";
        public const string LogHandleHintPrefKey = "gf_battle_log_tab_hinted";
        public const int LogHandleHintPulses = 2;

        /// <summary>Handle's right edge offset from the screen's right edge: the drawer's current width.</summary>
        public static float LogHandleOffset(float logWidth) => Math.Max(0f, logWidth);

        /// <summary>
        /// Chevron rotation (degrees) tied to the drawer slide: 0 closed (‹, pull left to open),
        /// 180 open (›, push right to close), interpolated while the drawer moves.
        /// </summary>
        public static float LogHandleArrowDegrees(float logWidth, float openWidth)
        {
            if (openWidth <= 0f) return 0f;
            return 180f * Clamp(logWidth / openWidth, 0f, 1f);
        }

        /// <summary>Red unread dot (replaces the old "+N" badge): only while closed with unseen lines.</summary>
        public static bool ShowUnreadDot(bool logOpen, int unread) => !logOpen && unread > 0;

        /// <summary>Vertical label: one character / letter per line ("日\n志", "L\no\ng").</summary>
        public static string VerticalLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return string.Empty;
            var sb = new System.Text.StringBuilder(label.Length * 2);
            for (int i = 0; i < label.Length; i++)
            {
                if (char.IsWhiteSpace(label[i])) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(label[i]);
            }
            return sb.ToString();
        }

        public static float LogOpenWidth(float canvasWidth)
        {
            return Clamp(canvasWidth * LogOpenFraction, LogMinWidth, LogMaxWidth);
        }

        /// <summary>Board width left of the drawer; never negative.</summary>
        public static float BoardWidth(float canvasWidth, float logWidth)
        {
            return Math.Max(0f, canvasWidth - Math.Max(0f, logWidth));
        }

        /// <summary>Slots 0-1 are the front column (toward the centre line); 2-4 the back column.</summary>
        public static bool IsFrontSlot(int slot) => slot == 0 || slot == 1;

        /// <summary>Row offset in row-pitch units: front rows straddle the middle, back rows are top/middle/bottom.</summary>
        public static float RowOffset(int slot)
        {
            switch (slot)
            {
                case 0: return 0.5f;
                case 1: return -0.5f;
                case 2: return 1f;
                case 3: return 0f;
                case 4: return -1f;
                default: return 0f;
            }
        }

        /// <summary>
        /// Uniform card scale and column/row pitch for one side of a board of the given size (board centre = origin).
        /// Cards shrink uniformly to <see cref="MinCardScale"/>; below that the pitch compresses instead of overlapping.
        /// </summary>
        public static SideLayout Solve(float boardWidth, float boardHeight)
        {
            float half = Math.Max(0f, boardWidth) * 0.5f;
            float span = Math.Max(0f, half - EdgeMargin - CenterGap * 0.5f);
            float usableHeight = Math.Max(0f, boardHeight - 2f * EdgeMargin);

            float byWidth = span / (ColumnPitch + CardWidth);
            float byHeight = usableHeight / (2f * RowPitch + CardHeight);
            float scale = Clamp(Math.Min(byWidth, byHeight), MinCardScale, MaxCardScale);

            float cardW = CardWidth * scale;
            float cardH = CardHeight * scale;
            float minPitchX = cardW + MinColumnGap * scale;
            float pitchX = Math.Max(minPitchX, Math.Min(ColumnPitch * scale, span - cardW));
            float group = pitchX + cardW;
            float center = CenterGap * 0.5f + Math.Max(span, group) * 0.5f;

            float minPitchY = cardH + MinRowGap * scale;
            float pitchY = Math.Max(minPitchY, Math.Min(RowPitch * scale, (usableHeight - cardH) * 0.5f));

            return new SideLayout
            {
                Scale = scale,
                FrontX = center - pitchX * 0.5f,
                BackX = center + pitchX * 0.5f,
                PitchX = pitchX,
                PitchY = pitchY
            };
        }

        /// <summary>Slot centre relative to the board centre. Allies sit left, enemies mirror to the right.</summary>
        public static void SlotPosition(SideLayout layout, bool ally, int slot, out float x, out float y)
        {
            float magnitude = IsFrontSlot(slot) ? layout.FrontX : layout.BackX;
            x = ally ? -magnitude : magnitude;
            y = RowOffset(slot) * layout.PitchY;
        }

        /// <summary>Slot index from a scene card name such as PlayerCard_3 / EnermyCard_5 (1-based suffix); -1 if none.</summary>
        public static int SlotFromName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return -1;
            int us = name.LastIndexOf('_');
            if (us < 0 || us == name.Length - 1)
                return -1;
            if (!int.TryParse(name.Substring(us + 1), out int n))
                return -1;
            int slot = n - 1;
            return slot >= 0 && slot < SlotsPerSide ? slot : -1;
        }

        /// <summary>
        /// Right-anchored offsets for a row of top-bar items listed right to left
        /// (e.g. Return, Flee, Log, Speed, Mode). Element i's right edge sits at -result[i].
        /// </summary>
        public static float[] RightToLeftOffsets(float[] widths, float gap = TopBarGap, float margin = TopBarMargin)
        {
            if (widths == null)
                return new float[0];
            var offsets = new float[widths.Length];
            float x = margin;
            for (int i = 0; i < widths.Length; i++)
            {
                offsets[i] = x;
                x += Math.Max(0f, widths[i]) + gap;
            }

            return offsets;
        }

        /// <summary>Total width a right-to-left row needs, margin included.</summary>
        public static float RowWidth(float[] widths, float gap = TopBarGap, float margin = TopBarMargin)
        {
            if (widths == null || widths.Length == 0)
                return margin;
            float sum = margin;
            for (int i = 0; i < widths.Length; i++)
                sum += Math.Max(0f, widths[i]);
            return sum + gap * (widths.Length - 1);
        }

        /// <summary>The top-bar speed button only toggles 1X ↔ 2X; any other speed returns to 1X.</summary>
        public static float NextSpeed(float current)
        {
            return Math.Abs(current - NormalSpeed) < 0.01f ? FastSpeed : NormalSpeed;
        }

        /// <summary>The two segments of the top-bar speed pill, left to right.</summary>
        public static readonly float[] SpeedSegments = { NormalSpeed, FastSpeed };

        public const float SpeedPillSegmentWidth = 46f;

        /// <summary>Pill segment that reads as selected for the live speed; anything but 2X lights 1X.</summary>
        public static bool IsSpeedSelected(float speed, float segment)
        {
            bool fast = Math.Abs(speed - FastSpeed) < 0.01f;
            return Math.Abs(segment - FastSpeed) < 0.01f ? fast : !fast;
        }

        public static string SpeedLabel(float speed)
        {
            return Math.Abs(speed - FastSpeed) < 0.01f ? "2X" : Math.Abs(speed - NormalSpeed) < 0.01f ? "1X" : speed.ToString("0.#") + "X";
        }

        /// <summary>
        /// Side vignette alpha for a horizontal position u in [0,1]: darkest at the screen edges,
        /// clear across the middle (smoothstep falloff over <see cref="VignetteReach"/>).
        /// </summary>
        public static float VignetteAlpha(float u)
        {
            u = Clamp(u, 0f, 1f);
            float edge = Math.Min(u, 1f - u);
            float t = Clamp(edge / VignetteReach, 0f, 1f);
            float smooth = t * t * (3f - 2f * t);
            return VignetteEdgeAlpha * (1f - smooth);
        }

        /// <summary>Radial veil alpha (0 at the rim, <see cref="AstronautVeilAlpha"/> at the centre) for a unit-square point.</summary>
        public static float VeilAlpha(float u, float v)
        {
            float dx = (u - 0.5f) * 2f;
            float dy = (v - 0.5f) * 2f;
            float r = (float)Math.Sqrt(dx * dx + dy * dy);
            float t = Clamp(1f - r, 0f, 1f);
            float smooth = t * t * (3f - 2f * t);
            return AstronautVeilAlpha * Clamp(smooth * 1.9f, 0f, 1f);
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }
}
