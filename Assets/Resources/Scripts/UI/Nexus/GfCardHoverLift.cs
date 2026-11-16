using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>Pointer hover lift for battle / collection cards (presentation only).</summary>
    public sealed class GfCardHoverLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        Vector3 restLocalPos;
        Vector3 restLocalScale;
        bool captured;

        void OnEnable()
        {
            CaptureRest();
        }

        /// <summary>Call after the card is moved to a new rest pose (battle board slot).</summary>
        public void Recapture() => CaptureRest();

        void CaptureRest()
        {
            restLocalPos = transform.localPosition;
            restLocalScale = transform.localScale;
            if (restLocalScale.sqrMagnitude < 0.0001f)
                restLocalScale = Vector3.one;
            captured = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!captured)
                CaptureRest();
            GfUiMotion.HoverLift(transform, restLocalPos, restLocalScale, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!captured)
                CaptureRest();
            GfUiMotion.HoverLift(transform, restLocalPos, restLocalScale, false);
        }
    }
}
