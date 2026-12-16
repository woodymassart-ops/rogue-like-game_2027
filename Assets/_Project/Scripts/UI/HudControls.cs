using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public static class HudControls
    {
        public static Label Number(string value, string size = "hudValue")
        {
            var label = new Label(value);
            label.AddToClassList(size);
            return label;
        }

        public static Button ActionButton(string caption, Action click, bool primary = false)
        {
            var button = new Button(click) { text = caption };
            button.AddToClassList("hudButton");
            button.EnableInClassList("hudPrimary", primary);
            return button;
        }

        public static Button Synergy(string symbol, int count, int threshold, int tier, Action inspect, int levels = 3)
        {
            var badge = ActionButton("", inspect);
            badge.AddToClassList("hudBadge");
            badge.AddToClassList("tier" + Mathf.Clamp(tier, 0, 3));
            badge.Add(new Label(symbol));
            badge.Add(Number($"{count}/{threshold}", "hudBody"));
            badge.Add(new Label(new string('●', Mathf.Clamp(tier, 0, levels)) +
                new string('○', levels - Mathf.Clamp(tier, 0, levels))));
            return badge;
        }

        public static Button Reserve(Texture2D portrait, string description, Action select)
        {
            var slot = ActionButton("", select);
            slot.tooltip = description;
            slot.AddToClassList("hudSlot");
            slot.EnableInClassList("occupied", portrait != null);
            if (portrait != null) slot.style.backgroundImage = portrait;
            return slot;
        }

        public static VisualElement Resource(string symbol, int amount)
        {
            var chip = new VisualElement();
            chip.AddToClassList("hudChip");
            chip.Add(new Label(symbol));
            chip.Add(Number(amount.ToString()));
            return chip;
        }

        public static Button Drawer(string caption, VisualElement body)
        {
            bool open = false;
            body.style.display = DisplayStyle.None;
            var toggle = ActionButton(caption + " ▼", null);
            toggle.clicked += () =>
            {
                open = !open;
                body.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                toggle.text = caption + (open ? " ▲" : " ▼");
            };
            return toggle;
        }

        public static Rect Place(Rect bounds, Rect anchor, Vector2 desired)
        {
            float width = Mathf.Min(bounds.width, desired.x);
            float height = Mathf.Min(bounds.height, desired.y);
            float x = anchor.xMax + 8;
            if (x + width > bounds.xMax) x = anchor.xMin - width - 8;
            return new Rect(Mathf.Clamp(x, bounds.xMin, bounds.xMax - width),
                Mathf.Clamp(anchor.yMin, bounds.yMin, bounds.yMax - height), width, height);
        }

        public static ScrollView Card(VisualElement area, VisualElement anchor, Vector2 size)
        {
            var card = new ScrollView();
            card.AddToClassList("hudCard");
            area.Add(card);
            void Align(GeometryChangedEvent evt)
            {
                var rect = Place(area.contentRect, area.WorldToLocal(anchor.worldBound), size);
                card.style.left = rect.x;
                card.style.top = rect.y;
                card.style.width = rect.width;
                card.style.height = rect.height;
            }
            area.RegisterCallback<GeometryChangedEvent>(Align);
            anchor.RegisterCallback<GeometryChangedEvent>(Align);
            card.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                area.UnregisterCallback<GeometryChangedEvent>(Align);
                anchor.UnregisterCallback<GeometryChangedEvent>(Align);
            });
            Align(null);
            return card;
        }
    }
}
