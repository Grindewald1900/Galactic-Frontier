using System.Collections.Generic;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Market;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>Missions board for the unified MVP quest catalog (doc 25).</summary>
    internal sealed class MissionsScreen
    {
        private static readonly QuestType[] Tabs =
        {
            QuestType.Story,
            QuestType.Onboarding,
            QuestType.Expedition,
            QuestType.Ship,
            QuestType.Loop
        };

        private readonly Transform root;
        private readonly System.Action<AppScreen> navigate;
        private QuestType selectedTab = QuestType.Story;
        /// <summary>Story chapter page the player picked; 0 = follow the current story quest.</summary>
        private int selectedChapter;
        private int activeChapter = QuestChapterRules.FirstChapter;
        private List<int> visibleChapters = new List<int> { QuestChapterRules.FirstChapter };
        private List<QuestView> storyViews = new List<QuestView>();
        private string statusMessage = "";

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
            return screen;
        }

        public void Rebuild()
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.GetChild(i).gameObject);

            if (DataUtil.Instance != null)
            {
                DeckService.EnsureLoaded(DataUtil.Instance, CardListManager.Instance?.cardEntities);
                WorldService.EnsureLoaded(DataUtil.Instance);
                QuestService.EnsureLoaded(DataUtil.Instance);
            }

            RefreshChapters();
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

            float tabX = 28f;
            foreach (var type in Tabs)
            {
                var captured = type;
                bool selected = captured == selectedTab;
                var tab = NexusUiFactory.CreateButton(
                    root, "Tab_" + captured, TabLabel(captured),
                    new Vector2(tabX, 84f), new Vector2(168f, 36f),
                    () =>
                    {
                        if (captured == QuestType.Story)
                            selectedChapter = 0;
                        selectedTab = captured;
                        statusMessage = "";
                        Rebuild();
                    },
                    selected
                        ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.28f)
                        : NexusTheme.SurfaceRaised,
                    selected ? NexusTheme.Gold : NexusTheme.MutedText,
                    13f);
                tabX += 176f;
                if (selected)
                    tab.GetComponent<Image>().color = NexusTheme.WithAlpha(NexusTheme.Gold, 0.28f);
            }

            bool showChapters = selectedTab == QuestType.Story && visibleChapters.Count > 1;
            if (showChapters)
                DrawChapterStrip();

            var visible = VisibleInTab(selectedTab);
            int claimable = 0;
            foreach (var view in visible)
            {
                if (view != null && view.CanClaim)
                    claimable++;
            }

            var claimAll = NexusUiFactory.CreateButton(
                root, "ClaimTab", UiText.MissionsClaimTab,
                new Vector2(1180f, 84f), new Vector2(280f, 36f),
                ClaimCurrentTab,
                claimable > 0
                    ? NexusTheme.WithAlpha(NexusTheme.Green, 0.22f)
                    : NexusTheme.WithAlpha(NexusTheme.Surface, 0.65f),
                claimable > 0 ? NexusTheme.Green : NexusTheme.DimText,
                13f);
            claimAll.interactable = claimable > 0;

            NexusUiFactory.CreateText(
                root, "ClaimHint",
                claimable > 0
                    ? UiText.MissionsClaimTabCount(claimable)
                    : UiText.MissionsClaimTabEmpty,
                new Vector2(1180f, 122f), new Vector2(320f, 20f), 11f,
                claimable > 0 ? NexusTheme.Green : NexusTheme.DimText,
                TextAlignmentOptions.Right);

            // Fixed chrome ends ~150; clear footer / F-key strip so the last row is fully visible.
            float listTop = showChapters ? 162f : 156f;
            const float listBottomPad = 96f;
            var listParent = CreateQuestListScroll(root, listTop, listBottomPad);
            float y = 0f;
            if (visible.Count == 0)
            {
                NexusUiFactory.CreateText(
                    listParent, "EmptyTab", UiText.MissionsTabEmpty(TabLabel(selectedTab)),
                    new Vector2(0f, y), new Vector2(900f, 48f), 14f, NexusTheme.MutedText);
                y += 56f;
            }
            else
            {
                foreach (var view in visible)
                    DrawRow(listParent, view, ref y);
            }

            var contentRect = listParent as RectTransform;
            if (contentRect != null)
                contentRect.sizeDelta = new Vector2(0f, Mathf.Max(y + 24f, 80f));

            if (!string.IsNullOrEmpty(statusMessage))
            {
                var status = NexusUiFactory.CreateText(
                    root, "Status", statusMessage,
                    new Vector2(28f, 12f), new Vector2(1400f, 28f), 12f, NexusTheme.Cyan);
                var statusRect = status.rectTransform;
                statusRect.anchorMin = new Vector2(0f, 0f);
                statusRect.anchorMax = new Vector2(0f, 0f);
                statusRect.pivot = new Vector2(0f, 0f);
                statusRect.anchoredPosition = new Vector2(28f, 12f);
            }
        }

        /// <summary>
        /// ScrollRect + vertical scrollbar so long story lists (e.g. CH-09) remain reachable
        /// at default Game view heights (~900). Mouse wheel uses ScrollRect.scrollSensitivity.
        /// </summary>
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

        private void ClaimCurrentTab()
        {
            var ids = new List<string>();
            foreach (var view in VisibleInTab(selectedTab))
            {
                if (view?.Def != null && view.CanClaim)
                    ids.Add(view.Def.questId);
            }

            if (ids.Count == 0)
            {
                statusMessage = UiText.MissionsClaimTabEmpty;
                Rebuild();
                return;
            }

            int before = CurrencyService.Credits;
            int claimed = 0;
            foreach (var id in ids)
            {
                var result = QuestService.TryClaim(id);
                if (result.Success)
                    claimed++;
            }

            int delta = CurrencyService.Credits - before;
            statusMessage = claimed > 0
                ? UiText.MissionsClaimTabResult(claimed, delta)
                : UiText.MissionsClaimTabEmpty;
            Rebuild();
        }

        /// <summary>
        /// Story quests span chapters 1–6 (QuestDef.chapterGroup). Resolve which chapter page
        /// the Story tab shows so mid-game steps never sit under the chapter 1 label.
        /// </summary>
        private void RefreshChapters()
        {
            storyViews = QuestService.GetViews(QuestType.Story);
            visibleChapters = QuestChapterRules.VisibleChapters(storyViews);
            int current = QuestChapterRules.CurrentChapter(storyViews);
            activeChapter = QuestChapterRules.ResolveSelected(selectedChapter, visibleChapters, current);
        }

        /// <summary>Chapter chips under the tab row; only shown once a second chapter is reachable.</summary>
        private void DrawChapterStrip()
        {
            const float chipY = 126f;
            const float chipW = 124f;
            const float chipH = 28f;
            float chipX = 28f;
            foreach (int chapter in visibleChapters)
            {
                int captured = chapter;
                bool selected = captured == activeChapter;
                bool hasClaim = QuestChapterRules.HasClaimable(storyViews, captured);
                QuestChapterRules.Progress(storyViews, captured, out int done, out int total);
                var chip = NexusUiFactory.CreateButton(
                    root, "Chapter_" + captured,
                    UiText.QuestChapterChip(UiText.QuestChapterShort(captured), done, total),
                    new Vector2(chipX, chipY), new Vector2(chipW, chipH),
                    () =>
                    {
                        selectedChapter = captured;
                        statusMessage = "";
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

        private List<QuestView> VisibleInTab(QuestType type)
        {
            if (type == QuestType.Story)
                return QuestChapterRules.InChapter(storyViews, activeChapter);

            var list = new List<QuestView>();
            foreach (var view in QuestService.GetViews(type))
            {
                if (view?.Def == null) continue;
                if (view.Status == QuestStatus.Locked) continue;
                list.Add(view);
            }

            return list;
        }

        private string TabLabel(QuestType type) => type switch
        {
            QuestType.Story => UiText.QuestChapterTitleFor(activeChapter),
            QuestType.Onboarding => UiText.QuestOnboardingTitle,
            QuestType.Expedition => UiText.QuestExpeditionTitle,
            QuestType.Ship => UiText.QuestShipTitle,
            QuestType.Loop => UiText.QuestLoopTitle,
            _ => type.ToString()
        };

        private void DrawRow(Transform listParent, QuestView view, ref float y)
        {
            if (view?.Def == null) return;
            var def = view.Def;
            var title = UiText.T(def.titleEn, def.titleZh);
            var statusLabel = view.Status switch
            {
                QuestStatus.Claimed => UiText.MissionsStatusDone,
                QuestStatus.Ready => UiText.QuestStepReady,
                QuestStatus.Active => def.type == QuestType.Loop && view.LoopTarget > 0
                    ? UiText.QuestLoopProgress(view.LoopCount, view.LoopTarget)
                    : UiText.MissionsStatusActive,
                _ => UiText.MissionsStatusLocked
            };
            var bg = view.Status == QuestStatus.Ready
                ? NexusTheme.WithAlpha(NexusTheme.Green, 0.16f)
                : view.Status == QuestStatus.Active
                    ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.16f)
                    : NexusTheme.SurfaceRaised;

            // Content is inset by page pad already; rows span the scroll viewport width.
            const float rowWidth = 1480f;
            var row = NexusUiFactory.CreateBox(
                listParent, "Step " + def.questId,
                new Vector2(0f, y), new Vector2(rowWidth, 78f),
                bg, NexusTheme.BorderSoft);
            int staggerIndex = Mathf.Max(0, Mathf.RoundToInt(y / 82f));
            var rowRt = row.GetComponent<RectTransform>();
            var rowGroup = row.GetComponent<CanvasGroup>() ?? row.AddComponent<CanvasGroup>();
            GfUiFeedback.ListItemEnter(rowRt, staggerIndex, rowGroup);
            if (view.Status == QuestStatus.Ready)
                GfUiFeedback.FlashGraphic(row.GetComponent<Image>(), Economy.Domain.UiFeedbackRules.Kind.QuestComplete);

            var typeIcon = PlaceholderIcons.QuestTypeIcon(def.type);
            NexusUiFactory.CreateIcon(
                listParent, "TypeIcon " + def.questId, typeIcon,
                new Vector2(12f, y + 18f), new Vector2(NexusTheme.IconSm + 8f, NexusTheme.IconSm + 8f),
                Color.white);

            NexusUiFactory.CreateText(
                listParent, "Title " + def.questId,
                $"{def.displayId}  {title}  ·  {statusLabel}",
                new Vector2(56f, y + 8f), new Vector2(860f, 24f), NexusTheme.FontSection, NexusTheme.Text,
                TextAlignmentOptions.Left, FontStyles.Bold);

            NexusUiFactory.CreateText(
                listParent, "Hint " + def.questId,
                QuestService.LocalizedHint(def),
                new Vector2(56f, y + 36f), new Vector2(940f, 28f), NexusTheme.FontBodySmall, NexusTheme.MutedText);

            bool claimed = view.Status == QuestStatus.Claimed;
            if (!claimed && (view.Status == QuestStatus.Active || view.Status == QuestStatus.Ready)
                && !string.IsNullOrEmpty(def.targetScreen))
            {
                var target = MapTarget(QuestService.TargetScreen(def));
                NexusUiFactory.CreateRoleButton(
                    listParent, "Go " + def.questId, UiText.MissionsGo,
                    new Vector2(1052f, y + 20f), new Vector2(140f, NexusTheme.ButtonHeight),
                    () => navigate?.Invoke(target),
                    NexusButtonRole.Secondary, NexusTheme.FontButtonSmall);
            }

            if (view.CanClaim)
            {
                NexusUiFactory.CreateRoleButton(
                    listParent, "Claim " + def.questId, UiText.MissionsClaim,
                    new Vector2(1212f, y + 20f), new Vector2(160f, NexusTheme.ButtonHeight),
                    () =>
                    {
                        var r = QuestService.TryClaim(def.questId);
                        statusMessage = r.Success
                            ? UiText.MissionsClaimed(title)
                            : r.Message;
                        Rebuild();
                    },
                    NexusButtonRole.Primary, NexusTheme.FontButtonSmall);
            }

            y += 86f;
        }

        private static AppScreen MapTarget(string targetScreen) =>
            targetScreen switch
            {
                "Formation" => AppScreen.Formation,
                "Battle" => AppScreen.Battle,
                "Recruit" => AppScreen.Recruit,
                "Crafting" => AppScreen.Crafting,
                "Market" => AppScreen.Market,
                "Ship" => AppScreen.Ship,
                "Inventory" => AppScreen.Inventory,
                _ => AppScreen.Bridge
            };
    }
}
