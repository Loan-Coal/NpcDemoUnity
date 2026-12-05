using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace NpcDemo.Presentation.UI
{
    /// <summary>
    /// Builds a portrait-card element (image over a name) for one NPC. The image comes from a
    /// promoted body at <c>Assets/Art/Characters/&lt;id&gt;/portrait.png</c> when it exists,
    /// otherwise a flat placeholder tint (real bodies arrive in G7.2b).
    /// </summary>
    public static class PortraitCard
    {
        public static VisualElement Build(string npcId, Texture2D portrait = null)
        {
            var card = new VisualElement { name = $"card-{npcId}" };
            card.AddToClassList(UiKit.Card);
            StyleCard(card);

            var image = new Image { name = "portrait", scaleMode = ScaleMode.ScaleAndCrop };
            image.AddToClassList(UiKit.CardImage);
            image.style.flexGrow = 1f;
            var tex = portrait != null ? portrait : TryLoadPortrait(npcId);
            if (tex != null) image.image = tex;
            else image.style.backgroundColor = UiKit.Placeholder;
            card.Add(image);

            var label = new Label(DisplayName(npcId)) { name = "name" };
            label.AddToClassList(UiKit.CardName);
            label.style.color = UiKit.Text;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.paddingTop = 4;
            label.style.paddingBottom = 4;
            card.Add(label);

            return card;
        }

        static void StyleCard(VisualElement card)
        {
            card.style.width = UiKit.CardWidth;
            card.style.height = UiKit.CardHeight;
            card.style.overflow = Overflow.Hidden;
            card.style.marginRight = UiKit.Pad;
            Border(card, UiKit.Frame, UiKit.FrameWidth, UiKit.Radius);
        }

        static void Border(VisualElement e, Color colour, int width, int radius)
        {
            e.style.borderLeftColor = e.style.borderRightColor =
                e.style.borderTopColor = e.style.borderBottomColor = colour;
            e.style.borderLeftWidth = e.style.borderRightWidth =
                e.style.borderTopWidth = e.style.borderBottomWidth = width;
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius =
                e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
        }

        static Texture2D TryLoadPortrait(string npcId)
        {
            var root = Path.GetDirectoryName(Application.dataPath);
            var path = Path.Combine(root, "Assets", "Art", "Characters", npcId, "portrait.png");
            if (!File.Exists(path)) return null;
            var tex = new Texture2D(2, 2);
            return tex.LoadImage(File.ReadAllBytes(path)) ? tex : null;
        }

        static string DisplayName(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return "NPC";
            var head = npcId.Split('_')[0];
            return char.ToUpperInvariant(head[0]) + head.Substring(1);
        }
    }
}
