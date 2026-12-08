using System;
using System.Linq;
using TMPro;
using UnityEngine;

namespace ChillWithYou.TodoFocus;

internal sealed class TodoFocusSummaryView : MonoBehaviour
{
    private FacilityTodo _facility;
    private TextMeshProUGUI _label;

    public void Initialize(FacilityTodo facility)
    {
        _facility = facility;
        EnsureLabel();
        Refresh();
    }

    public void Refresh()
    {
        if (_label == null || TodoFocusPlugin.Store == null)
        {
            return;
        }

        try
        {
            var listSeconds = _facility != null
                ? TodoFocusPlugin.Store.GetTodoListSeconds(_facility.CurrentTodoListData)
                : 0;
            _label.text =
                $"今日专注 {FormatDuration(GetTodayFocusSeconds())}    " +
                $"当前列表 {FormatDuration(listSeconds)}";
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("Todo Focus Mod summary refresh failed: " + ex);
        }
    }

    private void EnsureLabel()
    {
        if (_label != null)
        {
            return;
        }

        var title = Resources.FindObjectsOfTypeAll<TMP_Text>()
            .FirstOrDefault(x =>
                x != null &&
                x.gameObject.scene.IsValid() &&
                x.gameObject.name == "TodoTitleText");
        if (title == null)
        {
            return;
        }

        var labelObject = new GameObject(
            "TodoFocusSummary",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(title.transform.parent, false);
        labelObject.transform.SetAsLastSibling();

        var rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -70f);
        rect.sizeDelta = new Vector2(-24f, 22f);

        _label = labelObject.GetComponent<TextMeshProUGUI>();
        _label.font = title.font;
        _label.fontSharedMaterial = title.fontSharedMaterial;
        _label.fontSize = 14f;
        _label.fontStyle = FontStyles.Normal;
        _label.alignment = TextAlignmentOptions.Right;
        _label.enableWordWrapping = false;
        _label.overflowMode = TextOverflowModes.Overflow;
        _label.raycastTarget = false;
        _label.color = new Color(0.8f, 0.78f, 0.9f, 0.95f);
    }

    private static double GetTodayFocusSeconds()
    {
        try
        {
            var daily = SaveDataManager.Instance.CalendarData.GetDailyData(DateTime.Now);
            var unpersisted = Math.Max(
                0d,
                SaveDataManager.Instance.PlayerData.CurrentWorkSeconds -
                SaveDataManager.Instance.PomodoroData.LastUpdatedWorkSeconds);
            return Math.Max(0d, daily.WorkTimeSeconds + unpersisted);
        }
        catch
        {
            return 0d;
        }
    }

    private static string FormatDuration(double seconds)
    {
        var totalSeconds = (long)Math.Max(0d, seconds);
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds / 60 % 60;
        var remainder = totalSeconds % 60;
        return $"{hours:00}:{minutes:00}:{remainder:00}";
    }
}
