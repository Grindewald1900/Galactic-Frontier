using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Spawns Canvas UIParticle prefabs (ParticleEffectForUGUI) for play-trail/hit and resource gain.
    /// Density / lifetime scale from <see cref="GfUiFeedbackTheme"/>.
    /// </summary>
    public static class GfUiVfx
    {
        const string PlayTrailHitPath = "Prefabs/UI/VFX/vfx_play_trail_hit";
        const string ResourceGainPath = "Prefabs/UI/VFX/vfx_resource_gain";

        public static GameObject PlayTrailThenHit(Transform parent, Vector3 localFrom, Vector3 localTo,
            UiFeedbackRules.Kind kind = UiFeedbackRules.Kind.NormalAttack)
        {
            var go = Spawn(PlayTrailHitPath, parent, localFrom, kind);
            if (go == null)
                return null;
            var rider = go.AddComponent<GfUiVfxFlight>();
            rider.Configure(localFrom, localTo, GfUiMotion.Theme != null ? GfUiMotion.Theme.PlayFlightSeconds : 0.28f);
            return go;
        }

        public static GameObject PlayHitBurst(Transform parent, Vector3 localPos)
        {
            return PlayFeedbackBurst(parent, localPos, UiFeedbackRules.Kind.NormalAttack);
        }

        public static GameObject PlayFeedbackBurst(Transform parent, Vector3 localPos, UiFeedbackRules.Kind kind)
        {
            return Spawn(PlayTrailHitPath, parent, localPos, kind);
        }

        /// <summary>
        /// Card hit burst: smaller and softer than <see cref="PlayFeedbackBurst"/> so it sits on the card edge
        /// without hiding the art; HP/energy bars draw above it (see BattleCardReadability).
        /// </summary>
        public static GameObject PlayCardHitBurst(Transform parent, Vector3 localPos, UiFeedbackRules.Kind kind)
        {
            var go = Spawn(PlayTrailHitPath, parent, localPos, kind);
            if (go == null)
                return null;
            go.transform.localScale *= CardReadabilityRules.HitBurstScale;
            var color = GfUiFeedback.Entry(kind).Color;
            color.a *= CardReadabilityRules.HitBurstAlpha;
            TintParticles(go, color);
            // Parented to the card slot already; local simulation keeps emitted particles on it too.
            GfVfxFollow.Attach(go, parent);
            return go;
        }

        public static GameObject PlayResourceGain(Transform parent, Vector3 localPos)
        {
            return Spawn(ResourceGainPath, parent, localPos, UiFeedbackRules.Kind.ResourceGain);
        }

        static GameObject Spawn(string path, Transform parent, Vector3 localPos, UiFeedbackRules.Kind kind)
        {
            var prefab = UnityEngine.Resources.Load<GameObject>(path);
            if (prefab == null)
                return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            var entry = GfUiFeedback.Entry(kind);
            float density = Mathf.Clamp01(entry.ParticleDensity);
            go.transform.localScale = Vector3.one * (0.7f + density * 0.6f);
            TintParticles(go, entry.Color);
            Object.Destroy(go, Mathf.Clamp(entry.DurationSeconds + 0.8f, 1f, 2.5f));
            return go;
        }

        static void TintParticles(GameObject go, Color color)
        {
            var systems = go.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                var main = systems[i].main;
                main.startColor = color;
            }
        }
    }

    /// <summary>Moves a VFX root from card to target over a short flight.</summary>
    sealed class GfUiVfxFlight : MonoBehaviour
    {
        Vector3 from;
        Vector3 to;
        float duration = 0.28f;
        float t;

        public void Configure(Vector3 localFrom, Vector3 localTo, float seconds)
        {
            from = localFrom;
            to = localTo;
            duration = Mathf.Max(0.05f, seconds);
            t = 0f;
            transform.localPosition = from;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / duration);
            float arc = Mathf.Sin(u * Mathf.PI) * 40f;
            transform.localPosition = Vector3.Lerp(from, to, u) + new Vector3(0f, arc, 0f);
        }
    }
}
