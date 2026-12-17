using System.Collections.Generic;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Economy.Domain.Outfits;
using Assets.Resources.Scripts.Entity;
using TMPro;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>Native character roster: unique names, copy counts, inspect / dismantle copies.</summary>
    internal sealed class CharactersScreen
    {
        private readonly Transform root;
        private readonly List<NexusProgressUi.XpBar> selectedXpBars = new List<NexusProgressUi.XpBar>();
        private CharacterName selectedName = CharacterName.Default;
        private CardEntity selectedCopy;

        private CharactersScreen(Transform root)
        {
            this.root = root;
        }

        public GameObject Root => root.gameObject;

        public static CharactersScreen Build(Transform parent)
        {
            var panel = NexusUiFactory.CreatePanel(
                parent, "Characters Screen", NexusTheme.Background,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var screen = new CharactersScreen(panel.transform);
            screen.Rebuild();
            return screen;
        }

        public void Rebuild()
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.GetChild(i).gameObject);

            var all = CardCollectionUi.AllCards();
            var groups = Group(all);
            if (selectedName != CharacterName.Default && !groups.ContainsKey(selectedName))
            {
                selectedName = CharacterName.Default;
                selectedCopy = null;
            }

            NexusUiFactory.CreateText(
                root, "Title", UiText.CharactersTitle,
                new Vector2(28f, 16f), new Vector2(640f, 32f), 22f, NexusTheme.Gold,
                TextAlignmentOptions.Left, FontStyles.Bold);
            NexusUiFactory.CreateText(
                root, "Hint", UiText.CharactersProfileHint + " · " + UiText.CharactersHint(groups.Count, all.Count),
                new Vector2(28f, 48f), new Vector2(1100f, 24f), 13f, NexusTheme.MutedText);

            const float cardW = 168f;
            const float cardH = 230f;
            const float gap = 14f;
            const int cols = 6;
            var names = new List<CharacterName>(groups.Keys);
            names.Sort((a, b) =>
            {
                int t = Best(groups[b]).CharacterTier.CompareTo(Best(groups[a]).CharacterTier);
                return t != 0 ? t : string.CompareOrdinal(a.ToString(), b.ToString());
            });
            if (selectedName == CharacterName.Default && names.Count > 0)
            {
                // Open with the first character inspected instead of an empty detail panel.
                selectedName = names[0];
                selectedCopy = Best(groups[selectedName]);
            }

            var content = CardCollectionUi.CreateScroll(root, new Vector2(28f, 88f), new Vector2(1080f, 800f));
            for (var i = 0; i < names.Count; i++)
            {
                var name = names[i];
                var copies = groups[name];
                var best = Best(copies);
                int col = i % cols;
                int row = i / cols;
                var captured = name;
                CardCollectionUi.DrawPortraitButton(
                    content, best,
                    new Vector2(10f + col * (cardW + gap), 10f + row * (cardH + gap)),
                    new Vector2(cardW, cardH),
                    UiText.CharacterCopies(copies.Count),
                    selectedName == captured,
                    () =>
                    {
                        selectedName = captured;
                        selectedCopy = Best(groups[captured]);
                        Rebuild();
                    });
            }

            var rows = Mathf.Max(1, (names.Count + cols - 1) / cols);
            content.GetComponent<RectTransform>().sizeDelta =
                new Vector2(0f, Mathf.Max(800f, 20f + rows * (cardH + gap)));

            CardEntity detail = selectedCopy;
            if (detail == null && selectedName != CharacterName.Default && groups.ContainsKey(selectedName))
                detail = Best(groups[selectedName]);

            selectedXpBars.Clear();
            CardCollectionUi.DrawDetail(
                root, detail, new Vector2(1130f, 64f), new Vector2(540f, 560f),
                () => CardCollectionUi.ShowDismantleConfirm(root, detail, Rebuild),
                selectedXpBars);

            if (detail != null && groups.TryGetValue(detail.characterName, out var copiesOf))
            {
                DrawCopyStrip(copiesOf);
                DrawOutfitPicker(detail);
            }
        }

        private void DrawOutfitPicker(CardEntity detail)
        {
            OutfitService.EnsureLoaded();
            var box = NexusUiFactory.CreateBox(
                root, "Outfit Picker", new Vector2(1130f, 710f), new Vector2(540f, 240f),
                NexusTheme.Surface, NexusTheme.BorderSoft);
            NexusUiFactory.CreateText(
                box.transform, "Title", UiText.OutfitPickerTitle,
                new Vector2(18f, 12f), new Vector2(500f, 26f), 15f, NexusTheme.Gold,
                TextAlignmentOptions.Left, FontStyles.Bold);

            var character = detail.characterName.ToString();
            var equipped = OutfitService.Equipped(character);
            var outfits = OutfitService.Catalog?.ForCharacter(character)
                ?? new List<OutfitDef>();
            for (var i = 0; i < outfits.Count; i++)
            {
                var outfit = outfits[i];
                if (outfit == null) continue;
                var owned = OutfitRules.IsUnlocked(OutfitService.State, outfit.outfitId);
                var isEquipped = equipped != null && equipped.outfitId == outfit.outfitId;
                var bonusParts = new List<string>();
                foreach (var bonus in outfit.bonus ?? new List<OutfitStatBonus>())
                {
                    if (bonus == null) continue;
                    bonusParts.Add(bonus.stat + " +" + Mathf.RoundToInt(bonus.value * 100f) + "%");
                }
                var y = 46f + i * 58f;
                NexusUiFactory.CreateText(
                    box.transform, "Outfit " + outfit.outfitId,
                    UiText.ItemName(Assets.Resources.Scripts.Economy.Domain.ItemCatalog.Get(outfit.itemDefId))
                    + "  " + (owned ? UiText.OutfitBonus(string.Join(", ", bonusParts)) : UiText.OutfitLocked),
                    new Vector2(18f, y + 8f), new Vector2(330f, 38f), 11f,
                    owned ? NexusTheme.Text : NexusTheme.DimText);
                var captured = outfit;
                NexusUiFactory.CreateButton(
                    box.transform, "Equip " + outfit.outfitId,
                    isEquipped ? UiText.OutfitUnequip : (owned ? UiText.OutfitEquip : UiText.OutfitLocked),
                    new Vector2(365f, y), new Vector2(145f, 38f),
                    () =>
                    {
                        if (!owned) return;
                        if (isEquipped) OutfitService.Unequip(character);
                        else OutfitService.Equip(captured.outfitId, character);
                        detail.RefreshDerivedStats();
                        Rebuild();
                    },
                    isEquipped ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f) : NexusTheme.SurfaceRaised,
                    isEquipped ? NexusTheme.Gold : NexusTheme.Text, 11f);
            }

            if (equipped != null && OutfitService.ResolvePortraitKey(character) == character + "_01")
            {
                NexusUiFactory.CreateText(
                    box.transform, "PortraitFallback", UiText.OutfitPortraitFallback,
                    new Vector2(18f, 190f), new Vector2(500f, 30f), 10f, NexusTheme.DimText);
            }
        }

        private void DrawCopyStrip(List<CardEntity> copies)
        {
            NexusUiFactory.CreateText(
                root, "CopiesTitle", UiText.CharacterCopyList,
                new Vector2(1130f, 640f), new Vector2(540f, 24f), 13f, NexusTheme.MutedText,
                TextAlignmentOptions.Left, FontStyles.Bold);

            float x = 1130f;
            foreach (var copy in copies)
            {
                if (copy == null) continue;
                var captured = copy;
                bool on = selectedCopy != null && selectedCopy.id == captured.id;
                NexusUiFactory.CreateButton(
                    root, "Copy " + captured.id,
                    UiText.TierShort(captured.CharacterTier.ToString()) + " Lv." + captured.Level,
                    new Vector2(x, 656f), new Vector2(120f, 44f),
                    () =>
                    {
                        selectedCopy = captured;
                        Rebuild();
                    },
                    on ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f) : NexusTheme.SurfaceRaised,
                    on ? NexusTheme.Gold : NexusTheme.Text,
                    11f);
                x += 128f;
                if (x > 1540f) break;
            }
        }

        public void RefreshProgressBars()
        {
            if (selectedCopy == null || selectedXpBars.Count == 0)
                return;
            selectedCopy.EnsureProgressionDefaults();
            NexusProgressUi.ApplyCardXpBars(selectedCopy, selectedXpBars);
        }

        private static Dictionary<CharacterName, List<CardEntity>> Group(List<CardEntity> cards)
        {
            var map = new Dictionary<CharacterName, List<CardEntity>>();
            foreach (var card in cards)
            {
                if (card == null) continue;
                if (!map.TryGetValue(card.characterName, out var list))
                {
                    list = new List<CardEntity>();
                    map[card.characterName] = list;
                }

                list.Add(card);
            }

            return map;
        }

        private static CardEntity Best(List<CardEntity> copies)
        {
            CardEntity best = null;
            foreach (var copy in copies)
            {
                if (copy == null) continue;
                if (best == null || copy.CharacterTier > best.CharacterTier ||
                    (copy.CharacterTier == best.CharacterTier && copy.Level > best.Level))
                    best = copy;
            }

            return best;
        }
    }
}
