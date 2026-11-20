using System.Linq;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Cond;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestCondTests
    {
        private static CondEvalContext Ctx(FakeQuestWorld world = null, QuestStateV2 state = null, string questId = "") =>
            new CondEvalContext { World = world ?? new FakeQuestWorld(), State = state ?? new QuestStateV2(), CurrentQuestId = questId };

        private static CondNode P(string s) => CondParser.Parse(s);
        private static bool Ev(string s, CondEvalContext c = null) => CondEvaluator.Evaluate(P(s), c ?? Ctx());
        private static double EvN(string s, CondEvalContext c = null) => CondEvaluator.EvaluateNumber(P(s), c ?? Ctx());

        [Test] public void Lexer_SplitsOpsStringsAndIdents()
        {
            var t = CondLexer.Lex("flag.prologueWon && item.count('mat_scrap') >= 2");
            Assert.AreEqual(CondTokenKind.Ident, t[0].Kind);
            Assert.AreEqual("flag", t[0].Text);
            Assert.AreEqual(".", t[1].Text);
            Assert.AreEqual("&&", t[3].Text);
            Assert.AreEqual(CondTokenKind.String, t[8].Kind);
            Assert.AreEqual("mat_scrap", t[8].Text);
            Assert.AreEqual(">=", t[10].Text);
        }

        [Test] public void Lexer_RejectsUnterminatedString()
        {
            Assert.Throws<System.FormatException>(() => CondLexer.Lex("item.count('nope"));
        }

        [Test] public void Parser_Precedence_AndBindsTighterThanOr()
        {
            var n = P("false || true && false");
            Assert.AreEqual("||", n.Text);
            Assert.AreEqual("&&", n.Right.Text);
            Assert.IsFalse(Ev("false || true && false"));
            Assert.IsTrue(Ev("(false || true) && true"));
        }

        [Test] public void Parser_ComparisonVsArithmetic()
        {
            Assert.IsTrue(Ev("1 + 2 * 3 == 7"));
            Assert.IsTrue(Ev("(1 + 2) * 3 == 9"));
            Assert.IsTrue(Ev("8 / 2 + 1 == 5"));
        }

        [Test] public void Parser_ParenthesesAndUnaryNot()
        {
            Assert.IsTrue(Ev("!(false || false)"));
            Assert.IsFalse(Ev("!(true && true)"));
        }

        [Test] public void Parser_UnaryMinus()
        {
            Assert.AreEqual(-3, EvN("-3"));
            Assert.AreEqual(-4, EvN("-(1+3)"));
        }

        [Test] public void Eval_ShortCircuitAnd_SkipsRight()
        {
            int warns = 0;
            var ctx = Ctx();
            ctx.Warning = _ => warns++;
            Assert.IsFalse(Ev("false && unknown.thing", ctx));
            Assert.AreEqual(0, warns);
        }

        [Test] public void Eval_ShortCircuitOr_SkipsRight()
        {
            int warns = 0;
            var ctx = Ctx();
            ctx.Warning = _ => warns++;
            Assert.IsTrue(Ev("true || unknown.thing", ctx));
            Assert.AreEqual(0, warns);
        }

        [Test] public void Const_GridAndEdgeValues()
        {
            Assert.AreEqual(0, EvN("Unobserved"));
            Assert.AreEqual(1, EvN("Fogged"));
            Assert.AreEqual(2, EvN("Located"));
            Assert.AreEqual(3, EvN("Provisional"));
            Assert.AreEqual(4, EvN("Stable"));
            Assert.AreEqual(0, EvN("EdgeUnknown"));
            Assert.AreEqual(1, EvN("EdgeProvisional"));
            Assert.AreEqual(2, EvN("EdgeStable"));
        }

        [Test] public void CountTrue_CountsBoolArgs()
        {
            Assert.AreEqual(2, EvN("countTrue(true, false, true)"));
            Assert.IsTrue(Ev("countTrue(true, false, true) >= 2"));
        }

        [Test] public void Flag_KnownReadsState()
        {
            var state = new QuestStateV2 { flags = new QuestFlags { prologueWon = true } };
            Assert.IsTrue(Ev("flag.prologueWon", Ctx(state: state)));
            Assert.IsFalse(Ev("flag.craftedOnce", Ctx(state: state)));
        }

        [Test] public void Flag_UnknownIsValidationError()
        {
            var issues = CondValidator.Validate("flag.notARealFlag");
            Assert.IsTrue(issues.Any(i => i.Message.Contains("Unknown flag")));
        }

        [Test] public void TypeError_BoolInArithmetic()
        {
            var issues = CondValidator.Validate("true + 1");
            Assert.IsTrue(issues.Count > 0);
            Assert.IsTrue(issues.Any(i => i.Message.ToLower().Contains("bool") || i.Message.ToLower().Contains("arithmetic")));
        }

        [Test] public void TypeError_NotRequiresBool()
        {
            var issues = CondValidator.Validate("!3");
            Assert.IsTrue(issues.Count > 0);
        }

        [Test] public void UnknownFunction_IsError()
        {
            var issues = CondValidator.Validate("nope.fn('x')");
            Assert.IsTrue(issues.Any(i => i.Message.Contains("Unknown function")));
        }

        [Test] public void UnknownIdentifier_IsError()
        {
            var issues = CondValidator.Validate("spaceship.laser >= 1");
            Assert.IsTrue(issues.Any(i => i.Message.Contains("Unknown identifier")));
        }

        [Test] public void P2_RejectedInP1Context()
        {
            var issues = CondValidator.Validate("poi.investigated('poi_abyss_relic')", new CondValidationOptions { AllowP2 = false });
            Assert.IsTrue(issues.Any(i => i.Message.Contains("P2")));
        }

        [Test] public void P2_AllowedWhenReserved()
        {
            var issues = CondValidator.Validate("poi.investigated('poi_abyss_relic') && faction.affinity('FactionA') >= 1", new CondValidationOptions { AllowP2 = true });
            Assert.AreEqual(0, issues.Count);
        }

        [Test] public void WorldQueries_ItemRegionBodyShipDeck()
        {
            var w = new FakeQuestWorld();
            w.Items["mat_alloy_plate"] = 4;
            w.Beacons.Add("sec01_mining_spur");
            w.Bodies["body_outer_haven"] = 4;
            w.Modules["mod_scanner"] = 2;
            w.Characters.Add("Asra");
            w.Features.Add("feat_market");
            var c = Ctx(w);
            Assert.IsTrue(Ev("item.count('mat_alloy_plate') >= 4", c));
            Assert.IsTrue(Ev("region.beacon('sec01_mining_spur')", c));
            Assert.IsTrue(Ev("body.state('body_outer_haven') >= Stable", c));
            Assert.IsTrue(Ev("ship.module('mod_scanner') >= 2", c));
            Assert.IsTrue(Ev("deck.hasCharacter('Asra')", c));
            Assert.IsTrue(Ev("feature.unlocked('feat_market')", c));
        }

        [Test] public void QcAndStat_UseDocumentedKeys()
        {
            var state = new QuestStateV2();
            state.stats.Add(new QuestCounter { key = QuestCounterKeys.Craft("mat_alloy_plate"), value = 4 });
            var rec = new QuestRecord { id = "n08_asra_weld_mesh" };
            rec.counters.Add(new QuestCounter { key = QuestCounterKeys.Craft("mat_alloy_plate"), value = 2 });
            state.records.Add(rec);
            var c = Ctx(state: state, questId: "n08_asra_weld_mesh");
            Assert.AreEqual(4, EvN("stat.craft('mat_alloy_plate')", c));
            Assert.AreEqual(2, EvN("qc.craft('mat_alloy_plate')", c));
        }

        [Test] public void FeatureFlag_AlwaysFalseInP1()
        {
            Assert.IsFalse(Ev("feature.flag('poi_investigate')"));
            Assert.IsFalse(QuestFeatureGates.IsOn("faction_affinity"));
        }

        [Test] public void Progress_AndSplitsNumericAndBool()
        {
            var w = new FakeQuestWorld();
            w.Items["mat_alloy_plate"] = 2;
            var state = new QuestStateV2();
            var rec = new QuestRecord { id = "n08" };
            rec.counters.Add(new QuestCounter { key = QuestCounterKeys.Craft("mat_alloy_plate"), value = 4 });
            state.records.Add(rec);
            var lines = CondEvaluator.Progress(P("qc.craft('mat_alloy_plate') >= 4 && item.count('mat_alloy_plate') >= 4"), Ctx(w, state, "n08"));
            Assert.AreEqual(2, lines.Count);
            Assert.IsFalse(lines[0].IsBool);
            Assert.AreEqual(4, lines[0].Current);
            Assert.AreEqual(4, lines[0].Target);
            Assert.IsTrue(lines[0].Done);
            Assert.AreEqual(2, lines[1].Current);
            Assert.IsFalse(lines[1].Done);
        }

        [Test] public void Progress_TopLevelOrPicksClosest()
        {
            var w = new FakeQuestWorld();
            w.Items["a"] = 1;
            w.Items["b"] = 3;
            var lines = CondEvaluator.Progress(P("item.count('a') >= 4 || item.count('b') >= 4"), Ctx(w));
            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual(3, lines[0].Current);
            Assert.AreEqual(4, lines[0].Target);
            Assert.IsFalse(lines[0].Done);
        }

        [Test] public void Progress_BoolBranch()
        {
            var state = new QuestStateV2 { flags = new QuestFlags { prologueWon = true } };
            var lines = CondEvaluator.Progress(P("flag.prologueWon"), Ctx(state: state));
            Assert.AreEqual(1, lines.Count);
            Assert.IsTrue(lines[0].IsBool);
            Assert.IsTrue(lines[0].Done);
        }

        [Test] public void DirtyDomains_CollectedFromExpr()
        {
            var d = CondValidator.CollectDirtyDomains(P("item.count('x') >= 1 && region.beacon('r') && flag.prologueWon"));
            CollectionAssert.Contains(d.ToArray(), CondDict.DomainInventory);
            CollectionAssert.Contains(d.ToArray(), CondDict.DomainWorld);
            CollectionAssert.Contains(d.ToArray(), CondDict.DomainQuest);
        }

        [Test] public void GoalVolatile_DetectsItemCountAndCredits()
        {
            Assert.IsTrue(CondValidator.ReferencesItemCountOrCredits(P("item.count('x') >= 1")));
            Assert.IsTrue(CondValidator.ReferencesItemCountOrCredits(P("credits >= 60")));
            Assert.IsFalse(CondValidator.ReferencesItemCountOrCredits(P("qc.craft('x') >= 4")));
        }

        [Test] public void ContainsRegionBeacon_FindsNestedCall()
        {
            var n = P("quest.claimed('x') && region.beacon('sec01_frontier_boss')");
            Assert.IsTrue(CondValidator.ContainsRegionBeacon(n, "sec01_frontier_boss"));
            Assert.IsFalse(CondValidator.ContainsRegionBeacon(n, "sec01_outer_belt"));
        }

        [Test] public void BodiesAtLeast_ConstArgument()
        {
            var w = new FakeQuestWorld();
            w.Bodies["a"] = 2; w.Bodies["b"] = 2; w.Bodies["c"] = 1; w.Bodies["d"] = 2;
            Assert.AreEqual(3, EvN("bodies.atLeast(Located)", Ctx(w)));
            Assert.IsTrue(Ev("bodies.atLeast(Located) >= 3", Ctx(w)));
        }

        [Test] public void Comparisons_InequalityOps()
        {
            Assert.IsTrue(Ev("3 > 2"));
            Assert.IsTrue(Ev("2 < 3"));
            Assert.IsTrue(Ev("2 <= 2"));
            Assert.IsTrue(Ev("2 != 3"));
            Assert.IsFalse(Ev("2 == 3"));
        }

        [Test] public void QuestClaimedAndActive_FromState()
        {
            var state = new QuestStateV2();
            state.records.Add(new QuestRecord { id = "m01_runaway_return", claimCount = 1, status = (int)QuestLifecycle.Claimed });
            state.records.Add(new QuestRecord { id = "m02_personnel_beacon", status = (int)QuestLifecycle.Active });
            var c = Ctx(state: state);
            Assert.IsTrue(Ev("quest.claimed('m01_runaway_return')", c));
            Assert.IsTrue(Ev("quest.active('m02_personnel_beacon')", c));
            Assert.IsFalse(Ev("quest.active('m01_runaway_return')", c));
        }

        [Test] public void LegacyClaimedAndDialoguePlayed()
        {
            var state = new QuestStateV2();
            state.legacyClaimedIds.Add("ob_formation");
            state.playedDialogueIds.Add("ch1_wake");
            var c = Ctx(state: state);
            Assert.IsTrue(Ev("legacy.claimed('ob_formation')", c));
            Assert.IsTrue(Ev("dialogue.played('ch1_wake')", c));
        }

        [Test] public void CountTrue_WrongArgType()
        {
            var issues = CondValidator.Validate("countTrue(3)");
            Assert.IsTrue(issues.Count > 0);
        }

        [Test] public void ItemCount_ArityError()
        {
            var issues = CondValidator.Validate("item.count()");
            Assert.IsTrue(issues.Count > 0);
        }

        [Test] public void DivisionByZero_ReturnsZero()
        {
            Assert.AreEqual(0, EvN("8 / 0"));
        }

        [Test] public void TrueLiteralAndFalse()
        {
            Assert.IsTrue(Ev("true"));
            Assert.IsFalse(Ev("false"));
        }

        [Test] public void LineBuiltAndAnyBuilt()
        {
            var w = new FakeQuestWorld();
            w.BuiltLines.Add("line_metal");
            w.LineMaxTier = 2;
            var c = Ctx(w);
            Assert.IsTrue(Ev("line.built('line_metal')", c));
            Assert.IsTrue(Ev("line.anyBuilt", c));
            Assert.AreEqual(1, EvN("line.builtCount", c));
            Assert.AreEqual(2, EvN("line.maxTier", c));
        }

        [Test] public void CreditsAndPlayerAndIdle()
        {
            var w = new FakeQuestWorld { Credits = 80, PlayerLevel = 5, IdlePendingCount = 0 };
            Assert.IsTrue(Ev("credits >= 60 && player.level >= 1 && idle.pendingCount == 0", Ctx(w)));
        }

        [Test] public void FormationAndDeckVars()
        {
            var w = new FakeQuestWorld { DeckHasMember = true, AsraFront = true, ColeBack = true, DecksUnlocked = 2 };
            Assert.IsTrue(Ev("deck.hasMember && formation.asraFront && formation.coleBack && deck.unlockedCount >= 2", Ctx(w)));
        }

        [Test] public void ParseError_UnbalancedParen()
        {
            Assert.Throws<System.FormatException>(() => P("(true && false"));
        }

        [Test] public void N08_UpdatedGoalParsesAndValidates()
        {
            const string goal = "qc.craft('mat_alloy_plate') >= 4 && item.count('mat_alloy_plate') >= 4";
            var ast = P(goal);
            Assert.AreEqual(0, CondValidator.Validate(ast).Count);
            var w = new FakeQuestWorld();
            w.Items["mat_alloy_plate"] = 4;
            var state = new QuestStateV2();
            var rec = new QuestRecord { id = "n08_asra_weld_mesh" };
            rec.counters.Add(new QuestCounter { key = QuestCounterKeys.Craft("mat_alloy_plate"), value = 4 });
            state.records.Add(rec);
            Assert.IsTrue(Ev(goal, Ctx(w, state, "n08_asra_weld_mesh")));
        }

        [Test] public void Catalog_All75TriggersAndGoalsParseAndValidate()
        {
            var file = QuestCatalogTestUtil.LoadCatalog();
            Assert.AreEqual(75, file.quests.Count);
            int errors = 0;
            string first = "";
            foreach (var q in file.quests)
            {
                bool p2 = q.P1Status == QuestP1Status.Reserved;
                foreach (var field in new[] { q.trigger, q.goal })
                {
                    try
                    {
                        var issues = CondValidator.Validate(P(field), new CondValidationOptions { AllowP2 = p2 });
                        if (issues.Count > 0)
                        {
                            errors++;
                            if (first == "") first = q.id + ": " + issues[0].Message + " :: " + field;
                        }
                    }
                    catch (System.Exception ex)
                    {
                        errors++;
                        if (first == "") first = q.id + " parse " + ex.Message + " :: " + field;
                    }
                }
            }
            var n08 = file.quests.Find(x => x.id == "n08_asra_weld_mesh");
            Assert.IsNotNull(n08);
            Assert.AreEqual("qc.craft('mat_alloy_plate') >= 4 && item.count('mat_alloy_plate') >= 4", n08.goal);
            Assert.AreEqual(0, errors, first);
        }

        [Test] public void CountTrue_RealMainlineExpr()
        {
            var w = new FakeQuestWorld();
            w.Beacons.Add("sec01_mining_spur");
            const string e = "countTrue(region.beacon('sec01_mining_spur'), region.beacon('sec01_convoy_lane'), region.beacon('sec01_quantum_rift')) >= 1";
            Assert.AreEqual(0, CondValidator.Validate(e).Count);
            Assert.IsTrue(Ev(e, Ctx(w)));
        }
    }
}
