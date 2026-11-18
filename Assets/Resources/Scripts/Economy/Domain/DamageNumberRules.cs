using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Battle damage numbers: colour per kind (white / crit yellow / heal green / miss grey) and where each
    /// pop starts. Pops start above the card's top edge, staggered so consecutive hits do not stack,
    /// and never over the portrait centre. Units are card-local (CardBase is 140x200, pivot centre).
    /// </summary>
    public static class DamageNumberRules
    {
        public enum Kind
        {
            Normal,
            Critical,
            Heal,
            Miss,
            Block
        }

        public const string NormalHex = "#FFFFFF";
        public const string CriticalHex = "#FFD43B";
        public const string HealHex = "#4ADE80";
        public const string MissHex = "#A3B1C6";
        public const string BlockHex = "#8496AD";
        public const string OutlineHex = "#05070F";
        public const float OutlineWidth = 0.3f;
        public const float CriticalScale = 1.3f;
        public const float TopGap = 14f;
        public const float RowStep = 16f;
        public const float RiseUnits = 30f;

        /// <summary>Alpha over a pop's life (0..1): solid for the first half, then a linear fade.</summary>
        public static float FadeAlpha(float progress)
        {
            if (progress <= 0.5f) return 1f;
            if (progress >= 1f) return 0f;
            return 1f - (progress - 0.5f) * 2f;
        }

        private static readonly float[] StaggerX = { 0f, -30f, 30f, -15f, 15f, 0f };
        private static readonly int[] StaggerRow = { 0, 1, 1, 2, 2, 3 };

        public static Kind Classify(bool miss, bool heal, float criticalMultiplier)
        {
            if (miss) return Kind.Miss;
            if (heal) return Kind.Heal;
            return criticalMultiplier > 1f ? Kind.Critical : Kind.Normal;
        }

        public static string Hex(Kind kind)
        {
            switch (kind)
            {
                case Kind.Critical: return CriticalHex;
                case Kind.Heal: return HealHex;
                case Kind.Miss: return MissHex;
                case Kind.Block: return BlockHex;
                default: return NormalHex;
            }
        }

        public static string Label(Kind kind, float amount)
        {
            int n = (int)Math.Round(Math.Abs(amount), MidpointRounding.AwayFromZero);
            switch (kind)
            {
                case Kind.Miss: return "MISS";
                case Kind.Block: return "BLOCK";
                case Kind.Heal: return "+" + n;
                default: return "-" + n;
            }
        }

        public static float PopScale(Kind kind) => kind == Kind.Critical ? CriticalScale : 1f;

        /// <summary>Start position of the index-th pop (DamageInfo1 = 0) relative to the card centre.</summary>
        public static void StartOffset(int index, float cardHeight, out float x, out float y)
        {
            int i = ((index % StaggerX.Length) + StaggerX.Length) % StaggerX.Length;
            x = StaggerX[i];
            y = cardHeight * 0.5f + TopGap + StaggerRow[i] * RowStep;
        }

        /// <summary>DamageInfo1..6 → 0..5 from the scene object name; 0 when there is no numeric suffix.</summary>
        public static int IndexFromName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return 0;
            int end = name.Length;
            int start = end;
            while (start > 0 && char.IsDigit(name[start - 1]))
                start--;
            if (start == end)
                return 0;
            int n = int.Parse(name.Substring(start, end - start));
            return Math.Max(0, n - 1);
        }
    }
}
