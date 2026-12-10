namespace NpcDemo.Presentation.UI
{
    /// <summary>
    /// Class names and resource paths for the NpcDemo UI style kit (G9.1a). The stylesheet
    /// <c>Resources/UiKit.uss</c> mirrors these class names; every colour and size lives
    /// in its <c>:root</c> block.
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
    }
}
