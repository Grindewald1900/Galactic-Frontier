using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Keeps a lingering hit / status VFX on its card when the board moves: the effect keeps its offset
    /// in the card's layout-slot space (the slot moves and scales when the log drawer opens or the window
    /// resizes, like the damage pops in e09a80c). Particles simulate in local space so already-emitted
    /// rings travel with the effect instead of staying at the old screen position.
    /// </summary>
    public sealed class GfVfxFollow : MonoBehaviour
    {
        Transform anchor;
        Vector3 localOffset;
        Vector3 baseScale;
        float anchorScale = 1f;

        /// <summary>Follow <paramref name="target"/> (usually the card's slot) from the effect's current position.</summary>
        public static GfVfxFollow Attach(GameObject effect, Transform target)
        {
            if (effect == null || target == null)
                return null;
            var follow = effect.GetComponent<GfVfxFollow>();
            if (follow == null)
                follow = effect.AddComponent<GfVfxFollow>();
            follow.Bind(target);
            return follow;
        }

        void Bind(Transform target)
        {
            anchor = target;
            localOffset = target.InverseTransformPoint(transform.position);
            baseScale = transform.localScale;
            anchorScale = ScaleOf(target);
            foreach (var system in GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                if (main.simulationSpace == ParticleSystemSimulationSpace.World)
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
            }
        }

        static float ScaleOf(Transform t)
        {
            var s = t.lossyScale;
            return Mathf.Max(1e-5f, Mathf.Abs(s.x));
        }

        void LateUpdate()
        {
            if (anchor == null)
                return;
            transform.position = anchor.TransformPoint(localOffset);
            // World-parented effects scale with the slot (the board shrinks cards to fit beside the log).
            if (transform.parent == null || !transform.IsChildOf(anchor))
                transform.localScale = baseScale * (ScaleOf(anchor) / anchorScale);
        }
    }
}
