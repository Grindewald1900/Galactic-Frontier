using Assets.Resources.Scripts.Economy.Domain;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Global UI motion service. Periodically gives every Button that has no motion of its own the shared
    /// <see cref="NexusUiMotion"/> hover / press / glow treatment, and plays page-to-page transitions on the
    /// content host when the active screen changes. Battle VFX and card hover lifts are left alone.
    /// </summary>
    internal sealed class GfUiMotionDirector : MonoBehaviour
    {
        const float ScanIntervalSeconds = 0.5f;

        static GfUiMotionDirector instance;
        float nextScan;
        MotionHandle pageFadeHandle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null)
                return;
            var host = new GameObject("GF UI Motion Director");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<GfUiMotionDirector>();
        }

        void Update()
        {
            if (Time.unscaledTime < nextScan)
                return;
            nextScan = Time.unscaledTime + ScanIntervalSeconds;
            ScanButtons();
        }

        internal static void ScanButtons()
        {
            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var button in buttons)
            {
                if (button == null)
                    continue;
                var go = button.gameObject;
                bool hasMotion = go.GetComponent<NexusUiMotion>() != null;
                bool hasCardLift = go.GetComponent<GfCardHoverLift>() != null;
                bool battleVfx = go.GetComponentInParent<Canvas>() != null
                    && go.GetComponentInParent<Canvas>().name.IndexOf("VFX", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (!GfUiMotionPolicyRules.ShouldAutoAttach(hasMotion, hasCardLift, battleVfx))
                    continue;
                var motion = go.AddComponent<NexusUiMotion>();
                motion.Press = true;
                motion.Hover = true;
            }
        }

        /// <summary>Fade + small rise of the page content when navigating between Nexus pages.</summary>
        public static void PlayPageTransition(RectTransform content)
        {
            if (content == null || !content.gameObject.activeInHierarchy)
                return;
            if (instance == null)
                Bootstrap();
            instance.PlayPage(content);
        }

        void PlayPage(RectTransform content)
        {
            if (pageFadeHandle.IsActive())
                pageFadeHandle.Cancel();

            var group = content.GetComponent<CanvasGroup>();
            if (group == null)
                group = content.gameObject.AddComponent<CanvasGroup>();

            float sec = GfUiMotionPolicy.Seconds(GfUiMotionPolicyRules.PageTransitionSeconds);
            if (sec <= 0f)
            {
                group.alpha = 1f;
                return;
            }

            // Fade only: the content host is stretched, so moving it would expose the backdrop edge.

            group.alpha = 0f;
            pageFadeHandle = LMotion.Create(0f, 1f, sec)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAlpha(group).AddTo(group.gameObject);
        }
    }
}
