using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Battle card HP bar look from <see cref="BattleHpBarRules"/>: one shared green for allies and normal
    /// enemies; the boss card gets a taller crimson bar on a dark crimson track with a gold frame, segment
    /// ticks and a gold diamond marker. Pure uGUI with code-drawn sprites; lives on the bar's nested canvas
    /// (ab74d37), so it stays above hit VFX. Idempotent and reversible (cards are reused between battles).
    /// </summary>
    public static class GfBattleHpBar
    {
        const string FrameName = "BossFrame";
        const string TicksName = "BossTicks";
        const string MarkerName = "BossMarker";
        const string HpLabelName = "HpValue";

        static Sprite frameSprite;

        public static string CurrentEncounterId()
        {
            var id = BattleController.PendingEncounterId;
            return string.IsNullOrEmpty(id) ? LiveBattleSession.EncounterId : id;
        }

        public static bool IsCurrentBossEncounter() => BattleBackdrop.IsBossEncounter(CurrentEncounterId());

        public static bool IsBossCard(Card card)
        {
            if (card == null || card.cardEntity == null)
                return false;
            return BattleHpBarRules.IsBossCard(
                card.isPlayerCard,
                EncounterCatalog.Get(CurrentEncounterId()),
                card.cardEntity.enemyProfileId,
                BattleHpBarRules.SlotIndexFromCardId(card.cardEntity.id));
        }

        public static Color FillColor(Card card) => Hex(BattleHpBarRules.FillHex(IsBossCard(card)));

        /// <summary>Colours the HP fill and adds (or removes) the boss decoration.</summary>
        public static void Apply(Card card)
        {
            if (card == null)
                return;
            bool boss = IsBossCard(card);
            if (card.healthBar != null)
                card.healthBar.color = Hex(BattleHpBarRules.FillHex(boss));
            var bar = card.healthBarBackground != null ? card.healthBarBackground.transform as RectTransform : null;
            if (bar == null)
                return;
            if (boss)
                Decorate(bar);
            else
                Undecorate(bar);
        }

        static void Decorate(RectTransform bar)
        {
            // Taller bar, same centre (the energy bar below keeps its gap).
            float oldH = bar.sizeDelta.y;
            float h = BattleHpBarRules.BossBarHeight;
            if (!Mathf.Approximately(oldH, h))
            {
                bar.sizeDelta = new Vector2(bar.sizeDelta.x, h);
                if (Mathf.Approximately(bar.anchorMin.y, bar.anchorMax.y))
                    bar.anchoredPosition += new Vector2(0f, (bar.pivot.y - 0.5f) * (h - oldH));
            }

            var track = bar.GetComponent<Image>();
            if (track != null)
                track.color = Hex(BattleHpBarRules.BossTrackHex);

            var label = bar.Find(HpLabelName);

            if (bar.Find(TicksName) == null)
            {
                var ticks = Child(bar, TicksName);
                Stretch(ticks, 0f);
                var tickColor = Hex(BattleHpBarRules.BossTickHex);
                tickColor.a = BattleHpBarRules.BossTickAlpha;
                foreach (var f in BattleHpBarRules.TickFractions())
                {
                    var t = Child(ticks, "Tick");
                    t.anchorMin = new Vector2(f, 0f);
                    t.anchorMax = new Vector2(f, 1f);
                    t.pivot = new Vector2(0.5f, 0.5f);
                    t.sizeDelta = new Vector2(BattleHpBarRules.BossTickWidth, 0f);
                    t.anchoredPosition = Vector2.zero;
                    AddImage(t, tickColor, null);
                }
            }

            if (bar.Find(FrameName) == null)
            {
                var frame = Child(bar, FrameName);
                Stretch(frame, -BattleHpBarRules.BossFrameThickness);
                var img = AddImage(frame, Hex(BattleHpBarRules.BossFrameHex), FrameSprite());
                img.type = Image.Type.Sliced;
            }

            if (bar.Find(MarkerName) == null)
            {
                float s = BattleHpBarRules.BossMarkerSize;
                var marker = Child(bar, MarkerName);
                marker.anchorMin = marker.anchorMax = new Vector2(0f, 0.5f);
                marker.pivot = new Vector2(0.5f, 0.5f);
                marker.sizeDelta = new Vector2(s, s);
                marker.anchoredPosition = new Vector2(-BattleHpBarRules.BossFrameThickness, 0f);
                marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
                AddImage(marker, Hex(BattleHpBarRules.BossFrameHex), null);
                var core = Child(marker, "Core");
                core.anchorMin = core.anchorMax = new Vector2(0.5f, 0.5f);
                core.sizeDelta = new Vector2(s * 0.45f, s * 0.45f);
                core.anchoredPosition = Vector2.zero;
                AddImage(core, Hex(BattleHpBarRules.BossFillHex), null);
            }

            // Ticks/frame/marker over the fill, HP number on top of everything.
            if (label != null)
                label.SetAsLastSibling();
        }

        static void Undecorate(RectTransform bar)
        {
            bool had = false;
            foreach (var name in new[] { TicksName, FrameName, MarkerName })
            {
                var t = bar.Find(name);
                if (t == null) continue;
                had = true;
                Object.Destroy(t.gameObject);
            }
            if (had)
            {
                float oldH = bar.sizeDelta.y;
                float h = CardReadabilityRules.HealthBarHeight;
                bar.sizeDelta = new Vector2(bar.sizeDelta.x, h);
                if (Mathf.Approximately(bar.anchorMin.y, bar.anchorMax.y))
                    bar.anchoredPosition += new Vector2(0f, (bar.pivot.y - 0.5f) * (h - oldH));
            }
        }

        static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        static Image AddImage(RectTransform rt, Color color, Sprite sprite)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>8x8 white ring (2px border, clear centre) used as a 9-sliced frame.</summary>
        static Sprite FrameSprite()
        {
            if (frameSprite != null)
                return frameSprite;
            const int size = 8;
            int b = Mathf.RoundToInt(BattleHpBarRules.BossFrameThickness);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "gf_boss_hp_frame",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool edge = x < b || y < b || x >= size - b || y >= size - b;
                    px[y * size + x] = edge ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            frameSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            frameSprite.name = "gf_boss_hp_frame";
            frameSprite.hideFlags = HideFlags.DontSave;
            return frameSprite;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
    }
}
