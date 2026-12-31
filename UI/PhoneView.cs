using S1API.Utils;
using ScheduleOne.DevUtilities;
using ScheduleOne.UI.Phone.Messages;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SamsonAI;

// PhoneApp rotates the 1201 x 655 AppsCanvas into portrait. Normalize both axes
// against that content rectangle and leave the native phone chrome alone.
internal sealed class PhoneView
{
    internal static readonly Color Ink = new(.035f, .052f, .11f);
    internal static readonly Color Aqua = new(.31f, .94f, 1f);
    internal static readonly Color Soft = new(.68f, .76f, .9f);
    internal static readonly Color Panel = new(.078f, .113f, .20f);
    internal static readonly Color Accent = new(.18f, .29f, .85f);
    private readonly List<Button> buttons = new();
    private EventTrigger.Entry? wheel;
    private readonly TMP_FontAsset font;
    internal readonly RectTransform Root;

    internal PhoneView(Transform parent)
    {
        Root = Box(parent, "Samson", 0, 0, 655, 1201);
        Root.gameObject.AddComponent<Image>().color = Ink;
        font = PlayerSingleton<MessagesApp>.Instance.DealWindowSelector.CurrentTimeLabel.font;
    }

    internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name).AddComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x / 655, 1 - (y + h) / 1201);
        rect.anchorMax = new Vector2((x + w) / 655, 1 - y / 1201);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    internal TextMeshProUGUI Label(string value, float x, float y, float w, float h, int size,
        Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
    {
        var rect = Box(Root, "Caption", x, y, w, h);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.font = font;
        text.richText = false;
        text.alignment = align;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = Math.Min(20, size);
        text.fontSizeMax = size;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.color = color;
        text.text = value;
        return text;
    }

    internal Image Paint(string name, float x, float y, float w, float h, Color color)
    {
        var image = Box(Root, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal TextMeshProUGUI Action(string title, float x, float y, float w, float h,
        Color color, Action click, int size = 29)
    {
        var image = Paint(title, x, y, w, h, color);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        buttons.Add(button);
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(1.32f, 1.32f, 1.32f);
        colors.pressedColor = new Color(.72f, .84f, .97f);
        button.colors = colors;
        ButtonUtils.AddListener(button, () => Core.Guard("Phone control", click));
        return Label(title, x + 10, y, w - 20, h, size, Color.white, bold: true);
    }

    internal void Section(string title, int y)
    {
        Paint("Divider", 37, y + 21, 581, 2, Panel);
        Paint("Inset", 37, y, 214, 42, Ink);
        Label(title, 37, y, 211, 42, 22, Aqua, TextAlignmentOptions.Left, true);
    }

    internal void Row(string label, string value, int y, Action click)
    {
        Action("", 36, y, 583, 80, Panel, click);
        Label(label, 54, y, 231, 80, 27, Color.white, TextAlignmentOptions.Left);
        Label(value, 287, y + 3, 289, 74, 27, Aqua, TextAlignmentOptions.Right);
        Label("›", 579, y, 34, 78, 37, Soft);
    }

    internal void Clear()
    {
        wheel?.callback.RemoveAllListeners();
        wheel = null;
        foreach (var button in buttons)
            if (button != null) ButtonUtils.ClearListeners(button);
        buttons.Clear();
        if (Root == null) return;
        Root.gameObject.SetActive(false);
        UnityEngine.Object.Destroy(Root.gameObject);
    }

    internal void Scroll(Action<int> move)
    {
        wheel = new EventTrigger.Entry { eventID = EventTriggerType.Scroll };
        wheel.callback.AddListener(new UnityAction<BaseEventData>(data =>
        {
            Core.Guard("Scroll locations", () =>
            {
                float delta = ((PointerEventData)data).scrollDelta.y;
                if (delta != 0) move(delta > 0 ? -1 : 1);
            });
        }));
        Root.gameObject.AddComponent<EventTrigger>().triggers.Add(wheel);
    }
}
