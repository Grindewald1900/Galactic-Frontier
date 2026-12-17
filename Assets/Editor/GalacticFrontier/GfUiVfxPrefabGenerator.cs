using System.IO;
using Coffee.UIExtensions;
using UnityEditor;
using UnityEngine;

namespace GalacticFrontier.EditorTools
{
    /// <summary>Builds reusable Canvas particle prefabs under Assets/Art/Placeholder/VFX.</summary>
    public static class GfUiVfxPrefabGenerator
    {
        const string Dir = "Assets/Art/Placeholder/VFX";
        const string ResourcesDir = "Assets/Resources/Prefabs/UI/VFX";

        [MenuItem("Galactic Frontier/UI/Generate Canvas VFX Prefabs")]
        public static void Generate()
        {
            EnsureFolders();
            var trail = BuildPlayTrailHit();
            var gain = BuildResourceGain();
            SavePrefab(trail, "vfx_play_trail_hit");
            SavePrefab(gain, "vfx_resource_gain");
            Object.DestroyImmediate(trail);
            Object.DestroyImmediate(gain);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("GfUiVfx prefabs written to " + Dir + " and mirrored under Resources/Prefabs/UI/VFX");
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art"))
                AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Placeholder"))
                AssetDatabase.CreateFolder("Assets/Art", "Placeholder");
            if (!AssetDatabase.IsValidFolder(Dir))
                AssetDatabase.CreateFolder("Assets/Art/Placeholder", "VFX");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Prefabs"))
                AssetDatabase.CreateFolder("Assets/Resources", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Prefabs/UI"))
                AssetDatabase.CreateFolder("Assets/Resources/Prefabs", "UI");
            if (!AssetDatabase.IsValidFolder(ResourcesDir))
                AssetDatabase.CreateFolder("Assets/Resources/Prefabs/UI", "VFX");
        }

        static GameObject BuildPlayTrailHit()
        {
            var root = new GameObject("vfx_play_trail_hit", typeof(RectTransform), typeof(UIParticle));
            var uiParticle = root.GetComponent<UIParticle>();
            uiParticle.scale = 10f;

            var trail = CreateParticleChild(root.transform, "Trail", new Color(0.22f, 0.75f, 1f, 0.9f), 24, 0.55f, true);
            var burst = CreateParticleChild(root.transform, "HitBurst", new Color(1f, 0.72f, 0.25f, 1f), 40, 0.45f, false);
            ConfigureTrail(trail);
            ConfigureBurst(burst);
            uiParticle.RefreshParticles();
            return root;
        }

        static GameObject BuildResourceGain()
        {
            var root = new GameObject("vfx_resource_gain", typeof(RectTransform), typeof(UIParticle));
            var uiParticle = root.GetComponent<UIParticle>();
            uiParticle.scale = 10f;
            var spark = CreateParticleChild(root.transform, "Sparks", new Color(0.91f, 0.66f, 0.2f, 1f), 28, 0.7f, false);
            ConfigureResource(spark);
            uiParticle.RefreshParticles();
            return root;
        }

        static ParticleSystem CreateParticleChild(Transform parent, string name, Color color, int max, float lifetime, bool trail)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = true;
            main.duration = lifetime;
            main.startLifetime = lifetime;
            main.startSize = trail ? 6f : 10f;
            main.startColor = color;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = trail ? 0f : 0.15f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(trail ? 12 : 20)) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = trail ? 2f : 8f;

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = grad;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            return ps;
        }

        /// <summary>
        /// Unity requires velocity-over-lifetime X/Y/Z to share one curve mode; a TwoConstants X/Y with the
        /// default Constant Z logs "Particle Velocity curves must all be in the same mode" every Simulate.
        /// Z is a zero curve in the same mode as X (Canvas particles move in the XY plane only).
        /// </summary>
        static void SetVelocity(ParticleSystem.VelocityOverLifetimeModule vel, ParticleSystem.MinMaxCurve x, ParticleSystem.MinMaxCurve y)
        {
            vel.x = x;
            vel.y = y;
            vel.z = x.mode == ParticleSystemCurveMode.TwoConstants
                ? new ParticleSystem.MinMaxCurve(0f, 0f)
                : new ParticleSystem.MinMaxCurve(0f);
        }

        static void ConfigureTrail(ParticleSystem ps)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            SetVelocity(vel, new ParticleSystem.MinMaxCurve(40f), new ParticleSystem.MinMaxCurve(10f));
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        }

        static void ConfigureBurst(ParticleSystem ps)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            SetVelocity(vel, new ParticleSystem.MinMaxCurve(-50f, 50f), new ParticleSystem.MinMaxCurve(-50f, 50f));
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        }

        static void ConfigureResource(ParticleSystem ps)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            SetVelocity(vel, new ParticleSystem.MinMaxCurve(-20f, 20f), new ParticleSystem.MinMaxCurve(30f, 80f));
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        }

        static void SavePrefab(GameObject go, string name)
        {
            string artPath = Path.Combine(Dir, name + ".prefab").Replace('\\', '/');
            string resPath = Path.Combine(ResourcesDir, name + ".prefab").Replace('\\', '/');
            PrefabUtility.SaveAsPrefabAsset(go, artPath);
            PrefabUtility.SaveAsPrefabAsset(go, resPath);
        }
    }
}
