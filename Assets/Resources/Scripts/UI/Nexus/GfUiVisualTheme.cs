using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Consolidated visual tokens (color / type / radius / spacing / stroke / shadow)
    /// for 1600×900 and 1920×1080. Defaults mirror <see cref="NexusTheme"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "GfUiVisualTheme", menuName = "Galactic Frontier/UI/Visual Theme")]
    public sealed class GfUiVisualTheme : ScriptableObject
    {
        [Header("Colors")]
        public Color Background = NexusTheme.Background;
        public Color Surface = NexusTheme.Surface;
        public Color SurfaceRaised = NexusTheme.SurfaceRaised;
        public Color SurfaceHover = NexusTheme.SurfaceHover;
        public Color Border = NexusTheme.Border;
        public Color Gold = NexusTheme.Gold;
        public Color Cyan = NexusTheme.Cyan;
        public Color Green = NexusTheme.Green;
        public Color Purple = NexusTheme.Purple;
        public Color Red = NexusTheme.Red;
        public Color Text = NexusTheme.Text;
        public Color MutedText = NexusTheme.MutedText;
        public Color DimText = NexusTheme.DimText;

        [Header("Typography (TMP pt)")]
        public float FontHero = NexusTheme.FontHero;
        public float FontPageTitle = NexusTheme.FontPageTitle;
        public float FontSection = NexusTheme.FontSection;
        public float FontBody = NexusTheme.FontBody;
        public float FontBodySmall = NexusTheme.FontBodySmall;
        public float FontCaption = NexusTheme.FontCaption;
        public float FontButton = NexusTheme.FontButton;

        [Header("Spacing / chrome")]
        public float SpaceXs = NexusTheme.SpaceXs;
        public float SpaceSm = NexusTheme.SpaceSm;
        public float SpaceMd = NexusTheme.SpaceMd;
        public float SpaceLg = NexusTheme.SpaceLg;
        public float SpaceXl = NexusTheme.SpaceXl;
        public float SpacePagePad = NexusTheme.SpacePagePad;
        public float ButtonHeight = NexusTheme.ButtonHeight;
        public float CornerRadius = 8f;
        public float StrokeWidth = 1.5f;
        public float ShadowOffsetY = -4f;
        public float ShadowAlpha = 0.35f;

        [Header("Safe layout")]
        public float RefWidth1600 = 1600f;
        public float RefHeight900 = 900f;
        public float RefWidth1080p = 1920f;
        public float RefHeight1080p = 1080f;
        public float ContentSafePad = 28f;

        public bool LayoutFits(float width, float height)
        {
            if (width < 1280f || height < 720f)
                return false;
            // Page pad must leave room for nav + content at both reference sizes.
            float usableW = width - ContentSafePad * 2f - NexusTheme.NavCollapsedWidth;
            float usableH = height - NexusTheme.ChromeHeaderHeight - ContentSafePad * 2f;
            return usableW >= 960f && usableH >= 520f;
        }

        public bool IsValid()
        {
            if (CornerRadius < 0f || CornerRadius > 24f) return false;
            if (StrokeWidth < 0.5f || StrokeWidth > 4f) return false;
            if (FontBody < 10f || FontBody > 24f) return false;
            if (SpacePagePad < 12f || SpacePagePad > 48f) return false;
            return LayoutFits(RefWidth1600, RefHeight900)
                && LayoutFits(RefWidth1080p, RefHeight1080p);
        }

        public void ResetToDefaults()
        {
            Background = NexusTheme.Background;
            Surface = NexusTheme.Surface;
            SurfaceRaised = NexusTheme.SurfaceRaised;
            SurfaceHover = NexusTheme.SurfaceHover;
            Border = NexusTheme.Border;
            Gold = NexusTheme.Gold;
            Cyan = NexusTheme.Cyan;
            Green = NexusTheme.Green;
            Purple = NexusTheme.Purple;
            Red = NexusTheme.Red;
            Text = NexusTheme.Text;
            MutedText = NexusTheme.MutedText;
            DimText = NexusTheme.DimText;
            FontHero = NexusTheme.FontHero;
            FontPageTitle = NexusTheme.FontPageTitle;
            FontSection = NexusTheme.FontSection;
            FontBody = NexusTheme.FontBody;
            FontBodySmall = NexusTheme.FontBodySmall;
            FontCaption = NexusTheme.FontCaption;
            FontButton = NexusTheme.FontButton;
            SpaceXs = NexusTheme.SpaceXs;
            SpaceSm = NexusTheme.SpaceSm;
            SpaceMd = NexusTheme.SpaceMd;
            SpaceLg = NexusTheme.SpaceLg;
            SpaceXl = NexusTheme.SpaceXl;
            SpacePagePad = NexusTheme.SpacePagePad;
            ButtonHeight = NexusTheme.ButtonHeight;
            CornerRadius = 8f;
            StrokeWidth = 1.5f;
            ShadowOffsetY = -4f;
            ShadowAlpha = 0.35f;
            ContentSafePad = 28f;
        }
    }
}
