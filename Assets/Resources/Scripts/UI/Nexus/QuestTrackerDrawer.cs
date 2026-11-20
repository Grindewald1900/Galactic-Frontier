using System.Collections.Generic;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.ChapterQuest;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>P1 U2 right-edge tracker: max 3 rows from <see cref="IQuestBoard.GetTracked"/> (§5.3).</summary>
    internal sealed class QuestTrackerDrawer
    {
        private Transform host;
        private RectTransform panel;
        private Transform content;
        private bool open;
        private bool quietBoard;
        private System.Action<AppScreen> navigate;

        public bool IsOpen => open;

        public void Attach(Transform chromeRoot, System.Action<AppScreen> navigate)
        {
            this.navigate = navigate;
            host = chromeRoot;
            BuildShell();
            SetOpen(false);
            if (panel != null)
            {
                QuestBoardUi.Bind(panel.gameObject, () =>
                {
                    if (quietBoard || !open)
                        return;
                    Rebuild();
                });
            }
        }

        public void Toggle() => SetOpen(!open);

        public void SetOpen(bool value)
        {
            open = value;
            if (panel != null)
                panel.gameObject.SetActive(open);
            if (open)
                Rebuild();
        }

        public void Rebuild()
        {
            if (content == null) return;
            quietBoard = true;
            try
            {
                RebuildInner();
            }
            finally
            {
                quietBoard = false;
            }
        }

        private void RebuildInner()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(content.GetChild(i).gameObject);

            if (DataUtil.Instance != null)
            {
                DeckService.EnsureLoaded(DataUtil.Instance, CardListManager.Instance?.cardEntities);
                WorldService.EnsureLoaded(DataUtil.Instance);
                QuestService.EnsureLoaded(DataUtil.Instance);
            }

            var board = QuestBoardUi.Resolve();
            board.RefreshAll();

            float y = 8f;
            NexusUiFactory.CreateText(
                content, "Title", UiText.QuestTrackerTitle,
                new Vector2(12f, y), new Vector2(320f, 24f), 14f, NexusTheme.Gold,
                TextAlignmentOptions.Left, FontStyles.Bold);
            y += 32f;

            var tracked = board.GetTracked() ?? (IReadOnlyList<QuestCardView>)System.Array.Empty<QuestCardView>();
            if (tracked.Count == 0)
            {
                NexusUiFactory.CreateText(
                    content, "Empty", UiText.QuestTrackerHint,
                    new Vector2(12f, y), new Vector2(320f, 48f), 11f, NexusTheme.MutedText);
                y += 56f;
            }
            else
            {
                int shown = 0;
                foreach (var card in tracked)
                {
                    if (card == null || shown >= QuestTrackingRules.MaxTracked)
                        continue;
                    DrawRow(board, card, ref y);
                    shown++;
                }
            }

            panel.sizeDelta = new Vector2(360f, Mathf.Min(720f, y + 16f));
        }

        private void DrawRow(IQuestBoard board, QuestCardView card, ref float y)
        {
            int progressCount = card.Progress != null ? card.Progress.Count : 0;
            float height = progressCount > 1 ? Mathf.Max(92f, 72f + progressCount * 16f) : 92f;
            var catColor = NexusTheme.QuestCategoryColor(card.Category);
            NexusUiFactory.CreateBox(
                content, "Q_" + card.Id,
                new Vector2(8f, y), new Vector2(344f, height),
                NexusTheme.SurfaceRaised, NexusTheme.BorderSoft);

            // Category colour bar on the left edge.
            var barGo = new GameObject("CatBar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(content, false);
            var barRt = (RectTransform)barGo.transform;
            barRt.anchorMin = barRt.anchorMax = new Vector2(0f, 1f);
            barRt.pivot = new Vector2(0f, 1f);
            barRt.anchoredPosition = new Vector2(8f, -y);
            barRt.sizeDelta = new Vector2(4f, height);
            barGo.GetComponent<Image>().color = catColor;
            barGo.GetComponent<Image>().raycastTarget = false;

            NexusUiFactory.CreateText(
                content, "QT_" + card.Id, card.Title,
                new Vector2(20f, y + 8f), new Vector2(300f, 20f), 12f, NexusTheme.Text,
                TextAlignmentOptions.Left, FontStyles.Bold);

            QuestBoardUi.DrawProgressRows(
                content, card,
                new Vector2(20f, y + 30f), 300f,
                10f, NexusTheme.DimText, 16f);

            string bodyId = QuestTrackingRules.ResolveMapBodyId(card.Pin);
            bool onMap = !string.IsNullOrEmpty(bodyId) && GridService.IsBodyOnMap(bodyId);
            if (!onMap && card.Pin != null && !string.IsNullOrEmpty(card.Pin.kind))
            {
                float pinY = y + 30f + Mathf.Max(1, progressCount) * 16f;
                NexusUiFactory.CreateText(
                    content, "QP_pin_" + card.Id, UiText.QuestPinOffMap,
                    new Vector2(20f, pinY), new Vector2(300f, 16f), 10f, NexusTheme.DimText);
            }

            float btnY = y + height - 36f;
            string label = QuestBoardUi.PrimaryActionLabel(card);
            NexusUiFactory.CreateButton(
                content, "QA_" + card.Id, label,
                new Vector2(20f, btnY), new Vector2(120f, 28f),
                () => RunAction(board, card),
                NexusTheme.WithAlpha(catColor, 0.2f), catColor, 11f);

            NexusUiFactory.CreateButton(
                content, "QU_" + card.Id, UiText.QuestUntrack,
                new Vector2(150f, btnY), new Vector2(120f, 28f),
                () =>
                {
                    board.SetTracked(card.Id, false);
                    Rebuild();
                },
                NexusTheme.WithAlpha(NexusTheme.Surface, 0.8f), NexusTheme.DimText, 11f);

            y += height + 8f;
        }

        private void RunAction(IQuestBoard board, QuestCardView card)
        {
            if (card == null) return;
            if (card.Lifecycle == QuestLifecycle.Completable && card.CanClaim)
            {
                var r = board.TryClaim(card.Id);
                if (r.Success)
                    NexusSnackbar.Show(UiText.MissionsClaimed(card.Title));
                else if (!string.IsNullOrEmpty(r.Message))
                    NexusSnackbar.Show(r.Message);
                Rebuild();
                return;
            }

            var type = card.Action?.type ?? "";
            if (type == "startPrologue")
            {
                SetOpen(false);
                ChapterQuestService.StartPrologueBattle();
                return;
            }
            if (type == "launchEncounter")
            {
                NexusDialog.Show(
                    UiText.QuestLaunch,
                    card.Title,
                    UiText.QuestLaunch,
                    () =>
                    {
                        SetOpen(false);
                        if (!QuestServiceV2.TryLaunchQuestEncounter(card.Id))
                            NexusSnackbar.Show(UiText.SnackbarRegionUnavailable);
                    },
                    UiText.Back);
                return;
            }

            SetOpen(false);
            navigate?.Invoke(AppScreen.Battle);
        }

        private void BuildShell()
        {
            var canvas = host.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            var root = new GameObject("Quest Tracker", typeof(RectTransform));
            root.transform.SetParent(host, false);
            panel = root.GetComponent<RectTransform>();
            panel.anchorMin = new Vector2(1f, 0.5f);
            panel.anchorMax = new Vector2(1f, 0.5f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.anchoredPosition = new Vector2(-8f, 0f);
            panel.sizeDelta = new Vector2(360f, 520f);

            NexusUiFactory.CreateBox(
                root.transform, "Bg", Vector2.zero, panel.sizeDelta,
                NexusTheme.SurfaceRaised, NexusTheme.Border);

            NexusUiFactory.CreateButton(
                root.transform, "Close", "×",
                new Vector2(320f, 8f), new Vector2(32f, 28f),
                () => SetOpen(false),
                NexusTheme.Surface, NexusTheme.MutedText, 18f);

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(root.transform, false);
            content = contentGo.transform;
            var contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.offsetMin = new Vector2(0f, 0f);
            contentRect.offsetMax = new Vector2(0f, -44f);
        }
    }
}
