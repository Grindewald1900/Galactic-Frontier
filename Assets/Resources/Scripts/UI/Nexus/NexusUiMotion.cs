using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>LitMotion press scale and appear pop for Nexus buttons / popups (feel-pass).</summary>
    internal sealed class NexusUiMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public bool Press = true;
        public bool Appear;
        public bool Hover = true;
        /// <summary>Hover glow outline (cyan for secondary, gold for buttons whose label is gold).</summary>
        public bool Glow = true;

        Outline glow;
        Color glowColor = NexusTheme.Cyan;

        Vector3 baseScale = Vector3.one;
        MotionHandle pressHandle;
        MotionHandle appearHandle;
        MotionHandle hoverHandle;

        void OnEnable()
        {
            baseScale = transform.localScale;
            if (baseScale.sqrMagnitude < 0.001f)
                baseScale = Vector3.one;

            EnsureGlow();

            if (!Appear || GfUiMotionPolicy.ReducedMotion)
                return;

            transform.localScale = baseScale * 0.86f;
            CancelAppear();
            appearHandle = LMotion.Create(transform.localScale, baseScale, GfUiFeedback.Theme.ListItemEnterSeconds)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform).AddTo(gameObject);
        }

        void OnDisable()
        {
            CancelPress();
            CancelAppear();
            CancelHover();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Press)
                return;
            CancelPress();
            float scale = GfUiFeedback.Theme.ButtonPressScale;
            float sec = GfUiMotionPolicy.Seconds(GfUiFeedback.Theme.ButtonPressSeconds);
            if (sec <= 0f)
            {
                transform.localScale = baseScale * scale;
                return;
            }
            pressHandle = LMotion.Create(transform.localScale, baseScale * scale, sec)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform).AddTo(gameObject);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!Press)
                return;
            CancelPress();
            float releaseSec = GfUiMotionPolicy.Seconds(GfUiFeedback.Theme.ButtonHoverSeconds);
            if (releaseSec <= 0f)
            {
                transform.localScale = baseScale;
                return;
            }
            pressHandle = LMotion.Create(transform.localScale, baseScale, releaseSec)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform).AddTo(gameObject);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Hover)
                return;
            CancelHover();
            SetGlow(true);
            if (!Press)
                return;
            float scale = GfUiFeedback.Theme.ButtonHoverScale;
            float hoverSec = GfUiMotionPolicy.Seconds(GfUiFeedback.Theme.ButtonHoverSeconds);
            if (hoverSec <= 0f)
            {
                transform.localScale = baseScale * scale;
                return;
            }
            hoverHandle = LMotion.Create(transform.localScale, baseScale * scale, hoverSec)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform).AddTo(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!Hover)
                return;
            SetGlow(false);
            CancelHover();
            float exitSec = GfUiMotionPolicy.Seconds(GfUiFeedback.Theme.ButtonHoverSeconds);
            if (exitSec <= 0f)
            {
                transform.localScale = baseScale;
                return;
            }
            hoverHandle = LMotion.Create(transform.localScale, baseScale, exitSec)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform).AddTo(gameObject);
        }

        void EnsureGlow()
        {
            if (!Glow || glow != null)
                return;
            var selectable = GetComponent<Selectable>();
            var label = GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                var c = label.color;
                if (c.r > 0.75f && c.g > 0.5f && c.b < 0.4f)
                    glowColor = NexusTheme.Gold;
                else if (c.r > 0.8f && c.g < 0.6f && c.b < 0.6f)
                    glowColor = NexusTheme.Red;
            }
            // Keep any authored border; the hover glow is a separate Outline added on top.
            glow = gameObject.AddComponent<Outline>();
            glow.effectColor = NexusTheme.WithAlpha(glowColor, 0f);
            glow.effectDistance = new Vector2(1.5f, -1.5f);
            glow.useGraphicAlpha = false;
            if (selectable != null && !selectable.interactable)
                glow.enabled = false;
        }

        void SetGlow(bool on)
        {
            if (glow == null)
                EnsureGlow();
            if (glow == null)
                return;
            glow.enabled = true;
            float target = on ? Assets.Resources.Scripts.Economy.Domain.GfUiMotionPolicyRules.HoverGlowAlpha : 0f;
            float sec = GfUiMotionPolicy.Seconds(GfUiFeedback.Theme.ButtonHoverSeconds);
            if (sec <= 0f)
            {
                glow.effectColor = NexusTheme.WithAlpha(glowColor, target);
                return;
            }
            LMotion.Create(glow.effectColor.a, target, sec)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(a =>
                {
                    if (glow != null)
                        glow.effectColor = NexusTheme.WithAlpha(glowColor, a);
                }).AddTo(gameObject);
        }

        void CancelPress()
        {
            if (pressHandle.IsActive())
                pressHandle.Cancel();
        }

        void CancelAppear()
        {
            if (appearHandle.IsActive())
                appearHandle.Cancel();
        }

        void CancelHover()
        {
            if (hoverHandle.IsActive())
                hoverHandle.Cancel();
        }
    }
}
