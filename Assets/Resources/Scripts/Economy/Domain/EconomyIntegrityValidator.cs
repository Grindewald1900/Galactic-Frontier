using System.Collections.Generic;
using System.Text;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Ensures catalog items have sources and sinks, and acquire tips match real recipes/shop rows.
    /// </summary>
    public static class EconomyIntegrityValidator
    {
        public sealed class Issue
        {
            public string Code;
            public string ItemId;
            public string Message;
        }

        public sealed class Report
        {
            public readonly List<Issue> Issues = new List<Issue>();
            public bool Ok => Issues.Count == 0;

            public string ToMarkdown()
            {
                var sb = new StringBuilder();
                sb.AppendLine("# Economy integrity");
                sb.AppendLine();
                sb.AppendLine(Ok ? "**PASS**" : $"**FAIL** — {Issues.Count} issue(s).");
                sb.AppendLine();
                foreach (var i in Issues)
                {
                    sb.Append("- `").Append(i.Code).Append("` @ `").Append(i.ItemId).Append("`: ")
                        .Append(i.Message).AppendLine();
                }

                return sb.ToString();
            }
        }

        public static Report Validate()
        {
            var report = new Report();
            var sources = BuildSources();
            var sinks = BuildSinks();

            foreach (var kv in ItemCatalog.All)
            {
                var id = kv.Key;
                var def = kv.Value;
                if (def == null) continue;

                if (!sources.Contains(id))
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "no_source",
                        ItemId = id,
                        Message = "No gather/recipe/shop/combat/module source."
                    });
                }

                if (!sinks.Contains(id) && def.resourceTier != ResourceTier.Gear)
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "no_sink",
                        ItemId = id,
                        Message = "No recipe input / soft shop sink."
                    });
                }

                foreach (var src in ItemAcquireCatalog.ForItem(id))
                {
                    if (src == null) continue;
                    if (src.kind == ItemAcquireKind.Craft && RecipeCatalog.Get(src.recipeId) == null)
                    {
                        report.Issues.Add(new Issue
                        {
                            Code = "bad_acquire_recipe",
                            ItemId = id,
                            Message = "Acquire craft tip references missing recipe '" + src.recipeId + "'."
                        });
                    }

                    if (src.kind == ItemAcquireKind.Market && EconomyBudgetRules.ShopBuyPrice(id) <= 0)
                    {
                        report.Issues.Add(new Issue
                        {
                            Code = "bad_acquire_market",
                            ItemId = id,
                            Message = "Acquire claims Market but budget shop table has no buy price."
                        });
                    }
                }
            }

            foreach (var recipe in RecipeCatalog.All)
            {
                if (recipe == null) continue;
                if (ItemCatalog.Get(recipe.outputDefId) == null)
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "recipe_bad_output",
                        ItemId = recipe.recipeId,
                        Message = "Output '" + recipe.outputDefId + "' missing from ItemCatalog."
                    });
                }

                if (recipe.inputs == null) continue;
                foreach (var input in recipe.inputs)
                {
                    if (input == null) continue;
                    if (ItemCatalog.Get(input.itemDefId) == null)
                    {
                        report.Issues.Add(new Issue
                        {
                            Code = "recipe_bad_input",
                            ItemId = recipe.recipeId,
                            Message = "Input '" + input.itemDefId + "' missing from ItemCatalog."
                        });
                    }
                }
            }

            return report;
        }

        private static HashSet<string> BuildSources()
        {
            var set = new HashSet<string>();
            foreach (var node in GatherNodeCatalog.All)
            {
                if (node != null && !string.IsNullOrEmpty(node.outputDefId))
                    set.Add(node.outputDefId);
            }

            foreach (var recipe in RecipeCatalog.All)
            {
                if (recipe != null && !string.IsNullOrEmpty(recipe.outputDefId))
                    set.Add(recipe.outputDefId);
            }

            foreach (var id in EconomyBudgetRules.ShopItemIds())
                set.Add(id);

            // Combat / facility / quest endpoints not fully listed in gather/recipe.
            set.Add("mat_scrap");
            set.Add("con_recruit_ticket");
            set.Add(FacilityItemIds.Armor);
            set.Add(FacilityItemIds.Reactor);
            set.Add(FacilityItemIds.Cargo);
            set.Add(FacilityItemIds.Synth);
            set.Add("eq_shield_vest");
            set.Add("eq_scope");
            set.Add("eq_gather_drill");
            set.Add("eq_energy_pack");
            set.Add(EconomyConstants.NavShardDefId); // quest / elite midgame source
            return set;
        }

        private static HashSet<string> BuildSinks()
        {
            var set = new HashSet<string>();
            foreach (var recipe in RecipeCatalog.All)
            {
                if (recipe?.inputs == null) continue;
                foreach (var input in recipe.inputs)
                {
                    if (input != null && !string.IsNullOrEmpty(input.itemDefId))
                        set.Add(input.itemDefId);
                }
            }

            set.Add(EconomyConstants.RepairKitDefId);
            set.Add("con_field_ration");
            set.Add("con_recruit_ticket");
            set.Add("mat_scrap");
            set.Add("mat_crystal_sand"); // charged core / nano thread
            set.Add("mat_fungal");
            set.Add("mat_biofiber");
            set.Add("mat_energy_cell");
            set.Add(EconomyConstants.NavShardDefId); // line/ship high-tier sink (midgame)
            return set;
        }
    }
}
