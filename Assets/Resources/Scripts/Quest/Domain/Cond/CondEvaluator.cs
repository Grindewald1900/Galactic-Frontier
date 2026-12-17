using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;

namespace Assets.Resources.Scripts.Quest.Domain.Cond
{
    public sealed class CondEvalContext
    {
        public IQuestWorldQuery World;
        public QuestStateV2 State;
        public string CurrentQuestId = "";
        public Action<string> Warning;
    }

    public static class CondEvaluator
    {
        public static bool Evaluate(CondNode node, CondEvalContext context)
        {
            var value = Eval(node, context ?? new CondEvalContext());
            if (value.Type == CondType.Bool) return value.Bool;
            Warn(context, "Expected bool result");
            return false;
        }

        public static double EvaluateNumber(CondNode node, CondEvalContext context)
        {
            var value = Eval(node, context ?? new CondEvalContext());
            return value.Type == CondType.Number ? value.Number : 0;
        }

        /// <summary>§5.4 automatic progress lines from a goal AST.</summary>
        public static IReadOnlyList<QuestProgressLine> Progress(CondNode node, CondEvalContext context)
        {
            context = context ?? new CondEvalContext();
            var lines = new List<QuestProgressLine>();
            if (node == null) return lines;
            if (IsOr(node))
            {
                QuestProgressLine best = null;
                double bestScore = -1;
                foreach (var branch in FlattenOr(node))
                {
                    var line = LineFor(branch, context);
                    double score = line.Done ? 2 : (line.Target <= 0 ? 0 : line.Current / line.Target);
                    if (best == null || score > bestScore)
                    {
                        best = line;
                        bestScore = score;
                    }
                }
                if (best != null) lines.Add(best);
                return lines;
            }
            foreach (var part in FlattenAnd(node))
                lines.Add(LineFor(part, context));
            return lines;
        }

        private struct Value
        {
            public CondType Type;
            public double Number;
            public bool Bool;

            public static Value FromBool(bool v) => new Value { Type = CondType.Bool, Bool = v, Number = v ? 1 : 0 };
            public static Value FromNumber(double v) => new Value { Type = CondType.Number, Number = v, Bool = v != 0 };
        }

        private static Value Eval(CondNode node, CondEvalContext ctx)
        {
            if (node == null) return Value.FromBool(false);
            switch (node.Kind)
            {
                case CondKind.Literal:
                    if (node.Type == CondType.Bool) return Value.FromBool(node.Bool);
                    if (node.Type == CondType.Number) return Value.FromNumber(node.Number);
                    Warn(ctx, "String used as value");
                    return Value.FromNumber(0);
                case CondKind.Identifier:
                    return EvalIdent(node.Text, ctx);
                case CondKind.Call:
                    return EvalCall(node, ctx);
                case CondKind.Unary:
                    if (node.Text == "!")
                    {
                        var inner = Eval(node.Left, ctx);
                        return Value.FromBool(!AsBool(inner, ctx));
                    }
                    if (node.Text == "-")
                        return Value.FromNumber(-AsNumber(Eval(node.Left, ctx), ctx));
                    return Value.FromBool(false);
                case CondKind.Binary:
                    if (node.Text == "&&")
                    {
                        if (!AsBool(Eval(node.Left, ctx), ctx)) return Value.FromBool(false);
                        return Value.FromBool(AsBool(Eval(node.Right, ctx), ctx));
                    }
                    if (node.Text == "||")
                    {
                        if (AsBool(Eval(node.Left, ctx), ctx)) return Value.FromBool(true);
                        return Value.FromBool(AsBool(Eval(node.Right, ctx), ctx));
                    }
                    var l = Eval(node.Left, ctx);
                    var r = Eval(node.Right, ctx);
                    if (node.Text == "+") return Value.FromNumber(AsNumber(l, ctx) + AsNumber(r, ctx));
                    if (node.Text == "-") return Value.FromNumber(AsNumber(l, ctx) - AsNumber(r, ctx));
                    if (node.Text == "*") return Value.FromNumber(AsNumber(l, ctx) * AsNumber(r, ctx));
                    if (node.Text == "/")
                    {
                        double den = AsNumber(r, ctx);
                        return Value.FromNumber(den == 0 ? 0 : AsNumber(l, ctx) / den);
                    }
                    double ln = AsNumber(l, ctx), rn = AsNumber(r, ctx);
                    switch (node.Text)
                    {
                        case ">=": return Value.FromBool(ln >= rn);
                        case "<=": return Value.FromBool(ln <= rn);
                        case ">": return Value.FromBool(ln > rn);
                        case "<": return Value.FromBool(ln < rn);
                        case "==": return Value.FromBool(ln == rn);
                        default: return Value.FromBool(ln != rn);
                    }
                default:
                    return Value.FromBool(false);
            }
        }

        private static Value EvalIdent(string path, CondEvalContext ctx)
        {
            if (CondDict.TryGetConst(path, out double c)) return Value.FromNumber(c);
            if (path != null && path.StartsWith("flag.", StringComparison.Ordinal))
                return Value.FromBool(ReadFlag(path.Substring(5), ctx));
            var world = ctx.World;
            var state = ctx.State;
            switch (path)
            {
                case "credits": return Value.FromNumber(world != null ? world.Credits : 0);
                case "idle.pendingCount": return Value.FromNumber(world != null ? world.IdlePendingCount : 0);
                case "player.level": return Value.FromNumber(world != null ? world.PlayerLevel : 0);
                case "ship.level": return Value.FromNumber(world != null ? world.ShipLevel : 0);
                case "ship.moduleSum": return Value.FromNumber(world != null ? world.ModuleSum : 0);
                case "lanes.stableCount": return Value.FromNumber(world != null ? world.LanesStable : 0);
                case "chart.owned": return Value.FromBool(world != null && world.ChartOwned);
                case "explore.progress": return Value.FromNumber(world != null ? world.ExploreProgress : 0);
                case "line.anyBuilt": return Value.FromBool(world != null && world.LinesBuilt > 0);
                case "line.maxTier": return Value.FromNumber(world != null ? world.LineMaxTier : 0);
                case "line.builtCount": return Value.FromNumber(world != null ? world.LinesBuilt : 0);
                case "deck.hasMember": return Value.FromBool(world != null && world.DeckHasMember);
                case "deck.unlockedCount": return Value.FromNumber(world != null ? world.DecksUnlocked : 0);
                case "formation.asraFront": return Value.FromBool(world != null && world.AsraFront);
                case "formation.coleBack": return Value.FromBool(world != null && world.ColeBack);
                default:
                    Warn(ctx, "Unknown identifier " + path);
                    return Value.FromNumber(0);
            }
        }

        private static Value EvalCall(CondNode node, CondEvalContext ctx)
        {
            string name = node.Text;
            var world = ctx.World;
            var state = ctx.State;
            string a = ArgString(node, 0);
            switch (name)
            {
                case "countTrue":
                    int n = 0;
                    for (int i = 0; i < node.Args.Count; i++)
                        if (AsBool(Eval(node.Args[i], ctx), ctx)) n++;
                    return Value.FromNumber(n);
                case "quest.claimed":
                    return Value.FromBool(IsQuestClaimed(a, ctx));
                case "quest.active":
                    return Value.FromBool(IsQuestActive(a, ctx));
                case "legacy.claimed":
                    return Value.FromBool(state != null && state.legacyClaimedIds != null && state.legacyClaimedIds.Contains(a));
                case "feature.unlocked":
                    return Value.FromBool(world != null && world.FeatureUnlocked(a));
                case "feature.flag":
                    return Value.FromBool(QuestFeatureGates.IsOn(a));
                case "item.count":
                    return Value.FromNumber(world != null ? world.ItemCount(a) : 0);
                case "item.equipped":
                    return Value.FromNumber(world != null ? world.ItemEquipped(a) : 0);
                case "ship.module":
                    return Value.FromNumber(world != null ? world.ModuleLevel(a) : 0);
                case "ship.meetsRegion":
                    return Value.FromBool(world != null && world.ShipMeetsRegion(a));
                case "region.stage":
                    return Value.FromNumber(world != null ? world.RegionStage(a) : 0);
                case "region.stageCount":
                    return Value.FromNumber(world != null ? world.RegionStageCount(a) : 0);
                case "region.beacon":
                    return Value.FromBool(world != null && world.RegionBeacon(a));
                case "region.canChallenge":
                    return Value.FromBool(world != null && world.RegionCanChallenge(a));
                case "region.gatherUnlocked":
                    return Value.FromBool(world != null && world.GatherUnlocked(a));
                case "region.farmUnlocked":
                    return Value.FromBool(world != null && world.FarmUnlocked(a));
                case "region.clearCount":
                    return Value.FromNumber(world != null ? world.RegionClearCount(a) : 0);
                case "body.state":
                    return Value.FromNumber(world != null ? world.BodyState(a) : 0);
                case "body.onMap":
                    return Value.FromBool(world != null && world.OnMap(a));
                case "bodies.atLeast":
                    int threshold = (int)AsNumber(Eval(node.Args.Count > 0 ? node.Args[0] : null, ctx), ctx);
                    return Value.FromNumber(world != null ? world.BodiesAtLeast(threshold) : 0);
                case "lane.tier":
                    return Value.FromNumber(world != null ? world.LaneTier(a) : 0);
                case "line.built":
                    return Value.FromBool(world != null && world.LineBuilt(a));
                case "line.tier":
                    return Value.FromNumber(world != null ? world.LineTier(a) : 0);
                case "deck.hasCharacter":
                    return Value.FromBool(world != null && world.DeckHasCharacter(a));
                case "card.owns":
                    return Value.FromBool(world != null && world.OwnsCharacter(a));
                case "dialogue.played":
                    return Value.FromBool(state != null && state.playedDialogueIds != null && state.playedDialogueIds.Contains(a));
                case "stat.gather": return Value.FromNumber(ReadStat(state, QuestCounterKeys.Gather(a)));
                case "stat.farm": return Value.FromNumber(ReadStat(state, QuestCounterKeys.Farm(a)));
                case "stat.craft": return Value.FromNumber(ReadStat(state, QuestCounterKeys.Craft(a)));
                case "stat.trades": return Value.FromNumber(ReadStat(state, QuestCounterKeys.Trades));
                case "stat.encounterWins": return Value.FromNumber(ReadStat(state, QuestCounterKeys.EncounterWins(a)));
                case "qc.gather": return Value.FromNumber(ReadQc(ctx, QuestCounterKeys.Gather(a)));
                case "qc.gatherIn": return Value.FromNumber(ReadQc(ctx, QuestCounterKeys.GatherIn(a)));
                case "qc.farm": return Value.FromNumber(ReadQc(ctx, QuestCounterKeys.Farm(a)));
                case "qc.craft": return Value.FromNumber(ReadQc(ctx, QuestCounterKeys.Craft(a)));
                case "qc.trades": return Value.FromNumber(ReadQc(ctx, QuestCounterKeys.Trades));
                case "poi.investigated":
                case "faction.affinity":
                case "npc.met":
                    return name == "faction.affinity" ? Value.FromNumber(0) : Value.FromBool(false);
                default:
                    Warn(ctx, "Unknown function " + name);
                    return Value.FromNumber(0);
            }
        }

        private static bool IsQuestClaimed(string id, CondEvalContext ctx)
        {
            if (ctx.State != null && ctx.State.records != null)
            {
                var rec = FindRecord(ctx.State, id);
                if (rec != null) return rec.claimCount >= 1 || rec.status == (int)QuestLifecycle.Claimed;
            }
            return ctx.World != null && ctx.World.QuestClaimed(id);
        }

        private static bool IsQuestActive(string id, CondEvalContext ctx)
        {
            var rec = FindRecord(ctx.State, id);
            if (rec == null) return false;
            var status = (QuestLifecycle)rec.status;
            return status == QuestLifecycle.Active || status == QuestLifecycle.Completable;
        }

        public static QuestRecord FindRecord(QuestStateV2 state, string id)
        {
            if (state == null || state.records == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < state.records.Count; i++)
                if (state.records[i] != null && state.records[i].id == id) return state.records[i];
            return null;
        }

        private static bool ReadFlag(string name, CondEvalContext ctx)
        {
            var flags = ctx.State != null ? ctx.State.flags : null;
            if (flags == null) return false;
            switch (name)
            {
                case "formationReady": return flags.formationReady;
                case "firstBattleWon": return flags.firstBattleWon;
                case "gatherStartedOrLooted": return flags.gatherStartedOrLooted;
                case "craftedOnce": return flags.craftedOnce;
                case "shopTradedOnce": return flags.shopTradedOnce;
                case "prologueWon": return flags.prologueWon;
                case "emergencyRecruitDone": return flags.emergencyRecruitDone;
                case "chapterFormationReady": return flags.chapterFormationReady;
                case "formationLessonSeen": return flags.formationLessonSeen;
                case "coleFrontAdjusted": return flags.coleFrontAdjusted;
                case "outerCleanupWon": return flags.outerCleanupWon;
                case "miningSignalScanned": return flags.miningSignalScanned;
                case "miningSpurWon": return flags.miningSpurWon;
                case "strategyCompareShown": return flags.strategyCompareShown;
                case "gatherCycleSettled": return flags.gatherCycleSettled;
                case "heldRepairKit": return flags.heldRepairKit;
                case "routeChoiceMade": return flags.routeChoiceMade;
                case "riftBeaconRestored": return flags.riftBeaconRestored;
                case "pendingLootClaimed": return flags.pendingLootClaimed;
                case "frontierBossWon": return flags.frontierBossWon;
                case "abyssEdgeWon": return flags.abyssEdgeWon;
                case "productionLineBuilt": return flags.productionLineBuilt;
                case "midLineTierUpgraded": return flags.midLineTierUpgraded;
                case "midStaticCleared": return flags.midStaticCleared;
                case "midModulesPushed": return flags.midModulesPushed;
                case "midRationPrepped": return flags.midRationPrepped;
                case "rareStocked": return flags.rareStocked;
                case "midOverchargeCleared": return flags.midOverchargeCleared;
                case "midEchoCleared": return flags.midEchoCleared;
                case "secondSignalHeard": return flags.secondSignalHeard;
                default:
                    Warn(ctx, "Unknown flag " + name);
                    return false;
            }
        }

        private static double ReadStat(QuestStateV2 state, string key) =>
            ReadCounter(state != null ? state.stats : null, key);

        private static double ReadQc(CondEvalContext ctx, string key)
        {
            var rec = FindRecord(ctx.State, ctx.CurrentQuestId);
            return rec == null ? 0 : ReadCounter(rec.counters, key);
        }

        public static double ReadCounter(List<QuestCounter> counters, string key)
        {
            if (counters == null || string.IsNullOrEmpty(key)) return 0;
            for (int i = 0; i < counters.Count; i++)
                if (counters[i] != null && counters[i].key == key) return counters[i].value;
            return 0;
        }

        public static void SetCounter(List<QuestCounter> counters, string key, int value)
        {
            if (counters == null || string.IsNullOrEmpty(key)) return;
            for (int i = 0; i < counters.Count; i++)
            {
                if (counters[i] != null && counters[i].key == key)
                {
                    counters[i].value = value;
                    return;
                }
            }
            counters.Add(new QuestCounter { key = key, value = value });
        }

        private static string ArgString(CondNode node, int index)
        {
            if (node.Args == null || index >= node.Args.Count || node.Args[index] == null) return "";
            return node.Args[index].Text ?? "";
        }

        private static bool AsBool(Value v, CondEvalContext ctx)
        {
            if (v.Type == CondType.Bool) return v.Bool;
            Warn(ctx, "Expected bool");
            return false;
        }

        private static double AsNumber(Value v, CondEvalContext ctx)
        {
            if (v.Type == CondType.Number) return v.Number;
            Warn(ctx, "Expected number");
            return 0;
        }

        private static void Warn(CondEvalContext ctx, string message)
        {
            ctx?.Warning?.Invoke(message);
        }

        private static bool IsOr(CondNode node) => node != null && node.Kind == CondKind.Binary && node.Text == "||";
        private static bool IsAnd(CondNode node) => node != null && node.Kind == CondKind.Binary && node.Text == "&&";

        private static IEnumerable<CondNode> FlattenAnd(CondNode node)
        {
            if (IsAnd(node))
            {
                foreach (var x in FlattenAnd(node.Left)) yield return x;
                foreach (var x in FlattenAnd(node.Right)) yield return x;
            }
            else yield return node;
        }

        private static IEnumerable<CondNode> FlattenOr(CondNode node)
        {
            if (IsOr(node))
            {
                foreach (var x in FlattenOr(node.Left)) yield return x;
                foreach (var x in FlattenOr(node.Right)) yield return x;
            }
            else yield return node;
        }

        private static QuestProgressLine LineFor(CondNode node, CondEvalContext ctx)
        {
            if (node != null && node.Kind == CondKind.Binary && node.Text == ">=" && IsNumericTarget(node.Right, out double target))
            {
                double current = AsNumber(Eval(node.Left, ctx), ctx);
                double clamped = current > target ? target : current;
                if (clamped < 0) clamped = 0;
                return new QuestProgressLine
                {
                    Label = LabelFor(node.Left),
                    Current = clamped,
                    Target = target,
                    IsBool = false,
                    Done = current >= target
                };
            }
            bool done = Evaluate(node, ctx);
            return new QuestProgressLine
            {
                Label = LabelFor(node),
                Current = done ? 1 : 0,
                Target = 1,
                IsBool = true,
                Done = done
            };
        }

        private static bool IsNumericTarget(CondNode node, out double target)
        {
            target = 0;
            if (node == null) return false;
            if (node.Kind == CondKind.Literal && node.Type == CondType.Number)
            {
                target = node.Number;
                return true;
            }
            if (node.Kind == CondKind.Identifier && CondDict.TryGetConst(node.Text, out target))
                return true;
            return false;
        }

        private static string LabelFor(CondNode node)
        {
            if (node == null) return "Progress";
            if (IsOr(node))
            {
                foreach (var branch in FlattenOr(node))
                    return LabelFor(branch);
            }
            if (node.Kind == CondKind.Binary &&
                (node.Text == "==" || node.Text == "!=" || node.Text == ">" || node.Text == "<" ||
                 node.Text == ">=" || node.Text == "<=" || node.Text == "+" || node.Text == "-" ||
                 node.Text == "*" || node.Text == "/"))
                return LabelFor(node.Left);
            if (node.Kind == CondKind.Unary)
                return LabelFor(node.Left);
            if (node.Kind == CondKind.Call)
            {
                if (node.Args == null || node.Args.Count == 0) return node.Text;
                var args = new List<string>(node.Args.Count);
                foreach (var arg in node.Args)
                {
                    if (arg == null) continue;
                    if (arg.Kind == CondKind.Literal && arg.Type == CondType.String)
                        args.Add("'" + (arg.Text ?? "") + "'");
                    else
                        args.Add(arg.Text ?? "");
                }
                return node.Text + "(" + string.Join(",", args) + ")";
            }
            if (node.Kind == CondKind.Identifier) return node.Text;
            if (node.Kind == CondKind.Literal) return node.Text;
            return "Progress";
        }
    }

    /// <summary>
    /// Persistent counter keys for v2 stats[] / records[].counters[].
    /// Examples: "gather:node_outer_iron", "craft:mat_alloy_plate", "trades", "gatherIn:sec01_mining_spur".
    /// </summary>
    public static class QuestCounterKeys
    {
        public const string Trades = "trades";
        public static string Gather(string id) => "gather:" + (id ?? "");
        public static string GatherIn(string id) => "gatherIn:" + (id ?? "");
        public static string Farm(string id) => "farm:" + (id ?? "");
        public static string Craft(string id) => "craft:" + (id ?? "");
        public static string EncounterWins(string id) => "encounterWins:" + (id ?? "");
    }
}
