using System;

namespace ChillWithYou.TodoFocus;

public static class ModHooks
{
    private static float _nextProgressSaveTime;
    private static float _nextSummaryRefreshTime;
    private static TimerStartKind? _allowedStart;

    public static bool TryAllowPomodoroStart(PomodoroService service)
    {
        try
        {
            return TryAllowStart(TimerStartKind.Pomodoro, service.StartPomodoro, service.IsTimerRunning);
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("Todo Focus Mod start guard failed: " + ex);
            return true;
        }
    }

    public static bool TryAllowCountupStart(CountupService service)
    {
        try
        {
            return TryAllowStart(TimerStartKind.Countup, service.StartCountup, service.IsTimerRunning);
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("Todo Focus Mod start guard failed: " + ex);
            return true;
        }
    }

    public static void TodoUiSetup(TodoUI ui, TodoData todoData)
    {
        try
        {
            if (TodoFocusPlugin.Store == null || ui == null || todoData == null)
            {
                return;
            }

            var badge = ui.GetComponent<TodoDurationBadge>();
            if (badge == null)
            {
                badge = ui.gameObject.AddComponent<TodoDurationBadge>();
            }

            TodoFocusPlugin.Store.TryGetKey(todoData, out var key);
            badge.Bind(ui, todoData, key);
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("Todo Focus Mod badge hook failed: " + ex);
        }
    }

    public static void FacilityTodoSetup(FacilityTodo facility)
    {
        try
        {
            if (facility == null)
            {
                return;
            }

            var summary = facility.GetComponent<TodoFocusSummaryView>();
            if (summary == null)
            {
                summary = facility.gameObject.AddComponent<TodoFocusSummaryView>();
            }

            summary.Initialize(facility);
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("Todo Focus Mod summary hook failed: " + ex);
        }
    }

    public static void BeforeCompleteTimer()
    {
        try
        {
            TodoFocusPlugin.CompleteActiveSession();
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("Todo Focus Mod completion hook failed: " + ex);
        }
    }

    public static void OnGameUpdate()
    {
        try
        {
            var store = TodoFocusPlugin.Store;
            if (store?.ActiveSession != null)
            {
                store.ObserveActiveSession(TodoFocusPlugin.GetCurrentWorkSeconds());
                if (UnityEngine.Time.unscaledTime >= _nextProgressSaveTime)
                {
                    _nextProgressSaveTime = UnityEngine.Time.unscaledTime + 5f;
                    store.Save();
                }
            }

            if (UnityEngine.Time.unscaledTime >= _nextSummaryRefreshTime)
            {
                _nextSummaryRefreshTime = UnityEngine.Time.unscaledTime + 1f;
                foreach (var summary in UnityEngine.Resources.FindObjectsOfTypeAll<TodoFocusSummaryView>())
                {
                    if (summary != null && summary.gameObject.scene.IsValid())
                    {
                        summary.Refresh();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("Todo Focus Mod update hook failed: " + ex);
        }
    }

    private static bool TryAllowStart(
        TimerStartKind kind,
        Action startTimer,
        Func<bool> isRunning)
    {
        if (_allowedStart == kind)
        {
            _allowedStart = null;
            return true;
        }

        TodoFocusPlugin.RequestTimerStart(
            kind,
            () =>
            {
                _allowedStart = kind;
                try
                {
                    startTimer();
                }
                finally
                {
                    _allowedStart = null;
                }
            },
            result =>
            {
                if (isRunning())
                {
                    TodoFocusPlugin.BeginSession(result.TodoKey, kind);
                }
            });
        return false;
    }
}
