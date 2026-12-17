using Assets.Resources.Scripts.Deck.Domain;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.World.Domain;
using Assets.Scripts.Utils;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Typed UI copy accessors. Strings live in Resources/Data/Localization/UiStrings.json.
    /// Catalog bilingual fields still use <see cref="T"/>.
    /// </summary>
    internal static class UiText
    {
        public static string T(string english, string zhCn) => LocalizationUtil.T(english, zhCn);

        private static string G(string id) => LocalizationUtil.Get(id);
        private static string F(string id, params object[] args) => LocalizationUtil.Format(id, args);

        /// <summary>Localized item display name from <see cref="ItemDef"/>.</summary>
        public static string ItemName(ItemDef def)
        {
            if (def == null) return "";
            if (def.itemDefId == "outfit_luna_s1")
                return G("character.luna.outfit.s1.name");
            return T(def.displayNameEn, def.displayNameZh);
        }

        /// <summary>Localized character identity used by roster, formation, and draw results.</summary>
        public static string CharacterDisplayName(CharacterName name) => name == CharacterName.Luna
            ? G("character.luna.name")
            : name.ToString();

        public static string CharacterTitle(CharacterName name) => name == CharacterName.Luna
            ? G("character.luna.title")
            : "";

        public static string CharacterDescription(CharacterName name) => name == CharacterName.Luna
            ? G("character.luna.description")
            : "";

        public static string CharacterFaction(CharacterName name) => name == CharacterName.Luna
            ? G("character.luna.faction")
            : T(Assets.Resources.Scripts.Characters.CharacterFactionCatalog.LabelEn(name), Assets.Resources.Scripts.Characters.CharacterFactionCatalog.LabelZh(name));

        public static string CharacterSkillName(CharacterName name, string skill) => name == CharacterName.Luna
            ? G("character.luna.skill." + skill + ".name")
            : skill;

        public static string CharacterSkillDescription(CharacterName name, string skill) => name == CharacterName.Luna
            ? G("character.luna.skill." + skill + ".description")
            : "";

        public static string CardDisplayName(CardEntity card)
        {
            if (card == null) return "";
            if (card.characterName == CharacterName.Luna &&
                (string.IsNullOrEmpty(card.cardName) || card.cardName == CharacterName.Luna.ToString()))
                return CharacterDisplayName(card.characterName);
            return string.IsNullOrEmpty(card.cardName)
                ? CharacterDisplayName(card.characterName)
                : card.cardName;
        }

        /// <summary>Localized item lore / usage description from <see cref="ItemDef"/>.</summary>
        public static string ItemDescription(ItemDef def)
        {
            if (def == null) return "";
            if (def.itemDefId == "outfit_luna_s1")
                return G("character.luna.outfit.s1.description");
            var en = def.descriptionEn ?? "";
            var zh = string.IsNullOrEmpty(def.descriptionZh) ? en : def.descriptionZh;
            return T(en, zh);
        }

        // Shell / navigation
        public static string ScreenBridge => G("ui.nav.bridge");
        public static string ScreenBattle => G("ui.nav.explore");
        public static string ScreenFormation => G("ui.nav.formation");
        public static string ScreenCharacters => G("ui.nav.characters");
        public static string ScreenCards => G("ui.nav.cards");
        public static string ScreenInventory => G("ui.nav.inventory");
        public static string InventoryTitle => G("ui.inventory.title");
        public static string InventoryHint => G("ui.inventory.hint");
        public static string InventoryTabAll => G("ui.inventory.tab_all");
        public static string InventoryTabEquipment => G("ui.inventory.tab_equipment");
        public static string InventoryTabMaterial => G("ui.inventory.tab_material");
        public static string InventoryTabConsumable => G("ui.inventory.tab_consumable");
        public static string InventoryTabOutfit => G("ui.inventory.tab_outfit");
        public static string InventoryQualityAll => G("ui.inventory.quality_all");
        public static string InventoryEmpty => G("ui.inventory.empty");
        public static string InventoryQty(int quality, int qty) => F("ui.inventory.qty", quality, qty);
        public static string InventoryQtyOnly(int qty) => F("ui.inventory.qty_only", qty);
        public static string InventoryHintHover => G("ui.inventory.hint_hover");
        public static string OutfitUse => G("ui.outfit.use");
        public static string OutfitDismantle => G("ui.outfit.dismantle");
        public static string OutfitPickerTitle => G("ui.outfit.picker_title");
        public static string OutfitEquip => G("ui.outfit.equip");
        public static string OutfitUnequip => G("ui.outfit.unequip");
        public static string OutfitLocked => G("ui.outfit.locked");
        public static string OutfitEquipped => G("ui.outfit.equipped");
        public static string OutfitBonus(string text) => F("ui.outfit.bonus", text);
        public static string OutfitPortraitFallback => G("ui.outfit.portrait_fallback");
        public static string TailorShopTitle => G("ui.tailor.title");
        public static string TailorShopHint => G("ui.tailor.hint");
        public static string TailorStock(int week, int tickets) => F("ui.tailor.stock", week, tickets);
        public static string TailorBuy => G("ui.tailor.buy");
        public static string TailorCost(int vouchers, int credits) => F("ui.tailor.cost", vouchers, credits);

        public static string ItemCategoryLabel(ItemCategory category) => category switch
        {
            ItemCategory.Material => G("ui.item.cat_material"),
            ItemCategory.Intermediate => G("ui.item.cat_intermediate"),
            ItemCategory.Consumable => G("ui.item.cat_consumable"),
            ItemCategory.Equipment => G("ui.item.cat_equipment"),
            ItemCategory.ShipModule => G("ui.item.cat_ship_module"),
            ItemCategory.Outfit => G("ui.item.cat_outfit"),
            _ => G("ui.item.cat_material")
        };

        public static string ItemQualityLabel(int quality) => F("ui.item.quality", quality);
        public static string ItemAcquireHeading => G("ui.item.acquire_heading");
        public static string ItemAcquireNone => G("ui.item.acquire_none");
        public static string ItemAcquireLocked => G("ui.item.acquire_locked");
        public static string ScreenMarket => G("ui.nav.starport");
        public static string ScreenCrafting => G("ui.nav.crafting");
        public static string ScreenMissions => G("ui.nav.missions");
        public static string ScreenRecruit => G("ui.nav.recruit");
        public static string ScreenSettings => G("ui.nav.settings");
        public static string ScreenDebug => G("ui.nav.debug");

        public static string Breadcrumb(AppScreen screen) => screen switch
        {
            AppScreen.Bridge => G("ui.breadcrumb.bridge"),
            AppScreen.Battle => G("ui.breadcrumb.battle"),
            AppScreen.Formation => G("ui.breadcrumb.formation"),
            AppScreen.Ship => G("ui.breadcrumb.ship"),
            AppScreen.Characters => G("ui.breadcrumb.characters"),
            AppScreen.Cards => G("ui.breadcrumb.cards"),
            AppScreen.Inventory => G("ui.breadcrumb.inventory"),
            AppScreen.Market => G("ui.breadcrumb.market"),
            AppScreen.Recruit => G("ui.breadcrumb.recruit"),
            AppScreen.Crafting => G("ui.breadcrumb.crafting"),
            AppScreen.ProductionLines => T("Industry · Production Lines", "工业 · 流水线"),
            AppScreen.Missions => G("ui.breadcrumb.missions"),
            AppScreen.Settings => G("ui.breadcrumb.settings"),
            AppScreen.Debug => G("ui.breadcrumb.debug"),
            _ => screen.ToString()
        };

        public static string StatusShortcuts => G("ui.status.shortcuts");
        public static string StatusVersion => G("ui.status.version");
        public static string MainMenuTagline => G("ui.main.tagline");
        public static string MainMenuNewGame => G("ui.main.new_game");
        public static string MainMenuLoad => G("ui.main.load");
        public static string MainMenuSettings => G("ui.main.settings");
        public static string MainMenuQuit => G("ui.main.quit");
        public static string LoadDelete => G("ui.load.delete");
        public static string LoadDeleteConfirm => G("ui.load.delete_confirm");
        public static string LoadDeleteConfirmTitle => G("ui.load.delete_confirm_title");
        public static string LoadDeleteConfirmBody(string playerName) => F("ui.load.delete_confirm_body", playerName);

        public static string LoadPanelTitle => G("ui.load.panel_title");
        public static string LoadPanelHint => G("ui.load.panel_hint");
        public static string LoadEnterGame => G("ui.load.enter");
        public static string LoadEmpty => G("ui.load.empty");
        public static string LoadLastSaved(string when) => F("ui.load.last_saved", when);
        public static string LoadLastPlayed(string when) => F("ui.load.last_played", when);
        public static string LoadSlotLevel(int level) => F("ui.load.slot_level", level);

        // System settings overlay
        public static string SystemSettingsTitle => G("ui.system_settings.title");
        public static string SystemSettingsBack => G("ui.system_settings.back");
        public static string SystemSettingsOpen => G("ui.system_settings.open");
        public static string SettingsDisplay => G("ui.system_settings.display");
        public static string SettingsWindowMode => G("ui.system_settings.window_mode");
        public static string SettingsFullscreen => G("ui.system_settings.fullscreen");
        public static string SettingsWindowed => G("ui.system_settings.windowed");
        public static string SettingsResolution => G("ui.system_settings.resolution");
        public static string SettingsVSync => G("ui.system_settings.vsync");
        public static string SettingsFrameCap => G("ui.system_settings.frame_cap");
        public static string SettingsUnlimited => G("ui.system_settings.unlimited");
        public static string SettingsDisplayEditorNote => G("ui.system_settings.display_editor_note");
        public static string SettingsAudio => G("ui.system_settings.audio");
        public static string SettingsMasterVolume => G("ui.system_settings.master_volume");
        public static string SettingsMusicVolume => G("ui.system_settings.music_volume");
        public static string SettingsSfxVolume => G("ui.system_settings.sfx_volume");
        public static string SettingsGameplay => G("ui.system_settings.gameplay");
        public static string SettingsBattleSpeed => G("ui.system_settings.battle_speed");
        public static string SettingsBattleSpeedHint => G("ui.system_settings.battle_speed_hint");
        public static string SettingsDamageNumbers => G("ui.system_settings.damage_numbers");
        public static string SettingsReducedMotion => G("ui.system_settings.reduced_motion");
        public static string SettingsReducedMotionHint => G("ui.system_settings.reduced_motion_hint");
        public static string SettingsInterface => G("ui.system_settings.interface");
        public static string SettingsTextSize => G("ui.system_settings.text_size");
        public static string SettingsOn => G("ui.common.on");
        public static string SettingsOff => G("ui.common.off");

        // Reward popup
        public static string RewardTitle => G("ui.reward.title");
        public static string RewardHint => G("ui.reward.hint");
        public static string RewardEmpty => G("ui.reward.empty");
        public static string RewardConfirm => G("ui.reward.confirm");
        public static string RewardDismissHint => G("ui.reward.dismiss_hint");
        public static string RewardQuantityPrefix => G("ui.reward.quantity_prefix");
        public static string GotIt => G("ui.common.got_it");
        public static string Later => G("ui.common.later");
        public static string NotificationIdle => G("ui.notify.idle");
        public static string NotificationPendingLoot(int n) => F("ui.notify.pending_loot", n);

        public static string FeatureLockedTitle => G("ui.unlock.locked_title");
        public static string FeatureLockedBody(string name) => F("ui.unlock.locked_body", name);
        public static string FeatureUnlockedTitle(string name) => F("ui.unlock.unlocked_title", name);

        public static string FleetHeading => G("ui.bridge.fleet_heading");
        public static string FleetDeckLabel(string name) => F("ui.bridge.fleet_deck", name);
        public static string FleetStatusIdle => G("ui.bridge.fleet_idle");
        public static string FleetBerthLocked => G("ui.bridge.fleet_berth");
        public static string FleetBerthHint => G("ui.bridge.fleet_berth_hint");

        public static string ProfileSection => G("ui.settings.profile");
        public static string ProfileNameLabel => G("ui.settings.profile_name");
        public static string ProfileNamePlaceholder => G("ui.settings.profile_name_ph");
        public static string ProfileSaveName => G("ui.settings.profile_save_name");
        public static string ProfileIdLabel(string id) => F("ui.settings.profile_id", id);
        public static string ProfileIdHint => G("ui.settings.profile_id_hint");
        public static string ProfileAvatarLabel => G("ui.settings.profile_avatar");
        public static string ProfileAvatarUpload => G("ui.settings.profile_avatar_upload");
        public static string ProfileAvatarEmpty => G("ui.settings.profile_avatar_empty");
        public static string ProfileAvatarInvalidType => G("ui.settings.profile_avatar_invalid_type");
        public static string ProfileAvatarTooLarge => G("ui.settings.profile_avatar_too_large");
        public static string ProfileAvatarBadImage => G("ui.settings.profile_avatar_bad_image");
        public static string ProfileAvatarSaveFailed => G("ui.settings.profile_avatar_save_failed");
        public static string ProfileSaved => G("ui.settings.profile_saved");
        public static string ProfileNameInvalid => G("ui.settings.profile_name_invalid");
        public static string ProfileAvatarSaved => G("ui.settings.profile_avatar_saved");
        public static string ProfileFrameLabel => G("ui.settings.profile_frame");
        public static string ProfileFrameEquipped => G("ui.settings.profile_frame_equipped");
        public static string ProfileFrameLockedTitle => G("ui.settings.profile_frame_locked_title");
        public static string ProfileFrameLockedBody(string name, string hint) =>
            F("ui.settings.profile_frame_locked_body", name, hint);
        public static string ProfileFrameUnlockedTitle(string name) => F("ui.frame.unlocked_title", name);
        public static string ProfileFrameUnlockedBody(string hint) => F("ui.frame.unlocked_body", hint);
        public static string ProfileFrameUnlockedNotify(string name) => F("ui.frame.unlocked_notify", name);
        public static string GameSaved => G("ui.settings.game_saved");
        public static string AutosaveLabel => G("ui.settings.autosave");
        public static string BattleVisualSection => G("ui.settings.battle_visual");
        public static string BattleVisualHint => G("ui.settings.battle_visual_hint");
        public static string BattleVisualPreview => G("ui.settings.battle_visual_preview");
        public static string BattleBlurLabel => G("ui.settings.battle_blur");
        public static string BattleBlurOff => G("ui.settings.battle_blur_off");
        public static string BattleBlurLight => G("ui.settings.battle_blur_light");
        public static string BattleBlurMedium => G("ui.settings.battle_blur_medium");
        public static string BattleBlurStrong => G("ui.settings.battle_blur_strong");
        public static string BattleDimLabel => G("ui.settings.battle_dim");
        public static string BattleVisualReset => G("ui.settings.battle_visual_reset");
        public static string BattleVisualDefaults(string blur, int dimPercent) => F("ui.settings.battle_visual_defaults", blur, dimPercent);
        public static string AutosaveHint => G("ui.settings.autosave_hint");
        public static string AutosaveManual => G("ui.settings.autosave_manual");
        public static string Autosave1m => G("ui.settings.autosave_1m");
        public static string Autosave5m => G("ui.settings.autosave_5m");
        public static string Autosave10m => G("ui.settings.autosave_10m");
        public static string Autosave30m => G("ui.settings.autosave_30m");

        // Branding
        public static string BrandTitle => G("ui.brand.title");
        /// <summary>The game name in the other language, shown under the title on the main menu.</summary>
        public static string BrandTitleAlt => G("ui.brand.title_alt");
        public static string Loading => G("ui.common.loading");

        // Bridge
        public static string BridgeTitle => G("ui.bridge.title");
        public static string BridgeSubtitle(string commander) => F("ui.bridge.subtitle", commander);
        public static string BridgeAutoCombatBadge => G("ui.bridge.auto_badge");
        public static string BridgeBanner => G("ui.bridge.banner");

        public static string StatCombatPower => G("ui.stat.combat_power");
        public static string StatExploration => G("ui.stat.exploration");
        public static string StatCredits => G("ui.stat.credits");
        public static string StatRoster => G("ui.stat.roster");
        public static string RosterSummary(int cards, int inLine) => F("ui.bridge.roster_summary", cards, inLine);

        public static string ActiveFleet => G("ui.bridge.active_fleet");
        public static string EditFormationHint => G("ui.bridge.edit_formation_hint");
        public static string RunningOps => G("ui.bridge.running_ops");
        public static string ParallelOps(int current, int max) => F("ui.bridge.parallel_ops", current, max);
        public static string BridgeSectors => G("ui.bridge.sectors");
        public static string EventLog => G("ui.bridge.event_log");
        public static string EventLogFilterAll => G("ui.bridge.log_filter_all");
        public static string EventLogEmpty => G("ui.bridge.log_empty");
        public static string EventLogFilter(BridgeLogCategory category) => category switch
        {
            BridgeLogCategory.Explore => G("ui.bridge.log_filter_explore"),
            BridgeLogCategory.Combat => G("ui.bridge.log_filter_combat"),
            BridgeLogCategory.Production => G("ui.bridge.log_filter_prod"),
            BridgeLogCategory.Trade => G("ui.bridge.log_filter_trade"),
            _ => G("ui.bridge.log_filter_system")
        };

        public static string EmptyFleet => G("ui.bridge.empty_fleet");
        public static string NoRunningOps => G("ui.bridge.no_running_ops");
        public static string StopAction => G("ui.bridge.stop_action");
        public static string StopActionConfirm => G("ui.bridge.stop_confirm");

        public static string TodaysMissions => G("ui.bridge.missions");
        public static string BridgeOpenFormation => G("ui.bridge.open_formation");
        public static string BridgeStartAutoBattle => G("ui.bridge.start_auto_battle");
        public static string BridgeOpsHint => G("ui.bridge.ops_hint");

        public static string SlotLabel(int index) => F("ui.bridge.slot", index);

        public static string SectorName(int index) => index switch
        {
            0 => G("ui.sector.0"),
            1 => G("ui.sector.1"),
            2 => G("ui.sector.2"),
            3 => G("ui.sector.3"),
            4 => G("ui.sector.4"),
            _ => F("ui.sector.n", index)
        };

        public static string BridgeLogLine(int index, int a, int b) => index switch
        {
            0 => F("ui.bridge.log.0", a, b),
            1 => F("ui.bridge.log.1", a, b),
            2 => F("ui.bridge.log.2", a),
            3 => G("ui.bridge.log.3"),
            _ => G("ui.bridge.log.default")
        };

        // Explore
        public static string ExploreTitle => G("ui.explore.title");
        public static string ExploreHint => G("ui.explore.hint");
        public static string ExploreFleetReady(int count) => count > 0
            ? F("ui.explore.fleet_ready", count)
            : G("ui.explore.fleet_empty");
        public static string ExploreRegionMeta(int index) => F("ui.explore.region_meta", index + 1);
        public static string StartAutoBattle => G("ui.explore.challenge");
        public static string StartFarm => G("ui.explore.farm");
        public static string StartGather => G("ui.explore.gather");
        public static string ExploreContinueCampaign(int current, int total) =>
            F("ui.explore.continue_campaign", current, total);
        public static string ExploreDeployIdle => G("ui.explore.deploy_idle");
        public static string ExploreStationIdle => G("ui.explore.station_idle");
        public static string ExploreCampaignProgress(int current, int total) =>
            F("ui.explore.campaign_progress", current, total);
        public static string ExploreAdjustFleet => G("ui.explore.adjust_fleet");
        public static string ExploreBossConfirmTitle => G("ui.explore.boss_confirm_title");
        public static string ExploreBossConfirmBody(string bossName) =>
            F("ui.explore.boss_confirm_body", bossName);
        public static string ExploreEnemyTrait(string trait) => F("ui.explore.enemy_trait", trait);
        public static string ExploreEnvironment(string env) => F("ui.explore.environment", env);
        public static string ExploreCampaignCurrent(string stage) =>
            F("ui.explore.campaign_current", stage);
        public static string GatherBankTitle => G("ui.explore.gather_bank_title");
        public static string GatherBankHint => G("ui.explore.gather_bank_hint");
        public static string GatherBankEmpty => G("ui.explore.gather_bank_empty");
        public static string GatherBankFull => G("ui.explore.gather_bank_full");
        public static string CollectGather(int total) => F("ui.explore.collect_gather", total);
        public static string RegionLocked => G("ui.common.locked");
        public static string FarmAvailable => G("ui.explore.farm_available");
        public static string PendingLootTitle(int count) => F("ui.explore.pending_loot_title", count);
        public static string PendingLootHint => G("ui.explore.pending_loot_hint");
        public static string PendingLootEmpty => G("ui.explore.pending_loot_empty");
        public static string ClaimPendingLoot => G("ui.explore.claim_all");
        public static string ExploreRecPower(int power) => F("ui.explore.rec_power", power);
        public static string ExploreMapLabel => G("ui.explore.map_label");
        public static string ExploreUniverseLabel => G("ui.explore.universe_label");
        public static string ExploreResetView => G("ui.explore.reset_view");
        public static string ExploreUniverseView => G("ui.explore.universe_view");
        public static string ExploreZoomOut => G("ui.explore.zoom_out");
        public static string ExploreZoomIn => G("ui.explore.zoom_in");
        public static string ExploreZoomScale(float zoom, bool universe) => universe
            ? F("ui.explore.zoom_universe", (int)System.Math.Round(zoom * 100f))
            : F("ui.explore.zoom_sector", (int)System.Math.Round(zoom * 100f));
        public static string ExploreEnterSector => G("ui.explore.enter_sector");
        public static string ExploreSectorSealed => G("ui.explore.sector_sealed");
        public static string ExploreSectorListTitle(int count) => F("ui.explore.sector_list_title", count);
        public static string ExploreSectorListHint => G("ui.explore.sector_list_hint");
        public static string ExploreShipMarker => G("ui.explore.ship_marker");
        public static string ExploreCruiseRandom => G("ui.explore.cruise_random");
        public static string ExploreSailHere => G("ui.explore.sail_here");
        public static string ExploreDocked => G("ui.explore.docked");
        public static string ExploreArrived => G("ui.explore.arrived");
        public static string ExploreCruiseFailed => G("ui.explore.cruise_failed");
        public static string ExploreNavStatus(float x, float y, float radar) =>
            F("ui.explore.nav_status", x.ToString("0"), y.ToString("0"), radar.ToString("0"));
        public static string ExploreGridProgress(int percent) => F("ui.explore.grid_progress", percent);
        public static string ExploreSailEta(float dist, float etaSec) =>
            F("ui.explore.sail_eta", dist.ToString("0.0"), (int)System.Math.Ceiling(etaSec));
        public static string ExploreChartedTitle(int count) => F("ui.explore.charted_title", count);
        public static string ExploreChartedHint => G("ui.explore.charted_hint");
        public static string ExploreChartedEmpty => G("ui.explore.charted_empty");
        public static string ExploreListDocked => G("ui.explore.list_docked");
        public static string ExploreListDist(float dist) => F("ui.explore.list_dist", dist.ToString("0.0"));
        public static string CraftingTitle => G("ui.crafting.title");
        public static string CraftingHint => G("ui.crafting.hint");
        public static string CraftingDelivered(string name, int qty) => F("ui.crafting.delivered", qty, name);
        public static string CraftingSelectRecipe => G("ui.crafting.select_recipe");
        public static string CraftingInputs => G("ui.crafting.inputs");
        public static string CraftingOutputs => G("ui.crafting.outputs");
        public static string CraftingExpectedQuality(string range) => F("ui.crafting.expected_quality", range);
        public static string CraftingStart => G("ui.crafting.start");
        public static string CraftingMissingMats => G("ui.crafting.missing_mats");
        public static string CraftingAutoRepair => G("ui.crafting.auto_repair");
        public static string CraftingRepairFirst => G("ui.crafting.repair_first");
        public static string CraftingSearch => G("ui.crafting.search");
        public static string CraftingFilterAll => G("ui.crafting.filter_all");
        public static string CraftingLevelAll => G("ui.crafting.level_all");
        public static string CraftingLevel(int level) => F("ui.crafting.level", level);
        public static string CraftingStopConfirmTitle => G("ui.crafting.stop_confirm_title");
        public static string CraftingStopConfirmBody => G("ui.crafting.stop_confirm_body");
        public static string CraftingConfirmStop => G("ui.crafting.confirm_stop");
        public static string CraftingProgressIdle => G("ui.crafting.progress_idle");
        public static string CraftingProgressEta(int seconds) => F("ui.crafting.progress_eta", seconds);
        public static string CraftingBlockedFull => G("ui.crafting.blocked_full");
        public static string QualityGradeLetter(int quality) => QualityGrade.Letter(quality);
        public static string LevelPrefix => G("ui.common.lv");
        public static string StarportShopTitle => G("ui.starport.title");
        public static string StarportShopHint => G("ui.starport.hint");
        public static string CreditsLabel(int n) => F("ui.starport.credits", n);
        public static string BoundCreditsLabel(int n) => F("ui.starport.bound", n);
        public static string PlayerMarketDisabledSolo => G("ui.starport.player_market_disabled");
        public static string OpenPlayerMarket => G("ui.starport.player_exchange");
        public static string PlayerMarketSoon => G("ui.starport.player_market_soon");
        public static string SelectShopOffer => G("ui.starport.select_offer");
        public static string OfferLocked => G("ui.common.locked");
        public static string ShopBuy => G("ui.starport.buy");
        public static string ShopSell => G("ui.starport.sell");
        public static string ShopBuyX(int n) => F("ui.starport.buy_x", n);
        public static string ShopSellX(int n) => F("ui.starport.sell_x", n);
        public static string ShopPrices(int buy, int sell) => F("ui.starport.prices", buy, sell);
        public static string SectorComplete => G("ui.explore.sector_complete");
        public static string RegionProgressLabel(string state) => state switch
        {
            "Challengeable" => G("ui.region.challengeable"),
            "Cleared" => G("ui.region.cleared"),
            "BossAvailable" => G("ui.region.boss_available"),
            "BossDefeated" => G("ui.region.boss_defeated"),
            _ => G("ui.region.locked")
        };
        public static string OpenShipBay => G("ui.ship.open");
        public static string ShipBayTitle => G("ui.ship.title");
        public static string UpgradeShipLevel(int scrap, int credit) => F("ui.ship.upgrade", scrap, credit);
        public static string CombatStrategyLabel => G("ui.ship.strategy");
        public static string CycleStrategy => G("ui.ship.cycle_strategy");
        public static string Back => G("ui.ship.back");
        public static string ScreenShip => G("ui.nav.ship");
        public static string ShipAppearance => G("ui.ship.appearance");
        public static string ShipHullClass(string name, int level) => F("ui.ship.hull_class", name, level);
        public static string ShipAppearanceHint => G("ui.ship.appearance_hint");
        public static string ShipModules => G("ui.ship.modules");
        public static string ShipModuleUpgrade => G("ui.ship.module_upgrade");
        public static string ShipModuleLevel(int level) => F("ui.ship.module_level", level);
        public static string ShipModuleUpgradeTitle(string name) => F("ui.ship.module_upgrade_title", name);
        public static string ShipModuleLevelNext(int current, int next) => F("ui.ship.module_level_next", current, next);
        public static string ShipModuleUpgradeCosts => G("ui.ship.module_upgrade_costs");
        public static string ShipModuleCreditCost(int have, int need) => F("ui.ship.module_credit_cost", have, need);
        public static string ShipModuleConfirmUpgrade => G("ui.ship.module_confirm");
        public static string ShipModuleCannotAfford => G("ui.ship.module_cannot_afford");
        public static string ShipSummary(int level, int credits) => F("ui.ship.summary", level, credits);
        public static string ShipStatRange => G("ui.ship.stat_range");
        public static string ShipStatEnergy => G("ui.ship.stat_energy");
        public static string ShipStatHull => G("ui.ship.stat_hull");
        public static string ShipStatEntropy => G("ui.ship.stat_entropy");
        public static string ShipStatCargo => G("ui.ship.stat_cargo");
        public static string ShipStatScan => G("ui.ship.stat_scan");
        public static string ShipStatLife => G("ui.ship.stat_life");
        public static string ShipMascot => G("ui.ship.mascot");
        public static string ShipMascotHint => G("ui.ship.mascot_hint");
        public static string ShipMascotEmpty => G("ui.ship.mascot_empty");
        public static string ShipMascotChoose => G("ui.ship.mascot_choose");
        public static string ShipMascotChange => G("ui.ship.mascot_change");
        public static string ShipMascotClear => G("ui.ship.mascot_clear");
        public static string ShipMascotPicker => G("ui.ship.mascot_picker");
        public static string ShipMascotNoneOwned => G("ui.ship.mascot_none_owned");
        public static string ExploreSideTitle => G("ui.explore.side_title");
        public static string ExploreSideBody => G("ui.explore.side_body");
        public static string ExploreProbe => G("ui.explore.probe");
        public static string ExploreStabilize => G("ui.explore.stabilize");
        public static string ExploreStabilizeFailTitle => G("ui.explore.stabilize_fail_title");
        public static string ExploreStabilizeNotLocated => G("ui.explore.stabilize_not_located");
        public static string ExploreStabilizeAlready => G("ui.explore.stabilize_already");
        public static string ExploreStabilizeUnknown => G("ui.explore.stabilize_unknown");
        public static string ExploreStabilizeNeedCost(int needScrap, int needCredit, int haveScrap, int haveCredit) =>
            F("ui.explore.stabilize_need_cost", needScrap, needCredit, haveScrap, haveCredit);
        public static string ExploreStabilizeConfirmTitle => G("ui.explore.stabilize_confirm_title");
        public static string ExploreStabilizeConfirmBody(int scrap, int credit) =>
            F("ui.explore.stabilize_confirm_body", scrap, credit);
        public static string ExploreStabilizeOk => G("ui.explore.stabilize_ok");
        public static string ExploreIdleRunning => G("ui.explore.idle_running");
        public static string ExploreGatherRunning => G("ui.explore.gather_running");
        public static string ExploreShipGateTitle => G("ui.explore.ship_gate_title");
        public static string ExploreShipGateBody(string gaps) => F("ui.explore.ship_gate_body", gaps);
        public static string ExploreBuyChart(int credits) => F("ui.explore.buy_chart", credits);
        public static string ExploreFogName => G("ui.explore.fog_name");
        public static string ExploreSoftGate(int rec, int extraPct) => F("ui.explore.soft_gate", rec, extraPct);
        public static string ExploreCruiseCost(float mult, bool autoReturn) => autoReturn
            ? F("ui.explore.cruise_mult", mult.ToString("0.00"))
            : F("ui.explore.cruise_mult_no_return", mult.ToString("0.00"));
        public static string GridStateLabel(GridNodeState state) => state switch
        {
            GridNodeState.Fogged => G("ui.explore.grid_fogged"),
            GridNodeState.Located => G("ui.explore.grid_located"),
            GridNodeState.Provisional => G("ui.explore.grid_provisional"),
            GridNodeState.Stable => G("ui.explore.grid_stable"),
            _ => G("ui.explore.grid_unobserved")
        };
        public static string GridRouteLabel(GridRouteTag tag) => tag switch
        {
            GridRouteTag.Military => G("ui.explore.route_military"),
            GridRouteTag.Industry => G("ui.explore.route_industry"),
            GridRouteTag.Trade => G("ui.explore.route_trade"),
            GridRouteTag.Rift => G("ui.explore.route_rift"),
            _ => ""
        };

        // Formation
        public static string AvailableCharacters => G("ui.formation.available");
        public static string FormationTitle => G("ui.formation.title");
        public static string FormationStats => G("ui.formation.stats");
        public static string SetCombatDeck => G("ui.formation.set_combat");
        public static string ActiveCombatBadge => G("ui.formation.combat_badge");
        public static string DeckLocked => G("ui.common.locked");
        public static string DeckListHeader => G("ui.formation.deck_slots");
        public static string StartTraining => G("ui.formation.start_training");
        public static string TrainingSelect(int selected, int capacity) => F("ui.formation.training_select", selected, capacity);
        public static string TrainingHint => G("ui.formation.training_hint");
        public static string TrainingOccupation => G("ui.occupation.training");
        public static string AddUnit => G("ui.formation.add");
        public static string JoinDeck => G("ui.formation.join");
        public static string LeaveDeck => G("ui.formation.leave");
        public static string JoinDeckPrimary => G("ui.formation.join_primary");
        public static string LeaveDeckPrimary => G("ui.formation.leave_primary");
        public static string ReplaceAfterRound => G("ui.formation.replace_after");
        public static string ReplaceAfterRoundHint => G("ui.formation.replace_after_hint");
        public static string OccupancyFilterAll => G("ui.formation.filter_occupancy_all");
        public static string OccupancyFilterIdle => G("ui.formation.filter_occupancy_idle");
        public static string OccupancyFilterBusy => G("ui.formation.filter_occupancy_busy");
        public static string RosterEmptyIdle => G("ui.formation.roster_empty_idle");
        public static string RosterEmptyBusy => G("ui.formation.roster_empty_busy");
        public static string StopNamedAction(string action) => F("ui.formation.stop_named", action);
        public static string StopNamedTarget(string action, string target) =>
            F("ui.formation.stop_named_target", action, target);
        public static string FormationEnemyFacing => G("ui.formation.enemy_facing");
        public static string FormationTeamEval => G("ui.formation.team_eval");
        public static string TeamDiagnosis(string brk, string survive, string heal) =>
            F("ui.formation.team_diagnosis", brk, survive, heal);
        public static string TeamGradeMissing => G("ui.formation.grade_missing");
        public static string TeamGradeWeak => G("ui.formation.grade_weak");
        public static string TeamGradeFair => G("ui.formation.grade_fair");
        public static string TeamGradeGood => G("ui.formation.grade_good");
        public static string WinEstimate(string region, int pct) => F("ui.formation.win_estimate", region, pct);
        public static string WinEstimateNa => G("ui.formation.win_estimate_na");
        public static string DeckActionTypeLabel(string actionType) => actionType switch
        {
            "MainCombat" => G("ui.deck.action_main_combat"),
            "AutoCombat" => G("ui.deck.action_auto_combat"),
            "Gather" => G("ui.deck.action_gather"),
            "Process" => G("ui.deck.action_process"),
            "Manufacture" => G("ui.deck.action_manufacture"),
            "Research" => G("ui.deck.action_research"),
            "Transit" => G("ui.deck.action_transit"),
            "Train" => G("ui.deck.action_train"),
            "None" => G("ui.deck.idle"),
            _ => actionType
        };
        public static string CombatStrategyName(string id) => id switch
        {
            "Balanced" => G("ui.strategy.balanced"),
            "FocusLowestHp" => G("ui.strategy.focus_lowest_hp"),
            "FocusHighestThreat" => G("ui.strategy.focus_highest_threat"),
            "PreferAoe" => G("ui.strategy.prefer_aoe"),
            _ => id
        };
        public static string InspectHint => G("ui.formation.inspect_hint");
        public static string EquippedGear => G("ui.formation.equipped_gear");
        public static string NoGearInSlot => G("ui.formation.empty_gear");
        public static string DetailSkills => G("ui.formation.skills");
        public static string DetailExpertise => G("ui.formation.expertise");
        public static string DetailStats => G("ui.formation.combat_stats");
        public static string JoinNeedsEmptySlot => G("ui.formation.no_empty_slot");
        public static string EquipSlotLabel(string slot) => slot switch
        {
            "Weapon" => G("ui.equip.weapon"),
            "Armor" => G("ui.equip.armor"),
            "Accessory" => G("ui.equip.accessory"),
            "Tool" => G("ui.equip.tool"),
            _ => G("ui.equip.gear")
        };
        public static string FormationHint => G("ui.formation.hint");
        public static string RosterFilterAll => G("ui.formation.filter_all");
        public static string RosterEmpty => G("ui.formation.roster_empty");
        public static string RosterAllAssigned => G("ui.formation.roster_all_assigned");
        public static string RosterAssignedTo(string deckNames) => F("ui.formation.assigned_to", deckNames);
        public static string RosterAlreadyAssignedHint(string deckNames) =>
            F("ui.formation.already_assigned", deckNames);
        public static string RosterTypeChip(string value) => F("ui.formation.type_chip", value);
        public static string RosterFactionChip(string value) => F("ui.formation.faction_chip", value);
        public static string RosterRarityChip(string value) => F("ui.formation.rarity_chip", value);
        public static string RosterSortChip(string value) => F("ui.formation.sort_chip", value);
        public static string RosterSortLabel(int mode) => mode switch
        {
            1 => G("ui.sort.rarity"),
            2 => G("ui.sort.level"),
            3 => G("ui.sort.name"),
            4 => G("ui.sort.type"),
            _ => G("ui.sort.power")
        };
        public static string RosterRarityLabel(int filter) => filter switch
        {
            1 => "B+",
            2 => "A+",
            3 => "S+",
            4 => "SS",
            _ => RosterFilterAll
        };
        public static string RosterFactionLabel(int filter) => filter switch
        {
            1 => G("ui.faction.guard"),
            2 => G("ui.faction.syndicate"),
            _ => RosterFilterAll
        };
        public static string ArchetypeLabel(string archetype) => archetype switch
        {
            "Assassin" => G("ui.archetype.assassin"),
            "Magician" => G("ui.archetype.magician"),
            "Mechanician" => G("ui.archetype.mechanician"),
            "Monster" => G("ui.archetype.monster"),
            "Potioneer" => G("ui.archetype.potioneer"),
            "Warrior" => G("ui.archetype.warrior"),
            _ => G("ui.archetype.unknown")
        };
        public static string TierShort(string tierName) =>
            string.IsNullOrEmpty(tierName) || tierName == "None" ? "-" : tierName.Replace("Tier", "");
        public static string DeckBusyHint => G("ui.formation.deck_busy");
        public static string SnackbarFleetBusy => G("ui.snackbar.fleet_busy");
        public static string SnackbarParallelLimit => G("ui.snackbar.parallel_limit");
        public static string SnackbarCardOccupied => G("ui.snackbar.card_occupied");
        public static string SnackbarEmptyDeck => G("ui.snackbar.empty_deck");
        public static string SnackbarRegionUnavailable => G("ui.snackbar.region_unavailable");
        public static string SnackbarFarmLocked => G("ui.snackbar.farm_locked");
        public static string SnackbarChallengeWhileAutoCombat => G("ui.snackbar.challenge_while_auto");
        public static string SnackbarNoAutoToWatch => G("ui.snackbar.no_auto_to_watch");
        public static string EnterBattle => G("ui.formation.enter_battle");

        public static string DeckCommandMessage(DeckCommandResult result)
        {
            if (result == null) return "";
            return result.Error switch
            {
                DeckCommandError.DeckBusy => SnackbarFleetBusy,
                DeckCommandError.ParallelLimit => SnackbarParallelLimit,
                DeckCommandError.CardOccupied => SnackbarCardOccupied,
                DeckCommandError.EmptyDeck => SnackbarEmptyDeck,
                DeckCommandError.DeckLocked => DeckBusyHint,
                _ => string.IsNullOrEmpty(result.Message) ? SnackbarFleetBusy : result.Message
            };
        }

        public static string OccupationBadge(string state) => state switch
        {
            "MainCombat" => G("ui.occupation.main_combat"),
            "AutoCombat" => G("ui.occupation.auto_combat"),
            "Idle" => G("ui.occupation.idle"),
            "Gathering" => G("ui.occupation.gathering"),
            "Processing" => G("ui.occupation.processing"),
            "Manufacturing" => G("ui.occupation.manufacturing"),
            "Researching" => G("ui.occupation.researching"),
            "InTransit" => G("ui.occupation.in_transit"),
            "Training" => G("ui.occupation.training"),
            _ => ""
        };
        public static string DeckPurposeLabel(string purpose) => purpose switch
        {
            "Combat" => G("ui.purpose.combat"),
            "Gather" => G("ui.purpose.gather"),
            "Produce" => G("ui.purpose.produce"),
            "Research" => G("ui.purpose.research"),
            "Transit" => G("ui.purpose.transit"),
            _ => G("ui.purpose.flexible")
        };
        public static string DeckActionLabel(string status, string actionType) => status switch
        {
            "Running" => F("ui.deck.running", DeckActionTypeLabel(actionType)),
            "PausedCap" => F("ui.deck.paused_cap", DeckActionTypeLabel(actionType)),
            "Completing" => G("ui.deck.completing"),
            _ => G("ui.deck.idle")
        };
        public static string DeckUnlockHint(string en, string zh) => T(en, zh);

        public static string[] FormationSlotLabels => new[]
        {
            G("ui.formation.slot_fl"),
            G("ui.formation.slot_fr"),
            G("ui.formation.slot_mid"),
            G("ui.formation.slot_bl"),
            G("ui.formation.slot_br")
        };

        public static string DeckLineup => G("ui.formation.deck_lineup");
        public static string LevelAbbrev => G("ui.common.lv");
        public static string ListSeparator => G("ui.common.list_sep");
        public static string StatHp => G("ui.stat.hp");
        public static string StatAtk => G("ui.stat.atk");
        public static string StatDef => G("ui.stat.def");
        public static string StatAcc => G("ui.stat.acc");
        public static string StatDodge => G("ui.stat.dodge");
        public static string StatCrit => G("ui.stat.crit");
        public static string StatCritDmg => G("ui.stat.crit_dmg");
        public static string StatDr => G("ui.stat.dr");
        public static string StatEnergy => G("ui.stat.energy");
        public static string StatSpeed => G("ui.stat.speed");
        public static string None => G("ui.common.none");
        public static string Close => G("ui.common.close");
        public static string CreditsName => G("ui.common.credits");
        public static string CharactersTitle => G("ui.characters.title");
        public static string CharactersHint(int unique, int copies) => F("ui.characters.hint", unique, copies);
        public static string CharacterCopies(int count) => F("ui.characters.copies", count);
        public static string CharacterCopyList => G("ui.characters.copy_list");
        public static string CardsTitle => G("ui.cards.title");
        public static string CardsHint(int count) => F("ui.cards.hint", count);
        public static string CardFilterAll => G("ui.cards.filter_all");
        public static string CardFilterIdle => G("ui.cards.filter_idle");
        public static string CardFilterBound => G("ui.cards.filter_bound");
        public static string CardSelectHint => G("ui.cards.select_hint");
        public static string CardBound => G("ui.cards.bound");
        public static string OccupationIdle => G("ui.occupation.idle");
        public static string Dismantle => G("ui.dismantle.action");
        public static string DismantleConfirm => G("ui.dismantle.confirm");
        public static string DismantleConfirmTitle => G("ui.dismantle.confirm_title");
        public static string DismantleConfirmBody(string name, int credits) => F("ui.dismantle.confirm_body", name, credits);
        public static string DismantleRewardTitle => G("ui.dismantle.reward_title");
        public static string DismantleBlockedBound => G("ui.dismantle.blocked_bound");
        public static string DismantleBlockedBusy => G("ui.dismantle.blocked_busy");
        public static string DismantleBlockedSlotted => G("ui.dismantle.blocked_slotted");
        public static string DismantleBlockedMascot => G("ui.dismantle.blocked_mascot");
        public static string DismantleBlockedMissing => G("ui.dismantle.blocked_missing");
        public static string SelectRosterFirst => G("ui.formation.select_roster");
        public static string EquippedItem(string name) => F("ui.formation.equipped", name);
        public static string EquipFailed => G("ui.formation.equip_failed");
        public static string AutoEquip => G("ui.formation.auto_equip");
        public static string AutoEquipDone(int count) => F("ui.formation.auto_equip_done", count);
        public static string AutoEquipNone => G("ui.formation.auto_equip_none");
        public static string GearDetail => G("ui.formation.gear_detail");
        public static string GearReplacements => G("ui.formation.gear_replace");
        public static string GearNoneAvailable => G("ui.formation.gear_none_available");
        public static string UnequipGear => G("ui.formation.unequip");
        public static string UnequippedItem(string name) => F("ui.formation.unequipped", name);
        public static string GearScore(int score) => F("ui.formation.gear_score", score);
        public static string GearDurability(int current, int max) => F("ui.formation.gear_durability", current, max);
        public static string GearQuality(int quality) => F("ui.formation.gear_quality", quality);
        public static string GearEquippedBadge => G("ui.formation.gear_equipped_badge");
        public static string DeckPromotedToCombat => G("ui.formation.deck_promoted");
        public static string DeckSwapBusy => G("ui.formation.deck_swap_busy");
        public static string ActionStopped => G("ui.formation.action_stopped");
        public static string SelectedDeckLabel => G("ui.formation.selected_deck");
        public static string InFormationLabel => G("ui.formation.in_formation");
        public static string TotalPowerLabel => G("ui.formation.total_power");

        // Settings
        public static string SettingsTitle => G("ui.settings.title");
        public static string SettingsHint => G("ui.settings.hint");
        public static string SettingsFontScale => G("ui.settings.font_scale");
        public static string SettingsFontScaleHint => G("ui.settings.font_scale_hint");
        public static string SettingsFontScaleDefault => G("ui.settings.font_scale_default");
        public static string SaveCardData => G("ui.settings.save_cards");
        public static string ClearCardsDebug => G("ui.settings.clear_cards");
        public static string ReturnMainMenu => G("ui.settings.return_menu");
        public static string Language => G("ui.settings.language");
        public static string LanguageEnglish => G("ui.settings.lang_en");
        public static string LanguageChinese => G("ui.settings.lang_zh");
        public static string CurrentPlayer(string name) => F("ui.settings.current_player", name);
        public static string GiftCodeSection => G("ui.settings.gift_section");
        public static string GiftCodeHint => G("ui.settings.gift_hint");
        public static string GiftCodePlaceholder => G("ui.settings.gift_placeholder");
        public static string GiftCodeRedeem => G("ui.settings.gift_redeem");
        public static string DebugModeSection => G("ui.settings.debug_section");
        public static string DebugModeToggleOn => G("ui.settings.debug_on");
        public static string DebugModeToggleOff => G("ui.settings.debug_off");
        public static string DebugModeHint => G("ui.settings.debug_hint");

        // Debug screen
        public static string DebugTitle => G("ui.debug.title");
        public static string DebugHint => G("ui.debug.hint");
        public static string DebugHintAllItems => G("ui.debug.hint_items");
        public static string DebugCreditsHeader => G("ui.debug.credits_header");
        public static string DebugCreditsUpdated(int n) => F("ui.debug.credits_updated", n);
        public static string DebugItemsHeader => G("ui.debug.items_header");
        public static string DebugCardsHeader => G("ui.debug.cards_header");
        public static string DebugApplyQty => G("ui.debug.apply");
        public static string DebugInvalidNumber => G("ui.debug.invalid_qty");
        public static string DebugItemUpdated(string name, int qty) => F("ui.debug.item_updated", name, qty);
        public static string DebugItemFailed => G("ui.debug.item_failed");
        public static string DebugAddRandomCard => G("ui.debug.add_card");
        public static string DebugUpgradeFirstCard => G("ui.debug.upgrade_card");
        public static string DebugAddExpFirstCard => G("ui.debug.level_card");
        public static string DebugRefresh => G("ui.debug.refresh");
        public static string DebugNoCards => G("ui.debug.no_cards");
        public static string DebugCardAdded(string name) => F("ui.debug.card_added", name);
        public static string DebugCardFailed => G("ui.debug.card_failed");
        public static string DebugCardUpgraded(string name) => F("ui.debug.card_upgraded", name);
        public static string DebugCardLeveled(string name, int level) => F("ui.debug.card_leveled", name, level);
        public static string DebugDisable => G("ui.debug.disable");

        public static string DebugMapGenHeader => G("ui.debug.map_gen_header");
        public static string DebugMapGenRegenerate => G("ui.debug.map_gen_regenerate");
        public static string DebugMapGenValidate => G("ui.debug.map_gen_validate");
        public static string DebugMapGenNoData => G("ui.debug.map_gen_no_data");
        public static string DebugMapGenValid => G("ui.debug.map_gen_valid");
        public static string DebugMapGenInvalid => G("ui.debug.map_gen_invalid");
        public static string DebugMapGenSummary(int sectors, int routes, int seed) =>
            F("ui.debug.map_gen_summary", sectors, routes, seed);
        public static string DebugMapGenPlane(string primary, string secondary, string gap) =>
            F("ui.debug.map_gen_plane", primary, secondary, gap);

        // Missions / onboarding
        public static string MissionsTitle => G("ui.missions.title");
        public static string MissionsBody => G("ui.missions.body");
        public static string MissionsOnboardingHint => G("ui.missions.onboarding_hint");
        public static string MissionsChainComplete => G("ui.missions.chain_complete");
        public static string MissionsStatusActive => G("ui.missions.active");
        public static string MissionsStatusDone => G("ui.missions.done");
        public static string MissionsStatusLocked => G("ui.missions.locked");
        public static string MissionsClaim => G("ui.missions.claim");
        public static string MissionsGo => G("ui.missions.go");
        public static string MissionsClaimed(string title) => F("ui.missions.claimed", title);
        public static string MissionsClaimTab => G("ui.missions.claim_tab");
        public static string MissionsClaimTabEmpty => G("ui.missions.claim_tab_empty");
        public static string MissionsClaimTabCount(int count) => F("ui.missions.claim_tab_count", count);
        public static string MissionsClaimTabResult(int count, int credits) =>
            F("ui.missions.claim_tab_result", count, credits);
        public static string MissionsTabEmpty(string tab) => F("ui.missions.tab_empty", tab);
        public static string MissionsNextStep(string title) => F("ui.missions.next", title);
        public static string MissionsOpenMissions => G("ui.missions.open");
        public static string MissionsStepBanner(string title) => F("ui.missions.step_banner", title);
        public static string EnterExploreBattle => G("ui.missions.open_explore");

        public static string RecruitTitle => G("ui.recruit.title");
        public static string RecruitHint => G("ui.recruit.hint");
        public static string RecruitSubtitle(int tickets, int pity, int threshold) =>
            F("ui.recruit.subtitle", tickets, pity, threshold);
        public static string RecruitPullOne => G("ui.recruit.pull_one");
        public static string RecruitPullTen => G("ui.recruit.pull_ten");
        public static string RecruitBuyTickets => G("ui.recruit.buy_tickets");
        public static string RecruitNeedTickets => G("ui.recruit.need_tickets");
        public static string RecruitResultHeader(int spent, int pity) => F("ui.recruit.result", spent, pity);
        public static string BridgeOpenRecruit => G("ui.bridge.open_recruit");

        // Battle chrome
        public static string BattleBreadcrumb => G("ui.battle.breadcrumb");
        public static string AutoBattle => G("ui.battle.auto");
        public static string BattleSpectateAuto => G("ui.battle.spectate_auto");
        public static string BattleEnd => G("ui.battle.end");
        public static string BattleVictory => G("ui.battle.victory");
        public static string BattleDefeat => G("ui.battle.defeat");
        public static string BattleSpectateNext => G("ui.battle.spectate_next");
        public static string ReturnToBridge => G("ui.battle.return_bridge");
        public static string BattleFlee => G("ui.battle.flee");
        public static string BattleContinue => G("ui.battle.continue");
        public static string BattleReturn => G("ui.battle.return");
        public static string BattleTeamAlly => G("ui.battle.team_ally");
        public static string BattleTeamEnemy => G("ui.battle.team_enemy");
        public static string BattleWinRateEstimate => G("ui.battle.winrate_estimate");
        public static string BattleWinRateVictory => G("ui.battle.winrate_victory");
        public static string BattleWinRateDefeat => G("ui.battle.winrate_defeat");
        public static string BattleIntentIdle => G("ui.battle.intent_idle");
        public static string BattleIntentSpecial(int n) => F("ui.battle.intent_special", n);
        public static string BattleEnergyReady(int n) => F("ui.battle.energy_ready", n);
        public static string BattleStatusHint => G("ui.battle.status_hint");
        public static string BattleStartTitle => G("ui.battle.start_title");
        public static string BattleStartSubtitle => G("ui.battle.start_subtitle");
        public static string BattleLogHeader => G("ui.battle.log_header");
        public static string BattleLogStart => G("ui.battle.log_start");
        public static string BattleLogRound(int round) => F("ui.battle.log_round", round);
        public static string BattleLogEnded => G("ui.battle.log_ended");
        public static string BattleLogFormationBad => G("ui.battle.log_formation_bad");
        public static string Turn(int round) => round > 0 ? F("ui.battle.turn", round) : G("ui.battle.turn_empty");

        // P6 Commander loop
        public static string NavGroupBridge => G("ui.nav.group.bridge");
        public static string NavGroupStarMap => G("ui.nav.group.starmap");
        public static string NavGroupFleet => G("ui.nav.group.fleet");
        public static string NavGroupIndustry => G("ui.nav.group.industry");
        public static string NavGroupWarehouse => T("Warehouse", "仓库");
        public static string NavGroupStarport => G("ui.nav.group.starport");
        public static string ScreenProductionLines => T("Production Lines", "流水线");
        public static string StatusBarSummary(int lv, int power, int credits, int running, int berths, int queue, int cargo, string cruise) =>
            F("ui.status.bar_summary", lv, power, credits, running, berths, queue, cargo, cruise);
        public static string StatusCruiseActive => G("ui.status.cruise_active");
        public static string StatusCruiseIdle => G("ui.status.cruise_idle");
        public static string QuestTrackerTitle => G("ui.quest.tracker_title");
        public static string QuestPrimaryGoal => T("Current Main Goal", "当前主目标");
        public static string QuestNextGoalTitle => G("ui.quest.next_goal_title");
        public static string QuestNextGoalSteps => G("ui.quest.next_goal_steps");
        public static string QuestStepActive => G("ui.quest.step_active");
        public static string QuestStepDone => G("ui.quest.step_done");
        public static string QuestStepLocked => G("ui.quest.step_locked");
        public static string QuestClaim => G("ui.quest.claim");
        public static string QuestTrack => G("ui.quest.track");
        public static string QuestUntrack => G("ui.quest.untrack");
        public static string QuestTrackFull => G("ui.quest.track_full");
        public static string QuestRewardsLabel => G("ui.quest.rewards_label");
        public static string QuestTrackerExplore => G("ui.quest.tracker_explore");
        public static string QuestTrackerHint => G("ui.quest.tracker_hint");
        public static string QuestGo => G("ui.quest.go");
        public static string QuestAccept => G("ui.quest.accept");
        public static string QuestLaunch => G("ui.quest.launch");
        public static string QuestBoardLineDone => G("ui.quest_board.line_done");
        public static string QuestBoardLineTodo => G("ui.quest_board.line_todo");
        public static string QuestStartPrologue => G("ui.quest.start_prologue");
        public static string QuestTrackAfterAccept => G("ui.quest.track_after_accept");
        public static string QuestQueuedHint(int n) => F("ui.quest.queued_hint", n);
        public static string QuestClaimedSection(int n) => F("ui.quest.claimed_section", n);
        public static string QuestRepeatable(int k) => F("ui.quest.repeatable", k);
        public static string QuestNewBadge => G("ui.quest.new_badge");
        public static string QuestTurnInShort(string item, int need, int held) =>
            F("ui.quest.turn_in_short", item, need, held);
        public static string QuestPinOffMap => G("ui.quest.pin_off_map");
        public static string QuestCategoryMain => G("ui.quest.cat_main");
        public static string QuestCategoryProduction => G("ui.quest.cat_production");
        public static string QuestCategoryGathering => G("ui.quest.cat_gathering");
        public static string QuestCategoryExploration => G("ui.quest.cat_exploration");
        public static string QuestCategoryNpc => G("ui.quest.cat_npc");
        public static string BridgeQuestClaimable(int n) => F("ui.bridge.quest_claimable", n);
        public static string BridgeCurrentMain => G("ui.bridge.current_main");
        public static string QuestToggle => G("ui.quest.toggle");
        public static string QuestChapterTitle => G("ui.quest.chapter_title");
        /// <summary>Story tab title for a chapter page (doc 25 §1.1–1.2: 1 launch … 6 signal).</summary>
        public static string QuestChapterTitleFor(int chapter) => chapter switch
        {
            1 => QuestChapterTitle,
            2 => G("ui.quest.chapter_title_2"),
            3 => G("ui.quest.chapter_title_3"),
            4 => G("ui.quest.chapter_title_4"),
            5 => G("ui.quest.chapter_title_5"),
            6 => G("ui.quest.chapter_title_6"),
            _ => F("ui.quest.chapter_title_n", chapter)
        };
        public static string QuestChapterShort(int chapter) => chapter switch
        {
            >= 1 and <= 6 => G("ui.quest.chapter_short_" + chapter),
            _ => F("ui.quest.chapter_short_n", chapter)
        };
        public static string QuestChapterChip(string chapter, int claimed, int total) =>
            F("ui.quest.chapter_chip", chapter, claimed, total);
        public static string QuestOnboardingTitle => G("ui.quest.onboarding_title");
        public static string QuestExpeditionTitle => G("ui.quest.expedition_title");
        public static string QuestShipTitle => G("ui.quest.ship_title");
        public static string QuestLoopTitle => G("ui.quest.loop_title");
        public static string QuestStepReady => G("ui.quest.step_ready");
        public static string QuestTrackerEmpty => G("ui.quest.tracker_empty");
        public static string QuestLoopProgress(int current, int target) =>
            F("ui.quest.loop_progress", current, target);
        public static string QuestExpeditionProgress(string region, int cleared, int total) =>
            T($"{region} {cleared}/{total}", $"{region} {cleared}/{total}");
        public static string QuestRouteHint => G("ui.quest.route_hint");
        public static string QuestRouteConvoy => G("ui.quest.route_convoy");
        public static string QuestRouteRift => G("ui.quest.route_rift");
        public static string QuestRouteNeedProbe => G("ui.quest.route_need_probe");
        public static string CommanderGoalChapter => G("ui.commander.goal_chapter");
        public static string ChapterStrategyTitle => G("ui.chapter.strategy_title");
        public static string ChapterStrategyBody => G("ui.chapter.strategy_body");
        public static string ChapterRecruitHint => G("ui.chapter.recruit_hint");
        public static string ChapterScanHint => G("ui.chapter.scan_hint");
        public static string ShortageItemLabel(string name, int qty) => F("ui.shortage.item", name, qty);
        public static string ShortageCreditsLabel(int amount) => F("ui.shortage.credits", amount);
        public static string ShortageGoAcquire => G("ui.shortage.go_acquire");
        public static string ShortageGoMarket => G("ui.shortage.go_market");
        public static string BridgeCommanderGoal => G("ui.bridge.commander_goal");
        public static string BridgeQuestFilterAll => G("ui.bridge.quest_filter_all");
        public static string BridgeQuestFilterStory => G("ui.bridge.quest_filter_story");
        public static string BridgeQuestStatusReady => G("ui.bridge.quest_status_ready");
        public static string BridgeQuestFilterEmpty => G("ui.bridge.quest_filter_empty");
        public static string BridgeBottleneck => G("ui.bridge.bottleneck");
        public static string BridgeRecommended => G("ui.bridge.recommended");
        public static string BridgeMiniMap => G("ui.bridge.mini_map");
        public static string BridgeQuestRewards(string line) => F("ui.bridge.quest_rewards", line);
        public static string BridgeNextStepLabel => G("ui.bridge.next_step");
        public static string BridgePendingClaim(string title) => F("ui.bridge.pending_claim", title);
        public static string BridgeQuestPower(int current, int recommended) =>
            F("ui.bridge.quest_power", current, recommended);
        public static string BridgeNearbyTitle => G("ui.bridge.nearby_title");
        public static string BridgeUnknownSignal => G("ui.bridge.unknown_signal");
        public static string BridgeEmptySlot => G("ui.bridge.empty_slot");
        public static string BridgeCurrentNode => G("ui.bridge.current_node");
        public static string BridgeFillDeckHint => G("ui.bridge.fill_deck_hint");
        public static string ExploreRechallenge => G("ui.explore.rechallenge");
        public static string ExploreVoyagePlan(string from, string to) =>
            F("ui.explore.voyage_plan", from, to);
        public static string ExploreVoyageRisk(int power, int recommended) =>
            F("ui.explore.voyage_risk", power, recommended);
        public static string CommanderGoalOnboarding => G("ui.commander.goal_onboarding");
        public static string CommanderGoalPostOnboarding => G("ui.commander.goal_post");
        public static string CommanderGoalScanHint => G("ui.commander.scan_hint");
        public static string MenuSettings => G("ui.menu.settings");
        public static string MenuDebug => G("ui.menu.debug");
        public static string ExploreLegend => G("ui.explore.legend");
        public static string ExploreStatusDiscovery(string s) => F("ui.explore.status_discovery", s);
        public static string ExploreStatusLane(string s) => F("ui.explore.status_lane", s);
        public static string ExploreStatusDev(string s) => F("ui.explore.status_dev", s);
        public static string ExploreStatusFleet(string s) => F("ui.explore.status_fleet", s);
        public static string FormationFrontRow => G("ui.formation.front_row");
        public static string FormationBackRow => G("ui.formation.back_row");
        public static string FormationTeamSummary => G("ui.formation.team_summary");
        public static string BattleNextAction => G("ui.battle.next_action");
        public static string CraftQueueTitle => G("ui.craft.queue_title");
        public static string CraftRecipesTitle => G("ui.craft.recipes_title");
        public static string CraftOutputTitle => G("ui.craft.output_title");
        public static string ShipExpeditionBottleneck => G("ui.ship.expedition_bottleneck");
        public static string MarketNeedFilter => G("ui.market.need_filter");
        public static string MarketItemUse(string use) => F("ui.market.item_use", use);
        public static string RecruitPoolTitle => G("ui.recruit.pool_title");
        public static string RecruitPity(int current, int max) => F("ui.recruit.pity", current, max);
        public static string RecruitTicketSources => G("ui.recruit.ticket_sources");
        public static string InventoryNeedFilter => G("ui.inventory.need_filter");
        public static string InventorySource(string s) => F("ui.inventory.source", s);
        public static string InventoryUse(string s) => F("ui.inventory.use", s);
        public static string CharactersProfileHint => G("ui.characters.profile_hint");
        public static string CardsManageHint => G("ui.cards.manage_hint");
        public static string AccessibilityContrastNote => G("ui.accessibility.contrast_note");

        public static string DialogueBack => G("ui.dialogue.back");
        public static string DialogueForward => G("ui.dialogue.forward");
        public static string DialogueFastForward => G("ui.dialogue.fast_forward");
        public static string DialogueSkip => G("ui.dialogue.skip");
        public static string DialogueClose => G("ui.dialogue.close");
        public static string DialogueLog => G("ui.dialogue.log");
        public static string DialogueLogTitle => G("ui.dialogue.log_title");
        public static string DialoguePage(int current, int total) => F("ui.dialogue.page", current, total);
        public static string DebugTestDialogue => G("ui.debug.test_dialogue");

        public static string ProductionSkillGate(string skill, int required, int best, int correction) =>
            F("ui.progress.skill_gate", skill, required, best, correction);
        public static string EnergyRankMaxed => G("ui.progress.rank_maxed");
        public static string EnergyRankNeedCredits(int amount) => F("ui.progress.rank_need_credits", amount);
        public static string EnergyRankNeedScrap(int amount) => F("ui.progress.rank_need_scrap", amount);
        public static string EnergyRankAscended(string name, string rank) => F("ui.progress.rank_ascended", name, rank);
        public static string EnergyRankLabel(string rank) => F("ui.progress.rank_label", rank);
        public static string EnergyAscend => G("ui.progress.ascend");
        public static string CommanderLeveled(int level) => F("ui.progress.commander_leveled", level);
        public static string ProfessionMilestone(string name, string skill, int level, string spec) =>
            F("ui.progress.profession_milestone", name, skill, level, spec);
        public static string SpecDialogTitle => G("ui.progress.spec_title");
        public static string SpecDialogBody(string name, string skill, int level, string spec) =>
            F("ui.progress.spec_body", name, skill, level, spec);
        public static string SpecKeep => G("ui.progress.spec_keep");
        public static string SpecOther => G("ui.progress.spec_other");
        public static string SpecChanged(string name, string spec) => F("ui.progress.spec_changed", name, spec);
        public static string ProfessionSkillsLine(int gather, int craft, int scan, int nav, int logistics) =>
            F("ui.progress.skills_line", gather, craft, scan, nav, logistics);
        public static string StoredXpHint(float stored) => F("ui.progress.stored_xp", stored);
        public static string CraftReqLine(string skill, int required, int best) =>
            F("ui.progress.craft_req", skill, required, best);
        public static string EquipmentBlueprintRequired => G("ui.equip.blueprint_required");
        public static string EquipmentNpcSummary(string names) => F("ui.equip.npc_summary", names);
        public static string EquipmentDropFeedback(string summary) => F("ui.equip.drop_feedback", summary);
        public static string TeamPowerLine(float power) => F("ui.progress.team_power", power);
        public static string GatherReqLine(string skill, int required, int best) =>
            F("ui.progress.gather_req", ProfessionSkillShort(skill), required, best);
        public static string CombatXpLabel => G("ui.progress.combat_xp");
        public static string CombatLevelLabel => G("ui.progress.combat_level");
        public static string DetailGrowth => G("ui.formation.growth");
        public static string DetailSkillSlotHint => G("ui.formation.skill_slot_hint");
        public static string DetailExpertiseSlotHint => G("ui.formation.expertise_slot_hint");
        public static string CommanderXpLabel => G("ui.progress.commander_xp");
        public static string CommanderLvXp(int level, float current, float needed) =>
            F("ui.progress.commander_lv_xp", level, current, needed);
        public static string DeckPowerLabel(int power) => F("ui.progress.deck_power", power);
        public static string ProfessionSkillShort(string skill) => skill switch
        {
            "Gather" => G("ui.progress.skill_gather"),
            "Craft" => G("ui.progress.skill_craft"),
            "Scan" => G("ui.progress.skill_scan"),
            "Navigate" => G("ui.progress.skill_nav"),
            "Logistics" => G("ui.progress.skill_logistics"),
            _ => skill
        };
        public static string ProfessionSkillFull(string skill) => skill switch
        {
            "Gather" => G("ui.progress.skill_gather_full"),
            "Craft" => G("ui.progress.skill_craft_full"),
            "Scan" => G("ui.progress.skill_scan_full"),
            "Navigate" => G("ui.progress.skill_nav_full"),
            "Logistics" => G("ui.progress.skill_logistics_full"),
            _ => ProfessionSkillShort(skill)
        };
        public static string GrowthSourceCombat => G("ui.progress.source_combat");
        public static string GrowthSource(string skill) => skill switch
        {
            "Gather" => G("ui.progress.source_gather"),
            "Craft" => G("ui.progress.source_craft"),
            "Scan" => G("ui.progress.source_scan"),
            "Navigate" => G("ui.progress.source_nav"),
            "Logistics" => G("ui.progress.source_logistics"),
            _ => ""
        };

        public static string NavGroupLabel(NavGroup group) => group switch
        {
            NavGroup.Bridge => NavGroupBridge,
            NavGroup.StarMap => NavGroupStarMap,
            NavGroup.Fleet => NavGroupFleet,
            NavGroup.Industry => NavGroupIndustry,
            NavGroup.Warehouse => NavGroupWarehouse,
            NavGroup.Starport => NavGroupStarport,
            _ => NavGroupBridge
        };
    }
}

