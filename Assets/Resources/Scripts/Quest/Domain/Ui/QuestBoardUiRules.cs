using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>What a quest card's main button does (spec §5.2). UI reads only CanAccept / CanClaim / Action.</summary>
    public enum QuestPrimaryKind { None, Accept, Go, Sortie, StartPrologue, Claim, ClaimBlocked }

    /// <summary>State of a card's track toggle (spec §5.2 / §5.3).</summary>
    public enum QuestTrackKind { Hidden, NeedAccept, Track, Untrack }

    /// <summary>One category tab laid out per spec §5.1: claimable → active → first 3 available → queue hint → claimed.</summary>
    public sealed class QuestBoardLayout
    {
        public QuestCategory Category;
        public readonly List<QuestCardView> Claimable = new List<QuestCardView>();
        public readonly List<QuestCardView> Active = new List<QuestCardView>();
        public readonly List<QuestCardView> Available = new List<QuestCardView>();
        public readonly List<QuestCardView> Claimed = new List<QuestCardView>();
        /// <summary>Hidden-by-queue count for the grey hint strip; 0 hides the strip.</summary>
        public int QueuedHint;
        public bool IsEmpty => Claimable.Count == 0 && Active.Count == 0 && Available.Count == 0;
    }

    /// <summary>
    /// Pure U1 rules for the five-category Missions board (P1 spec §5.1–5.2, §5.4). Everything the board view needs that
    /// is not already on <see cref="QuestCardView"/>: tab order and default tab, section split, the max-3 available cap,
    /// main/track button kinds, progress text values and the repeat counter.
    /// </summary>
    public static class QuestBoardUiRules
    {
        /// <summary>Available cards shown per category before the rest wait in the queue (spec §5.1 / canvas: max 3).</summary>
        public const int MaxAvailableShown = 3;

        public const string ActionLaunchEncounter = "launchEncounter";
        public const string ActionStartPrologue = "startPrologue";

        /// <summary>Fixed tab order: 主线 · 生产 · 采集 · 探索 · NPC.</summary>
        public static readonly QuestCategory[] TabOrder =
        {
            QuestCategory.Main, QuestCategory.Production, QuestCategory.Gathering,
            QuestCategory.Exploration, QuestCategory.Npc
        };

        /// <summary>Visible tabs in <see cref="TabOrder"/>; hidden (feature-locked) categories are skipped, never shown as placeholders.</summary>
        public static List<QuestCategory> VisibleTabs(Func<QuestCategory, QuestCategoryView> getView)
        {
            var list = new List<QuestCategory>();
            if (getView == null) return list;
            foreach (var c in TabOrder)
            {
                var v = getView(c);
                if (v != null && v.Visible) list.Add(c);
            }
            return list;
        }

        /// <summary>
        /// Remembered tab when it is still visible; otherwise the first visible tab with something to claim; otherwise 主线
        /// (or the first visible tab when 主线 itself is hidden).
        /// </summary>
        public static QuestCategory DefaultTab(Func<QuestCategory, QuestCategoryView> getView, QuestCategory? remembered)
        {
            var visible = VisibleTabs(getView);
            if (visible.Count == 0) return QuestCategory.Main;
            if (remembered.HasValue && visible.Contains(remembered.Value)) return remembered.Value;
            foreach (var c in visible)
            {
                var v = getView(c);
                if (v != null && v.Completable > 0) return c;
            }
            return visible.Contains(QuestCategory.Main) ? QuestCategory.Main : visible[0];
        }

        /// <summary>Split a category into the §5.1 sections. Available beyond <see cref="MaxAvailableShown"/> joins the queue hint.</summary>
        public static QuestBoardLayout Layout(QuestCategoryView view)
        {
            var layout = new QuestBoardLayout();
            if (view == null) return layout;
            layout.Category = view.Category;
            int overflow = 0;
            if (view.Cards != null)
            {
                foreach (var card in view.Cards)
                {
                    if (card == null) continue;
                    switch (card.Lifecycle)
                    {
                        case QuestLifecycle.Completable: layout.Claimable.Add(card); break;
                        case QuestLifecycle.Active: layout.Active.Add(card); break;
                        case QuestLifecycle.Available:
                            if (layout.Available.Count < MaxAvailableShown) layout.Available.Add(card);
                            else overflow++;
                            break;
                        case QuestLifecycle.Claimed: layout.Claimed.Add(card); break;
                    }
                }
            }
            if (view.Claimed != null)
                foreach (var card in view.Claimed)
                    if (card != null && !layout.Claimed.Contains(card) && !card.Repeatable)
                        layout.Claimed.Add(card);
            layout.QueuedHint = Math.Max(0, view.Queued) + overflow;
            return layout;
        }

        /// <summary>Main button per lifecycle and <c>action.type</c> (spec §5.2 table).</summary>
        public static QuestPrimaryKind Primary(QuestCardView card)
        {
            if (card == null) return QuestPrimaryKind.None;
            switch (card.Lifecycle)
            {
                case QuestLifecycle.Available:
                    return card.CanAccept ? QuestPrimaryKind.Accept : QuestPrimaryKind.None;
                case QuestLifecycle.Active:
                    string type = card.Action?.type ?? "";
                    if (type == ActionLaunchEncounter && HasEncounter(card)) return QuestPrimaryKind.Sortie;
                    if (type == ActionStartPrologue) return QuestPrimaryKind.StartPrologue;
                    return QuestPrimaryKind.Go;
                case QuestLifecycle.Completable:
                    return card.CanClaim ? QuestPrimaryKind.Claim : QuestPrimaryKind.ClaimBlocked;
                default:
                    return QuestPrimaryKind.None;
            }
        }

        /// <summary>A sortie card goes straight to battle, so it needs both ids.</summary>
        public static bool HasEncounter(QuestCardView card) =>
            card?.Action != null && !string.IsNullOrEmpty(card.Action.regionId) && !string.IsNullOrEmpty(card.Action.encounterId);

        /// <summary>Track toggle: greyed on Available ("接取后可追踪"), live on Active / Completable when the board allows it.</summary>
        public static QuestTrackKind Track(QuestCardView card)
        {
            if (card == null) return QuestTrackKind.Hidden;
            switch (card.Lifecycle)
            {
                case QuestLifecycle.Available:
                    return QuestTrackKind.NeedAccept;
                case QuestLifecycle.Active:
                case QuestLifecycle.Completable:
                    if (card.IsTracked) return QuestTrackKind.Untrack;
                    return card.CanTrack ? QuestTrackKind.Track : QuestTrackKind.Hidden;
                default:
                    return QuestTrackKind.Hidden;
            }
        }

        /// <summary>"新" corner badge while unseen (any live state; claimed cards never show it).</summary>
        public static bool ShowNewBadge(QuestCardView card) =>
            card != null && card.IsNew && card.Lifecycle != QuestLifecycle.Claimed && card.Lifecycle != QuestLifecycle.Hidden;

        /// <summary>Repeatable cards show "第 k 次" where k is the run in progress (claims so far + 1); 0 = not repeatable.</summary>
        public static int RepeatRun(QuestCardView card) =>
            card != null && card.Repeatable ? Math.Max(0, card.ClaimCount) + 1 : 0;

        /// <summary>Progress bar only for Active / Completable; Available shows the goal text only (spec §5.2).</summary>
        public static bool ShowProgress(QuestCardView card) =>
            card != null && (card.Lifecycle == QuestLifecycle.Active || card.Lifecycle == QuestLifecycle.Completable);

        /// <summary>Numeric line value shown as "当前 / N": current is clamped to <c>min(lhs, N)</c> (spec §5.4).</summary>
        public static double ShownCurrent(QuestProgressLine line)
        {
            if (line == null) return 0;
            if (line.Target <= 0) return Math.Max(0, line.Current);
            return Math.Max(0, Math.Min(line.Current, line.Target));
        }

        public static bool LineDone(QuestProgressLine line)
        {
            if (line == null) return false;
            if (line.IsBool) return line.Done;
            return line.Done || (line.Target > 0 && line.Current >= line.Target);
        }

        /// <summary>Bar fill 0–1: mean of line completion; Completable is always full.</summary>
        public static float ProgressFill(QuestCardView card)
        {
            if (card == null) return 0f;
            if (card.Lifecycle == QuestLifecycle.Completable || card.Lifecycle == QuestLifecycle.Claimed) return 1f;
            if (card.Progress == null || card.Progress.Count == 0) return 0f;
            double sum = 0;
            int n = 0;
            foreach (var line in card.Progress)
            {
                if (line == null) continue;
                n++;
                if (line.IsBool) sum += line.Done ? 1 : 0;
                else if (line.Target > 0) sum += ShownCurrent(line) / line.Target;
                else sum += line.Done ? 1 : 0;
            }
            return n == 0 ? 0f : (float)Math.Max(0, Math.Min(1, sum / n));
        }

        /// <summary>True when a command failed because 3 quests are already tracked (board message is the shared constant).</summary>
        public static bool IsTrackFull(QuestCommandResult result) =>
            result != null && !result.Success && result.Message == QuestTrackingRules.TrackFullMessage;

        /// <summary>
        /// Player-facing text for a failed track command: the localized <paramref name="trackFullText"/> when the
        /// list is full (the English domain constant is for detection only), else the board message.
        /// </summary>
        public static string TrackFailureText(QuestCommandResult result, string trackFullText)
        {
            if (result == null || result.Success)
                return "";
            return IsTrackFull(result) ? trackFullText ?? "" : result.Message ?? "";
        }
    }
}
