using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.ChapterQuest;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Ui;
using Assets.Resources.Scripts.Unlock;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Battle;
using Assets.Scripts.Utils;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Deck.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Resolves the live <see cref="IQuestBoard"/> (v2) or a shared <see cref="FakeQuestBoard"/> for editor
    /// preview / UseV2=false. Hosts subscribe via <see cref="Bind"/> so Changed unsubscribes on disable.
    /// </summary>
    internal static class QuestBoardUi
    {
        private static FakeQuestBoard fallback;
        private static bool displayWired;
        private static Sprite lucideCheck;
        private static Sprite lucideCircle;
        private static Sprite lucideChevronRight;
        private static readonly QuestCategory[] TabOrder =
        {
            QuestCategory.Main,
            QuestCategory.Production,
            QuestCategory.Gathering,
            QuestCategory.Exploration,
            QuestCategory.Npc
        };

        /// <summary>Applies the shared claim decision: success opens RewardPopup, failure remains a snackbar.</summary>
        public static void ShowClaimFeedback(QuestCommandResult result, QuestCardView card)
        {
            var feedback = QuestClaimFeedbackRules.Build(result, card);
            if (!feedback.ShowRewardPopup)
            {
                if (!string.IsNullOrEmpty(feedback.SnackbarText))
                    NexusSnackbar.Show(feedback.SnackbarText);
                return;
            }

            var lines = new List<RewardPopup.Line>();
            foreach (var reward in feedback.RewardLines)
            {
                if (reward == null) continue;
                lines.Add(new RewardPopup.Line
                {
                    DefId = reward.ItemDefId,
                    IconKey = reward.Kind == QuestRewardIconKind.Item ? "" : reward.IconKey,
                    FallbackName = RewardFallbackName(reward.Kind),
                    Quantity = reward.Quantity,
                    Quality = reward.Quality,
                    UseCountGlyph = true
                });
            }
            RewardPopup.Show(UiText.RewardTitle, lines);
        }

        private static string RewardFallbackName(QuestRewardIconKind kind) => kind switch
        {
            QuestRewardIconKind.Credits => UiText.CreditsName,
            QuestRewardIconKind.Xp => UiText.CommanderXpLabel,
            _ => UiText.RewardTitle
        };

        public static QuestCategory[] Categories => TabOrder;

        private static void EnsureDisplayWired()
        {
            if (displayWired) return;
            displayWired = true;
            QuestProgressDisplay.Wire(LocalizationUtil.T, LocalizationUtil.Get);
        }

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

        public static string FormatProgressText(QuestProgressLine line)
        {
            EnsureDisplayWired();
            return QuestProgressText.Format(
                line,
                LocalizationUtil.Get,
                QuestProgressDisplay.ResolveForUi,
                message => Debug.LogWarning(message));
        }

        public static string ProgressLine(QuestCardView card)
        {
            if (card?.Progress == null || card.Progress.Count == 0)
                return card?.Summary ?? "";
            var parts = new List<string>(card.Progress.Count);
            foreach (var line in card.Progress)
            {
                if (line == null) continue;
                parts.Add(FormatProgressText(line));
            }
            return parts.Count == 0 ? card.Summary : string.Join(" · ", parts);
        }

        /// <summary>Per-goal progress rows for uGUI icon+label layouts (Missions / Tracker).</summary>
        public static void DrawProgressRows(
            Transform parent,
            QuestCardView card,
            Vector2 start,
            float labelWidth,
            float fontSize,
            Color textColor,
            float rowStep = 18f)
        {
            if (parent == null) return;
            EnsureDisplayWired();
            if (card?.Progress == null || card.Progress.Count == 0)
            {
                string summary = card?.Summary ?? "";
                if (!string.IsNullOrEmpty(summary))
                {
                    DrawProgressIcon(parent, "PI_summary", false, start);
                    NexusUiFactory.CreateText(
                        parent, "PL_summary", summary,
                        new Vector2(start.x + 22f, start.y), new Vector2(labelWidth, rowStep),
                        fontSize, textColor);
                }
                return;
            }

            float y = start.y;
            int i = 0;
            foreach (var line in card.Progress)
            {
                if (line == null) continue;
                string text = FormatProgressText(line);
                DrawProgressIcon(parent, "PI_" + card.Id + "_" + i, line.Done, new Vector2(start.x, y));
                NexusUiFactory.CreateText(
                    parent, "PL_" + card.Id + "_" + i, text,
                    new Vector2(start.x + 22f, y), new Vector2(labelWidth, rowStep),
                    fontSize, textColor);
                y += rowStep;
                i++;
            }
        }

        private static void DrawProgressIcon(Transform parent, string name, bool done, Vector2 position)
        {
            var sprite = done ? LoadLucide("check") : LoadLucide("circle");
            var color = done ? NexusTheme.Green : NexusTheme.DimText;
            if (sprite != null)
            {
                NexusUiFactory.CreateIcon(parent, name, sprite, position, new Vector2(16f, 16f), color);
                return;
            }
            NexusUiFactory.CreateText(
                parent, name, done ? "✓" : "○",
                position, new Vector2(16f, 16f), 12f, color);
        }

        private static Sprite LoadLucide(string name)
        {
            if (name == "check" && lucideCheck != null) return lucideCheck;
            if (name == "circle" && lucideCircle != null) return lucideCircle;
            if (name == "chevron-right" && lucideChevronRight != null) return lucideChevronRight;
            var sprites = UnityEngine.Resources.LoadAll<Sprite>("UI/Icons/Lucide/" + name);
            Sprite sprite = sprites != null && sprites.Length > 0 ? sprites[0] : null;
            if (name == "check") lucideCheck = sprite;
            if (name == "circle") lucideCircle = sprite;
            if (name == "chevron-right") lucideChevronRight = sprite;
            return sprite;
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

        /// <summary>
        /// Shared jump after track (50a120c): launchEncounter / startPrologue / else Battle.
        /// Does not change <see cref="LaunchEncounter"/> empty-deck rules.
        /// </summary>
        public static void GoToQuest(QuestCardView card, Action<AppScreen> navigate)
        {
            if (card == null) return;
            var type = card.Action?.type ?? "";
            if (type == "startPrologue")
            {
                ChapterQuestService.StartPrologueBattle();
                return;
            }
            if (type == "launchEncounter")
            {
                NexusDialog.Show(
                    UiText.QuestLaunch,
                    card.Title,
                    UiText.QuestLaunch,
                    () => LaunchEncounter(card, navigate),
                    UiText.Back);
                return;
            }

            navigate?.Invoke(AppScreen.Battle);
        }

        /// <summary>
        /// Ensure quest is tracked (no untrack), then <see cref="GoToQuest"/>. Available shows
        /// after-accept hint. Full track list shows <see cref="UiText.QuestTrackFull"/>.
        /// </summary>
        public static void TrackAndGo(IQuestBoard board, QuestCardView card, Action<AppScreen> navigate)
        {
            if (card == null) return;
            if (card.Lifecycle == QuestLifecycle.Available)
            {
                NexusSnackbar.Show(UiText.QuestTrackAfterAccept);
                return;
            }

            if (!card.IsTracked)
            {
                var r = board?.SetTracked(card.Id, true) ?? QuestCommandResult.Fail("No board");
                if (!r.Success)
                {
                    NexusSnackbar.Show(QuestBoardUiRules.TrackFailureText(r, UiText.QuestTrackFull));
                    return;
                }
            }

            GoToQuest(card, navigate);
        }

        /// <summary>
        /// One row: "奖励" label, then icon + "×N" per reward (capped to <paramref name="width"/>).
        /// Returns false and draws nothing when the card grants no visible reward.
        /// </summary>
        public static bool DrawRewardRow(
            Transform parent,
            QuestCardView card,
            Vector2 position,
            float width,
            float fontSize,
            Color labelColor,
            Color countColor,
            string namePrefix = "")
        {
            var chips = QuestRewardDisplayRules.Build(card?.Rewards);
            if (chips.Count == 0)
                return false;

            float h = Mathf.Ceil(fontSize + 10f);
            float right = position.x + width;
            float labelW = Mathf.Ceil(fontSize * 3.2f);
            NexusUiFactory.CreateText(
                parent, namePrefix + "RewardsLabel", UiText.QuestRewardsLabel,
                position, new Vector2(labelW, h), fontSize, labelColor,
                TMPro.TextAlignmentOptions.Left, TMPro.FontStyles.Bold);

            float x = position.x + labelW;
            for (int i = 0; i < chips.Count; i++)
            {
                var chip = chips[i];
                float countW = Mathf.Ceil(8f + chip.CountText.Length * fontSize * 0.62f);
                if (x + h + 4f + countW > right)
                    break;
                var icon = NexusUiFactory.CreateIcon(
                    parent, namePrefix + "RewardIcon_" + i, RewardSprite(chip),
                    new Vector2(x, position.y), new Vector2(h, h), Color.white);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                x += h + 4f;
                NexusUiFactory.CreateText(
                    parent, namePrefix + "RewardCount_" + i, chip.CountText,
                    new Vector2(x, position.y), new Vector2(countW, h), fontSize, countColor,
                    TMPro.TextAlignmentOptions.Left, TMPro.FontStyles.Bold);
                x += countW + 10f;
            }
            return true;
        }

        /// <summary>Item art for item rewards; placeholder icon for credits / xp / unknown.</summary>
        public static Sprite RewardSprite(QuestRewardChip chip)
        {
            if (chip == null)
                return PlaceholderIcons.Load(QuestRewardDisplayRules.UnknownIconKey);
            if (chip.Kind == QuestRewardIconKind.Item && !string.IsNullOrEmpty(chip.ItemDefId))
            {
                var def = Economy.Domain.ItemCatalog.Get(chip.ItemDefId);
                var sprite = PlaceholderIcons.ItemSprite(Economy.ItemFactory.ResolveIcon(def?.icon));
                if (sprite != null)
                    return sprite;
            }
            return PlaceholderIcons.Load(chip.IconKey)
                ?? PlaceholderIcons.Load(QuestRewardDisplayRules.UnknownIconKey);
        }

        /// <summary>
        /// Draw Lucide chevron-right rotated about its center: down when collapsed, up when expanded.
        /// </summary>
        public static Image DrawExpandChevron(Transform parent, string name, Vector2 position, bool expanded)
        {
            var sprite = LoadLucide("chevron-right");
            Image icon;
            if (sprite != null)
            {
                icon = NexusUiFactory.CreateIcon(
                    parent, name, sprite, position, new Vector2(20f, 20f), NexusTheme.Cyan);
            }
            else
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var fallbackRt = go.GetComponent<RectTransform>();
                fallbackRt.sizeDelta = new Vector2(20f, 20f);
                icon = go.GetComponent<Image>();
                icon.color = NexusTheme.Cyan;
            }

            // CreateIcon uses a top-left pivot; rotate about the center or the glyph swings out of the hit box.
            var rt = icon.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(20f, 20f);
            icon.raycastTarget = false;
            // chevron-right: Unity Z+ is CCW, so -90° points down (collapsed), +90° points up (expanded).
            rt.localEulerAngles = new Vector3(0f, 0f, QuestListItemUiRules.ExpandChevronZDegrees(expanded));
            return icon;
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

