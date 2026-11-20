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

            StyleBackground(menu);
            StyleMenuPanel(menu);
            StyleEntryButtons(menu);
            StyleLoadPanel(menu);
            WireQuit(menu);
        }

        static void StyleBackground(MainMenu menu)
        {
            var bg = menu.GetComponent<Image>();
            if (bg != null)
            {
                // Keep the cinematic plate but pull it into the Nexus night palette.
                bg.color = new Color(0.45f, 0.55f, 0.75f, 1f);
            }

            var canvas = menu.GetComponentInParent<Canvas>();
            if (canvas == null)
                return;

            var starGo = new GameObject("Starfield", typeof(RectTransform), typeof(Image));
            starGo.transform.SetParent(canvas.transform, false);
            starGo.transform.SetAsFirstSibling();
            var rt = starGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = starGo.GetComponent<Image>();
            img.raycastTarget = false;
            img.color = Color.white;
            var sprite = UnityEngine.Resources.Load<Sprite>(UiChromeRules.StarfieldResourcePath);
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = false;
            }
            else
            {
                img.color = NexusTheme.WithAlpha(NexusTheme.Background, 0.92f);
            }

            // Soft vignette over the starfield so brand + buttons stay readable.
            var veil = NexusUiFactory.CreatePanel(
                canvas.transform,
                "Starfield Veil",
                NexusTheme.WithAlpha(NexusTheme.Background, 0.42f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            veil.transform.SetSiblingIndex(1);
        }

        static void StyleMenuPanel(MainMenu menu)
        {
            var panel = menu.transform.parent != null
                ? menu.transform.parent.Find("MenuPanel")
                : null;
            if (panel == null)
                panel = GameObject.Find("MenuPanel")?.transform;
            if (panel == null)
                return;

            var img = panel.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.color = NexusTheme.WithAlpha(NexusTheme.Surface, 0.92f);
            }

            var outline = panel.GetComponent<Outline>() ?? panel.gameObject.AddComponent<Outline>();
            outline.effectColor = NexusTheme.Border;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = false;

            var rt = panel as RectTransform;
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(UiChromeRules.MenuPanelWidth, UiChromeRules.MenuPanelHeight);
                GfUiScreenMotion.PlayPanelEnter(rt);
            }
        }

        static void StyleEntryButtons(MainMenu menu)
        {
            StyleButton(menu.buttonNewGame, UiText.MainMenuNewGame, NexusButtonRole.Primary);
            StyleButton(menu.buttonLoad, UiText.MainMenuLoad, NexusButtonRole.Secondary);
            StyleButton(menu.buttonSettings, UiText.MainMenuSettings, NexusButtonRole.Secondary);

            var quit = GameObject.Find("ButtonQuit")?.GetComponent<Button>();
            if (quit != null)
                StyleButton(quit, UiText.MainMenuQuit, NexusButtonRole.Danger);

            RelayoutMenuButtons(menu);
        }

        static void RelayoutMenuButtons(MainMenu menu)
        {
            var panel = GameObject.Find("MenuPanel")?.transform as RectTransform;
            if (panel == null)
                return;

            var buttons = new[]
            {
                menu.buttonLoad,
                menu.buttonNewGame,
                menu.buttonSettings,
                GameObject.Find("ButtonQuit")?.GetComponent<Button>()
            };

            float y = 28f;
            float w = UiChromeRules.MenuButtonWidth;
            float h = UiChromeRules.MenuButtonHeight;
            float gap = UiChromeRules.MenuButtonGap;
            float x = (panel.rect.width - w) * 0.5f;
            if (x < 16f) x = 20f;

            foreach (var btn in buttons)
            {
                if (btn == null) continue;
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(x, -y);
                rt.sizeDelta = new Vector2(w, h);
                y += h + gap;

                if (btn.GetComponent<NexusUiMotion>() == null)
                {
                    var motion = btn.gameObject.AddComponent<NexusUiMotion>();
                    motion.Press = true;
                    motion.Appear = true;
                }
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
            if (menu.loadPanel == null)
                return;

            var img = menu.loadPanel.GetComponent<Image>();
            if (img != null)
                img.color = NexusTheme.WithAlpha(NexusTheme.Surface, 0.96f);

            var outline = menu.loadPanel.GetComponent<Outline>() ?? menu.loadPanel.AddComponent<Outline>();
            outline.effectColor = NexusTheme.Gold;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            if (menu.buttonCloseLoadPanel != null)
            {
                var closeImg = menu.buttonCloseLoadPanel.GetComponent<Image>();
                if (closeImg != null)
                    closeImg.color = NexusTheme.WithAlpha(NexusTheme.Red, 0.85f);
            }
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
