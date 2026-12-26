using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class MatchFormatUI
{
    public static readonly Color ActiveColor = new Color32(199, 222, 162, 255);
    public static readonly Color InactiveColor = new Color32(230, 223, 204, 255);
    public static readonly Color Ink = new Color32(40, 45, 34, 255);

    public static RectTransform CreateRect(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    public static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    public static TextMeshProUGUI CreateLabel(Transform parent, string value, TMP_FontAsset font, float size)
    {
        var label = CreateRect(parent, value).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Ink;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    public static Button CreateButton(Transform parent, string value, TMP_FontAsset font, float fontSize)
    {
        var rect = CreateRect(parent, value);
        var background = rect.gameObject.AddComponent<Image>();
        background.color = ActiveColor;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var label = CreateLabel(rect, value, font, fontSize).rectTransform;
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = new Vector2(12, 4);
        label.offsetMax = new Vector2(-12, -4);
        return button;
    }
}
