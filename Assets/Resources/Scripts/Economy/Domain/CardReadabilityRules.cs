using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Battle card readability and roster avatar crop numbers (design-review polish pass).
    /// Card-local units match CardBase.prefab (140x200, pivot centre, bars anchored top-centre).
    /// Kept engine-free so EditMode can lock the layout without loading scenes.
    /// </summary>
    public static class CardReadabilityRules
    {
        public const float CardWidth = 140f;
        public const float CardHeight = 200f;

        // Hit VFX: smaller, softer, parked on the card edge that faces the attacker.
        public const float HitBurstScale = 0.5f;
        public const float HitBurstAlpha = 0.55f;
        public const float WorldHitEffectScale = 0.25f;
        public const float WorldHitEffectAlpha = 0.5f;
        public const float HitEdgeInset = 0.06f;
        public const float HitEdgeHeight = 0.62f;
        // Status VFX: centred at the feet, ~22% of the card height from the bottom (just above the HP bar).
        public const float FeetHeight = 0.22f;

        // Bars render on a nested canvas this many orders above the card canvas (above hit VFX).
        public const int BarSortingOffset = 2;
        // The battle result / settlement panel sorts this many orders above the card canvas, so the nested
        // HP/energy bar canvases (+BarSortingOffset) never draw over it. Stays below Battle Chrome (120).
        public const int ResultPanelSortingOffset = 10;

        // Bars (centre y measured from the card top, like the prefab's anchoredPosition).
        public const float BarWidth = 112f;
        public const float HealthBarHeight = 16f;
        public const float HealthBarCenterY = -169f;
        public const float EnergyBarHeight = 10f;
        public const float EnergyBarCenterY = -186f;
        public const float HpLabelFontSize = 11f;

        // Name strip: light text with outline, auto-sized; nudged right to clear the tier logo.
        public const float NameOffsetX = 8f;
        public const float NameWidth = 84f;
        public const float NameHeight = 20f;
        public const float NameFontMin = 11f;
        public const float NameFontMax = 18f;
        public const float NameOutlineWidth = 0.22f;

        // Roster avatar: square head-and-shoulders window from the top centre of a full-body portrait.
        public const float BustHeightFraction = 0.38f;
        public const float BustTopMarginFraction = 0.0f;

        /// <summary>"current/max" HP text; current rounds up so a living card never reads 0.</summary>
        public static string HpLabel(float current, float max)
        {
            int m = Math.Max(1, (int)Math.Ceiling(max));
            int c = (int)Math.Ceiling(Math.Max(0f, current));
            if (c > m) c = m;
            return c + "/" + m;
        }

        /// <summary>Hit VFX anchor relative to the card centre: the edge facing the attacker, upper half.</summary>
        public static void HitAnchor(bool isPlayerCard, float width, float height, out float x, out float y)
        {
            float side = isPlayerCard ? 1f : -1f;
            x = side * width * (0.5f - HitEdgeInset);
            y = height * (HitEdgeHeight - 0.5f);
        }

        /// <summary>Status VFX anchor relative to the card centre: centred, at the feet above the HP bar.</summary>
        public static void FeetAnchor(float width, float height, out float x, out float y)
        {
            x = 0f;
            y = height * (FeetHeight - 0.5f);
        }

        /// <summary>
        /// Normalised uvRect (origin bottom-left) for a square head-and-shoulders crop of a sprite
        /// occupying pixel rect (rx, ry, rw, rh) in a texW x texH texture.
        /// </summary>
        public static void PortraitBustUv(
            float texW, float texH, float rx, float ry, float rw, float rh,
            out float u, out float v, out float uw, out float vh)
        {
            if (texW <= 0f || texH <= 0f || rw <= 0f || rh <= 0f)
            {
                u = 0f; v = 0f; uw = 1f; vh = 1f;
                return;
            }

            float side = Math.Min(rw, rh * BustHeightFraction);
            float left = rx + (rw - side) * 0.5f;
            float top = ry + rh - rh * BustTopMarginFraction;
            float bottom = Math.Max(ry, top - side);
            u = left / texW;
            v = bottom / texH;
            uw = side / texW;
            vh = (top - bottom) / texH;
        }
    }
}
