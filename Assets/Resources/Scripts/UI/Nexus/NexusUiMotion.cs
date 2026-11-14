using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>LeanTween press scale and appear pop for Nexus buttons / popups.</summary>
    internal sealed class NexusUiMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Press = true;
        public bool Appear;

        Vector3 baseScale = Vector3.one;
        int pressTweenId = -1;
        int appearTweenId = -1;

        void OnEnable()
        {
            baseScale = transform.localScale;
            if (baseScale.sqrMagnitude < 0.001f)
                baseScale = Vector3.one;

            if (!Appear)
                return;

            transform.localScale = baseScale * 0.86f;
            CancelAppear();
            appearTweenId = LeanTween
                .scale(gameObject, baseScale, 0.18f)
                .setEaseOutBack()
                .setIgnoreTimeScale(true)
                .id;
        }

        void OnDisable()
        {
            CancelPress();
            CancelAppear();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Press)
                return;
            CancelPress();
            pressTweenId = LeanTween
                .scale(gameObject, baseScale * 0.94f, 0.06f)
                .setEaseOutQuad()
                .setIgnoreTimeScale(true)
                .id;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!Press)
                return;
            CancelPress();
            pressTweenId = LeanTween
                .scale(gameObject, baseScale, 0.1f)
                .setEaseOutQuad()
                .setIgnoreTimeScale(true)
                .id;
        }

        void CancelPress()
        {
            if (pressTweenId < 0)
                return;
            LeanTween.cancel(pressTweenId);
            pressTweenId = -1;
        }

        void CancelAppear()
        {
            if (appearTweenId < 0)
                return;
            LeanTween.cancel(appearTweenId);
            appearTweenId = -1;
        }
    }
}
