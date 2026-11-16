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

        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }
}
