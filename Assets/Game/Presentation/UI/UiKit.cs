using UnityEngine;

namespace NpcDemo.Presentation.UI
{
    /// <summary>
    /// Names, palette and metrics for the NpcDemo UI style kit (G9.1a). The stylesheet
    /// <c>Resources/UiKit.uss</c> mirrors these class names; code also applies the colours
    /// inline from here so a headless render reflects the theme without loading the USS.
    /// </summary>
    public static class UiKit
    {
        // USS class names — kept in sync with Resources/UiKit.uss (UiKitStyleSheetTests).
        public const string Root      = "npc-gallery";
        public const string Panel     = "npc-panel";
        public const string Subtitle  = "npc-subtitle";
        public const string Body      = "npc-body";
        public const string Button    = "npc-button";
        public const string ButtonAlt = "npc-button--alt";
        public const string Badge     = "npc-badge";
        public const string Card      = "npc-card";
        public const string CardImage = "npc-card__image";
        public const string CardName  = "npc-card__name";
        public const string Focused   = "is-focused";

        // Resource paths (under Assets/Game/Presentation/UI/Resources).
        public const string ThemeResource = "NpcRuntimeTheme";
        public const string KitResource   = "UiKit";

        // Palette: warm candle-lit medieval.
        public static readonly Color Background   = Hex(0x1b, 0x17, 0x10);
        public static readonly Color PanelFill    = Hex(0x2a, 0x22, 0x19);
        public static readonly Color Frame        = Hex(0x7a, 0x5c, 0x34);
        public static readonly Color Text         = Hex(0xe8, 0xdc, 0xc5);
        public static readonly Color Accent       = Hex(0xd9, 0xb3, 0x6c);
        public static readonly Color FocusOutline = Hex(0xff, 0xd7, 0x7a);
        public static readonly Color Placeholder  = Hex(0x4a, 0x3d, 0x2c);

        // Metrics (px).
        public const int FrameWidth   = 2;
        public const int FocusWidth   = 3;
        public const int Radius       = 6;
        public const int Pad          = 12;
        public const int SubtitleSize = 26;
        public const int BodySize     = 15;
        public const int CardWidth    = 160;
        public const int CardHeight   = 200;

        static Color Hex(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);
    }
}
