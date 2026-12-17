using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Economy.Domain.Outfits;
using Assets.Resources.Scripts.Market;
using Assets.Resources.Scripts.Outfits;
using Assets.Resources.Scripts.Utils;

namespace Assets.Resources.Scripts.Economy
{
    /// <summary>Runtime bridge for outfit inventory items, save state, stats, tailor stock, and portraits.</summary>
    public static class OutfitService
    {
        public const int TailorVoucherCost = 10;
        public const int TailorCreditCost = 250;
        public const int TailorStockCount = 4;

        public static OutfitSaveState State { get; private set; }
        public static OutfitCatalog Catalog { get; private set; }
        private static bool loaded;
        private static bool dirty;
        private static string boundPlayerId;

        public static void Clear()
        {
            State = null;
            Catalog = null;
            loaded = false;
            dirty = false;
            boundPlayerId = null;
        }

        public static void EnsureLoaded(DataUtil dataUtil = null)
        {
            var util = dataUtil ?? DataUtil.Instance;
            var playerId = util?.currentPlayer?.playerID;
            if (loaded && !string.IsNullOrEmpty(playerId) && boundPlayerId != playerId)
                Clear();
            if (loaded) return;
            Catalog = OutfitCatalogLoader.Catalog;
            State = util?.LoadOutfitState() ?? new OutfitSaveState();
            State.unlocked ??= new List<OwnedOutfit>();
            State.equipped ??= new List<EquippedOutfit>();
            loaded = true;
            boundPlayerId = playerId;
            if (util != null && !string.IsNullOrEmpty(playerId)
                && util.ReadOutfitStateFromDirectory(util.GetPlayerSavePath(playerId)) == null)
            {
                dirty = true;
                Save(util);
            }
        }

        public static void Save(DataUtil dataUtil = null)
        {
            if (!loaded || State == null) return;
            var util = dataUtil ?? DataUtil.Instance;
            if (util == null || !dirty) return;
            if (util.SaveOutfitState(State)) dirty = false;
        }

        public static float ApplyPanelStat(float baseValue, string characterName, string stat)
        {
            EnsureLoaded();
            var block = new OutfitStatBlock(0f, 0f, 0f, 0f);
            if (stat == "hp") block.Hp = baseValue;
            else if (stat == "attack") block.Attack = baseValue;
            else if (stat == "defense") block.Defense = baseValue;
            else if (stat == "speed") block.Speed = baseValue;
            var adjusted = OutfitRules.Apply(block, State, Catalog, characterName);
            return stat == "hp" ? adjusted.Hp
                : stat == "attack" ? adjusted.Attack
                : stat == "defense" ? adjusted.Defense
                : adjusted.Speed;
        }

        public static Dictionary<string, float> CharacterBonuses(string characterName)
        {
            EnsureLoaded();
            return OutfitRules.CharacterBonuses(State, Catalog, characterName);
        }

        public static OutfitDef Equipped(string characterName)
        {
            EnsureLoaded();
            var id = OutfitRules.EquippedOutfitId(State, characterName);
            return Catalog != null && Catalog.TryGet(id, out var def) ? def : null;
        }

        public static EconomyCommandResult TryUseOutfitItem(string itemDefId)
        {
            EnsureLoaded();
            if (Catalog == null || !Catalog.TryGet(itemDefId, out var def))
                return EconomyCommandResult.Fail("Unknown outfit.");
            if (ProductionService.CountLocal(itemDefId) < 1)
                return EconomyCommandResult.Fail("Outfit item not found.");
            var preview = OutfitRules.FindOwned(State, def.outfitId);
            if (preview != null && preview.star >= OutfitRules.MaxStar)
                return EconomyCommandResult.Fail("Outfit is at max stars.");
            if (!ProductionService.TryConsumeLocal(itemDefId, 1))
                return EconomyCommandResult.Fail("Could not consume outfit item.");
            var result = OutfitRules.Use(State, def);
            if (result == OutfitUseResult.Invalid || result == OutfitUseResult.AtMaxStar)
            {
                ProductionService.TryAddLocal(ItemFactory.FromDef(itemDefId, 1));
                return EconomyCommandResult.Fail("Could not use outfit item.");
            }
            dirty = true;
            Save();
            return EconomyCommandResult.Ok(result == OutfitUseResult.Unlocked ? "Outfit unlocked." : "Outfit star raised.");
        }

        public static EconomyCommandResult TryDismantleOutfitItem(string itemDefId)
        {
            EnsureLoaded();
            if (Catalog == null || !Catalog.TryGet(itemDefId, out var def) || ProductionService.CountLocal(itemDefId) < 1)
                return EconomyCommandResult.Fail("Outfit item not found.");
            if (!ProductionService.TryConsumeLocal(itemDefId, 1))
                return EconomyCommandResult.Fail("Could not consume outfit item.");
            var tickets = OutfitRules.Dismantle(State, def);
            dirty = true;
            Save();
            if (tickets > 0) ProductionService.TryAddLocal(ItemFactory.FromDef(OutfitItemDefs.TailorVoucherDefId, tickets));
            return EconomyCommandResult.Ok("Tailor vouchers +" + tickets + ".");
        }

        public static bool Equip(string outfitId, string characterName)
        {
            EnsureLoaded();
            if (Catalog == null || !Catalog.TryGet(outfitId, out var def)) return false;
            var ok = OutfitRules.Equip(State, def, characterName);
            if (ok) { dirty = true; Save(); }
            return ok;
        }

        public static void Unequip(string characterName)
        {
            EnsureLoaded();
            OutfitRules.Unequip(State, characterName);
            dirty = true;
            Save();
        }

        public static int CurrentWeekIndex => (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / (7 * 24 * 60 * 60));

        public static IReadOnlyList<OutfitDef> TailorStock() =>
            OutfitRules.TailorWeeklyStock(Catalog ?? OutfitCatalogLoader.Catalog, CurrentWeekIndex, TailorStockCount);

        public static EconomyCommandResult TryBuyFromTailor(string outfitId)
        {
            EnsureLoaded();
            if (Catalog == null || !Catalog.TryGet(outfitId, out var def)) return EconomyCommandResult.Fail("Unknown outfit.");
            var inStock = false;
            foreach (var item in TailorStock()) if (item.outfitId == outfitId) { inStock = true; break; }
            if (!inStock) return EconomyCommandResult.Fail("Outfit is not in this week's rotation.");
            if (State.tailorTickets < TailorVoucherCost)
                return EconomyCommandResult.Fail("Not enough tailor vouchers.");
            if (CurrencyService.Credits < TailorCreditCost)
                return EconomyCommandResult.Fail("Not enough credits.");
            if (!CurrencyService.TrySpendCredits(TailorCreditCost, out var error))
                return EconomyCommandResult.Fail(error ?? "Could not spend credits.");
            State.tailorTickets -= TailorVoucherCost;
            dirty = true;
            if (!ProductionService.TryAddLocal(ItemFactory.FromDef(def.itemDefId, 1)))
            {
                State.tailorTickets += TailorVoucherCost;
                CurrencyService.AddCredits(TailorCreditCost);
                return EconomyCommandResult.Fail("Warehouse full.");
            }
            Save();
            return EconomyCommandResult.Ok("Outfit added to warehouse.");
        }

        public static string ResolvePortraitKey(string characterName)
        {
            var defaultKey = characterName + "_01";
            var def = Equipped(characterName);
            if (def == null) return defaultKey;
            var exists = UnityEngine.Resources.Load<UnityEngine.Sprite>(Assets.Resources.Scripts.Utils.ImageUtil.characterImagePath + def.portraitKey) != null;
            return OutfitPortraitRules.Resolve(def.portraitKey, defaultKey, exists);
        }
    }
}
