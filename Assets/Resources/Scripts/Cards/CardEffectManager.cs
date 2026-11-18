using UnityEngine;
using System;
using System.Collections.Generic;
using DG.Tweening;
using Assets.Resources.Scripts.Economy.Domain;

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
        /// Sorted level with the card canvas (in front by distance) and below the HP/energy bar canvas.
        /// </summary>
        public void SpawnHitEffect(Card card)
        {
            if (card == null)
                return;
            GameObject prefab = GetEffect();
            if (prefab == null)
                return;

            Vector3 anchor = card.HitVfxWorldPosition();
            Vector3 position = anchor + new Vector3(0f, 0f, -10f);
            Camera cam = mainCamera != null ? mainCamera : Camera.main;
            if (cam != null)
            {
                // Pull toward the camera along its view ray so the effect stays on the edge on screen.
                Vector3 toCamera = cam.orthographic ? -cam.transform.forward : cam.transform.position - anchor;
                float distance = toCamera.magnitude;
                if (distance > 0.0001f)
                {
                    float pull = cam.orthographic ? 10f : Mathf.Min(10f, distance * 0.5f);
                    position = anchor + toCamera / distance * pull;
                }
            }

            GameObject effect = Instantiate(prefab, position, Quaternion.identity);
            effect.transform.localScale = Vector3.one * CardReadabilityRules.WorldHitEffectScale;
            Soften(effect, card);
            // Lingering rings follow the card's slot when the log drawer slides or the board resizes.
            Assets.Resources.Scripts.UI.Nexus.GfVfxFollow.Attach(
                effect, card.transform.parent != null ? card.transform.parent : card.transform);
            Destroy(effect, 1.5f);
        }

        private static void Soften(GameObject effect, Card card)
        {
            foreach (var system in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startColor = Fade(main.startColor, CardReadabilityRules.WorldHitEffectAlpha);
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

        private GameObject GetEffect()
        {
            List<GameObject> effects = new()
            {
                UnityEngine.Resources.Load<GameObject>("Prefabs/Effect/Bleeding"),
                UnityEngine.Resources.Load<GameObject>("Prefabs/Effect/Burning"),
                UnityEngine.Resources.Load<GameObject>("Prefabs/Effect/Electrified"),
                UnityEngine.Resources.Load<GameObject>("Prefabs/Effect/Explosion"),
                UnityEngine.Resources.Load<GameObject>("Prefabs/Effect/Frozen"),
                UnityEngine.Resources.Load<GameObject>("Prefabs/Effect/Impact"),
                UnityEngine.Resources.Load<GameObject>("Prefabs/Effect/Poisoned"),
                UnityEngine.Resources.Load<GameObject>("Prefabs/Effect/Radiated")
            };

            return effects[UnityEngine.Random.Range(0, effects.Count)];
        }
    }
}