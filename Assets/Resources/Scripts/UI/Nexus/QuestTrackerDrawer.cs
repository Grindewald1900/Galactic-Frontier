using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.ChapterQuest;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>Right-edge quest tracker (doc 25 §10): story / expedition-or-ship / onboarding / loops.</summary>
    internal sealed class QuestTrackerDrawer
    {
        private Transform host;
        private RectTransform panel;
        private Transform content;
        private bool open;
        private System.Action<AppScreen> navigate;

        public bool IsOpen => open;

        public void Attach(Transform chromeRoot, System.Action<AppScreen> navigate)
        {
            this.navigate = navigate;
            host = chromeRoot;
            BuildShell();
            SetOpen(false);
        }

        public void Toggle() => SetOpen(!open);

        public void SetOpen(bool value)
        {
            open = value;
            if (panel != null)
                panel.gameObject.SetActive(open);
            if (open)
                Rebuild();
        }

        public void Rebuild()
        {
            if (content == null) return;
            for (int i = content.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(content.GetChild(i).gameObject);

            if (DataUtil.Instance != null)
            {
                DeckService.EnsureLoaded(DataUtil.Instance, CardListManager.Instance?.cardEntities);
                WorldService.EnsureLoaded(DataUtil.Instance);
                QuestService.EnsureLoaded(DataUtil.Instance);
            }

            float y = 8f;
            NexusUiFactory.CreateText(
                content, "Title", UiText.QuestTrackerTitle,
                new Vector2(12f, y), new Vector2(320f, 24f), 14f, NexusTheme.Gold,
                TextAlignmentOptions.Left, FontStyles.Bold);
            y += 32f;

            var views = QuestService.GetTrackerViews();
            if (views.Count == 0)
            {
                NexusUiFactory.CreateText(
                    content, "Empty", UiText.QuestTrackerExplore,
                    new Vector2(12f, y), new Vector2(320f, 48f), 11f, NexusTheme.MutedText);
                y += 56f;
            }
            else
            {
                QuestType? lastType = null;
                foreach (var view in views)
                {
                    if (view?.Def == null) continue;
                    if (lastType != view.Def.type)
                    {
                        string head = LayerTitle(view.Def.type);
                        NexusUiFactory.CreateText(
                            content, "Head_" + view.Def.type, head,
                            new Vector2(12f, y), new Vector2(320f, 18f), 11f, LayerColor(view.Def.type),
                            TextAlignmentOptions.Left, FontStyles.Bold);
                        y += 22f;
                        lastType = view.Def.type;
                    }

                    DrawQuest(view, ref y);
                    if (view.Def.type == QuestType.Story)
                        DrawAbsorbedOnboarding(ref y);
                    if (view.Def.type == QuestType.Expedition)
                        DrawExpeditionProgress(view, ref y);
                }
            }

            panel.sizeDelta = new Vector2(360f, Mathf.Min(720f, y + 16f));
        }

        private void DrawQuest(QuestView view, ref float y)
        {
            bool ready = view.Status == QuestStatus.Ready;
            bool active = view.Status == QuestStatus.Active || ready;
            bool claimable = view.CanClaim;
            bool showGo = active && !claimable && view.Def.type != QuestType.Loop
                && view.Status != QuestStatus.Claimed
                && !string.IsNullOrEmpty(view.Def.targetScreen);
            bool hasTeach = view.Def.type == QuestType.Story
                && (!string.IsNullOrEmpty(view.Def.teachingIntentEn) || !string.IsNullOrEmpty(view.Def.teachingIntentZh));
            float height = claimable || showGo || active || view.Def.type == QuestType.Loop ? 88f : 64f;
            if (hasTeach) height += 18f;

            Color row = ready
                ? NexusTheme.WithAlpha(NexusTheme.Green, 0.18f)
                : active
                    ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.16f)
                    : NexusTheme.SurfaceRaised;

            NexusUiFactory.CreateBox(
                content, "Q_" + view.Def.questId,
                new Vector2(8f, y), new Vector2(344f, height),
                row, NexusTheme.BorderSoft);

            string chapterTag = view.Def.chapterGroup > 0 ? $"Ch{view.Def.chapterGroup} · " : "";
            string title = chapterTag + UiText.T(view.Def.titleEn, view.Def.titleZh);
            NexusUiFactory.CreateText(
                content, "QT_" + view.Def.questId, title,
                new Vector2(16f, y + 8f), new Vector2(320f, 20f), 11f,
                active ? NexusTheme.Text : NexusTheme.MutedText,
                TextAlignmentOptions.Left, FontStyles.Bold);

            float lineY = y + 30f;
            if (hasTeach)
            {
                NexusUiFactory.CreateText(
                    content, "QI_" + view.Def.questId,
                    UiText.T(view.Def.teachingIntentEn, view.Def.teachingIntentZh),
                    new Vector2(16f, lineY), new Vector2(320f, 16f), 9f, NexusTheme.Cyan);
                lineY += 18f;
            }

            string status = ready
                ? UiText.QuestStepReady
                : active
                    ? LoopStatus(view)
                    : UiText.QuestStepLocked;
            NexusUiFactory.CreateText(
                content, "QS_" + view.Def.questId, status,
                new Vector2(16f, lineY), new Vector2(320f, 18f), 10f, NexusTheme.DimText);

            float btnY = y + height - 38f;
            if (claimable)
            {
                NexusUiFactory.CreateButton(
                    content, "QC_" + view.Def.questId, UiText.QuestClaim,
                    new Vector2(16f, btnY), new Vector2(120f, 28f),
                    () =>
                    {
                        QuestService.TryClaim(view.Def.questId);
                        Rebuild();
                    },
                    NexusTheme.WithAlpha(NexusTheme.Green, 0.2f), NexusTheme.Green, 11f);
            }
            else if (showGo)
            {
                var target = MapTarget(QuestService.TargetScreen(view.Def));
                NexusUiFactory.CreateButton(
                    content, "QG_" + view.Def.questId, UiText.QuestGo,
                    new Vector2(16f, btnY), new Vector2(120f, 28f),
                    () =>
                    {
                        SetOpen(false);
                        if (view.Def.questId == QuestIds.ChPrologue)
                            ChapterQuestService.StartPrologueBattle();
                        else
                            navigate?.Invoke(target);
                    },
                    NexusTheme.WithAlpha(NexusTheme.Cyan, 0.14f), NexusTheme.Cyan, 11f);
            }
            if (active)
            {
                NexusUiFactory.CreateButton(
                    content, "QU_" + view.Def.questId, UiText.QuestUntrack,
                    new Vector2(150f, btnY), new Vector2(120f, 28f),
                    () => { QuestService.TryUntrack(view.Def.questId); Rebuild(); },
                    NexusTheme.WithAlpha(NexusTheme.Surface, 0.8f), NexusTheme.DimText, 11f);
            }

            y += height + 8f;
        }

        private void DrawAbsorbedOnboarding(ref float y)
        {
            var ob = QuestService.GetAbsorbedOnboarding();
            if (ob?.Def == null) return;

            bool ready = ob.Status == QuestStatus.Ready || ob.CanClaim;
            string mark = ready ? "☑" : "☐";
            string line = $"{mark} {UiText.T(ob.Def.titleEn, ob.Def.titleZh)}";
            NexusUiFactory.CreateText(
                content, "OB_" + ob.Def.questId, line,
                new Vector2(24f, y), new Vector2(300f, 18f), 10f,
                ready ? NexusTheme.Green : NexusTheme.MutedText);
            y += 20f;

            if (ob.CanClaim)
            {
                NexusUiFactory.CreateButton(
                    content, "OBC_" + ob.Def.questId, UiText.QuestClaim,
                    new Vector2(24f, y), new Vector2(100f, 24f),
                    () =>
                    {
                        QuestService.TryClaim(ob.Def.questId);
                        Rebuild();
                    },
                    NexusTheme.WithAlpha(NexusTheme.Green, 0.2f), NexusTheme.Green, 10f);
                y += 32f;
            }
            else
                y += 4f;
        }

        private void DrawExpeditionProgress(QuestView view, ref float y)
        {
            if (string.IsNullOrEmpty(view.Def.regionId)) return;
            var region = WorldService.GetRegionView(view.Def.regionId);
            if (region?.Config == null) return;
            int cleared = region.HighestClearedStage;
            int total = region.StageCount > 0 ? region.StageCount : 0;
            string name = UiText.T(region.Config.displayNameEn, region.Config.displayNameZh);
            string progress = total > 0
                ? UiText.QuestExpeditionProgress(name, cleared, total)
                : name;
            NexusUiFactory.CreateText(
                content, "EXPROG_" + view.Def.questId, progress,
                new Vector2(24f, y), new Vector2(300f, 18f), 10f, NexusTheme.Gold);
            y += 22f;
        }

        private static string LoopStatus(QuestView view)
        {
            if (view.Def.type == QuestType.Loop && view.LoopTarget > 0)
                return UiText.QuestLoopProgress(view.LoopCount, view.LoopTarget);
            return UiText.QuestStepActive;
        }

        private static string LayerTitle(QuestType type) => type switch
        {
            QuestType.Story => UiText.QuestChapterTitle,
            QuestType.Expedition => UiText.QuestExpeditionTitle,
            QuestType.Ship => UiText.QuestShipTitle,
            QuestType.Onboarding => UiText.QuestOnboardingTitle,
            QuestType.Loop => UiText.QuestLoopTitle,
            _ => ""
        };

        private static Color LayerColor(QuestType type) => type switch
        {
            QuestType.Story => NexusTheme.Cyan,
            QuestType.Expedition => NexusTheme.Gold,
            QuestType.Ship => NexusTheme.Purple,
            _ => NexusTheme.MutedText
        };

        private static AppScreen MapTarget(string targetScreen) => targetScreen switch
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

        private void BuildShell()
        {
            var canvas = host.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            var root = new GameObject("Quest Tracker", typeof(RectTransform));
            root.transform.SetParent(host, false);
            panel = root.GetComponent<RectTransform>();
            panel.anchorMin = new Vector2(1f, 0.5f);
            panel.anchorMax = new Vector2(1f, 0.5f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.anchoredPosition = new Vector2(-8f, 0f);
            panel.sizeDelta = new Vector2(360f, 520f);

            NexusUiFactory.CreateBox(
                root.transform, "Bg", Vector2.zero, panel.sizeDelta,
                NexusTheme.SurfaceRaised, NexusTheme.Border);

            NexusUiFactory.CreateButton(
                root.transform, "Close", "×",
                new Vector2(320f, 8f), new Vector2(32f, 28f),
                () => SetOpen(false),
                NexusTheme.Surface, NexusTheme.MutedText, 18f);

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(root.transform, false);
            content = contentGo.transform;
            var contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.offsetMin = new Vector2(0f, 0f);
            contentRect.offsetMax = new Vector2(0f, -44f);
        }
    }
}
