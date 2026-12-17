using System;
using System.Collections.Generic;
using Unity.Pipeline.Commands;

namespace GalacticFrontier.DebugTools
{
    /// <summary>
    /// Pipeline CLI bridge for Galactic Frontier debug ops.
    /// Invoked as <c>unity command gf &lt;name&gt;</c>. Reuses <see cref="GfDebugSession"/>;
    /// MCP tools in <see cref="GfDebugMcp"/> stay unchanged.
    /// </summary>
    static class GfDebugCli
    {
        const string Group = "gf";

        [CliGroupCommand(Group, "Read the current main quest, conditions, and feature unlocks. Play Mode required.",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "quest" })]
        internal static ExitCode QueryQuest(CommandContext cmd) =>
            Write(cmd, GfDebugSession.QueryQuest);

        [CliGroupCommand(Group, "Create a sandbox player via DataUtil.CreatePlayerData and load MainScene.",
            Effect = CommandEffect.Additive, Tags = new[] { "debug", "save" })]
        internal static ExitCode NewPlayer(CommandContext cmd) =>
            Write(cmd, GfDebugSession.NewPlayer);

        [CliGroupCommand(Group, "Make a quest the current target (v1 catalog or v2 Quests.json). Prerequisites are claimed; the target is not.",
            Effect = CommandEffect.Additive, Tags = new[] { "debug", "quest" })]
        internal static ExitCode JumpQuest(
            CommandContext cmd,
            [CliArg("quest-id", "Quest id or displayId: v1 (ch1_recruit_cole, CH-08) or v2 (m13_static_sweep, M-13).", Required = true)] string questId) =>
            Write(cmd, () => GfDebugSession.JumpToQuest(questId));

        [CliGroupCommand(Group, "Enter a real battle for an encounter id (ExploreScreen.LaunchBattle / prologue).",
            Effect = CommandEffect.Additive, Tags = new[] { "debug", "battle" })]
        internal static ExitCode JumpBattle(
            CommandContext cmd,
            [CliArg("encounter-id", "Encounter id, for example enc_outer_boss.", Required = true)] string encounterId,
            [CliArg("region-id", "Region id. Optional when the encounter belongs to one campaign.")] string regionId = "") =>
            Write(cmd, () => GfDebugSession.JumpToBattle(encounterId, regionId));

        [CliGroupCommand(Group, "Screenshot/verify determinism: fixed starter tiers, per-encounter battle seed, combat held after Round 1 banner. Off on Play Mode start.",
            Effect = CommandEffect.Idempotent, Tags = new[] { "debug", "battle", "capture" })]
        internal static ExitCode CaptureDeterminism(
            CommandContext cmd,
            [CliArg("enabled", "true (default) or false.")] string enabled = "true") =>
            Write(cmd, () => GfDebugSession.SetCaptureDeterminism(enabled));

        [CliGroupCommand(Group, "Write one combat-deck slot through DeckService. Empty card-id clears the slot.",
            Effect = CommandEffect.Idempotent, Tags = new[] { "debug", "deck" })]
        internal static ExitCode SetDeckSlot(
            CommandContext cmd,
            [CliArg("slot-index", "Zero-based slot index (combat deck has 5 slots).", Required = true)] int slotIndex,
            [CliArg("card-id", "Owned card instance id. Empty string clears the slot.")] string cardId = "") =>
            Write(cmd, () => GfDebugSession.SetDeckSlot(slotIndex, cardId ?? ""));

        [CliGroupCommand(Group, "Add a warehouse item and/or credits through ProductionService / CurrencyService.",
            Effect = CommandEffect.Additive, Tags = new[] { "debug", "economy" })]
        internal static ExitCode GrantResource(
            CommandContext cmd,
            [CliArg("item-id", "Item definition id, for example mat_scrap.")] string itemId = "",
            [CliArg("quantity", "Item quantity when item-id is set.")] int quantity = 1,
            [CliArg("credits", "Credits to add. Zero skips credits.")] int credits = 0) =>
            Write(cmd, () => GfDebugSession.GrantResource(itemId, quantity, credits));

        [CliGroupCommand(Group, "Advance a region's campaign to a 1-based cleared stage. 0 leaves progress unchanged.",
            Effect = CommandEffect.Additive, Tags = new[] { "debug", "world" })]
        internal static ExitCode SetStage(
            CommandContext cmd,
            [CliArg("region-id", "Region id, for example sec01_outer_belt.", Required = true)] string regionId,
            [CliArg("stage-index", "1-based highest cleared stage to reach.", Required = true)] int stageIndex) =>
            Write(cmd, () => GfDebugSession.SetStage(regionId, stageIndex));

        [CliGroupCommand(Group, "Open a real Nexus or battle page in Play Mode (sandbox save only).",
            Effect = CommandEffect.Additive, Tags = new[] { "debug", "ui" })]
        internal static ExitCode OpenScreen(
            CommandContext cmd,
            [CliArg("screen-id", "Page id: bridge, explore, formation, missions, ship, recruit, battle, …", Required = true)] string screenId) =>
            Write(cmd, () => GfDebugSession.OpenScreen(screenId));

        [CliGroupCommand(Group, "Open a page, wait for UI, capture Game view (incl. overlays). Writes under Temp/gf-ui-shots. For battle: if already in BattleScene, captures in place; else jumps --encounter-id (default prologue).",
            Effect = CommandEffect.Additive, Tags = new[] { "debug", "capture" })]
        internal static ExitCode CaptureScreen(
            CommandContext cmd,
            [CliArg("screen-id", "Page id. Same ids as gf open_screen.", Required = true)] string screenId,
            [CliArg("width", "Game view width. Optional; must be paired with height.")] int width = 0,
            [CliArg("height", "Game view height. Optional; must be paired with width.")] int height = 0,
            [CliArg("encounter-id", "For screen-id=battle when not already fighting: encounter to enter. Empty = prologue.")] string encounterId = "",
            [CliArg("region-id", "Optional region for battle jump when encounter-id is set.")] string regionId = "",
            [CliArg("battle-log", "For screen-id=battle: open|closed sets the log drawer before capture. Empty = leave as is.")] string battleLog = "") =>
            Write(cmd, () => GfDebugSession.CaptureScreen(screenId, width, height, encounterId ?? "", regionId ?? "", battleLog ?? ""));

        [CliGroupCommand(Group, "Validate QuestCatalog: item/region/body/gather/enemy refs, dependency DAG, story reachability.",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "quest", "validate" })]
        internal static ExitCode ValidateQuests(CommandContext cmd) =>
            Write(cmd, GfDebugSession.ValidateQuests);

        [CliGroupCommand(Group, "Validate economy catalogs: sources/sinks, acquire tips, recipe I/O.",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "economy", "validate" })]
        internal static ExitCode ValidateEconomy(CommandContext cmd) =>
            Write(cmd, GfDebugSession.ValidateEconomy);

        [CliGroupCommand(Group, "Validate Localization locales: project locale selectable (no No Locale error).",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "localization", "validate" })]
        internal static ExitCode ValidateLocales(CommandContext cmd) =>
            Write(cmd, GfDebugSession.ValidateLocales);

        [CliGroupCommand(Group, "Report ItemCatalog defs that share the same icon key (should be empty).",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "economy", "validate", "icons" })]
        internal static ExitCode ValidateIcons(CommandContext cmd) =>
            Write(cmd, GfDebugSession.ValidateIcons);

        [CliGroupCommand(Group, "Simulate early resource curve for N hours; writes CSV/Markdown under Temp/gf-economy.",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "economy", "simulate" })]
        internal static ExitCode SimulateEconomy(
            CommandContext cmd,
            [CliArg("hours", "Hours to simulate (1–72). Default 6.")] int hours = 6) =>
            Write(cmd, () => GfDebugSession.SimulateEconomy(hours));

        [CliGroupCommand(Group, "Batch-simulate battles for an encounter (or chapter curve if encounter-id empty); writes Temp/gf-battle.",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "battle", "simulate" })]
        internal static ExitCode SimulateBattle(
            CommandContext cmd,
            [CliArg("encounter-id", "Encounter id, e.g. enc_outer_boss. Empty runs the chapter curve table.")] string encounterId = "",
            [CliArg("fights", "Fights per encounter (1–2000). Default 80.")] int fights = 80,
            [CliArg("seed", "Base RNG seed. Default 42.")] long seed = 42) =>
            Write(cmd, () => GfDebugSession.SimulateBattle(encounterId ?? "", fights, seed));

        [CliGroupCommand(Group, "Validate universe + Frontier VII map design (POIs, campaigns, kind mix, seed).",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "map", "validate" })]
        internal static ExitCode ValidateMap(
            CommandContext cmd,
            [CliArg("seed", "Universe seed. 0 = default server^season.")] int seed = 0) =>
            Write(cmd, () => GfDebugSession.ValidateMap(seed));

        [CliGroupCommand(Group, "Write map Markdown + universe/sector PNG under Temp/gf-map.",
            Effect = CommandEffect.ReadOnly, Tags = new[] { "debug", "map", "report" })]
        internal static ExitCode ReportMap(
            CommandContext cmd,
            [CliArg("seed", "Universe seed. 0 = default server^season.")] int seed = 0,
            [CliArg("size", "PNG edge length in pixels (256–2048). Default 900.")] int size = 900) =>
            Write(cmd, () => GfDebugSession.ReportMap(seed, size));

        static ExitCode Write(CommandContext cmd, Func<GfDebugResult> action)
        {
            GfDebugResult result;
            try
            {
                result = action();
            }
            catch (Exception ex)
            {
                cmd.Log.Error(ex.GetType().Name + ": " + ex.Message);
                cmd.Result.Write(Payload(false, ex.GetType().Name + ": " + ex.Message, null));
                return ExitCode.Failed;
            }

            cmd.Result.Write(Payload(result.Success, result.Message, result.Data));
            if (result.Success)
                return ExitCode.Success;

            cmd.Log.Error(result.Message ?? "Command failed.");
            return ExitCode.Failed;
        }

        static Dictionary<string, object> Payload(bool success, string message, object data) =>
            new Dictionary<string, object>
            {
                ["success"] = success,
                ["message"] = message ?? "",
                ["data"] = data
            };
    }
}
