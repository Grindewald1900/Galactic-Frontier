using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Main;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Replaces the legacy white MainMenu button skin with Nexus theme tokens,
    /// dims the old plate, and layers a placeholder starfield.
    /// Preserves MainMenu listeners; wires Quit if present.
    /// </summary>
    public static class MainMenuSkin
    {
        const string MarkerName = "Main Menu Skin";

        public static void Apply()
        {
            if (GameObject.Find(MarkerName) != null)
                return;

            var menu = Object.FindFirstObjectByType<MainMenu>();
            if (menu == null)
                return;

            var marker = new GameObject(MarkerName);
            marker.transform.SetParent(menu.transform, false);

            // Space background art is kept exactly as authored (no tint, no starfield overlay).
            StyleMenuPanel(menu);
            StyleEntryButtons(menu);
            StyleLoadPanel(menu);
            WireQuit(menu);
            WireSettings(menu);
        }

        static void WireSettings(MainMenu menu)
        {
            if (menu.buttonSettings == null)
                return;
            menu.buttonSettings.onClick.RemoveAllListeners();
            menu.buttonSettings.onClick.AddListener(() => SystemSettingsOverlay.Open(menu.transform));
        }

        static void StyleMenuPanel(MainMenu menu)
        {
            var panel = FindMenuPanel(menu);
            if (panel == null)
                return;

            var img = panel.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.color = Color.clear;
                img.raycastTarget = false;
            }

            var outline = panel.GetComponent<Outline>();
            if (outline != null)
                outline.enabled = false;

            var layout = panel.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
                layout.enabled = false;

            // Left column under the branding (brand left 116, tagline ends ~264).
            panel.anchorMin = new Vector2(0f, 1f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(MenuColumnX, -MenuColumnTop);
            panel.sizeDelta = new Vector2(MenuColumnWidth, 4 * MenuButtonHeight + 3 * MenuButtonGap + MenuQuitGap);
        }

        static RectTransform FindMenuPanel(MainMenu menu)
        {
            var panel = menu.transform.parent != null
                ? menu.transform.parent.Find("MenuPanel")
                : null;
            if (panel == null)
                panel = GameObject.Find("MenuPanel")?.transform;
            return panel as RectTransform;
        }

        static void StyleEntryButtons(MainMenu menu)
        {
            StyleButton(menu.buttonNewGame, UiText.MainMenuNewGame, NexusButtonRole.Secondary);
            StyleButton(menu.buttonLoad, UiText.MainMenuLoad, NexusButtonRole.Secondary);
            StyleButton(menu.buttonSettings, UiText.MainMenuSettings, NexusButtonRole.Secondary);

            var quit = GameObject.Find("ButtonQuit")?.GetComponent<Button>();
            if (quit != null)
                StyleButton(quit, UiText.MainMenuQuit, NexusButtonRole.Danger);

            RelayoutMenuButtons(menu);
        }

        const float MenuColumnX = 116f;
        const float MenuColumnTop = 320f;
        const float MenuColumnWidth = 400f;
        const float MenuButtonHeight = 60f;
        const float MenuButtonGap = 12f;
        const float MenuQuitGap = 20f;

        static void RelayoutMenuButtons(MainMenu menu)
        {
            var panel = FindMenuPanel(menu);
            if (panel == null)
                return;

            var buttons = new[]
            {
                menu.buttonNewGame,
                menu.buttonLoad,
                menu.buttonSettings,
                GameObject.Find("ButtonQuit")?.GetComponent<Button>()
            };

            float y = 0f;
            for (int i = 0; i < buttons.Length; i++)
            {
                var btn = buttons[i];
                if (btn == null) continue;
                if (i == buttons.Length - 1)
                    y += MenuQuitGap;
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(0f, -y);
                rt.sizeDelta = new Vector2(MenuColumnWidth, MenuButtonHeight);
                y += MenuButtonHeight + MenuButtonGap;

                StyleMenuRow(btn, i == 0, i == buttons.Length - 1);

                if (btn.GetComponent<NexusUiMotion>() == null)
                {
                    var motion = btn.gameObject.AddComponent<NexusUiMotion>();
                    motion.Press = true;
                    motion.Appear = true;
                }
            }
        }

        /// <summary>Consistent menu row: dark glass plate, 3 px left accent, left-aligned label.</summary>
        static void StyleMenuRow(Button btn, bool primary, bool quit)
        {
            var image = btn.GetComponent<Image>();
            Color accent = primary ? NexusTheme.Gold : quit ? NexusTheme.DimText : NexusTheme.Cyan;
            Color fill = NexusTheme.Surface;
            if (image != null)
            {
                image.sprite = null;
                image.type = Image.Type.Simple;
                image.color = fill;
            }

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;

            var border = btn.GetComponent<Outline>() ?? btn.gameObject.AddComponent<Outline>();
            border.effectColor = NexusTheme.WithAlpha(NexusTheme.Border, 0.9f);
            border.effectDistance = new Vector2(1f, -1f);
            border.useGraphicAlpha = false;

            var bar = btn.transform.Find("Accent") as RectTransform;
            if (bar == null)
            {
                var barGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
                barGo.transform.SetParent(btn.transform, false);
                bar = barGo.GetComponent<RectTransform>();
            }
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 0.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(3f, 0f);
            var barImg = bar.GetComponent<Image>();
            barImg.color = accent;
            barImg.raycastTarget = false;

            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.alignment = TextAlignmentOptions.Left;
                var tr = tmp.rectTransform;
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = new Vector2(28f, 0f);
                tr.offsetMax = new Vector2(-16f, 0f);
                tmp.color = primary ? NexusTheme.Gold : quit ? NexusTheme.DimText : NexusTheme.Text;
                tmp.characterSpacing = 4f;
            }
        }

        static void StyleButton(Button button, string label, NexusButtonRole role)
        {
            if (button == null)
                return;

            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = null;
                image.type = Image.Type.Simple;
            }

            var tmp = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.text = label;
                GfScaledText.Attach(tmp, NexusTheme.FontButton);
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
                if (NexusUiFactory.GetRuntimeFont() != null)
                    tmp.font = NexusUiFactory.GetRuntimeFont();
            }

            NexusButtonStyles.Apply(button, image, tmp, role);
        }

        static void StyleLoadPanel(MainMenu menu)
        {
            GfLoadPanelSkin.Apply(menu);
        }

        static void WireQuit(MainMenu menu)
        {
            var quit = GameObject.Find("ButtonQuit")?.GetComponent<Button>();
            if (quit == null)
                return;
            quit.onClick.RemoveAllListeners();
            quit.onClick.AddListener(QuitApp);
        }

        static void QuitApp()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
