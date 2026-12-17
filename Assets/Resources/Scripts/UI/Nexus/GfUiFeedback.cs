using Assets.Resources.Scripts.Economy.Domain;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Plays feel-pass feedback vocabulary entries (color / scale / shake / VFX tint).
    /// Presentation only — never changes battle or economy rules.
    /// </summary>
    public static class GfUiFeedback
    {
        static GfUiFeedbackTheme cached;

        public static GfUiFeedbackTheme Theme
        {
            get
            {
                if (cached != null)
                    return cached;
                cached = UnityEngine.Resources.Load<GfUiFeedbackTheme>(UiFeedbackRules.ThemeResourcePath);
                if (cached == null)
                {
                    cached = ScriptableObject.CreateInstance<GfUiFeedbackTheme>();
                    cached.ResetToDefaults();
                }
                return cached;
            }
        }

        public static void ClearThemeCache() => cached = null;

        public static GfUiFeedbackTheme.Entry Entry(UiFeedbackRules.Kind kind) => Theme.Get(kind);

        public static MotionHandle PulseScale(Transform target, UiFeedbackRules.Kind kind, Vector3 restScale)
        {
            if (target == null)
                return default;
            var e = Entry(kind);
            var peak = restScale * e.PeakScale;
            return LMotion.Create(restScale, peak, e.DurationSeconds * 0.35f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (target == null) return;
                    LMotion.Create(peak, restScale, e.DurationSeconds * 0.45f)
                        .WithEase(Ease.OutQuad)
                        .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                        .BindToLocalScale(target).AddTo(target.gameObject);
                })
                .BindToLocalScale(target).AddTo(target.gameObject);
        }

        public static MotionHandle Shake(Transform target, UiFeedbackRules.Kind kind, Vector3 restLocalPos)
        {
            if (target == null)
                return default;
            var e = Entry(kind);
            if (e.ShakeStrength <= 0.01f)
                return default;
            var strength = new Vector3(e.ShakeStrength, e.ShakeStrength * 0.35f, 0f);
            return LMotion.Shake.Create(restLocalPos, strength, e.DurationSeconds * 0.5f)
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

        /// <summary>
        /// Shake whose centre is re-read every frame (e.g. a card's rest pose that the board layout may move
        /// mid-shake); ends exactly on the current rest pose.
        /// </summary>
        public static MotionHandle ShakeAroundRest(Transform target, UiFeedbackRules.Kind kind, System.Func<Vector3> rest)
        {
            if (target == null || rest == null)
                return default;
            var e = Entry(kind);
            if (e.ShakeStrength <= 0.01f)
                return default;
            var strength = new Vector3(e.ShakeStrength, e.ShakeStrength * 0.35f, 0f);
            return LMotion.Shake.Create(Vector3.zero, strength, e.DurationSeconds * 0.5f)
                .WithFrequency(18)
                .WithDampingRatio(1f)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (target != null)
                        target.localPosition = rest();
                })
                .Bind(offset =>
                {
                    if (target == null) return;
                    var r = rest();
                    CardRestPoseRules.ShakeFrame(r.x, r.y, offset.x, offset.y, out float x, out float y);
                    target.localPosition = new Vector3(x, y, r.z);
                })
                .AddTo(target.gameObject);
        }

        public static void FlashGraphic(Graphic graphic, UiFeedbackRules.Kind kind)
        {
            if (graphic == null)
                return;
            var e = Entry(kind);
            var start = graphic.color;
            var flash = e.Color;
            flash.a = Mathf.Clamp01(start.a);
            graphic.color = flash;
            LMotion.Create(0f, 1f, e.DurationSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(t =>
                {
                    if (graphic == null) return;
                    graphic.color = Color.Lerp(flash, start, t);
                }).AddTo(graphic.gameObject);
        }

        public static MotionHandle ListItemEnter(RectTransform item, int index, CanvasGroup group = null)
        {
            if (item == null)
                return default;
            var t = Theme;
            if (GfUiMotionPolicy.ReducedMotion)
            {
                if (group != null)
                    group.alpha = 1f;
                return default;
            }
            float delay = index * t.ListStaggerSeconds;
            var end = item.anchoredPosition;
            var start = end + new Vector2(0f, -t.ListItemOffsetY);
            item.anchoredPosition = start;
            if (group != null)
                group.alpha = 0f;

            LMotion.Create(start, end, t.ListItemEnterSeconds)
                .WithDelay(delay)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAnchoredPosition(item).AddTo(item.gameObject);

            if (group != null)
            {
                return LMotion.Create(0f, 1f, t.ListItemEnterSeconds)
                    .WithDelay(delay)
                    .WithEase(Ease.OutQuad)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .BindToAlpha(group).AddTo(group.gameObject);
            }

            return default;
        }

        public static MotionHandle ResourceFly(RectTransform icon, Vector2 from, Vector2 to)
        {
            if (icon == null)
                return default;
            icon.anchoredPosition = from;
            var mid = Vector2.Lerp(from, to, 0.5f) + new Vector2(0f, 48f);
            float dur = Theme.ResourceFlySeconds;
            LMotion.Create(from, mid, dur * 0.45f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (icon == null) return;
                    LMotion.Create(mid, to, dur * 0.55f)
                        .WithEase(Ease.InQuad)
                        .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                        .WithOnComplete(() =>
                        {
                            if (icon != null)
                                Object.Destroy(icon.gameObject);
                        })
                        .BindToAnchoredPosition(icon).AddTo(icon.gameObject);
                })
                .BindToAnchoredPosition(icon).AddTo(icon.gameObject);
            return default;
        }

        public static MotionHandle JumpFade(CanvasGroup group, bool fadeOut)
        {
            if (group == null)
                return default;
            float from = fadeOut ? 1f : 0f;
            float to = fadeOut ? 0f : 1f;
            group.alpha = from;
            return LMotion.Create(from, to, Theme.JumpFadeSeconds)
                .WithEase(Ease.InOutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAlpha(group).AddTo(group.gameObject);
        }

        public static MotionHandle BranchPulse(Transform target, Vector3 restScale)
        {
            if (target == null)
                return default;
            var peak = restScale * 1.08f;
            return LMotion.Create(restScale, peak, Theme.BranchPulseSeconds * 0.5f)
                .WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(target).AddTo(target.gameObject);
        }

        public static MotionHandle NodeUnlock(Transform target, Vector3 restScale)
        {
            if (target == null)
                return default;
            target.localScale = restScale * 0.2f;
            return LMotion.Create(target.localScale, restScale, Theme.NodeUnlockSeconds)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(target).AddTo(target.gameObject);
        }
    }
}
