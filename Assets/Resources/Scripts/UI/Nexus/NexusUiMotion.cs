using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>LitMotion press scale and appear pop for Nexus buttons / popups (feel-pass).</summary>
    internal sealed class NexusUiMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public bool Press = true;
        public bool Appear;
        public bool Hover = true;

        Vector3 baseScale = Vector3.one;
        MotionHandle pressHandle;
        MotionHandle appearHandle;
        MotionHandle hoverHandle;

        void OnEnable()
        {
            baseScale = transform.localScale;
            if (baseScale.sqrMagnitude < 0.001f)
                baseScale = Vector3.one;

            if (!Appear)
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
            float sec = GfUiFeedback.Theme.ButtonPressSeconds;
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
            pressHandle = LMotion.Create(transform.localScale, baseScale, GfUiFeedback.Theme.ButtonHoverSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform).AddTo(gameObject);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Hover || !Press)
                return;
            CancelHover();
            float scale = GfUiFeedback.Theme.ButtonHoverScale;
            hoverHandle = LMotion.Create(transform.localScale, baseScale * scale, GfUiFeedback.Theme.ButtonHoverSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform).AddTo(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!Hover)
                return;
            CancelHover();
            hoverHandle = LMotion.Create(transform.localScale, baseScale, GfUiFeedback.Theme.ButtonHoverSeconds)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform).AddTo(gameObject);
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
