using System;
using Assets.Resources.Scripts.Economy.Domain;
using LitMotion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// 「战斗开始」 banner (P0 #1): Smiley Sans title + Orbitron subtitle from static TMP atlases, outline + underlay glow,
    /// horizontal-stretch dash-in with letter-spacing collapse and a 0.1s white flash on landing.
    /// The pose is a pure function of time (BattleBannerRules.Pose), driven by LitMotion on GfUiMotionTheme timings;
    /// <see cref="Preview"/> freezes any moment for captures.
    /// </summary>
    public sealed class BattleStartBanner : MonoBehaviour
    {
        const int SortingOrder = 125; // above Battle Chrome (120), below dialogs.

        static readonly Color TitleTop = new Color(1f, 0.96f, 0.84f, 1f);
        static readonly Color TitleBottom = new Color(0.98f, 0.74f, 0.28f, 1f);
        static readonly Color SubtitleColor = new Color(0.55f, 0.85f, 1f, 1f);

        RectTransform band;
        Image bandImage, flashImage, lineTop, lineBottom;
        TextMeshProUGUI title, subtitle;
        MotionHandle motion;
        Action onDone;
        static Sprite bandSprite;

        static GfUiMotionTheme Theme => GfUiMotion.Theme;
        static float Dash => Theme != null ? Theme.BattleBannerDashSeconds : UiMotionRules.BattleBannerDashSeconds;
        static float Flash => Theme != null ? Theme.BattleBannerFlashSeconds : UiMotionRules.BattleBannerFlashSeconds;
        static float Hold => Theme != null ? Theme.BattleBannerHoldSeconds : UiMotionRules.BattleBannerHoldSeconds;
        static float Exit => Theme != null ? Theme.BattleBannerExitSeconds : UiMotionRules.BattleBannerExitSeconds;

        public static float TotalSeconds => BattleBannerRules.TotalSeconds(Dash, Flash, Hold, Exit);
        /// <summary>Moment the title has landed and the flash has faded: the "settled" frame.</summary>
        public static float SettledSeconds => Dash + Flash + Hold * 0.5f;
        public bool IsPlaying => motion.IsActive();

        public static BattleStartBanner Create()
        {
            var canvas = NexusUiFactory.CreateCanvas("Battle Start Banner", SortingOrder, false);
            var banner = canvas.gameObject.AddComponent<BattleStartBanner>();
            banner.Build((RectTransform)canvas.transform);
            canvas.gameObject.SetActive(false);
            return banner;
        }

        public void Play(Action done)
        {
            Stop();
            onDone = done;
            gameObject.SetActive(true);
            Refresh();
            Apply(0f);
            float total = TotalSeconds;
            motion = LMotion.Create(0f, total, total)
                .WithOnComplete(Finish)
                .Bind(Apply)
                .AddTo(gameObject);
        }

        /// <summary>Freeze the banner at <paramref name="t"/> seconds (captures / review).</summary>
        public void Preview(float t)
        {
            Stop();
            gameObject.SetActive(true);
            Refresh();
            Apply(t);
        }

        public void Stop()
        {
            if (motion.IsActive())
                motion.Cancel();
            var done = onDone;
            onDone = null;
            gameObject.SetActive(false);
            done?.Invoke();
        }

        void Finish()
        {
            gameObject.SetActive(false);
            var done = onDone;
            onDone = null;
            done?.Invoke();
        }

        void Refresh()
        {
            title.text = UiText.BattleStartTitle;
            subtitle.text = UiText.BattleStartSubtitle;
        }

        void Apply(float t)
        {
            var pose = BattleBannerRules.Pose(t, Dash, Flash, Hold, Exit);
            if (!pose.Visible)
            {
                SetAlpha(0f, 0f, 0f, 0f);
                return;
            }
            band.localScale = new Vector3(pose.BandScaleX, 1f, 1f);
            var trt = title.rectTransform;
            trt.anchoredPosition = new Vector2(pose.TitleOffsetX, 18f);
            float squash = 1f - (pose.TitleScaleX - 1f) * 0.18f;
            trt.localScale = new Vector3(pose.TitleScaleX, squash, 1f);
            title.characterSpacing = pose.TitleSpacing;
            subtitle.characterSpacing = pose.SubtitleSpacing;
            var top = Color.Lerp(TitleTop, Color.white, pose.Flash);
            var bottom = Color.Lerp(TitleBottom, Color.white, pose.Flash);
            title.colorGradient = new VertexGradient(top, top, bottom, bottom);
            SetAlpha(pose.TitleAlpha, pose.SubtitleAlpha, pose.BandAlpha, pose.Flash);
        }

        void SetAlpha(float titleAlpha, float subtitleAlpha, float bandAlpha, float flash)
        {
            title.alpha = titleAlpha;
            subtitle.alpha = subtitleAlpha;
            bandImage.color = new Color(0.02f, 0.03f, 0.09f, bandAlpha);
            var gold = NexusTheme.Gold;
            float line = BattleBannerRules.BandAlphaMax > 0f ? bandAlpha / BattleBannerRules.BandAlphaMax : 0f;
            lineTop.color = new Color(gold.r, gold.g, gold.b, 0.85f * line);
            lineBottom.color = new Color(gold.r, gold.g, gold.b, 0.85f * line);
            flashImage.color = new Color(1f, 1f, 1f, 0.38f * flash);
        }

        void Build(RectTransform root)
        {
            band = NewRect("Band", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, BattleBannerRules.BandHeight));
            bandImage = band.gameObject.AddComponent<Image>();
            bandImage.sprite = BandSprite();
            bandImage.raycastTarget = false;
            lineTop = Line(band, "Line Top", 1f);
            lineBottom = Line(band, "Line Bottom", 0f);
            var flashRt = NewRect("Flash", band, Vector2.zero, Vector2.one, Vector2.zero);
            flashImage = flashRt.gameObject.AddComponent<Image>();
            flashImage.sprite = bandImage.sprite;
            flashImage.raycastTarget = false;

            title = NewText(root, "Title", BattleBannerRules.TitleFontPath, BattleBannerRules.TitleSize, new Vector2(1600f, 150f), true);
            title.enableVertexGradient = true;
            subtitle = NewText(root, "Subtitle", BattleBannerRules.SubtitleFontPath, BattleBannerRules.SubtitleSize, new Vector2(1000f, 44f), false);
            subtitle.color = SubtitleColor;
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, -64f);
        }

        static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        static Image Line(RectTransform parent, string name, float y)
        {
            var rt = NewRect(name, parent, new Vector2(0f, y), new Vector2(1f, y), new Vector2(0f, 2f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = BandSprite();
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI NewText(Transform parent, string name, string fontPath, float size, Vector2 box, bool glow)
        {
            var rt = NewRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), box);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var font = UnityEngine.Resources.Load<TMP_FontAsset>(fontPath);
            text.font = font != null ? font : NexusUiFactory.GetRuntimeFont();
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.extraPadding = true;
            if (font == null)
                text.fontStyle = FontStyles.Bold;
            text.fontSharedMaterial = DisplayMaterial(text.font, glow);
            return text;
        }

        /// <summary>Outline + underlay glow on a per-banner material copy (the baked atlas material stays untouched).</summary>
        static Material DisplayMaterial(TMP_FontAsset font, bool strong)
        {
            if (font == null || font.material == null)
                return null;
            var m = new Material(font.material) { name = font.name + " Banner" };
            if (m.HasProperty(ShaderUtilities.ID_OutlineWidth))
            {
                m.EnableKeyword(ShaderUtilities.Keyword_Outline);
                m.SetFloat(ShaderUtilities.ID_OutlineWidth, strong ? 0.2f : 0.12f);
                m.SetColor(ShaderUtilities.ID_OutlineColor, strong ? new Color(0.24f, 0.12f, 0.02f, 1f) : new Color(0.02f, 0.1f, 0.2f, 1f));
            }
            if (m.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                m.SetColor(ShaderUtilities.ID_UnderlayColor, strong ? new Color(0.95f, 0.62f, 0.12f, 0.7f) : new Color(0.22f, 0.74f, 0.97f, 0.55f));
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
                m.SetFloat(ShaderUtilities.ID_UnderlayDilate, strong ? 0.55f : 0.35f);
                m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, strong ? 0.75f : 0.6f);
            }
            ShaderUtilities.UpdateShaderRatios(m);
            return m;
        }

        /// <summary>Horizontal band that fades out toward both screen edges.</summary>
        static Sprite BandSprite()
        {
            if (bandSprite != null)
                return bandSprite;
            const int w = 256;
            var tex = new Texture2D(w, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Banner Band" };
            var px = new Color32[w * 4];
            for (int x = 0; x < w; x++)
            {
                float u = Mathf.Abs(x / (w - 1f) * 2f - 1f);
                float a = 1f - Mathf.SmoothStep(0.55f, 1f, u);
                for (int y = 0; y < 4; y++)
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            bandSprite = Sprite.Create(tex, new Rect(0, 0, w, 4), new Vector2(0.5f, 0.5f), 100f);
            return bandSprite;
        }
    }
}
