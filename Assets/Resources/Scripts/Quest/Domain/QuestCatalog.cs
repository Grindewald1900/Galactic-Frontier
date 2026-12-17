using System.Collections.Generic;
using Assets.Resources.Scripts.World.Domain;

namespace Assets.Resources.Scripts.Quest.Domain
{
    public static class QuestCatalog
    {
        private static readonly List<QuestDef> Steps = Build();

        public static IReadOnlyList<QuestDef> All => Steps;

        public static QuestDef Get(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            foreach (var def in Steps)
            {
                if (def != null && def.questId == questId)
                    return def;
            }

            return null;
        }

        public static IEnumerable<QuestDef> OfType(QuestType type)
        {
            foreach (var def in Steps)
            {
                if (def != null && def.type == type)
                    yield return def;
            }
        }

        private static List<QuestDef> Build()
        {
            var list = new List<QuestDef>(64);
            // Chapter 1 — launch & first win (OB absorbed as checkboxes under CH)
            list.Add(Ob(QuestIds.ObFormation, "OB-01", 1, 1, "Form a Deck", "编成首支队伍",
                "Open Formation and put at least one card into an unlocked deck.",
                "打开编队，向任意已解锁卡组放入至少 1 名角色。",
                "Put anyone on the combat deck so Explore challenges unlock.",
                "先把任何人放进战斗卡组，才能发起探索挑战。",
                "Formation", null, Credit(50)));
            list.Add(Ob(QuestIds.ObFirstBattle, "OB-02", 2, 1, "First Battle", "完成首场区域战",
                "From Explore, challenge a region and win (AFK farm does not count).",
                "从探索发起区域挑战并获胜（挂机刷取不算）。",
                "Learn that only manual challenges count for story progress.",
                "学会：只有手动挑战才推进主线，挂机不算。",
                "Battle", new[] { QuestIds.ObFormation }, Item("mat_scrap", 10)));
            list.Add(Ob(QuestIds.ObGather, "OB-03", 3, 2, "Start Gathering", "开始采集",
                "Start a Gather action from Explore.",
                "在探索开始一次采集行动。",
                "Unlock the gather → warehouse loop.",
                "打通采集→仓库的资源入口。",
                "Battle", new[] { QuestIds.ObFirstBattle }, Item("mat_iron_ore", 6)));
            list.Add(Ob(QuestIds.ObCraft, "OB-04", 4, 2, "Craft Once", "完成一次制造",
                "Open Crafting and successfully start a recipe.",
                "打开制造并成功开始一次配方。",
                "Turn scrap + parts into a usable repair kit.",
                "用废料+零件做出能用的维修包。",
                "Crafting", new[] { QuestIds.ObGather }, Item("con_repair_kit", 1)));
            list.Add(Ob(QuestIds.ObNpcShop, "OB-05", 5, 3, "Visit Starport", "星港购或售",
                "Buy or sell once at the Starport NPC shop.",
                "在星港 NPC 商店完成一次购买或出售。",
                "Close the loop with a sink/source at the starport.",
                "在星港完成一次买卖，闭合资源出口/入口。",
                "Market", new[] { QuestIds.ObCraft }, Credit(100)));

            list.Add(Story(QuestIds.ChPrologue, "CH-00", 0, 1, "Runaway Return", "失控的返航",
                "Survive the sweep drone attack and dock at Outer Haven.",
                "击退清扫无人机，在外缘港临时停靠。",
                "First combat and dock — enter the frontier loop.",
                "首战与停靠，进入边境循环。",
                "Battle", null, "", "ch1_wake", "ch1_prologue_clear",
                Credit(120), Item("con_recruit_ticket", 1, 1)));
            list.Add(Story(QuestIds.ChRecruitCole, "CH-01", 1, 1, "Failed Personnel Beacon", "失效的人员信标",
                "Use emergency recruit — Cole is guaranteed on your first pull.",
                "使用紧急招募，首次必得科尔。",
                "Recruit fills the backline assassin role.",
                "招募补齐后排刺客位。",
                "Recruit", new[] { QuestIds.ChPrologue }, "", "ch1_mita_recruit", "",
                Credit(80)));
            list.Add(Story(QuestIds.ChFormation, "CH-02", 2, 1, "Patchwork Fleet", "拼凑出的舰队",
                "Fight once with Asra in the front, then station Cole in the back row.",
                "阿斯拉站前排打一场，再把科尔编到后排。",
                "Front tank / back assassin — formation matters.",
                "前排坦克/后排刺客，站位有意义。",
                "Formation", new[] { QuestIds.ChRecruitCole }, QuestIds.ObFormation, "ch1_asra_formation", "",
                Credit(100)));
            list.Add(Story(QuestIds.ChOuterCleanup, "CH-03", 3, 1, "Outer Haven Cleanup Order", "外缘港清理令",
                "Win the Outer Belt battle with your adjusted formation.",
                "用调整后的编队赢得外缘带战斗。",
                "Prove the adjusted deck in a real challenge.",
                "用调整后的编队打赢一场真实挑战。",
                "Battle", new[] { QuestIds.ChFormation }, QuestIds.ObFirstBattle, "", "",
                Credit(150), Item("mat_scrap", 15), Item("mat_repair_parts", 3)));

            // Chapter 2 — extract & workshop
            list.Add(Story(QuestIds.ChScanSignal, "CH-04", 4, 2, "Periodic Signal in the Fog", "熵雾中的周期信号",
                "Probe the mining spur signal on Explore until it is at least Fogged.",
                "在探索界面探测矿脉支线，至少达到雾锁/定位。",
                "Probe unlocks the next region on the map.",
                "探测用来在星图上打开下一区域。",
                "Battle", new[] { QuestIds.ChOuterCleanup }, "", "ch1_sernia_signal", "",
                Credit(80)));
            list.Add(Story(QuestIds.ChMiningSpur, "CH-05", 5, 2, "Abandoned Mine", "无人矿场",
                "Clear Mining Spur stage 1 — Magki's armor break shines here.",
                "清剿矿脉支线第 1 阶段，发挥玛吉破甲优势。",
                "Armor break is the mining-spur lesson.",
                "破甲是矿脉关的教学重点。",
                "Battle", new[] { QuestIds.ChScanSignal }, "", "ch1_magki_armor", "",
                Credit(200), Item("mat_iron_ore", 20), Item("mat_scrap", 10)));
            list.Add(Story(QuestIds.ChIdleGather, "CH-06", 6, 2, "Let Machines Work", "让机器替我们工作",
                "Complete at least one gather cycle on an unlocked node.",
                "在已解锁采集的节点完成至少一个采集周期。",
                "Idle gather is the primary ore source.",
                "挂机采集是基础矿物的主入口。",
                "Battle", new[] { QuestIds.ChMiningSpur }, QuestIds.ObGather, "", "",
                Credit(80), Item("mat_iron_ore", 8), Item("mat_repair_parts", 2)));
            list.Add(Story(QuestIds.ChHullLeak, "CH-07", 7, 2, "Hull Still Leaking", "舰体仍在漏气",
                "Craft a repair kit (scrap + parts) and keep one in cargo.",
                "用废料+零件制造 1 个维修包并留在仓库。",
                "Craft turns raw mats into a combat sink.",
                "制造把原料变成战斗可消耗的维修包。",
                "Crafting", new[] { QuestIds.ChIdleGather }, QuestIds.ObCraft, "", "",
                Credit(100), Item("con_repair_kit", 1)));

            // Chapter 3 — real mid-game fork (Mining / Convoy / Rift), then supplies + anchor
            list.Add(Story(QuestIds.ChTwoRoutes, "CH-08", 8, 3, "Pick a Spur", "选择航线",
                "Restore any mid-game beacon: Mining Spur, Convoy Lane, or Quantum Rift.",
                "恢复任一中段航标：矿脉支线、护航航道或量子裂隙。",
                "Real fork — pick one lane, then converge later.",
                "真分叉：任选一条航线推进，之后汇合。",
                "Battle", new[] { QuestIds.ChHullLeak }, "", "", "",
                Credit(120), Item("mat_energy_cell", 4)));
            list.Add(Story(QuestIds.ChExpeditionPrep, "CH-09", 9, 3, "Prep the Push", "为远征准备补给",
                "Stock ≥3 repair kits or raise Cargo Bay to Lv.1, claim pending idle loot, and trade once at Starport.",
                "库存维修包≥3 或货舱升到 1 级，领取一次挂机待领，并在星港交易一次。",
                "Supplies + shop close the early economy loop.",
                "补给+商店闭合前期经济环。",
                "Crafting", new[] { QuestIds.ChTwoRoutes }, QuestIds.ObNpcShop, "", "",
                Credit(150), Item("mat_scrap", 20), Item("mat_alloy_plate", 2)));
            list.Add(Story(QuestIds.ChOpenTheLock, "CH-10", 10, 3, "You Opened a Lock", "你打开了一道锁",
                "Defeat the Frontier Anchor boss and restore the beacon.",
                "击败边境锚点 Boss，恢复航标。",
                "Capstone: combat + supplies + beacon.",
                "终章：战斗+补给+航标综合验收。",
                "Battle", new[] { QuestIds.ChExpeditionPrep }, "", "", "",
                Credit(400), Item("con_recruit_ticket", 2, 1)));

            // Chapter 4 — mesh convergence after the lock
            list.Add(Story(QuestIds.ChSecondSpur, "CH-11", 11, 4, "Second Spur", "另一条航线",
                "Restore a second mid-lane beacon (Mining, Convoy, or Rift) beyond the one that opened the lock.",
                "在已选航线之外，再恢复一条中段航标（矿脉 / 护航 / 裂隙）。",
                "True fork has a cost — stabilize the mesh with a second spur.",
                "真分叉有代价：补第二条中段航线以稳航网。",
                "Battle", new[] { QuestIds.ChOpenTheLock }, "", "", "",
                Credit(180), Item("mat_energy_cell", 6)));
            list.Add(Story(QuestIds.ChAbyssEdge, "CH-12", 12, 4, "Abyssal Edge", "深渊边界",
                "Clear Abyssal Edge stage 1 and enter the merge lane.",
                "清剿深渊边界第 1 阶段，进入汇合航道。",
                "Abyss is the mid-game merge after Mining or Rift.",
                "深渊是矿脉或裂隙之后的中段汇合。",
                "Battle", new[] { QuestIds.ChSecondSpur }, "", "", "",
                Credit(200), Item("mat_scrap", 25)));
            list.Add(Story(QuestIds.ChAbyssBeacon, "CH-13", 13, 4, "Pressure Beacon", "高压航标",
                "Restore the Abyssal Edge beacon to finish the merge.",
                "恢复深渊航标，完成汇合。",
                "Beacon restore closes the mid-game merge.",
                "航标恢复闭合中段汇合。",
                "Battle", new[] { QuestIds.ChAbyssEdge }, "", "", "",
                Credit(280), Item("mat_alloy_plate", 4), Item("mat_nav_shard", 2)));
            list.Add(Story(QuestIds.ChLineOnline, "CH-14", 14, 4, "Line Online", "港口产线",
                "Build any automated production line at the workshop port.",
                "在港口工坊建造任意一条自动化产线。",
                "Production lines become a main midgame sink.",
                "产线成为中后期主线沉。",
                "Crafting", new[] { QuestIds.ChAbyssBeacon }, "", "", "",
                Credit(220), Item("mat_repair_parts", 10), Item("con_repair_kit", 2)));

            // Chapter 5 — industry (complete chain)
            list.Add(Story(QuestIds.ChLineTier, "CH-15", 15, 5, "Line Tier Up", "产线升阶",
                "Upgrade any built production line to tier 2 — workshop pressure begins.",
                "将任一已建产线升到 T2——工坊加压开始。",
                "Higher line tiers unlock mid recipes and soak mats.",
                "更高产线等级解锁中阶配方并消化原料。",
                "Crafting", new[] { QuestIds.ChLineOnline }, "", "", "",
                Credit(250), Item("mat_nav_shard", 2), Item("con_field_ration", 2)));
            list.Add(Story(QuestIds.ChStaticClear, "CH-16", 16, 5, "Static Sweep", "静电清扫",
                "Clear the residual Static Field Pack (enc_mid_static) near the workshop lanes.",
                "清剿工坊航道残存的静电场编队（enc_mid_static）。",
                "Elite teaches static_field: slow board, high DEF.",
                "精英教学静电场：降速抬防。",
                "Battle", new[] { QuestIds.ChLineTier }, "", "", "",
                Credit(280), Item("mat_scrap", 30), Item("mat_energy_cell", 4)));
            list.Add(Story(QuestIds.ChModulePush, "CH-17", 17, 5, "Module Push", "舰装加压",
                "Raise combined ship module levels to at least 10 after the static threat.",
                "在静电威胁之后，将舰船模块等级合计提升到至少 10。",
                "Steep module costs are the midgame scrap/credit sink.",
                "陡峭的模块成本是中后期废料/信用沉。",
                "Ship", new[] { QuestIds.ChStaticClear }, "", "", "",
                Credit(300), Item("mat_scrap", 40), Item("con_repair_kit", 2)));
            list.Add(Story(QuestIds.ChRationPrep, "CH-18", 18, 5, "Sortie Rations", "出航口粮",
                "Use a field ration from inventory to stack sortie-prep ATK for the next fight.",
                "从仓库使用一份军粮，叠加上次战斗前的出击准备 ATK。",
                "Consumables stay useful: rations buff the next battle.",
                "消耗品持续有用：军粮为下一场战斗加攻。",
                "Inventory", new[] { QuestIds.ChModulePush }, "", "", "",
                Credit(220), Item("con_field_ration", 3), Item("mat_repair_parts", 6)));

            // Chapter 6 — second frontier signal (complete chain)
            list.Add(Story(QuestIds.ChRareStock, "CH-19", 19, 6, "Rare Stockpile", "稀有囤积",
                "Hold at least 5 Nav Shards in the warehouse before chasing the second signal.",
                "在追第二前沿信号前，仓库持有至少 5 个航网残片。",
                "Rare mats gate late upgrades without shop spam.",
                "稀有物资门槛卡住后期升级，避免商店刷货。",
                "Inventory", new[] { QuestIds.ChRationPrep }, "", "", "",
                Credit(350), Item("mat_alloy_plate", 6), Item("con_repair_kit", 2)));
            list.Add(Story(QuestIds.ChOverchargeClear, "CH-20", 20, 6, "Overcharge Pack", "过载编队",
                "Defeat the Overcharge Pack (enc_mid_overcharge) in the industrial residual lanes.",
                "击败工业残存航道的过载编队（enc_mid_overcharge）。",
                "Elite teaches overcharge: ATK up, DEF down.",
                "精英教学过载：攻升防降。",
                "Battle", new[] { QuestIds.ChRareStock }, "", "", "",
                Credit(320), Item("mat_nav_shard", 2), Item("mat_scrap", 25)));
            list.Add(Story(QuestIds.ChEchoScout, "CH-21", 21, 6, "Echo Scout", "回声侦察",
                "Clear the Echo Scout pack (enc_mid_echo) trailing the second-frontier ping.",
                "清剿尾随第二前沿脉冲的回声侦察编队（enc_mid_echo）。",
                "Normal pack teaches echo_pulse: synced SPD pressure.",
                "普通编队教学回声脉冲：同步速度压迫。",
                "Battle", new[] { QuestIds.ChOverchargeClear }, "", "", "",
                Credit(360), Item("mat_energy_cell", 8), Item("con_field_ration", 2)));
            list.Add(Story(QuestIds.ChSecondSignal, "CH-22", 22, 6, "Second Frontier Signal", "第二前沿信号",
                "Clear enc_mid_signal to hear the second-frontier intercept — narrative capstone.",
                "通关 enc_mid_signal，听见第二前沿拦截——叙事收束。",
                "Cliffhanger only — no second-sector teleport.",
                "仅叙事收束，不传送第二星域。",
                "Battle", new[] { QuestIds.ChEchoScout }, "", "", "",
                Credit(500), Item("con_recruit_ticket", 2, 1), Item("mat_nav_shard", 3)));

            AddExpedition(list, "outer", WorldConstants.OuterBeltId, QuestIds.BodyOuter, 3,
                new[] { "EX-outer-R1", "EX-outer-R2", "EX-outer-R3" },
                new[] { QuestIds.ExOuterR1, QuestIds.ExOuterR2, QuestIds.ExOuterR3 },
                new[] { "Wreck Salvage Rights", "Lane Garrison", "Restore Outer Beacon" },
                new[] { "残骸中的采集权", "航道驻留", "修复外缘航标" },
                new[] { new[] { Credit(40), Item("mat_iron_ore", 8) }, new[] { Credit(50), Item("mat_scrap", 12) }, new[] { Credit(120), Item("con_recruit_ticket", 1, 1) } },
                new[] { QuestIds.ChOuterCleanup });
            AddExpedition(list, "mining", WorldConstants.MiningSpurId, QuestIds.BodyMining, 6,
                new[] { "EX-mining-R1", "EX-mining-R2", "EX-mining-R3" },
                new[] { QuestIds.ExMiningR1, QuestIds.ExMiningR2, QuestIds.ExMiningR3 },
                new[] { "Spur Claim", "Shaft Garrison", "Restore Mining Beacon" },
                new[] { "矿口采集权", "矿道驻留", "修复矿脉航标" },
                new[] { new[] { Credit(50), Item("mat_iron_ore", 10) }, new[] { Credit(60), Item("mat_scrap", 16) }, new[] { Credit(160), Item("mat_energy_cell", 12) } },
                new[] { QuestIds.ChMiningSpur });
            // Mid-game fork: Mining / Convoy / Rift all unlock after hull-leak teaching, not a linear EX chain.
            AddExpedition(list, "rift", WorldConstants.QuantumRiftId, QuestIds.BodyRift, 9,
                new[] { "EX-rift-R1", "EX-rift-R2", "EX-rift-R3" },
                new[] { QuestIds.ExRiftR1, QuestIds.ExRiftR2, QuestIds.ExRiftR3 },
                new[] { "Fog Gather Rights", "Rift Garrison", "Restore Rift Beacon" },
                new[] { "雾中采集权", "裂隙驻留", "修复裂隙航标" },
                new[] { new[] { Credit(70), Item("mat_energy_cell", 6) }, new[] { Credit(80), Item("mat_energy_cell", 8) }, new[] { Credit(200), Item("mat_energy_cell", 8) } },
                new[] { QuestIds.ChHullLeak });
            AddExpedition(list, "convoy", WorldConstants.ConvoyLaneId, QuestIds.BodyConvoy, 10,
                new[] { "EX-convoy-R1", "EX-convoy-R2", "EX-convoy-R3" },
                new[] { QuestIds.ExConvoyR1, QuestIds.ExConvoyR2, QuestIds.ExConvoyR3 },
                new[] { "Lane Gather Rights", "Convoy Garrison", "Restore Convoy Beacon" },
                new[] { "航道采集权", "护航驻留", "修复护航航标" },
                new[] { new[] { Credit(90), Item("mat_biofiber", 8) }, new[] { Credit(140) }, new[] { Credit(280), Item("con_recruit_ticket", 1, 1) } },
                new[] { QuestIds.ChHullLeak });
            // Abyss merges after Mining or Rift (dependsOnAny).
            AddExpedition(list, "abyss", WorldConstants.AbyssalEdgeId, QuestIds.BodyAbyss, 12,
                new[] { "EX-abyss-R1", "EX-abyss-R2", "EX-abyss-R3" },
                new[] { QuestIds.ExAbyssR1, QuestIds.ExAbyssR2, QuestIds.ExAbyssR3 },
                new[] { "Edge Scrap Rights", "Abyss Garrison", "Restore Edge Beacon" },
                new[] { "边界废料权", "深渊驻留", "修复深渊航标" },
                new[] { new[] { Credit(80), Item("mat_scrap", 20) }, new[] { Credit(90), Item("con_repair_kit", 2) }, new[] { Credit(240), Item("mat_scrap", 8) } },
                new[] { QuestIds.ExMiningR3, QuestIds.ExRiftR3 });
            var abyssR1 = list.Find(q => q != null && q.questId == QuestIds.ExAbyssR1);
            if (abyssR1 != null) abyssR1.dependsOnAny = true;
            AddExpedition(list, "anchor", WorldConstants.FrontierBossId, QuestIds.BodyAnchor, 18,
                new[] { "EX-anchor-R1", "EX-anchor-R2", "EX-anchor-R3" },
                new[] { QuestIds.ExAnchorR1, QuestIds.ExAnchorR2, QuestIds.ExAnchorR3 },
                new[] { "Anchor Screen", "Anchor Garrison", "Restart Frontier Anchor" },
                new[] { "锚点外围", "锚点驻留", "重启边境锚点" },
                new[] { new[] { Credit(100), Item("mat_scrap", 10), Item("mat_iron_ore", 6), Item("mat_energy_cell", 4) }, new[] { Credit(120), Item("con_repair_kit", 3) }, new[] { Credit(200), Item("mat_scrap", 30) } },
                new[] { QuestIds.ExAbyssR3, QuestIds.ExConvoyR3 });
            var anchorR1 = list.Find(q => q != null && q.questId == QuestIds.ExAnchorR1);
            if (anchorR1 != null) anchorR1.dependsOnAny = true;

            list.Add(Ship(QuestIds.ShRangeCargo, "SH-01", 1, "Pin the Range", "把航程钉住",
                "Upgrade range and cargo to enter Mining Spur.",
                "升级航程与货舱，进入矿脉支线。",
                WorldConstants.MiningSpurId, QuestIds.BodyMining, new[] { QuestIds.ChScanSignal }, Credit(40)));
            list.Add(Ship(QuestIds.ShRiftGate, "SH-02", 2, "Hold the Phase", "抗住相位干扰",
                "Meet the Quantum Rift ship gate.",
                "为量子裂隙补齐能源、熵抗与扫描等门槛。",
                WorldConstants.QuantumRiftId, QuestIds.BodyRift, new[] { QuestIds.ChHullLeak }, Credit(80), Item("mat_energy_cell", 4)));
            list.Add(Ship(QuestIds.ShAbyssGate, "SH-03", 3, "Brace the Hull", "加固船体",
                "Meet the Abyssal Edge ship gate.",
                "为深渊边界补齐船体、熵抗与货舱。",
                WorldConstants.AbyssalEdgeId, QuestIds.BodyAbyss, new[] { QuestIds.ExMiningR3, QuestIds.ExRiftR3 }, Credit(100), Item("con_repair_kit", 2)));
            var shAbyss = list[list.Count - 1];
            shAbyss.dependsOnAny = true;
            list.Add(Ship(QuestIds.ShAnchorGate, "SH-04", 4, "Full Spectrum", "全谱适航",
                "Meet every Frontier Anchor ship gate.",
                "满足边境锚点全部舰船门槛。",
                WorldConstants.FrontierBossId, QuestIds.BodyAnchor, new[] { QuestIds.ExAbyssR3, QuestIds.ExConvoyR3 }, Credit(150)));
            var shAnchor = list[list.Count - 1];
            shAnchor.dependsOnAny = true;

            list.Add(Loop(QuestIds.LpFarmOuter, "LP-farm-outer", QuestLoopKind.Farm, "outer", 3, "",
                "Sweep Debris", "清扫残骸", Credit(30), Item("mat_scrap", 8)));
            list.Add(Loop(QuestIds.LpGatherOuter, "LP-gather-outer", QuestLoopKind.Gather, "outer", 3, "node_outer_iron",
                "Outer Iron", "外缘铁矿", Item("mat_iron_ore", 9)));
            list.Add(Loop(QuestIds.LpFarmMining, "LP-farm-mining", QuestLoopKind.Farm, "mining", 3, "",
                "Spur Sweep", "矿脉清扫", Credit(40), Item("mat_scrap", 10)));
            list.Add(Loop(QuestIds.LpGatherMining, "LP-gather-mining", QuestLoopKind.Gather, "mining", 3, "",
                "Dual Gather Shift", "双采值班", Item("mat_crystal_sand", 9)));
            list.Add(Loop(QuestIds.LpFarmRift, "LP-farm-rift", QuestLoopKind.Farm, "rift", 3, "",
                "Rift Echoes", "裂隙残响", Credit(55), Item("mat_energy_cell", 4)));
            list.Add(Loop(QuestIds.LpGatherRift, "LP-gather-rift", QuestLoopKind.Gather, "rift", 3, "node_rift_energy",
                "Fog Harvest", "雾中取能", Item("mat_energy_cell", 6)));
            list.Add(Loop(QuestIds.LpFarmAbyss, "LP-farm-abyss", QuestLoopKind.Farm, "abyss", 3, "",
                "Abyssal Drift", "深渊漂流", Credit(70), Item("mat_scrap", 14)));
            list.Add(Loop(QuestIds.LpGatherAbyss, "LP-gather-abyss", QuestLoopKind.Gather, "abyss", 3, "node_abyss_scrap",
                "High-Pressure Scrap", "高压废料", Item("mat_scrap", 15)));
            list.Add(Loop(QuestIds.LpFarmConvoy, "LP-farm-convoy", QuestLoopKind.Farm, "convoy", 3, "",
                "Convoy Sweep", "护航清扫", Credit(100)));
            list.Add(Loop(QuestIds.LpGatherConvoy, "LP-gather-convoy", QuestLoopKind.Gather, "convoy", 3, "node_convoy_bio",
                "Biofiber Run", "生物纤维", Item("mat_biofiber", 8)));
            list.Add(Loop(QuestIds.LpFarmAnchor, "LP-farm-anchor", QuestLoopKind.Farm, "anchor", 3, "",
                "Anchor Debris", "锚点残骸带", Credit(90), Item("mat_scrap", 16)));
            list.Add(Loop(QuestIds.LpShop, "LP-shop-restock", QuestLoopKind.Shop, "", 1, "",
                "Starport Resupply", "星港补给", Credit(25)));
            list.Add(Loop(QuestIds.LpCraftRepair, "LP-craft-repair", QuestLoopKind.Craft, "", 1, "",
                "Stock Repair Kits", "补齐维修包", Item("mat_scrap", 6)));
            return list;
        }

        private static void AddExpedition(
            List<QuestDef> list, string node, string regionId, string bodyId, int orderBase,
            string[] display, string[] ids, string[] en, string[] zh, QuestRewardGrant[][] rewards, string[] r1Depends)
        {
            for (int i = 0; i < 3; i++)
            {
                string[] depends = i == 0 ? r1Depends : new[] { ids[i - 1] };
                list.Add(new QuestDef
                {
                    questId = ids[i],
                    displayId = display[i],
                    type = QuestType.Expedition,
                    order = orderBase + i,
                    titleEn = en[i],
                    titleZh = zh[i],
                    hintEn = en[i],
                    hintZh = zh[i],
                    targetScreen = "Battle",
                    dependsOn = depends,
                    regionId = regionId,
                    bodyId = bodyId,
                    ring = i + 1,
                    rewards = rewards[i]
                });
            }
        }

        private static QuestDef Ob(string id, string display, int order, int chapter, string en, string zh,
            string hintEn, string hintZh, string teachEn, string teachZh, string screen, string[] depends,
            params QuestRewardGrant[] rewards) =>
            new QuestDef
            {
                questId = id, displayId = display, type = QuestType.Onboarding, order = order, chapterGroup = chapter,
                titleEn = en, titleZh = zh, hintEn = hintEn, hintZh = hintZh,
                teachingIntentEn = teachEn, teachingIntentZh = teachZh, targetScreen = screen,
                dependsOn = depends, rewards = rewards
            };

        private static QuestDef Story(string id, string display, int order, int chapter, string en, string zh,
            string hintEn, string hintZh, string teachEn, string teachZh, string screen, string[] depends,
            string linked, string startDlg, string claimDlg, params QuestRewardGrant[] rewards) =>
            new QuestDef
            {
                questId = id, displayId = display, type = QuestType.Story, order = order, chapterGroup = chapter,
                titleEn = en, titleZh = zh, hintEn = hintEn, hintZh = hintZh,
                teachingIntentEn = teachEn, teachingIntentZh = teachZh, targetScreen = screen,
                dependsOn = depends, linkedOnboardingStepId = linked,
                dialogueIdOnStart = startDlg, dialogueIdOnClaim = claimDlg, rewards = rewards
            };

        private static QuestDef Ship(string id, string display, int order, string en, string zh,
            string hintEn, string hintZh, string regionId, string bodyId, string[] depends, params QuestRewardGrant[] rewards) =>
            new QuestDef
            {
                questId = id, displayId = display, type = QuestType.Ship, order = order,
                titleEn = en, titleZh = zh, hintEn = hintEn, hintZh = hintZh, targetScreen = "Ship",
                dependsOn = depends, regionId = regionId, bodyId = bodyId, rewards = rewards
            };

        private static QuestDef Loop(string id, string display, QuestLoopKind kind, string node, int target, string gatherNode,
            string en, string zh, params QuestRewardGrant[] rewards) =>
            new QuestDef
            {
                questId = id, displayId = display, type = QuestType.Loop, order = 100,
                titleEn = en, titleZh = zh, hintEn = en, hintZh = zh,
                targetScreen = kind == QuestLoopKind.Shop ? "Market" : kind == QuestLoopKind.Craft ? "Crafting" : "Battle",
                loopKind = kind, loopTarget = target, gatherNodeId = gatherNode,
                regionId = string.IsNullOrEmpty(node) ? "" : QuestIds.RegionForNode(node),
                rewards = rewards
            };

        private static QuestRewardGrant Credit(int n) =>
            new QuestRewardGrant { kind = "credits", credits = n };

        private static QuestRewardGrant Item(string defId, int qty, int quality = 2) =>
            new QuestRewardGrant { kind = "item", itemDefId = defId, quantity = qty, quality = quality };
    }
}
