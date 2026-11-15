using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Deterministic resource curve through midgame (chapters 1–6): gather → craft → kit sink,
    /// plus nav-shard inflow and module/line upgrade sinks after chapter 3.
    /// </summary>
    public static class EconomySimulator
    {
        public sealed class HourSample
        {
            public int Hour;
            public int Chapter;
            public int IronOre;
            public int Scrap;
            public int Crystal;
            public int Fungal;
            public int Energy;
            public int Parts;
            public int Alloy;
            public int Kits;
            public int NavShards;
            public int Credits;
        }

        public sealed class Report
        {
            public readonly List<HourSample> Samples = new List<HourSample>();
            public string Csv;
            public string Markdown;
        }

        public static Report Run(int hours, int startCredits = 200)
        {
            if (hours < 1) hours = 1;
            if (hours > 72) hours = 72;

            var inv = new Dictionary<string, int>
            {
                ["mat_iron_ore"] = 0,
                ["mat_scrap"] = 10,
                ["mat_crystal_sand"] = 0,
                ["mat_fungal"] = 0,
                ["mat_energy_cell"] = 0,
                ["mat_repair_parts"] = 0,
                ["mat_alloy_plate"] = 0,
                ["con_repair_kit"] = 0,
                [EconomyConstants.NavShardDefId] = 0
            };
            int credits = startCredits;
            var report = new Report();

            for (int h = 1; h <= hours; h++)
            {
                int chapter = MidgameEconomyRules.ChapterForHour(h);
                int cycles = 3600 / EconomyConstants.GatherCycleSeconds;
                Add(inv, "mat_iron_ore", 2 * cycles);
                Add(inv, "mat_scrap", ScrapPerHour(chapter));
                if (chapter >= 2)
                {
                    Add(inv, "mat_crystal_sand", 2 * cycles);
                    Add(inv, "mat_fungal", 2 * cycles);
                }

                if (chapter >= 3)
                    Add(inv, "mat_energy_cell", 1 * cycles);

                // Midgame rare inflow (quest seeds + elite average), capped later by sinks.
                if (chapter >= 4)
                    Add(inv, EconomyConstants.NavShardDefId, NavShardInflow(chapter));

                int craftBatches = chapter >= 5 ? cycles + cycles / 4 : cycles;
                CraftLoop(inv, "rcp_salvage_parts", craftBatches);
                CraftLoop(inv, "rcp_make_repair_kit", System.Math.Max(1, craftBatches / 2));
                CraftLoop(inv, "rcp_stamp_alloy", System.Math.Max(1, craftBatches / 3));
                CraftLoop(inv, "rcp_smelt_ingot", System.Math.Max(1, craftBatches / 4));

                int sink = KitSinkPerHour(chapter);
                int kits = Get(inv, "con_repair_kit");
                int used = System.Math.Min(kits, sink);
                inv["con_repair_kit"] = kits - used;
                int need = sink - used;
                while (need > 0 && credits >= EconomyBudgetRules.ShopBuyPrice("con_repair_kit"))
                {
                    credits -= EconomyBudgetRules.ShopBuyPrice("con_repair_kit");
                    need--;
                }

                // Ch5–6: field rations keep a continuous sortie-prep sink (matches CH-18 teaching).
                if (chapter >= 5)
                {
                    Add(inv, ConsumableRules.FieldRationDefId, chapter >= 6 ? 2 : 1);
                    int rations = Get(inv, ConsumableRules.FieldRationDefId);
                    int rationSink = chapter >= 6 ? 2 : 1;
                    int spent = System.Math.Min(rations, rationSink);
                    inv[ConsumableRules.FieldRationDefId] = rations - spent;
                }

                // Midgame sinks: one module-style scrap+shard burn + occasional line upgrade.
                if (chapter >= 4)
                    ApplyMidgameSinks(inv, ref credits, chapter, h);

                if (Get(inv, "mat_scrap") > 80)
                {
                    inv["mat_scrap"] -= 5;
                    credits += 2;
                }

                // Soft cap: sell surplus iron when warehouse would explode (anti-overflow).
                if (Get(inv, "mat_iron_ore") > 2000)
                {
                    inv["mat_iron_ore"] -= 100;
                    credits += 20;
                }

                report.Samples.Add(new HourSample
                {
                    Hour = h,
                    Chapter = chapter,
                    IronOre = Get(inv, "mat_iron_ore"),
                    Scrap = Get(inv, "mat_scrap"),
                    Crystal = Get(inv, "mat_crystal_sand"),
                    Fungal = Get(inv, "mat_fungal"),
                    Energy = Get(inv, "mat_energy_cell"),
                    Parts = Get(inv, "mat_repair_parts"),
                    Alloy = Get(inv, "mat_alloy_plate"),
                    Kits = Get(inv, "con_repair_kit"),
                    NavShards = Get(inv, EconomyConstants.NavShardDefId),
                    Credits = credits
                });
            }

            report.Csv = ToCsv(report.Samples);
            report.Markdown = ToMarkdown(report.Samples);
            return report;
        }

        private static int ScrapPerHour(int chapter) => chapter switch
        {
            1 => 24,
            2 => 30,
            3 => 36,
            4 => 48,
            5 => 54,
            _ => 60
        };

        private static int KitSinkPerHour(int chapter) => chapter switch
        {
            1 => 2,
            2 => 3,
            3 => 4,
            4 => 5,
            5 => 6,
            _ => 7
        };

        private static int NavShardInflow(int chapter) => chapter switch
        {
            4 => 1, // ~0.5–1 from elites/quests averaged per hour of active play
            5 => 1,
            _ => 0 // ch6: inflow ≤ sink; rare stockpile quest uses inventory, not passive drip
        };

        private static void ApplyMidgameSinks(Dictionary<string, int> inv, ref int credits, int chapter, int hour)
        {
            // Every hour: burn scrap as if upgrading one mid-tier module step.
            int nextLevel = chapter + 2; // ch4→6, ch5→7, ch6→8
            int scrapCost = 12 * nextLevel;
            if (nextLevel >= MidgameEconomyRules.ModuleNavShardMinLevel)
                scrapCost = (scrapCost * 3 + 1) / 2;
            int shardCost = MidgameEconomyRules.NavShardCostForModule(nextLevel);
            int creditCost = 14 * nextLevel;
            if (nextLevel >= MidgameEconomyRules.ModuleNavShardMinLevel)
                creditCost = (creditCost * 3 + 1) / 2;

            if (Get(inv, "mat_scrap") >= scrapCost && credits >= creditCost
                && Get(inv, EconomyConstants.NavShardDefId) >= shardCost)
            {
                inv["mat_scrap"] -= scrapCost;
                credits -= creditCost;
                if (shardCost > 0)
                    inv[EconomyConstants.NavShardDefId] -= shardCost;
            }

            // Every 3rd hour in ch4–5: pay a line upgrade batch (iron+scrap+shard).
            if (chapter >= 4 && chapter <= 5 && hour % 3 == 0)
            {
                int tier = chapter == 4 ? 1 : 2;
                int iron = 10 * tier;
                int scrap = 5 * tier;
                int shards = MidgameEconomyRules.NavShardCostForLineUpgrade(tier);
                if (Get(inv, "mat_iron_ore") >= iron
                    && Get(inv, "mat_scrap") >= scrap
                    && Get(inv, EconomyConstants.NavShardDefId) >= shards)
                {
                    inv["mat_iron_ore"] -= iron;
                    inv["mat_scrap"] -= scrap;
                    if (shards > 0)
                        inv[EconomyConstants.NavShardDefId] -= shards;
                }
            }
        }

        private static void CraftLoop(Dictionary<string, int> inv, string recipeId, int maxBatches)
        {
            var recipe = RecipeCatalog.Get(recipeId);
            if (recipe?.inputs == null || maxBatches <= 0) return;
            for (int i = 0; i < maxBatches; i++)
            {
                if (!CanAfford(inv, recipe.inputs)) break;
                foreach (var input in recipe.inputs)
                    inv[input.itemDefId] = Get(inv, input.itemDefId) - input.quantity;
                Add(inv, recipe.outputDefId, recipe.outputQty);
            }
        }

        private static bool CanAfford(Dictionary<string, int> inv, RecipeInput[] inputs)
        {
            foreach (var input in inputs)
            {
                if (input == null) return false;
                if (Get(inv, input.itemDefId) < input.quantity) return false;
            }

            return true;
        }

        private static void Add(Dictionary<string, int> inv, string id, int qty)
        {
            if (string.IsNullOrEmpty(id) || qty == 0) return;
            inv[id] = Get(inv, id) + qty;
        }

        private static int Get(Dictionary<string, int> inv, string id) =>
            inv.TryGetValue(id, out var v) ? v : 0;

        private static string ToCsv(List<HourSample> samples)
        {
            var sb = new StringBuilder();
            sb.AppendLine("hour,chapter,iron_ore,scrap,crystal,fungal,energy,parts,alloy,kits,nav_shards,credits");
            foreach (var s in samples)
            {
                sb.Append(s.Hour).Append(',')
                    .Append(s.Chapter).Append(',')
                    .Append(s.IronOre).Append(',')
                    .Append(s.Scrap).Append(',')
                    .Append(s.Crystal).Append(',')
                    .Append(s.Fungal).Append(',')
                    .Append(s.Energy).Append(',')
                    .Append(s.Parts).Append(',')
                    .Append(s.Alloy).Append(',')
                    .Append(s.Kits).Append(',')
                    .Append(s.NavShards).Append(',')
                    .Append(s.Credits).AppendLine();
            }

            return sb.ToString();
        }

        private static string ToMarkdown(List<HourSample> samples)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Economy simulation (chapters 1–6)");
            sb.AppendLine();
            sb.AppendLine("| Hour | Ch | Iron | Scrap | Crystal | Fungal | Energy | Parts | Alloy | Kits | Nav | Credits |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (var s in samples)
            {
                sb.Append("| ").Append(s.Hour)
                    .Append(" | ").Append(s.Chapter)
                    .Append(" | ").Append(s.IronOre)
                    .Append(" | ").Append(s.Scrap)
                    .Append(" | ").Append(s.Crystal)
                    .Append(" | ").Append(s.Fungal)
                    .Append(" | ").Append(s.Energy)
                    .Append(" | ").Append(s.Parts)
                    .Append(" | ").Append(s.Alloy)
                    .Append(" | ").Append(s.Kits)
                    .Append(" | ").Append(s.NavShards)
                    .Append(" | ").Append(s.Credits)
                    .AppendLine(" |");
            }

            sb.AppendLine();
            sb.AppendLine("Gather cycle = ")
                .Append(EconomyConstants.GatherCycleSeconds.ToString(CultureInfo.InvariantCulture))
                .AppendLine("s. Midgame sinks: module scrap/credit/nav-shard + line upgrade batches.");
            return sb.ToString();
        }
    }
}
