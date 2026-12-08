using System;
using System.IO;
using BepInEx;
using UnityEngine;

namespace ChillWithYou.TodoFocus;

[BepInPlugin(Guid, Name, Version)]
[BepInProcess("Chill With You.exe")]
public sealed class TodoFocusPlugin : BaseUnityPlugin
{
    public const string Guid = "dev.chillwithyou.todofocus";
    public const string Name = "Todo Focus Mod";
    public const string Version = "0.1.0";

    internal static TodoFocusPlugin Instance { get; private set; }
    internal static TodoFocusStore Store { get; private set; }

    private static bool _selectionOpen;

    private void Awake()
    {
        Instance = this;

        var dataDirectory = Path.Combine(Paths.ConfigPath, "ChillWithYou.TodoFocus");
        Store = TodoFocusStore.Load(Path.Combine(dataDirectory, "focus-data.json"));
        Store.RecoverInterruptedSession();

        Application.quitting += OnApplicationQuitting;

        Logger.LogInfo("Todo Focus Mod loaded.");
        Logger.LogInfo("Data path: " + Path.Combine(dataDirectory, "focus-data.json"));
    }

    private void OnDestroy()
    {
        Store?.Save();
        Application.quitting -= OnApplicationQuitting;
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnApplicationQuitting()
    {
        CompleteActiveSession();
        Store?.Save();
    }


    internal static void RequestTimerStart(
        TimerStartKind timerKind,
        Action startTimer,
        Action<TodoSelectionResult> onSelected)
    {
        if (Store == null)
        {
            UnityEngine.Debug.LogError("Todo Focus Mod data store is not initialized.");
            return;
        }

        if (_selectionOpen)
        {
            return;
        }

        _selectionOpen = true;
        try
        {
            var style = GameUiStyle.Capture();
            var choices = Store.GetSelectableTasks();
            PlaySystemSe(open: true);
            TodoSelectionOverlay.Show(
                timerKind,
                choices,
                style,
                result =>
                {
                    _selectionOpen = false;
                    if (!result.Confirmed)
                    {
                        PlaySystemSe(open: false);
                        return;
                    }

                    PlaySystemSe(select: true);
                    startTimer();
                    onSelected(result);
                });
        }
        catch (Exception ex)
        {
            _selectionOpen = false;
            UnityEngine.Debug.LogException(ex);
        }
    }

    private static void PlaySystemSe(bool open = false, bool select = false)
    {
        try
        {
            var service = RoomLifetimeScope.Resolve<SystemSeService>();
            if (open)
            {
                service.PlayPulldownOpen();
            }
            else if (select)
            {
                service.PlaySelect();
            }
            else
            {
                service.PlayCancel();
            }
        }
        catch
        {
            // Sound is optional and must never block the selector.
        }
    }

    internal static void BeginSession(string todoKey, TimerStartKind timerKind)
    {
        Store.BeginSession(todoKey, timerKind, GetCurrentWorkSeconds());
    }

    internal static long GetCurrentWorkSeconds()
    {
        try
        {
            return (long)Math.Max(0d, SaveDataManager.Instance.PlayerData.CurrentWorkSeconds);
        }
        catch
        {
            return 0;
        }
    }

    internal static void CompleteActiveSession()
    {
        if (Store?.ActiveSession == null)
        {
            return;
        }

        Store.CompleteSession(GetCurrentWorkSeconds());
        RefreshBadges();
    }

    internal static void RefreshBadges()
    {
        foreach (var badge in Resources.FindObjectsOfTypeAll<TodoDurationBadge>())
        {
            if (badge != null)
            {
                badge.Refresh();
            }
        }
    }

}
