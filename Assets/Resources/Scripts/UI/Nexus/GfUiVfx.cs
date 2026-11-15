using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Spawns Canvas UIParticle prefabs (ParticleEffectForUGUI) for play-trail/hit and resource gain.
    /// </summary>
    public static class GfUiVfx
    {
        const string PlayTrailHitPath = "Prefabs/UI/VFX/vfx_play_trail_hit";
        const string ResourceGainPath = "Prefabs/UI/VFX/vfx_resource_gain";

        public static GameObject PlayTrailThenHit(Transform parent, Vector3 localFrom, Vector3 localTo)
        {
            var go = Spawn(PlayTrailHitPath, parent, localFrom);
            if (go == null)
                return null;
            // Simple lerp of root toward target while particles play.
            var rider = go.AddComponent<GfUiVfxFlight>();
            rider.Configure(localFrom, localTo, GfUiMotion.Theme != null ? GfUiMotion.Theme.PlayFlightSeconds : 0.28f);
            return go;
        }

        public static GameObject PlayHitBurst(Transform parent, Vector3 localPos)
        {
            return Spawn(PlayTrailHitPath, parent, localPos);
        }

        public static GameObject PlayResourceGain(Transform parent, Vector3 localPos)
        {
            return Spawn(ResourceGainPath, parent, localPos);
        }

        static GameObject Spawn(string path, Transform parent, Vector3 localPos)
        {
            var prefab = UnityEngine.Resources.Load<GameObject>(path);
            if (prefab == null)
                return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            Object.Destroy(go, 1.6f);
            return go;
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
