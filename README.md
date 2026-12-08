# 《***放松时光***：与你共享 Lo-Fi Story》的待办事项实际专注时间

一个用于《Chill with You - Lo-Fi Story》的独立 BepInEx Mod，将游戏原有待办事项与番茄钟、正计时功能关联起来，记录每个待办事项实际获得的专注时间。

## 功能

- 开始番茄钟倒计时或正计时前，弹出待办事项选择器。
- 列出所有未完成且文字不为空的待办事项，也可以选择“无（本次不关联待办）”。
- 兼容普通开始按钮和番茄钟预设启动路径。
- 计时完成、重置或提前结束后，将实际工作时间累计到所选待办事项。
- 休息、暂停及未关联待办的计时不会写入具体事项。
- 在待办事项右侧、日期图标之前显示该事项的累计专注时间。
- 在待办面板标题下方显示：
  - 当日专注总时长。
  - 当前待办列表内所有事项的专注总时长。
- 切换到其他待办列表时，列表汇总会随之更新。
- 弹层使用游戏字体、圆角半透明面板、自定义悬停色和游戏内置界面音效。

## 安装

### 前置要求

- Windows 版《Chill with You - Lo-Fi Story》。
- [BepInEx 5 x64（Mono）](https://github.com/BepInEx/BepInEx/releases)。

### 使用发布包

1. 将 BepInEx 5 x64 安装到游戏根目录。
2. 将以下文件放入对应目录：

```text
BepInEx/
├─ patchers/
│  └─ ChillWithYou.TodoFocusPatcher.dll
└─ plugins/
   └─ TodoFocusMod/
      └─ ChillWithYou.TodoFocusMod.dll
```

3. 启动游戏。

本 Mod 不包含或分发游戏本体、游戏程序集及游戏资源。

## 使用

1. 在游戏右侧的“待办事项列表”中添加自己的待办事项。
2. 开始番茄钟或正计时。
3. 在弹出的列表中选择本次对应的待办事项，或选择“无”。
4. 计时结束后，实际专注时长会累计到对应事项。

## 数据存储

Mod 使用独立的 JSON 文件保存关联数据，不修改游戏原始 ES3 存档：

```text
BepInEx/config/ChillWithYou.TodoFocus/focus-data.json
```

待办事项通过“列表 ID + 事项 ID”关联，因此修改事项文字不会丢失累计时间。

## 从源码构建

项目需要 .NET SDK。通过环境变量或构建参数指定游戏安装目录：

```powershell
$env:CHILL_WITH_YOU_GAME_DIR = "C:\Path\To\Chill with You Lo-Fi Story"
.\build.ps1 -GameDir "C:\Path\To\Chill with You Lo-Fi Story"
```

构建产物：

```text
dist/
└─ BepInEx/
   ├─ patchers/
   │  └─ ChillWithYou.TodoFocusPatcher.dll
   └─ plugins/
      └─ TodoFocusMod/
         └─ ChillWithYou.TodoFocusMod.dll
```

安装到本地游戏：

```powershell
.\install.ps1 -GameDir "C:\Path\To\Chill with You Lo-Fi Story"
```

## 技术说明

- `ChillWithYou.TodoFocusPatcher` 在 BepInEx 预加载阶段通过 Mono.Cecil 对内存中的 `Assembly-CSharp.dll` 注入少量调用点。
- 不直接覆盖或修改磁盘上的游戏 DLL。
- `ChillWithYou.TodoFocusMod` 负责持久化、待办汇总、选择弹层及行内时长显示。
- 当日专注总时长使用游戏自身日历统计，并补上当前尚未落盘的专注时间。

## 兼容性

- 目标游戏版本：Unity 2022.3 Mono 构建。
- BepInEx：5.4.x x64。
- 若游戏更新导致方法签名变化，预加载 Patcher 需要同步适配。

## License

MIT
