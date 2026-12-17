using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.World.Domain;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>Pure rules for the player's explicitly tracked quest list.</summary>
    public static class QuestTrackingRules
    {
        public const int MaxTracked = 3;
        public const string TrackFullMessage = "Already tracking 3 quests. Untrack one first.";

        public static QuestCommandResult TryTrack(QuestState state, QuestDef def, QuestStatus status)
        {
            if (state == null || def == null || !IsTrackable(def, status))
                return QuestCommandResult.Fail("Quest cannot be tracked.");
            state.trackedIds ??= new List<string>();
            PruneTracked(state, id => id == def.questId ? IsTrackable(def, status) : true);
            if (state.trackedIds.Contains(def.questId)) return QuestCommandResult.Ok();
            if (state.trackedIds.Count >= MaxTracked) return QuestCommandResult.Fail(TrackFullMessage);
            state.trackedIds.Add(def.questId);
            return QuestCommandResult.Ok();
        }

        public static QuestCommandResult TryUntrack(QuestState state, string questId)
        {
            if (state?.trackedIds == null || string.IsNullOrEmpty(questId)) return QuestCommandResult.Ok();
            state.trackedIds.RemoveAll(id => id == questId);
            return QuestCommandResult.Ok();
        }

        public static QuestCommandResult TryToggle(QuestState state, QuestDef def, QuestStatus status)
        {
            if (state?.trackedIds != null && state.trackedIds.Contains(def?.questId)) return TryUntrack(state, def.questId);
            return TryTrack(state, def, status);
        }

        public static bool IsTrackable(QuestDef def, QuestStatus status) =>
            def != null && (status == QuestStatus.Active || status == QuestStatus.Ready);

        public static bool PruneTracked(QuestState state, Func<string, bool> stillTrackable)
        {
            if (state == null) return false;
            state.trackedIds ??= new List<string>();
            var valid = new List<string>(MaxTracked);
            foreach (var id in state.trackedIds)
            {
                if (string.IsNullOrEmpty(id) || valid.Contains(id) || valid.Count >= MaxTracked || stillTrackable == null || !stillTrackable(id)) continue;
                valid.Add(id);
            }
            bool changed = valid.Count != state.trackedIds.Count;
            if (!changed) for (int i = 0; i < valid.Count; i++) if (valid[i] != state.trackedIds[i]) { changed = true; break; }
            if (changed) state.trackedIds = valid;
            return changed;
        }

        public static string ResolveMapBodyId(QuestDef def)
        {
            if (def == null) return "";
            if (SectorMapCatalog.Get(def.bodyId) != null) return def.bodyId;
            if (SectorMapCatalog.Get(def.gatherNodeId) != null) return def.gatherNodeId;
            return SectorMapCatalog.FindByRegion(def.regionId)?.bodyId ?? "";
        }

        /// <summary>
        /// P1 v2 map pin: body/poi use id directly; region resolves via <see cref="SectorMapCatalog.FindByRegion"/>.
        /// </summary>
        public static string ResolveMapBodyId(QuestPin pin)
        {
            if (pin == null || string.IsNullOrEmpty(pin.kind) || string.IsNullOrEmpty(pin.id))
                return "";
            switch (pin.kind)
            {
                case "body":
                case "poi":
                    return pin.id;
                case "region":
                    return SectorMapCatalog.FindByRegion(pin.id)?.bodyId ?? "";
                default:
                    return "";
            }
        }

        public static List<string> ResolveMapBodyIds(IEnumerable<QuestDef> defs)
        {
            var result = new List<string>();
            if (defs == null) return result;
            foreach (var def in defs) { var id = ResolveMapBodyId(def); if (!string.IsNullOrEmpty(id) && !result.Contains(id)) result.Add(id); }
            return result;
        }

        public static List<string> ResolveMapBodyIds(IEnumerable<QuestPin> pins)
        {
            var result = new List<string>();
            if (pins == null) return result;
            foreach (var pin in pins)
            {
                var id = ResolveMapBodyId(pin);
                if (!string.IsNullOrEmpty(id) && !result.Contains(id))
                    result.Add(id);
            }
            return result;
        }
    }
}
