using UnityEngine;
using System;
using System.Collections.Generic;
using DG.Tweening;
using LitMotion;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Entity;

namespace Assets.Resources.Scripts.Cards
{
    public class CardEffectManager : MonoBehaviour
    {
        public Camera mainCamera;
        public static CardEffectManager Instance;

        private void Awake()
        {
            Instance = this;
        }

        /// <summary>
        /// World particle hit effect, kept small and translucent on the card edge facing the attacker.
        /// Deterministic: Impact for a normal hit, Explosion for a crit / skill hit, nothing when every hit
        /// missed (BattleVfxRules). Sorted level with the card canvas (in front by distance) and below the
        /// HP/energy bar canvas.
        /// </summary>
        public void SpawnHitEffect(Card card, List<DamageEntity> damage = null)
        {
            if (card == null)
                return;
            var kind = HitKind(damage);
            GameObject prefab = Load(kind);
            if (prefab == null)
                return;

            GameObject effect = Instantiate(prefab, PullTowardCamera(card.HitVfxWorldPosition()), Quaternion.identity);
            effect.transform.localScale = Vector3.one * CardReadabilityRules.WorldHitEffectScale;
            Soften(effect, card);
            // Lingering rings follow the card's slot when the log drawer slides or the board resizes.
            Assets.Resources.Scripts.UI.Nexus.GfVfxFollow.Attach(
                effect, card.transform.parent != null ? card.transform.parent : card.transform);
            Destroy(effect, BattleVfxRules.HitEffectLifetime);
        }

        static BattleVfxKind HitKind(List<DamageEntity> damage)
        {
            if (damage == null)
                return BattleVfxKind.Impact;
            bool landed = false, crit = false, special = false;
            foreach (var d in damage)
            {
                if (d == null || d.missed || d.damageType == Entity.DamageType.MISS || d.damageType == Entity.DamageType.CURE)
                    continue;
                landed = true;
                if (d.criticalMultiplier > 1f) crit = true;
                if (d.damageType == Entity.DamageType.SPECIAL_DAMAGE) special = true;
            }
            return BattleVfxRules.ForHit(landed, crit, special);
        }

        static readonly Dictionary<BattleVfxKind, GameObject> PrefabCache = new();

        static GameObject Load(BattleVfxKind kind)
        {
            if (kind == BattleVfxKind.None)
                return null;
            if (!PrefabCache.TryGetValue(kind, out var prefab) || prefab == null)
            {
                prefab = UnityEngine.Resources.Load<GameObject>(BattleVfxRules.PrefabPath(kind));
                PrefabCache[kind] = prefab;
            }
            return prefab;
        }

        /// <summary>Pull toward the camera along its view ray so the effect stays on its anchor on screen.</summary>
        Vector3 PullTowardCamera(Vector3 anchor)
        {
            Vector3 position = anchor + new Vector3(0f, 0f, -10f);
            Camera cam = mainCamera != null ? mainCamera : Camera.main;
            if (cam != null)
            {
                Vector3 toCamera = cam.orthographic ? -cam.transform.forward : cam.transform.position - anchor;
                float distance = toCamera.magnitude;
                if (distance > 0.0001f)
                {
                    float pull = cam.orthographic ? 10f : Mathf.Min(10f, distance * 0.5f);
                    position = anchor + toCamera / distance * pull;
                }
            }
            return position;
        }

        /// <summary>
        /// Persistent status effect at the card's feet: a soft elliptical ground glow under a looping copy of
        /// the status prefab. Follows the card slot; the caller (CardStatusVfx) destroys it when the status ends.
        /// </summary>
        public GameObject SpawnStatusEffect(Card card, BattleVfxKind kind)
        {
            if (card == null || !BattleVfxRules.Persists(kind))
                return null;
            GameObject prefab = Load(kind);
            if (prefab == null)
                return null;

            var root = new GameObject("Status VFX " + kind);
            root.transform.position = PullTowardCamera(card.FeetVfxWorldPosition());

            float cardWorldWidth = CardWorldWidth(card);
            var glow = CreateGroundGlow(root.transform, kind, cardWorldWidth);

            GameObject effect = Instantiate(prefab, root.transform);
            effect.transform.localPosition = Vector3.zero;
            effect.transform.localScale = Vector3.one * BattleVfxRules.StatusEffectScale;
            foreach (var system in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.loop = true;
                main.stopAction = ParticleSystemStopAction.None;
                if (!system.isPlaying)
                    system.Play(false);
            }
            Soften(effect, card, BattleVfxRules.StatusEffectAlpha);
            var canvas = card.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                // Over the card art, still below the HP/energy bar canvas (+BarSortingOffset). Glow and particles
                // share an order; the glow sits slightly further from the camera so flames draw over it.
                int order = canvas.rootCanvas.sortingOrder + 1;
                foreach (var r in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    r.sortingOrder = order;
                if (glow != null)
                {
                    glow.sortingLayerID = canvas.rootCanvas.sortingLayerID;
                    glow.sortingOrder = order;
                }
            }
            Assets.Resources.Scripts.UI.Nexus.GfVfxFollow.Attach(
                root, card.transform.parent != null ? card.transform.parent : card.transform);
            return root;
        }

        /// <summary>Stop emitting, fade the glow, then destroy (status ended / card died / card reused).</summary>
        public static void EndStatusEffect(GameObject root, bool immediate)
        {
            if (root == null)
                return;
            if (immediate || !root.activeInHierarchy)
            {
                Destroy(root);
                return;
            }
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            var glow = root.GetComponentInChildren<SpriteRenderer>();
            if (glow != null)
            {
                var c = glow.color;
                LitMotion.LMotion.Create(c.a, 0f, BattleVfxRules.StatusFadeOutSeconds)
                    .Bind(a => { if (glow != null) glow.color = new Color(c.r, c.g, c.b, a); })
                    .AddTo(root);
            }
            Destroy(root, BattleVfxRules.StatusFadeOutSeconds);
        }

        static float CardWorldWidth(Card card)
        {
            var rt = card.transform as RectTransform;
            float w = rt != null ? rt.rect.width : CardReadabilityRules.CardWidth;
            return w * Mathf.Abs(card.transform.lossyScale.x);
        }

        static Sprite groundGlowSprite;

        static Sprite GroundGlowSprite()
        {
            if (groundGlowSprite != null)
                return groundGlowSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GfGroundGlow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = BattleVfxRules.GroundGlowAlphaAt((x + 0.5f) / size, (y + 0.5f) / size);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            groundGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            groundGlowSprite.hideFlags = HideFlags.DontSave;
            return groundGlowSprite;
        }

        static Material groundGlowMaterial;

        static Material GroundGlowMaterial()
        {
            if (groundGlowMaterial != null)
                return groundGlowMaterial;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                         ?? Shader.Find("Sprites/Default");
            if (shader == null)
                return null;
            groundGlowMaterial = new Material(shader) { name = "GfGroundGlow (unlit)", hideFlags = HideFlags.DontSave };
            return groundGlowMaterial;
        }

        static SpriteRenderer CreateGroundGlow(Transform parent, BattleVfxKind kind, float cardWorldWidth)
        {
            var go = new GameObject("Ground Glow", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, BattleVfxRules.GroundGlowDepthOffset);
            float w = cardWorldWidth * BattleVfxRules.GroundGlowWidthFraction;
            go.transform.localScale = new Vector3(w, w * BattleVfxRules.GroundGlowAspect, 1f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = GroundGlowSprite();
            // Unlit: the default lit sprite material picks up the battle backdrop's red light.
            var unlit = GroundGlowMaterial();
            if (unlit != null)
                sr.sharedMaterial = unlit;
            Color tint = ColorUtility.TryParseHtmlString(BattleVfxRules.GroundGlowHex(kind), out var c) ? c : Color.white;
            tint.a = BattleVfxRules.GroundGlowAlpha;
            sr.color = tint;
            return sr;
        }

        private static void Soften(GameObject effect, Card card) =>
            Soften(effect, card, CardReadabilityRules.WorldHitEffectAlpha);

        private static void Soften(GameObject effect, Card card, float alpha)
        {
            foreach (var system in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startColor = Fade(main.startColor, alpha);
            }

            Canvas canvas = card.GetComponentInParent<Canvas>();
            if (canvas == null)
                return;
            Canvas root = canvas.rootCanvas;
            foreach (var renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                renderer.sortingLayerID = root.sortingLayerID;
                renderer.sortingOrder = root.sortingOrder;
            }
        }

        private static ParticleSystem.MinMaxGradient Fade(ParticleSystem.MinMaxGradient source, float alpha)
        {
            switch (source.mode)
            {
                case ParticleSystemGradientMode.Color:
                    return new ParticleSystem.MinMaxGradient(FadeColor(source.color, alpha));
                case ParticleSystemGradientMode.TwoColors:
                    return new ParticleSystem.MinMaxGradient(
                        FadeColor(source.colorMin, alpha), FadeColor(source.colorMax, alpha));
                case ParticleSystemGradientMode.TwoGradients:
                    return new ParticleSystem.MinMaxGradient(
                        FadeGradient(source.gradientMin, alpha), FadeGradient(source.gradientMax, alpha));
                default:
                    var faded = new ParticleSystem.MinMaxGradient(FadeGradient(source.gradient, alpha));
                    faded.mode = source.mode;
                    return faded;
            }
        }

        private static Color FadeColor(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        private static Gradient FadeGradient(Gradient source, float alpha)
        {
            if (source == null)
                return null;
            var keys = source.alphaKeys;
            for (int i = 0; i < keys.Length; i++)
                keys[i].alpha *= alpha;
            var gradient = new Gradient { mode = source.mode };
            gradient.SetKeys(source.colorKeys, keys);
            return gradient;
        }
    }
}