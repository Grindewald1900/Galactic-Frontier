using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// uGUI drag-swap for fleet/formation slots. Ghost follows the pointer; drop onto another
    /// slot swaps/moves via <see cref="OnSwapRequested"/>. Drop outside cancels.
    /// </summary>
    internal sealed class DeckSlotDragDrop : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler
    {
        public int SlotIndex;
        public Func<bool> CanEdit;
        public Action OnBusy;
        public Func<int, int, bool> OnSwapRequested;
        public Action OnChanged;

        private static DeckSlotDragDrop activeSource;
        private static GameObject ghost;
        private static Canvas rootCanvas;
        private RectTransform rect;
        private CanvasGroup canvasGroup;
        private bool droppedOnTarget;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
            canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            droppedOnTarget = false;
            if (CanEdit != null && !CanEdit())
            {
                OnBusy?.Invoke();
                eventData.pointerDrag = null;
                return;
            }

            activeSource = this;
            rootCanvas = GetComponentInParent<Canvas>();
            canvasGroup.blocksRaycasts = false;
            EnsureGhost();
            UpdateGhost(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (activeSource != this) return;
            UpdateGhost(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (activeSource != this) return;
            canvasGroup.blocksRaycasts = true;
            DestroyGhost();
            activeSource = null;
            if (!droppedOnTarget)
            {
                // Cancel — no slot accepted the drop.
            }
        }

        public void OnDrop(PointerEventData eventData)
        {
            var source = activeSource;
            if (source == null || source == this) return;
            if (CanEdit != null && !CanEdit())
            {
                OnBusy?.Invoke();
                return;
            }

            bool ok = OnSwapRequested != null && OnSwapRequested(source.SlotIndex, SlotIndex);
            source.droppedOnTarget = true;
            if (ok)
                OnChanged?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            // Reserved for hover highlight; drop uses IDropHandler.
        }

        private void EnsureGhost()
        {
            DestroyGhost();
            if (rootCanvas == null) return;
            ghost = new GameObject("DeckSlotGhost", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            ghost.transform.SetParent(rootCanvas.transform, false);
            var ghostRt = ghost.GetComponent<RectTransform>();
            ghostRt.sizeDelta = rect != null ? rect.sizeDelta : new Vector2(120f, 100f);
            var img = ghost.GetComponent<Image>();
            var srcImg = GetComponent<Image>();
            if (srcImg != null)
            {
                img.sprite = srcImg.sprite;
                img.color = new Color(srcImg.color.r, srcImg.color.g, srcImg.color.b, 0.65f);
            }
            else
            {
                img.color = new Color(0.4f, 0.85f, 1f, 0.45f);
            }

            img.raycastTarget = false;
            ghost.GetComponent<CanvasGroup>().blocksRaycasts = false;
            ghost.GetComponent<CanvasGroup>().alpha = 0.85f;
        }

        private void UpdateGhost(PointerEventData eventData)
        {
            if (ghost == null || rootCanvas == null) return;
            var ghostRt = ghost.GetComponent<RectTransform>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rootCanvas.transform as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out var local);
            ghostRt.anchoredPosition = local;
        }

        private static void DestroyGhost()
        {
            if (ghost != null)
            {
                Destroy(ghost);
                ghost = null;
            }
        }
    }
}
