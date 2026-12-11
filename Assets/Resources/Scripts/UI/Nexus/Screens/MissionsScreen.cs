using System.Collections.Generic;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.ChapterQuest;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Unlock;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>P1 U1 missions board bound exclusively to <see cref="IQuestBoard"/> (§5.1 / §5.2).</summary>
    internal sealed class MissionsScreen
    {
        /// <summary>Bridge / deep-link: open this category on the next Build/Rebuild.</summary>
        public static QuestCategory? PendingCategory;

        private const float RewardRowHeight = 28f;

        private static QuestCategory? sessionTab;
        private static bool claimedExpanded;

        private readonly Transform root;
        private readonly System.Action<AppScreen> navigate;
        private QuestCategory selectedTab = QuestCategory.Main;
        private int selectedChapter;
        private int activeChapter = 1;
        private List<int> visibleChapters = new List<int> { 1 };
        private bool quietBoard;

        private MissionsScreen(Transform root, System.Action<AppScreen> navigate)
        {
            this.root = root;
            this.navigate = navigate;
        }

        public GameObject Root => root.gameObject;

        public static MissionsScreen Build(Transform parent, System.Action<AppScreen> navigate)
        {
            var panel = NexusUiFactory.CreatePanel(
                parent, "Missions Screen", NexusTheme.Background,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var screen = new MissionsScreen(panel.transform, navigate);
            screen.Rebuild();
            QuestBoardUi.Bind(panel, () =>
            {
                if (screen.quietBoard || !screen.Root.activeInHierarchy)
                    return;
                screen.Rebuild();
            });
            return screen;
        }

        public void OpenCategory(QuestCategory category)
        {
            selectedTab = category;
            sessionTab = category;
            PendingCategory = null;
            Rebuild();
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
            // QuestBoardBinder lives on the root GameObject (not a child).
            for (int i = root.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.GetChild(i).gameObject);

            if (DataUtil.Instance != null)
            {
                DeckService.EnsureLoaded(DataUtil.Instance, CardListManager.Instance?.cardEntities);
                WorldService.EnsureLoaded(DataUtil.Instance);
                QuestService.EnsureLoaded(DataUtil.Instance);
                FeatureUnlockService.EnsureLoaded(DataUtil.Instance);
            }

            var board = QuestBoardUi.Resolve();

            if (PendingCategory.HasValue)
            {
                selectedTab = PendingCategory.Value;
                sessionTab = selectedTab;
                PendingCategory = null;
            }
            else if (sessionTab.HasValue && QuestBoardUi.IsCategoryTabVisible(board, sessionTab.Value))
            {
                selectedTab = sessionTab.Value;
            }
            else
            {
                selectedTab = QuestBoardUi.DefaultTab(board);
                sessionTab = selectedTab;
            }

            if (!QuestBoardUi.IsCategoryTabVisible(board, selectedTab))
            {
                selectedTab = QuestBoardUi.DefaultTab(board);
                sessionTab = selectedTab;
            }

            RefreshChapters(board);
            if (!root.gameObject.activeInHierarchy)
                GfUiScreenMotion.PlayPanelEnter(root);

            NexusUiFactory.CreateText(
                root, "Title", UiText.MissionsTitle,
                new Vector2(NexusTheme.SpacePagePad, NexusTheme.SpaceLg), new Vector2(640f, 32f),
                NexusTheme.FontPageTitle, NexusTheme.Gold,
                TextAlignmentOptions.Left, FontStyles.Bold);

            NexusUiFactory.CreateText(
                root, "Hint", UiText.MissionsOnboardingHint,
                new Vector2(NexusTheme.SpacePagePad, 48f), new Vector2(1200f, 24f),
                NexusTheme.FontBodySmall, NexusTheme.MutedText);
            var unlockedNpcs = new System.Collections.Generic.List<string>();
            foreach (var npc in Assets.Resources.Scripts.Economy.EquipmentV2Service.UnlockedNpcIds())
                unlockedNpcs.Add(UiText.T(npc, npc));
            if (unlockedNpcs.Count > 0)
                NexusUiFactory.CreateText(
                    root, "EquipmentNpcs", UiText.EquipmentNpcSummary(string.Join(", ", unlockedNpcs)),
                    new Vector2(900f, 48f), new Vector2(760f, 24f), 12f, NexusTheme.Cyan,
                    TextAlignmentOptions.Right);

            // Clear unseen for the opened tab before drawing dots (§5.1).
            board.MarkCategorySeen(selectedTab);

            float tabX = 28f;
            foreach (var cat in QuestBoardUi.Categories)
            {
                if (!QuestBoardUi.IsCategoryTabVisible(board, cat))
                    continue;
                var view = board.GetCategory(cat);
                bool selected = cat == selectedTab;
                var captured = cat;
                var tab = NexusUiFactory.CreateButton(
                    root, "Tab_" + cat, QuestBoardUi.CategoryLabel(cat),
                    new Vector2(tabX, 84f), new Vector2(148f, 36f),
                    () =>
                    {
                        if (captured == QuestCategory.Main)
                            selectedChapter = 0;
                        selectedTab = captured;
                        sessionTab = captured;
                        Rebuild();
                    },
                    selected
                        ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.28f)
                        : NexusTheme.SurfaceRaised,
                    selected ? NexusTheme.Gold : NexusTheme.MutedText,
                    13f);
                if (selected)
                    tab.GetComponent<Image>().color = NexusTheme.WithAlpha(NexusTheme.Gold, 0.28f);
                if (view != null && view.RedDot)
                    DrawRedDot(tab.transform, new Vector2(136f, 28f));
                tabX += 156f;
            }

            bool showChapters = selectedTab == QuestCategory.Main && visibleChapters.Count > 1;
            if (showChapters)
                DrawChapterStrip(board);

            var catView = board.GetCategory(selectedTab);
            var cards = FilterCards(catView, selectedTab);
            var claimed = catView?.Claimed ?? (IReadOnlyList<QuestCardView>)System.Array.Empty<QuestCardView>();
            int queued = catView?.Queued ?? 0;

            float listTop = showChapters ? 162f : 156f;
            const float listBottomPad = 96f;
            var listParent = CreateQuestListScroll(root, listTop, listBottomPad);
            float y = 0f;

            if (cards.Count == 0 && claimed.Count == 0 && queued == 0)
            {
                NexusUiFactory.CreateText(
                    listParent, "EmptyTab", UiText.MissionsTabEmpty(QuestBoardUi.CategoryLabel(selectedTab)),
                    new Vector2(0f, y), new Vector2(900f, 48f), 14f, NexusTheme.MutedText);
                y += 56f;
            }
            else
            {
                foreach (var card in cards)
                    DrawCard(listParent, board, card, ref y);

                if (queued > 0)
                {
                    NexusUiFactory.CreateText(
                        listParent, "QueuedHint", UiText.QuestQueuedHint(queued),
                        new Vector2(0f, y), new Vector2(1200f, 28f), 12f, NexusTheme.MutedText);
                    y += 36f;
                }

                if (claimed.Count > 0)
                    DrawClaimedSection(listParent, claimed, ref y);
            }

            var contentRect = listParent as RectTransform;
            if (contentRect != null)
                contentRect.sizeDelta = new Vector2(0f, Mathf.Max(y + 24f, 80f));
        }

        private List<QuestCardView> FilterCards(QuestCategoryView catView, QuestCategory tab)
        {
            var list = new List<QuestCardView>();
            if (catView?.Cards == null)
                return list;
            foreach (var card in catView.Cards)
            {
                if (card == null || card.Lifecycle == QuestLifecycle.Hidden)
                    continue;
                if (tab == QuestCategory.Main && visibleChapters.Count > 1)
                {
                    int ch = ChapterOf(card);
                    if (ch > 0 && ch != activeChapter)
                        continue;
                }
                list.Add(card);
            }
            return list;
        }

        private void RefreshChapters(IQuestBoard board)
        {
            visibleChapters = new List<int>();
            var seen = new HashSet<int>();
            var main = board.GetCategory(QuestCategory.Main);
            if (main?.Cards != null)
            {
                foreach (var card in main.Cards)
                {
                    int ch = ChapterOf(card);
                    if (ch >= 1 && ch <= 6 && seen.Add(ch))
                        visibleChapters.Add(ch);
                }
            }
            if (main?.Claimed != null)
            {
                foreach (var card in main.Claimed)
                {
                    int ch = ChapterOf(card);
                    if (ch >= 1 && ch <= 6 && seen.Add(ch))
                        visibleChapters.Add(ch);
                }
            }
            visibleChapters.Sort();
            if (visibleChapters.Count == 0)
                visibleChapters.Add(1);

            int current = visibleChapters[visibleChapters.Count - 1];
            if (main?.Cards != null)
            {
                foreach (var card in main.Cards)
                {
                    if (card.Lifecycle == QuestLifecycle.Active || card.Lifecycle == QuestLifecycle.Completable)
                    {
                        int ch = ChapterOf(card);
                        if (ch >= 1)
                        {
                            current = ch;
                            break;
                        }
                    }
                }
            }

            if (selectedChapter > 0 && visibleChapters.Contains(selectedChapter))
                activeChapter = selectedChapter;
            else
                activeChapter = current;
        }

        private static int ChapterOf(QuestCardView card)
        {
            if (card == null)
                return 0;
            if (QuestService.UseV2 && QuestServiceV2.IsLoaded)
            {
                var def = QuestBoardRules.FindDef(QuestServiceV2.Catalog, card.Id);
                if (def != null && def.chapter > 0)
                    return def.chapter;
            }
            // Fake / missing: treat Main as chapter 1.
            return card.Category == QuestCategory.Main ? 1 : 0;
        }

        private void DrawChapterStrip(IQuestBoard board)
        {
            const float chipY = 126f;
            const float chipW = 124f;
            const float chipH = 28f;
            float chipX = 28f;
            var main = board.GetCategory(QuestCategory.Main);
            foreach (int chapter in visibleChapters)
            {
                int captured = chapter;
                bool selected = captured == activeChapter;
                int done = 0, total = 0;
                bool hasClaim = false;
                if (main?.Cards != null)
                {
                    foreach (var card in main.Cards)
                    {
                        if (ChapterOf(card) != chapter) continue;
                        total++;
                        if (card.CanClaim) hasClaim = true;
                    }
                }
                if (main?.Claimed != null)
                {
                    foreach (var card in main.Claimed)
                    {
                        if (ChapterOf(card) != chapter) continue;
                        total++;
                        done++;
                    }
                }
                var chip = NexusUiFactory.CreateButton(
                    root, "Chapter_" + captured,
                    UiText.QuestChapterChip(UiText.QuestChapterShort(captured), done, total),
                    new Vector2(chipX, chipY), new Vector2(chipW, chipH),
                    () =>
                    {
                        selectedChapter = captured;
                        Rebuild();
                    },
                    selected
                        ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.28f)
                        : hasClaim
                            ? NexusTheme.WithAlpha(NexusTheme.Green, 0.18f)
                            : NexusTheme.SurfaceRaised,
                    selected ? NexusTheme.Gold : hasClaim ? NexusTheme.Green : NexusTheme.MutedText,
                    12f);
                if (selected)
                    chip.GetComponent<Image>().color = NexusTheme.WithAlpha(NexusTheme.Gold, 0.28f);
                chipX += chipW + 8f;
            }
        }

        private void DrawClaimedSection(Transform listParent, IReadOnlyList<QuestCardView> claimed, ref float y)
        {
            int n = claimed.Count;
            var header = NexusUiFactory.CreateButton(
                listParent, "ClaimedHeader", UiText.QuestClaimedSection(n),
                new Vector2(0f, y), new Vector2(360f, 32f),
                () =>
                {
                    claimedExpanded = !claimedExpanded;
                    Rebuild();
                },
                NexusTheme.SurfaceRaised, NexusTheme.MutedText, 12f);
            y += 40f;
            if (!claimedExpanded)
                return;
            foreach (var card in claimed)
            {
                if (card == null || card.Repeatable)
                    continue;
                DrawCard(listParent, QuestBoardUi.Resolve(), card, ref y, readOnly: true);
            }
        }

        private void DrawCard(Transform listParent, IQuestBoard board, QuestCardView card, ref float y, bool readOnly = false)
        {
            if (card == null) return;
            const float rowWidth = 1480f;
            int progressCount = card.Lifecycle != QuestLifecycle.Available && card.Progress != null
                ? card.Progress.Count : 0;
            bool hasRewards = QuestRewardDisplayRules.Build(card.Rewards).Count > 0;
            float height = progressCount > 1 ? Mathf.Max(96f, 72f + progressCount * 18f) : 96f;
            if (hasRewards)
                height += RewardRowHeight;
            bool highlighted = card.Lifecycle == QuestLifecycle.Completable;
            Color bodyText = highlighted ? NexusTheme.QuestHighlightText : NexusTheme.QuestCardBodyText;
            Color border = NexusTheme.BorderSoft;
            Color bg = NexusTheme.SurfaceRaised;
            switch (card.Lifecycle)
            {
                case QuestLifecycle.Completable:
                    border = NexusTheme.Gold;
                    bg = NexusTheme.QuestHighlightPlate;
                    break;
                case QuestLifecycle.Active:
                    border = NexusTheme.Cyan;
                    bg = NexusTheme.WithAlpha(NexusTheme.Cyan, 0.12f);
                    break;
                case QuestLifecycle.Claimed:
                    bg = NexusTheme.WithAlpha(NexusTheme.Surface, 0.55f);
                    break;
            }

            var row = NexusUiFactory.CreateBox(
                listParent, "Card_" + card.Id,
                new Vector2(0f, y), new Vector2(rowWidth, height),
                bg, border);
            int staggerIndex = Mathf.Max(0, Mathf.RoundToInt(y / 100f));
            var rowRt = row.GetComponent<RectTransform>();
            var rowGroup = row.GetComponent<CanvasGroup>() ?? row.AddComponent<CanvasGroup>();
            GfUiFeedback.ListItemEnter(rowRt, staggerIndex, rowGroup);
            if (card.Lifecycle == QuestLifecycle.Completable)
                GfUiFeedback.FlashGraphic(row.GetComponent<Image>(), UiFeedbackRules.Kind.QuestComplete);
            if (card.Lifecycle == QuestLifecycle.Claimed)
                rowGroup.alpha = 0.72f;

            string title = $"{card.DisplayId}  {card.Title}";
            NexusUiFactory.CreateText(
                listParent, "Title_" + card.Id, title,
                new Vector2(16f, y + 8f), new Vector2(760f, 24f), NexusTheme.FontSection, NexusTheme.Text,
                TextAlignmentOptions.Left, FontStyles.Bold);

            if (card.IsNew && card.Lifecycle == QuestLifecycle.Available)
            {
                NexusUiFactory.CreateText(
                    listParent, "New_" + card.Id, UiText.QuestNewBadge,
                    new Vector2(16f, y - 2f), new Vector2(48f, 18f), 11f, NexusTheme.Gold,
                    TextAlignmentOptions.Left, FontStyles.Bold);
            }

            if (card.Repeatable)
            {
                NexusUiFactory.CreateText(
                    listParent, "Rep_" + card.Id, UiText.QuestRepeatable(Mathf.Max(1, card.ClaimCount + 1)),
                    new Vector2(1100f, y + 8f), new Vector2(280f, 20f), 11f, NexusTheme.Cyan,
                    TextAlignmentOptions.Right);
            }

            if (card.Lifecycle == QuestLifecycle.Available)
            {
                NexusUiFactory.CreateText(
                    listParent, "Sum_" + card.Id, card.Summary ?? "",
                    new Vector2(16f, y + 36f), new Vector2(900f, 28f), NexusTheme.FontBodySmall, bodyText);
            }
            else
            {
                QuestBoardUi.DrawProgressRows(
                    listParent, card,
                    new Vector2(16f, y + 36f), 900f,
                    NexusTheme.FontBodySmall, bodyText);
            }

            if (hasRewards)
            {
                float rewardTop = y + 36f + Mathf.Max(28f, Mathf.Max(1, progressCount) * 18f) + 6f;
                QuestBoardUi.DrawRewardRow(
                    listParent, card, new Vector2(16f, rewardTop), 880f,
                    NexusTheme.FontBodySmall, highlighted ? NexusTheme.QuestHighlightText : NexusTheme.DimText,
                    NexusTheme.Gold, "Rw_" + card.Id + "_");
            }

            if (!readOnly)
                DrawCardActions(listParent, board, card, y, height, highlighted);

            y += height + 10f;
        }

        private void DrawCardActions(
            Transform listParent, IQuestBoard board, QuestCardView card, float y, float height, bool highlighted)
        {
            float btnY = y + Mathf.Max(52f, height - 44f);
            float x = 920f;

            // Track (§5.2: greyed on Available with hint).
            bool available = card.Lifecycle == QuestLifecycle.Available;
            bool canTrackUi = !available && card.CanTrack;
            var trackLabel = card.IsTracked ? UiText.QuestUntrack : UiText.QuestTrack;
            var trackBtn = NexusUiFactory.CreateRoleButton(
                listParent, "Track_" + card.Id, trackLabel,
                new Vector2(x, btnY), new Vector2(140f, NexusTheme.ButtonHeightSm),
                () =>
                {
                    if (available)
                    {
                        NexusSnackbar.Show(UiText.QuestTrackAfterAccept);
                        return;
                    }
                    var r = board.SetTracked(card.Id, !card.IsTracked);
                    if (!r.Success)
                        NexusSnackbar.Show(QuestBoardUiRules.TrackFailureText(r, UiText.QuestTrackFull));
                    Rebuild();
                },
                canTrackUi || available
                    ? (card.IsTracked
                        ? (highlighted ? NexusButtonRole.SecondarySolid : NexusButtonRole.Secondary)
                        : NexusButtonRole.Confirm)
                    : NexusButtonRole.Disabled,
                NexusTheme.FontButtonSmall);
            trackBtn.interactable = canTrackUi || available;
            if (available)
                trackBtn.interactable = true; // shows hint snackbar
            x += 148f;

            if (card.Lifecycle == QuestLifecycle.Available && card.CanAccept)
            {
                NexusUiFactory.CreateRoleButton(
                    listParent, "Accept_" + card.Id, UiText.QuestAccept,
                    new Vector2(x, btnY), new Vector2(140f, NexusTheme.ButtonHeightSm),
                    () =>
                    {
                        board.TryAccept(card.Id);
                        Rebuild();
                    },
                    NexusButtonRole.Primary, NexusTheme.FontButtonSmall);
                return;
            }

            if (card.Lifecycle == QuestLifecycle.Completable)
            {
                bool turnInOk = TurnInSatisfied(card, out string turnInNote);
                bool canClaim = card.CanClaim && turnInOk;
                var claim = NexusUiFactory.CreateRoleButton(
                    listParent, "Claim_" + card.Id, UiText.QuestClaim,
                    new Vector2(x, btnY), new Vector2(140f, NexusTheme.ButtonHeightSm),
                    () =>
                    {
                        if (!canClaim) return;
                        var r = board.TryClaim(card.Id);
                        QuestBoardUi.ShowClaimFeedback(r, card);
                        Rebuild();
                    },
                    canClaim ? NexusButtonRole.Primary : NexusButtonRole.Disabled,
                    NexusTheme.FontButtonSmall);
                claim.interactable = canClaim;
                if (!string.IsNullOrEmpty(turnInNote))
                {
                    NexusUiFactory.CreateText(
                        listParent, "TurnIn_" + card.Id, turnInNote,
                        new Vector2(x, btnY - 22f), new Vector2(360f, 20f), 11f, NexusTheme.Red);
                }
                return;
            }

            if (card.Lifecycle == QuestLifecycle.Active)
            {
                string label = QuestBoardUi.PrimaryActionLabel(card);
                NexusUiFactory.CreateRoleButton(
                    listParent, "Go_" + card.Id, label,
                    new Vector2(x, btnY), new Vector2(160f, NexusTheme.ButtonHeightSm),
                    () => RunPrimaryAction(card),
                    NexusButtonRole.Secondary, NexusTheme.FontButtonSmall);
            }
        }

        private void RunPrimaryAction(QuestCardView card) =>
            QuestBoardUi.GoToQuest(card, navigate);

        private static bool TurnInSatisfied(QuestCardView card, out string note)
        {
            note = "";
            if (card?.TurnIn == null || card.TurnIn.Count == 0)
                return true;
            foreach (var need in card.TurnIn)
            {
                if (need == null || string.IsNullOrEmpty(need.itemDefId) || need.quantity <= 0)
                    continue;
                int held = QuestRules.CountItem(need.itemDefId);
                if (held >= need.quantity)
                    continue;
                var def = ItemCatalog.Get(need.itemDefId);
                string name = UiText.ItemName(def);
                if (string.IsNullOrEmpty(name))
                    name = need.itemDefId;
                note = UiText.QuestTurnInShort(name, need.quantity, held);
                return false;
            }
            return true;
        }

        private static void DrawRedDot(Transform parent, Vector2 pos)
        {
            var go = new GameObject("RedDot", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(10f, 10f);
            go.GetComponent<Image>().color = NexusTheme.Red;
            go.GetComponent<Image>().raycastTarget = false;
        }

        private static Transform CreateQuestListScroll(Transform parent, float top, float bottomPad)
        {
            var host = new GameObject("QuestListHost", typeof(RectTransform));
            host.transform.SetParent(parent, false);
            var hostRect = host.GetComponent<RectTransform>();
            hostRect.anchorMin = Vector2.zero;
            hostRect.anchorMax = Vector2.one;
            hostRect.offsetMin = new Vector2(NexusTheme.SpacePagePad, bottomPad);
            hostRect.offsetMax = new Vector2(-NexusTheme.SpacePagePad, -top);

            var viewport = new GameObject(
                "QuestListScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewport.transform.SetParent(host.transform, false);
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = new Vector2(-18f, 0f);
            var image = viewport.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.01f);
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
            scroll.scrollSensitivity = 36f;

            var track = new GameObject("QuestListScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            track.transform.SetParent(host.transform, false);
            var trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(1f, 0f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(1f, 1f);
            trackRect.offsetMin = new Vector2(-14f, 0f);
            trackRect.offsetMax = Vector2.zero;
            var trackImage = track.GetComponent<Image>();
            trackImage.color = NexusTheme.WithAlpha(NexusTheme.BorderSoft, 0.45f);
            trackImage.raycastTarget = true;

            var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
            slidingArea.transform.SetParent(track.transform, false);
            var slidingRect = slidingArea.GetComponent<RectTransform>();
            slidingRect.anchorMin = Vector2.zero;
            slidingRect.anchorMax = Vector2.one;
            slidingRect.offsetMin = new Vector2(1f, 4f);
            slidingRect.offsetMax = new Vector2(-1f, -4f);

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(slidingArea.transform, false);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            handle.GetComponent<Image>().color = NexusTheme.WithAlpha(NexusTheme.Gold, 0.55f);

            var scrollbar = track.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content.transform;
        }
    }
}
