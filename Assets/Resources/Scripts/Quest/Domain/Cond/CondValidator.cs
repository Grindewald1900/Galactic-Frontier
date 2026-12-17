using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain.Cond
{
    public sealed class CondValidationOptions
    {
        public bool AllowP2;
    }

    public sealed class CondValidationIssue
    {
        public string Message;
        public CondValidationIssue(string message) { Message = message ?? ""; }
        public override string ToString() => Message;
    }

    public sealed class CondIdRef
    {
        public string Kind;
        public string Id;
        public CondIdRef(string kind, string id) { Kind = kind; Id = id; }
    }

    public static class CondValidator
    {
        public static List<CondValidationIssue> Validate(string source, CondValidationOptions options = null)
        {
            try
            {
                return Validate(CondParser.Parse(source), options);
            }
            catch (Exception ex)
            {
                return new List<CondValidationIssue> { new CondValidationIssue(ex.Message) };
            }
        }

        public static List<CondValidationIssue> Validate(CondNode node, CondValidationOptions options = null)
        {
            var issues = new List<CondValidationIssue>();
            options = options ?? new CondValidationOptions();
            Walk(node, issues, options);
            return issues;
        }

        public static HashSet<string> CollectDirtyDomains(CondNode node)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            CollectDomains(node, set);
            return set;
        }

        public static List<CondIdRef> CollectIds(CondNode node)
        {
            var list = new List<CondIdRef>();
            CollectIdsWalk(node, list);
            return list;
        }

        public static bool ReferencesItemCountOrCredits(CondNode node)
        {
            if (node == null) return false;
            if (node.Kind == CondKind.Identifier && node.Text == "credits") return true;
            if (node.Kind == CondKind.Call && node.Text == "item.count") return true;
            if (ReferencesItemCountOrCredits(node.Left) || ReferencesItemCountOrCredits(node.Right)) return true;
            if (node.Args != null)
            {
                for (int i = 0; i < node.Args.Count; i++)
                    if (ReferencesItemCountOrCredits(node.Args[i])) return true;
            }
            return false;
        }

        public static List<string> CollectQuestClaimedIds(CondNode node)
        {
            var ids = new List<string>();
            CollectClaimed(node, ids);
            return ids;
        }

        public static bool ContainsRegionBeacon(CondNode node, string regionId)
        {
            if (node == null) return false;
            if (node.Kind == CondKind.Call && node.Text == "region.beacon" && node.Args.Count > 0 && node.Args[0].Text == regionId)
                return true;
            if (ContainsRegionBeacon(node.Left, regionId) || ContainsRegionBeacon(node.Right, regionId)) return true;
            if (node.Args != null)
            {
                for (int i = 0; i < node.Args.Count; i++)
                    if (ContainsRegionBeacon(node.Args[i], regionId)) return true;
            }
            return false;
        }

        private static CondType Walk(CondNode node, List<CondValidationIssue> issues, CondValidationOptions options)
        {
            if (node == null)
            {
                issues.Add(new CondValidationIssue("Empty expression"));
                return CondType.Unknown;
            }
            if (node.Kind == CondKind.Literal)
                return node.Type;
            if (node.Kind == CondKind.Identifier)
            {
                if (node.Text != null && node.Text.StartsWith("flag.", StringComparison.Ordinal))
                {
                    string flag = node.Text.Substring(5);
                    if (!CondDict.IsKnownFlag(flag))
                        issues.Add(new CondValidationIssue("Unknown flag " + flag));
                    return CondType.Bool;
                }
                if (CondDict.TryGetVar(node.Text, out var varDef))
                {
                    if (varDef.IsP2 && !options.AllowP2)
                        issues.Add(new CondValidationIssue("P2 variable not allowed: " + node.Text));
                    return varDef.Type;
                }
                if (CondDict.TryGetConst(node.Text, out _))
                    return CondType.Number;
                issues.Add(new CondValidationIssue("Unknown identifier " + node.Text));
                return CondType.Unknown;
            }
            if (node.Kind == CondKind.Call)
            {
                if (!CondDict.TryGetFunc(node.Text, out var fn))
                {
                    issues.Add(new CondValidationIssue("Unknown function " + node.Text));
                    for (int i = 0; i < node.Args.Count; i++) Walk(node.Args[i], issues, options);
                    return CondType.Unknown;
                }
                if (fn.IsP2 && !options.AllowP2)
                    issues.Add(new CondValidationIssue("P2 function not allowed: " + node.Text));
                int argc = node.Args.Count;
                if (argc < fn.MinArgs || argc > fn.MaxArgs)
                    issues.Add(new CondValidationIssue(fn.Name + " expects " + DescribeArity(fn) + " argument(s), got " + argc));
                for (int i = 0; i < node.Args.Count; i++)
                {
                    var arg = node.Args[i];
                    CondType at = Walk(arg, issues, options);
                    if (i < fn.MaxArgs && at != CondType.Unknown && at != fn.ArgType && !(fn.Name == "countTrue" && at == CondType.Bool))
                    {
                        if (fn.ArgType != at)
                            issues.Add(new CondValidationIssue(fn.Name + " argument " + (i + 1) + " must be " + fn.ArgType));
                    }
                }
                return fn.ReturnType;
            }
            if (node.Kind == CondKind.Unary)
            {
                var inner = Walk(node.Left, issues, options);
                if (node.Text == "!")
                {
                    if (inner != CondType.Bool && inner != CondType.Unknown)
                        issues.Add(new CondValidationIssue("! requires bool"));
                    return CondType.Bool;
                }
                if (node.Text == "-")
                {
                    if (inner != CondType.Number && inner != CondType.Unknown)
                        issues.Add(new CondValidationIssue("unary - requires number"));
                    return CondType.Number;
                }
                return CondType.Unknown;
            }
            var left = Walk(node.Left, issues, options);
            var right = Walk(node.Right, issues, options);
            if (node.Text == "&&" || node.Text == "||")
            {
                if ((left != CondType.Bool && left != CondType.Unknown) || (right != CondType.Bool && right != CondType.Unknown))
                    issues.Add(new CondValidationIssue(node.Text + " requires bool"));
                return CondType.Bool;
            }
            if (node.Text == "+" || node.Text == "-" || node.Text == "*" || node.Text == "/")
            {
                if ((left != CondType.Number && left != CondType.Unknown) || (right != CondType.Number && right != CondType.Unknown))
                    issues.Add(new CondValidationIssue("bool in arithmetic"));
                return CondType.Number;
            }
            if ((left != CondType.Number && left != CondType.Unknown) || (right != CondType.Number && right != CondType.Unknown))
                issues.Add(new CondValidationIssue("comparison requires numbers"));
            return CondType.Bool;
        }

        private static string DescribeArity(CondFuncDef fn)
        {
            return fn.MinArgs == fn.MaxArgs ? fn.MinArgs.ToString() : fn.MinArgs + ".." + fn.MaxArgs;
        }

        private static void CollectDomains(CondNode node, HashSet<string> set)
        {
            if (node == null) return;
            if (node.Kind == CondKind.Identifier)
            {
                if (node.Text != null && node.Text.StartsWith("flag.", StringComparison.Ordinal))
                    set.Add(CondDict.DomainQuest);
                else if (CondDict.TryGetVar(node.Text, out var varDef) && !string.IsNullOrEmpty(varDef.Domain))
                    set.Add(varDef.Domain);
            }
            else if (node.Kind == CondKind.Call && CondDict.TryGetFunc(node.Text, out var fn) && !string.IsNullOrEmpty(fn.Domain))
                set.Add(fn.Domain);
            CollectDomains(node.Left, set);
            CollectDomains(node.Right, set);
            if (node.Args != null)
                for (int i = 0; i < node.Args.Count; i++) CollectDomains(node.Args[i], set);
        }

        private static void CollectIdsWalk(CondNode node, List<CondIdRef> list)
        {
            if (node == null) return;
            if (node.Kind == CondKind.Call && CondDict.TryGetFunc(node.Text, out var fn) && !string.IsNullOrEmpty(fn.IdKind) && node.Args.Count > 0 && node.Args[0].Type == CondType.String)
                list.Add(new CondIdRef(fn.IdKind, node.Args[0].Text ?? ""));
            CollectIdsWalk(node.Left, list);
            CollectIdsWalk(node.Right, list);
            if (node.Args != null)
                for (int i = 0; i < node.Args.Count; i++) CollectIdsWalk(node.Args[i], list);
        }

        private static void CollectClaimed(CondNode node, List<string> ids)
        {
            if (node == null) return;
            if (node.Kind == CondKind.Call && node.Text == "quest.claimed" && node.Args.Count > 0)
                ids.Add(node.Args[0].Text ?? "");
            CollectClaimed(node.Left, ids);
            CollectClaimed(node.Right, ids);
            if (node.Args != null)
                for (int i = 0; i < node.Args.Count; i++) CollectClaimed(node.Args[i], ids);
        }
    }
}
