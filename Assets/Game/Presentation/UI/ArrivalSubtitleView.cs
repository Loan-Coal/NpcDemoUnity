using UnityEngine;
using UnityEngine.UIElements;

namespace NpcDemo.Presentation.UI
{
    /// <summary>Draws <see cref="ArrivalSubtitle"/> with UI Toolkit and the kit's subtitle class.</summary>
    [RequireComponent(typeof(UIDocument), typeof(ArrivalSubtitle))]
    public sealed class ArrivalSubtitleView : MonoBehaviour
    {
        const int PanelSortingOrder = 90;

        UIDocument _document = null!;
        ArrivalSubtitle _subtitle = null!;
        PanelSettings? _panelSettings;
        Label? _label;

        void Awake()
        {
            _document = GetComponent<UIDocument>();
            _subtitle = GetComponent<ArrivalSubtitle>();
        }

        void OnDestroy()
        {
            if (_panelSettings != null) Destroy(_panelSettings);
        }

        void Update()
        {
            if (_label == null && !Build()) return;
            _label!.text = _subtitle.Text;
            _label.style.display = _subtitle.IsVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        bool Build()
        {
            if (_panelSettings == null)
            {
                _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                _panelSettings.name = "ArrivalSubtitlePanel";
                var theme = Resources.Load<ThemeStyleSheet>(UiKit.ThemeResource);
                if (theme != null) _panelSettings.themeStyleSheet = theme;
                _panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
                _panelSettings.sortingOrder = PanelSortingOrder;
                _document.panelSettings = _panelSettings;
            }
            var root = _document.rootVisualElement;
            if (root == null) return false;
            var kit = Resources.Load<StyleSheet>(UiKit.KitResource);
            if (kit != null) root.styleSheets.Add(kit);
            root.pickingMode = PickingMode.Ignore;
            root.style.justifyContent = Justify.FlexEnd;
            root.style.alignItems = Align.Center;
            _label = new Label { pickingMode = PickingMode.Ignore };
            _label.AddToClassList(UiKit.Subtitle);
            root.Add(_label);
            return true;
        }
    }
}
