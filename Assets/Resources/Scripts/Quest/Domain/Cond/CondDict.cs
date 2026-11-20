using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain.Cond
{
    public sealed class CondFuncDef
    {
        public string Name;
        public CondType ReturnType;
        public int MinArgs;
        public int MaxArgs;
        public CondType ArgType;
        public string Domain;
        public bool IsP2;
        public string IdKind; // region, body, item, quest, ...
    }

    public sealed class CondVarDef
    {
        public string Name;
        public CondType Type;
        public string Domain;
        public bool IsP2;
    }

    public static class CondDict
    {
        public const string DomainQuest = "Quest";
        public const string DomainFeature = "Feature";
        public const string DomainIdle = "Idle";
        public const string DomainCurrency = "Currency";
        public const string DomainPlayer = "Player";
        public const string DomainInventory = "Inventory";
        public const string DomainShip = "Ship";
        public const string DomainWorld = "World";
        public const string DomainGrid = "Grid";
        public const string DomainLine = "Line";
        public const string DomainDeck = "Deck";
        public const string DomainCard = "Card";
        public const string DomainDialogue = "Dialogue";
        public const string DomainNone = "";

        public static readonly HashSet<string> FlagNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "formationReady", "firstBattleWon", "gatherStartedOrLooted", "craftedOnce", "shopTradedOnce",
            "prologueWon", "emergencyRecruitDone", "chapterFormationReady", "formationLessonSeen", "coleFrontAdjusted",
            "outerCleanupWon", "miningSignalScanned", "miningSpurWon", "strategyCompareShown", "gatherCycleSettled",
            "heldRepairKit", "routeChoiceMade", "riftBeaconRestored", "pendingLootClaimed", "frontierBossWon",
            "abyssEdgeWon", "productionLineBuilt", "midLineTierUpgraded", "midStaticCleared", "midModulesPushed",
            "midRationPrepped", "rareStocked", "midOverchargeCleared", "midEchoCleared", "secondSignalHeard"
        };

        private static readonly Dictionary<string, double> Consts = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            { "Unobserved", 0 }, { "Fogged", 1 }, { "Located", 2 }, { "Provisional", 3 }, { "Stable", 4 },
            { "EdgeUnknown", 0 }, { "EdgeProvisional", 1 }, { "EdgeStable", 2 }
        };

        private static readonly Dictionary<string, CondVarDef> Vars = new Dictionary<string, CondVarDef>(StringComparer.Ordinal);
        private static readonly Dictionary<string, CondFuncDef> Funcs = new Dictionary<string, CondFuncDef>(StringComparer.Ordinal);

        static CondDict()
        {
            Var("credits", CondType.Number, DomainCurrency);
            Var("idle.pendingCount", CondType.Number, DomainIdle);
            Var("player.level", CondType.Number, DomainPlayer);
            Var("ship.level", CondType.Number, DomainShip);
            Var("ship.moduleSum", CondType.Number, DomainShip);
            Var("lanes.stableCount", CondType.Number, DomainGrid);
            Var("chart.owned", CondType.Bool, DomainGrid);
            Var("explore.progress", CondType.Number, DomainGrid);
            Var("line.anyBuilt", CondType.Bool, DomainLine);
            Var("line.maxTier", CondType.Number, DomainLine);
            Var("line.builtCount", CondType.Number, DomainLine);
            Var("deck.hasMember", CondType.Bool, DomainDeck);
            Var("deck.unlockedCount", CondType.Number, DomainDeck);
            Var("formation.asraFront", CondType.Bool, DomainDeck);
            Var("formation.coleBack", CondType.Bool, DomainDeck);

            Fn("quest.claimed", CondType.Bool, 1, 1, CondType.String, DomainQuest, "quest");
            Fn("quest.active", CondType.Bool, 1, 1, CondType.String, DomainQuest, "quest");
            Fn("legacy.claimed", CondType.Bool, 1, 1, CondType.String, DomainQuest, "legacy");
            Fn("feature.unlocked", CondType.Bool, 1, 1, CondType.String, DomainFeature, "feature");
            Fn("feature.flag", CondType.Bool, 1, 1, CondType.String, DomainNone, "gate");
            Fn("item.count", CondType.Number, 1, 1, CondType.String, DomainInventory, "item");
            Fn("item.equipped", CondType.Number, 1, 1, CondType.String, DomainInventory, "item");
            Fn("ship.module", CondType.Number, 1, 1, CondType.String, DomainShip, "module");
            Fn("ship.meetsRegion", CondType.Bool, 1, 1, CondType.String, DomainShip, "region");
            Fn("region.stage", CondType.Number, 1, 1, CondType.String, DomainWorld, "region");
            Fn("region.stageCount", CondType.Number, 1, 1, CondType.String, DomainWorld, "region");
            Fn("region.beacon", CondType.Bool, 1, 1, CondType.String, DomainWorld, "region");
            Fn("region.canChallenge", CondType.Bool, 1, 1, CondType.String, DomainWorld, "region");
            Fn("region.gatherUnlocked", CondType.Bool, 1, 1, CondType.String, DomainWorld, "region");
            Fn("region.farmUnlocked", CondType.Bool, 1, 1, CondType.String, DomainWorld, "region");
            Fn("region.clearCount", CondType.Number, 1, 1, CondType.String, DomainWorld, "region");
            Fn("body.state", CondType.Number, 1, 1, CondType.String, DomainGrid, "body");
            Fn("body.onMap", CondType.Bool, 1, 1, CondType.String, DomainGrid, "body");
            Fn("bodies.atLeast", CondType.Number, 1, 1, CondType.Number, DomainGrid, null);
            Fn("lane.tier", CondType.Number, 1, 1, CondType.String, DomainGrid, "lane");
            Fn("line.built", CondType.Bool, 1, 1, CondType.String, DomainLine, "line");
            Fn("line.tier", CondType.Number, 1, 1, CondType.String, DomainLine, "line");
            Fn("deck.hasCharacter", CondType.Bool, 1, 1, CondType.String, DomainDeck, "character");
            Fn("card.owns", CondType.Bool, 1, 1, CondType.String, DomainCard, "character");
            Fn("dialogue.played", CondType.Bool, 1, 1, CondType.String, DomainDialogue, "dialogue");
            Fn("stat.gather", CondType.Number, 1, 1, CondType.String, DomainQuest, "node");
            Fn("stat.farm", CondType.Number, 1, 1, CondType.String, DomainQuest, "region");
            Fn("stat.craft", CondType.Number, 1, 1, CondType.String, DomainQuest, "item");
            Fn("stat.trades", CondType.Number, 0, 0, CondType.Number, DomainQuest, null);
            Fn("stat.encounterWins", CondType.Number, 1, 1, CondType.String, DomainQuest, "encounter");
            Fn("qc.gather", CondType.Number, 1, 1, CondType.String, DomainQuest, "node");
            Fn("qc.gatherIn", CondType.Number, 1, 1, CondType.String, DomainQuest, "region");
            Fn("qc.farm", CondType.Number, 1, 1, CondType.String, DomainQuest, "region");
            Fn("qc.craft", CondType.Number, 1, 1, CondType.String, DomainQuest, "item");
            Fn("qc.trades", CondType.Number, 0, 0, CondType.Number, DomainQuest, null);
            Fn("countTrue", CondType.Number, 1, 16, CondType.Bool, DomainNone, null);

            Fn("poi.investigated", CondType.Bool, 1, 1, CondType.String, DomainGrid, "poi", true);
            Fn("faction.affinity", CondType.Number, 1, 1, CondType.String, DomainQuest, "faction", true);
            Fn("npc.met", CondType.Bool, 1, 1, CondType.String, DomainQuest, "npc", true);
        }

        public static bool TryGetConst(string name, out double value) => Consts.TryGetValue(name ?? "", out value);

        public static bool TryGetVar(string name, out CondVarDef def)
        {
            if (!string.IsNullOrEmpty(name) && name.StartsWith("flag.", StringComparison.Ordinal))
            {
                def = new CondVarDef { Name = name, Type = CondType.Bool, Domain = DomainQuest };
                return true;
            }
            return Vars.TryGetValue(name ?? "", out def);
        }

        public static bool TryGetFunc(string name, out CondFuncDef def) => Funcs.TryGetValue(name ?? "", out def);

        public static bool IsKnownFlag(string name) => FlagNames.Contains(name ?? "");

        public static IEnumerable<CondFuncDef> AllFuncs => Funcs.Values;

        private static void Var(string name, CondType type, string domain, bool p2 = false)
        {
            Vars[name] = new CondVarDef { Name = name, Type = type, Domain = domain, IsP2 = p2 };
        }

        private static void Fn(string name, CondType ret, int min, int max, CondType arg, string domain, string idKind, bool p2 = false)
        {
            Funcs[name] = new CondFuncDef
            {
                Name = name, ReturnType = ret, MinArgs = min, MaxArgs = max, ArgType = arg,
                Domain = domain, IsP2 = p2, IdKind = idKind
            };
        }
    }
}
