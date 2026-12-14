# RpgMakerSaveEdit 0.9.2 — 项目打包说明

这是「RPG Maker 存档编辑器」的完整工程包：源码、可离线重建的工具链、发布产物、设计截图、
以及最初的反编译结果。

## 直接运行

```
release\RpgMakerSaveEdit.exe
```

双击即可，或者把存档拖到它上面。目标框架 .NET Framework 4.8（Win10/11 自带），无需安装运行时。

## 目录

| 路径 | 内容 |
| --- | --- |
| `src\app\` | 全部源码（约 75 个 .cs） |
| `src\app\RpgMakerSaveEdit\` | 界面层：`Theme`（配色/控件模板）、`Ui`（表情与图片）、`MainWindow`（底部页签 + 右侧批量面板）、`ValuePage`（可编辑表格）、`SwitchPage`、`ValueRow` |
| `src\app\RpgMakerSaveEdit.Mv\` | MV/MZ 后端：`JsonFast`（自写 JSON 读写）、`LzBase64`（LZString 解压）、`TextTable`（`\T[...]` / `{key}` 文本表解析）、存档图 |
| `src\app\RpgMakerSaveEdit.Vx\` | VX / VX Ace：RGSS Marshal 读写（含整文件缓冲读取） |
| `src\app\Assets\` | 应用图标 `app.ico`、`app-256.png`，`moods\` 五张表情状态图 |
| `src\app\Resources\` | 原版 WPF BAML（`app` / `errorlog`） |
| `build.ps1` | 构建脚本（Roslyn csc + 资源打包，**不需要** Visual Studio / .NET SDK） |
| `tools\` | 构建工具链：`roslyn\`（C# 编译器）、`refasm48\`（.NET Framework 4.8 引用程序集）、`dec\`（反编译与资源打包小工具、自测脚本） |
| `release\` | 发布产物：`RpgMakerSaveEdit.exe`、README、截图 |
| `shots\` | 开发过程中的截图（页签方案对比、状态图等） |
| `orig\` | 原始 `RpgMakerSaveEdit.exe`（0.6.10）与图标源图，用于对照/回滚 |
| `decomp\` | 对原版 exe 的反编译输出（整理源码的起点） |
| `dist\bin\` | 构建输出目录（`build.ps1` 生成到这里） |

## 重新构建

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1            # 生成 dist\bin\RpgMakerSaveEdit.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Console   # 控制台版，便于看异常
```

构建做了什么：
1. 用 `tools\roslyn\tasks\net472\csc.exe` 编译 `src\app` 下所有 .cs（C# 12，目标 .NET Framework 4.8）；
2. 用 `tools\dec\mkres.exe` 把 WPF 的 BAML 与表情 PNG 打包成 `RpgMakerSaveEdit.g.resources`；
3. 链接 `app.ico` 作为 exe 图标。

## 测试数据

本包**不含** `test\`（各游戏存档副本，约 95 MB，属于第三方游戏数据）。如果需要，
`RpgMakerSaveEdit-testdata-*.zip` 里是同一批测试环境（MV / MZ / VX Ace 存档 + 两个用文本表的游戏副本）。

## 已知限制

- 物品描述、文本表解析仅对 MV / MZ 有效；VX / VX Ace / XP 只显示数据库里的名字。
- 文本表按 `cn → zh → tw` 选列；表里没有的 key 会原样保留，不会消失。
- 界面里的数值改动在**关闭窗口时**写回存档（`⋯` 菜单里可以"不保存并退出"）。
