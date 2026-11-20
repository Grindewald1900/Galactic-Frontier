using System;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Unlock;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Deck.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Resolves the live <see cref="IQuestBoard"/> (v2) or a shared <see cref="FakeQuestBoard"/> for editor
    /// preview / UseV2=false. Hosts subscribe via <see cref="Bind"/> so Changed unsubscribes on disable.
    /// </summary>
    internal static class QuestBoardUi
    {
        private static FakeQuestBoard fallback;
        private static readonly QuestCategory[] TabOrder =
        {
            QuestCategory.Main,
            QuestCategory.Production,
            QuestCategory.Gathering,
            QuestCategory.Exploration,
            QuestCategory.Npc
        };

        public static QuestCategory[] Categories => TabOrder;

        public static IQuestBoard Resolve()
        {
            if (DataUtil.Instance != null)
                QuestServiceV2.EnsureLoaded(DataUtil.Instance);
            var live = QuestServiceV2.IsLoaded ? QuestServiceV2.Board : null;
            if (live != null)
                return live;
            Debug.LogWarning("[QUEST_UI] No live quest board is registered; using FakeQuestBoard fallback (editor/test preview only).");
            return fallback ??= new FakeQuestBoard();
        }

        public static void Bind(GameObject host, Action onChanged)
        {
            if (host == null || onChanged == null)
                return;
            var binder = host.GetComponent<QuestBoardBinder>() ?? host.AddComponent<QuestBoardBinder>();
            binder.Hook(onChanged);
        }

        public static bool IsCategoryTabVisible(IQuestBoard board, QuestCategory category)
        {
            if (board == null)
                return category == QuestCategory.Main;
            var view = board.GetCategory(category);
            if (view != null && !view.Visible)
                return false;

            // §5.6: hide locked feature tabs. When unlock state is missing (EditMode / preview), show the tab.
            bool unlocksReady = FeatureUnlockService.State != null;
            switch (category)
            {
                case QuestCategory.Production:
                    return !unlocksReady || FeatureUnlockService.IsFeatureUnlocked("feat_crafting");
                case QuestCategory.Npc:
                    return !unlocksReady || FeatureUnlockService.IsFeatureUnlocked("feat_market");
                case QuestCategory.Exploration:
                    return !unlocksReady || FeatureUnlockService.IsFeatureUnlocked("feat_explore");
                case QuestCategory.Gathering:
                    // Hide until any Gathering card has left Hidden (G-01 appeared).
                    if (view?.Cards != null && view.Cards.Count > 0)
                        return true;
                    if (view?.Claimed != null && view.Claimed.Count > 0)
                        return true;
                    if (view != null && view.Queued > 0)
                        return true;
                    return !unlocksReady && view != null;
                default:
                    return true;
            }
        }

        public static QuestCategory DefaultTab(IQuestBoard board)
        {
            if (board == null)
                return QuestCategory.Main;
            foreach (var cat in TabOrder)
            {
                if (!IsCategoryTabVisible(board, cat))
                    continue;
                var view = board.GetCategory(cat);
                if (view != null && view.Completable > 0)
                    return cat;
            }
            return QuestCategory.Main;
        }

        public static string CategoryLabel(QuestCategory category) => category switch
        {
            QuestCategory.Main => UiText.QuestCategoryMain,
            QuestCategory.Production => UiText.QuestCategoryProduction,
            QuestCategory.Gathering => UiText.QuestCategoryGathering,
            QuestCategory.Exploration => UiText.QuestCategoryExploration,
            QuestCategory.Npc => UiText.QuestCategoryNpc,
            _ => category.ToString()
        };

        public static string PrimaryActionLabel(QuestCardView card)
        {
            if (card == null)
                return UiText.QuestGo;
            if (card.Lifecycle == QuestLifecycle.Completable)
                return UiText.QuestClaim;
            if (card.Lifecycle == QuestLifecycle.Available)
                return UiText.QuestAccept;
            var type = card.Action?.type ?? "";
            if (type == "launchEncounter")
                return UiText.QuestLaunch;
            if (type == "startPrologue")
                return UiText.QuestStartPrologue;
            return UiText.QuestGo;
        }

        public static string ProgressLine(QuestCardView card)
        {
            if (card?.Progress == null || card.Progress.Count == 0)
                return card?.Summary ?? "";
            var parts = new System.Collections.Generic.List<string>(card.Progress.Count);
            foreach (var line in card.Progress)
            {
                if (line == null) continue;
                if (line.IsBool)
                    parts.Add((line.Done ? UiText.QuestBoardLineDone : UiText.QuestBoardLineTodo) + " " + line.Label);
                else
                    parts.Add($"{line.Label} {line.Current:0}/{line.Target:0}");
            }
            return parts.Count == 0 ? card.Summary : string.Join(" · ", parts);
        }

        public static void LaunchEncounter(QuestCardView card, Action<AppScreen> navigate)
        {
            if (card?.Action == null) return;
            var deck = DeckService.GetActiveCombatDeck();
            if (deck == null || deck.MemberCount < 1)
            {
                NexusSnackbar.Show(UiText.SnackbarEmptyDeck);
                navigate?.Invoke(AppScreen.Formation);
                return;
            }
            var start = DeckService.TryStart(deck.deckId, DeckActionType.MainCombat,
                card.Action.regionId, CardListManager.Instance?.cardEntities);
            if (!start.Success) { NexusSnackbar.Show(start); return; }
            var shell = AppShell.Instance;
            if (shell != null)
            {
                var group = shell.GetComponent<CanvasGroup>() ?? shell.gameObject.AddComponent<CanvasGroup>();
                GfUiFeedback.JumpFade(group, fadeOut: true);
            }
            if (!QuestServiceV2.TryLaunchQuestEncounter(card.Id))
                BattleController.LaunchEncounter(card.Action.regionId, card.Action.encounterId);
        }

        private sealed class QuestBoardBinder : MonoBehaviour
        {
            private IQuestBoard board;
            private Action handler;

            public void Hook(Action onChanged)
            {
                Unhook();
                handler = onChanged;
                board = Resolve();
                if (board != null)
                    board.Changed += OnChanged;
            }

            private void OnChanged() => handler?.Invoke();

            private void OnDisable() => Unhook();

            private void OnDestroy() => Unhook();

            private void Unhook()
            {
                if (board != null && handler != null)
                    board.Changed -= OnChanged;
                board = null;
                handler = null;
            }
        }
    }
}

