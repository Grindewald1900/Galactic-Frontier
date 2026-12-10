using Assets.Resources.Scripts.Economy.Domain;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Reusable LitMotion helpers for card hover, play flight, hit shake, damage pop, panel enter.
    /// Presentation only — never changes battle rules.
    /// </summary>
    public static class GfUiMotion
    {
        static GfUiMotionTheme cached;

        public static GfUiMotionTheme Theme
        {
            get
            {
                if (cached != null)
                    return cached;
                cached = UnityEngine.Resources.Load<GfUiMotionTheme>(UiMotionRules.ThemeResourcePath);
                if (cached == null)
                {
                    cached = ScriptableObject.CreateInstance<GfUiMotionTheme>();
                    cached.ResetToDefaults();
                }
                return cached;
            }
        }

        /// <summary>Editor/tests may clear the cache after replacing the theme asset.</summary>
        public static void ClearThemeCache() => cached = null;

        public static MotionHandle HoverLift(Transform target, Vector3 restLocalPos, Vector3 restLocalScale, bool up)
        {
            if (target == null)
                return default;
            var t = Theme;
            var endPos = up
                ? restLocalPos + new Vector3(0f, t.HoverLiftPixels, 0f)
                : restLocalPos;
            var endScale = up ? restLocalScale * t.HoverScale : restLocalScale;
            LMotion.Create(target.localPosition, endPos, t.HoverLiftSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalPosition(target).AddTo(target.gameObject);
            return LMotion.Create(target.localScale, endScale, t.HoverLiftSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(target).AddTo(target.gameObject);
        }

        public static MotionHandle PlayFlight(Transform target, Vector3 fromLocal, Vector3 toLocal)
        {
            if (target == null)
                return default;
            var t = Theme;
            target.localPosition = fromLocal;
            var mid = Vector3.Lerp(fromLocal, toLocal, 0.5f) + new Vector3(0f, t.PlayFlightArcPixels, 0f);
            LMotion.Create(fromLocal, mid, t.PlayFlightSeconds * 0.45f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (target == null) return;
                    LMotion.Create(mid, toLocal, t.PlayFlightSeconds * 0.55f)
                        .WithEase(Ease.InQuad)
                        .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                        .BindToLocalPosition(target).AddTo(target.gameObject);
                })
                .BindToLocalPosition(target).AddTo(target.gameObject);
            return default;
        }

        public static MotionHandle HitShake(Transform target, Vector3 restLocalPos)
        {
            if (target == null)
                return default;
            var t = Theme;
            var strength = new Vector3(t.HitShakeStrength, t.HitShakeStrength * 0.35f, 0f);
            return LMotion.Shake.Create(restLocalPos, strength, t.HitShakeSeconds)
                .WithFrequency(18)
                .WithDampingRatio(1f)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (target != null)
                        target.localPosition = restLocalPos;
                })
                .BindToLocalPosition(target).AddTo(target.gameObject);
        }

        public static MotionHandle HitPulse(Transform target, Vector3 restLocalScale)
        {
            if (target == null)
                return default;
            var t = Theme;
            var peak = restLocalScale * t.HitPulseScale;
            return LMotion.Create(restLocalScale, peak, t.HitPulseSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (target == null) return;
                    LMotion.Create(peak, restLocalScale, 0.1f)
                        .WithEase(Ease.OutQuad)
                        .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                        .BindToLocalScale(target).AddTo(target.gameObject);
                })
                .BindToLocalScale(target).AddTo(target.gameObject);
        }

        public static void DamagePop(Transform target, TextMeshProUGUI label, Vector3 restWorldPos, Vector3 restLocalScale)
        {
            if (target == null || label == null)
                return;
            var t = Theme;
            target.position = restWorldPos;
            target.localScale = restLocalScale * t.DamagePopStartScale;
            var endPos = restWorldPos + Vector3.up * (t.DamagePopRisePixels * 0.01f);
            var startColor = label.color;
            startColor.a = 1f;
            label.color = startColor;

            LMotion.Create(restWorldPos, endPos, t.DamagePopSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToPosition(target).AddTo(target.gameObject);

            LMotion.Create(target.localScale, restLocalScale, t.DamagePopSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(target).AddTo(target.gameObject);

            LMotion.Create(1f, 0f, t.DamagePopSeconds * 0.5f)
                .WithDelay(t.DamagePopSeconds * 0.5f)
                .WithEase(Ease.Linear)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (target != null)
                        target.gameObject.SetActive(false);
                })
                .Bind(alpha =>
                {
                    if (label == null) return;
                    var c = label.color;
                    c.a = alpha;
                    label.color = c;
                }).AddTo(target.gameObject);
        }

        public static MotionHandle PanelEnter(RectTransform panel, CanvasGroup group = null)
        {
            if (panel == null)
                return default;
            var t = Theme;
            var end = panel.anchoredPosition;
            if (GfUiMotionPolicy.ReducedMotion)
            {
                if (group != null)
                    group.alpha = 1f;
                return default;
            }
            var start = end + new Vector2(0f, -t.PanelEnterOffsetY);
            panel.anchoredPosition = start;
            if (group != null)
                group.alpha = 0f;

            LMotion.Create(start, end, t.PanelEnterSeconds)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAnchoredPosition(panel).AddTo(panel.gameObject);

            if (group != null)
            {
                return LMotion.Create(0f, 1f, t.PanelEnterSeconds)
                    .WithEase(Ease.OutQuad)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .BindToAlpha(group).AddTo(group.gameObject);
            }

            return default;
        }
    }
}
