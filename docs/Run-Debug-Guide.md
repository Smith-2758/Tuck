# Desktop Organizer 运行与调试指南

## 目的

本文档用于说明当前 `Desktop Organizer` 工程在本地 Windows 环境下的运行、调试和手动验证方法。

适用范围：

- `src/DesktopOrganizer.Core`：后台常驻进程、桌面联动、右键集成、Overlay
- `src/DesktopOrganizer.Dashboard`：WPF 配置面板
- `samples/*.json`：配置文件与调试样例

---

## 运行前提

### 系统要求

- Windows
- .NET 8 SDK

### 重要说明

本仓库包含多个 worktree / 调试上下文。请优先在你当前正在开发的工程根目录下执行命令。

当前建议目录：

```powershell
cd D:\codehub\ai_lab\desktop_manager\.worktrees\desktop-organizer-v1
```

### 先确认 .NET 可用路径

如果机器上存在多个 `dotnet`，优先使用：

```powershell
"C:\Program Files\dotnet\dotnet.exe"
```

不要默认依赖 `PATH`，因为本项目之前遇到过 `dotnet` 指向只有 runtime 没有 SDK 的路径，导致 `dotnet run` / `dotnet build` 失败。

---

## 工程结构

- `src/DesktopOrganizer.Shared`：共享配置模型、存储与通用工具
- `src/DesktopOrganizer.Core`：后台常驻进程、桌面监听、滚轮逻辑、Overlay、Shell 集成
- `src/DesktopOrganizer.Dashboard`：WPF 配置面板
- `tests/DesktopOrganizer.Shared.Tests`：共享模块测试
- `tests/DesktopOrganizer.Core.Tests`：Core 测试
- `tests/DesktopOrganizer.Dashboard.Tests`：Dashboard 测试
- `samples/desktop-organizer.sample.json`：样例配置

---

## 配置文件准备

### 推荐做法

不要直接拿 `samples/desktop-organizer.sample.json` 做个人调试，建议先复制一份本地配置：

```powershell
Copy-Item .\samples\desktop-organizer.sample.json .\samples\desktop-organizer.local.json
```

然后设置环境变量：

```powershell
$env:DESKTOP_ORGANIZER_CONFIG_PATH = (Resolve-Path .\samples\desktop-organizer.local.json)
```

### 当前配置约定

`Dashboard` 和 `Core` 都通过 `DESKTOP_ORGANIZER_CONFIG_PATH` 指向同一份 JSON，所以：

- 你在 `Dashboard` 的修改会自动写回这份 JSON，手动点“立即保存”也可以强制立刻落盘
- `Core` 会通过文件监控热重载这些变化
- 如果你在桌面右键快捷方式创建新分组，也会回写到同一份 JSON

### 当前行为约定

当前版本中：

- `Core` 会加载所有启用分组，并根据你当前命中的桌面锚点来决定展开哪一组
- `Dashboard` 的编辑会自动在后台保存到同一份 JSON
- `Core` 会通过配置文件 watcher 热重载这些变化

---

## 最常用启动方式

本项目通常需要两个终端：

- 终端 1：运行 `Dashboard`
- 终端 2：运行 `Core`

两个终端都先执行：

```powershell
cd D:\codehub\ai_lab\desktop_manager\.worktrees\desktop-organizer-v1
$env:DESKTOP_ORGANIZER_CONFIG_PATH = (Resolve-Path .\samples\desktop-organizer.local.json)
```

### 一键启动（推荐）

如果你只是想直接拉起调试环境，可以在工程根目录运行：

```powershell
.\Start-DesktopOrganizer.ps1
```

默认行为：

- 如果 `samples\desktop-organizer.local.json` 不存在，会先从 sample 复制一份
- 自动打开两个终端
- 终端 1 启动 `Dashboard`
- 终端 2 启动 `Core m0-demo`

也可以自定义：

```powershell
.\Start-DesktopOrganizer.ps1 -ConfigPath .\samples\desktop-organizer.local.json -CoreMode core
```

### 启动 Dashboard

```powershell
& "C:\Program Files\dotnet\dotnet.exe" run --project .\src\DesktopOrganizer.Dashboard\DesktopOrganizer.Dashboard.csproj
```

或直接运行已编译的 exe：

```powershell
.\src\DesktopOrganizer.Dashboard\bin\Debug\net8.0-windows\DesktopOrganizer.Dashboard.exe
```

### 启动 Core

```powershell
& "C:\Program Files\dotnet\dotnet.exe" run --project .\src\DesktopOrganizer.Core\DesktopOrganizer.Core.csproj
```

或直接运行已编译的 exe：

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe
```

### 结束方式

- 终端里按 `Ctrl + C`
- 或者手动关闭对应进程

如果测试/构建提示某个 DLL 被锁，一般就是 `Dashboard` 或 `Core` 仍在运行。

---

## Core 运行模式

`DesktopOrganizer.Core` 支持多种模式。常用格式：

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe <mode>
```

### `core`

正常后台模式。

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe core
```

说明：

- 启动常驻逻辑
- 启动配置文件 watcher
- 可注册桌面快捷方式右键菜单
- 运行桌面滚轮交互逻辑

### `m0-demo`

当前最适合手动联调的模式。

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe m0-demo
```

说明：

- 鼠标位于桌面时才处理滚轮逻辑
- 只有当前活跃分组的锚点图标允许触发展开
- 展开内容不包含锚点自身，只显示其余子项

### `wheel-probe`

打印原始滚轮事件。

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe wheel-probe
```

适合排查：

- 是否成功接收到滚轮事件
- 坐标是否正常

### `desktop-probe`

输出桌面图标捕获和当前鼠标命中结果。

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe desktop-probe
```

适合排查：

- 当前桌面图标是否能被正确枚举
- 鼠标所在位置是否命中了桌面图标

### `overlay-probe`

仅显示 Overlay。

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe overlay-probe
```

适合排查：

- Overlay 位置
- 透明窗口行为
- 图标渲染与命中区域

### `create-group-from-shortcut`

手动模拟桌面右键新建分组。

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe create-group-from-shortcut <config-path> <shortcut-path>
```

示例：

```powershell
.\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows\DesktopOrganizer.Core.exe create-group-from-shortcut .\samples\desktop-organizer.local.json "C:\Users\<你的用户名>\Desktop\Word.lnk"
```

---

## 环境变量说明

### 必需

#### `DESKTOP_ORGANIZER_CONFIG_PATH`

指定当前运行使用的 JSON 配置。

```powershell
$env:DESKTOP_ORGANIZER_CONFIG_PATH = (Resolve-Path .\samples\desktop-organizer.local.json)
```

### 可选

#### `DESKTOP_ORGANIZER_SKIP_SHELL_INTEGRATION`

跳过桌面右键菜单注册。

```powershell
$env:DESKTOP_ORGANIZER_SKIP_SHELL_INTEGRATION = "1"
```

适用场景：

- 只想调试 Core 主流程，不想改注册表
- 跑测试或临时联调

#### `DESKTOP_ORGANIZER_OVERLAY_CAPTURE_PATH`

把 Overlay 预览保存成 PNG。

```powershell
$env:DESKTOP_ORGANIZER_OVERLAY_CAPTURE_PATH = (Resolve-Path .\artifacts\manual-overlay-preview.png)
```

#### `DESKTOP_ORGANIZER_OVERLAY_DIRECTION`

强制指定 Overlay 展开方向：`left` / `center` / `right`

```powershell
$env:DESKTOP_ORGANIZER_OVERLAY_DIRECTION = "left"
```

---

## 推荐调试顺序

### 场景 1：只调 Dashboard

1. 设置 `DESKTOP_ORGANIZER_CONFIG_PATH`
2. 启动 `Dashboard`
3. 重点检查：
   - 分组列表是否显示锚点图标
   - 组内应用图标是否常驻
   - 应用列表是否可滚轮滚动
   - 保存后当前选中分组是否仍保留在列表中，并能继续编辑

### 场景 2：调 Dashboard + Core 联动

1. 启动 `Dashboard`
2. 启动 `Core m0-demo`
3. 在 `Dashboard` 里修改分组内容，等待后台自动保存
4. 回到桌面，用滚轮在该分组的锚点图标上触发
5. 观察是否可以立即展开

当前版本下，这个联动依赖两点：

- `Dashboard` 会自动把修改写回同一份 JSON
- `Core` 会热重载，并按命中的锚点解析具体分组

### 场景 3：调桌面右键新建分组

1. 启动 `Core core` 或 `Core m0-demo`
2. 保证没有设置 `DESKTOP_ORGANIZER_SKIP_SHELL_INTEGRATION=1`
3. 在 Windows 桌面上右键某个 `.lnk` 快捷方式
4. 触发“使用 Desktop Organizer 创建分组”
5. 检查：
   - JSON 是否新增分组
   - `Dashboard` 是否自动刷新出来
   - 对该快捷方式滚轮是否可展开

### 场景 4：调“只在桌面触发”

1. 运行 `Core m0-demo`
2. 鼠标停在桌面锚点图标上滚轮，应该可以展开
3. 鼠标停在普通应用窗口、浏览器、资源管理器或非桌面区域滚轮，不应触发 Core 展开

当前逻辑通过桌面壳层窗口分类来拦截非桌面区域。

---

## 当前版本建议手动回归点

### Dashboard

- 新导入快捷方式后，图标立即显示
- 切换到其他分组再切回来，图标仍存在
- 点击“保存更改”后再自动重载，图标仍存在
- 分组列表显示锚点应用图标
- 应用列表可通过鼠标滚轮上下浏览

### Core

- 仅桌面区域滚轮会继续进入命中逻辑
- 非锚点图标不会展开
- 当前锚点图标可以展开
- 展开数 = 该组启用项总数 - 1
- 右键新建分组后，该分组应立刻可用于滚轮展开

### Overlay

- 没有紫色边框和中心连线
- 图标清晰度正常
- 空白透明区域不会吞掉桌面点击

---

## 常见问题排查

### 1. `dotnet run` 提示没有 SDK

优先使用：

```powershell
& "C:\Program Files\dotnet\dotnet.exe" run --project .\src\DesktopOrganizer.Core\DesktopOrganizer.Core.csproj
```

### 2. 构建或测试提示 DLL 被锁

通常是 `Dashboard` 或 `Core` 进程没关。

可以先查再停：

```powershell
Get-Process DesktopOrganizer.Dashboard -ErrorAction SilentlyContinue
Get-Process DesktopOrganizer.Core -ErrorAction SilentlyContinue

Stop-Process -Name DesktopOrganizer.Dashboard -Force -ErrorAction SilentlyContinue
Stop-Process -Name DesktopOrganizer.Core -Force -ErrorAction SilentlyContinue
```

### 3. 保存后桌面没有立即联动

先检查：

- `Core` 是否真的在运行
- `Dashboard` 和 `Core` 是否指向同一个 `DESKTOP_ORGANIZER_CONFIG_PATH`
- 你保存的是否是当前要测试的那个分组
- 当前锚点快捷方式是否真的在桌面上存在

### 4. 桌面右键菜单没有出现

先检查：

- 是否设置了 `DESKTOP_ORGANIZER_SKIP_SHELL_INTEGRATION=1`
- `Core` 是否启动过正常模式
- 当前进程是否有足够权限写注册表

### 5. `m0-demo non-anchor hit ...`

优先排查：

- 当前命中的桌面图标是否真的是某个分组的第 1 项锚点
- 该分组是否已经被自动保存到你当前使用的 JSON
- 鼠标是否真的停在桌面快捷方式图标本体上
- 先用 `desktop-probe` 看当前命中的桌面图标名称

---

## 推荐验证命令

### 全量构建

```powershell
& "C:\Program Files\dotnet\dotnet.exe" build .\DesktopOrganizer.sln /nodeReuse:false
```

### 全量测试

```powershell
& "C:\Program Files\dotnet\dotnet.exe" test .\DesktopOrganizer.sln /nodeReuse:false
```

### 单独跑 Dashboard 测试

```powershell
& "C:\Program Files\dotnet\dotnet.exe" test .\tests\DesktopOrganizer.Dashboard.Tests\DesktopOrganizer.Dashboard.Tests.csproj
```

### 单独跑 Core 测试

```powershell
& "C:\Program Files\dotnet\dotnet.exe" test .\tests\DesktopOrganizer.Core.Tests\DesktopOrganizer.Core.Tests.csproj
```

---

## 相关文档

- `README.md`
- `PRD-System-Design.md`
- `Milestone-Plan.md`
- `Technical-Validation-Checklist.md`
- `docs/m0-validation-report.md`

---

## 当前调试建议

如果你只是想快速验证最近功能，不要一上来就跑完整链路。建议按下面顺序：

1. 先跑 `Dashboard`，确认图标、滚轮、排序正常
2. 再跑 `Core m0-demo`，确认桌面锚点展开正常
3. 最后测桌面右键新建分组与热重载联动

这样最容易判断问题到底出在 UI、配置、还是 Core 运行时逻辑。
