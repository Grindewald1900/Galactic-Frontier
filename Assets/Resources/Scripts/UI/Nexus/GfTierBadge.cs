using Assets.Resources.Scripts.Economy.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Card tier badge (top-left coin). TierA–E use the hand-made Images/Badges art; TierS / TierSS have
    /// no art, so they get a code-drawn coin in the same style (rim, face, bold letter) instead of the
    /// blank default sprite.
    /// </summary>
    public static class GfTierBadge
    {
        const string LetterName = "TierLetter";
        static Sprite coinSprite;

        /// <summary>Sets <paramref name="logo"/> for <paramref name="tierName"/>; returns false when it had to draw a fallback.</summary>
        public static bool Apply(Image logo, string tierName, string badgeFolder)
        {
            if (logo == null)
                return true;
            Sprite art = CardBadgeRules.HasBadgeArt(tierName)
                ? UnityEngine.Resources.Load<Sprite>(badgeFolder + tierName)
                : null;
            var letter = logo.transform.Find(LetterName);
            if (art != null)
            {
                logo.sprite = art;
                logo.color = Color.white;
                logo.preserveAspect = true;
                if (letter != null)
                    letter.gameObject.SetActive(false);
                return true;
            }

            string text = CardBadgeRules.Letter(tierName);
            if (string.IsNullOrEmpty(text))
            {
                logo.enabled = false;
                return false;
            }

            CardBadgeRules.FallbackColors(tierName, out float rr, out float rg, out float rb,
                out float fr, out float fg, out float fb);
            logo.sprite = CoinSprite();
            logo.color = Color.white;
            logo.preserveAspect = true;
            logo.enabled = true;

            Image face;
            var faceTf = logo.transform.Find(LetterName);
            TextMeshProUGUI label;
            if (faceTf == null)
            {
                var go = new GameObject(LetterName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(logo.transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(0.17f, 0.17f);
                rt.anchorMax = new Vector2(0.83f, 0.83f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                face = go.GetComponent<Image>();
                face.sprite = CoinSprite();
                face.preserveAspect = true;
                face.raycastTarget = false;

                var textGo = new GameObject("Letter", typeof(RectTransform), typeof(TextMeshProUGUI));
                textGo.transform.SetParent(go.transform, false);
                var trt = (RectTransform)textGo.transform;
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = trt.offsetMax = Vector2.zero;
                label = textGo.GetComponent<TextMeshProUGUI>();
                label.font = NexusUiFactory.GetRuntimeFont();
                label.alignment = TextAlignmentOptions.Center;
                label.fontStyle = FontStyles.Bold | FontStyles.Italic;
                label.enableAutoSizing = true;
                label.fontSizeMin = 4f;
                label.fontSizeMax = 200f;
                label.raycastTarget = false;
                label.outlineWidth = 0.2f;
                label.outlineColor = new Color32(80, 20, 0, 200);
                faceTf = go.transform;
            }
            else
            {
                faceTf.gameObject.SetActive(true);
                face = faceTf.GetComponent<Image>();
                label = faceTf.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            // Rim = outer coin, face = inner coin, letter = light rim colour (A–E art reads the same way).
            logo.color = new Color(rr, rg, rb, 1f);
            if (face != null)
                face.color = new Color(fr, fg, fb, 1f);
            if (label != null)
            {
                label.text = text;
                label.color = new Color(Mathf.Lerp(rr, 1f, 0.6f), Mathf.Lerp(rg, 1f, 0.6f), Mathf.Lerp(rb, 1f, 0.6f), 1f);
            }
            return false;
        }

        /// <summary>Anti-aliased white disc with a soft lower shade; tinted per layer.</summary>
        static Sprite CoinSprite()
        {
            if (coinSprite != null)
                return coinSprite;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "GfTierCoin"
            };
            float c = (n - 1) * 0.5f;
            float r = n * 0.5f - 1.5f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d + 0.5f);
                // Lit from the top: 1.0 at the top edge, 0.8 at the bottom.
                float shade = Mathf.Lerp(0.8f, 1f, y / (n - 1f));
                tex.SetPixel(x, y, new Color(shade, shade, shade, a));
            }
            tex.Apply(false, true);
            coinSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            coinSprite.name = "GfTierCoin";
            return coinSprite;
        }
    }
}
