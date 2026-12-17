using Assets.Resources.Scripts.Economy.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Keeps a TMP label at <c>designSize × UiFontScale.Current</c>. Bounded labels (Ellipsis/Truncate, no
    /// ContentSizeFitter) auto-fit between the design size and the scaled size, so a larger setting never
    /// pushes text out of fixed chrome: worst case it falls back to the 1.0 size, then the usual ellipsis.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GfScaledText : MonoBehaviour
    {
        [SerializeField] float designSize;
        TMP_Text text;
        float appliedScale = -1f;

        public float DesignSize => designSize;

        public static GfScaledText Attach(TMP_Text target, float size)
        {
            if (target == null)
                return null;
            if (!target.TryGetComponent(out GfScaledText scaled))
                scaled = target.gameObject.AddComponent<GfScaledText>();
            scaled.text = target;
            scaled.designSize = size;
            scaled.Apply();
            return scaled;
        }

        void OnEnable()
        {
            UiFontScale.Changed += Apply;
            if (designSize > 0f && !Mathf.Approximately(appliedScale, UiFontScale.Current))
                Apply();
        }

        void OnDisable() => UiFontScale.Changed -= Apply;

        // Callers may switch a factory label to wrap/overflow after creation (e.g. the battle log body);
        // re-check once so those keep a plain scaled size instead of auto-fit.
        void Start() => Apply();

        public void Apply()
        {
            if (text == null)
                text = GetComponent<TMP_Text>();
            if (text == null || designSize <= 0f)
                return;
            float scale = UiFontScale.Current;
            float size = UiFontScaleRules.Scaled(designSize, scale);
            bool fit = UiFontScaleRules.UsesAutoFit(scale) && IsBounded(text);
            text.enableAutoSizing = fit;
            if (fit)
            {
                text.fontSizeMin = UiFontScaleRules.MinFitSize(designSize);
                text.fontSizeMax = size;
            }
            text.fontSize = size;
            appliedScale = scale;
        }

        static bool IsBounded(TMP_Text t)
        {
            if (t.overflowMode != TextOverflowModes.Ellipsis && t.overflowMode != TextOverflowModes.Truncate)
                return false;
            return !t.TryGetComponent(out ContentSizeFitter _);
        }
    }
}
