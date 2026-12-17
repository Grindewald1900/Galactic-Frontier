using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain.Outfits;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Embedded item catalog: stackable resources + equipment/modules (P3 §4.2).</summary>
    public static class ItemCatalog
    {
        private static readonly Dictionary<string, ItemDef> ById = new Dictionary<string, ItemDef>();
        private static bool loaded;

        public static IReadOnlyDictionary<string, ItemDef> All
        {
            get
            {
                Ensure();
                return ById;
            }
        }

        public static ItemDef Get(string itemDefId)
        {
            Ensure();
            if (string.IsNullOrEmpty(itemDefId)) return null;
            return ById.TryGetValue(itemDefId, out var d) ? d : null;
        }

        public static bool IsStackable(string itemDefId)
        {
            var d = Get(itemDefId);
            return d == null || d.stackable;
        }

        public static bool IsEquipment(string itemDefId)
        {
            var d = Get(itemDefId);
            return d != null && (d.category == ItemCategory.Equipment || d.category == ItemCategory.ShipModule);
        }

        private static void Ensure()
        {
            if (loaded) return;
            loaded = true;
            void Add(ItemDef d) => ById[d.itemDefId] = d;

            // --- Raw ores (tier Raw) ---
            Add(Mat(
                "mat_scrap", "Scrap", "废料",
                "Twisted hull fragments and entropy-scored plating salvaged from Severance wrecks. Cheap filler for early smelting.",
                "断航残骸上拆下的扭曲壳体与被熵雾灼蚀的板材。廉价填料，适合早期精炼。",
                "res_scrap", 1, ResourceTier.Raw));
            Add(Mat(
                "mat_iron_ore", "Iron Ore", "铁矿",
                "Dense ore pulled from Frontier VII outer-belt veins. The backbone of the metal workshop chain.",
                "从第七前沿外缘带矿脉采出的致密矿石。金属工坊链的基础原料。",
                "res_iron", 2, ResourceTier.Raw));
            Add(Mat(
                "mat_crystal_sand", "Crystal Sand", "晶砂",
                "Fine refractive grit that still resonates with dead Astral Grid harmonics. Feeds energy cores.",
                "仍微微共振着航网残波的折射细砂。充能与能源链的关键原料。",
                "res_crystal", 3, ResourceTier.Raw));
            Add(Mat(
                "mat_fungal", "Fungal Mat", "菌毯",
                "Spore-rich biomass mats harvested from mining-spur caverns. Feedstock for synth weaving.",
                "矿脉支线洞穴中采收的富孢子生物毯。合成编织链的原料。",
                "res_organic", 2, ResourceTier.Raw));
            Add(Mat(
                "mat_energy_cell", "Energy Cell", "能量芯",
                "Compact cells that hold a short-lived charge. Recovered from rift debris or sold by certified vendors.",
                "能短暂储能的紧凑芯体。多来自裂隙残骸或认证商人货架。",
                "res_energy", 8, ResourceTier.Raw));
            Add(Mat(
                "mat_biofiber", "Biofiber", "生物纤维",
                "Tough organic strands used to bind synth meshes. Common convoy salvage across the frontier lanes.",
                "用于固定合成网的强韧有机纤维。护航航道上常见的打捞物。",
                "res_biofiber", 5, ResourceTier.Raw));
            Add(Mat(
                EconomyConstants.NavShardDefId, "Nav Shard", "航网残片",
                "Fractured mesh crystal recovered from abyss and anchor wrecks. Gates midgame line and ship upgrades — not sold at starports.",
                "从深渊与锚点残骸回收的断裂航网晶片。中后期产线/舰装门槛材料，星港不无限出售。",
                "res_nav_shard", 40, ResourceTier.Refined));

            // --- Refined mats (tier Refined) ---
            Add(Mat(
                "mat_alloy_plate", "Alloy Plate", "合金板",
                "Stamped plating from iron and scrap, or traded at starports. Reinforces frames before armor assembly.",
                "由铁矿与废料冲压，或经星港流通。锻造装甲框架时的加固材料。",
                "res_alloy", 6, ResourceTier.Refined));
            Add(Mat(
                "mat_repair_parts", "Repair Parts", "维修零件",
                "Salvaged fasteners and seals. Crafted from scrap or bought for field repair kits.",
                "从废料拆出的紧固件与密封圈。可自制或外购，组装维修包必备。",
                "res_parts", 4, ResourceTier.Refined));
            Add(Inter(
                "int_refined_ingot", "Refined Ingot", "精炼锭",
                "Smelted metal purged of entropy grit. Ready to be shaped into armor frames.",
                "去除熵雾杂质后的精炼金属锭。可继续锻造成装甲框架。",
                "res_ingot", 10, ResourceTier.Refined));
            Add(Inter(
                "int_charged_core", "Charged Core", "充能核心",
                "A crystal lattice holding a stable charge. The heart of reactor coils and pulse weapons.",
                "保持稳定电荷的晶格核心。反应线圈与脉冲武器的心脏。",
                "res_core", 12, ResourceTier.Refined));
            Add(Inter(
                "int_synth_mesh", "Synth Mesh", "合成网",
                "Woven biofiber mesh with light adaptive weave. Intermediate for nano-thread spinning.",
                "带轻度自适应编织的生物纤维网。抽丝纳米丝前的中间件。",
                "res_mesh", 11, ResourceTier.Refined));

            // --- Components ---
            Add(Inter(
                "int_armor_frame", "Armor Frame", "装甲框架",
                "Rigid chassis ready for composite plating. Marks the last step before wearable armor.",
                "可覆复合板材的刚性骨架。进入可穿戴装甲前的最后中间件。",
                "res_frame", 18, ResourceTier.Component));
            Add(Inter(
                "int_reactor_coil", "Reactor Coil", "反应线圈",
                "Wound coil that meters power from charged cores into ship systems or weapons.",
                "将充能核心的能量导入舰船系统或武器的绕制线圈。",
                "res_coil", 20, ResourceTier.Component));
            Add(Inter(
                "int_nano_thread", "Nano Thread", "纳米丝",
                "Ultra-fine synth filament spun for cloaks, seals, and precision fittings.",
                "抽丝得到的超细合成丝线，用于斗篷、密封与精密装配。",
                "res_thread", 16, ResourceTier.Component));

            // --- Gear / supplies ---
            Add(Con(
                "con_repair_kit", "Repair Kit", "维修包",
                "Field kit that restores equipment durability. Standard Bureau issue for pioneer crews.",
                "恢复装备耐久的野外维修包。开拓局发给舰长编制的标准补给。",
                "res_repair", 12, ResourceTier.Gear));
            Add(Con(
                "con_field_ration", "Field Ration", "军粮",
                "Compressed rations. Use before a sortie for +12% ATK next battle (stack up to 3 charges). Also sells at starports.",
                "压缩口粮。战前使用可获得下场战斗 +12% 攻击（最多叠 3 层）；也可在星港出售。",
                "res_ration", 4, ResourceTier.Gear));
            Add(Con(
                "con_recruit_ticket", "Recruit Ticket", "招募券",
                "Bureau voucher authorizing one pull from the Frontier recruit pool.",
                "开拓局签发的招募凭证，可兑换一次边境征募抽取。",
                "res_ticket", 40, ResourceTier.Gear));

            // --- Equipment (8) ---
            Add(Eq(
                "eq_pulse_rifle", "Pulse Rifle", "脉冲步枪",
                "Standard-issue energy rifle fed by reactor coils. Reliable mid-range firepower for frontier decks.",
                "以反应线圈供能的制式能量步枪。边境卡组可靠的中距火力。",
                EquipSlot.Weapon, 80, "eq_pulse_rifle"));
            Add(Eq(
                "eq_plasma_blade", "Plasma Blade", "等离子刃",
                "Close-quarters blade sheathed in a plasma edge. Favored by shock troopers boarding wrecks.",
                "刃缘覆等离子的近战武器。登舰清残骸时突击队员的偏爱。",
                EquipSlot.Weapon, 70, "eq_plasma_blade"));
            Add(Eq(
                "eq_composite_armor", "Composite Armor", "复合装甲",
                "Layered alloy plating on a forged frame. Core product of the metal workshop chain.",
                "锻框覆层合金板的复合装甲。金属工坊链的核心成品。",
                EquipSlot.Armor, 100, "eq_composite_armor"));
            Add(Eq(
                "eq_shield_vest", "Shield Vest", "护盾背心",
                "Personal vest with a short-lived kinetic barrier. Light protection for scouts.",
                "带短时动能屏障的个人背心。适合侦察编制的轻防护。",
                EquipSlot.Armor, 90, "eq_shield_vest"));
            Add(Eq(
                "eq_scope", "Combat Scope", "战斗瞄具",
                "Stabilized optic that cuts through fog haze. Improves aim discipline on long engagements.",
                "可穿透熵雾霾的稳定瞄具。长线交火时提升瞄准纪律。",
                EquipSlot.Accessory, 40, "eq_scope"));
            Add(Eq(
                "eq_gather_drill", "Gather Drill", "采集钻",
                "Handheld mining drill. Higher quality shortens gather cycle time on resource nodes.",
                "手持采矿钻。品质越高，资源节点的采集周期越短。",
                EquipSlot.Tool, 50, "eq_gather_drill"));
            Add(Eq(
                "eq_energy_pack", "Energy Pack", "能量背包",
                "Portable cell rack that tops up personal gear mid-sortie.",
                "可在出动途中为个人装备补能的便携芯架。",
                EquipSlot.Accessory, 45, "eq_energy_pack"));
            Add(Eq(
                "eq_synth_cloak", "Synth Cloak", "合成斗篷",
                "Adaptive cloak spun from nano-thread. Signature finish of the synth workshop chain.",
                "由纳米丝织成的自适应斗篷。合成工坊链的标志成品。",
                EquipSlot.Accessory, 55, "eq_synth_cloak"));

            // --- Workshop facility items (fac_*); ship upgrades stay mod_* in ShipModuleCatalog ---
            Add(Mod(
                FacilityItemIds.Armor, "Armor Bay Kit", "装甲舱组件",
                "Workshop kit that documents metal-bay procedures. Distinct from the ship Armor Forge upgrade.",
                "工坊装甲舱组件（物品）。与舰船「装甲工坊」升级模块不同 id。",
                120, "fac_armor"));
            Add(Mod(
                FacilityItemIds.Reactor, "Reactor Bay Kit", "反应堆舱组件",
                "Workshop kit for energy-chain bays. Distinct from the ship Reactor Core upgrade.",
                "能源工坊舱组件（物品）。与舰船「能源核心」升级模块不同 id。",
                130, "fac_reactor"));
            Add(Mod(
                FacilityItemIds.Cargo, "Cargo Bay Kit", "货舱组件",
                "Hold plating kit kept as cargo. Distinct from the ship Cargo Bay upgrade.",
                "货舱扩展组件（物品）。与舰船「货舱扩展」升级模块不同 id。",
                110, "fac_cargo"));
            Add(Mod(
                FacilityItemIds.Synth, "Synth Bay Kit", "合成舱组件",
                "Bio-synth bay kit for mesh weaving. Distinct from the ship Synth Loom upgrade.",
                "生物合成舱组件（物品）。与舰船「合成织机」升级模块不同 id。",
                125, "fac_synth"));

            // Equipment v2 definitions and blueprint/ascension materials are runtime catalog rows.
            foreach (var equipment in EquipmentV2Catalog.All)
            {
                if (equipment == null || ById.ContainsKey(equipment.itemDefId)) continue;
                Add(new ItemDef
                {
                    itemDefId = equipment.itemDefId,
                    displayNameEn = equipment.itemDefId,
                    displayNameZh = equipment.itemDefId,
                    descriptionEn = "Equipment v2 item.",
                    descriptionZh = "装备 v2 物品。",
                    category = ItemCategory.Equipment,
                    resourceTier = ResourceTier.Gear,
                    icon = string.IsNullOrEmpty(equipment.icon) ? "item_generic" : equipment.icon,
                    stackable = false,
                    maxStack = 1,
                    baseMaxDurability = equipment.baseMaxDurability,
                    equipSlot = equipment.equipSlot,
                    baseCost = equipment.baseMaxDurability
                });
            }
            foreach (var supplement in EquipmentV2ItemDefs.All)
            {
                if (supplement == null || ById.ContainsKey(supplement.id)) continue;
                Add(new ItemDef
                {
                    itemDefId = supplement.id,
                    displayNameEn = supplement.nameEn,
                    displayNameZh = supplement.nameZh,
                    descriptionEn = supplement.nameEn,
                    descriptionZh = supplement.nameZh,
                    category = supplement.category,
                    resourceTier = supplement.tier,
                    icon = supplement.icon,
                    stackable = true,
                    maxStack = 999
                });
            }

            foreach (var outfit in OutfitItemDefs.All)
            {
                if (outfit == null || ById.ContainsKey(outfit.itemDefId)) continue;
                Add(outfit);
            }
        }

        /// <summary>Replaces the placeholder bilingual fields with the authored Outfits.json row.</summary>
        public static void RegisterOutfit(OutfitDef outfit)
        {
            if (outfit == null || string.IsNullOrEmpty(outfit.itemDefId)) return;
            Ensure();
            var id = outfit.itemDefId;
            var icon = OutfitItemDefs.IconKeyFor(outfit.characterName);
            ById[id] = new ItemDef
            {
                itemDefId = id,
                displayNameEn = string.IsNullOrEmpty(outfit.nameZh) ? id : id,
                displayNameZh = string.IsNullOrEmpty(outfit.nameZh) ? id : outfit.nameZh,
                descriptionEn = "Character outfit item.",
                descriptionZh = "角色时装道具。",
                category = (ItemCategory)6,
                resourceTier = ResourceTier.Gear,
                icon = icon,
                stackable = false,
                maxStack = 1,
                baseCost = 1
            };
        }

        private static ItemDef Mat(
            string id, string en, string zh, string enDesc, string zhDesc, string icon, int cost,
            ResourceTier tier) =>
            new ItemDef
            {
                itemDefId = id,
                displayNameEn = en,
                displayNameZh = zh,
                descriptionEn = enDesc,
                descriptionZh = zhDesc,
                category = ItemCategory.Material,
                resourceTier = tier,
                icon = icon,
                stackable = true,
                maxStack = 999,
                baseCost = cost
            };

        private static ItemDef Inter(
            string id, string en, string zh, string enDesc, string zhDesc, string icon, int cost,
            ResourceTier tier) =>
            new ItemDef
            {
                itemDefId = id,
                displayNameEn = en,
                displayNameZh = zh,
                descriptionEn = enDesc,
                descriptionZh = zhDesc,
                category = ItemCategory.Intermediate,
                resourceTier = tier,
                icon = icon,
                stackable = true,
                maxStack = 999,
                baseCost = cost
            };

        private static ItemDef Con(
            string id, string en, string zh, string enDesc, string zhDesc, string icon, int cost,
            ResourceTier tier) =>
            new ItemDef
            {
                itemDefId = id,
                displayNameEn = en,
                displayNameZh = zh,
                descriptionEn = enDesc,
                descriptionZh = zhDesc,
                category = ItemCategory.Consumable,
                resourceTier = tier,
                icon = icon,
                stackable = true,
                maxStack = 99,
                baseCost = cost
            };

        private static ItemDef Eq(
            string id, string en, string zh, string enDesc, string zhDesc, EquipSlot slot, int dura,
            string icon) =>
            new ItemDef
            {
                itemDefId = id,
                displayNameEn = en,
                displayNameZh = zh,
                descriptionEn = enDesc,
                descriptionZh = zhDesc,
                category = ItemCategory.Equipment,
                resourceTier = ResourceTier.Gear,
                icon = icon,
                stackable = false,
                maxStack = 1,
                baseMaxDurability = dura,
                equipSlot = slot,
                baseCost = dura
            };

        private static ItemDef Mod(
            string id, string en, string zh, string enDesc, string zhDesc, int dura, string icon) =>
            new ItemDef
            {
                itemDefId = id,
                displayNameEn = en,
                displayNameZh = zh,
                descriptionEn = enDesc,
                descriptionZh = zhDesc,
                category = ItemCategory.ShipModule,
                resourceTier = ResourceTier.Gear,
                icon = icon,
                stackable = false,
                maxStack = 1,
                baseMaxDurability = dura,
                equipSlot = EquipSlot.None,
                baseCost = dura
            };
    }
}
