using NUnit.Framework;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    /// <summary>
    /// Generated Canvas VFX prefabs (GfUiVfxPrefabGenerator) must keep velocity-over-lifetime X/Y/Z in one
    /// curve mode; mixed modes flood the console with "Particle Velocity curves must all be in the same mode".
    /// </summary>
    public class VfxPrefabIntegrityTests
    {
        [TestCase("Prefabs/UI/VFX/vfx_play_trail_hit")]
        [TestCase("Prefabs/UI/VFX/vfx_resource_gain")]
        [TestCase("Prefabs/Effect/Bleeding")]
        [TestCase("Prefabs/Effect/Burning")]
        [TestCase("Prefabs/Effect/Electrified")]
        [TestCase("Prefabs/Effect/Explosion")]
        [TestCase("Prefabs/Effect/Frozen")]
        [TestCase("Prefabs/Effect/Impact")]
        [TestCase("Prefabs/Effect/Poisoned")]
        [TestCase("Prefabs/Effect/Radiated")]
        public void VelocityOverLifetime_AxesShareOneCurveMode(string resourcePath)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            Assert.IsNotNull(prefab, "missing prefab " + resourcePath);
            var systems = prefab.GetComponentsInChildren<ParticleSystem>(true);
            Assert.IsNotEmpty(systems);
            foreach (var ps in systems)
            {
                var vel = ps.velocityOverLifetime;
                if (!vel.enabled)
                    continue;
                Assert.AreEqual(vel.x.mode, vel.y.mode, ps.name + " velocity X/Y modes differ");
                Assert.AreEqual(vel.x.mode, vel.z.mode, ps.name + " velocity X/Z modes differ");
            }
        }
    }
}
