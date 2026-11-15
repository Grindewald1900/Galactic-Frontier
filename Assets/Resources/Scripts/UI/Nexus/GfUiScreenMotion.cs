using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Shared panel/list entrance helpers for Nexus screens (feel-pass).
    /// </summary>
    public static class GfUiScreenMotion
    {
        public static void PlayPanelEnter(Transform root)
        {
            if (root == null)
                return;
            var rt = root as RectTransform ?? root.GetComponent<RectTransform>();
            if (rt == null)
                return;
            var group = root.GetComponent<CanvasGroup>();
            if (group == null)
                group = root.gameObject.AddComponent<CanvasGroup>();
            GfUiMotion.PanelEnter(rt, group);
        }

        public static void StaggerChildren(Transform parent, int max = 24)
        {
            if (parent == null)
                return;
            int n = 0;
            for (int i = 0; i < parent.childCount && n < max; i++)
            {
                var child = parent.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf)
                    continue;
                var group = child.GetComponent<CanvasGroup>();
                if (group == null)
                    group = child.gameObject.AddComponent<CanvasGroup>();
                GfUiFeedback.ListItemEnter(child, n, group);
                n++;
            }
        }

        public static void PulseAvailable(Transform target)
        {
            if (target == null)
                return;
            var rest = target.localScale.sqrMagnitude > 0.001f ? target.localScale : Vector3.one;
            GfUiFeedback.BranchPulse(target, rest);
        }

        public static void UnlockPop(Transform target)
        {
            if (target == null)
                return;
            var rest = Vector3.one;
            GfUiFeedback.NodeUnlock(target, rest);
        }
    }
}
