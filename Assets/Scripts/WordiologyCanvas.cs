using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal sealed class WordiologyCanvas : MonoBehaviour
{
    internal static readonly Color Ink = new Color32(8, 28, 69, 255);
    internal static readonly Color Cream = new Color32(255, 247, 227, 255);
    internal static readonly Color Amber = new Color32(255, 184, 39, 255);
    internal static readonly Color Blue = new Color32(31, 87, 158, 255);
    internal static readonly Color Panel = new Color32(20, 61, 115, 255);
    internal static readonly Color Rim = new Color32(73, 132, 201, 255);
    internal static readonly Color Mint = new Color32(105, 237, 178, 255);
    internal static readonly Color Coral = new Color32(247, 144, 155, 255);

    private static TMP_FontAsset bodyFont;
    private static TMP_FontAsset headingFont;
    private static Sprite roundedSprite;
    [Serializable]
    private sealed class Slot
    {
        public string Key;
        public RectTransform Rect;
    }

    [SerializeField] private string layoutId;
    [SerializeField] private RectTransform page;
    [SerializeField] private Vector2 designSize;
    [SerializeField] private List<Slot> slots = new List<Slot>();
    [SerializeField] private CanvasGroup editorHiddenCanvas;
    private readonly Dictionary<Button, UnityAction> clickActions = new Dictionary<Button, UnityAction>();
    private Canvas canvas;
    private GraphicRaycaster raycaster;
    private Transform owner;

    internal RectTransform Page => page;

    internal static WordiologyCanvas Create(Transform owner, string art, float width, string id = null)
    {
        id ??= art;
        if (Application.isPlaying)
        {
            foreach (var candidate in owner.gameObject.scene.GetRootGameObjects())
            {
                var saved = candidate.GetComponent<WordiologyCanvas>();
                if (saved == null || saved.layoutId != id) continue;
                saved.owner = owner;
                saved.gameObject.SetActive(true);
                saved.canvas.enabled = saved.raycaster.enabled = owner.gameObject.activeInHierarchy;
                return saved;
            }
        }

        var root = new GameObject("Wordiology " + id, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var layout = root.AddComponent<WordiologyCanvas>();
        layout.owner = owner;
        layout.layoutId = id;
        layout.canvas = root.GetComponent<Canvas>();
        layout.raycaster = root.GetComponent<GraphicRaycaster>();
        layout.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        layout.canvas.sortingOrder = 25;
        var backdrop = root.AddComponent<Image>();
        backdrop.color = Ink;
        layout.designSize = new Vector2(width, 734);
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = layout.designSize;
        layout.page = Place(root.transform, art, 0, 0, width, 734);
        layout.Page.anchorMin = layout.Page.anchorMax = new Vector2(.5f, .5f);
        layout.Page.pivot = new Vector2(.5f, .5f);
        var artwork = layout.Page.gameObject.AddComponent<RawImage>();
        artwork.texture = Resources.Load<Texture2D>("WordiologyUI/" + art);
        artwork.raycastTarget = false;
        return layout;
    }

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        raycaster = GetComponent<GraphicRaycaster>();
        canvas.enabled = raycaster.enabled = false;
        if (editorHiddenCanvas != null)
        {
            editorHiddenCanvas.alpha = 1;
            editorHiddenCanvas.blocksRaycasts = true;
        }
    }

    private void LateUpdate()
    {
        canvas.enabled = raycaster.enabled = owner != null && owner.gameObject.activeInHierarchy;
        Fit();
    }

    private void Fit()
    {
        var safe = Screen.safeArea;
        var size = new Vector2(Screen.width, Screen.height);
        if (safe.width <= 0 || safe.height <= 0) safe = new Rect(Vector2.zero, size);
        float scale = Mathf.Min(safe.width / designSize.x, safe.height / designSize.y);
        Vector3 pageScale = Vector3.one * (scale / canvas.scaleFactor);
        Vector2 pagePosition = (safe.center - size * .5f) / canvas.scaleFactor;
        if (Page.localScale != pageScale) Page.localScale = pageScale;
        if (Page.anchoredPosition != pagePosition) Page.anchoredPosition = pagePosition;
    }

    internal static RectTransform Place(Transform parent, string name, float x, float y, float width, float height, string key = null)
    {
        var layout = parent.GetComponentInParent<WordiologyCanvas>(true);
        key ??= name;
        if (layout != null && Application.isPlaying)
        {
            var saved = layout.slots.Find(slot => slot.Key == key && slot.Rect != null && slot.Rect.parent == parent);
            if (saved != null) return saved.Rect;
        }

        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        if (layout != null && !Application.isPlaying)
            layout.slots.Add(new Slot { Key = key, Rect = rect });
        return rect;
    }

    internal static TextMeshProUGUI Label(Transform parent, string value, float x, float y, float width, float height,
        float size, Color tint, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool heading = false, string key = null)
    {
        var rect = Place(parent, key ?? value, x, y, width, height, key);
        if (rect.TryGetComponent(out TextMeshProUGUI saved))
        {
            saved.text = value;
            return saved;
        }
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        bodyFont ??= Resources.Load<TMP_FontAsset>("Fonts/Asap-Bold SDF");
        headingFont ??= Resources.Load<TMP_FontAsset>("Fonts/Poppins-Black SDF");
        label.font = (heading ? headingFont : bodyFont) ?? TMP_Settings.defaultFontAsset;
        label.text = value;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .68f;
        label.fontSizeMax = size;
        label.color = tint;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.richText = false;
        label.raycastTarget = false;
        return label;
    }

    internal static Image Surface(RectTransform rect, Color color)
    {
        if (rect.TryGetComponent(out Image saved)) return saved;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = GetRoundedSprite();
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal static Image Artwork(Transform parent, Sprite sprite, float x, float y, float width, float height)
    {
        var rect = Place(parent, "Artwork", x, y, width, height);
        if (!rect.TryGetComponent(out Image image)) image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = sprite != null;
        return image;
    }

    internal static Button Hit(Transform parent, string name, float x, float y, float width, float height, Action clicked, string key = null)
    {
        var rect = Place(parent, name, x, y, width, height, key ?? "Button " + name);
        if (rect.TryGetComponent(out Button saved))
        {
            rect.name = name;
            saved.targetGraphic.color = Color.white;
            BindClick(saved, clicked);
            return saved;
        }
        var image = Surface(rect, Color.white);
        image.color = Application.isPlaying ? Color.white : Color.clear;
        image.raycastTarget = true;
        image.canvasRenderer.cullTransparentMesh = false;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = new ColorBlock
        {
            normalColor = Color.clear, highlightedColor = new Color(1, 1, 1, .07f),
            selectedColor = new Color(1, 1, 1, .1f), pressedColor = new Color(0, 0, 0, .18f),
            disabledColor = new Color(0, 0, 0, .40f), colorMultiplier = 1f, fadeDuration = .1f
        };
        if (Application.isPlaying && clicked != null) button.onClick.AddListener(() => clicked());
        return button;
    }

    private static void BindClick(Button button, Action clicked)
    {
        if (clicked == null) return;

        var layout = button.GetComponentInParent<WordiologyCanvas>(true);
        if (layout != null && layout.clickActions.TryGetValue(button, out var previous))
            button.onClick.RemoveListener(previous);

        UnityAction action = () => clicked();
        button.onClick.AddListener(action);
        if (layout != null) layout.clickActions[button] = action;
    }

    internal static Button ActionButton(Transform parent, string title, float x, float y, float width, float height,
        Action clicked, out TMP_Text label)
    {
        var rect = Place(parent, title + " Action", x, y, width, height);
        Surface(rect, Amber);
        label = Label(rect, title, 5, 0, width - 10, height, 27, Ink, heading: true);
        return Hit(rect, title, 0, 0, width, height, clicked);
    }

    internal static void Lift(GameObject panel)
    {
        if (panel == null) return;
        var modal = panel.GetComponent<Canvas>();
        if (modal == null) modal = panel.AddComponent<Canvas>();
        modal.overrideSorting = true;
        modal.sortingOrder = 55;
        if (panel.GetComponent<GraphicRaycaster>() == null) panel.AddComponent<GraphicRaycaster>();
    }

    private static Sprite GetRoundedSprite()
    {
        roundedSprite ??= Resources.Load<Sprite>("WordiologyUI/RoundedPanel");
        if (roundedSprite != null) return roundedSprite;
        const int side = 38;
        const int radius = 13;
        var texture = new Texture2D(side, side, TextureFormat.RGBA32, false);
        var pixels = new Color[side * side];
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                float dx = Mathf.Max(radius - x - .5f, x - (side - radius) + .5f, 0);
                float dy = Mathf.Max(radius - y - .5f, y - (side - radius) + .5f, 0);
                float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
                pixels[y * side + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        roundedSprite = Sprite.Create(texture, new Rect(0, 0, side, side), new Vector2(.5f, .5f),
            100, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
        return roundedSprite;
    }
}
