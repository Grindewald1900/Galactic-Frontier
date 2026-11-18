using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Battle damage numbers: colour per kind (white / crit yellow / heal green / miss grey / block slate) and
    /// where each pop starts. Pops start above the card's top edge and never over the portrait centre.
    /// Pops alive on one card stack like a feed: a new pop starts at the base row and pushes every live pop
    /// on that card up one row (a full text height), so numbers never draw on top of each other; pops that
    /// land in the same moment also start a theme stagger apart. Units are card-local (CardBase is 140x200,
    /// pivot centre).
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
        /// <summary>Vertical distance between pop rows: one pop text height (bold ~28 units) plus a gap.</summary>
        public const float RowStep = 30f;
        public const float PopTextHeight = 28f;
        public const float RiseUnits = 30f;
        /// <summary>Two pops starting within this many seconds on one card count as the same moment.</summary>
        public const float SameMomentSeconds = 0.05f;

        /// <summary>Battle log word for a fully blocked hit (same muted family as MISS / 未命中).</summary>
        public const string BlockLogEn = "blocked";
        public const string BlockLogZh = "格挡";

        /// <summary>Alpha over a pop's life (0..1): solid for the first half, then a linear fade.</summary>
        public static float FadeAlpha(float progress)
        {
            if (progress <= 0.5f) return 1f;
            if (progress >= 1f) return 0f;
            return 1f - (progress - 0.5f) * 2f;
        }

        private static readonly float[] StaggerX = { 0f, -22f, 22f, -11f, 11f, 0f };

        public static Kind Classify(bool miss, bool heal, float criticalMultiplier)
        {
            if (miss) return Kind.Miss;
            if (heal) return Kind.Heal;
            return criticalMultiplier > 1f ? Kind.Critical : Kind.Normal;
        }

        /// <summary>
        /// One rolled hit for both the pop and the battle log: a miss stays a miss; a hit that guard/block
        /// reduced to zero is a block (never "-0" / ": 0"); otherwise heal / crit / normal.
        /// </summary>
        public static Kind ClassifyHit(bool miss, bool blocked, bool heal, float criticalMultiplier)
        {
            if (miss) return Kind.Miss;
            if (blocked && !heal) return Kind.Block;
            return Classify(false, heal, criticalMultiplier);
        }

        /// <summary>
        /// Pop slot for a new number on a card: the lowest slot not showing a pop, else the one that started
        /// longest ago. <paramref name="busy"/> and <paramref name="startedAt"/> are per slot.
        /// </summary>
        public static int PickSlot(bool[] busy, float[] startedAt)
        {
            if (busy == null || busy.Length == 0)
                return 0;
            for (int i = 0; i < busy.Length; i++)
                if (!busy[i])
                    return i;
            int oldest = 0;
            if (startedAt != null)
                for (int i = 1; i < busy.Length && i < startedAt.Length; i++)
                    if (startedAt[i] < startedAt[oldest])
                        oldest = i;
            return oldest;
        }

        /// <summary>Start delay of a pop: <paramref name="sameMomentRank"/> (0 = first of that moment) × the theme stagger.</summary>
        public static float StartDelay(int sameMomentRank, float staggerSeconds) =>
            Math.Max(0, sameMomentRank) * Math.Max(0f, staggerSeconds);

        /// <summary>Ease-out of the rise (0..1).</summary>
        public static float Ease(float progress)
        {
            float p = Math.Max(0f, Math.Min(1f, progress));
            return 1f - (1f - p) * (1f - p);
        }

        /// <summary>Extra height of a pop pushed up <paramref name="level"/> rows by newer pops on the same card.</summary>
        public static float StackOffsetY(int level) => Math.Max(0, level) * RowStep;

        /// <summary>Height above the pop's start point: stack rows plus its own rise.</summary>
        public static float PopHeight(int level, float progress) => StackOffsetY(level) + RiseUnits * Ease(progress);

        /// <summary>
        /// Pop progress at <paramref name="elapsed"/> seconds after it was queued: false (hidden, progress 0)
        /// during the start delay, then 0..1 over <paramref name="seconds"/>.
        /// </summary>
        public static bool PopPhase(float elapsed, float delay, float seconds, out float progress)
        {
            if (elapsed < delay)
            {
                progress = 0f;
                return false;
            }
            progress = seconds <= 0f ? 1f : Math.Min(1f, (elapsed - delay) / seconds);
            return true;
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
            y = cardHeight * 0.5f + TopGap;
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
