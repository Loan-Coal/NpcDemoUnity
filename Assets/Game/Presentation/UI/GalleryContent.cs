using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace NpcDemo.Presentation.UI
{
    /// <summary>
    /// Builds the showcase tree for the UI style kit into a root element and returns the
    /// ordered, focusable elements the gallery steps through by keyboard (G9.1a).
    /// </summary>
    public static class GalleryContent
    {
        public static List<VisualElement> Build(VisualElement root)
        {
            root.AddToClassList(UiKit.Root);
            root.style.flexGrow = 1f;
            root.style.backgroundColor = UiKit.Background;
            Pad(root, UiKit.Pad * 2);

            var items = new List<VisualElement>();

            var subtitle = new Label("Thornfield") { name = "subtitle" };
            subtitle.AddToClassList(UiKit.Subtitle);
            subtitle.style.color = UiKit.Accent;
            subtitle.style.fontSize = UiKit.SubtitleSize;
            subtitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            subtitle.style.marginBottom = 8;
            Add(root, subtitle, items);

            var body = new Label("A demo of the NPC engine. Press Tab to tour the style kit.") { name = "body" };
            body.AddToClassList(UiKit.Body);
            body.style.color = UiKit.Text;
            body.style.fontSize = UiKit.BodySize;
            body.style.whiteSpace = WhiteSpace.Normal;
            body.style.marginBottom = UiKit.Pad;
            Add(root, body, items);

            var panel = new VisualElement { name = "panel" };
            panel.AddToClassList(UiKit.Panel);
            StylePanel(panel);
            root.Add(panel);

            var card = PortraitCard.Build("mira_innkeeper");
            Add(panel, card, items);

            var talk = new Button { name = "talk", text = "Talk" };
            talk.AddToClassList(UiKit.Button);
            StyleButton(talk, UiKit.Frame);
            Add(panel, talk, items);

            var leave = new Button { name = "leave", text = "Leave" };
            leave.AddToClassList(UiKit.ButtonAlt);
            StyleButton(leave, Color.clear);
            Add(panel, leave, items);

            var badge = new Label("Curious") { name = "badge" };
            badge.AddToClassList(UiKit.Badge);
            StyleBadge(badge);
            Add(panel, badge, items);

            for (int i = 0; i < items.Count; i++)
            {
                items[i].focusable = true;
                items[i].tabIndex = i + 1;
            }
            return items;
        }

        static void Add(VisualElement parent, VisualElement child, List<VisualElement> items)
        {
            parent.Add(child);
            items.Add(child);
        }

        static void StylePanel(VisualElement panel)
        {
            panel.style.flexDirection = FlexDirection.Row;
            panel.style.alignItems = Align.Center;
            panel.style.backgroundColor = UiKit.PanelFill;
            Pad(panel, UiKit.Pad);
            Border(panel, UiKit.Frame, UiKit.FrameWidth, UiKit.Radius);
        }

        static void StyleButton(Button button, Color fill)
        {
            button.style.color = UiKit.Text;
            button.style.backgroundColor = fill;
            button.style.marginLeft = UiKit.Pad;
            button.style.paddingLeft = button.style.paddingRight = 16;
            button.style.paddingTop = button.style.paddingBottom = 8;
            Border(button, UiKit.Frame, UiKit.FrameWidth, UiKit.Radius);
        }

        static void StyleBadge(Label badge)
        {
            badge.style.color = UiKit.Background;
            badge.style.backgroundColor = UiKit.Accent;
            badge.style.marginLeft = UiKit.Pad;
            badge.style.paddingLeft = badge.style.paddingRight = 10;
            badge.style.paddingTop = badge.style.paddingBottom = 4;
            Radius(badge, UiKit.Radius);
        }

        static void Pad(VisualElement e, int p)
        {
            e.style.paddingLeft = e.style.paddingRight = e.style.paddingTop = e.style.paddingBottom = p;
        }

        static void Border(VisualElement e, Color colour, int width, int radius)
        {
            e.style.borderLeftColor = e.style.borderRightColor =
                e.style.borderTopColor = e.style.borderBottomColor = colour;
            e.style.borderLeftWidth = e.style.borderRightWidth =
                e.style.borderTopWidth = e.style.borderBottomWidth = width;
            Radius(e, radius);
        }

        static void Radius(VisualElement e, int radius)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius =
                e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
        }
    }
}
