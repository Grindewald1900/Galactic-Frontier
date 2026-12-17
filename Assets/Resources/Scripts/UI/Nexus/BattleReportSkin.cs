using Assets.Resources.Scripts.Battle.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Nexus restyle for BattleScene ReportPanel: outcome color, summary box, confirm CTA.
    /// Idempotent — safe to call every time the panel opens.
    /// </summary>
    public static class BattleReportSkin
    {
        const string MarkerName = "Battle Report Skin";

        public static void Apply(GameObject reportPanel, BattleOutcome outcome)
        {
            if (reportPanel == null)
                return;

            EnsureMarker(reportPanel.transform);
            EnsureAboveBattleBars(reportPanel);
            StylePanel(reportPanel);
            StyleTitle(reportPanel, outcome);
            StyleSummaryBox(reportPanel);
            StyleTabs(reportPanel);
            StyleConfirm(reportPanel, outcome);
            PlayOutcomeEnter(reportPanel, outcome);
        }

        static void PlayOutcomeEnter(GameObject reportPanel, BattleOutcome outcome)
        {
            var rt = reportPanel.GetComponent<RectTransform>();
            if (rt == null)
                return;
            var group = reportPanel.GetComponent<CanvasGroup>();
            if (group == null)
                group = reportPanel.AddComponent<CanvasGroup>();
            GfUiMotion.PanelEnter(rt, group);

            var kind = outcome == BattleOutcome.Victory
                ? Economy.Domain.UiFeedbackRules.Kind.QuestComplete
                : Economy.Domain.UiFeedbackRules.Kind.BossWarning;
            var title = reportPanel.transform.Find("ReportTitle");
            if (title != null)
            {
                var rest = title.localScale.sqrMagnitude > 0.001f ? title.localScale : Vector3.one;
                GfUiFeedback.PulseScale(title, kind, rest);
            }
            GfUiVfx.PlayFeedbackBurst(reportPanel.transform, Vector3.zero, kind);
        }

        /// <summary>
        /// Card HP/energy bars sit on nested override-sorting canvases (root + BarSortingOffset, ab74d37), which
        /// draw over anything on the root canvas — including this panel. Give the panel its own canvas above
        /// them (root + ResultPanelSortingOffset) with a raycaster so its buttons stay clickable.
        /// </summary>
        static void EnsureAboveBattleBars(GameObject reportPanel)
        {
            var parent = reportPanel.transform.parent;
            var parentCanvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
            var root = parentCanvas != null ? parentCanvas.rootCanvas : null;
            // Explicit Unity null check: `??` does not see a destroyed/missing component as null.
            var canvas = reportPanel.GetComponent<Canvas>();
            if (canvas == null)
                canvas = reportPanel.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingLayerID = root != null ? root.sortingLayerID : 0;
            canvas.sortingOrder = (root != null ? root.sortingOrder : 0)
                                  + Economy.Domain.CardReadabilityRules.ResultPanelSortingOffset;
            if (reportPanel.GetComponent<GraphicRaycaster>() == null)
                reportPanel.AddComponent<GraphicRaycaster>();
        }

        static void EnsureMarker(Transform root)
        {
            if (root.Find(MarkerName) != null)
                return;
            var go = new GameObject(MarkerName);
            go.transform.SetParent(root, false);
        }

        static void StylePanel(GameObject reportPanel)
        {
            var img = reportPanel.GetComponent<Image>();
            if (img != null)
            {
                // The legacy panel sprite tints the surface brown; draw a flat dark sci-fi surface instead.
                img.sprite = null;
                img.type = Image.Type.Simple;
                // Opaque: the gold Outline quads sit behind the panel and leak through any alpha (brown in linear space).
                img.color = NexusTheme.Surface;
            }

            // Only the ally column is used (enemy charts were never shown): centre it in the panel.
            var player = reportPanel.transform.Find("Player") as RectTransform;
            if (player != null)
            {
                var y = player.anchoredPosition.y;
                player.anchorMin = player.anchorMax = new Vector2(0.5f, player.anchorMin.y);
                player.anchoredPosition = new Vector2(0f, y);
                var playerImage = player.GetComponent<Image>();
                if (playerImage != null)
                {
                    playerImage.sprite = null;
                    playerImage.type = Image.Type.Simple;
                    playerImage.color = NexusTheme.WithAlpha(NexusTheme.Background, 0.6f);
                }
            }

            // Explicit Unity null check: `??` does not see a missing component as null.
            var outline = reportPanel.GetComponent<Outline>();
            if (outline == null)
                outline = reportPanel.AddComponent<Outline>();
            outline.effectColor = NexusTheme.Gold;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = false;
        }

        static void StyleTitle(GameObject reportPanel, BattleOutcome outcome)
        {
            var title = reportPanel.transform.Find("ReportTitle")?.GetComponent<TextMeshProUGUI>();
            if (title == null)
                return;

            GfScaledText.Attach(title, NexusTheme.FontHero * 0.55f);
            title.fontStyle = FontStyles.Bold;
            title.color = outcome switch
            {
                BattleOutcome.Victory => NexusTheme.Green,
                BattleOutcome.Defeat => NexusTheme.Red,
                _ => NexusTheme.Gold
            };
            if (NexusUiFactory.GetRuntimeFont() != null)
                title.font = NexusUiFactory.GetRuntimeFont();
        }

        static void StyleSummaryBox(GameObject reportPanel)
        {
            var sub = reportPanel.transform.Find("Player/SubTotal") as RectTransform;
            if (sub == null)
                return;

            var img = sub.GetComponent<Image>();
            if (img != null)
                img.color = NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.95f);

            var summary = sub.Find("SummaryText")?.GetComponent<TextMeshProUGUI>();
            if (summary != null)
            {
                GfScaledText.Attach(summary, NexusTheme.FontBody);
                summary.color = NexusTheme.Text;
                summary.textWrappingMode = TextWrappingModes.Normal;
                if (NexusUiFactory.GetRuntimeFont() != null)
                    summary.font = NexusUiFactory.GetRuntimeFont();
            }
        }

        static void StyleTabs(GameObject reportPanel)
        {
            foreach (var name in new[] { "DamageTab", "InjuryTab", "HealTab", "DAMAGE", "INJURY", "HEAL" })
            {
                var t = reportPanel.transform.Find(name)
                        ?? FindDeep(reportPanel.transform, name);
                if (t == null) continue;
                var img = t.GetComponent<Image>();
                var label = t.GetComponentInChildren<TextMeshProUGUI>(true);
                if (img != null)
                    img.color = NexusTheme.WithAlpha(NexusTheme.Cyan, 0.18f);
                if (label != null)
                {
                    label.color = NexusTheme.Cyan;
                    GfScaledText.Attach(label, NexusTheme.FontButtonSmall);
                }
            }
        }

        static void StyleConfirm(GameObject reportPanel, BattleOutcome outcome)
        {
            var confirm = reportPanel.transform.Find("ConfirmButton")?.GetComponent<Button>();
            if (confirm == null)
                return;

            var img = confirm.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.type = Image.Type.Simple;
            }

            var label = confirm.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = outcome == BattleOutcome.Victory
                    ? UiText.BattleContinue
                    : UiText.BattleReturn;
                GfScaledText.Attach(label, NexusTheme.FontButton);
                label.fontStyle = FontStyles.Bold;
                if (NexusUiFactory.GetRuntimeFont() != null)
                    label.font = NexusUiFactory.GetRuntimeFont();
            }

            var role = outcome == BattleOutcome.Victory
                ? NexusButtonRole.Confirm
                : NexusButtonRole.Primary;
            NexusButtonStyles.Apply(confirm, img, label, role);

            if (confirm.GetComponent<NexusUiMotion>() == null)
            {
                var motion = confirm.gameObject.AddComponent<NexusUiMotion>();
                motion.Press = true;
                motion.Appear = true;
            }

            var rt = confirm.GetComponent<RectTransform>();
            if (rt != null && rt.sizeDelta.y < NexusTheme.ButtonHeight)
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 280f), NexusTheme.ButtonHeight + 8f);
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var hit = FindDeep(root.GetChild(i), name);
                if (hit != null)
                    return hit;
            }
            return null;
        }
    }
}
