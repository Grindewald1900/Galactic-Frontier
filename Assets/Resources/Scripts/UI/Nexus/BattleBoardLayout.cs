using System.Collections.Generic;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;
using UnityEngine.UI;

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
        private static Texture2D vignetteTexture;
        private static Texture2D veilTexture;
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

            // Nameplates, VS, and the speed toggle live on the overlay chrome now.
            HideWorldObject("CharacterInfoPanel");
            RetireLegacySpeedBadge();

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
            // The stacked translucent slabs behind each side go; one side vignette replaces them.
            var slab = panel.GetComponent<Image>();
            if (slab != null)
                slab.enabled = false;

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

        /// <summary>
        /// The scene's old SPEED badge (sprite button, 1x/2x/0.2x cycle) is replaced by the top-bar 1X/2X pill:
        /// hide it and drop its sprite references so none of that art draws in battle (assets stay in the project).
        /// </summary>
        private void RetireLegacySpeedBadge()
        {
            var target = worldCanvasRect != null ? worldCanvasRect.Find("SpeedControlPanel") : null;
            if (target == null)
                return;
            foreach (var image in target.GetComponentsInChildren<Image>(true))
            {
                image.sprite = null;
                image.enabled = false;
            }
            foreach (var button in target.GetComponentsInChildren<Button>(true))
                button.interactable = false;
            target.gameObject.SetActive(false);
        }

        private void HideWorldObject(string name)
        {
            var target = worldCanvasRect != null ? worldCanvasRect.Find(name) : null;
            if (target != null)
                target.gameObject.SetActive(false);
        }

        private Image backdropArt;
        private Image dimLayer;
        private RectTransform figureVeil;
        private BattleBackdropChoice backdrop;
        private bool listening;

        /// <summary>The choice applied by <see cref="ApplyBackdrop"/> (null before).</summary>
        public BattleBackdropChoice Backdrop => backdrop;

        /// <summary>
        /// Battle backdrop on the world canvas, behind the cards: per-region art from
        /// <see cref="BattleBackdropCatalog"/> (Background2 fallback), the player's blur, an optional ambient
        /// tint, the faint region overlay (boss fights only), the astronaut veil (Background2 only), the
        /// player's dim (or the catalog override), and one side vignette.
        /// </summary>
        public void ApplyBackdrop(BattleBackdropChoice choice)
        {
            var background = worldCanvasRect != null ? worldCanvasRect.Find("Background") as RectTransform : null;
            if (background == null || background.Find("Battle Backdrop") != null)
                return;

            backdrop = choice;
            backdropArt = background.GetComponent<Image>();
            if (backdropArt != null && choice?.Art != null)
            {
                backdropArt.sprite = choice.Art;
                backdropArt.color = Color.white;
                backdropArt.preserveAspect = false;
            }

            var rootObject = new GameObject("Battle Backdrop", typeof(RectTransform));
            var root = rootObject.GetComponent<RectTransform>();
            root.SetParent(background, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            if (choice != null && choice.Rule.HasTint)
            {
                Layer(root, "AmbientTint", null,
                    new Color(choice.Rule.TintR, choice.Rule.TintG, choice.Rule.TintB, choice.Rule.TintA));
            }

            // Boss fights only: the faint region icon art (anchor, convoy…) behind the cards.
            if (choice != null && choice.IsBoss && choice.BossOverlay != null)
            {
                Layer(root, "RegionTint", choice.BossOverlay,
                    new Color(0.72f, 0.78f, 0.9f, BattleLayoutRules.RegionTintAlpha));
            }

            bool shipArt = choice != null
                ? choice.Rule.UseFigureVeil
                : backdropArt != null && backdropArt.sprite != null && IsShipBackdrop(backdropArt.sprite);
            if (shipArt && backdropArt != null && backdropArt.sprite != null && IsShipBackdrop(backdropArt.sprite))
            {
                figureVeil = Layer(root, "FigureVeil", VeilTexture(), Color.black);
                figureVeil.anchorMin = new Vector2(0.32f, -0.12f);
                figureVeil.anchorMax = new Vector2(0.68f, 0.42f);
            }

            dimLayer = Layer(root, "Dim", null, Color.black).GetComponent<Image>();
            Layer(root, "SideVignette", VignetteTexture(), Color.black);

            ApplyVisualSettings();
            if (!listening)
            {
                BattleVisualSettings.Changed += ApplyVisualSettings;
                listening = true;
            }
        }

        /// <summary>Blur + dim from Settings → 战斗画面; runs at start and whenever the settings change.</summary>
        public void ApplyVisualSettings()
        {
            if (backdropArt != null)
                GfUiEffect.ApplyBattleBlur(backdropArt, BattleVisualSettings.Blur);
            if (dimLayer != null)
            {
                float dim = BattleVisualSettingsRules.EffectiveDim(
                    backdrop != null ? backdrop.Rule.DimOverride : null, BattleVisualSettings.DimPercent);
                dimLayer.color = new Color(0f, 0f, 0f, dim);
            }
        }

        private void OnDestroy()
        {
            if (listening)
                BattleVisualSettings.Changed -= ApplyVisualSettings;
            listening = false;
        }

        /// <summary>Background2 (ship + astronaut) is the default battle art; only it gets the figure veil.</summary>
        private static bool IsShipBackdrop(Sprite sprite)
        {
            string name = sprite.texture != null ? sprite.texture.name : sprite.name;
            return name.StartsWith("Background2") || sprite.name.StartsWith("Background2");
        }

        private static RectTransform Layer(Transform parent, string name, Object art, Color color)
        {
            Graphic graphic;
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            if (art is Texture2D texture)
            {
                var raw = go.AddComponent<RawImage>();
                raw.texture = texture;
                graphic = raw;
            }
            else
            {
                var image = go.AddComponent<Image>();
                image.sprite = art as Sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                graphic = image;
            }

            graphic.color = color;
            graphic.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Texture2D VignetteTexture()
        {
            if (vignetteTexture != null)
                return vignetteTexture;
            const int w = 256;
            vignetteTexture = new Texture2D(w, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "BattleSideVignette"
            };
            for (int x = 0; x < w; x++)
                vignetteTexture.SetPixel(x, 0, new Color(1f, 1f, 1f, BattleLayoutRules.VignetteAlpha(x / (w - 1f))));
            vignetteTexture.Apply(false, true);
            return vignetteTexture;
        }

        private static Texture2D VeilTexture()
        {
            if (veilTexture != null)
                return veilTexture;
            const int n = 64;
            veilTexture = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "BattleFigureVeil"
            };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                veilTexture.SetPixel(x, y, new Color(1f, 1f, 1f, BattleLayoutRules.VeilAlpha(x / (n - 1f), y / (n - 1f))));
            veilTexture.Apply(false, true);
            return veilTexture;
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
