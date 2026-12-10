using System.Collections.Generic;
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

            var items = new List<VisualElement>();

            var subtitle = new Label("Thornfield") { name = "subtitle" };
            subtitle.AddToClassList(UiKit.Subtitle);
            Add(root, subtitle, items);

            var body = new Label("A demo of the NPC engine. Press Tab to tour the style kit.") { name = "body" };
            body.AddToClassList(UiKit.Body);
            Add(root, body, items);

            var panel = new VisualElement { name = "panel" };
            panel.AddToClassList(UiKit.Panel);
            root.Add(panel);

            var card = PortraitCard.Build("mira_innkeeper");
            Add(panel, card, items);

            var talk = new Button { name = "talk", text = "Talk" };
            talk.AddToClassList(UiKit.Button);
            Add(panel, talk, items);

            var leave = new Button { name = "leave", text = "Leave" };
            leave.AddToClassList(UiKit.ButtonAlt);
            Add(panel, leave, items);

            var badge = new Label("Curious") { name = "badge" };
            badge.AddToClassList(UiKit.Badge);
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
    }
}
