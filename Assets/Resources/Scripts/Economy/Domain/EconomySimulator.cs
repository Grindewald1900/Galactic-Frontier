using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Deterministic early-game resource curve: gather → salvage parts → stamp alloy → repair kits,
    /// with a flat combat kit sink. EditMode / CLI friendly (no UnityEngine).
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
                ["con_repair_kit"] = 0
            };
            int credits = startCredits;
            var report = new Report();

            for (int h = 1; h <= hours; h++)
            {
                int chapter = h <= 1 ? 1 : h <= 3 ? 2 : 3;
                // Per-hour gather (integer cycles)
                int cycles = 3600 / EconomyConstants.GatherCycleSeconds;
                Add(inv, "mat_iron_ore", 2 * cycles);
                Add(inv, "mat_scrap", chapter == 1 ? 24 : chapter == 2 ? 30 : 36);
                if (chapter >= 2)
                {
                    Add(inv, "mat_crystal_sand", 2 * cycles);
                    Add(inv, "mat_fungal", 2 * cycles);
                }

                if (chapter >= 3)
                    Add(inv, "mat_energy_cell", 1 * cycles);

                // Prefer crafting: parts → kits → alloy (when spare iron/scrap)
                CraftLoop(inv, "rcp_salvage_parts", cycles);
                CraftLoop(inv, "rcp_make_repair_kit", System.Math.Max(1, cycles / 2));
                CraftLoop(inv, "rcp_stamp_alloy", System.Math.Max(1, cycles / 3));
                CraftLoop(inv, "rcp_smelt_ingot", System.Math.Max(1, cycles / 4));

                // Combat kit sink
                int sink = chapter == 1 ? 2 : chapter == 2 ? 3 : 4;
                int kits = Get(inv, "con_repair_kit");
                int used = System.Math.Min(kits, sink);
                inv["con_repair_kit"] = kits - used;
                // Buy deficit kits from shop if broke on durability needs
                int need = sink - used;
                while (need > 0 && credits >= EconomyBudgetRules.ShopBuyPrice("con_repair_kit"))
                {
                    credits -= EconomyBudgetRules.ShopBuyPrice("con_repair_kit");
                    need--;
                }

                // Soft credit from selling surplus rations path: sell 1 scrap if rich in scrap
                if (Get(inv, "mat_scrap") > 80)
                {
                    inv["mat_scrap"] -= 5;
                    credits += 2; // sellback-ish
                }

                var sample = new HourSample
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
                    Credits = credits
                };
                report.Samples.Add(sample);
            }

            report.Csv = ToCsv(report.Samples);
            report.Markdown = ToMarkdown(report.Samples);
            return report;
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
            sb.AppendLine("hour,chapter,iron_ore,scrap,crystal,fungal,energy,parts,alloy,kits,credits");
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
                    .Append(s.Credits).AppendLine();
            }

            return sb.ToString();
        }

        private static string ToMarkdown(List<HourSample> samples)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Economy simulation");
            sb.AppendLine();
            sb.AppendLine("| Hour | Ch | Iron | Scrap | Crystal | Fungal | Energy | Parts | Alloy | Kits | Credits |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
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
                    .Append(" | ").Append(s.Credits)
                    .AppendLine(" |");
            }

            sb.AppendLine();
            sb.AppendLine("Gather cycle = ")
                .Append(EconomyConstants.GatherCycleSeconds.ToString(CultureInfo.InvariantCulture))
                .AppendLine("s. Craft order: salvage parts → repair kits → stamp alloy → smelt ingot.");
            return sb.ToString();
        }
    }
}
