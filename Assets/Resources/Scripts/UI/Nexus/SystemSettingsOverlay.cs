using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Scripts.Utils;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// System settings page (display / audio / gameplay / interface) used from the main menu and from the
    /// in-game Settings screen. Every control is backed by PlayerPrefs through <see cref="GfGameSettings"/>
    /// and applies immediately. Back button or Esc closes it with a short close animation.
    /// </summary>
    internal sealed class SystemSettingsOverlay : MonoBehaviour
    {
        const float PanelW = 1120f;
        const float PanelH = 860f;
        const float ColW = 512f;
        const float LeftX = 32f;
        const float RightX = 576f;
        const int SortingOrder = 600;

        static SystemSettingsOverlay instance;

        Canvas canvas;
        RectTransform panel;
        CanvasGroup panelGroup;

        public static bool IsOpen => instance != null;

        public static void Open(Transform context)
        {
            if (instance != null)
                return;
            var host = new GameObject("System Settings Overlay");
            instance = host.AddComponent<SystemSettingsOverlay>();
            instance.Build();
        }

        public static void Close()
        {
            if (instance != null)
                instance.CloseAnimated();
        }

        void OnEnable() => LocalizationUtil.LanguageChanged += Rebuild;
        void OnDisable() => LocalizationUtil.LanguageChanged -= Rebuild;

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                CloseAnimated();
        }

        void Rebuild()
        {
            if (canvas != null)
                Destroy(canvas.gameObject);
            Build();
        }

        void Build()
        {
            LocalizationUtil.Initialize();
            canvas = NexusUiFactory.CreateCanvas("System Settings Canvas", SortingOrder, true);
            canvas.transform.SetParent(transform, false);

            var scrim = NexusUiFactory.CreatePanel(canvas.transform, "Scrim", NexusTheme.WithAlpha(Color.black, 0.62f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            var scrimButton = scrim.AddComponent<Button>();
            scrimButton.transition = Selectable.Transition.None;
            scrimButton.onClick.AddListener(CloseAnimated);

            var box = NexusUiFactory.CreateBox(canvas.transform, "Settings Panel", Vector2.zero,
                new Vector2(PanelW, PanelH), NexusTheme.WithAlpha(NexusTheme.Surface, 0.98f), NexusTheme.Border);
            panel = box.GetComponent<RectTransform>();
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            box.GetComponent<Image>().raycastTarget = true;
            panelGroup = box.AddComponent<CanvasGroup>();

            // Header
            NexusUiFactory.CreateBox(panel, "Accent", new Vector2(LeftX, 36f), new Vector2(3f, 32f), NexusTheme.Gold);
            NexusUiFactory.CreateText(panel, "Title", UiText.SystemSettingsTitle,
                new Vector2(LeftX + 14f, 26f), new Vector2(600f, 48f), 26f, NexusTheme.Text,
                TextAlignmentOptions.Left, FontStyles.Bold).overflowMode = TextOverflowModes.Overflow;
            NexusUiFactory.CreatePanel(panel, "Header Divider", NexusTheme.Border,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(LeftX, -92f), new Vector2(-LeftX, -91f));

            var close = NexusUiFactory.CreateButton(panel, "Close", "×", Vector2.zero, new Vector2(44f, 44f),
                CloseAnimated, NexusTheme.SurfaceRaised, NexusTheme.Text, 26f);
            var cr = close.GetComponent<RectTransform>();
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f);
            cr.pivot = new Vector2(1f, 1f);
            cr.anchoredPosition = new Vector2(-LeftX, -28f);

            BuildDisplay(LeftX, 112f);
            BuildAudio(LeftX, 500f);
            BuildGameplay(RightX, 112f);
            BuildInterface(RightX, 420f);

            // Footer: back
            var back = NexusUiFactory.CreateButton(panel, "Back", UiText.SystemSettingsBack,
                Vector2.zero, new Vector2(200f, 48f), CloseAnimated,
                NexusTheme.SurfaceRaised, NexusTheme.Text, 14f);
            var br = back.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(1f, 0f);
            br.pivot = new Vector2(1f, 0f);
            br.anchoredPosition = new Vector2(-LeftX, 24f);

            PlayOpen();
        }

        // ---------- sections ----------

        RectTransform Section(string name, string title, float x, float y, float h)
        {
            var box = NexusUiFactory.CreateBox(panel, name, new Vector2(x, y), new Vector2(ColW, h),
                NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.7f), NexusTheme.WithAlpha(NexusTheme.Border, 0.8f));
            NexusUiFactory.CreateText(box.transform, "Title", title,
                new Vector2(20f, 14f), new Vector2(ColW - 40f, 32f), NexusTheme.FontSection, NexusTheme.Gold,
                TextAlignmentOptions.Left, FontStyles.Bold).overflowMode = TextOverflowModes.Overflow;
            return box.GetComponent<RectTransform>();
        }

        static TextMeshProUGUI RowLabel(Transform parent, string text, float y)
        {
            var label = NexusUiFactory.CreateText(parent, "Label " + text, text,
                new Vector2(20f, y - 4f), new Vector2(190f, 44f), NexusTheme.FontBody, NexusTheme.DimText,
                TextAlignmentOptions.Left);
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        Button Chip(Transform parent, string name, string label, Vector2 pos, Vector2 size, bool on, Action onClick)
        {
            var button = NexusUiFactory.CreateButton(parent, name, label, pos, size, () => onClick?.Invoke(),
                on ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.22f) : NexusTheme.Surface,
                on ? NexusTheme.Gold : NexusTheme.Text, 13f);
            var outline = button.GetComponent<Outline>() ?? button.gameObject.AddComponent<Outline>();
            outline.effectColor = on ? NexusTheme.WithAlpha(NexusTheme.Gold, 0.9f) : NexusTheme.Border;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = false;
            return button;
        }

        void Chips<T>(Transform parent, float x, float y, float chipW, float gap, IList<T> options,
            Func<T, string> label, Func<T, bool> selected, Action<T> onPick, string prefix)
        {
            for (int i = 0; i < options.Count; i++)
            {
                var option = options[i];
                Chip(parent, prefix + " " + i, label(option), new Vector2(x + i * (chipW + gap), y),
                    new Vector2(chipW, 40f), selected(option), () =>
                    {
                        onPick(option);
                        Rebuild();
                    });
            }
        }

        void BuildDisplay(float x, float y)
        {
            var s = Section("Display", UiText.SettingsDisplay, x, y, 368f);

            RowLabel(s, UiText.SettingsWindowMode, 62f);
            var modes = new[] { true, false };
            Chips(s, 210f, 60f, 140f, 8f, modes,
                m => m ? UiText.SettingsFullscreen : UiText.SettingsWindowed,
                m => m == GfGameSettings.Fullscreen,
                m => GfGameSettings.Fullscreen = m, "Window Mode");

            RowLabel(s, UiText.SettingsResolution, 118f);
            var list = GfGameSettings.AvailableResolutions();
            int idx = GfGameSettingsRules.FindResolutionIndex(list, GfGameSettings.ResolutionWidth, GfGameSettings.ResolutionHeight);
            string current = idx >= 0 ? GfGameSettingsRules.ResolutionLabel(list[idx].w, list[idx].h) : "—";
            Stepper(s, "Resolution", 210f, 116f, current,
                () => StepResolution(list, idx, -1),
                () => StepResolution(list, idx, 1));

            RowLabel(s, UiText.SettingsVSync, 174f);
            var toggles = new[] { true, false };
            Chips(s, 210f, 172f, 140f, 8f, toggles,
                t => t ? UiText.SettingsOn : UiText.SettingsOff,
                t => t == GfGameSettings.VSync,
                t => GfGameSettings.VSync = t, "VSync");

            RowLabel(s, UiText.SettingsFrameCap, 230f);
            Chips(s, 210f, 228f, 68f, 8f, GfGameSettingsRules.FrameCapOptions,
                c => c == 0 ? UiText.SettingsUnlimited : c.ToString(),
                c => c == GfGameSettings.FrameCap,
                c => GfGameSettings.FrameCap = c, "Frame Cap");

            var note = NexusUiFactory.CreateText(s, "Note",
#if UNITY_EDITOR
                UiText.SettingsDisplayEditorNote,
#else
                string.Empty,
#endif
                new Vector2(20f, 300f), new Vector2(ColW - 40f, 52f), NexusTheme.FontCaption, NexusTheme.MutedText);
            note.textWrappingMode = TextWrappingModes.Normal;
        }

        static void StepResolution(List<(int w, int h)> list, int idx, int dir)
        {
            if (list == null || list.Count == 0)
                return;
            int next = Mathf.Clamp((idx < 0 ? 0 : idx) + dir, 0, list.Count - 1);
            GfGameSettings.SetResolution(list[next].w, list[next].h);
        }

        void Stepper(Transform parent, string name, float x, float y, string value, Action prev, Action next)
        {
            Chip(parent, name + " Prev", "<", new Vector2(x, y), new Vector2(40f, 40f), false, () => { prev(); Rebuild(); });
            var box = NexusUiFactory.CreateBox(parent, name + " Value", new Vector2(x + 48f, y), new Vector2(196f, 40f),
                NexusTheme.Surface, NexusTheme.Border);
            NexusUiFactory.CreateText(box.transform, "Value", value, Vector2.zero, new Vector2(196f, 40f), 14f,
                NexusTheme.Text, TextAlignmentOptions.Center, FontStyles.Bold).overflowMode = TextOverflowModes.Overflow;
            Chip(parent, name + " Next", ">", new Vector2(x + 252f, y), new Vector2(40f, 40f), false, () => { next(); Rebuild(); });
        }

        void BuildAudio(float x, float y)
        {
            var s = Section("Audio", UiText.SettingsAudio, x, y, 272f);
            VolumeRow(s, UiText.SettingsMasterVolume, 62f, () => GfGameSettings.MasterVolume, v => GfGameSettings.MasterVolume = v);
            VolumeRow(s, UiText.SettingsMusicVolume, 130f, () => GfGameSettings.MusicVolume, v => GfGameSettings.MusicVolume = v);
            VolumeRow(s, UiText.SettingsSfxVolume, 198f, () => GfGameSettings.SfxVolume, v => GfGameSettings.SfxVolume = v);
        }

        void VolumeRow(Transform s, string label, float y, Func<float> get, Action<float> set)
        {
            RowLabel(s, label, y);
            var slider = CreateSlider(s, new Vector2(210f, y + 4f), new Vector2(220f, 28f));
            var value = NexusUiFactory.CreateText(s, "Value " + label, GfGameSettingsRules.PercentLabel(get()),
                new Vector2(440f, y), new Vector2(64f, 36f), 13f, NexusTheme.Cyan, TextAlignmentOptions.Right, FontStyles.Bold);
            value.overflowMode = TextOverflowModes.Overflow;
            slider.SetValueWithoutNotify(get());
            slider.onValueChanged.AddListener(v =>
            {
                set(v);
                value.text = GfGameSettingsRules.PercentLabel(v);
            });
        }

        static Slider CreateSlider(Transform parent, Vector2 position, Vector2 size)
        {
            var root = NexusUiFactory.CreateBox(parent, "Slider", position, size, new Color(0f, 0f, 0f, 0f));
            var track = NexusUiFactory.CreateBox(root.transform, "Track", Vector2.zero, Vector2.zero,
                NexusTheme.WithAlpha(NexusTheme.Border, 0.9f));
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
            faRt.sizeDelta = new Vector2(-12f, 6f);
            var fill = NexusUiFactory.CreateBox(fillArea.transform, "Fill", Vector2.zero, Vector2.zero, NexusTheme.Cyan);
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
            var handle = NexusUiFactory.CreateBox(handleArea.transform, "Handle", Vector2.zero, new Vector2(18f, 18f),
                NexusTheme.Text, NexusTheme.Cyan);
            var hRt = (RectTransform)handle.transform;
            var handleImage = handle.GetComponent<Image>();
            handleImage.raycastTarget = true;
            // Slider drives the handle anchors along the slide axis and stretches it on the cross axis,
            // so the visible knob is a child centred in the handle.
            hRt.anchorMin = new Vector2(0f, 0f);
            hRt.anchorMax = new Vector2(0f, 1f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(18f, 0f);
            handleImage.color = Color.clear;
            var knobOutline = handle.GetComponent<Outline>();
            if (knobOutline != null)
                knobOutline.enabled = false;
            var knob = NexusUiFactory.CreateBox(handle.transform, "Knob", Vector2.zero, new Vector2(18f, 18f),
                NexusTheme.Text, NexusTheme.Cyan);
            var kRt = (RectTransform)knob.transform;
            kRt.anchorMin = kRt.anchorMax = kRt.pivot = new Vector2(0.5f, 0.5f);
            kRt.anchoredPosition = Vector2.zero;
            kRt.sizeDelta = new Vector2(18f, 18f);

            root.GetComponent<Image>().raycastTarget = true;
            var slider = root.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        void BuildGameplay(float x, float y)
        {
            var s = Section("Gameplay", UiText.SettingsGameplay, x, y, 288f);

            RowLabel(s, UiText.SettingsBattleSpeed, 62f);
            Chips(s, 210f, 60f, 140f, 8f, GfGameSettingsRules.BattleSpeedOptions,
                v => v.ToString("0.#") + "×",
                v => Mathf.Approximately(v, GfGameSettings.BattleSpeed),
                v => GfGameSettings.BattleSpeed = v, "Battle Speed");
            Hint(s, UiText.SettingsBattleSpeedHint, 106f);

            RowLabel(s, UiText.SettingsDamageNumbers, 160f);
            var toggles = new[] { true, false };
            Chips(s, 210f, 158f, 140f, 8f, toggles,
                t => t ? UiText.SettingsOn : UiText.SettingsOff,
                t => t == GfGameSettings.DamageNumbers,
                t => GfGameSettings.DamageNumbers = t, "Damage Numbers");

            RowLabel(s, UiText.SettingsReducedMotion, 226f);
            Chips(s, 210f, 224f, 140f, 8f, toggles,
                t => t ? UiText.SettingsOn : UiText.SettingsOff,
                t => t == GfGameSettings.ReducedMotion,
                t => GfGameSettings.ReducedMotion = t, "Reduced Motion");
        }

        void BuildInterface(float x, float y)
        {
            var s = Section("Interface", UiText.SettingsInterface, x, y, 352f);

            RowLabel(s, UiText.SettingsTextSize, 62f);
            Chips(s, 210f, 60f, 92f, 8f, UiFontScaleRules.Options,
                v => UiFontScaleRules.Percent(v),
                v => Mathf.Approximately(v, UiFontScale.Current),
                v => UiFontScale.Set(v), "Font Scale");

            RowLabel(s, UiText.Language, 128f);
            var langs = new[] { false, true };
            Chips(s, 210f, 126f, 140f, 8f, langs,
                zh => zh ? UiText.LanguageChinese : UiText.LanguageEnglish,
                zh => zh == LocalizationUtil.IsSimplifiedChinese,
                zh => LocalizationUtil.SetLanguage(zh ? SystemLanguage.ChineseSimplified : SystemLanguage.English), "Language");

            Hint(s, UiText.SettingsReducedMotionHint, 196f);
        }

        static void Hint(Transform parent, string text, float y)
        {
            var hint = NexusUiFactory.CreateText(parent, "Hint", text,
                new Vector2(20f, y), new Vector2(ColW - 40f, 44f), NexusTheme.FontCaption, NexusTheme.MutedText);
            hint.textWrappingMode = TextWrappingModes.Normal;
        }

        // ---------- motion ----------

        void PlayOpen()
        {
            float sec = GfUiMotionPolicy.Seconds(GfUiMotionPolicyRules.ModalOpenSeconds);
            panelGroup.alpha = 0f;
            if (sec <= 0f)
            {
                panelGroup.alpha = 1f;
                panel.localScale = Vector3.one;
                return;
            }
            panel.localScale = Vector3.one * GfUiMotionPolicyRules.ModalStartScale;
            LMotion.Create(0f, 1f, sec).WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAlpha(panelGroup).AddTo(panel.gameObject);
            LMotion.Create(panel.localScale, Vector3.one, sec).WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(panel).AddTo(panel.gameObject);
        }

        bool closing;

        void CloseAnimated()
        {
            if (closing)
                return;
            closing = true;
            float sec = GfUiMotionPolicy.Seconds(GfUiMotionPolicyRules.ModalCloseSeconds);
            if (sec <= 0f || panelGroup == null)
            {
                Destroy(gameObject);
                return;
            }
            LMotion.Create(panelGroup.alpha, 0f, sec).WithEase(Ease.InQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() => { if (this != null) Destroy(gameObject); })
                .BindToAlpha(panelGroup).AddTo(panel.gameObject);
        }

        void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }
    }
}
