using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Phase-2 equipment catalog (spec 31 §8). Legacy 8 items keep their old numbers as base stats so
    /// E / Lv1 / ★0 matches the previous EquipmentCombatRules output exactly.
    /// </summary>
    public static class EquipmentV2Catalog
    {
        public const string NpcRivet = "npc_rivet";
        public const string NpcCobaltClaw = "npc_cobalt_claw";

        private static readonly Dictionary<string, EquipDefV2> Defs = new Dictionary<string, EquipDefV2>();
        private static readonly Dictionary<string, AscensionTable> Tables = new Dictionary<string, AscensionTable>();
        private static readonly Dictionary<string, BlueprintDef> Blueprints = new Dictionary<string, BlueprintDef>();
        public static readonly List<EquipSourceEntry> Sources = new List<EquipSourceEntry>();
        public static bool LoadedFromResourcesJson { get; private set; }

        static EquipmentV2Catalog()
        {
            // Legacy gear (parity with old hard-coded values).
            Add(W("eq_pulse_rifle", "rifle", new[] { "Assassin", "Mechanician" }, 4f, 0f, EquipRarity.TierE, EquipRarity.TierC, "bp_pulse_rifle", "asc_rifle"));
            Add(W("eq_plasma_blade", "blade", new[] { "Assassin", "Warrior" }, 5f, 0f, EquipRarity.TierE, EquipRarity.TierC, "bp_plasma_blade", "asc_blade"));
            Add(A("eq_composite_armor", 4f, 0f, "bp_composite_armor"));
            Add(A("eq_shield_vest", 3f, 0f, "bp_shield_vest"));
            Add(Acc("eq_scope", 0.06f, 0f, "bp_scope"));
            Add(Acc("eq_energy_pack", 0.02f, 0f, "bp_energy_pack"));
            Add(Acc("eq_synth_cloak", 0f, 0.05f, "bp_synth_cloak"));
            Add(new EquipDefV2 { itemDefId = "eq_gather_drill", equipSlot = EquipSlot.Tool, baseStats = new EquipStatBlock { gatherCycleCut = 0.15f }, ascensionTableId = "asc_gear", icon = "eq_gather_drill" });
            // New spec reference items (§8.5 base values: weapon atk 6; armor def 6 / hp 40; accessory 0.02).
            Add(W("eq_rail_rifle", "rifle", new[] { "Assassin", "Mechanician" }, 6f, 0.01f, EquipRarity.TierC, EquipRarity.TierA, "bp_rail_rifle", "asc_rifle"));
            Add(W("eq_arc_focus", "focus", new[] { "Magician" }, 6f, 0f, EquipRarity.TierE, EquipRarity.TierB, "bp_arc_focus", "asc_rifle"));
            Add(W("eq_vial_launcher", "launcher", new[] { "Potioneer" }, 6f, 0f, EquipRarity.TierE, EquipRarity.TierB, "bp_vial_launcher", "asc_rifle"));
            Add(W("eq_grav_hammer", "hammer", new[] { "Warrior", "Monster" }, 6f, 0f, EquipRarity.TierE, EquipRarity.TierB, "bp_grav_hammer", "asc_rifle"));
            Add(new EquipDefV2 { itemDefId = "eq_plated_suit", equipSlot = EquipSlot.Armor, baseStats = new EquipStatBlock { defense = 6f, hp = 40f }, rarityMin = EquipRarity.TierE, rarityMax = EquipRarity.TierB, blueprintId = "bp_plated_suit", ascensionTableId = "asc_gear", icon = "eq_armor" });
            Add(new EquipDefV2 { itemDefId = "eq_crit_chip", equipSlot = EquipSlot.Accessory, baseStats = new EquipStatBlock { critical = 0.02f, accuracy = 0.02f }, rarityMin = EquipRarity.TierE, rarityMax = EquipRarity.TierB, blueprintId = "bp_crit_chip", ascensionTableId = "asc_gear", icon = "eq_accessory" });

            // Ascension ★0→★1→★2 (§8.4). Rifle = spec table. Blade swaps plate for titanium and adds edge crystal;
            // armour/accessory (gear) is ~80% of the weapon credit cost with weave fiber instead of coils.
            Tables["asc_rifle"] = T("asc_rifle", 300, 1200,
                new[] { new ItemCost("int_reactor_coil", 2), new ItemCost("mat_alloy_plate", 5) },
                new[] { new ItemCost("int_cobalt_cell", 4), new ItemCost("mat_titanium_alloy", 4) });
            Tables["asc_blade"] = T("asc_blade", 300, 1200,
                new[] { new ItemCost("int_reactor_coil", 2), new ItemCost("mat_titanium_alloy", 2) },
                new[] { new ItemCost("int_cobalt_cell", 3), new ItemCost("int_edge_crystal", 2) });
            Tables["asc_gear"] = T("asc_gear", 240, 960,
                new[] { new ItemCost("int_weave_fiber", 2), new ItemCost("mat_alloy_plate", 4) },
                new[] { new ItemCost("int_cobalt_cell", 2), new ItemCost("mat_titanium_alloy", 4) });

            foreach (var d in Defs.Values)
            {
                if (string.IsNullOrEmpty(d.blueprintId)) continue;
                Blueprints[d.blueprintId] = new BlueprintDef
                {
                    blueprintId = d.blueprintId,
                    fragmentItemId = "bpf_" + d.blueprintId.Substring(3),
                    fragmentsToCombine = 10,
                    recipeId = "rc_" + d.itemDefId,
                    producesItemDefId = d.itemDefId
                };
            }

            // Sources as data (§8.2; phase 2.5 needs ≥1 drop, quest, NPC source).
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "bpf_pulse_rifle", kind = EquipSourceKind.Drop, sourceRef = "idle_cycle", note = "5% fragment per idle cycle" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "eq_pulse_rifle", kind = EquipSourceKind.Drop, sourceRef = "idle_cycle", note = "1.5% equipment (E–C) per idle cycle" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "bp_rail_rifle", kind = EquipSourceKind.Quest, sourceRef = "weekly_blueprint", note = "weekly quest blueprint" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "eq_plated_suit", kind = EquipSourceKind.Quest, sourceRef = "ch1_outer_cleanup", note = "chapter key node, 1 per chapter" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "eq_shield_vest", kind = EquipSourceKind.NpcShop, sourceRef = "npc_starport_merchant", note = "E–D finished goods" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "bp_plated_suit", kind = EquipSourceKind.NpcShop, sourceRef = NpcRivet, note = "unlocked by first ★1" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "bp_rail_rifle", kind = EquipSourceKind.NpcShop, sourceRef = NpcCobaltClaw, note = "unlocked by first ★2" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "eq_rail_rifle", kind = EquipSourceKind.Craft, sourceRef = "rc_eq_rail_rifle", note = "needs bp_rail_rifle" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "int_cobalt_cell", kind = EquipSourceKind.NpcShop, sourceRef = NpcCobaltClaw, note = "advanced material shelf" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "mat_titanium_alloy", kind = EquipSourceKind.NpcShop, sourceRef = NpcCobaltClaw, note = "advanced material shelf" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "int_weave_fiber", kind = EquipSourceKind.NpcShop, sourceRef = NpcRivet, note = "advanced material shelf" });
            Sources.Add(new EquipSourceEntry { itemOrBlueprintId = "int_edge_crystal", kind = EquipSourceKind.NpcShop, sourceRef = NpcCobaltClaw, note = "advanced material shelf" });
        }

        private static EquipDefV2 W(string id, string cls, string[] aff, float atk, float acc, EquipRarity min, EquipRarity max, string bp, string asc) =>
            new EquipDefV2 { itemDefId = id, equipSlot = EquipSlot.Weapon, weaponClass = cls, archetypeAffinity = aff,
                baseStats = new EquipStatBlock { attack = atk, accuracy = acc }, rarityMin = min, rarityMax = max, blueprintId = bp, ascensionTableId = asc, icon = "eq_" + cls };
        private static EquipDefV2 A(string id, float def, float hp, string bp) =>
            new EquipDefV2 { itemDefId = id, equipSlot = EquipSlot.Armor, baseStats = new EquipStatBlock { defense = def, hp = hp }, blueprintId = bp, ascensionTableId = "asc_gear", icon = "eq_armor", rarityMax = EquipRarity.TierC };
        private static EquipDefV2 Acc(string id, float acc, float dodge, string bp) =>
            new EquipDefV2 { itemDefId = id, equipSlot = EquipSlot.Accessory, baseStats = new EquipStatBlock { accuracy = acc, dodge = dodge }, blueprintId = bp, ascensionTableId = "asc_gear", icon = "eq_accessory", rarityMax = EquipRarity.TierC };

        private static AscensionTable T(string id, long c1, long c2, ItemCost[] i1, ItemCost[] i2) =>
            new AscensionTable
            {
                ascensionTableId = id,
                steps = new List<AscensionStep>
                {
                    new AscensionStep { to = 1, levelCap = 20, credits = c1, unlockNpcId = NpcRivet, items = new List<ItemCost>(i1) },
                    new AscensionStep { to = 2, levelCap = 35, credits = c2, unlockNpcId = NpcCobaltClaw, items = new List<ItemCost>(i2) },
                }
            };

        private static void Add(EquipDefV2 d) => Defs[d.itemDefId] = d;

        public static EquipDefV2 Get(string id) => id != null && Defs.TryGetValue(id, out var d) ? d : null;
        public static AscensionTable GetTable(string id) => id != null && Tables.TryGetValue(id, out var t) ? t : null;
        public static BlueprintDef GetBlueprint(string id) => id != null && Blueprints.TryGetValue(id, out var b) ? b : null;
        public static BlueprintDef BlueprintForItem(string itemDefId)
        {
            var d = Get(itemDefId);
            return d == null ? null : GetBlueprint(d.blueprintId);
        }
        public static IEnumerable<EquipDefV2> All => Defs.Values;

        /// <summary>Runtime-only overlay. The C# catalog remains the parity/test fallback.</summary>
        public static void LoadFromResourcesJson(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            var parsed = EquipmentV2CatalogJson.Parse(text);
            if (parsed.items.Count == 0) return;
            Defs.Clear();
            Tables.Clear();
            Blueprints.Clear();
            foreach (var item in parsed.items) Add(item);
            foreach (var table in parsed.tables) Tables[table.ascensionTableId] = table;
            foreach (var d in Defs.Values)
            {
                if (string.IsNullOrEmpty(d.blueprintId)) continue;
                Blueprints[d.blueprintId] = new BlueprintDef
                {
                    blueprintId = d.blueprintId,
                    fragmentItemId = "bpf_" + d.blueprintId.Substring(3),
                    fragmentsToCombine = 10,
                    recipeId = "rc_" + d.itemDefId,
                    producesItemDefId = d.itemDefId
                };
            }
            LoadedFromResourcesJson = true;
        }
    }
}
