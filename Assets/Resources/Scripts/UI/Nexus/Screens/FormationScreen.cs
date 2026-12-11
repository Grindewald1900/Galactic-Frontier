using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Characters;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Deck.Domain;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Progression;
using Assets.Resources.Scripts.Progression.Domain;
using Assets.Resources.Scripts.Scene;
using Assets.Resources.Scripts.UI.Nexus.Tutorial;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Multi-deck formation editor: switch unlocked decks, edit 5 slots, set active combat deck.
    /// Idle decks are backup presets (P1.5); running decks require stop before edit.
    /// </summary>
    internal sealed class FormationScreen
    {
        private readonly Transform root;
        private readonly Transform deckTabsRoot;
        private readonly Transform rosterRoot;
        private readonly Transform slotsRoot;
        private readonly Transform detailRoot;
        private readonly TextMeshProUGUI statsText;
        private readonly TextMeshProUGUI statusText;
        private Button setCombatButton;
        private Button strategyButton;
        private Button stopButton;
        private Button enterBattleButton;
        private Button trainingButton;
        private int selectedSlot = -1;
        private CardEntity selectedCard;
        private string pendingStopDeckId = "";
        private readonly List<NexusProgressUi.XpBar> selectedCardXpBars = new List<NexusProgressUi.XpBar>();
        private TextMeshProUGUI characterXpValue;
        private NexusProgressUi.XpBar characterXpBar;
        private readonly List<TextMeshProUGUI> growthValueLabels = new List<TextMeshProUGUI>();
        private readonly List<NexusProgressUi.XpBar> growthBars = new List<NexusProgressUi.XpBar>();
        private int archetypeFilter;
        private int factionFilter;
        private int rarityFilter;
        private int sortMode;
        /// <summary>0 = All, 1 = Idle (not slotted), 2 = Busy (occupied / running).</summary>
        private int occupancyFilter;
        private string openFilterMenu = "";
        private bool trainingSelectionMode;
        private readonly HashSet<string> selectedTrainingIds = new HashSet<string>();

        private const float DeckBarH = 92f;
        private const float SlotBarH = 268f;
        private const float RosterW = 300f;
        private const float StatsW = 268f;

        private static readonly Archetype[] ArchetypeCycle =
        {
            Archetype.Assassin, Archetype.Magician, Archetype.Mechanician,
            Archetype.Monster, Archetype.Potioneer, Archetype.Warrior
        };

        private static readonly EquipSlot[] GearSlots =
        {
            EquipSlot.Weapon, EquipSlot.Armor, EquipSlot.Accessory, EquipSlot.Tool
        };

        private static readonly CharacterTier[] RarityMins =
        {
            CharacterTier.None,
            CharacterTier.TierB,
            CharacterTier.TierA,
            CharacterTier.TierS,
            CharacterTier.TierSS
        };

        private FormationScreen(
            Transform root,
            Transform deckTabsRoot,
            Transform rosterRoot,
            Transform slotsRoot,
            Transform detailRoot,
            TextMeshProUGUI statsText,
            TextMeshProUGUI statusText)
        {
            this.root = root;
            this.deckTabsRoot = deckTabsRoot;
            this.rosterRoot = rosterRoot;
            this.slotsRoot = slotsRoot;
            this.detailRoot = detailRoot;
            this.statsText = statsText;
            this.statusText = statusText;
        }

        public static FormationScreen Build(Transform parent)
        {
            GameObject root = NexusUiFactory.CreatePanel(
                parent,
                "Formation Screen",
                NexusTheme.Background,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            GameObject deckBar = NexusUiFactory.CreatePanel(
                root.transform,
                "DeckTabs",
                NexusTheme.Surface,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0f, -DeckBarH),
                new Vector2(0f, 0f),
                true);
            NexusUiFactory.CreateText(
                deckBar.transform,
                "Header",
                UiText.DeckListHeader,
                new Vector2(16f, 8f),
                new Vector2(240f, 22f),
                12f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            GameObject roster = NexusUiFactory.CreatePanel(
                root.transform,
                "Roster",
                NexusTheme.Surface,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0f),
                new Vector2(RosterW, -DeckBarH),
                true);
            roster.AddComponent<RectMask2D>();
            NexusUiFactory.CreateText(
                roster.transform,
                "Header",
                UiText.AvailableCharacters,
                new Vector2(12f, 8f),
                new Vector2(256f, 24f),
                13f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            GameObject center = NexusUiFactory.CreatePanel(
                root.transform,
                "Detail",
                NexusTheme.Background,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(RosterW, SlotBarH),
                new Vector2(-StatsW, -DeckBarH));
            center.AddComponent<RectMask2D>();
            NexusUiFactory.CreateText(
                center.transform,
                "Header",
                UiText.FormationTitle,
                new Vector2(24f, 12f),
                new Vector2(520f, 28f),
                20f,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            GameObject slotBar = NexusUiFactory.CreatePanel(
                root.transform,
                "SlotBar",
                NexusTheme.Surface,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(RosterW, 0f),
                new Vector2(0f, SlotBarH),
                true);
            // No RectMask2D here: the shared deck slot uses a stencil Mask for circular busts, and a stencil
            // Mask nested in a RectMask2D rendered the bust as a solid cyan square.
            NexusUiFactory.CreateText(
                slotBar.transform,
                "Header",
                UiText.DeckLineup,
                new Vector2(16f, 8f),
                new Vector2(420f, 20f),
                12f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            GameObject slotsHost = new GameObject("Slots", typeof(RectTransform));
            slotsHost.transform.SetParent(slotBar.transform, false);
            var slotsRect = slotsHost.GetComponent<RectTransform>();
            // Stretch across the whole bottom slot bar (roster -> right edge) so the shared big-avatar slots
            // have room for name, Lv and the position chip (design Page a3e0a58f item 3).
            slotsRect.anchorMin = new Vector2(0f, 1f);
            slotsRect.anchorMax = new Vector2(1f, 1f);
            slotsRect.pivot = new Vector2(0f, 1f);
            slotsRect.offsetMin = new Vector2(NexusTheme.SpaceLg, -256f);
            slotsRect.offsetMax = new Vector2(-NexusTheme.SpaceLg, -36f);

            GameObject stats = NexusUiFactory.CreatePanel(
                root.transform,
                "Stats",
                NexusTheme.Surface,
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(-StatsW, SlotBarH),
                new Vector2(0f, -DeckBarH),
                true);
            stats.AddComponent<RectMask2D>();
            NexusUiFactory.CreateText(
                stats.transform,
                "Header",
                UiText.FormationStats,
                new Vector2(16f, 14f),
                new Vector2(240f, 28f),
                14f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            var statsText = NexusUiFactory.CreateText(
                stats.transform,
                "Values",
                string.Empty,
                new Vector2(16f, 36f),
                new Vector2(StatsW - 32f, 180f),
                12f,
                NexusTheme.Text);
            statsText.textWrappingMode = TextWrappingModes.Normal;
            statsText.overflowMode = TextOverflowModes.Truncate;
            var valuesRect = statsText.rectTransform;
            valuesRect.anchorMin = new Vector2(0f, 0f);
            valuesRect.anchorMax = new Vector2(1f, 1f);
            valuesRect.offsetMin = new Vector2(16f, 228f);
            valuesRect.offsetMax = new Vector2(-16f, -36f);
            var statusText = NexusUiFactory.CreateText(
                stats.transform,
                "Status",
                string.Empty,
                new Vector2(16f, 0f),
                new Vector2(StatsW - 32f, 36f),
                11f,
                NexusTheme.Gold);
            statusText.textWrappingMode = TextWrappingModes.Normal;
            statusText.overflowMode = TextOverflowModes.Ellipsis;
            PinBottomLeft(statusText, 16f, 188f, new Vector2(StatsW - 32f, 36f));

            var screen = new FormationScreen(
                root.transform,
                deckBar.transform,
                roster.transform,
                slotsHost.transform,
                center.transform,
                statsText,
                statusText);
            screen.Rebuild();

            var setCombat = NexusUiFactory.CreateButton(
                stats.transform,
                "SetCombat",
                UiText.SetCombatDeck,
                new Vector2(16f, 340f),
                new Vector2(StatsW - 32f, 40f),
                () => screen.SetAsCombatDeck(),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.16f),
                NexusTheme.Cyan,
                13f);
            var strategyBtn = NexusUiFactory.CreateButton(
                stats.transform,
                "Strategy",
                UiText.CycleStrategy,
                new Vector2(16f, 388f),
                new Vector2(StatsW - 32f, 40f),
                () => screen.CycleStrategy(),
                NexusTheme.WithAlpha(NexusTheme.Purple, 0.16f),
                NexusTheme.Purple,
                13f);
            var stopBtn = NexusUiFactory.CreateButton(
                stats.transform,
                "Stop",
                UiText.StopAction,
                new Vector2(16f, 436f),
                new Vector2(StatsW - 32f, 40f),
                () => screen.TryStopEditingDeck(),
                NexusTheme.WithAlpha(NexusTheme.Gold, 0.12f),
                NexusTheme.Gold,
                13f);
            var enterBattleBtn = NexusUiFactory.CreateButton(
                stats.transform,
                "EnterBattle",
                UiText.EnterBattle,
                new Vector2(16f, 484f),
                new Vector2(StatsW - 32f, 40f),
                () => screen.TryEnterLiveBattle(),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.2f),
                NexusTheme.Cyan,
                13f);
            var trainBtn = NexusUiFactory.CreateButton(
                stats.transform,
                "Train",
                UiText.StartTraining,
                new Vector2(16f, 532f),
                new Vector2(StatsW - 32f, 40f),
                () => screen.TryStartOrSelectTraining(),
                NexusTheme.WithAlpha(NexusTheme.Purple, 0.16f),
                NexusTheme.Purple,
                13f);

            screen.setCombatButton = setCombat;
            screen.strategyButton = strategyBtn;
            screen.stopButton = stopBtn;
            screen.enterBattleButton = enterBattleBtn;
            screen.trainingButton = trainBtn;
            screen.LayoutDeckButtons();

            return screen;
        }

        /// <summary>
        /// Stacks the stats-panel buttons from the bottom up. Combat controls only exist for the
        /// active combat deck; every other deck just offers promotion into the combat slot.
        /// </summary>
        private void LayoutDeckButtons()
        {
            if (setCombatButton == null) return;

            var editing = DeckService.GetEditingDeck();
            bool isCombatDeck = editing != null && editing.deckId == DeckService.GetActiveCombatDeck()?.deckId;
            bool busy = editing != null && editing.IsActionBusy;
            var size = new Vector2(StatsW - 32f, 40f);
            float bottom = 12f;

            if (stopButton != null)
            {
                var stopLabel = stopButton.GetComponentInChildren<TextMeshProUGUI>();
                if (stopLabel != null)
                {
                    if (busy && editing?.action != null)
                    {
                        string actionName = UiText.DeckActionTypeLabel(editing.action.actionType.ToString());
                        string target = string.IsNullOrEmpty(editing.action.targetId)
                            ? ""
                            : editing.action.targetId;
                        var targetRegion = RegionCatalog.Get(target);
                        if (targetRegion != null)
                            target = UiText.T(targetRegion.displayNameEn, targetRegion.displayNameZh);
                        stopLabel.text = string.IsNullOrEmpty(target)
                            ? UiText.StopNamedAction(actionName)
                            : UiText.StopNamedTarget(actionName, target);
                    }
                    else
                        stopLabel.text = UiText.StopAction;
                }
            }

            void Stack(Component button, bool visible)
            {
                if (button == null) return;
                button.gameObject.SetActive(visible);
                if (!visible) return;
                PinBottomLeft(button, 16f, bottom, size);
                bottom += 44f;
            }

            bool autoCombatRunning = busy
                && editing.action != null
                && editing.action.actionType == DeckActionType.AutoCombat
                && isCombatDeck;
            bool mainCombatRunning = busy
                && editing.action != null
                && editing.action.actionType == DeckActionType.MainCombat
                && isCombatDeck;
            bool canEnterBattle = isCombatDeck
                && (LiveBattleSession.CanResume || autoCombatRunning || mainCombatRunning);

            // Bottom → up: Stop, Enter Battle, Strategy, Set Combat
            // Visual order: Strategy → Enter Battle → Stop Area Battle
            Stack(stopButton, busy);
            Stack(enterBattleButton, canEnterBattle);
            Stack(trainingButton, !busy && editing != null && editing.MemberCount > 0);
            Stack(strategyButton, isCombatDeck);
            Stack(setCombatButton, !isCombatDeck);
        }

        public GameObject Root => root.gameObject;

        public void Rebuild()
        {
            TutorialGuideService.UnregisterAnchor("formation_empty_slot");
            TutorialGuideService.UnregisterAnchor("formation_front_slot");
            TutorialGuideService.UnregisterAnchor("formation_join");
            CloseFilterMenu();
            CloseGearPicker();
            ClearChildren(deckTabsRoot, keepHeader: true);
            ClearChildren(rosterRoot, keepHeader: true);
            ClearChildren(detailRoot, keepHeader: true);
            ClearChildren(slotsRoot, keepHeader: false);
            selectedCardXpBars.Clear();
            growthBars.Clear();
            growthValueLabels.Clear();
            characterXpBar = null;
            characterXpValue = null;

            List<CardEntity> all = CardListManager.Instance?.GetCardEntities() ?? new List<CardEntity>();
            if (DataUtil.Instance != null)
                DeckService.EnsureLoaded(DataUtil.Instance, all);
            if (!trainingSelectionMode)
            {
                selectedTrainingIds.Clear();
                var deck = DeckService.GetEditingDeck();
                if (deck?.trainingCardIds != null)
                    foreach (var id in deck.trainingCardIds)
                        if (!string.IsNullOrEmpty(id)) selectedTrainingIds.Add(id);
            }

            BuildDeckTabs();
            BuildRoster(all);
            EnsureSelectedCard(all);
            BuildDetail(all);
            BuildSlots(all);
            RefreshStats(all);
            LayoutDeckButtons();
            GfUiScreenMotion.PlayPanelEnter(root);
            if (rosterRoot != null)
                GfUiScreenMotion.StaggerChildren(rosterRoot, 12);
        }

        private void BuildDeckTabs()
        {
            var decks = DeckService.GetDecks();
            float x = 16f;
            for (var i = 0; i < decks.Count; i++)
            {
                var deck = decks[i];
                if (deck == null) continue;
                var deckId = deck.deckId;
                bool selected = deckId == DeckService.EditingDeckId;
                bool combat = deckId == DeckService.GetActiveCombatDeck()?.deckId;
                Color fill = !deck.unlocked
                    ? NexusTheme.WithAlpha(NexusTheme.DimText, 0.2f)
                    : selected
                        ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f)
                        : NexusTheme.SurfaceRaised;
                Color border = selected ? NexusTheme.Gold : NexusTheme.BorderSoft;

                string label = deck.unlocked
                    ? Truncate(deck.displayName, 14)
                    : $"{UiText.DeckLocked} {i + 1}";
                if (combat && deck.unlocked)
                    label = "★ " + label;

                GameObject tab = NexusUiFactory.CreateBox(
                    deckTabsRoot,
                    $"DeckTab {i}",
                    new Vector2(x, 36f),
                    new Vector2(170f, 48f),
                    fill,
                    border);
                NexusUiFactory.CreateText(
                    tab.transform,
                    "Name",
                    label,
                    new Vector2(8f, 6f),
                    new Vector2(154f, 20f),
                    12f,
                    deck.unlocked ? NexusTheme.Text : NexusTheme.DimText,
                    TextAlignmentOptions.Left,
                    FontStyles.Bold);
                string sub = deck.unlocked
                    ? $"{UiText.DeckPurposeLabel(deck.purpose.ToString())} · {MemberCountLabel(deck)}"
                    : UiText.DeckUnlockHint(
                        DeckUnlockTable.GetSlotUnlockRequirementEn(i),
                        DeckUnlockTable.GetSlotUnlockRequirementZh(i));
                NexusUiFactory.CreateText(
                    tab.transform,
                    "Sub",
                    Truncate(sub, 22),
                    new Vector2(8f, 26f),
                    new Vector2(154f, 18f),
                    10f,
                    NexusTheme.MutedText);

                var image = tab.GetComponent<Image>();
                image.raycastTarget = true;
                var button = tab.AddComponent<Button>();
                button.targetGraphic = image;
                int slotIndex = i;
                button.onClick.AddListener(() => OnDeckTabClicked(deckId, slotIndex, deck.unlocked));
                if (!deck.unlocked)
                {
                    var locked = tab.AddComponent<CanvasGroup>();
                    locked.alpha = 0.5f;
                    locked.interactable = true;
                    locked.blocksRaycasts = true;
                }
                x += 178f;
            }
        }

        private void OnDeckTabClicked(string deckId, int slotIndex, bool unlocked)
        {
            if (!unlocked)
            {
                statusText.text = UiText.DeckUnlockHint(
                    DeckUnlockTable.GetSlotUnlockRequirementEn(slotIndex),
                    DeckUnlockTable.GetSlotUnlockRequirementZh(slotIndex));
                return;
            }

            DeckService.TrySelectDeck(deckId);
            pendingStopDeckId = "";
            selectedCard = null;
            selectedSlot = -1;
            Rebuild();
        }

        private void EnsureSelectedCard(List<CardEntity> all)
        {
            if (selectedCard != null && all != null)
            {
                foreach (var entity in all)
                {
                    if (entity == null || entity.id != selectedCard.id)
                        continue;
                    selectedCard = entity;
                    return;
                }
            }

            selectedCard = null;
            var editing = DeckService.GetEditingDeck();
            var joinable = FilterAndSort(all, CollectEditingMemberIds(editing));
            if (joinable.Count > 0)
            {
                selectedCard = joinable[0];
                return;
            }

            if (editing == null)
                return;

            for (int i = 0; i < DeckConstants.SlotsPerDeck; i++)
            {
                var member = DeckService.FindMemberInSlot(editing.deckId, i, all);
                if (member == null)
                    continue;
                selectedCard = member;
                if (selectedSlot < 0)
                    selectedSlot = i;
                return;
            }
        }

        private void BuildRoster(List<CardEntity> all)
        {
            var editing = DeckService.GetEditingDeck();
            var memberIds = CollectEditingMemberIds(editing);
            var membership = BuildDeckMembership();
            var visible = FilterAndSort(all, memberIds);
            var header = rosterRoot.Find("Header")?.GetComponent<TextMeshProUGUI>();
            if (header != null)
            {
                int available = CountAvailableForDeck(all, memberIds);
                header.text = $"{UiText.AvailableCharacters}  {visible.Count}/{available}";
            }

            DrawRosterFilters();
            var content = CreateRosterScroll(rosterRoot);
            if (visible.Count == 0)
            {
                bool filtersOn = occupancyFilter != 0 || archetypeFilter > 0 || rarityFilter > 0 || factionFilter > 0;
                int owned = 0;
                if (all != null)
                {
                    foreach (var entity in all)
                    {
                        if (entity != null)
                            owned++;
                    }
                }

                bool allAssigned = !filtersOn && owned > 0 && memberIds != null && memberIds.Count >= owned;
                string emptyCopy = allAssigned
                    ? UiText.RosterAllAssigned
                    : occupancyFilter switch
                    {
                        1 => UiText.RosterEmptyIdle,
                        2 => UiText.RosterEmptyBusy,
                        _ => UiText.RosterEmpty
                    };
                var empty = NexusUiFactory.CreateText(
                    content,
                    "Empty",
                    emptyCopy,
                    new Vector2(8f, 8f),
                    new Vector2(240f, 80f),
                    12f,
                    NexusTheme.Text);
                empty.textWrappingMode = TextWrappingModes.Normal;
                return;
            }

            const float rowH = 64f;
            float y = 4f;
            foreach (CardEntity entity in visible)
            {
                DrawRosterRow(content, entity, membership, memberIds, y);
                y += rowH;
            }

            var contentRect = content.GetComponent<RectTransform>();
            contentRect.sizeDelta = new Vector2(0f, Mathf.Max(80f, 8f + visible.Count * rowH));
        }

        private void DrawRosterFilters()
        {
            DrawRosterFiltersOn(rosterRoot, Vector2.zero);
        }

        private void DrawRosterFiltersOn(Transform parent, Vector2 offset)
        {
            DrawFilterChip(
                parent,
                "FilterOccAll",
                new Vector2(12f, 34f) + offset,
                UiText.OccupancyFilterAll,
                occupancyFilter == 0,
                () =>
                {
                    occupancyFilter = 0;
                    Rebuild();
                });
            DrawFilterChip(
                parent,
                "FilterOccIdle",
                new Vector2(108f, 34f) + offset,
                UiText.OccupancyFilterIdle,
                occupancyFilter == 1,
                () =>
                {
                    occupancyFilter = 1;
                    Rebuild();
                });
            DrawFilterChip(
                parent,
                "FilterOccBusy",
                new Vector2(204f, 34f) + offset,
                UiText.OccupancyFilterBusy,
                occupancyFilter == 2,
                () =>
                {
                    occupancyFilter = 2;
                    Rebuild();
                });

            string typeValue = archetypeFilter == 0
                ? UiText.RosterFilterAll
                : UiText.ArchetypeLabel(ArchetypeCycle[archetypeFilter - 1].ToString());
            string factionValue = UiText.RosterFactionLabel(factionFilter);
            string rarityValue = UiText.RosterRarityLabel(rarityFilter);
            string sortValue = UiText.RosterSortLabel(sortMode);

            DrawFilterChip(
                parent,
                "FilterType",
                new Vector2(12f, 72f) + offset,
                $"{UiText.RosterTypeChip(typeValue)}  v",
                archetypeFilter != 0 || openFilterMenu == "type",
                () => ToggleFilterMenu("type"));
            DrawFilterChip(
                parent,
                "FilterFaction",
                new Vector2(150f, 72f) + offset,
                $"{UiText.RosterFactionChip(factionValue)}  v",
                factionFilter != 0 || openFilterMenu == "faction",
                () => ToggleFilterMenu("faction"));
            DrawFilterChip(
                parent,
                "FilterRarity",
                new Vector2(12f, 110f) + offset,
                $"{UiText.RosterRarityChip(rarityValue)}  v",
                rarityFilter != 0 || openFilterMenu == "rarity",
                () => ToggleFilterMenu("rarity"));
            DrawFilterChip(
                parent,
                "FilterSort",
                new Vector2(150f, 110f) + offset,
                $"{UiText.RosterSortChip(sortValue)}  v",
                sortMode != 0 || openFilterMenu == "sort",
                () => ToggleFilterMenu("sort"));
        }

        private void DrawFilterChip(
            Transform parent, string name, Vector2 position, string label, bool active, UnityAction onClick)
        {
            NexusUiFactory.CreateButton(
                parent,
                name,
                label,
                position,
                new Vector2(138f, 32f),
                onClick,
                active ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f) : NexusTheme.SurfaceRaised,
                active ? NexusTheme.Gold : NexusTheme.Text,
                10f);
        }

        private void ToggleFilterMenu(string id)
        {
            if (openFilterMenu == id)
            {
                CloseFilterMenu();
                return;
            }

            CloseFilterMenu();
            openFilterMenu = id;
            DrawFilterDropdown();
        }

        private void CloseFilterMenu()
        {
            openFilterMenu = "";
            Transform overlay = root.Find("FilterOverlay");
            if (overlay != null)
                UnityEngine.Object.DestroyImmediate(overlay.gameObject);
        }

        private void DrawFilterDropdown()
        {
            GameObject overlay = NexusUiFactory.CreatePanel(
                root,
                "FilterOverlay",
                NexusTheme.WithAlpha(Color.black, 0.28f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                true);
            overlay.transform.SetAsLastSibling();
            var dismiss = overlay.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(CloseFilterMenu);

            DrawRosterFiltersOn(overlay.transform, new Vector2(0f, DeckBarH));

            GetOpenMenuSpec(out Vector2 rosterChipPos, out string[] options, out int selected);
            const float itemH = 28f;
            float width = 168f;
            float height = 8f + options.Length * itemH;
            float menuX = rosterChipPos.x;
            if (menuX + width > RosterW - 8f)
                menuX = Mathf.Max(8f, RosterW - 8f - width);
            Vector2 menuPos = new Vector2(menuX, DeckBarH + rosterChipPos.y + 34f);

            GameObject menu = NexusUiFactory.CreateBox(
                overlay.transform,
                "FilterMenu",
                menuPos,
                new Vector2(width, height),
                NexusTheme.SurfaceRaised,
                NexusTheme.Gold);
            menu.GetComponent<Image>().raycastTarget = true;

            for (int i = 0; i < options.Length; i++)
            {
                int captured = i;
                bool isSelected = captured == selected;
                NexusUiFactory.CreateButton(
                    menu.transform,
                    "Option " + captured,
                    options[captured],
                    new Vector2(4f, 4f + captured * itemH),
                    new Vector2(width - 8f, itemH - 2f),
                    () => ApplyFilterChoice(captured),
                    isSelected ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f) : NexusTheme.Surface,
                    isSelected ? NexusTheme.Gold : NexusTheme.Text,
                    11f);
            }
        }

        private void GetOpenMenuSpec(out Vector2 rosterChipPos, out string[] options, out int selected)
        {
            switch (openFilterMenu)
            {
                case "faction":
                    rosterChipPos = new Vector2(150f, 72f);
                    options = new[]
                    {
                        UiText.RosterFilterAll,
                        UiText.RosterFactionLabel(1),
                        UiText.RosterFactionLabel(2)
                    };
                    selected = factionFilter;
                    return;
                case "rarity":
                    rosterChipPos = new Vector2(12f, 110f);
                    options = new[]
                    {
                        UiText.RosterFilterAll,
                        UiText.RosterRarityLabel(1),
                        UiText.RosterRarityLabel(2),
                        UiText.RosterRarityLabel(3),
                        UiText.RosterRarityLabel(4)
                    };
                    selected = rarityFilter;
                    return;
                case "sort":
                    rosterChipPos = new Vector2(150f, 110f);
                    options = new[]
                    {
                        UiText.RosterSortLabel(0),
                        UiText.RosterSortLabel(1),
                        UiText.RosterSortLabel(2),
                        UiText.RosterSortLabel(3),
                        UiText.RosterSortLabel(4)
                    };
                    selected = sortMode;
                    return;
                default:
                    rosterChipPos = new Vector2(12f, 72f);
                    options = TypeMenuOptions();
                    selected = archetypeFilter;
                    return;
            }
        }

        private static string[] TypeMenuOptions()
        {
            var options = new string[ArchetypeCycle.Length + 1];
            options[0] = UiText.RosterFilterAll;
            for (int i = 0; i < ArchetypeCycle.Length; i++)
                options[i + 1] = UiText.ArchetypeLabel(ArchetypeCycle[i].ToString());
            return options;
        }

        private void ApplyFilterChoice(int index)
        {
            switch (openFilterMenu)
            {
                case "faction":
                    factionFilter = index;
                    break;
                case "rarity":
                    rarityFilter = index;
                    break;
                case "sort":
                    sortMode = index;
                    break;
                default:
                    archetypeFilter = index;
                    break;
            }

            CloseFilterMenu();
            Rebuild();
        }

        private void DrawRosterRow(
            Transform parent,
            CardEntity entity,
            Dictionary<string, List<string>> membership,
            HashSet<string> currentMemberIds,
            float y)
        {
            bool assigned = membership.TryGetValue(entity.id, out var deckNames) && deckNames.Count > 0;
            bool inCurrent = currentMemberIds != null && currentMemberIds.Contains(entity.id);
            bool inOther = assigned && !inCurrent;
            bool selected = selectedCard != null && selectedCard.id == entity.id;
            var occ = DeckService.GetOccupation(entity.id);
            string occLabel = UiText.OccupationBadge(occ.ToString());
            string baseName = DisplayName(entity);

            string faction = CharacterFactionCatalog.LabelEn(entity.characterName);
            string factionZh = CharacterFactionCatalog.LabelZh(entity.characterName);
            string factionLabel = string.IsNullOrEmpty(faction) ? "" : UiText.T(faction, factionZh);
            string stats = $"{UiText.LevelAbbrev}{entity.Level}  {UiText.TierShort(entity.CharacterTier.ToString())}  {entity.power:N0}  {UiText.ArchetypeLabel(entity.archetype.ToString())}";
            if (!string.IsNullOrEmpty(factionLabel))
                stats += $"  {factionLabel}";

            string meta;
            if (assigned)
            {
                meta = UiText.RosterAssignedTo(JoinDeckNames(deckNames));
                if (!string.IsNullOrEmpty(occLabel))
                    meta += $" · {occLabel}";
            }
            else
            {
                meta = stats;
                if (!string.IsNullOrEmpty(occLabel))
                    meta += $" · {occLabel}";
            }

            Color fill = inOther
                ? NexusTheme.WithAlpha(NexusTheme.Surface, 0.65f)
                : inCurrent
                    ? NexusTheme.WithAlpha(NexusTheme.Cyan, 0.12f)
                    : NexusTheme.SurfaceRaised;
            Color border = selected ? NexusTheme.Gold : NexusTheme.BorderSoft;
            Color nameColor = inOther ? NexusTheme.Text : inCurrent ? NexusTheme.Cyan : NexusTheme.Text;
            Color metaColor = NexusTheme.Text;

            CardEntity captured = entity;
            GameObject row = NexusUiFactory.CreateBox(
                parent,
                $"Roster {entity.id}",
                new Vector2(4f, y),
                new Vector2(RosterW - 28f, 56f),
                fill,
                border);
            var rowImage = row.GetComponent<Image>();
            rowImage.raycastTarget = true;
            GfPortraitCrop.CreateBust(
                row.transform,
                "Portrait",
                NexusCardVisual.CharacterSprite(entity),
                new Vector2(6f, 6f),
                new Vector2(44f, 44f));
            NexusUiFactory.CreateText(
                row.transform,
                "Label",
                baseName,
                new Vector2(56f, 6f),
                new Vector2(RosterW - 86f, 22f),
                11f,
                nameColor,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            NexusUiFactory.CreateText(
                row.transform,
                "Meta",
                meta,
                new Vector2(56f, 28f),
                new Vector2(RosterW - 86f, 22f),
                10f,
                metaColor);
            var button = row.AddComponent<Button>();
            button.targetGraphic = rowImage;
            button.onClick.AddListener(() =>
            {
                if (trainingSelectionMode)
                {
                    if (selectedTrainingIds.Contains(captured.id))
                        selectedTrainingIds.Remove(captured.id);
                    else
                    {
                        var trainingDeck = DeckService.GetEditingDeck();
                        if (trainingDeck != null && selectedTrainingIds.Count < trainingDeck.TrainingCapacity)
                            selectedTrainingIds.Add(captured.id);
                    }
                    Rebuild();
                    return;
                }
                selectedCard = captured;
                var deck = DeckService.GetEditingDeck();
                if (selectedSlot >= 0 && deck != null && !IsSlotEmpty(deck, selectedSlot))
                    selectedSlot = -1;
                Rebuild();
            });
        }

        private static Dictionary<string, List<string>> BuildDeckMembership()
        {
            var map = new Dictionary<string, List<string>>();
            var decks = DeckService.GetDecks();
            if (decks == null)
                return map;

            string editingId = DeckService.EditingDeckId;
            foreach (var deck in decks)
            {
                if (deck == null || !deck.unlocked || deck.slotCardIds == null)
                    continue;
                string name = string.IsNullOrEmpty(deck.displayName) ? deck.deckId : deck.displayName;
                foreach (var id in deck.slotCardIds)
                {
                    if (string.IsNullOrEmpty(id))
                        continue;
                    if (!map.TryGetValue(id, out var names))
                    {
                        names = new List<string>();
                        map[id] = names;
                    }

                    if (names.Contains(name))
                        continue;
                    if (deck.deckId == editingId)
                        names.Insert(0, name);
                    else
                        names.Add(name);
                }
            }

            return map;
        }

        private static string JoinDeckNames(List<string> names)
        {
            if (names == null || names.Count == 0)
                return "";
            return string.Join(UiText.ListSeparator, names);
        }

        private List<CardEntity> FilterAndSort(List<CardEntity> all, HashSet<string> memberIds)
        {
            var filtered = new List<CardEntity>();
            foreach (CardEntity entity in all)
            {
                if (entity == null) continue;
                if (memberIds != null && memberIds.Contains(entity.id))
                    continue;
                if (!MatchesOccupancy(entity, memberIds))
                    continue;
                if (archetypeFilter > 0 && entity.archetype != ArchetypeCycle[archetypeFilter - 1])
                    continue;
                if (rarityFilter > 0 && entity.CharacterTier < RarityMins[rarityFilter])
                    continue;
                if (factionFilter > 0)
                {
                    string tag = CharacterFactionCatalog.GetTag(entity.characterName);
                    if (factionFilter == 1 && tag != FactionTags.FrontierGuard)
                        continue;
                    if (factionFilter == 2 && tag != FactionTags.RiftSyndicate)
                        continue;
                }

                filtered.Add(entity);
            }

            filtered.Sort((a, b) =>
            {
                int cmp = sortMode switch
                {
                    1 => b.CharacterTier.CompareTo(a.CharacterTier),
                    2 => b.Level.CompareTo(a.Level),
                    3 => string.Compare(DisplayName(a), DisplayName(b), StringComparison.OrdinalIgnoreCase),
                    4 => string.Compare(a.archetype.ToString(), b.archetype.ToString(), StringComparison.Ordinal),
                    _ => b.power.CompareTo(a.power)
                };
                if (cmp != 0)
                    return cmp;
                return string.Compare(DisplayName(a), DisplayName(b), StringComparison.OrdinalIgnoreCase);
            });
            return filtered;
        }

        private bool MatchesOccupancy(CardEntity entity, HashSet<string> memberIds)
        {
            bool inEditing = memberIds != null && memberIds.Contains(entity.id);
            var occ = DeckService.GetOccupation(entity.id);
            bool busy = occ != CardOccupationState.Idle || IsSlottedElsewhere(entity.id);

            return occupancyFilter switch
            {
                1 => !inEditing && !busy && occ == CardOccupationState.Idle && !IsSlottedAnywhere(entity.id),
                2 => busy || inEditing || IsSlottedAnywhere(entity.id),
                _ => true
            };
        }

        private static bool IsSlottedAnywhere(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return false;
            var decks = DeckService.GetDecks();
            if (decks == null) return false;
            foreach (var deck in decks)
            {
                if (deck?.slotCardIds == null || !deck.unlocked) continue;
                foreach (var id in deck.slotCardIds)
                {
                    if (id == cardId) return true;
                }
            }

            return false;
        }

        private static bool IsSlottedElsewhere(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return false;
            var decks = DeckService.GetDecks();
            if (decks == null) return false;
            string editingId = DeckService.EditingDeckId;
            foreach (var deck in decks)
            {
                if (deck?.slotCardIds == null || !deck.unlocked) continue;
                if (deck.deckId == editingId) continue;
                foreach (var id in deck.slotCardIds)
                {
                    if (id == cardId) return true;
                }
            }

            return false;
        }

        private static HashSet<string> CollectEditingMemberIds(DeckEntity editing)
        {
            var memberIds = new HashSet<string>();
            if (editing?.slotCardIds == null)
                return memberIds;
            foreach (var id in editing.slotCardIds)
            {
                if (!string.IsNullOrEmpty(id))
                    memberIds.Add(id);
            }

            return memberIds;
        }

        private static int CountAvailableForDeck(List<CardEntity> all, HashSet<string> memberIds)
        {
            int count = 0;
            if (all == null)
                return 0;
            foreach (var entity in all)
            {
                if (entity != null && (memberIds == null || !memberIds.Contains(entity.id)))
                    count++;
            }

            return count;
        }

        private static string DisplayName(CardEntity entity)
        {
            return string.IsNullOrEmpty(entity.cardName)
                ? entity.characterName.ToString()
                : entity.cardName;
        }

        private static Transform CreateRosterScroll(Transform parent)
        {
            var viewport = new GameObject("RosterScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewport.transform.SetParent(parent, false);

            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = new Vector2(0f, 0f);
            viewportRect.anchorMax = new Vector2(1f, 1f);
            viewportRect.pivot = new Vector2(0.5f, 1f);
            viewportRect.offsetMin = new Vector2(8f, 8f);
            viewportRect.offsetMax = new Vector2(-8f, -148f);

            var image = viewport.GetComponent<Image>();
            image.color = NexusTheme.WithAlpha(NexusTheme.Surface, 0.35f);
            image.raycastTarget = true;

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 80f);

            var scroll = viewport.GetComponent<ScrollRect>();
            scroll.content = contentRect;
            scroll.viewport = viewportRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;

            var track = new GameObject("RosterScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            track.transform.SetParent(parent, false);
            var trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(1f, 0f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(1f, 1f);
            trackRect.offsetMin = new Vector2(-16f, 8f);
            trackRect.offsetMax = new Vector2(-8f, -112f);
            var trackImage = track.GetComponent<Image>();
            trackImage.color = NexusTheme.WithAlpha(NexusTheme.BorderSoft, 0.45f);
            trackImage.raycastTarget = true;

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(track.transform, false);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            handle.GetComponent<Image>().color = NexusTheme.WithAlpha(NexusTheme.Gold, 0.55f);

            var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
            slidingArea.transform.SetParent(track.transform, false);
            var slidingRect = slidingArea.GetComponent<RectTransform>();
            slidingRect.anchorMin = Vector2.zero;
            slidingRect.anchorMax = Vector2.one;
            slidingRect.offsetMin = new Vector2(1f, 4f);
            slidingRect.offsetMax = new Vector2(-1f, -4f);
            handle.transform.SetParent(slidingArea.transform, false);

            var scrollbar = track.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content.transform;
        }

        private void BuildDetail(List<CardEntity> all)
        {
            if (selectedCard != null && all != null)
            {
                foreach (var entity in all)
                {
                    if (entity != null && entity.id == selectedCard.id)
                    {
                        selectedCard = entity;
                        break;
                    }
                }
            }

            if (selectedCard == null)
            {
                DrawOnboardingBanner();
                var hint = NexusUiFactory.CreateText(
                    detailRoot,
                    "Hint",
                    UiText.InspectHint,
                    new Vector2(20f, 64f),
                    new Vector2(Mathf.Max(400f, DetailSize().x - 40f), 48f),
                    14f,
                    NexusTheme.MutedText);
                hint.textWrappingMode = TextWrappingModes.Normal;
                DrawDeckActions(canJoin: false, canLeave: false);
                return;
            }

            CardEntity card = selectedCard;
            var editing = DeckService.GetEditingDeck();
            bool inCurrent = editing != null && IndexInEditingDeck(editing, card.id) >= 0;
            var membership = BuildDeckMembership();
            bool inOther = membership.TryGetValue(card.id, out var names) && names.Count > 0 && !inCurrent;
            bool canJoin = CanJoinSelected(editing, card, inCurrent, inOther, out _);
            bool canLeave = CanLeaveSelected(editing, inCurrent);

            string faction = CharacterFactionCatalog.LabelEn(card.characterName);
            string factionZh = CharacterFactionCatalog.LabelZh(card.characterName);
            string factionLabel = string.IsNullOrEmpty(faction) ? "" : UiText.T(faction, factionZh);
            Vector2 panel = DetailSize();
            DrawDetailV2(card, panel, editing, inCurrent, inOther, names, factionLabel);
            DrawDeckActions(canJoin, canLeave);
        }

        /// <summary>Equipment card: 2x2 slot tiles (weapon / armor / accessory / tool); tile click opens the picker.</summary>
        private void DrawGearGrid(CardEntity card, float x, float y, float w, float h)
        {
            var equipped = new Dictionary<EquipSlot, ItemEntity>();
            var items = ProductionService.GetLocalItems();
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item == null || item.equippedToCardId != card.id)
                        continue;
                    var def = ItemCatalog.Get(ItemFactory.ResolveDefId(item));
                    if (def == null || def.equipSlot == EquipSlot.None)
                        continue;
                    equipped[def.equipSlot] = item;
                }
            }

            var box = DetailCard(
                "GearCard", x, y, w, h, UiText.EquippedGear,
                $"{equipped.Count} / {GearSlots.Length}");
            float tileGap = NexusTheme.SpaceSm;
            float tileW = (w - NexusTheme.SpaceLg * 2f - tileGap) * 0.5f;
            float tileH = Mathf.Max(56f, (h - 44f - NexusTheme.SpaceLg - tileGap) * 0.5f);
            for (int i = 0; i < GearSlots.Length; i++)
            {
                var slot = GearSlots[i];
                equipped.TryGetValue(slot, out var item);
                float tx = NexusTheme.SpaceLg + (i % 2) * (tileW + tileGap);
                float ty = 44f + (i / 2) * (tileH + tileGap);
                EquipSlot captured = slot;
                var tile = NexusUiFactory.CreateButton(
                    box.transform,
                    "Gear " + slot,
                    "",
                    new Vector2(tx, ty),
                    new Vector2(tileW, tileH),
                    () => OpenGearPicker(captured),
                    item == null ? NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.5f) : NexusTheme.SurfaceRaised,
                    NexusTheme.Text,
                    12f);
                var outline = tile.gameObject.AddComponent<Outline>();
                outline.effectColor = item == null ? NexusTheme.Border : NexusTheme.WithAlpha(NexusTheme.Cyan, 0.35f);
                outline.effectDistance = new Vector2(1f, -1f);

                NexusUiFactory.CreateText(
                    tile.transform, "SlotName", UiText.EquipSlotLabel(slot.ToString()),
                    new Vector2(NexusTheme.SpaceSm, NexusTheme.SpaceSm), new Vector2(tileW - NexusTheme.SpaceLg, 16f),
                    11f, NexusTheme.MutedText, TextAlignmentOptions.Left, FontStyles.Bold);
                var nameText = NexusUiFactory.CreateText(
                    tile.transform, "ItemName",
                    item == null ? "+ " + UiText.NoGearInSlot : GearDisplayName(item),
                    new Vector2(NexusTheme.SpaceSm, 30f), new Vector2(tileW - NexusTheme.SpaceLg, 22f),
                    12f, item == null ? NexusTheme.DimText : NexusTheme.Text, TextAlignmentOptions.Left);
                nameText.overflowMode = TextOverflowModes.Ellipsis;
                if (item != null)
                {
                    NexusUiFactory.CreateText(
                        tile.transform, "Durability", $"{item.durability}/{item.maxDurability}",
                        new Vector2(NexusTheme.SpaceSm, tileH - 22f), new Vector2(tileW - NexusTheme.SpaceLg, 16f),
                        11f, NexusTheme.Cyan);
                }
            }
        }

        // ------------------------------------------------------------------
        // Character detail v2 (design Page a3e0a58f, Yi decision 1: large full-body portrait on the left).
        // Left 280 px portrait column + name plate; right: identity row (level / character XP / power),
        // 3x2 growth grid (combat + 5 profession skills), three cards (combat stats, skills & expertise,
        // 2x2 equipment). Spacing from NexusTheme 8 px tokens.
        // ------------------------------------------------------------------
        private void DrawDetailV2(
            CardEntity card, Vector2 panel, DeckEntity editing, bool inCurrent, bool inOther,
            List<string> names, string factionLabel)
        {
            const float pad = NexusTheme.SpaceLg;          // 16
            const float gap = NexusTheme.SpaceLg;          // 16
            const float portraitW = 280f;
            const float PlateH = 80f;
            const float actionBand = 40f + NexusTheme.SpaceLg + NexusTheme.SpaceLg; // button 40 + gaps
            bool banner = OnboardingBanner.IsVisibleFor(AppScreen.Formation);
            float top = banner ? 40f : pad;
            if (banner)
            {
                OnboardingBanner.TryDraw(
                    detailRoot, AppScreen.Formation,
                    new Vector2(pad, NexusTheme.SpaceSm),
                    new Vector2(Mathf.Max(240f, panel.x - pad * 2f), 24f));
            }

            float contentBottom = panel.y - actionBand;
            float contentH = Mathf.Max(240f, contentBottom - top);

            // ---- left portrait column ----
            var hero = NexusUiFactory.CreateBox(
                detailRoot, "PortraitColumn",
                new Vector2(pad, top), new Vector2(portraitW, contentH),
                NexusTheme.SurfaceRaised, NexusTheme.Border);
            var frame = NexusCardVisual.TierFrameSprite(card);
            if (frame != null)
            {
                var backdrop = NexusUiFactory.CreateIcon(
                    hero.transform, "TierFrame", frame,
                    new Vector2(NexusTheme.SpaceSm, NexusTheme.SpaceSm),
                    new Vector2(portraitW - NexusTheme.SpaceLg, contentH - PlateH - NexusTheme.SpaceSm),
                    NexusTheme.WithAlpha(Color.white, 0.35f));
                backdrop.preserveAspect = true;
            }
            var portraitImg = NexusUiFactory.CreateIcon(
                hero.transform, "Portrait",
                NexusCardVisual.CharacterSprite(card),
                new Vector2(NexusTheme.SpaceSm, NexusTheme.SpaceLg),
                new Vector2(portraitW - NexusTheme.SpaceLg, Mathf.Max(120f, contentH - PlateH - NexusTheme.SpaceLg)),
                Color.white);
            portraitImg.preserveAspect = true;

            Sprite tierBadge = NexusCardVisual.TierBadgeSprite(card);
            if (tierBadge != null)
            {
                NexusUiFactory.CreateIcon(
                    hero.transform, "TierBadge", tierBadge,
                    new Vector2(NexusTheme.SpaceMd, NexusTheme.SpaceMd),
                    new Vector2(36f, 36f), Color.white);
            }

            var plate = NexusUiFactory.CreateBox(
                hero.transform, "NamePlate",
                new Vector2(0f, contentH - PlateH), new Vector2(portraitW, PlateH),
                NexusTheme.WithAlpha(NexusTheme.Background, 0.82f));
            NexusUiFactory.CreateText(
                plate.transform, "Name", DisplayName(card),
                new Vector2(NexusTheme.SpaceLg, NexusTheme.SpaceSm), new Vector2(portraitW - NexusTheme.SpaceXl, 36f),
                24f, NexusTheme.Gold, TextAlignmentOptions.Left, FontStyles.Bold);
            string sub = $"{card.characterName} · {UiText.ArchetypeLabel(card.archetype.ToString())}"
                + (string.IsNullOrEmpty(factionLabel) ? "" : $" · {factionLabel}");
            if (inCurrent && editing != null)
                sub += "   ·   " + UiText.RosterAssignedTo(editing.displayName);
            else if (inOther && names != null)
                sub += "   ·   " + UiText.RosterAssignedTo(JoinDeckNames(names));
            var subText = NexusUiFactory.CreateText(
                plate.transform, "Sub", sub,
                new Vector2(NexusTheme.SpaceLg, 48f), new Vector2(portraitW - NexusTheme.SpaceXl, 22f),
                12f, NexusTheme.Cyan);
            subText.overflowMode = TextOverflowModes.Ellipsis;

            // ---- right column ----
            float rx = pad + portraitW + gap;
            float rw = Mathf.Max(360f, panel.x - rx - pad);

            // identity row: level | character XP | power
            const float idH = 56f;
            NexusUiFactory.CreateText(
                detailRoot, "LevelLabel", UiText.LevelAbbrev.TrimEnd('.'),
                new Vector2(rx, top), new Vector2(120f, 20f), 12f, NexusTheme.MutedText);
            NexusUiFactory.CreateText(
                detailRoot, "Level",
                $"{UiText.LevelAbbrev}{card.Level}   <color=#{ColorUtility.ToHtmlStringRGB(NexusTheme.DimText)}>{UiText.EnergyRankLabel(card.EnergyRank.ToString())}</color>",
                new Vector2(rx, top + 18f), new Vector2(170f, 32f), 22f, NexusTheme.Text,
                TextAlignmentOptions.Left, FontStyles.Bold).richText = true;

            const float powerW = 110f;
            float xpX = rx + 180f;
            float xpW = Mathf.Max(120f, rw - 180f - powerW - gap);
            NexusProgressUi.CombatXpRatio(card, out var cCur, out var cNeed, out var cStored);
            selectedCardXpBars.Clear();
            growthBars.Clear();
            growthValueLabels.Clear();
            characterXpBar = null;
            characterXpValue = null;
            NexusUiFactory.CreateText(
                detailRoot, "CharXpLabel", UiText.CombatLevelLabel,
                new Vector2(xpX, top), new Vector2(xpW * 0.5f, 20f), 12f, NexusTheme.MutedText);
            var xpValue = NexusUiFactory.CreateText(
                detailRoot, "CharXpValue", $"{cCur:0} / {cNeed:0}",
                new Vector2(xpX + xpW * 0.5f, top), new Vector2(xpW * 0.5f, 16f), 12f, NexusTheme.Text,
                TextAlignmentOptions.Right);
            var charXp = NexusProgressUi.DrawBar(
                detailRoot, "CharXp",
                new Vector2(xpX, top + 24f), new Vector2(xpW, 8f),
                "", NexusTheme.Gold, Mathf.Clamp01(cCur / Mathf.Max(1f, cNeed)));
            if (charXp.Label != null) charXp.Label.gameObject.SetActive(false);
            // Not in selectedCardXpBars: live refresh rewrites bar labels with the long source text.
            characterXpValue = xpValue;
            characterXpBar = charXp;

            NexusUiFactory.CreateText(
                detailRoot, "PowerLabel", UiText.StatCombatPower,
                new Vector2(rx + rw - powerW, top), new Vector2(powerW, 20f), 12f, NexusTheme.MutedText,
                TextAlignmentOptions.Right);
            NexusUiFactory.CreateText(
                detailRoot, "Power", card.power.ToString("N0"),
                new Vector2(rx + rw - powerW, top + 18f), new Vector2(powerW, 44f), 30f, NexusTheme.Gold,
                TextAlignmentOptions.Right, FontStyles.Bold);

            // growth grid (3 x 2): combat + 5 profession skills
            float gy = top + idH + NexusTheme.SpaceMd;
            const float growthH = 112f;
            var growth = NexusUiFactory.CreateBox(
                detailRoot, "GrowthCard",
                new Vector2(rx, gy), new Vector2(rw, growthH),
                NexusTheme.Surface, NexusTheme.BorderSoft);
            NexusUiFactory.CreateText(
                growth.transform, "Head", UiText.DetailGrowth,
                new Vector2(NexusTheme.SpaceLg, NexusTheme.SpaceSm), new Vector2(rw * 0.5f, 18f),
                12f, NexusTheme.DimText);
            float cellGap = NexusTheme.SpaceLg;
            float cellW = (rw - NexusTheme.SpaceLg * 2f - cellGap * 2f) / 3f;
            const float cellH = 32f;
            int gi = 0;
            DrawGrowthCell(growth.transform, gi++, cellW, cellGap, cellH, card, null);
            foreach (var skill in new[]
            {
                ProfessionSkill.Gather, ProfessionSkill.Craft, ProfessionSkill.Scan,
                ProfessionSkill.Navigate, ProfessionSkill.Logistics
            })
                DrawGrowthCell(growth.transform, gi++, cellW, cellGap, cellH, card, skill);

            // three cards
            float cy = gy + growthH + NexusTheme.SpaceMd;
            float cardH = Mathf.Max(160f, contentBottom - cy);
            float colGap = NexusTheme.SpaceMd;
            float colW = (rw - colGap * 2f) / 3f;
            DrawStatsCard(card, rx, cy, colW, cardH);
            DrawSkillsCard(card, rx + colW + colGap, cy, colW, cardH);
            DrawGearGrid(card, rx + (colW + colGap) * 2f, cy, colW, cardH);
        }

        private void DrawGrowthCell(
            Transform parent, int index, float cellW, float cellGap, float cellH,
            CardEntity card, ProfessionSkill? skill)
        {
            int col = index % 3;
            int row = index / 3;
            float x = NexusTheme.SpaceLg + col * (cellW + cellGap);
            float y = 32f + row * (cellH + NexusTheme.SpaceSm);

            string title;
            float cur, need, stored;
            int level;
            if (skill == null)
            {
                NexusProgressUi.CombatXpRatio(card, out cur, out need, out stored);
                title = UiText.CombatLevelLabel;
                level = card.Level;
            }
            else
            {
                NexusProgressUi.ProfessionXpRatio(card, skill.Value, out cur, out need, out stored);
                title = UiText.ProfessionSkillFull(skill.Value.ToString());
                level = card.GetProfessionLevel(skill.Value);
            }

            var icon = NexusUiFactory.CreateBox(
                parent, "Icon" + index,
                new Vector2(x, y + 5f), new Vector2(22f, 22f),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.12f), NexusTheme.WithAlpha(NexusTheme.Cyan, 0.35f));
            NexusUiFactory.CreateText(
                icon.transform, "Lv", level.ToString(),
                Vector2.zero, new Vector2(22f, 22f), 10f, NexusTheme.Cyan,
                TextAlignmentOptions.Center, FontStyles.Bold);

            float tx = x + 22f + NexusTheme.SpaceSm;
            float tw = cellW - 22f - NexusTheme.SpaceSm;
            var name = NexusUiFactory.CreateText(
                parent, "Name" + index, title,
                new Vector2(tx, y), new Vector2(tw * 0.6f, 18f), 12f, NexusTheme.DimText);
            name.overflowMode = TextOverflowModes.Ellipsis;
            string value = stored > 0f ? $"{cur:0}/{need:0} +{stored:0}" : $"{cur:0}/{need:0}";
            var valueText = NexusUiFactory.CreateText(
                parent, "Value" + index, value,
                new Vector2(tx + tw * 0.6f, y), new Vector2(tw * 0.4f, 18f), 12f, NexusTheme.Text,
                TextAlignmentOptions.Right);
            var bar = NexusProgressUi.DrawBar(
                parent, "Bar" + index,
                new Vector2(tx, y + 22f), new Vector2(tw, 4f),
                "", NexusTheme.Cyan, Mathf.Clamp01(cur / Mathf.Max(1f, need)));
            if (bar.Label != null) bar.Label.gameObject.SetActive(false);
            growthValueLabels.Add(valueText);
            growthBars.Add(bar);
        }

        private GameObject DetailCard(string name, float x, float y, float w, float h, string title, string right = null)
        {
            var box = NexusUiFactory.CreateBox(
                detailRoot, name, new Vector2(x, y), new Vector2(w, h),
                NexusTheme.Surface, NexusTheme.BorderSoft);
            NexusUiFactory.CreateText(
                box.transform, "Head", title,
                new Vector2(NexusTheme.SpaceLg, NexusTheme.SpaceMd), new Vector2(w - NexusTheme.SpaceXl, 20f),
                13f, NexusTheme.DimText);
            if (!string.IsNullOrEmpty(right))
            {
                NexusUiFactory.CreateText(
                    box.transform, "HeadRight", right,
                    new Vector2(NexusTheme.SpaceLg, NexusTheme.SpaceMd), new Vector2(w - NexusTheme.SpaceXl, 20f),
                    12f, NexusTheme.MutedText, TextAlignmentOptions.Right);
            }
            return box;
        }

        private void DrawStatsCard(CardEntity card, float x, float y, float w, float h)
        {
            var box = DetailCard("StatsCard", x, y, w, h, UiText.DetailStats);
            var stats = new (string label, float value)[]
            {
                (UiText.StatHp, card.GetPanelHealth()), (UiText.StatCrit, card.GetPanelCritical()),
                (UiText.StatAtk, card.GetPanelAttack()), (UiText.StatCritDmg, card.GetPanelCritialDamage()),
                (UiText.StatDef, card.GetPanelDefense()), (UiText.StatDr, card.GetPanelDMGReduction()),
                (UiText.StatAcc, card.GetPanelAccuracy()), (UiText.StatEnergy, card.GetPanelEnergyRate()),
                (UiText.StatDodge, card.GetPanelDodge()), (UiText.StatSpeed, card.GetPanelSpeed())
            };
            float inner = w - NexusTheme.SpaceLg * 2f;
            float half = (inner - NexusTheme.SpaceLg) * 0.5f;
            const float rowH = 30f;
            for (int i = 0; i < stats.Length; i++)
            {
                float sx = NexusTheme.SpaceLg + (i % 2) * (half + NexusTheme.SpaceLg);
                float sy = 44f + (i / 2) * rowH;
                NexusUiFactory.CreateText(
                    box.transform, "StatL" + i, stats[i].label,
                    new Vector2(sx, sy), new Vector2(half * 0.55f, 24f), 13f, NexusTheme.DimText);
                NexusUiFactory.CreateText(
                    box.transform, "StatV" + i, stats[i].value.ToString("N0"),
                    new Vector2(sx + half * 0.5f, sy), new Vector2(half * 0.5f, 24f), 14f, NexusTheme.Text,
                    TextAlignmentOptions.Right, FontStyles.Bold);
                NexusUiFactory.CreateBox(
                    box.transform, "StatRule" + i,
                    new Vector2(sx, sy + 26f), new Vector2(half, 1f),
                    NexusTheme.BorderSoft);
            }
        }

        private void DrawSkillsCard(CardEntity card, float x, float y, float w, float h)
        {
            var box = DetailCard("SkillsCard", x, y, w, h, UiText.DetailSkills + " · " + UiText.DetailExpertise);
            float inner = w - NexusTheme.SpaceLg * 2f;
            float sy = 44f;
            const float slotH = 44f;
            int shown = 0;
            if (card.skills != null)
            {
                foreach (var skill in card.skills)
                {
                    if (skill == null || shown >= 2) continue;
                    DrawSlotLine(box.transform, sy, inner,
                        $"{skill.GetSkillName()}  {UiText.TierShort(skill.skillTier.ToString())}", UiText.DetailSkills, false);
                    sy += slotH + NexusTheme.SpaceSm;
                    shown++;
                }
            }
            if (shown == 0)
            {
                DrawSlotLine(box.transform, sy, inner, UiText.DetailSkills + " · " + UiText.None, UiText.DetailSkillSlotHint, true);
                sy += slotH + NexusTheme.SpaceSm;
            }

            int expShown = 0;
            if (card.expertises != null)
            {
                foreach (var exp in card.expertises)
                {
                    if (exp == null || expShown >= 2) continue;
                    DrawSlotLine(box.transform, sy, inner,
                        $"{exp.attributeType}  {UiText.TierShort(exp.expertiseTier.ToString())}  +{exp.value:0.##}",
                        UiText.DetailExpertise, false);
                    sy += slotH + NexusTheme.SpaceSm;
                    expShown++;
                }
            }
            if (expShown == 0)
                DrawSlotLine(box.transform, sy, inner, UiText.DetailExpertise + " · " + UiText.None, UiText.DetailExpertiseSlotHint, true);
        }

        private static void DrawSlotLine(Transform parent, float y, float w, string title, string sub, bool dashed)
        {
            var line = NexusUiFactory.CreateBox(
                parent, "SlotLine",
                new Vector2(NexusTheme.SpaceLg, y), new Vector2(w, 44f),
                dashed ? NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.4f) : NexusTheme.SurfaceRaised,
                dashed ? NexusTheme.Border : NexusTheme.BorderSoft);
            var icon = NexusUiFactory.CreateBox(
                line.transform, "Icon",
                new Vector2(NexusTheme.SpaceSm, NexusTheme.SpaceSm), new Vector2(28f, 28f),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.10f), NexusTheme.WithAlpha(NexusTheme.Cyan, 0.45f));
            NexusUiFactory.CreateBox(
                icon.transform, "Glyph",
                new Vector2(10f, 10f), new Vector2(8f, 8f),
                dashed ? NexusTheme.WithAlpha(NexusTheme.Cyan, 0.3f) : NexusTheme.Cyan);
            float tx = NexusTheme.SpaceSm + 28f + NexusTheme.SpaceSm;
            var t = NexusUiFactory.CreateText(
                line.transform, "Title", title,
                new Vector2(tx, 4f), new Vector2(w - tx - NexusTheme.SpaceSm, 20f), 12f,
                dashed ? NexusTheme.MutedText : NexusTheme.Text);
            t.overflowMode = TextOverflowModes.Ellipsis;
            var s = NexusUiFactory.CreateText(
                line.transform, "Sub", sub,
                new Vector2(tx, 24f), new Vector2(w - tx - NexusTheme.SpaceSm, 16f), 11f, NexusTheme.MutedText);
            s.overflowMode = TextOverflowModes.Ellipsis;
        }


        private static string GearDisplayName(ItemEntity item)
        {
            if (item == null) return "";
            var def = ItemCatalog.Get(ItemFactory.ResolveDefId(item));
            return def != null ? UiText.T(def.displayNameEn, def.displayNameZh) : item.itemName;
        }

        private void CloseGearPicker()
        {
            Transform overlay = root.Find("GearOverlay");
            if (overlay != null)
                UnityEngine.Object.DestroyImmediate(overlay.gameObject);
        }

        /// <summary>
        /// Modal for one equip slot: what the card wears now, plus every warehouse alternative laid
        /// out in a scrollable grid. Picking a tile swaps the gear and reopens on the same slot.
        /// </summary>
        private void OpenGearPicker(EquipSlot slot)
        {
            if (selectedCard == null)
            {
                statusText.text = UiText.SelectRosterFirst;
                return;
            }

            CloseGearPicker();
            CardEntity card = selectedCard;

            GameObject overlay = NexusUiFactory.CreatePanel(
                root,
                "GearOverlay",
                NexusTheme.WithAlpha(Color.black, 0.55f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                true);
            overlay.transform.SetAsLastSibling();
            var dismiss = overlay.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(CloseGearPicker);

            const float dialogW = 760f;
            const float dialogH = 540f;
            GameObject dialog = NexusUiFactory.CreateBox(
                overlay.transform,
                "GearDialog",
                Vector2.zero,
                new Vector2(dialogW, dialogH),
                NexusTheme.Surface,
                NexusTheme.Gold);
            var dialogRect = dialog.GetComponent<RectTransform>();
            dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
            dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
            dialogRect.pivot = new Vector2(0.5f, 0.5f);
            dialogRect.anchoredPosition = Vector2.zero;
            dialogRect.sizeDelta = new Vector2(dialogW, dialogH);
            dialog.GetComponent<Image>().raycastTarget = true;

            NexusUiFactory.CreateText(
                dialog.transform,
                "Title",
                $"{UiText.GearDetail}  ·  {UiText.EquipSlotLabel(slot.ToString())}  ·  {DisplayName(card)}",
                new Vector2(20f, 14f),
                new Vector2(dialogW - 140f, 26f),
                16f,
                NexusTheme.Gold,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            NexusUiFactory.CreateButton(
                dialog.transform,
                "Close",
                UiText.Close,
                new Vector2(dialogW - 100f, 12f),
                new Vector2(80f, 28f),
                CloseGearPicker,
                NexusTheme.SurfaceRaised,
                NexusTheme.Text,
                12f);

            DrawGearPickerCurrent(dialog.transform, card, slot, dialogW);
            DrawGearPickerGrid(dialog.transform, card, slot, dialogW, dialogH);
        }

        private void DrawGearPickerCurrent(Transform dialog, CardEntity card, EquipSlot slot, float dialogW)
        {
            ItemEntity current = FindEquippedInSlot(card.id, slot);
            NexusUiFactory.CreateBox(
                dialog,
                "Current",
                new Vector2(20f, 50f),
                new Vector2(dialogW - 40f, 104f),
                NexusTheme.SurfaceRaised,
                NexusTheme.BorderSoft);

            if (current == null)
            {
                NexusUiFactory.CreateText(
                    dialog,
                    "CurrentEmpty",
                    UiText.NoGearInSlot,
                    new Vector2(36f, 88f),
                    new Vector2(dialogW - 72f, 24f),
                    13f,
                    NexusTheme.DimText);
                return;
            }

            NexusUiFactory.CreateText(
                dialog,
                "CurrentName",
                GearDisplayName(current),
                new Vector2(36f, 64f),
                new Vector2(dialogW - 220f, 26f),
                15f,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            NexusUiFactory.CreateText(
                dialog,
                "CurrentStats",
                $"{UiText.GearQuality(current.quality)}   ·   " +
                $"{UiText.GearDurability(current.durability, current.maxDurability)}   ·   " +
                UiText.GearScore(GearScore(current)),
                new Vector2(36f, 94f),
                new Vector2(dialogW - 220f, 24f),
                12f,
                NexusTheme.MutedText);

            var gearDef = ItemCatalog.Get(ItemFactory.ResolveDefId(current));
            var gearDesc = gearDef != null ? UiText.ItemDescription(gearDef) : "";
            if (!string.IsNullOrEmpty(gearDesc))
            {
                NexusUiFactory.CreateText(
                    dialog,
                    "CurrentDesc",
                    gearDesc,
                    new Vector2(36f, 118f),
                    new Vector2(dialogW - 72f, 36f),
                    11f,
                    NexusTheme.DimText);
            }

            string instanceId = current.itemInstanceId;
            string itemName = GearDisplayName(current);
            NexusUiFactory.CreateButton(
                dialog,
                "Unequip",
                UiText.UnequipGear,
                new Vector2(dialogW - 160f, 70f),
                new Vector2(124f, 34f),
                () =>
                {
                    statusText.text = DurabilityService.TryUnequip(instanceId)
                        ? UiText.UnequippedItem(itemName)
                        : UiText.EquipFailed;
                    Rebuild();
                    OpenGearPicker(slot);
                },
                NexusTheme.WithAlpha(NexusTheme.Red, 0.16f),
                NexusTheme.Red,
                12f);
        }

        private void DrawGearPickerGrid(
            Transform dialog, CardEntity card, EquipSlot slot, float dialogW, float dialogH)
        {
            NexusUiFactory.CreateText(
                dialog,
                "GridHeader",
                UiText.GearReplacements,
                new Vector2(20f, 166f),
                new Vector2(dialogW - 40f, 22f),
                13f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            var candidates = CollectSlotCandidates(slot);
            candidates.RemoveAll(item => item.equippedToCardId == card.id);
            if (candidates.Count == 0)
            {
                NexusUiFactory.CreateText(
                    dialog,
                    "GridEmpty",
                    UiText.GearNoneAvailable,
                    new Vector2(24f, 200f),
                    new Vector2(dialogW - 48f, 24f),
                    12f,
                    NexusTheme.DimText);
                return;
            }

            float gridW = dialogW - 40f;
            float gridH = dialogH - 194f - 20f;
            GameObject scrollHost = NexusUiFactory.CreateBox(
                dialog,
                "GearGrid",
                new Vector2(20f, 194f),
                new Vector2(gridW, gridH),
                NexusTheme.WithAlpha(NexusTheme.Background, 0.55f),
                NexusTheme.BorderSoft);
            scrollHost.AddComponent<RectMask2D>();
            var scroll = scrollHost.AddComponent<ScrollRect>();

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(scrollHost.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            const int columns = 4;
            var grid = content.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(10, 10, 10, 10);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.cellSize = new Vector2((gridW - 20f - (columns - 1) * 10f) / columns, 92f);

            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = contentRect;
            scroll.viewport = scrollHost.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;

            string muted = ColorUtility.ToHtmlStringRGB(NexusTheme.MutedText);
            for (int i = 0; i < candidates.Count; i++)
            {
                ItemEntity item = candidates[i];
                string holder = DescribeGearHolder(item);
                string label =
                    $"<b>{Truncate(GearDisplayName(item), 16)}</b>\n" +
                    $"<color=#{muted}>{UiText.GearQuality(item.quality)} · " +
                    $"{UiText.GearDurability(item.durability, item.maxDurability)}</color>\n" +
                    $"{UiText.GearScore(GearScore(item))}" +
                    (string.IsNullOrEmpty(holder) ? "" : $"\n<color=#{muted}>{holder}</color>");

                string instanceId = item.itemInstanceId;
                string itemName = GearDisplayName(item);
                var cell = NexusUiFactory.CreateButton(
                    content.transform,
                    "Gear " + i,
                    label,
                    Vector2.zero,
                    grid.cellSize,
                    () =>
                    {
                        statusText.text = DurabilityService.TryEquip(instanceId, card.id)
                            ? UiText.EquippedItem(itemName)
                            : UiText.EquipFailed;
                        Rebuild();
                        OpenGearPicker(slot);
                    },
                    NexusTheme.SurfaceRaised,
                    NexusTheme.Text,
                    10f);
                var cellLabel = cell.GetComponentInChildren<TextMeshProUGUI>();
                if (cellLabel != null)
                {
                    cellLabel.alignment = TextAlignmentOptions.TopLeft;
                    cellLabel.fontStyle = FontStyles.Normal;
                    cellLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    cellLabel.margin = new Vector4(8f, 6f, 6f, 4f);
                }
            }
        }

        /// <summary>Name of the character already wearing an item, or empty when it sits in the bag.</summary>
        private static string DescribeGearHolder(ItemEntity item)
        {
            if (item == null || string.IsNullOrEmpty(item.equippedToCardId))
                return "";
            var all = CardListManager.Instance?.GetCardEntities();
            if (all != null)
            {
                foreach (var entity in all)
                {
                    if (entity != null && entity.id == item.equippedToCardId)
                        return $"{UiText.GearEquippedBadge}: {Truncate(DisplayName(entity), 12)}";
                }
            }

            return UiText.GearEquippedBadge;
        }

        private void DrawDeckActions(bool canJoin, bool canLeave)
        {
            Vector2 panel = DetailSize();
            float pad = NexusTheme.SpaceLg;
            float gap = NexusTheme.SpaceMd;
            float btnW = 190f;
            float btnH = 40f;
            float bottom = NexusTheme.SpaceLg;
            const float iconX = 16f;
            const float icon = 18f;
            float x = pad;

            var editing = DeckService.GetEditingDeck();
            bool busy = editing != null && editing.IsActionBusy;
            bool inCurrent = editing != null && selectedCard != null
                && IndexInEditingDeck(editing, selectedCard.id) >= 0;

            if (canLeave)
            {
                var leave = NexusUiFactory.CreateButton(
                    detailRoot,
                    "LeaveDeck",
                    UiText.LeaveDeckPrimary,
                    new Vector2(pad, 500f),
                    new Vector2(btnW, btnH),
                    () => TryLeaveSelected(),
                    NexusTheme.Gold,
                    NexusTheme.Background,
                    14f);
                PinBottomLeft(leave, x, bottom, new Vector2(btnW, btnH));
                AddButtonIcon(leave, "Left Arrow", iconX, icon, NexusTheme.Background);
                x += btnW + gap;
            }
            else if (busy && inCurrent)
            {
                var wait = NexusUiFactory.CreateButton(
                    detailRoot,
                    "ReplaceAfter",
                    UiText.ReplaceAfterRound,
                    new Vector2(pad, 500f),
                    new Vector2(btnW, btnH),
                    () => NexusSnackbar.Show(UiText.ReplaceAfterRoundHint),
                    NexusTheme.SurfaceRaised,
                    NexusTheme.Text,
                    12f);
                PinBottomLeft(wait, x, bottom, new Vector2(btnW, btnH));
                x += btnW + gap;
            }
            else if (selectedCard != null && !inCurrent)
            {
                var join = NexusUiFactory.CreateButton(
                    detailRoot,
                    "JoinDeck",
                    UiText.JoinDeckPrimary,
                    new Vector2(pad, 500f),
                    new Vector2(btnW, btnH),
                    () => TryJoinSelected(),
                    NexusTheme.Gold,
                    NexusTheme.Background,
                    14f);
                join.interactable = canJoin;
                PinBottomLeft(join, x, bottom, new Vector2(btnW, btnH));
                TutorialGuideService.RegisterAnchor(
                    "formation_join",
                    join.GetComponent<RectTransform>(),
                    join);
                x += btnW + gap;
            }

            var equip = NexusUiFactory.CreateButton(
                detailRoot,
                "Equip",
                UiText.AutoEquip,
                new Vector2(pad, 500f),
                new Vector2(btnW, btnH),
                () => AutoEquipSelected(),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.10f),
                NexusTheme.Cyan,
                13f);
            AddButtonIcon(equip, "sword", iconX, icon, NexusTheme.Cyan);
            equip.interactable = selectedCard != null;
            PinBottomLeft(equip, x, bottom, new Vector2(btnW, btnH));
            x += btnW + gap;

            if (selectedCard != null && selectedCard.EnergyRank < EnergyRank.S)
            {
                var ascend = NexusUiFactory.CreateButton(
                    detailRoot,
                    "Ascend",
                    UiText.EnergyAscend,
                    new Vector2(pad, 500f),
                    new Vector2(btnW, btnH),
                    () =>
                    {
                        if (selectedCard == null) return;
                        var result = ProgressionService.TryAscendEnergyRank(selectedCard);
                        if (!result.Success)
                        {
                            NexusSnackbar.Show(result.Message);
                        }
                        else
                        {
                            GfUiFeedback.PulseScale(detailRoot, Economy.Domain.UiFeedbackRules.Kind.CardUpgrade, Vector3.one);
                            GfUiVfx.PlayFeedbackBurst(detailRoot, Vector3.zero, Economy.Domain.UiFeedbackRules.Kind.CardUpgrade);
                            NexusSnackbar.Show(result.Message);
                        }
                        Rebuild();
                    },
                    NexusTheme.WithAlpha(NexusTheme.Gold, 0.10f),
                    NexusTheme.Gold,
                    12f);
                PinBottomLeft(ascend, x, bottom, new Vector2(btnW, btnH));
                AddButtonIcon(ascend, "Up Arrow", iconX, icon, NexusTheme.Gold);
            }
        }

        /// <summary>Small lucide icon on the left of an action-band button (design Page item 2).</summary>
        private static void AddButtonIcon(Button button, string iconName, float x, float size, Color tint)
        {
            if (button == null) return;
            var sprite = NexusCardVisual.UiIcon(iconName);
            if (sprite == null) return;
            var img = NexusUiFactory.CreateIcon(
                button.transform, "Icon", sprite,
                Vector2.zero, new Vector2(size, size), tint);
            var rect = img.rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            img.preserveAspect = true;
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
                label.margin = new Vector4(x + size, 0f, NexusTheme.SpaceSm, 0f);
        }



        private bool CanJoinSelected(
            DeckEntity editing, CardEntity card, bool inCurrent, bool inOther, out string reason)
        {
            reason = "";
            if (card == null)
            {
                reason = UiText.SelectRosterFirst;
                return false;
            }

            if (editing == null || !editing.unlocked)
            {
                reason = UiText.DeckLocked;
                return false;
            }

            if (editing.IsActionBusy)
            {
                reason = UiText.DeckBusyHint;
                return false;
            }

            if (inCurrent || inOther)
            {
                reason = UiText.RosterAlreadyAssignedHint(editing.displayName);
                return false;
            }

            if (!IsSelectedSlotEmpty(editing))
            {
                reason = UiText.JoinNeedsEmptySlot;
                return false;
            }

            return true;
        }

        private bool IsSelectedSlotEmpty(DeckEntity editing) => IsSlotEmpty(editing, selectedSlot);

        private static bool IsSlotEmpty(DeckEntity editing, int slot)
        {
            if (editing?.slotCardIds == null)
                return false;
            if (slot < 0 || slot >= editing.slotCardIds.Length)
                return false;
            return string.IsNullOrEmpty(editing.slotCardIds[slot]);
        }

        private static bool CanLeaveSelected(DeckEntity editing, bool inCurrent)
        {
            return editing != null && editing.unlocked && !editing.IsActionBusy && inCurrent;
        }

        private static int IndexInEditingDeck(DeckEntity deck, string cardId)
        {
            if (deck?.slotCardIds == null || string.IsNullOrEmpty(cardId))
                return -1;
            for (int i = 0; i < deck.slotCardIds.Length; i++)
            {
                if (deck.slotCardIds[i] == cardId)
                    return i;
            }

            return -1;
        }

        private void BuildSlots(List<CardEntity> all)
        {
            var editing = DeckService.GetEditingDeck();
            var barHeader = slotsRoot.parent != null
                ? slotsRoot.parent.Find("Header")?.GetComponent<TextMeshProUGUI>()
                : null;
            if (barHeader != null)
            {
                barHeader.text = editing == null
                    ? UiText.DeckLineup
                    : $"{editing.displayName}  ·  {MemberCountLabel(editing)}  ·  {UiText.FormationFrontRow}/{UiText.FormationBackRow}";
            }

            Canvas.ForceUpdateCanvases();
            var slotsHostRect = slotsRoot as RectTransform;
            float innerW = slotsHostRect != null && slotsHostRect.rect.width > 100f ? slotsHostRect.rect.width : 820f;

            NexusUiFactory.CreateText(
                slotsRoot,
                "EnemyFacing",
                UiText.FormationEnemyFacing,
                new Vector2(0f, 0f),
                new Vector2(innerW, 18f),
                11f,
                NexusTheme.Text,
                TextAlignmentOptions.Center);

            NexusUiFactory.CreateText(
                slotsRoot,
                "FrontLabel",
                UiText.FormationFrontRow,
                new Vector2(DeckSlotLayoutRules.SlotX(innerW, 0), 22f),
                new Vector2(200f, 16f),
                11f,
                NexusTheme.Cyan);

            NexusUiFactory.CreateText(
                slotsRoot,
                "BackLabel",
                UiText.FormationBackRow,
                new Vector2(DeckSlotLayoutRules.SlotX(innerW, 2), 22f),
                new Vector2(200f, 16f),
                11f,
                NexusTheme.Cyan);

            string[] labels = UiText.FormationSlotLabels;
            const float frontY = 40f;
            float slotW = DeckSlotLayoutRules.SlotWidth(innerW);
            float slotH = DeckSlotLayoutRules.SlotHeight;
            float dividerX = DeckSlotLayoutRules.DividerX(innerW);
            NexusUiFactory.CreateBox(slotsRoot, "RowDivider", new Vector2(dividerX, frontY - 2f), new Vector2(1f, slotH + 4f), NexusTheme.BorderSoft, NexusTheme.BorderSoft);
            bool registeredEmptySlot = false;

            for (int i = 0; i < DeckConstants.SlotsPerDeck; i++)
            {
                float sx = DeckSlotLayoutRules.SlotX(innerW, i);
                float sy = frontY;

                CardEntity occupant = editing != null
                    ? DeckService.FindMemberInSlot(editing.deckId, i, all)
                    : null;
                int slotIndex = i;
                bool selected = selectedSlot == i
                    || (occupant != null && selectedCard != null && selectedCard.id == occupant.id);

                GameObject slot = GfDeckSlotView.Create(
                    slotsRoot,
                    $"Slot {i}",
                    new Vector2(sx, sy),
                    slotW,
                    occupant,
                    labels[Mathf.Min(i, labels.Length - 1)],
                    selected,
                    UiText.AddUnit);

                var image = slot.GetComponent<Image>();
                image.raycastTarget = true;
                var slotButton = slot.AddComponent<Button>();
                slotButton.targetGraphic = image;
                slotButton.onClick.AddListener(() =>
                {
                    selectedSlot = slotIndex;
                    if (occupant != null)
                        selectedCard = occupant;
                    Rebuild();
                });

                var drag = slot.AddComponent<DeckSlotDragDrop>();
                drag.SlotIndex = slotIndex;
                drag.CanEdit = () =>
                {
                    var deck = DeckService.GetEditingDeck();
                    return deck != null && deck.unlocked && !deck.IsActionBusy;
                };
                drag.OnBusy = () =>
                {
                    statusText.text = UiText.DeckBusyHint;
                    NexusSnackbar.Show(UiText.DeckBusyHint);
                };
                drag.OnSwapRequested = (a, b) =>
                {
                    List<CardEntity> cards = CardListManager.Instance?.GetCardEntities();
                    if (cards == null) return false;
                    var result = DeckService.TrySwapEditing(a, b, cards);
                    if (!result.Success)
                    {
                        statusText.text = UiText.DeckCommandMessage(result);
                        NexusSnackbar.Show(result);
                        return false;
                    }
                    selectedSlot = b;
                    Persist();
                    return true;
                };
                drag.OnChanged = () => Rebuild();

                if (i == 0)
                {
                    TutorialGuideService.RegisterAnchor(
                        "formation_front_slot",
                        slot.GetComponent<RectTransform>(),
                        slotButton);
                }

                if (!registeredEmptySlot && occupant == null)
                {
                    TutorialGuideService.RegisterAnchor(
                        "formation_empty_slot",
                        slot.GetComponent<RectTransform>(),
                        slotButton);
                    registeredEmptySlot = true;
                }
            }
        }

        private void TryJoinSelected()
        {
            var editing = DeckService.GetEditingDeck();
            var membership = BuildDeckMembership();
            bool inCurrent = editing != null && IndexInEditingDeck(editing, selectedCard?.id) >= 0;
            bool inOther = selectedCard != null
                && membership.TryGetValue(selectedCard.id, out var names)
                && names.Count > 0
                && !inCurrent;
            if (!CanJoinSelected(editing, selectedCard, inCurrent, inOther, out string reason))
            {
                statusText.text = reason;
                NexusSnackbar.Show(reason);
                return;
            }

            int target = selectedSlot;
            List<CardEntity> all = CardListManager.Instance?.GetCardEntities();
            if (all == null) return;
            var assign = DeckService.TryAssignToEditing(target, selectedCard.id, all);
            if (!assign.Success)
            {
                statusText.text = UiText.DeckCommandMessage(assign);
                NexusSnackbar.Show(assign);
            }
            else
            {
                statusText.text = string.Empty;
                selectedSlot = target;
                Persist();
            }
            Rebuild();
        }

        private void TryLeaveSelected()
        {
            var editing = DeckService.GetEditingDeck();
            bool inCurrent = editing != null && IndexInEditingDeck(editing, selectedCard?.id) >= 0;
            if (!CanLeaveSelected(editing, inCurrent))
            {
                statusText.text = editing != null && editing.IsActionBusy
                    ? UiText.DeckBusyHint
                    : UiText.InspectHint;
                return;
            }

            int index = IndexInEditingDeck(editing, selectedCard.id);
            ClearSlot(index);
        }

        private void ClearSlot(int index)
        {
            List<CardEntity> all = CardListManager.Instance?.GetCardEntities();
            var editing = DeckService.GetEditingDeck();
            if (editing == null || all == null) return;
            if (editing.IsActionBusy)
            {
                statusText.text = UiText.DeckBusyHint;
                return;
            }

            var result = DeckService.TryAssignToEditing(index, "", all);
            if (!result.Success)
                statusText.text = result.Message;
            else
                selectedSlot = index;
            Persist();
            Rebuild();
        }

        private void SetAsCombatDeck()
        {
            var editing = DeckService.GetEditingDeck();
            if (editing == null) return;
            List<CardEntity> all = CardListManager.Instance?.GetCardEntities();
            bool swapped = editing.deckId != FirstUnlockedDeckId();
            var result = DeckService.TryPromoteToCombatSlot(editing.deckId, all);
            if (result.Success)
                statusText.text = swapped ? UiText.DeckPromotedToCombat : UiText.ActiveCombatBadge;
            else
                statusText.text = result.Error == DeckCommandError.DeckBusy ? UiText.DeckSwapBusy : result.Message;
            Persist();
            Rebuild();
        }

        private static string FirstUnlockedDeckId()
        {
            foreach (var deck in DeckService.GetDecks())
            {
                if (deck != null && deck.unlocked)
                    return deck.deckId;
            }

            return "";
        }

        private void CycleStrategy()
        {
            var editing = DeckService.GetEditingDeck();
            if (editing == null) return;
            var current = CombatStrategyRules.Parse(editing.combatStrategyId);
            var next = (CombatStrategyId)(((int)current + 1) % 4);
            DeckService.TrySetCombatStrategy(editing.deckId, next.ToString());
            statusText.text = $"{UiText.CombatStrategyLabel}: {UiText.CombatStrategyName(next.ToString())}";
            Rebuild();
        }

        private void TryStartOrSelectTraining()
        {
            var editing = DeckService.GetEditingDeck();
            if (editing == null) return;
            if (trainingSelectionMode)
            {
                if (selectedTrainingIds.Count == 0)
                {
                    statusText.text = UiText.TrainingHint;
                    return;
                }

                var set = DeckService.TrySetTrainingCards(editing.deckId, selectedTrainingIds);
                if (!set.Success)
                {
                    statusText.text = UiText.DeckCommandMessage(set);
                    return;
                }

                var started = DeckService.TryStart(
                    editing.deckId,
                    DeckActionType.Train,
                    WorldConstants.OuterBeltId,
                    CardListManager.Instance?.GetCardEntities());
                statusText.text = started.Success ? UiText.DeckActionLabel("Running", "Train") : UiText.DeckCommandMessage(started);
                trainingSelectionMode = false;
                Rebuild();
                return;
            }

            trainingSelectionMode = true;
            statusText.text = UiText.TrainingHint;
            Rebuild();
        }

        /// <summary>
        /// Fills every equip slot on the selected card with the highest-scoring free item in the
        /// warehouse, leaving a slot untouched when nothing beats what is already worn.
        /// </summary>
        private void AutoEquipSelected()
        {
            if (selectedCard == null)
            {
                statusText.text = UiText.SelectRosterFirst;
                return;
            }

            int equipped = 0;
            foreach (var slot in GearSlots)
            {
                ItemEntity current = FindEquippedInSlot(selectedCard.id, slot);
                int bestScore = current != null ? GearScore(current) : int.MinValue;
                ItemEntity best = null;

                foreach (var candidate in CollectSlotCandidates(slot))
                {
                    if (!string.IsNullOrEmpty(candidate.equippedToCardId)) continue;
                    int score = GearScore(candidate);
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = candidate;
                }

                if (best != null && DurabilityService.TryEquip(best.itemInstanceId, selectedCard.id))
                    equipped++;
            }

            statusText.text = equipped > 0 ? UiText.AutoEquipDone(equipped) : UiText.AutoEquipNone;
            Rebuild();
        }

        /// <summary>Ranks gear by quality first, then base value, then remaining durability.</summary>
        private static int GearScore(ItemEntity item)
        {
            if (item == null) return 0;
            var def = ItemCatalog.Get(ItemFactory.ResolveDefId(item));
            int baseCost = def?.baseCost ?? item.itemCost;
            return Mathf.Max(1, item.quality) * 1000 + baseCost * 2 + item.durability;
        }

        private static ItemEntity FindEquippedInSlot(string cardId, EquipSlot slot)
        {
            var items = ProductionService.GetLocalItems();
            if (items == null || string.IsNullOrEmpty(cardId)) return null;
            foreach (var item in items)
            {
                if (item == null || item.equippedToCardId != cardId) continue;
                var def = ItemCatalog.Get(ItemFactory.ResolveDefId(item));
                if (def != null && def.equipSlot == slot)
                    return item;
            }

            return null;
        }

        /// <summary>Warehouse equipment for a slot, excluding broken pieces, best score first.</summary>
        private static List<ItemEntity> CollectSlotCandidates(EquipSlot slot)
        {
            var result = new List<ItemEntity>();
            var items = ProductionService.GetLocalItems();
            if (items == null) return result;

            foreach (var item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.itemInstanceId)) continue;
                var def = ItemCatalog.Get(ItemFactory.ResolveDefId(item));
                if (def == null || def.category != ItemCategory.Equipment || def.equipSlot != slot) continue;
                if (DurabilityRules.IsBroken(item.durability)) continue;
                result.Add(item);
            }

            result.Sort((a, b) => GearScore(b).CompareTo(GearScore(a)));
            return result;
        }

        private void TryEnterLiveBattle()
        {
            if (LiveBattleSession.CanResume)
            {
                BattleController.PendingResumeLiveSession = true;
                BattleController.PendingReturnScreen = AppScreen.Formation;
                LoadingOverlay.LoadScene(nameof(SceneLoader.SceneName.BattleScene));
                return;
            }

            var editing = DeckService.GetEditingDeck();
            var combat = DeckService.GetActiveCombatDeck();
            if (editing == null
                || combat == null
                || editing.deckId != combat.deckId
                || !editing.IsActionBusy
                || editing.action == null)
            {
                NexusSnackbar.Show(UiText.SnackbarNoAutoToWatch);
                return;
            }

            if (editing.action.actionType == DeckActionType.MainCombat)
            {
                // Occupation still running but live session missing — cannot restore mid-fight.
                NexusSnackbar.Show(UiText.SnackbarNoAutoToWatch);
                return;
            }

            if (editing.action.actionType != DeckActionType.AutoCombat)
            {
                NexusSnackbar.Show(UiText.SnackbarNoAutoToWatch);
                return;
            }

            string regionId = editing.action.targetId;
            var region = RegionCatalog.Get(regionId);
            if (region == null || string.IsNullOrEmpty(region.farmEncounterId))
            {
                NexusSnackbar.Show(UiText.SnackbarRegionUnavailable);
                return;
            }

            BattleController.PendingSpectateAutoCombat = true;
            BattleController.PendingBattleTargetId = regionId;
            BattleController.PendingEncounterId = region.farmEncounterId;
            BattleController.PendingReturnScreen = AppScreen.Formation;
            BattleController.PendingBattleSeed =
                unchecked(regionId.GetHashCode() * 1_000_003L ^ DateTime.UtcNow.Ticks);
            LoadingOverlay.LoadScene(nameof(SceneLoader.SceneName.BattleScene));
        }

        private void TryStopEditingDeck()
        {
            var editing = DeckService.GetEditingDeck();
            if (editing == null || !editing.IsActionBusy)
            {
                statusText.text = string.Empty;
                pendingStopDeckId = "";
                return;
            }

            if (pendingStopDeckId != editing.deckId)
            {
                pendingStopDeckId = editing.deckId;
                statusText.text = UiText.StopActionConfirm;
                return;
            }

            var stop = DeckService.TryStop(editing.deckId);
            pendingStopDeckId = "";
            if (stop.Success)
                BackgroundBattleHost.AbortOccupation();
            statusText.text = stop.Success
                ? (stop.Settlement != null && stop.Settlement.DiscardedUnsettledProgress
                    ? UiText.StopActionConfirm
                    : UiText.ActionStopped)
                : stop.Message;
            Rebuild();
        }

        public void RefreshProgressBars()
        {
            if (selectedCard == null)
                return;
            selectedCard.EnsureProgressionDefaults();
            if (selectedCardXpBars.Count > 0)
            {
                NexusProgressUi.ApplyCardXpBars(selectedCard, selectedCardXpBars);
                return;
            }

            // Character detail v2: update fills only, value texts use the short "cur / need" form.
            var card = selectedCard;
            NexusProgressUi.CombatXpRatio(card, out var cCur, out var cNeed, out var cStored);
            if (characterXpValue != null) characterXpValue.text = $"{cCur:0} / {cNeed:0}";
            NexusProgressUi.ApplyBar(characterXpBar, "", Mathf.Clamp01(cCur / Mathf.Max(1f, cNeed)));
            var skills = new ProfessionSkill?[]
            {
                null, ProfessionSkill.Gather, ProfessionSkill.Craft,
                ProfessionSkill.Scan, ProfessionSkill.Navigate, ProfessionSkill.Logistics
            };
            for (int i = 0; i < growthBars.Count && i < skills.Length; i++)
            {
                float cur, need, stored;
                if (skills[i] == null)
                {
                    cur = cCur; need = cNeed; stored = cStored;
                }
                else
                {
                    NexusProgressUi.ProfessionXpRatio(card, skills[i].Value, out cur, out need, out stored);
                }
                string value = stored > 0f ? $"{cur:0}/{need:0} +{stored:0}" : $"{cur:0}/{need:0}";
                if (i < growthValueLabels.Count && growthValueLabels[i] != null)
                    growthValueLabels[i].text = value;
                NexusProgressUi.ApplyBar(growthBars[i], "", Mathf.Clamp01(cur / Mathf.Max(1f, need)));
            }
        }

        private void Persist()
        {
            if (CardListManager.Instance == null) return;
            if (DeckService.IsLoaded)
                DeckService.Save();
            DataUtil.Instance?.SaveCardData(CardListManager.Instance.GetCardEntities());
            CardListManager.Instance.UpdateCardList(CardListManager.Instance.GetCardEntities());
        }

        private void RefreshStats(List<CardEntity> all)
        {
            var editing = DeckService.GetEditingDeck();
            int count = editing?.MemberCount ?? 0;
            int power = 0;
            int breakScore = 0;
            int surviveScore = 0;
            int healScore = 0;
            if (editing != null)
            {
                foreach (var member in DeckService.GetOrderedMembers(editing.deckId, all))
                {
                    if (member == null) continue;
                    power += Mathf.RoundToInt(member.power);
                    ScoreArchetype(member.archetype, ref breakScore, ref surviveScore, ref healScore);
                }
            }

            string gold = ColorUtility.ToHtmlStringRGB(NexusTheme.Gold);
            string cyan = ColorUtility.ToHtmlStringRGB(NexusTheme.Cyan);
            string muted = ColorUtility.ToHtmlStringRGB(NexusTheme.MutedText);
            string actionLabel = editing == null
                ? ""
                : UiText.DeckActionLabel(
                    editing.action?.status.ToString() ?? "Idle",
                    editing.action?.actionType.ToString() ?? "None");
            bool isCombat = editing != null && editing.deckId == DeckService.GetActiveCombatDeck()?.deckId;
            var strategyId = editing == null
                ? CombatStrategyId.Balanced
                : CombatStrategyRules.Parse(editing.combatStrategyId);
            string strategy = UiText.CombatStrategyName(strategyId.ToString());
            string diagnosis = UiText.TeamDiagnosis(
                GradeLabel(breakScore),
                GradeLabel(surviveScore),
                GradeLabel(healScore));
            string winLine = BuildWinEstimateLine(power);

            statsText.text =
                $"<color=#{muted}>{UiText.FormationTeamEval}</color>\n" +
                $"<color=#{cyan}>{diagnosis}</color>\n" +
                $"{winLine}\n\n" +
                $"<color=#{muted}>{UiText.SelectedDeckLabel}</color>\n" +
                $"<size=16><color=#{gold}>{Truncate(editing?.displayName ?? "-", 20)}</color></size>\n" +
                $"<color=#{cyan}>{UiText.DeckPurposeLabel(editing?.purpose.ToString() ?? "Flexible")}" +
                (isCombat ? $" · {UiText.ActiveCombatBadge}" : "") + "</color>\n" +
                $"{actionLabel}\n" +
                $"{UiText.CombatStrategyLabel}: {strategy}\n\n" +
                $"<color=#{muted}>{UiText.InFormationLabel}</color>\n" +
                $"<size=18><color=#{gold}>{count} / {DeckConstants.SlotsPerDeck}</color></size>\n\n" +
                $"<color=#{muted}>{UiText.TotalPowerLabel}</color>\n" +
                $"<size=18><color=#{cyan}>{power:N0}</color></size>\n\n" +
                $"<color=#{muted}>{UiText.ParallelOps(DeckService.CountBusyDecks(), DeckService.MaxParallelActions)}</color>";
            statsText.overflowMode = TextOverflowModes.Truncate;
        }

        private static void ScoreArchetype(Archetype archetype, ref int breakScore, ref int surviveScore, ref int healScore)
        {
            switch (archetype)
            {
                case Archetype.Assassin:
                case Archetype.Magician:
                    breakScore += 2;
                    break;
                case Archetype.Warrior:
                case Archetype.Monster:
                    surviveScore += 2;
                    breakScore += 1;
                    break;
                case Archetype.Potioneer:
                    healScore += 2;
                    surviveScore += 1;
                    break;
                case Archetype.Mechanician:
                    breakScore += 1;
                    surviveScore += 1;
                    break;
            }
        }

        private static string GradeLabel(int score) => score switch
        {
            <= 0 => UiText.TeamGradeMissing,
            1 => UiText.TeamGradeWeak,
            2 => UiText.TeamGradeFair,
            _ => UiText.TeamGradeGood
        };

        private static string BuildWinEstimateLine(int power)
        {
            string regionId = PlayerPrefs.GetString("nexus_last_region_id", "");
            if (string.IsNullOrEmpty(regionId))
                return UiText.WinEstimateNa;
            var region = RegionCatalog.Get(regionId);
            if (region == null || region.recommendedPower <= 0)
                return UiText.WinEstimateNa;
            float ratio = power / Mathf.Max(1f, region.recommendedPower);
            int pct = Mathf.Clamp(Mathf.RoundToInt(ratio * 70f), 8, 96);
            string name = string.IsNullOrEmpty(region.displayNameZh)
                ? region.displayNameEn
                : UiText.T(region.displayNameEn, region.displayNameZh);
            return UiText.WinEstimate(name, pct);
        }

        private static string MemberCountLabel(DeckEntity deck) =>
            $"{deck.MemberCount}/{DeckConstants.SlotsPerDeck}";

        private void DrawOnboardingBanner()
        {
            Vector2 panel = DetailSize();
            OnboardingBanner.TryDraw(
                detailRoot,
                AppScreen.Formation,
                new Vector2(20f, 34f),
                new Vector2(Mathf.Max(240f, panel.x - 40f), 22f));
        }

        private Vector2 DetailSize()
        {
            Canvas.ForceUpdateCanvases();
            var rect = detailRoot as RectTransform;
            if (rect == null)
                return new Vector2(900f, 560f);
            var size = rect.rect.size;
            return new Vector2(Mathf.Max(size.x, 640f), Mathf.Max(size.y, 360f));
        }

        private static void PinBottomLeft(Component target, float x, float bottom, Vector2 size)
        {
            if (target == null)
                return;
            var rect = target.transform as RectTransform;
            if (rect == null)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(x, bottom);
            rect.sizeDelta = size;
        }

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max)
                return value ?? "";
            return value.Substring(0, max - 1) + "…";
        }

        private static void ClearChildren(Transform parent, bool keepHeader)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (keepHeader && (child.name == "Header" || child.name.StartsWith("Header")))
                    continue;
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}
