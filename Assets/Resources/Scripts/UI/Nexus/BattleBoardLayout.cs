using System.Collections.Generic;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Keeps the world-space card panels inside the overlay BattleBoard card area.
    /// Each card sits in a fixed front/back slot; slots move and scale uniformly
    /// (<see cref="BattleLayoutRules.Solve"/>) when the log drawer narrows the board.
    /// </summary>
    public sealed class BattleBoardLayout : MonoBehaviour
    {
        private struct Slot
        {
            public RectTransform Rect;
            public int Index;
            public bool Ally;
        }

        private readonly List<Slot> slots = new List<Slot>();
        private readonly Vector3[] corners = new Vector3[4];
        private RectTransform cardArea;
        private RectTransform worldCanvasRect;
        private RectTransform board;
        private RectTransform infoPanel;
        private Vector2 lastCenter = new Vector2(float.NaN, float.NaN);
        private Vector2 lastSize = new Vector2(float.NaN, float.NaN);

        /// <summary>World-space board rect (canvas-local units). Null before <see cref="Bind"/>.</summary>
        public RectTransform Board => board;

        /// <summary>Current uniform slot scale.</summary>
        public float SlotScale { get; private set; } = 1f;

        public void Bind(RectTransform overlayCardArea)
        {
            cardArea = overlayCardArea;
            var allyPanel = GameObject.Find("PlayerCardPanel");
            var enemyPanel = GameObject.Find("EnermyCardPanel");
            var anchor = allyPanel != null ? allyPanel : enemyPanel;
            if (anchor == null)
                return;

            var canvas = anchor.GetComponentInParent<Canvas>();
            if (canvas == null)
                return;
            canvas = canvas.rootCanvas;
            worldCanvasRect = canvas.transform as RectTransform;

            var boardObject = new GameObject("Battle Board", typeof(RectTransform));
            board = boardObject.GetComponent<RectTransform>();
            board.SetParent(worldCanvasRect, false);
            board.SetSiblingIndex(anchor.transform.GetSiblingIndex());
            board.anchorMin = board.anchorMax = board.pivot = new Vector2(0.5f, 0.5f);
            board.localScale = Vector3.one;
            board.localRotation = Quaternion.identity;

            var info = GameObject.Find("CharacterInfoPanel");
            if (info != null)
            {
                infoPanel = info.transform as RectTransform;
                infoPanel.SetParent(board, false);
                infoPanel.anchorMin = new Vector2(0f, 1f);
                infoPanel.anchorMax = new Vector2(1f, 1f);
                infoPanel.pivot = new Vector2(0.5f, 0f);
                infoPanel.anchoredPosition = new Vector2(0f, -40f);
                infoPanel.sizeDelta = new Vector2(0f, infoPanel.sizeDelta.y);
            }

            AdoptSide(allyPanel, true);
            AdoptSide(enemyPanel, false);
            LateUpdate();
        }

        private void AdoptSide(GameObject panel, bool ally)
        {
            if (panel == null)
                return;
            var rect = panel.transform as RectTransform;
            rect.SetParent(board, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;

            var cards = new List<Card>();
            foreach (Transform child in rect)
            {
                var card = child.GetComponent<Card>();
                if (card != null)
                    cards.Add(card);
            }

            foreach (var card in cards)
            {
                int index = BattleLayoutRules.SlotFromName(card.name);
                if (index < 0)
                    continue;
                var slotObject = new GameObject("Slot " + (index + 1), typeof(RectTransform));
                var slot = slotObject.GetComponent<RectTransform>();
                slot.SetParent(rect, false);
                slot.anchorMin = slot.anchorMax = slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(BattleLayoutRules.CardWidth, BattleLayoutRules.CardHeight);

                var cardRect = card.transform as RectTransform;
                cardRect.SetParent(slot, false);
                cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
                cardRect.anchoredPosition = Vector2.zero;
                if (cardRect.localScale.sqrMagnitude > 0.001f)
                    cardRect.localScale = Vector3.one * BattleLayoutRules.RestCardScale;
                card.ResetRestPose();
                slots.Add(new Slot { Rect = slot, Index = index, Ally = ally });
            }

            // Keep sibling order by slot so later slots draw over earlier ones consistently.
            slots.Sort((a, b) => a.Ally == b.Ally ? a.Index.CompareTo(b.Index) : (a.Ally ? -1 : 1));
            foreach (var s in slots)
            {
                if (s.Ally == ally)
                    s.Rect.SetAsLastSibling();
            }
        }

        private void LateUpdate()
        {
            if (cardArea == null || board == null || worldCanvasRect == null)
                return;

            var camera = Camera.main;
            if (camera == null)
                return;

            cardArea.GetWorldCorners(corners);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(worldCanvasRect, corners[0], camera, out var min)
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(worldCanvasRect, corners[2], camera, out var max))
                return;

            var size = new Vector2(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y));
            var center = (min + max) * 0.5f;
            if ((size - lastSize).sqrMagnitude < 0.25f && (center - lastCenter).sqrMagnitude < 0.25f)
                return;

            lastSize = size;
            lastCenter = center;
            board.anchoredPosition = center;
            board.sizeDelta = size;
            ApplySlots(size);
        }

        private void ApplySlots(Vector2 size)
        {
            var layout = BattleLayoutRules.Solve(size.x, size.y);
            SlotScale = layout.Scale;
            foreach (var slot in slots)
            {
                if (slot.Rect == null)
                    continue;
                BattleLayoutRules.SlotPosition(layout, slot.Ally, slot.Index, out float x, out float y);
                slot.Rect.anchoredPosition = new Vector2(x, y);
                slot.Rect.localScale = Vector3.one * layout.Scale;
            }
        }
    }
}
