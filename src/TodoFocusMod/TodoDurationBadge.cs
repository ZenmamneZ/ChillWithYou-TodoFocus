using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChillWithYou.TodoFocus;

internal sealed class TodoDurationBadge : MonoBehaviour
{
    private TodoUI _owner;
    private TodoData _todoData;
    private string _todoKey;
    private TextMeshProUGUI _label;

    public void Bind(TodoUI owner, TodoData todoData, string todoKey)
    {
        _owner = owner;
        _todoData = todoData;
        _todoKey = todoKey;

        EnsureLabel();
        Refresh();
    }

    public void Refresh()
    {
        if (_label == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(_todoKey) || TodoFocusPlugin.Store == null)
        {
            _label.gameObject.SetActive(false);
            return;
        }

        var seconds = TodoFocusPlugin.Store.GetSeconds(_todoKey);
        if (seconds <= 0)
        {
            _label.gameObject.SetActive(false);
            return;
        }

        _label.text = "专注 " + FormatDuration(seconds);
        _label.gameObject.SetActive(true);
    }

    private void EnsureLabel()
    {
        if (_label != null)
        {
            return;
        }

        var input = _owner != null ? _owner.GetComponentInChildren<TMP_InputField>(true) : null;
        if (input == null || _owner == null)
        {
            return;
        }

        var labelObject = new GameObject(
            "TodoFocusDuration",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(_owner.transform, false);

        var rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-82f, 0f);
        rect.sizeDelta = new Vector2(112f, 24f);

        _label = labelObject.GetComponent<TextMeshProUGUI>();
        var textComponent = input.textComponent;
        if (textComponent != null)
        {
            _label.font = textComponent.font;
            _label.fontSharedMaterial = textComponent.fontSharedMaterial;
        }
        if (_label.font == null)
        {
            var style = GameUiStyle.Capture();
            _label.font = style.Font;
            if (_label.font == null && style.FontMaterial != null)
            {
                _label.fontSharedMaterial = style.FontMaterial;
            }
        }
        if (_label.font == null)
        {
            labelObject.SetActive(false);
            return;
        }

        _label.fontSize = 16f;
        _label.fontStyle = FontStyles.Normal;
        _label.alignment = TextAlignmentOptions.Right;
        _label.enableWordWrapping = false;
        _label.overflowMode = TextOverflowModes.Overflow;
        _label.raycastTarget = false;
        _label.color = new Color(0.8f, 0.78f, 0.88f, 0.95f);
        var outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.08f, 0.06f, 0.04f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
        labelObject.transform.SetAsLastSibling();
    }

    private static string FormatDuration(long seconds)
    {
        if (seconds < 60)
        {
            return Math.Max(1, seconds) + "s";
        }

        var minutes = seconds / 60;
        if (minutes < 60)
        {
            return minutes + "m";
        }

        return $"{minutes / 60}h {minutes % 60:00}m";
    }
}
