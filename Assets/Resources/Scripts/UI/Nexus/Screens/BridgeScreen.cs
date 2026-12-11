using System.Collections.Generic;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.ChapterQuest;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Deck.Domain;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Market;
using Assets.Resources.Scripts.Onboarding;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Unlock;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World;
using Assets.Resources.Scripts.World.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Bridge command dashboard: combat deck, fleet carousel, sector strip.
    /// </summary>
    internal sealed class BridgeScreen
    {
        // Page a3e0a58f layout: 32 px page padding, 16 px column gutter, content starts at y 88
        // (event banner removed, Yi decision 5).
        private const float LeftX = NexusTheme.PagePad;          // 32
        private const float LeftW = 1040f;
        private const float RightX = LeftX + LeftW + NexusTheme.SpaceLg; // 1088
        private const float RightW = 678f;
        private const float ContentTop = 88f;
        private const float DeckY = ContentTop;
        private const float DeckH = 160f;
        private const float CarouselY = DeckY + DeckH + NexusTheme.SpaceLg;           // 264
        private const float CarouselH = FleetCardLayoutRules.CarouselHeight;          // 176
        private const float SectorsY = CarouselY + CarouselH + NexusTheme.SpaceLg;    // 456

        private readonly Transform root;
        private readonly System.Action openFormation;
        private readonly System.Action openExplore;
        private readonly System.Action openShip;
        private readonly System.Action<AppScreen> navigate;
        private BridgeLogCategory? logFilter;
        private bool quietBoard;
        /// <summary>In-place category list on Bridge (null = compact headline view).</summary>
        private QuestCategory? selectedCategory;
        private readonly HashSet<string> expandedQuestIds = new HashSet<string>();

        private BridgeScreen(
            Transform root,
            System.Action openFormation,
            System.Action openExplore,
            System.Action openShip,
            System.Action<AppScreen> navigate)
        {
            this.root = root;
            this.openFormation = openFormation;
            this.openExplore = openExplore;
            this.openShip = openShip;
            this.navigate = navigate;
        }

        public GameObject Root => root.gameObject;

        public static BridgeScreen Build(
            Transform parent,
            System.Action openFormation,
            System.Action openExplore,
            System.Action openShip = null,
            System.Action<AppScreen> navigate = null)
        {
            GameObject root = NexusUiFactory.CreatePanel(
                parent,
                "Bridge Screen",
                NexusTheme.Background,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            var screen = new BridgeScreen(
                root.transform, openFormation, openExplore, openShip, navigate);
            screen.Rebuild();
            QuestBoardUi.Bind(root, () =>
            {
                if (screen.quietBoard || !screen.Root.activeInHierarchy)
                    return;
                screen.Rebuild();
            });
            return screen;
        }

        public void Rebuild()
        {
            quietBoard = true;
            try
            {
                RebuildInner();
            }
            finally
            {
                quietBoard = false;
            }
        }

        private void RebuildInner()
        {
            ClearDynamicChildren(root);

            List<CardEntity> all = CardListManager.Instance?.GetCardEntities() ?? new List<CardEntity>();
            if (DataUtil.Instance != null)
            {
                DeckService.EnsureLoaded(DataUtil.Instance, all);
                WorldService.EnsureLoaded(DataUtil.Instance);
                ShipService.EnsureLoaded(DataUtil.Instance);
                IdleSettlementService.EnsureLoaded(DataUtil.Instance);
                OnboardingService.EnsureLoaded(DataUtil.Instance);
                FeatureUnlockService.EnsureLoaded(DataUtil.Instance);
                QuestService.EnsureLoaded(DataUtil.Instance);
            }

            NexusUiFactory.CreateText(
                root,
                "Title",
                UiText.BridgeTitle,
                new Vector2(NexusTheme.PagePad, NexusTheme.SpaceLg),
                new Vector2(520f, 36f),
                NexusTheme.FontPageTitle,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            string commander = DataUtil.Instance?.currentPlayer?.playerName ?? "COMMANDER";
            NexusUiFactory.CreateText(
                root,
                "Subtitle",
                UiText.BridgeSubtitle(commander),
                new Vector2(NexusTheme.PagePad, 52f),
                new Vector2(720f, 22f),
                NexusTheme.FontBodySmall,
                NexusTheme.MutedText);


            int power = NexusProgressUi.ActiveCombatPower();
            int progress = WorldService.State?.explorationProgress
                ?? DataUtil.Instance?.currentPlayer?.explorationProgress ?? 0;
            int cards = all.Count;
            var combatMembers = DeckService.GetActiveCombatMembers(all);
            int inLine = combatMembers.Count;

            BuildActiveFleet(all);
            BuildFleetCarousel();
            BuildCommanderGoal();
            bool listOpen = selectedCategory.HasValue;
            if (!listOpen)
            {
                BuildPendingLoot();
                BuildLog(inLine, cards, progress, power);
            }
            BuildSectors();

            string opsHint = WorldService.IsSectorComplete()
                ? UiText.SectorComplete
                : UiText.BridgeOpsHint;
            NexusUiFactory.CreateText(
                root,
                "OpsHint",
                opsHint,
                new Vector2(LeftX, 812f),
                new Vector2(1740f, 28f),
                11f,
                NexusTheme.DimText);
        }

        /// <summary>P1 U3: category tabs + in-place quest list (no AppScreen.Missions jump).</summary>
        private void BuildCommanderGoal()
        {
            var board = QuestBoardUi.Resolve();
            board.RefreshAll();

            bool listOpen = selectedCategory.HasValue;
            float panelH = listOpen ? 720f : 300f;
            GameObject panel = NexusUiFactory.CreateBox(
                root, "Commander Goal",
                new Vector2(RightX, ContentTop), new Vector2(RightW, panelH),
                NexusTheme.Surface, NexusTheme.BorderSoft);

            const float contentW = 640f;
            NexusUiFactory.CreateText(
                panel.transform, "GoalHead", UiText.BridgeCommanderGoal,
                new Vector2(NexusTheme.SpaceMd, NexusTheme.SpaceXs), new Vector2(contentW, 16f),
                NexusTheme.FontCaption, NexusTheme.MutedText);

            float entryY = 28f;
            float entryX = NexusTheme.SpaceMd;
            foreach (var cat in QuestBoardUi.Categories)
            {
                var view = board.GetCategory(cat);
                var captured = cat;
                bool locked = view == null || !view.Visible;
                bool selected = selectedCategory.HasValue && selectedCategory.Value == cat;
                var color = NexusTheme.QuestCategoryColor(cat);
                string label = QuestBoardUi.CategoryLabel(cat);
                string claimable = view != null && view.Completable > 0
                    ? "  " + UiText.BridgeQuestClaimable(view.Completable)
                    : "";
                var btn = NexusUiFactory.CreateButton(
                    panel.transform, "Cat_" + cat, label + claimable,
                    new Vector2(entryX, entryY), new Vector2(108f, 36f),
                    () =>
                    {
                        if (locked) return;
                        if (selectedCategory.HasValue && selectedCategory.Value == captured)
                        {
                            selectedCategory = null;
                        }
                        else
                        {
                            selectedCategory = captured;
                            board.MarkCategorySeen(captured);
                        }
                        Rebuild();
                    },
                    selected
                        ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.28f)
                        : NexusTheme.WithAlpha(color, 0.18f),
                    selected ? NexusTheme.Gold : color,
                    11f);
                btn.interactable = !locked;
                if (locked)
                    btn.GetComponentInChildren<TextMeshProUGUI>().color = NexusTheme.DimText;
                if (selected)
                    btn.GetComponent<Image>().color = NexusTheme.WithAlpha(NexusTheme.Gold, 0.28f);
                if (view != null && view.RedDot)
                    DrawBridgeRedDot(btn.transform);
                entryX += 112f;
                if (entryX > contentW)
                {
                    entryX = NexusTheme.SpaceMd;
                    entryY += 42f;
                }
            }

            if (listOpen)
            {
                DrawInPlaceQuestList(panel.transform, board, selectedCategory.Value, entryY + 48f, panelH);
                return;
            }

            var headline = board.GetMainHeadline();
            NexusUiFactory.CreateText(
                panel.transform, "MainHead", UiText.BridgeCurrentMain,
                new Vector2(NexusTheme.SpaceMd, 120f), new Vector2(contentW, 16f),
                NexusTheme.FontCaption, NexusTheme.MutedText);

            if (headline == null)
            {
                NexusUiFactory.CreateText(
                    panel.transform, "MainEmpty", UiText.BridgeQuestFilterEmpty,
                    new Vector2(NexusTheme.SpaceMd, 144f), new Vector2(contentW, 40f),
                    13f, NexusTheme.MutedText);
                return;
            }

            NexusUiFactory.CreateText(
                panel.transform, "MainTitle",
                headline.DisplayId + "  " + headline.Title,
                new Vector2(NexusTheme.SpaceMd, 144f), new Vector2(contentW, 28f),
                NexusTheme.FontGoalTitle, NexusTheme.Gold,
                TextAlignmentOptions.Left, FontStyles.Bold);

            string progress = QuestBoardUi.ProgressLine(headline);
            if (!string.IsNullOrEmpty(progress))
            {
                NexusUiFactory.CreateText(
                    panel.transform, "MainProgress", progress,
                    new Vector2(NexusTheme.SpaceMd, 178f), new Vector2(contentW, 36f),
                    NexusTheme.FontNextStep, NexusTheme.Cyan);
            }

            string actionLabel = QuestBoardUi.PrimaryActionLabel(headline);
            bool canAct = headline.Lifecycle == QuestLifecycle.Active
                || (headline.Lifecycle == QuestLifecycle.Completable && headline.CanClaim)
                || (headline.Lifecycle == QuestLifecycle.Available && headline.CanAccept);
            var action = NexusUiFactory.CreateRoleButton(
                panel.transform, "MainAction", actionLabel,
                new Vector2(NexusTheme.SpaceMd, 250f), new Vector2(160f, 30f),
                () => RunHeadlineAction(board, headline),
                canAct ? NexusButtonRole.Primary : NexusButtonRole.Disabled, 12f);
            action.interactable = canAct;
        }

        private void DrawInPlaceQuestList(
            Transform panel,
            IQuestBoard board,
            QuestCategory category,
            float listTopY,
            float panelH)
        {
            var view = board.GetCategory(category);
            var layout = QuestBoardUiRules.Layout(view);
            float listH = Mathf.Max(120f, panelH - listTopY - 12f);

            var viewport = new GameObject(
                "QuestListViewport",
                typeof(RectTransform),
                typeof(Image),
                typeof(RectMask2D),
                typeof(ScrollRect));
            viewport.transform.SetParent(panel, false);
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = new Vector2(0f, 1f);
            viewportRect.anchorMax = new Vector2(0f, 1f);
            viewportRect.pivot = new Vector2(0f, 1f);
            viewportRect.anchoredPosition = new Vector2(NexusTheme.SpaceMd, -listTopY);
            viewportRect.sizeDelta = new Vector2(650f, listH);
            var vpImg = viewport.GetComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.01f);
            vpImg.raycastTarget = true;

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.anchoredPosition = Vector2.zero;

            var cards = new List<QuestCardView>();
            if (layout.Claimable != null) cards.AddRange(layout.Claimable);
            if (layout.Active != null) cards.AddRange(layout.Active);
            if (layout.Available != null) cards.AddRange(layout.Available);

            float y = 0f;
            if (cards.Count == 0)
            {
                NexusUiFactory.CreateText(
                    content.transform, "Empty",
                    UiText.MissionsTabEmpty(QuestBoardUi.CategoryLabel(category)),
                    new Vector2(8f, 8f), new Vector2(620f, 40f),
                    13f, NexusTheme.MutedText);
                y = 48f;
            }
            else
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    float used = DrawBridgeQuestListItem(
                        content.transform, board, cards[i], y, 620f);
                    y += used + 8f;
                }
            }

            contentRect.sizeDelta = new Vector2(0f, Mathf.Max(listH, y + 8f));
            var scroll = viewport.GetComponent<ScrollRect>();
            scroll.content = contentRect;
            scroll.viewport = viewportRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;
        }

        private float DrawBridgeQuestListItem(
            Transform parent,
            IQuestBoard board,
            QuestCardView card,
            float y,
            float width)
        {
            bool expanded = QuestListItemUiRules.IsExpanded(expandedQuestIds, card.Id);
            bool showRewards = expanded && QuestRewardDisplayRules.Build(card.Rewards).Count > 0;
            float height = expanded ? (showRewards ? 178f : 150f) : 72f;
            GameObject row = NexusUiFactory.CreateBox(
                parent, "Q_" + card.Id,
                new Vector2(0f, y), new Vector2(width, height),
                NexusTheme.SurfaceRaised, NexusTheme.BorderSoft);
            // CreateBox uses top-left style via negative Y; Scroll content uses top-down y positive from top.
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(0f, 1f);
            rowRt.pivot = new Vector2(0f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, -y);
            rowRt.sizeDelta = new Vector2(width, height);

            NexusUiFactory.CreateText(
                row.transform, "Title",
                card.DisplayId + "  " + card.Title,
                new Vector2(10f, 6f), new Vector2(width - 180f, 22f),
                13f, NexusTheme.Text, TextAlignmentOptions.Left, FontStyles.Bold);

            string compact = QuestBoardUi.ProgressLine(card);
            if (!string.IsNullOrEmpty(compact))
            {
                NexusUiFactory.CreateText(
                    row.transform, "CompactProgress", TruncateBridge(compact, 56),
                    new Vector2(10f, 30f), new Vector2(width - 180f, 20f),
                    11f, NexusTheme.Cyan);
            }

            var expandHit = NexusUiFactory.CreateBox(
                row.transform, "ExpandHit",
                new Vector2(width - 152f, 12f), new Vector2(24f, 24f),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.03f), NexusTheme.WithAlpha(NexusTheme.Cyan, 0.18f));
            expandHit.GetComponent<Image>().raycastTarget = true;
            QuestBoardUi.DrawExpandChevron(expandHit.transform, "Chevron", new Vector2(2f, 2f), expanded);
            string questId = card.Id;
            var expandBtn = expandHit.AddComponent<Button>();
            expandBtn.targetGraphic = expandHit.GetComponent<Image>();
            expandBtn.onClick.AddListener(() =>
            {
                QuestListItemUiRules.ToggleExpanded(expandedQuestIds, questId);
                Rebuild();
            });

            NexusUiFactory.CreateRoleButton(
                row.transform, "Track", UiText.QuestTrack,
                new Vector2(width - 124f, 10f), new Vector2(116f, 28f),
                () =>
                {
                    QuestBoardUi.TrackAndGo(board, card, navigate);
                    Rebuild();
                },
                NexusButtonRole.Confirm, 11f);

            if (expanded)
            {
                QuestBoardUi.DrawProgressRows(
                    row.transform, card,
                    new Vector2(10f, 54f), width - 24f,
                    11f, NexusTheme.QuestCardBodyText);
                if (showRewards)
                {
                    QuestBoardUi.DrawRewardRow(
                        row.transform, card, new Vector2(10f, height - 56f), width - 24f,
                        11f, NexusTheme.DimText, NexusTheme.Gold);
                }
                if (!string.IsNullOrEmpty(card.Summary))
                {
                    NexusUiFactory.CreateText(
                        row.transform, "Summary", TruncateBridge(card.Summary, 72),
                        new Vector2(10f, height - 28f), new Vector2(width - 24f, 20f),
                        11f, NexusTheme.DimText);
                }
            }

            return height;
        }

        private static string TruncateBridge(string text, int max)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= max) return text ?? "";
            return text.Substring(0, max - 1) + "…";
        }

        private static void DrawBridgeRedDot(Transform parent)
        {
            var go = new GameObject("RedDot", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-6f, -6f);
            rt.sizeDelta = new Vector2(10f, 10f);
            go.GetComponent<Image>().color = NexusTheme.Red;
            go.GetComponent<Image>().raycastTarget = false;
        }

        private void RunHeadlineAction(IQuestBoard board, QuestCardView card)
        {
            if (card == null) return;
            if (card.Lifecycle == QuestLifecycle.Available && card.CanAccept)
            {
                board.TryAccept(card.Id);
                Rebuild();
                return;
            }
            if (card.Lifecycle == QuestLifecycle.Completable && card.CanClaim)
            {
                var r = board.TryClaim(card.Id);
                if (r.Success)
                    NexusSnackbar.Show(UiText.MissionsClaimed(card.Title));
                else if (!string.IsNullOrEmpty(r.Message))
                    NexusSnackbar.Show(r.Message);
                Rebuild();
                return;
            }

            QuestBoardUi.GoToQuest(card, screen =>
            {
                if (navigate != null)
                    navigate(screen);
                else if (screen == AppScreen.Battle)
                    openExplore?.Invoke();
            });
        }


        private void BuildCtas()
        {
            // P6: peer CTAs removed; use commander goal + shell navigation.
        }

        private void BuildActiveFleet(List<CardEntity> all)
        {
            // Two-row layout (前排 A B / 后排 C D E); taller so slots are not clipped.
            GameObject fleet = NexusUiFactory.CreateBox(
                root,
                "Fleet",
                new Vector2(LeftX, DeckY),
                new Vector2(LeftW, DeckH),
                NexusTheme.Surface,
                NexusTheme.BorderSoft);
            var combat = DeckService.GetActiveCombatDeck();
            string heading = combat != null
                ? $"{UiText.ActiveFleet}: {combat.displayName}"
                : UiText.ActiveFleet;
            NexusUiFactory.CreateText(
                fleet.transform,
                "Heading",
                heading,
                new Vector2(NexusTheme.SpaceLg, NexusTheme.SpaceSm),
                new Vector2(640f, 24f),
                15f,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            // Open Formation from header/hint only — whole panel must not steal slot drags.
            var editHint = NexusUiFactory.CreateButton(
                fleet.transform,
                "EditHint",
                UiText.EditFormationHint,
                new Vector2(LeftW - 280f - NexusTheme.SpaceLg, NexusTheme.SpaceXs),
                new Vector2(280f, 28f),
                () => openFormation?.Invoke(),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.14f),
                NexusTheme.Cyan,
                12f);

            string[] labels = UiText.FormationSlotLabels;
            const float innerW = LeftW - NexusTheme.SpaceLg * 2f;
            const float labelY = 36f;
            const float slotY = 54f;
            float slotW = DeckSlotLayoutRules.SlotWidth(innerW);
            float slotH = DeckSlotLayoutRules.SlotHeight;
            float dividerX = NexusTheme.SpaceLg + DeckSlotLayoutRules.DividerX(innerW);
            NexusUiFactory.CreateBox(fleet.transform, "RowDivider", new Vector2(dividerX, slotY - 2f), new Vector2(1f, slotH + 4f), NexusTheme.BorderSoft, NexusTheme.BorderSoft);

            NexusUiFactory.CreateText(
                fleet.transform, "FrontLabel", UiText.FormationFrontRow,
                new Vector2(NexusTheme.SpaceLg + DeckSlotLayoutRules.SlotX(innerW, 0), labelY), new Vector2(240f, 16f),
                11f, NexusTheme.Cyan);
            NexusUiFactory.CreateText(
                fleet.transform, "BackLabel", UiText.FormationBackRow,
                new Vector2(NexusTheme.SpaceLg + DeckSlotLayoutRules.SlotX(innerW, 2), labelY), new Vector2(360f, 16f),
                11f, NexusTheme.Cyan);

            for (int i = 0; i < DeckConstants.SlotsPerDeck; i++)
            {
                float sx = NexusTheme.SpaceLg + DeckSlotLayoutRules.SlotX(innerW, i);
                int slotIndex = i;

                CardEntity entity = combat != null
                    ? DeckService.FindMemberInSlot(combat.deckId, i, all)
                    : null;

                GameObject slotGo = GfDeckSlotView.Create(
                    fleet.transform,
                    entity != null ? $"Unit {i}" : $"Empty {i}",
                    new Vector2(sx, slotY),
                    slotW,
                    entity,
                    labels[Mathf.Min(i, labels.Length - 1)],
                    selected: false,
                    emptyLabel: UiText.BridgeEmptySlot);

                var slotImg = slotGo.GetComponent<Image>();
                slotImg.raycastTarget = true;
                var drag = slotGo.AddComponent<DeckSlotDragDrop>();
                drag.SlotIndex = slotIndex;
                drag.CanEdit = () =>
                {
                    var deck = DeckService.GetActiveCombatDeck();
                    return deck != null && deck.unlocked && !deck.IsActionBusy;
                };
                drag.OnBusy = () => NexusSnackbar.Show(UiText.DeckBusyHint);
                drag.OnSwapRequested = (a, b) =>
                {
                    var result = DeckService.TrySwapActiveCombat(a, b, all);
                    if (!result.Success)
                    {
                        NexusSnackbar.Show(UiText.DeckCommandMessage(result));
                        return false;
                    }
                    return true;
                };
                drag.OnChanged = () => Rebuild();
            }
        }

        private void BuildFleetCarousel()
        {
            GameObject ops = NexusUiFactory.CreateBox(
                root,
                "FleetCarousel",
                new Vector2(LeftX, CarouselY),
                new Vector2(LeftW, CarouselH),
                NexusTheme.Surface,
                NexusTheme.BorderSoft);
            NexusUiFactory.CreateText(
                ops.transform,
                "Heading",
                $"{UiText.FleetHeading} · {UiText.ParallelOps(DeckService.CountBusyDecks(), DeckService.MaxParallelActions)}",
                new Vector2(20f, 6f),
                new Vector2(900f, 22f),
                13f,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            var viewport = new GameObject("FleetViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewport.transform.SetParent(ops.transform, false);
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = new Vector2(0f, 0f);
            viewportRect.anchorMax = new Vector2(1f, 1f);
            viewportRect.offsetMin = new Vector2(NexusTheme.SpaceLg, NexusTheme.SpaceLg);
            viewportRect.offsetMax = new Vector2(-NexusTheme.SpaceLg, -40f);
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
            viewportImage.raycastTarget = true;

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(0f, 1f);
            contentRect.pivot = new Vector2(0f, 0.5f);
            contentRect.anchoredPosition = Vector2.zero;

            const float cardW = FleetCardLayoutRules.FlagshipWidth;
            const float cardH = FleetCardLayoutRules.CardHeight;
            const float gap = 12f;
            DrawFlagshipCard(content.transform, 0f, cardW, cardH);
            DrawBerthCard(content.transform, cardW + gap, FleetCardLayoutRules.BerthWidth, cardH);

            contentRect.sizeDelta = new Vector2(cardW + FleetCardLayoutRules.BerthWidth + gap + 8f, 0f);

            var scroll = viewport.GetComponent<ScrollRect>();
            scroll.content = contentRect;
            scroll.viewport = viewportRect;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;
        }

        private void DrawFlagshipCard(Transform parent, float x, float width, float height)
        {
            ShipService.EnsureReady();
            var ship = ShipService.State;
            var combat = DeckService.GetActiveCombatDeck();
            string shipName = ship != null ? $"{ship.displayName}  Lv.{ship.level}" : UiText.FleetHeading;
            string deckName = combat != null ? combat.displayName : UiText.EmptyFleet;
            string status = combat != null && combat.IsActionBusy
                ? UiText.DeckActionLabel(combat.action.status.ToString(), combat.action.actionType.ToString())
                : UiText.FleetStatusIdle;

            GameObject card = NexusUiFactory.CreateBox(
                parent,
                "Flagship",
                Vector2.zero,
                new Vector2(width, height),
                NexusTheme.SurfaceRaised,
                NexusTheme.Gold);
            var rect = card.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            var image = card.GetComponent<Image>();
            image.raycastTarget = true;
            var button = card.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(() =>
            {
                if (FeatureUnlockUi.CanOpen(AppScreen.Ship))
                    openShip?.Invoke();
                else
                    FeatureUnlockUi.ShowLocked(AppScreen.Ship);
            });

            // 64 px round ship badge on the left, content column on the right.
            const float badge = 64f;
            var badgeGo = NexusUiFactory.CreateIcon(
                card.transform, "Icon", NexusCardVisual.UiIcon("circle"),
                new Vector2(NexusTheme.SpaceLg, (height - badge) * 0.5f), new Vector2(badge, badge),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.14f));
            NexusUiFactory.CreateIcon(
                badgeGo.transform, "Ship", NexusCardVisual.UiIcon("World"),
                new Vector2(14f, 14f), new Vector2(36f, 36f), NexusTheme.Cyan);

            float cx = NexusTheme.SpaceLg + badge + NexusTheme.SpaceLg;
            float cw = width - cx - NexusTheme.SpaceLg;
            bool busy = combat != null && combat.IsActionBusy;
            var nameText = NexusUiFactory.CreateText(
                card.transform, "Name", shipName,
                new Vector2(cx, FleetCardLayoutRules.NameY - 4f), new Vector2(cw - 132f, 32f),
                17f, NexusTheme.Text, TextAlignmentOptions.Left, FontStyles.Bold);
            nameText.overflowMode = TextOverflowModes.Ellipsis;

            // Status pill, top-right.
            float pillW = 116f;
            var pill = NexusUiFactory.CreateBox(
                card.transform, "StatusPill",
                new Vector2(width - pillW - NexusTheme.SpaceLg, FleetCardLayoutRules.NameY), new Vector2(pillW, 22f),
                NexusTheme.WithAlpha(busy ? NexusTheme.Cyan : NexusTheme.Green, 0.16f));
            var pillText = NexusUiFactory.CreateText(
                pill.transform, "Status", status,
                Vector2.zero, new Vector2(pillW, 22f), 11f, busy ? NexusTheme.Cyan : NexusTheme.Green,
                TextAlignmentOptions.Center, FontStyles.Bold);
            pillText.overflowMode = TextOverflowModes.Ellipsis;

            NexusUiFactory.CreateText(
                card.transform, "Deck", UiText.FleetDeckLabel(deckName),
                new Vector2(cx, FleetCardLayoutRules.DeckY), new Vector2(cw, FleetCardLayoutRules.DeckH),
                12f, NexusTheme.MutedText);

            // Capacity chip row: one cell per deck slot, filled = occupied.
            int members = combat != null ? combat.MemberCount : 0;
            float cell = 22f;
            for (int i = 0; i < DeckConstants.SlotsPerDeck; i++)
            {
                NexusUiFactory.CreateBox(
                    card.transform, "Cap" + i,
                    new Vector2(cx + i * (cell + 6f), FleetCardLayoutRules.StatusY), new Vector2(cell, 8f),
                    i < members ? NexusTheme.Cyan : NexusTheme.WithAlpha(NexusTheme.Border, 0.6f));
            }

            float fill = busy ? 0.65f : 0f;
            GameObject barBg = NexusUiFactory.CreateBox(
                card.transform, "BarBg",
                new Vector2(cx, FleetCardLayoutRules.BarY), new Vector2(cw, FleetCardLayoutRules.BarH),
                NexusTheme.WithAlpha(NexusTheme.Border, 0.5f));
            barBg.GetComponent<Image>().raycastTarget = false;
            if (fill > 0f)
            {
                GameObject bar = NexusUiFactory.CreateBox(
                    card.transform, "Bar",
                    new Vector2(cx, FleetCardLayoutRules.BarY), new Vector2(cw * fill, FleetCardLayoutRules.BarH),
                    NexusTheme.Cyan);
                bar.GetComponent<Image>().raycastTarget = false;
            }
        }

        private void DrawBerthCard(Transform parent, float x, float width, float height)
        {
            GameObject card = NexusUiFactory.CreateBox(
                parent,
                "Berth",
                Vector2.zero,
                new Vector2(width, height),
                NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.45f),
                NexusTheme.BorderSoft);
            var rect = card.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            var image = card.GetComponent<Image>();
            image.raycastTarget = true;
            var button = card.AddComponent<Button>();
            button.onClick.AddListener(() => NexusSnackbar.Show(UiText.FleetBerthHint));

            const float badge = 48f;
            var plus = NexusUiFactory.CreateIcon(
                card.transform, "PlusRing", NexusCardVisual.UiIcon("circle"),
                new Vector2(NexusTheme.SpaceLg, (height - badge) * 0.5f), new Vector2(badge, badge),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.10f));
            NexusUiFactory.CreateText(
                plus.transform, "Plus", "+",
                Vector2.zero, new Vector2(badge, badge), 26f, NexusTheme.Cyan, TextAlignmentOptions.Center);
            float cx = NexusTheme.SpaceLg + badge + NexusTheme.SpaceLg;
            NexusUiFactory.CreateText(
                card.transform, "Title", UiText.FleetBerthLocked,
                new Vector2(cx, 24f), new Vector2(width - cx - NexusTheme.SpaceLg, 24f),
                15f, NexusTheme.Text, TextAlignmentOptions.Left, FontStyles.Bold);
            var hint = NexusUiFactory.CreateText(
                card.transform, "Hint", UiText.FleetBerthHint,
                new Vector2(cx, 52f), new Vector2(width - cx - NexusTheme.SpaceLg, 40f),
                12f, NexusTheme.DimText);
            hint.textWrappingMode = TextWrappingModes.Normal;
        }

        private void BuildPendingLoot()
        {
            var count = IdleSettlementService.PendingCount;
            GameObject box = NexusUiFactory.CreateBox(
                root,
                "PendingLoot",
                new Vector2(RightX, ContentTop + 312f),
                new Vector2(678f, 100f),
                NexusTheme.Surface,
                NexusTheme.BorderSoft);
            NexusUiFactory.CreateText(
                box.transform,
                "Heading",
                UiText.PendingLootTitle(count),
                new Vector2(16f, 8f),
                new Vector2(420f, 24f),
                14f,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            var lootBody = NexusUiFactory.CreateText(
                box.transform,
                "Body",
                count > 0 ? UiText.PendingLootHint : UiText.PendingLootEmpty,
                new Vector2(16f, 36f),
                new Vector2(400f, 52f),
                12f,
                NexusTheme.MutedText);
            lootBody.textWrappingMode = TextWrappingModes.Normal;
            if (count > 0)
            {
                NexusUiFactory.CreateButton(
                    box.transform,
                    "Claim",
                    UiText.ClaimPendingLoot,
                    new Vector2(470f, 28f),
                    new Vector2(186f, 44f),
                    () =>
                    {
                        var r = IdleSettlementService.ClaimAllPending(out var claimed);
                        if (!r.Success)
                            NexusSnackbar.Show(r.Message);
                        var lines = RewardPopup.FromPending(claimed);
                        lines.AddRange(RewardPopup.FromProgressNotes(IdleSettlementService.State?.lastProgressNotes));
                        IdleSettlementService.State.lastProgressNotes = new List<Assets.Resources.Scripts.Economy.Domain.OfflineProgressNote>();
                        IdleSettlementService.Save();
                        RewardPopup.Show(UiText.RewardTitle, lines);
                        Rebuild();
                    },
                    NexusTheme.WithAlpha(NexusTheme.Gold, 0.18f),
                    NexusTheme.Gold,
                    13f);
            }
        }

        private static readonly Color LockedTint = new Color(0.36f, 0.40f, 0.48f, 0.55f);

        private void BuildSectors()
        {
            GameObject sectors = NexusUiFactory.CreateBox(
                root,
                "Sectors",
                new Vector2(LeftX, SectorsY),
                new Vector2(LeftW, 332f),
                NexusTheme.Surface,
                NexusTheme.BorderSoft);
            NexusUiFactory.CreateText(
                sectors.transform,
                "Heading",
                UiText.BridgeSectors,
                new Vector2(20f, 10f),
                new Vector2(640f, 24f),
                15f,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            var viewport = new GameObject("SectorViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewport.transform.SetParent(sectors.transform, false);
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = new Vector2(0f, 0f);
            viewportRect.anchorMax = new Vector2(1f, 1f);
            viewportRect.offsetMin = new Vector2(12f, 12f);
            viewportRect.offsetMax = new Vector2(-12f, -40f);
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
            viewportImage.raycastTarget = true;

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0.5f);
            contentRect.anchorMax = new Vector2(0f, 0.5f);
            contentRect.pivot = new Vector2(0f, 0.5f);
            contentRect.anchoredPosition = Vector2.zero;

            var regions = RegionCatalog.All;
            var unlocked = CollectUnlockedRegionIds();
            int unique = regions != null && regions.Count > 0 ? regions.Count : 5;
            const float itemW = 188f;
            const float itemH = 260f;
            const float gap = 16f;
            float stride = itemW + gap;

            var carousel = content.AddComponent<BridgeSectorCarousel>();
            carousel.content = contentRect;
            carousel.stride = stride;
            carousel.uniqueCount = unique;
            carousel.pixelsPerSecond = 32f;
            carousel.hoverScale = 1.18f;

            int copies = unique * 2;
            for (int i = 0; i < copies; i++)
            {
                int index = i % unique;
                var region = regions != null && index < regions.Count ? regions[index] : null;
                string name = region != null
                    ? UiText.T(region.displayNameEn, region.displayNameZh)
                    : UiText.SectorName(index);
                string faction = region != null && !string.IsNullOrEmpty(region.factionTag)
                    ? UiText.T(FactionTags.ShortEn(region.factionTag), FactionTags.ShortZh(region.factionTag))
                    : "";
                bool locked = region != null && !unlocked.Contains(region.regionId);

                GameObject cell = NexusUiFactory.CreateBox(
                    content.transform,
                    $"Sector {i}",
                    Vector2.zero,
                    new Vector2(itemW, itemH),
                    locked ? NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.45f) : NexusTheme.SurfaceRaised,
                    NexusTheme.BorderSoft);
                var cellRect = cell.GetComponent<RectTransform>();
                cellRect.anchorMin = new Vector2(0f, 0.5f);
                cellRect.anchorMax = new Vector2(0f, 0.5f);
                cellRect.pivot = new Vector2(0.5f, 0.5f);
                cellRect.anchoredPosition = new Vector2(itemW * 0.5f + i * stride, 0f);
                cellRect.sizeDelta = new Vector2(itemW, itemH);
                var cellImage = cell.GetComponent<Image>();
                cellImage.raycastTarget = true;

                NexusUiFactory.CreateIcon(
                    cell.transform,
                    "Planet",
                    NexusCardVisual.PlanetSprite(index * 3),
                    new Vector2(44f, 36f),
                    new Vector2(100f, 100f),
                    locked ? LockedTint : Color.white);
                NexusUiFactory.CreateText(
                    cell.transform,
                    "Name",
                    name,
                    new Vector2(8f, 150f),
                    new Vector2(itemW - 16f, 36f),
                    13f,
                    locked ? NexusTheme.DimText : NexusTheme.Text,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                if (!string.IsNullOrEmpty(faction))
                {
                    NexusUiFactory.CreateText(
                        cell.transform,
                        "Faction",
                        faction,
                        new Vector2(8f, 190f),
                        new Vector2(itemW - 16f, 24f),
                        11f,
                        locked ? NexusTheme.DimText : NexusTheme.Cyan,
                        TextAlignmentOptions.Center);
                }

                if (!locked)
                {
                    GfUiScreenMotion.UnlockPop(cell.transform);
                    GfUiEffect.ApplySelectedOutline(cellImage, false);
                }
                else
                {
                    GfUiEffect.ApplyGrayscale(cellImage, true);
                    Sprite lockSprite = NexusCardVisual.UiIcon("Lock");
                    if (lockSprite != null)
                    {
                        NexusUiFactory.CreateIcon(
                            cell.transform,
                            "LockIcon",
                            lockSprite,
                            new Vector2(itemW * 0.5f - 16f, 56f),
                            new Vector2(32f, 32f),
                            NexusTheme.Text);
                    }

                    NexusUiFactory.CreateText(
                        cell.transform,
                        "LockLabel",
                        UiText.RegionLocked,
                        new Vector2(8f, 110f),
                        new Vector2(itemW - 16f, 20f),
                        11f,
                        NexusTheme.MutedText,
                        TextAlignmentOptions.Center,
                        FontStyles.Bold);
                }

                var item = cell.AddComponent<BridgeSectorCarouselItem>();
                item.owner = carousel;
                item.onClick = () => openExplore?.Invoke();
            }

            contentRect.sizeDelta = new Vector2(copies * stride + 16f, itemH);
        }

        private static HashSet<string> CollectUnlockedRegionIds()
        {
            var ids = new HashSet<string>();
            try
            {
                foreach (RegionView view in WorldService.GetAllRegionViews())
                {
                    if (view?.Config == null || !view.CanEnter) continue;
                    ids.Add(view.Config.regionId);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BRIDGE] Sector lock state unavailable: {ex.Message}");
                foreach (var config in RegionCatalog.All)
                {
                    if (config != null)
                        ids.Add(config.regionId);
                }
            }

            return ids;
        }

        private void BuildLog(int inLine, int cards, int progress, int power)
        {
            BridgeEventLog.Ensure();
            if (inLine < DeckConstants.SlotsPerDeck)
            {
                BridgeEventLog.UpsertLive("live_fleet", BridgeLogCategory.Combat,
                    "Combat deck incomplete — open Formation to fill slots",
                    "战斗编队未满 — 打开编队补齐席位");
            }
            else
            {
                BridgeEventLog.UpsertLive("live_fleet", BridgeLogCategory.Combat,
                    $"Fleet ready: {inLine}/{DeckConstants.SlotsPerDeck} · roster {cards}",
                    $"编队就绪：{inLine}/{DeckConstants.SlotsPerDeck} · 卡池 {cards}");
            }

            BridgeEventLog.UpsertLive("live_explore", BridgeLogCategory.Explore,
                $"Grid restore {progress}% — open Explore to chart neighbors",
                $"航网恢复 {progress}% — 打开探索标绘邻接节点");
            BridgeEventLog.UpsertLive("live_power", BridgeLogCategory.Combat,
                $"Combat power {power:N0} — compare vs node recommended power",
                $"战力 {power:N0} — 对照节点推荐战力");
            BridgeEventLog.UpsertLive("live_ops", BridgeLogCategory.Production,
                $"Parallel ops {DeckService.CountBusyDecks()}/{DeckService.MaxParallelActions}",
                $"并行行动 {DeckService.CountBusyDecks()}/{DeckService.MaxParallelActions}");

            GameObject log = NexusUiFactory.CreateBox(
                root,
                "Log",
                new Vector2(RightX, ContentTop + 424f),
                new Vector2(678f, 300f),
                NexusTheme.Surface,
                NexusTheme.BorderSoft);
            NexusUiFactory.CreateText(
                log.transform,
                "Heading",
                UiText.EventLog,
                new Vector2(20f, 10f),
                new Vector2(400f, 24f),
                16f,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            DrawLogFilters(log.transform);

            var rows = BridgeEventLog.Query(logFilter);
            if (rows.Count == 0)
            {
                NexusUiFactory.CreateText(
                    log.transform,
                    "Empty",
                    UiText.EventLogEmpty,
                    new Vector2(20f, 86f),
                    new Vector2(638f, 40f),
                    13f,
                    NexusTheme.DimText);
                return;
            }

            int shown = Mathf.Min(rows.Count, 4);
            for (int i = 0; i < shown; i++)
            {
                var entry = rows[i];
                float ly = 82f + i * 50f;
                GameObject row = NexusUiFactory.CreateBox(
                    log.transform,
                    $"LogRow {i}",
                    new Vector2(16f, ly),
                    new Vector2(646f, 46f),
                    NexusTheme.SurfaceRaised,
                    NexusTheme.BorderSoft);
                NexusUiFactory.CreateIcon(
                    row.transform,
                    "Icon",
                    NexusCardVisual.EventSprite((int)entry.Category % 5),
                    new Vector2(10f, 8f),
                    new Vector2(28f, 28f),
                    Color.white);
                var tag = NexusUiFactory.CreateText(
                    row.transform,
                    "Tag",
                    UiText.EventLogFilter(entry.Category),
                    new Vector2(48f, 4f),
                    new Vector2(160f, 16f),
                    10f,
                    CategoryTint(entry.Category),
                    TextAlignmentOptions.Left,
                    FontStyles.Bold);
                tag.textWrappingMode = TextWrappingModes.NoWrap;
                var line = NexusUiFactory.CreateText(
                    row.transform,
                    "Text",
                    UiText.T(entry.En, entry.Zh),
                    new Vector2(48f, 20f),
                    new Vector2(580f, 22f),
                    12f,
                    NexusTheme.Text);
                line.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private void DrawLogFilters(Transform log)
        {
            BridgeLogCategory?[] filters =
            {
                null,
                BridgeLogCategory.Explore,
                BridgeLogCategory.Combat,
                BridgeLogCategory.Production,
                BridgeLogCategory.Trade
            };
            float x = 16f;
            for (int i = 0; i < filters.Length; i++)
            {
                var cat = filters[i];
                bool on = cat == logFilter || (!cat.HasValue && !logFilter.HasValue);
                string label = cat.HasValue ? UiText.EventLogFilter(cat.Value) : UiText.EventLogFilterAll;
                var captured = cat;
                NexusUiFactory.CreateButton(
                    log,
                    "LogFilter " + (cat?.ToString() ?? "All"),
                    label,
                    new Vector2(x, 38f),
                    new Vector2(86f, 36f),
                    () =>
                    {
                        logFilter = captured;
                        Rebuild();
                    },
                    on ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f) : NexusTheme.SurfaceRaised,
                    on ? NexusTheme.Gold : NexusTheme.MutedText,
                    11f);
                x += 92f;
            }
        }

        private static Color CategoryTint(BridgeLogCategory category) => category switch
        {
            BridgeLogCategory.Explore => NexusTheme.Cyan,
            BridgeLogCategory.Combat => NexusTheme.Gold,
            BridgeLogCategory.Production => NexusTheme.Green,
            BridgeLogCategory.Trade => NexusTheme.Purple,
            _ => NexusTheme.MutedText
        };

        private static void ClearDynamicChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }
}
