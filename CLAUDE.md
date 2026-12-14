# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 这个仓库是什么

RPG Maker 存档编辑器（MZ / MV / VX / VX Ace / XP），WPF 桌面程序，目标框架 .NET Framework 4.8。
源码约 75 个 .cs / 8200 行（`src/app`），**没有 XAML 源文件，也没有 .csproj 用于构建**——界面全部在 C# 里构建，
样式和控件模板是运行时 `XamlReader.Parse` 解析的 XAML 字符串。

`decomp/` 是对原版 0.6.10 exe 的反编译输出（整理源码的起点，不参与构建），`orig/` 是原始 exe，用于对照回滚。

## 构建

```powershell
# 在项目根目录（含空格，必须加引号）
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1            # -> dist\bin\RpgMakerSaveEdit.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Console   # 控制台版，异常直接打在终端上
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -DebugInfo # /debug:portable
```

不需要 Visual Studio、不需要 .NET SDK、不要 `dotnet build`、不要 `nuget restore`：`tools/` 里已经把工具链带齐了。

`build.ps1` 干三件事（`build.ps1:39-84`）：

1. `tools/dec/mkres.exe` 把 `src/app/Resources/*.baml` 和 `src/app/Assets/moods/*.png` 打进
   `src/app/Resources/RpgMakerSaveEdit.g.resources`——WPF 按 `<AssemblyName>.g.resources` 这个名字找资源，
   加新图片必须同时改 `build.ps1` 的 `$resources` 数组（资源名 `mood-xxx.png` 要和 `Ui.MoodImage("xxx", ...)` 对上）。
2. `tools/roslyn/tasks/net472/csc.exe` 编译 `src/app` 下**所有** .cs（`/nostdlib+ /warn:4 /optimize+`）。
3. 引用程序集来自 `tools/refasm48/build/.NETFramework/v4.8`，链接 `app.ico` 作图标。

编译先写到 `$env:TEMP\rpgse-build\` 再拷到 `dist/bin`，拷失败（杀软/索引器占句柄）就把旧 exe 改名成 `.old` 重试；
排查"输出没更新"先看有没有残留的 `RpgMakerSaveEdit.exe.old` 和还在跑的进程（`build.ps1:8` 会先杀进程）。
反查谁锁着文件：`tools/wholocks.ps1`。

## 验证改动

没有单元测试框架，验证靠驱动真实窗口（UI Automation）+ 截图，脚本在 `tools/`。

**注意：`tools/*.ps1` 的参数默认值是原作者机器上的 `E:\VibeCoding\rpgse\...`，在这里全都跑不通，必须显式传参。**

```powershell
# 启动耗时基准：RPGSE_TIMING=1 时 App.Mark() 把里程碑写进 %TEMP%\rpgse-startup.txt
# 里程碑顺序：startup begin / app resources loaded / window built / load begin / window loaded / data ready / first page shown
powershell -NoProfile -File .\tools\startup.ps1 -Exe .\dist\bin\RpgMakerSaveEdit.exe -Save "<某个存档>" -Runs 3

# UI 回归（点击/编辑/批量/撤销，并截图）；-OutDir 得先建好，不然截图那步报 GDI+ "一般性错误"
powershell -NoProfile -File .\tools\uitest4.ps1 -Exe .\dist\bin\RpgMakerSaveEdit.exe -Save "<存档>" -OutDir .\shots

# 不用开窗口、不用存档的界面层断言（十六进制颜色带不带 alpha、标签映射、菜单样式能否实例化并布局）：
# 把 src/app 全部源码连 tools/dec/UiCheck.cs 一起编成 tools/dec/uicheck.exe 跑，exit 0 = 全过
powershell -NoProfile -File .\tools\ui-check.ps1

# 单帧截图 / 直接看异常输出（走 console 版）
powershell -NoProfile -File .\tools\shot.ps1 -Exe ... -Save ... -Shot .\shots\x.png
powershell -NoProfile -File .\tools\launch.ps1 -Exe .\dist\bin\console\RpgMakerSaveEdit.exe -Save "<存档>"
```

`tools/uitest.ps1`、`tools/uitest2.ps1` 用的是旧界面的 AutomationId，跟当前 `MainWindow.cs` 对不上，跑起来会报
`MISSING ...`，别把这类失败当成代码回归。

测试数据不在本仓库里：同级目录 `..\RpgMakerSaveEdit-testdata-0.9.2\`（`mz\save\file1.rmmzsave`、
`mv\www\Save\file1.rpgsave`、VX Ace 与两个带文本表的游戏副本）。**别拿它做写测试**，先复制到临时目录再改；
这些文件是唯一的原件来源。

沙箱/受限环境里跑构建常见的两个坑：

- 未签名的子进程（`csc.exe`）往工作区外写 exe 会被拦，把 `$env:TEMP` / `$env:TMP` 指到工作区内再构建即可。
- PowerShell 5.1 把**无 BOM 的 UTF-8** `.ps1` 当 ANSI 读，脚本里的中文字面量会乱码甚至破坏语法。
  `tools/` 下原作者的脚本都带 BOM；新写脚本要么带 BOM，要么保持纯 ASCII、中文用 `[char]0xXXXX` 拼
  （界面里的 AutomationId 本身就带中文，例如 `Tab_物品`）。

## 架构

四个程序集内命名空间，依赖方向是单向的：UI 层只认 `SavedGame` 抽象，格式细节全在下面两层。

| 目录 | 职责 |
| --- | --- |
| `src/app/RpgMakerSaveEdit/` | WPF 界面层：`MainWindow` 外壳 + `PageView` 派生的页面 + `Theme`/`Ui` 样式资源 |
| `src/app/RpgMakerSaveEdit.Editing/` | 面向"可编辑数值"的统一视图：`GameVariables`、`RpgItems`、`RpgStats`、`RpgSwitches`、`GameValueGrouping`、各种 Proxy |
| `src/app/RpgMakerSaveEdit.Mv/` | MV/MZ 后端：`JsonFast`（自写 JSON）、`LzBase64`/`LZString`、`MzDecoderStream`/`MzEncoderStream`、`TextTable`（`\T[...]` / `{key}` 文本表）、`MvGraph` 等存档对象图 |
| `src/app/RpgMakerSaveEdit.Vx/` | VX/VX Ace/XP 后端：RGSS Marshal 读写（`RbReader`/`RbWriter`/`RbValue`）、`VxAceArchive`（整文件缓冲）、`VxAceMapper`/`VxMapper`（rvdata 数据库映射） |

入口与分发：

- `App.Main` → `App.OnStartup`（`App.cs:34`）：`args[0]` 是存档就直接开，否则弹文件选择框；异常走 `ErrorLog`。
- `SavedGameFactory.Create(IFile)`（`SavedGameFactory.cs:8`）**只按扩展名**分发：
  `.rmmzsave` / `.rpgsave` / `.rvdata` / `.rvdata2` / `.rxdata`。
- `IFile` / `IDirectory`（`src/app/RpgMakerSaveEdit/`）+ `src/app/RpgMakerSaveEdit.FileSystem/FileAdapter.cs`
  是一层薄壳，实现只有 `FileAdapter`（真实磁盘）和 `Vx/ArchiveFile.cs`（从游戏数据包里读，写入一律 `NotSupportedException`）；
  **写盘只有一条路**：`SavedGame.WriteContents(byte[])` → `IFile.ReplaceContents()`，先写同名 `.new` 再 `File.Replace`
  原子换入，并在**每个实例第一次写之前**把旧内容存成 `同名.bak`（游戏扫不到这个后缀）。别绕开它去 `OpenReadWrite()`
  直接截断写：那正是断电/占用时把存档写成半截的入口。加 `IFile` 成员时要同时补 `ArchiveFile`。
- `tools/dec/` 下的小自检程序（`Verify.cs`、`RoundTrip.cs`、`Bench.cs`、`ThemeCheck.cs`、`UiCheck.cs`）跟主程序共用同一套源码，
  由 `tools/build-dec.ps1 -OutName <exe> -Source <cs...>` 单独编成；该脚本第 2 行的 `$t` 写死成原作者的
  `E:\VibeCoding\rpgse\tools`，用之前要改成 `tools/`。界面层那套断言不用碰它，走 `tools\ui-check.ps1`。

界面层的几个关键约定：

- `PageView`（`PageView.cs:23`）是所有页面的基类，页面之间靠 `Message` / `MetaChanged` / `Changed` 三个事件
  往 `MainWindow` 汇报；实现了 `IBatchPage`（`PageView.cs:9`）的页面才吃右侧批量面板的选择/全选/写值操作。
  只有 `ValuePage`（物品/变量/队伍）实现 `IBatchPage`，`SwitchPage` 自己带全开/全关按钮。
- 页面**懒建**：切到某个页签才调 `Build(game)`（`MainWindow.cs:521`），首屏只建"队伍"，这是启动耗时的主要来源之一。
- 编辑回路：`ValueRow.Writing` 钩子（`ValueRow.cs`）是页面记账/撤销的唯一入口，`ValuePage` 和 `SwitchPage`
  各自维护 `_capture` / `_undoing` 两个标志位防止把程序性写入记进撤销栈；撤销深度 `MaxUndoDepth = 32`。
- 落盘时机：界面里改完点顶栏「保存」或 Ctrl+S；关窗时若仍是脏的也会写回（`⋯` 菜单里"不保存并退出"能跳过）。
  `PACKAGE-README.md` 第 53 行"只在关闭窗口时写回"是改版前的说法。
- 写盘前必须先把正在编辑的单元格推进模型：`SaveChanges()` 调 `ValuePage.CommitPendingEdits()`
  （内部是 `CommitEdit(Cell)` + `CommitEdit(Row)` 两步，只调 `CommitEdit()` 不够），否则没按回车的那一格会静默丢掉。
- 快捷键挂在 `PreviewKeyDown`（隧道路径，控件先于它拿到键），所以跟文字编辑撞车的键（Ctrl+A 全选、Ctrl+Z 撤销）
  要先判 `Keyboard.FocusedElement is TextBoxBase` 再抢，否则筛选框/单元格里选不了文字。

### WPF 上踩过的坑（改动这片代码前先看）

- 头文件里没有 XAML：`Theme` / `Ui` 里的样式模板是 `XamlReader.Parse` 出来的字符串，按 key 缓存，
  模板 `Seal()` 之后才能跨控件共享（`Ui.cs` 的 `DataTemplateCache` / `ControlTemplateCache`）。
- 显式给了 `Width` 又设 `HorizontalAlignment = Stretch` 的元素，放进 star 列会**居中**而不是左对齐
  （`FilterField` 踩过）。
- DataGrid 的行虚拟化 + star 列会保留**旧的测量宽度**：视口变窄（批量抽屉展开/收起）后数值列可能被画到可视区外。
  修法是在布局结束后重设一次 star 列宽（`ValuePage.cs` 的 `OnGridSizeChanged` → `DispatcherPriority.Background`
  → `RefreshStarColumns`）；**在布局过程中**改 `DataGridColumn.Width` 会把中间的像素值留下（列被压成几像素宽）。
  切页时抽屉宽度要 `animate: false` 直接落定（`MainWindow.ApplyDrawer`），否则首帧就带着陈旧测量。
- `ContextMenu` 的系统默认模板在左边留一条约 28px 的灰色 icon 槽（实测 `#F1F1F1`），**只换 `MenuItem` 模板消不掉它**，
  文字会被推到槽右、悬停高亮也盖不住左边那条；得连 `ContextMenu` 自己的模板一起换（`Theme.MenuPopup`）。
  模板里不写 `Popup` 也不影响弹出：弹层窗口是 `ContextMenu` 在代码里管的，不是模板部件。
  `Separator` 同理，默认模板无视 `Background`，要自己给模板（`Theme.MenuSeparator`）。
- `Theme.Hex()` 是给 XAML 字符串插值用的，**必须带上 alpha**：丢了 alpha，`Transparent`（A=0,R=G=B=255）会被写成
  `#FFFFFF`，于是按钮按下态从"没变化"变成一块纯白；半透明色同理会被压成不透明。

### 存档格式这边的坑

- `RbSavedGame.GetVariables()`（VX/VX Ace/XP）**必须保持缓存**：每调一次就往 `Proxies` 里登记开关数组 + 每个变量代理，
  而 `RbWriter.Patch` 对重叠/重复区间直接抛，开关页和变量页各会调一次，不缓存就存不了盘
  （实测：旧版在 `testdata/vxace2` 上弹"保存失败："且文件零字节未变，缓存后 `已保存 · 11 ms` 并能回读再存）。
- VX 存档完全可以没有 `Game_Switches` 对象（`VxMapper.GetSwitches` 现在返回空列表 + `Item1 == null`，
  以前是直接 `throw`，一点「开关」页整个进程就没了）。`RbSavedGame` 那边相应地**不能把 null 代理塞进 `Proxies`**。
  `SwitchPage.Build` 本来就有空状态分支，别在格式层给它泼异常。
- `App.OnStartup` 挂了 `DispatcherUnhandledException`（记日志 + 提示 + 继续跑）：界面上任何一次点击的异常
  以前都会连带丢掉内存里未保存的改动。加了它不等于可以不判错——它只是兜底，具体原因仍要在格式层修掉。

## 现状

仓库已 `git init`（分支 `main`），**尚无提交**（首次提交前要决定 `tools/`（82 MB 工具链）、`decomp/`、`orig/`、
`shots/`、`dist/`、`tools/dec/*.exe` 哪些入库哪些进 `.gitignore`）。构建产物 `dist/bin/RpgMakerSaveEdit.exe`
是单文件，无伴生 DLL。
