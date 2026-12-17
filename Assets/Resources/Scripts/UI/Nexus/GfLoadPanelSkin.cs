using System;
using Assets.Resources.Scripts.Main;
using Assets.Resources.Scripts.Scene;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Runtime restyle of the legacy main-menu load-save panel: Nexus surface, header with title and a
    /// small close button, list viewport between header and footer, footer with Delete (confirm dialog)
    /// and Load actions. Scene layout is not modified; everything is applied at runtime.
    /// </summary>
    internal static class GfLoadPanelSkin
    {
        public const float PanelWidth = 880f;
        public const float PanelHeight = 820f;
        public const float HeaderHeight = 88f;
        public const float FooterHeight = 92f;
        public const float SidePad = 24f;
        public const float SlotHeight = 128f;
        const string HeaderName = "Load Header";
        const string FooterName = "Load Footer";

        public static void Apply(MainMenu menu)
        {
            if (menu == null || menu.loadPanel == null)
                return;
            var panel = menu.loadPanel.transform as RectTransform;
            if (panel == null)
                return;

            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);

            var img = panel.GetComponent<Image>();
            if (img == null)
                img = panel.gameObject.AddComponent<Image>();
            img.sprite = null;
            img.color = NexusTheme.WithAlpha(NexusTheme.Surface, 0.97f);
            img.raycastTarget = true;

            var outline = panel.GetComponent<Outline>() ?? panel.gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = NexusTheme.WithAlpha(NexusTheme.Border, 1f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = false;

            BuildHeader(panel, menu);
            LayoutScroll(panel);
            BuildFooter(panel);

            var group = panel.GetComponent<CanvasGroup>();
            if (group == null)
                group = panel.gameObject.AddComponent<CanvasGroup>();
            GfUiMotion.PanelEnter(panel, group);
        }

        static void BuildHeader(RectTransform panel, MainMenu menu)
        {
            var header = panel.Find(HeaderName) as RectTransform;
            if (header == null)
            {
                var go = NexusUiFactory.CreatePanel(panel, HeaderName, Color.clear,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                header = go.GetComponent<RectTransform>();
            }
            header.offsetMin = new Vector2(0f, -HeaderHeight);
            header.offsetMax = Vector2.zero;

            if (header.Find("Title") == null)
            {
                NexusUiFactory.CreateText(header, "Title", UiText.LoadPanelTitle,
                    new Vector2(SidePad + 8f, 18f), new Vector2(520f, 40f), NexusTheme.FontPageTitle,
                    NexusTheme.Text, TextAlignmentOptions.Left, FontStyles.Bold);
                var hint = NexusUiFactory.CreateText(header, "Hint", UiText.LoadPanelHint,
                    new Vector2(SidePad + 8f, 56f), new Vector2(620f, 26f), NexusTheme.FontBodySmall,
                    NexusTheme.MutedText, TextAlignmentOptions.Left);
                hint.overflowMode = TextOverflowModes.Overflow;

                var accent = NexusUiFactory.CreateBox(header, "Accent", new Vector2(SidePad, 24f),
                    new Vector2(3f, 28f), NexusTheme.Gold);

                var divider = NexusUiFactory.CreatePanel(header, "Divider", NexusTheme.Border,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(SidePad, 0f), new Vector2(-SidePad, 1f));
            }

            StyleCloseButton(panel, menu, header);
        }

        static void StyleCloseButton(RectTransform panel, MainMenu menu, RectTransform header)
        {
            if (menu.buttonCloseLoadPanel == null)
                return;
            var close = menu.buttonCloseLoadPanel.transform as RectTransform;
            close.SetParent(header, false);
            close.anchorMin = close.anchorMax = new Vector2(1f, 1f);
            close.pivot = new Vector2(1f, 1f);
            close.anchoredPosition = new Vector2(-SidePad, -22f);
            close.sizeDelta = new Vector2(44f, 44f);

            var img = close.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.color = NexusTheme.SurfaceRaised;
            }
            var outline = close.GetComponent<Outline>() ?? close.gameObject.AddComponent<Outline>();
            outline.effectColor = NexusTheme.Border;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = false;

            foreach (var child in close.GetComponentsInChildren<Image>(true))
            {
                if (child.transform != close)
                    child.enabled = false;
            }

            var label = close.Find("Close Glyph")?.GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = NexusUiFactory.CreateText(close, "Close Glyph", "×",
                    Vector2.zero, new Vector2(44f, 44f), 26f, NexusTheme.Text,
                    TextAlignmentOptions.Center, FontStyles.Bold);
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = lr.offsetMax = Vector2.zero;
                label.overflowMode = TextOverflowModes.Overflow;
            }

            if (close.GetComponent<NexusUiMotion>() == null)
                close.gameObject.AddComponent<NexusUiMotion>();
        }

        static void LayoutScroll(RectTransform panel)
        {
            var scroll = panel.Find("LoadScrollView") as RectTransform;
            if (scroll == null)
                return;
            scroll.anchorMin = Vector2.zero;
            scroll.anchorMax = Vector2.one;
            scroll.pivot = new Vector2(0.5f, 0.5f);
            scroll.offsetMin = new Vector2(SidePad, FooterHeight);
            scroll.offsetMax = new Vector2(-SidePad, -HeaderHeight - 8f);

            var img = scroll.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = null;
                img.color = Color.clear;
            }

            var content = scroll.Find("Viewport/Content");
            var layout = content != null ? content.GetComponent<VerticalLayoutGroup>() : null;
            if (layout != null)
            {
                layout.padding = new RectOffset(4, 4, 8, 8);
                layout.spacing = 10f;
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true;
                layout.childForceExpandWidth = true;
            }
        }

        static void BuildFooter(RectTransform panel)
        {
            var footer = panel.Find(FooterName) as RectTransform;
            if (footer == null)
            {
                var go = NexusUiFactory.CreatePanel(panel, FooterName, NexusTheme.Surface,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
                footer = go.GetComponent<RectTransform>();
            }
            footer.offsetMin = Vector2.zero;
            footer.offsetMax = new Vector2(0f, FooterHeight);

            if (footer.Find("Divider") == null)
            {
                NexusUiFactory.CreatePanel(footer, "Divider", NexusTheme.Border,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(SidePad, -1f), new Vector2(-SidePad, 0f));
            }

            // Delete button (created by GameLoadManager) moves into the footer, left side.
            var delete = panel.Find("Delete Save") as RectTransform;
            if (delete != null)
            {
                delete.SetParent(footer, false);
                delete.anchorMin = delete.anchorMax = new Vector2(0f, 0.5f);
                delete.pivot = new Vector2(0f, 0.5f);
                delete.anchoredPosition = new Vector2(SidePad + 4f, 0f);
                delete.sizeDelta = new Vector2(200f, 48f);
            }

            if (footer.Find("Load Selected") == null)
            {
                var load = NexusUiFactory.CreateButton(footer, "Load Selected", UiText.LoadEnterGame,
                    Vector2.zero, new Vector2(240f, 48f), EnterSelected,
                    NexusTheme.Gold, NexusTheme.Background, 15f);
                var lr = load.GetComponent<RectTransform>();
                lr.anchorMin = lr.anchorMax = new Vector2(1f, 0.5f);
                lr.pivot = new Vector2(1f, 0.5f);
                lr.anchoredPosition = new Vector2(-SidePad - 4f, 0f);
            }
        }

        public static void RefreshEmptyState(Transform panel, bool empty)
        {
            if (panel == null)
                return;
            var label = panel.Find("Empty Saves")?.GetComponent<TextMeshProUGUI>();
            if (label == null && empty)
            {
                label = NexusUiFactory.CreateText(panel, "Empty Saves", UiText.LoadEmpty,
                    Vector2.zero, new Vector2(600f, 40f), NexusTheme.FontBody, NexusTheme.MutedText,
                    TextAlignmentOptions.Center);
                var rt = label.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 40f);
            }
            if (label != null)
                label.gameObject.SetActive(empty);
        }

        static void EnterSelected()
        {
            var manager = GameLoadManager.Instance;
            if (manager == null || !manager.HasSelection)
                return;
            LoadingOverlay.LoadScene(nameof(SceneLoader.SceneName.MainScene));
        }
    }
}
