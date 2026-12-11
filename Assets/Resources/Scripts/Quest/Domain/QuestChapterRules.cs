using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>
    /// Groups Story quests into chapter pages for the Missions board (doc 25 §1.1–1.2).
    /// The page for a quest comes only from <see cref="QuestDef.chapterGroup"/>, so a new
    /// chapter in <see cref="QuestCatalog"/> gets its own page without UI changes.
    /// </summary>
    public static class QuestChapterRules
    {
        public const int FirstChapter = 1;

        /// <summary>Chapter page a story quest belongs to. Unscoped (0) defs fall back to chapter 1.</summary>
        public static int ChapterOf(QuestDef def)
        {
            if (def == null || def.chapterGroup < FirstChapter)
                return FirstChapter;
            return def.chapterGroup;
        }

        /// <summary>Sorted chapters that have at least one non-locked quest (what the player can browse).</summary>
        public static List<int> VisibleChapters(IEnumerable<QuestView> views)
        {
            var set = new SortedSet<int>();
            if (views != null)
            {
                foreach (var view in views)
                {
                    if (view?.Def == null || view.Status == QuestStatus.Locked) continue;
                    set.Add(ChapterOf(view.Def));
                }
            }

            if (set.Count == 0)
                set.Add(FirstChapter);
            return new List<int>(set);
        }

        /// <summary>
        /// Chapter of the earliest Ready/Active quest (the one the player is on).
        /// Falls back to the highest visible chapter once everything is claimed.
        /// </summary>
        public static int CurrentChapter(IEnumerable<QuestView> views)
        {
            QuestView best = null;
            if (views != null)
            {
                foreach (var view in views)
                {
                    if (view?.Def == null) continue;
                    if (view.Status != QuestStatus.Active && view.Status != QuestStatus.Ready) continue;
                    if (best == null || view.Def.order < best.Def.order)
                        best = view;
                }
            }

            if (best != null)
                return ChapterOf(best.Def);
            var visible = VisibleChapters(views);
            return visible[visible.Count - 1];
        }

        /// <summary>Requested chapter if the player can see it; otherwise the current chapter. 0 = follow current.</summary>
        public static int ResolveSelected(int requested, IList<int> visibleChapters, int currentChapter)
        {
            if (requested >= FirstChapter && visibleChapters != null && visibleChapters.Contains(requested))
                return requested;
            return currentChapter;
        }

        /// <summary>Views on one chapter page, keeping catalog order.</summary>
        public static List<QuestView> InChapter(IEnumerable<QuestView> views, int chapter, bool includeLocked = false)
        {
            var list = new List<QuestView>();
            if (views == null) return list;
            foreach (var view in views)
            {
                if (view?.Def == null) continue;
                if (!includeLocked && view.Status == QuestStatus.Locked) continue;
                if (ChapterOf(view.Def) == chapter)
                    list.Add(view);
            }

            return list;
        }

        /// <summary>Claimed / total story steps in a chapter (locked steps count toward total).</summary>
        public static void Progress(IEnumerable<QuestView> views, int chapter, out int claimed, out int total)
        {
            claimed = 0;
            total = 0;
            foreach (var view in InChapter(views, chapter, includeLocked: true))
            {
                total++;
                if (view.Status == QuestStatus.Claimed)
                    claimed++;
            }
        }

        /// <summary>
        /// Highest V2 Main-quest chapter the save has reached (record Active or later); 0 when unknown.
        /// Used for save-slot summaries, where the board for that save is not loaded.
        /// </summary>
        public static int HighestReachedChapter(QuestCatalogFileV2 file, QuestStateV2 state)
        {
            if (file?.quests == null || state?.records == null)
                return 0;
            var reached = new HashSet<string>();
            foreach (var record in state.records)
            {
                if (record != null && !string.IsNullOrEmpty(record.id) && record.status >= (int)QuestLifecycle.Active)
                    reached.Add(record.id);
            }

            int best = 0;
            foreach (var def in file.quests)
            {
                if (def == null || def.Category != QuestCategory.Main || def.chapter <= best)
                    continue;
                if (reached.Contains(def.id))
                    best = def.chapter;
            }
            return best;
        }

        public static bool HasClaimable(IEnumerable<QuestView> views, int chapter)
        {
            foreach (var view in InChapter(views, chapter))
            {
                if (view.CanClaim)
                    return true;
            }

            return false;
        }
    }
}
