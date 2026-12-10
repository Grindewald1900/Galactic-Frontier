using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Layout math for the approved UI redesign (Page a3e0a58f):
    /// shared horizontal deck-slot strip (Bridge deck strip + Formation bottom slots),
    /// Bridge fleet cards, and star-map pan bounds / inertia. Engine-free for EditMode tests.
    /// </summary>
    public static class DeckSlotLayoutRules
    {
        public const int SlotCount = 5;
        public const int FrontCount = 2;
        public const float SlotGap = 8f;
        public const float FrontBackGap = 24f;
        public const float SlotHeight = 88f;
        public const float Avatar = 64f;
        public const float TierBadge = 24f;

        /// <summary>Slot width that fills <paramref name="innerWidth"/> with 4 gaps and one front/back gap.</summary>
        public static float SlotWidth(float innerWidth)
        {
            float gaps = SlotGap * (SlotCount - 1) + (FrontBackGap - SlotGap);
            return Math.Max(96f, (float)Math.Floor((innerWidth - gaps) / SlotCount));
        }

        /// <summary>Left edge of slot <paramref name="index"/> (0..4) inside a row of width <paramref name="innerWidth"/>.</summary>
        public static float SlotX(float innerWidth, int index)
        {
            index = Math.Max(0, Math.Min(SlotCount - 1, index));
            float w = SlotWidth(innerWidth);
            float total = w * SlotCount + SlotGap * (SlotCount - 1) + (FrontBackGap - SlotGap);
            float x = (innerWidth - total) * 0.5f + index * (w + SlotGap);
            if (index >= FrontCount)
                x += FrontBackGap - SlotGap;
            return x;
        }

        /// <summary>Centre of the front/back divider, relative to the inner row.</summary>
        public static float DividerX(float innerWidth)
        {
            float afterFront = SlotX(innerWidth, FrontCount - 1) + SlotWidth(innerWidth);
            float beforeBack = SlotX(innerWidth, FrontCount);
            return (afterFront + beforeBack) * 0.5f;
        }
    }

    /// <summary>Bridge fleet carousel card metrics (112 px tall cards, no status/bar overlap).</summary>
    public static class FleetCardLayoutRules
    {
        public const float CardHeight = 112f;
        public const float FlagshipWidth = 460f;
        public const float BerthWidth = 300f;
        public const float NameY = 14f;
        public const float NameH = 24f;
        public const float DeckY = 42f;
        public const float DeckH = 18f;
        public const float StatusY = 66f;
        public const float StatusH = 20f;
        public const float BarY = 94f;
        public const float BarH = 6f;
        public const float CarouselHeight = 176f;

        /// <summary>True when the status pill (StatusY..+StatusH) ends before the progress bar starts.</summary>
        public static bool StatusClearsBar() => StatusY + StatusH + 4f <= BarY && BarY + BarH <= CardHeight;
    }

    /// <summary>Star-map pan bounds with elastic overscroll, and flick inertia decay.</summary>
    public static class StarMapViewRules
    {
        public const float OverscrollFraction = 0.15f;
        public const float InertiaDecayPerSecond = 4.5f;
        public const float MinInertiaSpeed = 8f;
        public const float SnapBackRate = 12f;

        /// <summary>
        /// Clamp a pan offset so the content stays within the viewport plus a 15 % elastic overscroll.
        /// Content smaller than the viewport is centred (pan range collapses to the centred offset).
        /// </summary>
        public static float ClampPan(float pan, float viewport, float content, bool allowOverscroll = true)
        {
            float slack = Math.Max(0f, viewport - content);
            float min = -Math.Max(0f, content - viewport);
            float max = 0f;
            if (slack > 0f)
            {
                min = slack * 0.5f;
                max = slack * 0.5f;
            }
            float over = allowOverscroll ? viewport * OverscrollFraction : 0f;
            return Math.Max(min - over, Math.Min(max + over, pan));
        }

        /// <summary>Pan the content settles to once released outside the hard bounds.</summary>
        public static float RestingPan(float pan, float viewport, float content) =>
            ClampPan(pan, viewport, content, allowOverscroll: false);

        public static float DecayVelocity(float velocity, float dt) =>
            velocity * (float)Math.Exp(-InertiaDecayPerSecond * Math.Max(0f, dt));

        public static float SnapBack(float current, float target, float dt)
        {
            float k = 1f - (float)Math.Exp(-SnapBackRate * Math.Max(0f, dt));
            float next = current + (target - current) * k;
            return Math.Abs(target - next) < 0.25f ? target : next;
        }
    }
}
