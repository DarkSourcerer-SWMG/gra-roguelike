using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Builds UI in code in the same style as the main menu (amber text, dark translucent buttons,
// "> LABEL" captions, OS monospace font). Used by the pause menu, settings and level-clear screens.
public static class MenuUI
{
    public static readonly Color Amber = new Color(1f, 0.75f, 0.25f);
    public static readonly Vector2 ButtonSize = new Vector2(380f, 70f);

    static Font font;

    public static Font Font
    {
        get
        {
            if (font) return font;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 32);
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // Full-screen overlay canvas (1920x1080 reference) with an optional dark backdrop
    public static Canvas CreateCanvas(string name, int sortingOrder, float backdropAlpha)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (backdropAlpha > 0f)
        {
            RectTransform backdrop = Rect("Backdrop", go.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            backdrop.anchorMax = Vector2.one;
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, backdropAlpha);
        }
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static Text Label(Transform parent, string text, int fontSize, Vector2 anchor, Vector2 position, Vector2 size,
        TextAnchor alignment = TextAnchor.MiddleLeft, float alpha = 1f)
    {
        RectTransform rect = Rect("Label", parent, anchor, anchor, position, size);
        Text label = rect.gameObject.AddComponent<Text>();
        label.font = Font;
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.color = new Color(Amber.r, Amber.g, Amber.b, alpha);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.raycastTarget = false;
        return label;
    }

    // Bottom-left anchored button like the main menu's "> PLAY"
    public static Button Button(Transform parent, string caption, Vector2 position, UnityAction onClick)
    {
        RectTransform rect = Rect("Button " + caption, parent, Vector2.zero, Vector2.zero, position, ButtonSize);
        Image image = rect.gameObject.AddComponent<Image>();
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0f, 0f, 0f, 0.45f);
        colors.highlightedColor = new Color(1f, 0.75f, 0.25f, 0.28f);
        colors.pressedColor = new Color(1f, 0.75f, 0.25f, 0.45f);
        colors.selectedColor = new Color(1f, 0.75f, 0.25f, 0.2f);
        colors.disabledColor = new Color(0f, 0f, 0f, 0.25f);
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(onClick);

        Text label = Label(rect, "> " + caption, 34, Vector2.zero, Vector2.zero, Vector2.zero);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 0f);
        labelRect.offsetMax = new Vector2(-12f, 0f);
        return button;
    }

    public static void SetCaption(Button button, string caption)
    {
        Text label = button.GetComponentInChildren<Text>();
        if (label) label.text = "> " + caption;
    }

    public static Slider Slider(Transform parent, Vector2 position, float min, float max, float value, UnityAction<float> onChange)
    {
        GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(ButtonSize.x, 22f);

        Tint(go.transform, "Background", new Color(0f, 0f, 0f, 0.55f));
        Tint(go.transform, "Fill Area/Fill", new Color(1f, 0.75f, 0.25f, 0.85f));
        Tint(go.transform, "Handle Slide Area/Handle", Amber);

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        slider.onValueChanged.AddListener(onChange);
        return slider;
    }

    static void Tint(Transform root, string path, Color color)
    {
        Transform t = root.Find(path);
        if (t && t.TryGetComponent(out Image image)) image.color = color;
    }

    // Gameplay scenes have no EventSystem; menus need one to click buttons
    public static void EnsureEventSystem()
    {
        if (EventSystem.current) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.GetComponent<EventSystem>().sendNavigationEvents = true;
    }

    public static void Select(Component target)
    {
        if (EventSystem.current && target) EventSystem.current.SetSelectedGameObject(target.gameObject);
    }
}
