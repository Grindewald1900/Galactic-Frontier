using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain.Cond;

namespace Assets.Resources.Scripts.Quest.Domain
{
    public static class QuestBoardRules
    {
        public const int MaxVisibleAvailable = 3;
        public static int MaxTracked => QuestTrackingRules.MaxTracked;
        public static string TrackFullMessage => QuestTrackingRules.TrackFullMessage;

        public static void Refresh(QuestCatalogFileV2 file, QuestStateV2 state, CondEvalContext context, long nowUtc = 0)
        {
            if (file?.quests == null || state == null) return;
            context = context ?? new CondEvalContext();
            context.State = state;
            if (state.records == null) state.records = new List<QuestRecord>();
            if (state.unseenIds == null) state.unseenIds = new List<string>();
            if (state.trackedIds == null) state.trackedIds = new List<string>();
            if (state.flags == null) state.flags = new QuestFlags();

            foreach (var def in file.quests)
            {
                if (def == null || !QuestCatalogValidatorV2.IsP1Pooled(def)) continue;
                var record = EnsureRecord(state, def.id);
                var status = (QuestLifecycle)record.status;
                context.CurrentQuestId = def.id;

                if (status == QuestLifecycle.Claimed && !IsRepeatable(def))
                    continue;

                if (status == QuestLifecycle.Hidden)
                {
                    if (nowUtc < record.cooldownUntilUtc) continue;
                    if (EvalBool(def.trigger, context))
                    {
                        record.status = (int)QuestLifecycle.Available;
                        record.unlockSeq = ++state.nextSeq;
                        AddUnseen(state, def.id);
                        status = QuestLifecycle.Available;
                    }
                    else continue;
                }

                if (status == QuestLifecycle.Available && def.autoAccept)
                {
                    record.status = (int)QuestLifecycle.Active;
                    status = QuestLifecycle.Active;
                }

                if (status == QuestLifecycle.Active)
                {
                    if (EvalBool(def.goal, context))
                    {
                        record.status = (int)QuestLifecycle.Completable;
                        AddUnseen(state, def.id);
                    }
                    continue;
                }

                if (status == QuestLifecycle.Completable && QuestCatalogValidatorV2.IsGoalVolatile(def) && !EvalBool(def.goal, context))
                    record.status = (int)QuestLifecycle.Active;
            }

            PruneTracked(file, state);
        }

        public static QuestCommandResult TryAccept(QuestCatalogFileV2 file, QuestStateV2 state, string id)
        {
            var record = FindRecord(state, id);
            if (record == null || (QuestLifecycle)record.status != QuestLifecycle.Available)
                return QuestCommandResult.Fail("Quest is not available.");
            var def = FindDef(file, id);
            if (def == null || !QuestCatalogValidatorV2.IsP1Pooled(def))
                return QuestCommandResult.Fail("Quest is not available.");
            record.status = (int)QuestLifecycle.Active;
            return QuestCommandResult.Ok();
        }

        public static QuestCommandResult TryClaim(QuestCatalogFileV2 file, QuestStateV2 state, CondEvalContext context, string id, long nowUtc = 0)
        {
            var def = FindDef(file, id);
            var record = FindRecord(state, id);
            if (def == null || record == null)
                return QuestCommandResult.Fail("Quest is not completable.");
            context = context ?? new CondEvalContext();
            context.State = state;
            context.CurrentQuestId = id;
            if ((QuestLifecycle)record.status != QuestLifecycle.Completable)
                return QuestCommandResult.Fail("Quest is not completable.");
            if (!EvalBool(def.goal, context))
                return QuestCommandResult.Fail("Quest is not completable.");
            if (def.turnIn != null && context.World != null)
            {
                foreach (var need in def.turnIn)
                {
                    if (need == null || string.IsNullOrEmpty(need.itemDefId)) continue;
                    if (context.World.ItemCount(need.itemDefId) < need.quantity)
                        return QuestCommandResult.Fail("Missing turn-in items.");
                }
            }

            record.claimCount++;
            if (def.unlockEffects != null)
            {
                if (state.legacyClaimedIds == null) state.legacyClaimedIds = new List<string>();
                if (state.legacyGateIds == null) state.legacyGateIds = new List<string>();
                if (record.grantedLegacyIds == null) record.grantedLegacyIds = new List<string>();
                foreach (var effect in def.unlockEffects)
                {
                    if (effect == null || string.IsNullOrEmpty(effect.id)) continue;
                    if (effect.type == "legacyClaim") AddUnique(state.legacyClaimedIds, effect.id);
                    if (effect.type == "legacyGate") AddUnique(state.legacyGateIds, effect.id);
                    AddUnique(record.grantedLegacyIds, effect.id);
                }
            }

            if (IsRepeatable(def))
            {
                if (record.counters != null) record.counters.Clear();
                record.cooldownUntilUtc = nowUtc + Math.Max(0, def.cooldownSeconds);
                record.status = (int)QuestLifecycle.Hidden;
            }
            else
            {
                record.status = (int)QuestLifecycle.Claimed;
                if (state.trackedIds != null) state.trackedIds.Remove(id);
            }
            return QuestCommandResult.Ok();
        }

        public static QuestCommandResult SetTracked(QuestCatalogFileV2 file, QuestStateV2 state, string id, bool on)
        {
            if (state.trackedIds == null) state.trackedIds = new List<string>();
            var def = FindDef(file, id);
            var record = FindRecord(state, id);
            if (def == null || record == null || !CanTrack(def, (QuestLifecycle)record.status))
                return QuestCommandResult.Fail("Quest cannot be tracked.");
            if (on)
            {
                if (state.trackedIds.Contains(id)) return QuestCommandResult.Ok();
                if (state.trackedIds.Count >= MaxTracked)
                    return QuestCommandResult.Fail(TrackFullMessage);
                state.trackedIds.Add(id);
            }
            else
            {
                state.trackedIds.Remove(id);
            }
            return QuestCommandResult.Ok();
        }

        public static bool PruneTracked(QuestCatalogFileV2 file, QuestStateV2 state)
        {
            if (state?.trackedIds == null) return false;
            bool changed = false;
            for (int i = state.trackedIds.Count - 1; i >= 0; i--)
            {
                string id = state.trackedIds[i];
                var def = FindDef(file, id);
                var record = FindRecord(state, id);
                var status = record == null ? QuestLifecycle.Hidden : (QuestLifecycle)record.status;
                if (def == null || !CanTrack(def, status))
                {
                    state.trackedIds.RemoveAt(i);
                    changed = true;
                }
            }
            while (state.trackedIds.Count > MaxTracked)
            {
                state.trackedIds.RemoveAt(state.trackedIds.Count - 1);
                changed = true;
            }
            return changed;
        }

        public static void MarkCategorySeen(QuestCatalogFileV2 file, QuestStateV2 state, QuestCategory category)
        {
            if (state?.unseenIds == null || file?.quests == null) return;
            var visible = new HashSet<string>(StringComparer.Ordinal);
            var view = GetCategory(file, state, null, category);
            if (view.Cards != null)
                foreach (var card in view.Cards) visible.Add(card.Id);
            for (int i = state.unseenIds.Count - 1; i >= 0; i--)
            {
                var def = FindDef(file, state.unseenIds[i]);
                if (def != null && def.Category == category && visible.Contains(def.id))
                    state.unseenIds.RemoveAt(i);
            }
        }

        public static QuestCategoryView GetCategory(QuestCatalogFileV2 file, QuestStateV2 state, CondEvalContext context, QuestCategory category)
        {
            return GetCategory(file, state, context, category, QuestCatalogValidatorV2.BuildOnMainSpine(file));
        }

        public static QuestCategoryView GetCategory(QuestCatalogFileV2 file, QuestStateV2 state, CondEvalContext context, QuestCategory category, ICollection<string> onMainSpine)
        {
            context = context ?? new CondEvalContext { State = state };
            context.State = state ?? context.State;
            var cards = new List<QuestCardView>();
            var claimed = new List<QuestCardView>();
            var queuedCandidates = new List<QuestDefV2>();
            if (file?.quests != null)
            {
                foreach (var def in file.quests)
                {
                    if (def == null || def.Category != category || !QuestCatalogValidatorV2.IsP1Pooled(def)) continue;
                    var record = FindRecord(state, def.id) ?? new QuestRecord { id = def.id, status = (int)QuestLifecycle.Hidden };
                    var status = (QuestLifecycle)record.status;
                    if (status == QuestLifecycle.Hidden) continue;
                    if (status == QuestLifecycle.Claimed)
                    {
                        claimed.Add(BuildCard(def, record, state, context, queued: false));
                        continue;
                    }
                    if (status == QuestLifecycle.Available && !def.autoAccept && (onMainSpine == null || !onMainSpine.Contains(def.id)))
                    {
                        queuedCandidates.Add(def);
                        continue;
                    }
                    cards.Add(BuildCard(def, record, state, context, queued: false));
                }
            }

            SortQueue(queuedCandidates, state);
            int queued = 0;
            for (int i = 0; i < queuedCandidates.Count; i++)
            {
                var def = queuedCandidates[i];
                var record = FindRecord(state, def.id);
                bool isQueued = i >= MaxVisibleAvailable;
                if (isQueued) queued++;
                else cards.Add(BuildCard(def, record, state, context, queued: false));
            }

            cards.Sort((a, b) => CompareVisible(a, b, file, state));
            int completable = 0;
            bool unseen = false;
            foreach (var card in cards)
            {
                if (card.CanClaim) completable++;
                if (card.IsNew) unseen = true;
            }

            return new QuestCategoryView
            {
                Category = category,
                Visible = true,
                RedDot = unseen || completable > 0,
                Completable = completable,
                Queued = queued,
                Cards = cards,
                Claimed = claimed
            };
        }

        public static IReadOnlyList<QuestCardView> GetTracked(QuestCatalogFileV2 file, QuestStateV2 state, CondEvalContext context)
        {
            var list = new List<QuestCardView>();
            if (state?.trackedIds == null) return list;
            context = context ?? new CondEvalContext { State = state };
            foreach (var id in state.trackedIds)
            {
                var def = FindDef(file, id);
                var record = FindRecord(state, id);
                if (def == null || record == null) continue;
                list.Add(BuildCard(def, record, state, context, queued: false));
            }
            return list;
        }

        public static QuestCardView GetMainHeadline(QuestCatalogFileV2 file, QuestStateV2 state, CondEvalContext context)
        {
            var view = GetCategory(file, state, context, QuestCategory.Main);
            QuestCardView best = null;
            int bestRank = 99;
            if (view.Cards != null)
            {
                foreach (var card in view.Cards)
                {
                    int rank = card.Lifecycle == QuestLifecycle.Completable ? 0
                        : card.Lifecycle == QuestLifecycle.Active ? 1
                        : card.Lifecycle == QuestLifecycle.Available ? 2 : 9;
                    if (rank >= 9) continue;
                    if (best == null || rank < bestRank)
                    {
                        best = card;
                        bestRank = rank;
                    }
                }
            }
            return best;
        }

        public static bool CanTrack(QuestDefV2 def, QuestLifecycle status)
        {
            if (def == null || !QuestCatalogValidatorV2.IsP1Pooled(def)) return false;
            if (status == QuestLifecycle.Available || status == QuestLifecycle.Active || status == QuestLifecycle.Completable)
                return true;
            return false;
        }

        public static bool IsRepeatable(QuestDefV2 def) =>
            def != null && (def.repeatable || def.resetPolicy == "onClaim");

        public static QuestDefV2 FindDef(QuestCatalogFileV2 file, string id)
        {
            if (file?.quests == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < file.quests.Count; i++)
                if (file.quests[i] != null && file.quests[i].id == id) return file.quests[i];
            return null;
        }

        public static QuestRecord FindRecord(QuestStateV2 state, string id)
        {
            if (state?.records == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < state.records.Count; i++)
                if (state.records[i] != null && state.records[i].id == id) return state.records[i];
            return null;
        }

        public static QuestRecord EnsureRecord(QuestStateV2 state, string id)
        {
            var existing = FindRecord(state, id);
            if (existing != null) return existing;
            var created = new QuestRecord { id = id, status = (int)QuestLifecycle.Hidden };
            state.records.Add(created);
            return created;
        }

        private static QuestCardView BuildCard(QuestDefV2 def, QuestRecord record, QuestStateV2 state, CondEvalContext context, bool queued)
        {
            record = record ?? new QuestRecord { id = def.id, status = (int)QuestLifecycle.Hidden };
            var status = (QuestLifecycle)record.status;
            context = context ?? new CondEvalContext { State = state };
            context.CurrentQuestId = def.id;
            IReadOnlyList<QuestProgressLine> progress;
            try { progress = CondEvaluator.Progress(CondParser.Parse(def.goal ?? ""), context); }
            catch { progress = Array.Empty<QuestProgressLine>(); }
            bool tracked = state?.trackedIds != null && state.trackedIds.Contains(def.id);
            bool unseen = state?.unseenIds != null && state.unseenIds.Contains(def.id);
            var pin = def.pinTarget ?? new QuestPin();
            return new QuestCardView
            {
                Id = def.id,
                DisplayId = def.displayId,
                Title = def.name,
                Summary = def.summary,
                Category = def.Category,
                Lifecycle = status,
                IsNew = unseen,
                IsTracked = tracked,
                CanAccept = status == QuestLifecycle.Available && !queued,
                CanClaim = status == QuestLifecycle.Completable,
                CanTrack = CanTrack(def, status),
                Repeatable = IsRepeatable(def),
                ClaimCount = record.claimCount,
                Progress = progress,
                Rewards = def.rewards ?? (IReadOnlyList<QuestRewardV2>)new List<QuestRewardV2>(),
                TurnIn = def.turnIn ?? (IReadOnlyList<QuestTurnIn>)new List<QuestTurnIn>(),
                Action = def.action ?? new QuestAction(),
                Pin = pin,
                PinOnMap = pin != null && !string.IsNullOrEmpty(pin.kind) && !string.IsNullOrEmpty(pin.id)
            };
        }

        private static int CompareQueue(QuestDefV2 a, QuestDefV2 b)
        {
            int p = b.priority.CompareTo(a.priority);
            if (p != 0) return p;
            // unlockSeq is on the record; this comparer is only used after Refresh so we look it up via... 
            // We only have defs here. Sort again using a wrapper? We'll sort by priority/id here and
            // apply unlockSeq in an overload if needed. The list is sorted in GetCategory with records.
            return string.CompareOrdinal(a.id, b.id);
        }

        private static int CompareVisible(QuestCardView a, QuestCardView b, QuestCatalogFileV2 file, QuestStateV2 state)
        {
            int Rank(QuestLifecycle s) =>
                s == QuestLifecycle.Completable ? 0 : s == QuestLifecycle.Active ? 1 : s == QuestLifecycle.Available ? 2 : 3;
            int r = Rank(a.Lifecycle).CompareTo(Rank(b.Lifecycle));
            if (r != 0) return r;
            var da = FindDef(file, a.Id);
            var db = FindDef(file, b.Id);
            int pa = da != null ? da.priority : 0;
            int pb = db != null ? db.priority : 0;
            r = pb.CompareTo(pa);
            if (r != 0) return r;
            int sa = FindRecord(state, a.Id)?.unlockSeq ?? 0;
            int sb = FindRecord(state, b.Id)?.unlockSeq ?? 0;
            r = sa.CompareTo(sb);
            if (r != 0) return r;
            return string.CompareOrdinal(a.Id, b.Id);
        }

        private static void SortQueue(List<QuestDefV2> defs, QuestStateV2 state)
        {
            defs.Sort((a, b) =>
            {
                int p = b.priority.CompareTo(a.priority);
                if (p != 0) return p;
                int sa = FindRecord(state, a.id)?.unlockSeq ?? 0;
                int sb = FindRecord(state, b.id)?.unlockSeq ?? 0;
                int u = sa.CompareTo(sb);
                if (u != 0) return u;
                return string.CompareOrdinal(a.id, b.id);
            });
        }

        private static bool EvalBool(string expr, CondEvalContext context)
        {
            try { return CondEvaluator.Evaluate(CondParser.Parse(expr ?? ""), context); }
            catch { return false; }
        }

        private static void AddUnseen(QuestStateV2 state, string id)
        {
            if (!state.unseenIds.Contains(id)) state.unseenIds.Add(id);
        }

        private static void AddUnique(List<string> list, string id)
        {
            if (!list.Contains(id)) list.Add(id);
        }
    }
}
