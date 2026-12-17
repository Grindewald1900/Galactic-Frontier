using System.Collections.Generic;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Cosmetics;
using Assets.Resources.Scripts.Cosmetics.Domain;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Scene;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Utils.DebugTools;
using Assets.Resources.Scripts.Utils.Save;
using Assets.Scripts.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Settings: language, save/clear, gift-code rewards, Debug Mode toggle, and 战斗画面 (battle backdrop).
    /// </summary>
    internal static class SettingsScreen
    {
        public static GameObject Build(Transform parent)
        {
            GameObject root = NexusUiFactory.CreatePanel(
                parent,
                "Settings Screen",
                NexusTheme.Background,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            NexusUiFactory.CreateText(
                root.transform,
                "Title",
                UiText.SettingsTitle,
                new Vector2(28f, 24f),
                new Vector2(480f, 40f),
                22f,
                NexusTheme.Text,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            NexusUiFactory.CreateText(
                root.transform,
                "Hint",
                UiText.SettingsHint,
                new Vector2(28f, 70f),
                new Vector2(900f, 40f),
                13f,
                NexusTheme.MutedText);

            BuildProfileSection(root.transform);

            NexusUiFactory.CreateText(
                root.transform,
                "Language Label",
                UiText.Language,
                new Vector2(28f, 460f),
                new Vector2(280f, 24f),
                14f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            bool isZh = LocalizationUtil.IsSimplifiedChinese;
            CreateLanguageButton(root.transform, UiText.LanguageEnglish, new Vector2(28f, 492f), !isZh,
                () => LocalizationUtil.SetLanguage(SystemLanguage.English));
            // 150 wide: the old 280 pair ran under the developer section at x=360.
            CreateLanguageButton(root.transform, UiText.LanguageChinese, new Vector2(186f, 492f), isZh,
                () => LocalizationUtil.SetLanguage(SystemLanguage.ChineseSimplified));

            BuildAutosaveSection(root.transform);

            NexusUiFactory.CreateButton(
                root.transform,
                "Save",
                UiText.SaveCardData,
                new Vector2(28f, 680f),
                new Vector2(280f, 48f),
                SaveNow,
                NexusTheme.WithAlpha(NexusTheme.Gold, 0.16f),
                NexusTheme.Gold,
                14f);

            NexusUiFactory.CreateButton(
                root.transform,
                "Clear",
                UiText.ClearCardsDebug,
                new Vector2(28f, 736f),
                new Vector2(280f, 48f),
                ClearCards,
                NexusTheme.SurfaceRaised,
                NexusTheme.Red,
                14f);

            NexusUiFactory.CreateButton(
                root.transform,
                "MainMenu",
                UiText.ReturnMainMenu,
                new Vector2(28f, 792f),
                new Vector2(280f, 48f),
                () =>
                {
                    DataUtil.Instance?.TrySaveGameData();
                    LoadingOverlay.LoadScene(nameof(SceneLoader.SceneName.MainMenuScene));
                },
                NexusTheme.SurfaceRaised,
                NexusTheme.Text,
                14f);

            // System settings (display / audio / gameplay / motion): same overlay as the main menu.
            var sysButton = NexusUiFactory.CreateButton(
                root.transform,
                "System Settings",
                UiText.SystemSettingsOpen,
                new Vector2(1264f, 24f),
                new Vector2(240f, 44f),
                () => SystemSettingsOverlay.Open(root.transform),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.14f),
                NexusTheme.Cyan,
                13f);

            BuildGiftCodeSection(root.transform);
            BuildDebugToggleSection(root.transform);
            BuildBattleVisualSection(root.transform);
            BuildFontScaleSection(root.transform);

            return root;
        }

        private static void BuildProfileSection(Transform parent)
        {
            AvatarFrameService.EnsurePlayer();
            var player = DataUtil.Instance?.currentPlayer;
            NexusUiFactory.CreateText(
                parent,
                "Profile Label",
                UiText.ProfileSection,
                new Vector2(28f, 112f),
                new Vector2(400f, 24f),
                14f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            ProfilePortrait.Draw(parent, "Profile", new Vector2(28f, 140f), 80f);

            NexusUiFactory.CreateText(
                parent,
                "Name Label",
                UiText.ProfileNameLabel,
                new Vector2(120f, 140f),
                new Vector2(200f, 20f),
                12f,
                NexusTheme.DimText);

            var nameInput = NexusUiFactory.CreateInputField(
                parent,
                "Name Input",
                UiText.ProfileNamePlaceholder,
                new Vector2(120f, 164f),
                new Vector2(188f, 40f));
            nameInput.text = player?.playerName ?? "";
            nameInput.characterLimit = 16;

            NexusUiFactory.CreateButton(
                parent,
                "Save Name",
                UiText.ProfileSaveName,
                new Vector2(320f, 164f),
                new Vector2(160f, 40f),
                () => SaveDisplayName(nameInput.text),
                NexusTheme.WithAlpha(NexusTheme.Gold, 0.16f),
                NexusTheme.Gold,
                13f);

            string id = player?.playerID ?? "—";
            if (id.Length > 14)
                id = id.Substring(0, 14) + "…";
            NexusUiFactory.CreateText(
                parent,
                "Player Id",
                UiText.ProfileIdLabel(id),
                new Vector2(120f, 212f),
                new Vector2(230f, 20f),
                12f,
                NexusTheme.Cyan);
            NexusUiFactory.CreateText(
                parent,
                "Id Hint",
                UiText.ProfileIdHint,
                new Vector2(120f, 232f),
                new Vector2(230f, 18f),
                11f,
                NexusTheme.DimText);

            NexusUiFactory.CreateText(
                parent,
                "Avatar Label",
                UiText.ProfileAvatarLabel,
                new Vector2(28f, 258f),
                new Vector2(320f, 20f),
                12f,
                NexusTheme.MutedText);

            BuildAvatarPicker(parent);
            BuildFramePicker(parent);
        }

        private static void BuildAvatarPicker(Transform parent)
        {
            var names = UnlockedCharacterPortraits();
            const float thumb = 64f;
            const float gap = 8f;
            float stripW = 240f;
            var content = CreateHorizontalStrip(
                parent,
                new Vector2(28f, 282f),
                new Vector2(stripW, thumb),
                Mathf.Max(stripW, names.Count * (thumb + gap)));

            if (names.Count == 0)
            {
                NexusUiFactory.CreateText(
                    content,
                    "Avatar Empty",
                    UiText.ProfileAvatarEmpty,
                    Vector2.zero,
                    new Vector2(stripW - 8f, thumb),
                    11f,
                    NexusTheme.DimText);
            }
            else
            {
                for (int i = 0; i < names.Count; i++)
                {
                    string preset = names[i] + "_01";
                    Sprite sprite = ImageUtil.GetSpriteByName(ImageUtil.characterImagePath, preset);
                    float x = i * (thumb + gap);
                    var icon = NexusUiFactory.CreateIcon(
                        content,
                        "Avatar " + names[i],
                        sprite,
                        new Vector2(x, 0f),
                        new Vector2(thumb, thumb),
                        Color.white);
                    icon.raycastTarget = true;
                    var button = icon.gameObject.AddComponent<Button>();
                    button.onClick.AddListener(() => SaveAvatar(sprite));
                }
            }

            NexusUiFactory.CreateButton(
                parent,
                "Avatar Upload",
                UiText.ProfileAvatarUpload,
                new Vector2(276f, 282f),
                new Vector2(72f, 64f),
                OpenLocalAvatarPicker,
                NexusTheme.WithAlpha(NexusTheme.Gold, 0.16f),
                NexusTheme.Gold,
                12f);
        }

        private static Transform CreateHorizontalStrip(Transform parent, Vector2 position, Vector2 viewSize, float contentWidth)
        {
            var viewport = new GameObject(
                "Avatar Strip", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewport.transform.SetParent(parent, false);
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = new Vector2(0f, 1f);
            viewportRect.anchorMax = new Vector2(0f, 1f);
            viewportRect.pivot = new Vector2(0f, 1f);
            viewportRect.anchoredPosition = new Vector2(position.x, -position.y);
            viewportRect.sizeDelta = viewSize;

            var image = viewport.GetComponent<Image>();
            image.color = NexusTheme.WithAlpha(NexusTheme.Surface, 0.35f);
            image.raycastTarget = true;

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(0f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(Mathf.Max(viewSize.x, contentWidth), viewSize.y);

            var scroll = viewport.GetComponent<ScrollRect>();
            scroll.content = contentRect;
            scroll.viewport = viewportRect;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            return content.transform;
        }

        private static List<string> UnlockedCharacterPortraits()
        {
            var names = new List<string>();
            var seen = new HashSet<CharacterName>();
            foreach (var card in CardCollectionUi.AllCards())
            {
                if (card == null || card.characterName == CharacterName.Default)
                    continue;
                if (!seen.Add(card.characterName))
                    continue;
                names.Add(UiText.CharacterDisplayName(card.characterName));
            }

            names.Sort(string.CompareOrdinal);
            return names;
        }

        private static void OpenLocalAvatarPicker()
        {
            FileBrowserHelper.OpenFileBrowser(
                SaveAvatar,
                fail =>
                {
                    switch (fail)
                    {
                        case ImagePickFail.InvalidType:
                            NexusSnackbar.Show(UiText.ProfileAvatarInvalidType);
                            break;
                        case ImagePickFail.TooLarge:
                            NexusSnackbar.Show(UiText.ProfileAvatarTooLarge);
                            break;
                        default:
                            NexusSnackbar.Show(UiText.ProfileAvatarBadImage);
                            break;
                    }
                });
        }

        private static void BuildFramePicker(Transform parent)
        {
            NexusUiFactory.CreateText(
                parent,
                "Frame Label",
                UiText.ProfileFrameLabel,
                new Vector2(28f, 362f),
                new Vector2(400f, 20f),
                12f,
                NexusTheme.MutedText);

            string equippedId = AvatarFrameService.Equipped()?.frameId;
            Sprite avatar = ProfilePortrait.LoadAvatarSprite();
            var frames = AvatarFrameCatalog.All;
            for (int i = 0; i < frames.Count; i++)
            {
                var def = frames[i];
                if (def == null) continue;
                float x = 28f + i * 62f;
                bool unlocked = AvatarFrameService.IsUnlocked(def.frameId);
                bool equipped = def.frameId == equippedId;
                Color ring = ProfilePortrait.ParseFrameColor(def.colorHex);
                if (!unlocked)
                    ring = NexusTheme.WithAlpha(ring, 0.35f);

                var chip = NexusUiFactory.CreateBox(
                    parent,
                    "Frame " + def.frameId,
                    new Vector2(x, 386f),
                    new Vector2(56f, 56f),
                    ring,
                    equipped ? NexusTheme.Gold : (Color?)null);
                var image = chip.GetComponent<Image>();
                image.raycastTarget = true;
                var button = chip.AddComponent<Button>();
                string frameId = def.frameId;
                button.onClick.AddListener(() => OnFrameClicked(frameId));

                var inset = NexusUiFactory.CreateIcon(
                    chip.transform,
                    "Thumb",
                    avatar,
                    new Vector2(6f, 6f),
                    new Vector2(44f, 44f),
                    unlocked ? Color.white : new Color(0.45f, 0.45f, 0.5f, 0.85f));
                inset.raycastTarget = false;
            }
        }

        private static void OnFrameClicked(string frameId)
        {
            var def = AvatarFrameCatalog.TryGet(frameId);
            if (def == null) return;
            if (!AvatarFrameService.IsUnlocked(frameId))
            {
                AvatarFrameUi.ShowLocked(def);
                return;
            }

            if (!AvatarFrameService.TryEquip(frameId))
                return;
            AppShell.Instance?.RefreshProfileChrome();
            AppShell.Instance?.RebuildSettingsIfActive();
            NexusSnackbar.Show(UiText.ProfileFrameEquipped);
        }

        private static void SaveDisplayName(string raw)
        {
            var player = DataUtil.Instance?.currentPlayer;
            if (player == null || DataUtil.Instance == null)
                return;
            string name = (raw ?? "").Trim();
            if (name.Length < 1 || name.Length > 16)
            {
                NexusSnackbar.Show(UiText.ProfileNameInvalid);
                return;
            }

            player.playerName = name;
            DataUtil.Instance.SavePlayerData(player);
            AppShell.Instance?.RefreshProfileChrome();
            NexusSnackbar.Show(UiText.ProfileSaved);
        }

        private static void SaveAvatar(Sprite sprite)
        {
            if (sprite == null || DataUtil.Instance?.currentPlayer == null)
                return;
            string path = DataUtil.Instance.GetPlayerAvatarPath(DataUtil.Instance.currentPlayer.playerID);
            if (ImageUtil.TrySaveSpritePng(sprite, path))
            {
                NexusSnackbar.Show(UiText.ProfileAvatarSaved);
                AppShell.Instance?.RefreshProfileChrome();
                AppShell.Instance?.RebuildSettingsIfActive();
            }
            else
            {
                NexusSnackbar.Show(UiText.ProfileAvatarSaveFailed);
            }
        }

        private static void BuildGiftCodeSection(Transform parent)
        {
            NexusUiFactory.CreateText(
                parent,
                "Gift Label",
                UiText.GiftCodeSection,
                new Vector2(360f, 220f),
                new Vector2(400f, 24f),
                14f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            NexusUiFactory.CreateText(
                parent,
                "Gift Hint",
                UiText.GiftCodeHint,
                new Vector2(360f, 250f),
                new Vector2(560f, 40f),
                12f,
                NexusTheme.MutedText);

            var input = NexusUiFactory.CreateInputField(
                parent,
                "Gift Input",
                UiText.GiftCodePlaceholder,
                new Vector2(360f, 300f),
                new Vector2(360f, 44f));

            var status = NexusUiFactory.CreateText(
                parent,
                "Gift Status",
                string.Empty,
                new Vector2(360f, 360f),
                new Vector2(560f, 48f),
                12f,
                NexusTheme.Cyan);

            NexusUiFactory.CreateButton(
                parent,
                "Gift Redeem",
                UiText.GiftCodeRedeem,
                new Vector2(740f, 300f),
                new Vector2(140f, 44f),
                () =>
                {
                    bool ok = GiftCodeService.TryRedeem(input.text, out string en, out string zh);
                    string message = LocalizationUtil.IsSimplifiedChinese ? zh : en;
                    NexusSnackbar.Show(message);
                    if (ok)
                    {
                        AppShell.Instance?.RefreshProfileChrome();
                        AppShell.Instance?.RebuildSettingsIfActive();
                    }
                    else
                    {
                        status.text = message;
                        status.color = NexusTheme.Red;
                    }
                },
                NexusTheme.WithAlpha(NexusTheme.Gold, 0.16f),
                NexusTheme.Gold,
                14f);
        }

        private static void BuildDebugToggleSection(Transform parent)
        {
            NexusUiFactory.CreateText(
                parent,
                "Debug Label",
                UiText.DebugModeSection,
                new Vector2(360f, 430f),
                new Vector2(400f, 24f),
                14f,
                NexusTheme.MutedText,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            NexusUiFactory.CreateText(
                parent,
                "Debug Hint",
                UiText.DebugModeHint,
                new Vector2(360f, 460f),
                new Vector2(560f, 40f),
                12f,
                NexusTheme.MutedText);

            bool enabled = DebugModeController.Instance != null && DebugModeController.Instance.IsEnabled;
            NexusUiFactory.CreateButton(
                parent,
                "Debug Toggle",
                enabled ? UiText.DebugModeToggleOff : UiText.DebugModeToggleOn,
                new Vector2(360f, 510f),
                new Vector2(320f, 48f),
                () =>
                {
                    bool next = !(DebugModeController.Instance?.IsEnabled ?? false);
                    DebugModeController.Instance?.SetEnabled(next);
                },
                enabled
                    ? NexusTheme.WithAlpha(NexusTheme.Red, 0.2f)
                    : NexusTheme.WithAlpha(NexusTheme.Gold, 0.16f),
                enabled ? NexusTheme.Red : NexusTheme.Gold,
                14f);
        }

        const float BattleX = 960f;
        const float BattleY = 112f;
        const float BattleW = 520f;

        /// <summary>
        /// 战斗画面: background blur (关/轻/中/强), dim slider 30–80% in 5% steps, a live preview thumbnail,
        /// and 恢复默认. Values live in PlayerPrefs (<see cref="BattleVisualSettings"/>); a running battle
        /// picks changes up through <see cref="BattleVisualSettings.Changed"/>.
        /// </summary>
        private static void BuildBattleVisualSection(Transform parent)
        {
            var section = NexusUiFactory.CreateBox(
                parent, "Battle Visual Section", new Vector2(BattleX - 16f, BattleY - 8f), new Vector2(BattleW + 32f, 560f),
                NexusTheme.Surface, NexusTheme.Border).transform;

            NexusUiFactory.CreateText(
                section, "Battle Visual Label", UiText.BattleVisualSection,
                new Vector2(16f, 8f), new Vector2(BattleW, 24f), 14f, NexusTheme.MutedText,
                TextAlignmentOptions.Left, FontStyles.Bold);
            NexusUiFactory.CreateText(
                section, "Battle Visual Hint", UiText.BattleVisualHint,
                new Vector2(16f, 34f), new Vector2(BattleW, 20f), 12f, NexusTheme.DimText);

            // Preview: the outer-belt backdrop with the current blur + dim, two card outlines for contrast.
            var choice = BattleBackdrop.Resolve("enc_outer_main", "", false);
            var frame = NexusUiFactory.CreateBox(
                section, "Battle Preview", new Vector2(16f, 64f), new Vector2(BattleW, 292f),
                Color.black, NexusTheme.Border);
            // No RectMask2D here: UIEffect blur under a 2D mask renders as a flat colour. The art fits the frame.
            var art = NexusUiFactory.CreateBox(frame.transform, "Art", Vector2.zero, new Vector2(BattleW, 292f), Color.white)
                .GetComponent<Image>();
            art.sprite = choice.Art;
            art.preserveAspect = false;
            GfUiEffect.ApplyBattleBlur(art, BattleVisualSettings.Blur);
            var dim = NexusUiFactory.CreateBox(frame.transform, "Dim", Vector2.zero, new Vector2(BattleW, 292f),
                new Color(0f, 0f, 0f, BattleVisualSettingsRules.EffectiveDim(choice.Rule.DimOverride, BattleVisualSettings.DimPercent)))
                .GetComponent<Image>();
            PreviewCard(frame.transform, new Vector2(BattleW * 0.5f - 112f, 92f), NexusTheme.Cyan);
            PreviewCard(frame.transform, new Vector2(BattleW * 0.5f + 40f, 92f), NexusTheme.Red);
            NexusUiFactory.CreateText(
                frame.transform, "Preview Caption", UiText.BattleVisualPreview,
                new Vector2(10f, 266f), new Vector2(240f, 20f), 11f, NexusTheme.DimText);

            // Blur: four-step segmented control.
            NexusUiFactory.CreateText(
                section, "Blur Label", UiText.BattleBlurLabel,
                new Vector2(16f, 370f), new Vector2(160f, 32f), 13f, NexusTheme.Text,
                TextAlignmentOptions.Left, FontStyles.Bold);
            var currentBlur = BattleVisualSettings.Blur;
            string[] blurNames = { UiText.BattleBlurOff, UiText.BattleBlurLight, UiText.BattleBlurMedium, UiText.BattleBlurStrong };
            float segW = 84f;
            NexusUiFactory.CreateBox(
                section, "Blur Track", new Vector2(176f, 368f), new Vector2(segW * 4f + 4f, 36f),
                NexusTheme.WithAlpha(NexusTheme.Background, 0.85f), NexusTheme.Border);
            for (int i = 0; i < BattleVisualSettingsRules.BlurLevels.Length; i++)
            {
                var level = BattleVisualSettingsRules.BlurLevels[i];
                bool on = level == currentBlur;
                NexusUiFactory.CreateButton(
                    section, "Blur " + level, blurNames[i],
                    new Vector2(178f + i * segW, 370f), new Vector2(segW, 32f),
                    () =>
                    {
                        BattleVisualSettings.Blur = level;
                        AppShell.Instance?.RebuildSettingsIfActive();
                    },
                    on ? NexusTheme.WithAlpha(NexusTheme.Cyan, 0.2f) : new Color(0f, 0f, 0f, 0f),
                    on ? NexusTheme.Cyan : NexusTheme.DimText,
                    13f);
            }

            // Dim: slider 30–80% (5% steps) with the live value.
            NexusUiFactory.CreateText(
                section, "Dim Label", UiText.BattleDimLabel,
                new Vector2(16f, 420f), new Vector2(160f, 32f), 13f, NexusTheme.Text,
                TextAlignmentOptions.Left, FontStyles.Bold);
            var value = NexusUiFactory.CreateText(
                section, "Dim Value", BattleVisualSettingsRules.DimLabel(BattleVisualSettings.DimPercent),
                new Vector2(BattleW - 50f, 420f), new Vector2(66f, 32f), 14f, NexusTheme.Gold,
                TextAlignmentOptions.Right, FontStyles.Bold);
            var slider = CreateStepSlider(section, new Vector2(178f, 428f), new Vector2(BattleW - 250f, 16f));
            int steps = (BattleVisualSettingsRules.MaxDimPercent - BattleVisualSettingsRules.MinDimPercent)
                        / BattleVisualSettingsRules.DimStepPercent;
            slider.minValue = 0;
            slider.maxValue = steps;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(
                (BattleVisualSettings.DimPercent - BattleVisualSettingsRules.MinDimPercent) / BattleVisualSettingsRules.DimStepPercent);
            slider.onValueChanged.AddListener(v =>
            {
                int percent = BattleVisualSettingsRules.MinDimPercent + Mathf.RoundToInt(v) * BattleVisualSettingsRules.DimStepPercent;
                BattleVisualSettings.DimPercent = percent;
                value.text = BattleVisualSettingsRules.DimLabel(percent);
                dim.color = new Color(0f, 0f, 0f,
                    BattleVisualSettingsRules.EffectiveDim(choice.Rule.DimOverride, BattleVisualSettings.DimPercent));
            });
            NexusUiFactory.CreateText(
                section, "Dim Range", BattleVisualSettingsRules.MinDimPercent + "%",
                new Vector2(178f, 446f), new Vector2(60f, 16f), 10f, NexusTheme.MutedText);
            NexusUiFactory.CreateText(
                section, "Dim Range Max", BattleVisualSettingsRules.MaxDimPercent + "%",
                new Vector2(178f + BattleW - 250f - 60f, 446f), new Vector2(60f, 16f), 10f, NexusTheme.MutedText,
                TextAlignmentOptions.Right);

            NexusUiFactory.CreateButton(
                section, "Battle Visual Reset", UiText.BattleVisualReset,
                new Vector2(16f, 490f), new Vector2(160f, 40f),
                () =>
                {
                    BattleVisualSettings.ResetDefaults();
                    AppShell.Instance?.RebuildSettingsIfActive();
                },
                NexusTheme.SurfaceRaised, NexusTheme.Text, 13f);
            NexusUiFactory.CreateText(
                section, "Battle Visual Default", UiText.BattleVisualDefaults(
                    UiText.BattleBlurMedium, BattleVisualSettingsRules.DefaultDimPercent),
                new Vector2(190f, 490f), new Vector2(BattleW - 180f, 40f), 11f, NexusTheme.MutedText);
        }

        private static void PreviewCard(Transform parent, Vector2 position, Color side)
        {
            var card = NexusUiFactory.CreateBox(parent, "Preview Card", position, new Vector2(72f, 104f),
                NexusTheme.SurfaceRaised, NexusTheme.WithAlpha(side, 0.9f));
            NexusUiFactory.CreateBox(card.transform, "Bar", new Vector2(6f, 88f), new Vector2(60f, 6f), side);
        }

        /// <summary>Plain uGUI slider: track, fill, round-ish handle (no sprites needed).</summary>
        private static Slider CreateStepSlider(Transform parent, Vector2 position, Vector2 size)
        {
            var root = NexusUiFactory.CreateBox(parent, "Dim Slider", position, size, new Color(0f, 0f, 0f, 0f));
            var track = NexusUiFactory.CreateBox(root.transform, "Track", new Vector2(0f, size.y * 0.5f - 3f),
                new Vector2(size.x, 6f), NexusTheme.WithAlpha(NexusTheme.Border, 0.9f));
            var trackRt = (RectTransform)track.transform;
            trackRt.anchorMin = new Vector2(0f, 0.5f);
            trackRt.anchorMax = new Vector2(1f, 0.5f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.anchoredPosition = Vector2.zero;
            trackRt.sizeDelta = new Vector2(0f, 6f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            var faRt = (RectTransform)fillArea.transform;
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.sizeDelta = new Vector2(0f, 6f);
            var fill = NexusUiFactory.CreateBox(fillArea.transform, "Fill", Vector2.zero, Vector2.zero, NexusTheme.Gold);
            var fillRt = (RectTransform)fill.transform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0.5f, 0.5f);
            fillRt.sizeDelta = Vector2.zero;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            var haRt = (RectTransform)handleArea.transform;
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(8f, 0f);
            haRt.offsetMax = new Vector2(-8f, 0f);
            var handle = NexusUiFactory.CreateBox(handleArea.transform, "Handle", Vector2.zero, new Vector2(16f, 0f),
                NexusTheme.Text, NexusTheme.Gold);
            var hRt = (RectTransform)handle.transform;
            hRt.anchorMin = new Vector2(0f, 0f);
            hRt.anchorMax = new Vector2(0f, 1f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(16f, 6f);
            var handleImage = handle.GetComponent<Image>();
            handleImage.raycastTarget = true;

            var hit = root.GetComponent<Image>();
            hit.raycastTarget = true;
            var slider = root.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            var colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.92f, 0.75f, 1f);
            colors.pressedColor = NexusTheme.Gold;
            colors.fadeDuration = GfUiMotion.Theme != null ? GfUiMotion.Theme.HoverLiftSeconds : 0.1f;
            slider.colors = colors;
            return slider;
        }

        /// <summary>Text size: 100% / 125% / 140%, applied live to every factory label (UiFontScale).</summary>
        private static void BuildFontScaleSection(Transform parent)
        {
            const float y = BattleY + 568f;
            var section = NexusUiFactory.CreateBox(
                parent, "Font Scale Section", new Vector2(BattleX - 16f, y), new Vector2(BattleW + 32f, 120f),
                NexusTheme.Surface, NexusTheme.Border).transform;
            NexusUiFactory.CreateText(
                section, "Font Scale Label", UiText.SettingsFontScale,
                new Vector2(16f, 8f), new Vector2(BattleW, 24f), 14f, NexusTheme.MutedText,
                TextAlignmentOptions.Left, FontStyles.Bold);
            NexusUiFactory.CreateText(
                section, "Font Scale Hint", UiText.SettingsFontScaleHint,
                new Vector2(16f, 34f), new Vector2(BattleW, 20f), 12f, NexusTheme.DimText);

            float current = UiFontScale.Current;
            var options = UiFontScaleRules.Options;
            float chipW = 132f;
            for (int i = 0; i < options.Length; i++)
            {
                float value = options[i];
                bool on = Mathf.Approximately(value, current);
                string label = UiFontScaleRules.Percent(value);
                if (Mathf.Approximately(value, UiFontScaleRules.Default))
                    label += " " + UiText.SettingsFontScaleDefault;
                NexusUiFactory.CreateButton(
                    section, "Font Scale " + UiFontScaleRules.Percent(value), label,
                    new Vector2(16f + i * (chipW + 8f), 66f), new Vector2(chipW, 40f),
                    () =>
                    {
                        UiFontScale.Set(value);
                        AppShell.Instance?.RebuildSettingsIfActive();
                    },
                    on ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f) : NexusTheme.SurfaceRaised,
                    on ? NexusTheme.Gold : NexusTheme.Text,
                    13f);
            }
        }

        private static void CreateLanguageButton(Transform parent, string label, Vector2 position, bool active, UnityEngine.Events.UnityAction onClick)
        {
            Color bg = active
                ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.18f)
                : NexusTheme.SurfaceRaised;
            Color fg = active ? NexusTheme.Gold : NexusTheme.Text;
            NexusUiFactory.CreateButton(parent, $"Lang {label}", label, position, new Vector2(150f, 44f), onClick, bg, fg, 14f);
        }

        private static void BuildAutosaveSection(Transform parent)
        {
            NexusUiFactory.CreateText(
                parent, "Autosave Label", UiText.AutosaveLabel,
                new Vector2(28f, 548f), new Vector2(400f, 22f), 14f, NexusTheme.MutedText,
                TextAlignmentOptions.Left, FontStyles.Bold);
            NexusUiFactory.CreateText(
                parent, "Autosave Hint", UiText.AutosaveHint,
                new Vector2(28f, 570f), new Vector2(520f, 32f), 11f, NexusTheme.DimText);

            var current = GameSaveService.Interval;
            AutosaveChip(parent, 28f, UiText.AutosaveManual, AutosaveInterval.Manual, current);
            AutosaveChip(parent, 128f, UiText.Autosave1m, AutosaveInterval.OneMinute, current);
            AutosaveChip(parent, 228f, UiText.Autosave5m, AutosaveInterval.FiveMinutes, current);
            AutosaveChip(parent, 328f, UiText.Autosave10m, AutosaveInterval.TenMinutes, current);
            AutosaveChip(parent, 428f, UiText.Autosave30m, AutosaveInterval.ThirtyMinutes, current);
        }

        private static void AutosaveChip(
            Transform parent, float x, string label, AutosaveInterval value, AutosaveInterval current)
        {
            var selected = value == current;
            NexusUiFactory.CreateButton(
                parent, "Autosave " + label, label,
                new Vector2(x, 608f), new Vector2(92f, 36f),
                () =>
                {
                    if (GameSaveService.HasPendingChanges)
                        GameSaveService.Flush("interval-change");
                    GameSaveService.Interval = value;
                    AppShell.Instance?.RebuildSettingsIfActive();
                },
                selected ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f) : NexusTheme.SurfaceRaised,
                selected ? NexusTheme.Gold : NexusTheme.Text,
                11f);
        }

        private static void SaveNow()
        {
            if (GameSaveService.Flush("manual"))
                NexusSnackbar.Show(UiText.GameSaved);
        }

        private static void ClearCards()
        {
            if (CardListManager.Instance == null) return;
            CardListManager.Instance.ClearCardEntities();
            DataUtil.Instance?.SaveCardData(CardListManager.Instance.GetCardEntities());
            Debug.Log("SettingsScreen: cards cleared.");
        }
    }
}
