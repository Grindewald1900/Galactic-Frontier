using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Colour pairs for highlighted (claimable, gold) quest cards, kept here so the WCAG contrast of each
    /// text/plate pair is unit-tested. <c>NexusTheme</c> builds its Color tokens from these hex values.
    /// </summary>
    public static class QuestCardContrastRules
    {
        public const double MinTextContrast = 4.5;

        /// <summary>Opaque dark-amber plate behind a highlighted card (replaces the translucent gold wash).</summary>
        public const string HighlightPlateHex = "#2A2213";
        /// <summary>Body/progress text on <see cref="HighlightPlateHex"/>.</summary>
        public const string HighlightTextHex = "#E2E8F0";
        /// <summary>Solid secondary button plate (e.g. Untrack) on a highlighted card.</summary>
        public const string SecondaryPlateHex = "#1E2638";
        public const string SecondaryLabelHex = "#E2E8F0";
        /// <summary>Progress text on regular (non-highlighted) cards; NexusTheme.DimText.</summary>
        public const string BodyTextHex = "#94A3B8";

        /// <summary>WCAG 2.x contrast ratio between two opaque <c>#RRGGBB</c> colours (1..21).</summary>
        public static double ContrastRatio(string hexA, string hexB)
        {
            double la = RelativeLuminance(hexA);
            double lb = RelativeLuminance(hexB);
            double hi = Math.Max(la, lb);
            double lo = Math.Min(la, lb);
            return (hi + 0.05) / (lo + 0.05);
        }

        /// <summary>Source-over blend of <paramref name="topHex"/> at <paramref name="alpha"/> onto an opaque base.</summary>
        public static string Blend(string baseHex, string topHex, double alpha)
        {
            ParseRgb(baseHex, out int br, out int bg, out int bb);
            ParseRgb(topHex, out int tr, out int tg, out int tb);
            double a = Math.Max(0, Math.Min(1, alpha));
            int r = (int)Math.Round(br + (tr - br) * a);
            int g = (int)Math.Round(bg + (tg - bg) * a);
            int b = (int)Math.Round(bb + (tb - bb) * a);
            return "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
        }

        public static double RelativeLuminance(string hex)
        {
            ParseRgb(hex, out int r, out int g, out int b);
            return 0.2126 * Channel(r) + 0.7152 * Channel(g) + 0.0722 * Channel(b);
        }

        public static void ParseRgb(string hex, out int r, out int g, out int b)
        {
            string s = (hex ?? "").Trim().TrimStart('#');
            if (s.Length < 6)
                throw new FormatException("Expected #RRGGBB: " + hex);
            r = Convert.ToInt32(s.Substring(0, 2), 16);
            g = Convert.ToInt32(s.Substring(2, 2), 16);
            b = Convert.ToInt32(s.Substring(4, 2), 16);
        }

        private static double Channel(int value)
        {
            double c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }
}
