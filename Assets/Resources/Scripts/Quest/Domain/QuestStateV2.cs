using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain
{
    [Serializable] public class QuestCounter { public string key = ""; public int value; }
    [Serializable] public class QuestRecord { public string id = ""; public int status; public int claimCount; public int unlockSeq; public long cooldownUntilUtc; public List<QuestCounter> counters = new List<QuestCounter>(); public List<string> grantedLegacyIds = new List<string>(); }
    [Serializable] public class QuestStateV2
    {
        public string schema = "quest_v2"; public string catalogVersion = ""; public string migratedFrom = ""; public string migrationHash = ""; public int nextSeq;
        public List<QuestRecord> records = new List<QuestRecord>(); public List<string> legacyClaimedIds = new List<string>(); public List<string> legacyGateIds = new List<string>();
        public QuestFlags flags = new QuestFlags(); public List<QuestCounter> stats = new List<QuestCounter>(); public List<string> playedDialogueIds = new List<string>();
        public List<string> completedGuideIds = new List<string>(); public List<string> trackedIds = new List<string>(); public List<string> unseenIds = new List<string>();
        public string routeChoice = ""; public bool chapterSkipped;
    }
}
