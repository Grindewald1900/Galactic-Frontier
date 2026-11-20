using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain
{
    public enum QuestCategory { Main, Production, Gathering, Exploration, Npc }
    public enum QuestLifecycle { Hidden = 0, Available = 1, Active = 2, Completable = 3, Claimed = 4 }
    public enum QuestP1Status { Ready, Adapted, Reserved }

    [Serializable] public class QuestRewardV2 { public string kind = ""; public int credits; public string itemDefId = ""; public int quantity; public int quality; public string sourceLegacyId = ""; }
    [Serializable] public class QuestTurnIn { public string itemDefId = ""; public int quantity; public int minQuality; }
    [Serializable] public class QuestEffect { public string type = ""; public string id = ""; }
    [Serializable] public class QuestAction { public string type = ""; public string regionId = ""; public string encounterId = ""; }
    [Serializable] public class QuestPin { public string kind = ""; public string id = ""; }

    [Serializable]
    public class QuestDefV2
    {
        public string id = ""; public string displayId = ""; public string category = ""; public int chapter;
        public string titleKey = ""; public string summaryKey = ""; public string name = ""; public string summary = "";
        public string trigger = ""; public string goal = ""; public int priority; public bool autoAccept; public bool repeatable;
        public int cooldownSeconds; public string resetPolicy = ""; public int maxClaims;
        public List<QuestRewardV2> rewards = new List<QuestRewardV2>(); public List<QuestTurnIn> turnIn = new List<QuestTurnIn>();
        public List<QuestEffect> unlockEffects = new List<QuestEffect>(); public string dialogueOnAccept = ""; public string dialogueOnClaim = "";
        public QuestAction action = new QuestAction(); public QuestPin pinTarget = new QuestPin(); public List<string> legacyIds = new List<string>();
        public string p1Status = ""; public string featureGate = "";
        public QuestCategory Category { get { return category == "Production" ? QuestCategory.Production : category == "Gathering" ? QuestCategory.Gathering : category == "Exploration" ? QuestCategory.Exploration : category == "Npc" ? QuestCategory.Npc : QuestCategory.Main; } }
        public QuestP1Status P1Status { get { return p1Status == "P1-Adapted" ? QuestP1Status.Adapted : p1Status == "P2-Reserved" ? QuestP1Status.Reserved : QuestP1Status.Ready; } }
    }

    [Serializable] public class QuestCatalogFileV2 { public int schemaVersion; public string catalogVersion = ""; public List<QuestDefV2> quests = new List<QuestDefV2>(); }
}
