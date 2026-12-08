using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace ChillWithYou.TodoFocus;

internal enum TimerStartKind
{
    Pomodoro,
    Countup
}

internal sealed class ActiveTodoSession
{
    public string TodoKey { get; set; }
    public TimerStartKind TimerKind { get; set; }
    public long LastObservedSeconds { get; set; }
    public DateTime StartedUtc { get; set; }
}

internal sealed class TodoFocusStore
{
    private const int CurrentVersion = 1;
    private readonly object _sync = new object();
    private string _path;

    public int Version { get; set; } = CurrentVersion;
    public Dictionary<string, long> FocusSecondsByTodo { get; set; } =
        new Dictionary<string, long>(StringComparer.Ordinal);
    public ActiveTodoSession ActiveSession { get; set; }

    [JsonIgnore]
    public bool HasActiveSession => ActiveSession != null;

    [JsonConstructor]
    private TodoFocusStore()
    {
    }

    private TodoFocusStore(string path)
    {
        _path = path;
    }

    public static TodoFocusStore Load(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
        if (!File.Exists(path))
        {
            return new TodoFocusStore(path);
        }

        try
        {
            var loaded = JsonConvert.DeserializeObject<TodoFocusStore>(File.ReadAllText(path));
            if (loaded == null)
            {
                return new TodoFocusStore(path);
            }

            loaded._path = path;
            loaded.Version = CurrentVersion;
            loaded.FocusSecondsByTodo = loaded.FocusSecondsByTodo ??
                new Dictionary<string, long>(StringComparer.Ordinal);
            return loaded;
        }
        catch (Exception)
        {
            var brokenPath = $"{path}.broken-{DateTime.Now:yyyyMMdd-HHmmss}";
            try
            {
                File.Move(path, brokenPath);
            }
            catch
            {
                // A later save can still recover by replacing the bad file.
            }

            return new TodoFocusStore(path);
        }
    }

    public static string MakeKey(ulong listId, ulong todoId)
    {
        return $"{listId}:{todoId}";
    }

    public bool TryGetKey(TodoData todoData, out string key)
    {
        key = null;
        if (todoData == null || SaveDataManager.Instance?.TodoAllData?.TodoListDic == null)
        {
            return false;
        }

        foreach (var pair in SaveDataManager.Instance.TodoAllData.TodoListDic)
        {
            if (pair.Value?.TodoDic != null && pair.Value.TodoDic.ContainsKey(todoData.UniqueID))
            {
                key = MakeKey(pair.Key, todoData.UniqueID);
                return true;
            }
        }

        return false;
    }

    public long GetSeconds(string key)
    {
        lock (_sync)
        {
            if (string.IsNullOrEmpty(key))
            {
                return 0;
            }

            return FocusSecondsByTodo.TryGetValue(key, out var seconds) ? seconds : 0;
        }
    }

    public long GetTodoListSeconds(TodoListData todoList)
    {
        if (todoList?.TodoDic == null)
        {
            return 0;
        }

        long total = 0;
        foreach (var todoId in todoList.TodoDic.Keys)
        {
            total = checked(total + GetSeconds(MakeKey(todoList.UniqueID, todoId)));
        }

        return total;
    }

    public void BeginSession(string todoKey, TimerStartKind timerKind, long currentWorkSeconds)
    {
        lock (_sync)
        {
            ActiveSession = new ActiveTodoSession
            {
                TodoKey = todoKey,
                TimerKind = timerKind,
                LastObservedSeconds = Math.Max(0, currentWorkSeconds),
                StartedUtc = DateTime.UtcNow
            };
        }

        Save();
    }

    public void ObserveActiveSession(long currentWorkSeconds)
    {
        lock (_sync)
        {
            if (ActiveSession == null)
            {
                return;
            }

            ActiveSession.LastObservedSeconds =
                Math.Max(ActiveSession.LastObservedSeconds, Math.Max(0, currentWorkSeconds));
        }
    }

    public void CompleteSession(long currentWorkSeconds)
    {
        lock (_sync)
        {
            if (ActiveSession == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(ActiveSession.TodoKey))
            {
                AddSecondsCore(
                    ActiveSession.TodoKey,
                    Math.Max(ActiveSession.LastObservedSeconds, Math.Max(0, currentWorkSeconds)));
            }

            ActiveSession = null;
        }

        Save();
    }

    public void RecoverInterruptedSession()
    {
        lock (_sync)
        {
            if (ActiveSession == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(ActiveSession.TodoKey) && ActiveSession.LastObservedSeconds > 0)
            {
                AddSecondsCore(ActiveSession.TodoKey, ActiveSession.LastObservedSeconds);
            }

            ActiveSession = null;
        }

        Save();
    }

    public List<TodoTaskChoice> GetSelectableTasks()
    {
        var result = new List<TodoTaskChoice>();
        var allData = SaveDataManager.Instance?.TodoAllData;
        if (allData?.TodoListDic == null)
        {
            return result;
        }

        var lists = allData.TodoListDic.Values
            .Where(x => x != null)
            .OrderBy(x => x.TitleText ?? string.Empty, StringComparer.CurrentCulture)
            .ThenBy(x => x.UniqueID);

        foreach (var list in lists)
        {
            var listTitle = string.IsNullOrWhiteSpace(list.TitleText) ? "待办列表" : list.TitleText.Trim();
            foreach (var todoId in list.TodoOrderList ?? new List<ulong>())
            {
                if (!list.TodoDic.TryGetValue(todoId, out var todo) || todo == null)
                {
                    continue;
                }

                if (todo.CurrentState == TodoState.Complete || string.IsNullOrWhiteSpace(todo.TodoText))
                {
                    continue;
                }

                result.Add(new TodoTaskChoice(
                    MakeKey(list.UniqueID, todo.UniqueID),
                    listTitle,
                    todo.TodoText.Trim()));
            }
        }

        return result;
    }

    public void Save()
    {
        try
        {
            string json;
            lock (_sync)
            {
                json = JsonConvert.SerializeObject(this, Formatting.Indented);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(_path) ?? ".");
            var tempPath = _path + ".tmp";
            File.WriteAllText(tempPath, json);
            if (File.Exists(_path))
            {
                try
                {
                    File.Replace(tempPath, _path, null);
                }
                catch (PlatformNotSupportedException)
                {
                    File.Copy(tempPath, _path, overwrite: true);
                    File.Delete(tempPath);
                }
            }
            else
            {
                File.Move(tempPath, _path);
            }

        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("Todo Focus Mod could not save its data: " + ex);
        }
    }

    private void AddSecondsCore(string key, long seconds)
    {
        if (seconds <= 0 || string.IsNullOrEmpty(key))
        {
            return;
        }

        FocusSecondsByTodo.TryGetValue(key, out var existing);
        FocusSecondsByTodo[key] = checked(existing + seconds);
    }
}

internal sealed class TodoTaskChoice
{
    public TodoTaskChoice(string key, string listTitle, string todoText)
    {
        Key = key;
        ListTitle = listTitle;
        TodoText = todoText;
    }

    public string Key { get; }
    public string ListTitle { get; }
    public string TodoText { get; }
}

internal readonly struct TodoSelectionResult
{
    private TodoSelectionResult(bool confirmed, string todoKey)
    {
        Confirmed = confirmed;
        TodoKey = todoKey;
    }

    public bool Confirmed { get; }
    public string TodoKey { get; }

    public static TodoSelectionResult None => new TodoSelectionResult(true, null);
    public static TodoSelectionResult Cancel => new TodoSelectionResult(false, null);
    public static TodoSelectionResult Select(string key) => new TodoSelectionResult(true, key);
}
