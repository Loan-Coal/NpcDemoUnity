using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace NpcDemo.Presentation.UI
{
    /// <summary>
    /// Shows every element of the NpcDemo UI style kit (G9.1a) in a UI Toolkit panel and
    /// steps focus through them by keyboard (Tab / Shift+Tab). Renders the panel to a
    /// RenderTexture so a headless session can capture a review still.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class UiGallery : MonoBehaviour
    {
        const int RenderWidth = 1280;
        const int RenderHeight = 720;

        UIDocument _document;
        PanelSettings _panelSettings;
        RenderTexture _renderTexture;
        readonly List<VisualElement> _items = new();
        int _focused = -1;

        /// <summary>The style-kit elements, in keyboard-navigation order.</summary>
        public IReadOnlyList<VisualElement> Items => _items;

        /// <summary>Index of the focused element, or -1 before the gallery is built.</summary>
        public int FocusedIndex => _focused;

        /// <summary>The focused element, or null before the gallery is built.</summary>
        public VisualElement Focused =>
            _focused >= 0 && _focused < _items.Count ? _items[_focused] : null;

        /// <summary>True when a graphics device is present and the panel renders to a texture.</summary>
        public bool CanCapture => _renderTexture != null;

        void Start() => Build();

        void Build()
        {
            if (_items.Count > 0) return;
            _document = GetComponent<UIDocument>();
            _panelSettings = CreatePanelSettings();
            _document.panelSettings = _panelSettings;

            var root = _document.rootVisualElement;
            if (root == null) return; // panel not ready; retried next frame by Start on re-enable

            var kit = Resources.Load<StyleSheet>(UiKit.KitResource);
            if (kit != null) root.styleSheets.Add(kit);

            _items.AddRange(GalleryContent.Build(root));
            SetFocus(0);
        }

        PanelSettings CreatePanelSettings()
        {
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.name = "NpcGalleryPanel";
            var theme = Resources.Load<ThemeStyleSheet>(UiKit.ThemeResource);
            if (theme != null) ps.themeStyleSheet = theme;
            ps.scaleMode = PanelScaleMode.ConstantPixelSize;
            ps.clearColor = true;
            ps.colorClearValue = UiKit.Background;
            _renderTexture = TryCreateRenderTexture();
            if (_renderTexture != null) ps.targetTexture = _renderTexture;
            return ps;
        }

        static RenderTexture TryCreateRenderTexture()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var rt = new RenderTexture(RenderWidth, RenderHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "NpcGalleryRT"
            };
            return rt.Create() ? rt : null;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _items.Count == 0) return;
            if (!keyboard.tabKey.wasPressedThisFrame) return;
            bool back = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (back) FocusPrevious(); else FocusNext();
        }

        /// <summary>Moves focus to the next style-kit element (wraps).</summary>
        public void FocusNext() => SetFocus(_focused + 1);

        /// <summary>Moves focus to the previous style-kit element (wraps).</summary>
        public void FocusPrevious() => SetFocus(_focused - 1);

        void SetFocus(int index)
        {
            if (_items.Count == 0) return;
            if (_focused >= 0 && _focused < _items.Count)
                _items[_focused].RemoveFromClassList(UiKit.Focused);

            _focused = ((index % _items.Count) + _items.Count) % _items.Count;
            var element = _items[_focused];
            element.AddToClassList(UiKit.Focused);
            Outline(element, UiKit.FocusOutline, UiKit.FocusWidth);
            element.Focus();
        }

        static void Outline(VisualElement e, Color colour, int width)
        {
            e.style.borderLeftColor = e.style.borderRightColor =
                e.style.borderTopColor = e.style.borderBottomColor = colour;
            e.style.borderLeftWidth = e.style.borderRightWidth =
                e.style.borderTopWidth = e.style.borderBottomWidth = width;
        }

        /// <summary>Reads the rendered panel and writes it as a PNG. False (with reason) on failure.</summary>
        public bool SaveCaptureToPng(string path, out string error)
        {
            error = null;
            if (_renderTexture == null) { error = "no render texture (no graphics device)"; return false; }
            try
            {
                var previous = RenderTexture.active;
                RenderTexture.active = _renderTexture;
                var tex = new Texture2D(_renderTexture.width, _renderTexture.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, _renderTexture.width, _renderTexture.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;

                var png = tex.EncodeToPNG();
                Destroy(tex);

                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(path, png);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        void OnDestroy()
        {
            if (_renderTexture != null) { _renderTexture.Release(); Destroy(_renderTexture); }
            if (_panelSettings != null) Destroy(_panelSettings);
        }
    }
}
