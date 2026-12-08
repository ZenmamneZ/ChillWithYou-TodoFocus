using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChillWithYou.TodoFocus;

internal static class TodoSelectionOverlay
{
    private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.88f);
    private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.3f);
    private static readonly Color ButtonNormal = new Color(0.15f, 0.13f, 0.21f, 0.78f);
    private static readonly Color ButtonHighlight = new Color(0.25f, 0.19f, 0.31f, 0.9f);
    private static readonly Color ButtonPressed = new Color(0.36f, 0.24f, 0.42f, 0.96f);
    private static readonly Color Accent = new Color(0.92f, 0.9f, 0.97f, 1f);

    public static void Show(
        TimerStartKind timerKind,
        IReadOnlyList<TodoTaskChoice> tasks,
        GameUiStyle style,
        Action<TodoSelectionResult> onComplete)
    {
        var completed = false;
        var root = CreateRoot();
        var escapeHandler = root.AddComponent<OverlayEscapeHandler>();

        void Finish(TodoSelectionResult result)
        {
            if (completed)
            {
                return;
            }

            completed = true;
            if (root != null)
            {
                UnityEngine.Object.Destroy(root);
            }

            onComplete(result);
        }

        escapeHandler.CancelAction = () => Finish(TodoSelectionResult.Cancel);

        var dimmer = root.GetComponent<Image>();
        dimmer.raycastTarget = true;
        var dismissButton = root.AddComponent<Button>();
        dismissButton.transition = Selectable.Transition.None;
        dismissButton.onClick.AddListener(() => Finish(TodoSelectionResult.Cancel));

        var panel = CreateRect("Panel", root.transform);
        SetCenteredRect(panel, new Vector2(820f, 650f), new Vector2(0f, 0f));
        var panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = PanelColor;
        panelImage.sprite = RoundedUiSprite.Get();
        panelImage.type = Image.Type.Sliced;
        panelImage.raycastTarget = true;

        AddText(
            panel,
            timerKind == TimerStartKind.Pomodoro ? "选择本次番茄钟的待办事项" : "选择本次正计时的待办事项",
            new Vector2(0f, 278f),
            new Vector2(740f, 42f),
            30f,
            style,
            Accent,
            TextAlignmentOptions.Left);

        AddText(
            panel,
            "只累计实际专注时间，休息时间不会写入待办事项。",
            new Vector2(0f, 238f),
            new Vector2(740f, 28f),
            17f,
            style,
            new Color(0.82f, 0.81f, 0.86f, 0.9f),
            TextAlignmentOptions.Left);

        var headerLine = CreateRect("HeaderLine", panel);
        headerLine.anchorMin = new Vector2(0.5f, 0.5f);
        headerLine.anchorMax = new Vector2(0.5f, 0.5f);
        headerLine.sizeDelta = new Vector2(740f, 2f);
        headerLine.anchoredPosition = new Vector2(0f, 213f);
        var headerLineImage = headerLine.gameObject.AddComponent<Image>();
        headerLineImage.color = new Color(0.58f, 0.53f, 0.65f, 0.45f);

        var scrollRect = CreateScrollView(panel, style);
        var content = scrollRect.content;

        CreateChoiceButton(
            content,
            "无（本次不关联待办）",
            style,
            () => Finish(TodoSelectionResult.None));

        if (tasks.Count == 0)
        {
            AddText(
                content,
                "当前没有未完成的待办事项。请先在右侧待办列表中输入内容。",
                Vector2.zero,
                new Vector2(700f, 72f),
                18f,
                style,
                new Color(0.8f, 0.75f, 0.68f, 1f),
                TextAlignmentOptions.Center);
        }
        else
        {
            foreach (var task in tasks)
            {
                var captured = task;
                CreateChoiceButton(
                    content,
                    $"<color=#D8B784>{Escape(captured.ListTitle)}</color>  ·  {Escape(captured.TodoText)}",
                    style,
                    () => Finish(TodoSelectionResult.Select(captured.Key)));
            }
        }

        var cancel = CreateButton(
            panel,
            "取消",
            style,
            new Vector2(170f, 46f),
            ButtonNormal,
            ButtonHighlight);
        var cancelRect = cancel.GetComponent<RectTransform>();
        cancelRect.anchorMin = new Vector2(0.5f, 0f);
        cancelRect.anchorMax = new Vector2(0.5f, 0f);
        cancelRect.pivot = new Vector2(0.5f, 0f);
        cancelRect.anchoredPosition = new Vector2(0f, 24f);
        cancel.onClick.AddListener(() => Finish(TodoSelectionResult.Cancel));
    }

    private static GameObject CreateRoot()
    {
        var root = new GameObject(
            "TodoFocusSelectionOverlay",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(Image));

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = root.GetComponent<Image>();
        image.color = OverlayColor;
        return root;
    }

    private static ScrollRect CreateScrollView(RectTransform panel, GameUiStyle style)
    {
        var scrollObject = CreateRect("TaskScroll", panel);
        scrollObject.anchorMin = new Vector2(0f, 0f);
        scrollObject.anchorMax = new Vector2(1f, 1f);
        scrollObject.offsetMin = new Vector2(40f, 86f);
        scrollObject.offsetMax = new Vector2(-40f, -164f);

        var scrollRect = scrollObject.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 32f;

        var viewport = CreateRect("Viewport", scrollObject);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(-16f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);

        var content = CreateRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.padding = new RectOffset(4, 4, 4, 4);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scrollbar = CreateRect("Scrollbar", scrollObject);
        scrollbar.anchorMin = new Vector2(1f, 0f);
        scrollbar.anchorMax = new Vector2(1f, 1f);
        scrollbar.pivot = new Vector2(1f, 0.5f);
        scrollbar.anchoredPosition = Vector2.zero;
        scrollbar.sizeDelta = new Vector2(8f, 0f);
        var scrollbarImage = scrollbar.gameObject.AddComponent<Image>();
        scrollbarImage.color = new Color(0.08f, 0.06f, 0.05f, 0.75f);
        var bar = scrollbar.gameObject.AddComponent<Scrollbar>();
        bar.direction = Scrollbar.Direction.BottomToTop;

        var slidingArea = CreateRect("Sliding Area", scrollbar);
        slidingArea.anchorMin = Vector2.zero;
        slidingArea.anchorMax = Vector2.one;
        slidingArea.offsetMin = new Vector2(1f, 1f);
        slidingArea.offsetMax = new Vector2(-1f, -1f);

        var handle = CreateRect("Handle", slidingArea);
        handle.anchorMin = Vector2.zero;
        handle.anchorMax = Vector2.one;
        handle.offsetMin = Vector2.zero;
        handle.offsetMax = Vector2.zero;
        var handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = new Color(0.55f, 0.4f, 0.24f, 0.85f);

        bar.handleRect = handle;
        bar.targetGraphic = handleImage;
        scrollRect.viewport = viewport;
        scrollRect.content = content;
        scrollRect.verticalScrollbar = bar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scrollRect;
    }

    private static void CreateChoiceButton(
        RectTransform content,
        string text,
        GameUiStyle style,
        Action onClick)
    {
        var button = CreateButton(content, text, style, new Vector2(0f, 56f), ButtonNormal, ButtonHighlight);
        var layoutElement = button.gameObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 56f;
        layoutElement.minHeight = 56f;
        button.onClick.AddListener(() => onClick());
    }

    private static Button CreateButton(
        Transform parent,
        string text,
        GameUiStyle style,
        Vector2 size,
        Color normal,
        Color highlighted)
    {
        var rect = CreateRect("Choice", parent);
        rect.sizeDelta = size;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = normal;
        image.sprite = RoundedUiSprite.Get();
        image.type = Image.Type.Sliced;

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        var colorEffect = rect.gameObject.AddComponent<TodoFocusButtonColorEffect>();
        colorEffect.Configure(image, normal, highlighted, ButtonPressed);

        AddText(
            rect,
            text,
            Vector2.zero,
            Vector2.zero,
            19f,
            style,
            new Color(0.96f, 0.95f, 0.98f, 1f),
            TextAlignmentOptions.Left);
        var labelRect = rect.Find("Label") as RectTransform;
        if (labelRect != null)
        {
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(18f, 7f);
            labelRect.offsetMax = new Vector2(-18f, -7f);
        }

        return button;
    }

    private static TextMeshProUGUI AddText(
        Transform parent,
        string text,
        Vector2 position,
        Vector2 size,
        float fontSize,
        GameUiStyle style,
        Color color,
        TextAlignmentOptions alignment)
    {
        var rect = CreateRect("Label", parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.font = style.Font;
        if (style.FontMaterial != null)
        {
            label.fontSharedMaterial = style.FontMaterial;
        }

        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.enableWordWrapping = true;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        var rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        return rect;
    }

    private static void SetCenteredRect(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static string Escape(string text)
    {
        return (text ?? string.Empty)
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }

    private sealed class OverlayEscapeHandler : MonoBehaviour
    {
        public Action CancelAction;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelAction?.Invoke();
            }
        }
    }

    private sealed class TodoFocusButtonColorEffect :
        MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        private Image _image;
        private Color _normal;
        private Color _highlighted;
        private Color _pressed;
        private bool _pointerInside;

        public void Configure(Image image, Color normal, Color highlighted, Color pressed)
        {
            _image = image;
            _normal = normal;
            _highlighted = highlighted;
            _pressed = pressed;
            _image.color = normal;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _pointerInside = true;
            _image.color = _highlighted;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pointerInside = false;
            _image.color = _normal;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _image.color = _pressed;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _image.color = _pointerInside ? _highlighted : _normal;
        }
    }
}
