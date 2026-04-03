# 极简桌面整理工具 V1.0

## Product Requirements & System Design Document

- 版本: V1.0 Draft
- 平台: Windows 10 / Windows 11
- 文档类型: PRD & System Design
- 核心定位: 通过接管桌面快捷方式的交互行为, 让一个图标折叠一组应用, 以最克制的方式改善原生桌面的收纳效率。

---

## 1. 项目概述

### 1.1 一句话定位

一款面向 Windows 用户的极简桌面整理工具, 在不改变原生桌面结构的前提下, 通过一个锚点快捷方式承载整组应用入口。

### 1.2 V1.0 目标

V1.0 聚焦于做成一个可信、低打扰、可交付的桌面收纳闭环:

1. 用户可以把多个应用组织为一个桌面分组。
2. 未展开时, 桌面上只显示一个锚点图标, 保持原生图标观感。
3. 鼠标悬停锚点并滚动滚轮时, 组内其他应用从锚点附近横向滑出。
4. Dashboard 支持拖拽排序、修改组名、配置展开方向与收起逻辑。
5. Core 支持配置热重载、桌面文件监听以及有限自愈。

### 1.3 产品原则

#### 无痕伪装

未触发交互时, 用户看到的仍然是原生桌面图标与文字, 不额外引入背景板、Dock、悬浮条或分区容器。

#### 克制

V1 只解决桌面快捷方式折叠整理问题, 不扩展为启动器、全局搜索、桌面美化平台或云同步产品。

#### 依附 Explorer, 不替代 Explorer

Explorer 始终是桌面图标布局与可视状态的唯一所有者。本产品只做监听、命中判断、透明叠加呈现和受管快捷方式维护。

#### 失败优先静默降级

当桌面状态不可可靠识别时, Core 应暂停增强行为, 而不是强行接管桌面造成异常体验。

---

## 2. 用户故事与使用场景

### 2.1 目标用户

- 桌面上长期堆放大量快捷方式的 Windows 用户
- 希望桌面整洁, 但不接受显性桌面改造工具的用户
- 偏好原生使用习惯, 只接受轻量增强的用户

### 2.2 用户故事

#### 用户故事 1: 收纳常用办公工具

作为一名办公用户, 我希望把 Word、Excel、PowerPoint、浏览器和企业通信工具折叠到一个桌面图标后面, 这样桌面更干净, 又不影响快速启动。

#### 用户故事 2: 不改变桌面习惯

作为一名原生桌面偏好用户, 我不希望桌面上多出新的面板或悬浮区, 我只希望在原有图标交互基础上增加一个隐性的展开动作。

#### 用户故事 3: 快速展开并启动

作为一名重度桌面用户, 我希望鼠标移到锚点上滚一下滚轮就能看到组内应用, 再点一下目标应用即可启动。

#### 用户故事 4: 后台低存在感

作为一名对系统资源敏感的用户, 我希望工具常驻时几乎没有存在感, 不频繁弹窗, 不明显拖慢桌面响应。

#### 用户故事 5: 可视化配置

作为一名整理习惯明确的用户, 我希望能在 Dashboard 里拖拽调整分组顺序, 因为第一项就是锚点, 它直接决定桌面上显示哪个图标。

#### 用户故事 6: 容错与自愈

作为一名可能误删桌面快捷方式的用户, 我希望当前锚点被意外删除时, 系统能在安全前提下自动递补下一项, 避免整个分组失效。

### 2.3 典型使用场景

#### 场景 A: 日常使用

1. 用户登录系统后, Core 静默启动并驻留托盘。
2. 桌面上只看到受管锚点图标。
3. 用户将鼠标移到锚点图标上滚动滚轮。
4. Core 捕获滚轮事件并判定命中受管锚点。
5. Overlay 在锚点附近短暂展开, 子应用横向滑出。
6. 用户点击一个子应用, Core 调用 Shell 启动目标程序。
7. 系统根据收起策略自动或手动收起。

#### 场景 B: 配置分组

1. 用户点击托盘图标打开 Dashboard。
2. Dashboard 读取 JSON 配置并展示分组列表。
3. 用户添加应用到分组并拖拽排序。
4. 用户配置展开方向和收起逻辑。
5. Dashboard 原子写入配置文件。
6. Core 监听到配置变更后热重载并刷新运行状态。

#### 场景 C: 锚点被误删

1. 用户误删桌面上的锚点快捷方式。
2. File Watcher 检测到桌面目录变化。
3. Core 重新校验分组与锚点映射。
4. 若策略允许且判定为可恢复异常, 下一项递补成为锚点。
5. 若无法安全判断, 分组进入 warning 状态并在 Dashboard 中提示修复。

---

## 3. V1 范围与边界

### 3.1 V1 包含

1. 桌面应用分组
2. 单组单锚点机制
3. 鼠标悬停 + 滚轮展开/收起
4. 向左、向右、居中三种横向展开方向
5. 自动收起与手动收起两种模式
6. Dashboard 可视化配置
7. 配置文件热重载
8. 桌面快捷方式监听与有限自愈

### 3.2 V1 不包含

1. 全局搜索与启动器
2. 智能分组或 AI 分类
3. 云同步和多设备同步
4. Explorer 窗口、开始菜单、任务栏等非桌面场景支持
5. 桌面布局重排和图标位置控制
6. 多层级嵌套分组
7. 复杂主题系统和特效编辑器

### 3.3 关键约束

1. 仅支持当前登录用户的标准 Explorer 桌面。
2. 仅承诺在 Windows 10 / 11 主流版本上运行。
3. Core 只在可靠命中桌面锚点时介入, 其余场景一律忽略。
4. 锚点自愈必须尊重用户意图, 不能无限重建已被明确删除的图标。

---

## 4. 功能模块设计

### 4.1 总体模块划分

系统采用双进程分离:

- **Core**: 无主界面的后台常驻进程, 负责 Hook、命中判断、透明叠加、快捷方式维护与托盘。
- **Dashboard**: 按需启动的独立 UI 进程, 负责分组管理、设置修改与异常修复入口。

二者通过本地 JSON 配置文件同步状态。Core 监听配置变更并热重载, Dashboard 负责写配置。

### 4.2 Core 引擎

#### 4.2.1 职责

Core 负责:

1. 监听全局鼠标滚轮事件
2. 判断当前坐标是否命中桌面受管锚点
3. 维护分组展开状态机
4. 渲染短时透明 Overlay
5. 启动子应用
6. 监听桌面文件变化和配置文件变化
7. 执行有限自愈
8. 提供托盘入口与生命周期管理

#### 4.2.2 子模块

##### A. Input Hook Manager

- 安装 `WH_MOUSE_LL` 低层鼠标 Hook
- 快速过滤 `WM_MOUSEWHEEL`
- 提取坐标与滚轮方向
- 将事件转发到内部队列

约束:

- Hook 回调必须极轻量
- 禁止在回调内做磁盘 IO、COM 解析或渲染

##### B. Desktop Context Resolver

- 识别当前是否处于标准桌面视图
- 获取桌面图标几何位置与标识
- 将鼠标坐标映射到具体图标
- 判断该图标是否属于受管锚点

说明:

- 这是 V1 最关键的技术难点
- Explorer 拥有图标布局, Core 只能实时推断, 不能直接控制

##### C. Group State Engine

- 维护 `idle`、`expanding`、`expanded`、`collapsing` 状态
- 根据分组配置决定展开方向与收起逻辑
- 限制同一时刻仅一个分组处于展开态

##### D. Overlay Renderer

- 创建透明、点击穿透、短生命周期的顶层叠加层
- 在锚点附近渲染子应用图标与名称
- 实现滑出、淡入、收回等轻量动画
- 动画结束后及时销毁或隐藏 Overlay

设计要求:

- Overlay 不是永久桌面层
- 不增加背景容器板
- 整体观感尽量贴近原生快捷方式语义

##### E. Shortcut Manager

- 读取和校验 `.lnk` 信息
- 管理锚点与组内成员映射
- 创建、更新、替换受管锚点快捷方式
- 在锚点缺失时执行递补逻辑

##### F. File Watcher & Self-Healing Engine

- 监听桌面目录变化
- 监听配置文件变化
- debounce 高频文件变更
- 发现锚点缺失、路径损坏等异常
- 根据策略执行自愈或标记异常

##### G. Tray & Lifecycle Manager

- 托盘图标与右键菜单
- 打开 Dashboard
- 开机启动
- 暂停 / 恢复 Core
- 安全退出

#### 4.2.3 Core 业务流

##### 流程 1: 滚轮展开

1. 用户将鼠标悬停在桌面图标上滚动滚轮。
2. Core 捕获 `WM_MOUSEWHEEL`。
3. Resolver 判断当前图标是否为受管锚点。
4. 若命中失败, Core 忽略本次事件。
5. 若命中成功, State Engine 进入 expanding。
6. Overlay 在锚点附近展开子应用图标。
7. 动画完成后进入 expanded。

##### 流程 2: 自动收起

1. 分组处于 expanded。
2. 用户鼠标离开展开区域或点击空白区域。
3. 若收起模式为自动收起, State Engine 进入 collapsing。
4. Overlay 执行收起动画后释放资源。

##### 流程 3: 手动收起

1. 分组处于 expanded。
2. 用户再次在锚点区域滚动滚轮。
3. 若收起模式为手动, State Engine 执行收起。

##### 流程 4: 启动子应用

1. 用户点击展开区域内某个子应用。
2. Core 调用 Shell 执行目标。
3. 根据配置决定是否立即收起。

##### 流程 5: 锚点递补

1. File Watcher 检测到锚点快捷方式消失。
2. Shortcut Manager 校验该组剩余成员。
3. 若策略允许且有候选成员, 选择下一项递补为新锚点。
4. 更新受管锚点和运行状态。

### 4.3 Dashboard 控制面板

#### 4.3.1 职责

Dashboard 负责:

1. 查看所有分组及其状态
2. 创建、编辑、删除分组
3. 管理组内应用项
4. 拖拽排序
5. 修改组名
6. 配置展开方向与收起逻辑
7. 展示异常并提供修复入口

#### 4.3.2 页面结构建议

##### 分组列表页

- 分组名称
- 锚点应用名称
- 成员数量
- 展开方向
- 当前健康状态

##### 分组编辑页

- 分组名称编辑
- 组内应用列表
- 拖拽排序
- 锚点预览
- 展开方向设置
- 收起逻辑设置

##### 应用选择器

- 从桌面现有快捷方式导入
- 手动选择目标程序或已有 `.lnk`

##### 设置页

- 开机启动
- 托盘行为
- 动画时长
- 子项间距
- 日志级别
- 异常提示策略

#### 4.3.3 Dashboard 关键规则

1. 组内第一项即锚点候选。
2. 拖拽排序后保存即更新锚点定义。
3. Dashboard 负责配置写入, Core 默认只读配置并做必要运行态缓存。
4. Dashboard 关闭后不影响 Core 运行。

---

## 5. 系统架构与技术建议

### 5.1 架构图

```text
+------------------------------------------------------+
|                Desktop Organizer                     |
+------------------------------------------------------+
|                                                      |
|  +----------------------+     JSON Config      +---+ |
|  | Dashboard.exe (WPF)  | <------------------> |FS | |
|  | - Group Editor       |                      +---+ |
|  | - Settings           |                        ^   |
|  +----------------------+                        |   |
|                                                  |   |
|  +------------------------------------------------+ |
|  | Core.exe                                        | |
|  | - Mouse Hook Manager                            | |
|  | - Desktop Context Resolver                      | |
|  | - Group State Engine                            | |
|  | - Overlay Renderer                              | |
|  | - Shortcut Manager                              | |
|  | - File Watcher                                  | |
|  | - Tray Manager                                  | |
|  +------------------------------------------------+ |
|                                                      |
+------------------------------------------------------+
```

### 5.2 技术选型建议

#### 5.2.1 开发语言

推荐使用 **C# / .NET 8**。

原因:

1. Win32 P/Invoke 生态成熟
2. 对 WPF、文件监听、JSON、托盘能力支持稳定
3. 适合单平台系统工具开发
4. 开发效率与系统接入能力平衡较好

#### 5.2.2 Dashboard UI 框架

推荐使用 **WPF**。

原因:

1. 托盘支持与桌面工具实践成熟
2. Win32 互操作成本较低
3. 足以承载配置面板需求
4. 对 V1 来说, 稳定交付优先于视觉前沿性

WinUI 3 可作为后续视觉升级候选, 但不是 V1 首选。

#### 5.2.3 Core 技术实现思路

##### Win32 输入监听

- 使用 `SetWindowsHookEx` + `WH_MOUSE_LL`
- 仅在回调中采集事件和基本过滤
- 通过内部队列异步完成命中判断与状态流转

##### 透明渲染

- 使用顶层透明窗口
- 结合 `WS_EX_LAYERED`、`WS_EX_TRANSPARENT`
- 使用 `UpdateLayeredWindow` 完成 alpha 渲染
- Overlay 默认为短生命周期、点击穿透

##### 快捷方式管理

- 使用 Shell Link 相关 API 或受控解析库读取 `.lnk`
- 将锚点视为配置驱动的派生对象
- 对用户明确删除行为保持克制

##### 配置同步

- 使用本地 JSON 作为单一持久化来源
- Dashboard 采用临时文件 + 原子替换写入
- Core 监听配置变化并 debounce 重载
- 配置中必须包含 `schemaVersion`

### 5.3 平台边界修正

以下结论应明确写入实现约束:

1. 低层鼠标 Hook 只能告诉系统“滚轮在某个坐标发生”, 不能直接给出“命中了桌面图标 X”。
2. 桌面图标布局属于 Explorer 内部状态, Core 只能发现和推断, 不能承诺强控制。
3. Overlay 应被设计为短暂叠加层, 而不是可长期存在的桌面替换层。
4. 自愈必须区分“意外损坏”与“用户明确删除”, 否则容易破坏信任感。

---

## 6. 数据结构设计

### 6.1 配置目标

配置文件需要覆盖:

1. 全局设置
2. 分组定义
3. 组内顺序
4. 锚点策略
5. 桌面绑定信息
6. 运行态缓存与错误信息

### 6.2 JSON 示例

```json
{
  "schemaVersion": "1.0.0",
  "appVersion": "1.0.0",
  "globalSettings": {
    "launchAtStartup": true,
    "minimizeToTray": true,
    "animationDurationMs": 180,
    "itemSpacingPx": 72,
    "logLevel": "info",
    "collapseModeDefault": "auto_on_leave_or_blank_click",
    "expandDirectionDefault": "right"
  },
  "groups": [
    {
      "id": "grp-office",
      "name": "办公工具",
      "enabled": true,
      "expandDirection": "right",
      "collapseMode": "auto_on_leave_or_blank_click",
      "anchorPolicy": {
        "source": "first_item",
        "allowAutoPromoteOnAnchorMissing": true,
        "respectUserDeletion": true
      },
      "desktopBinding": {
        "desktopFolder": "%USERPROFILE%\\Desktop",
        "managedAnchorShortcutPath": "%USERPROFILE%\\Desktop\\Word.lnk",
        "lastKnownAnchorShortcutName": "Word.lnk",
        "lastKnownAnchorTargetPath": "C:\\Program Files\\Microsoft Office\\root\\Office16\\WINWORD.EXE"
      },
      "items": [
        {
          "id": "item-word",
          "name": "Word",
          "type": "shortcut",
          "shortcutPath": "%USERPROFILE%\\Desktop\\Word.lnk",
          "targetPath": "C:\\Program Files\\Microsoft Office\\root\\Office16\\WINWORD.EXE",
          "arguments": "",
          "workingDirectory": "C:\\Program Files\\Microsoft Office\\root\\Office16",
          "iconSource": "shortcut",
          "enabled": true,
          "order": 0
        },
        {
          "id": "item-excel",
          "name": "Excel",
          "type": "shortcut",
          "shortcutPath": "%USERPROFILE%\\Desktop\\Excel.lnk",
          "targetPath": "C:\\Program Files\\Microsoft Office\\root\\Office16\\EXCEL.EXE",
          "arguments": "",
          "workingDirectory": "C:\\Program Files\\Microsoft Office\\root\\Office16",
          "iconSource": "shortcut",
          "enabled": true,
          "order": 1
        }
      ],
      "runtimeState": {
        "status": "healthy",
        "lastExpandedAt": null,
        "lastAnchorValidationAt": "2026-04-03T10:30:00Z",
        "lastSelfHealAt": null,
        "lastErrorCode": null,
        "lastErrorMessage": null
      }
    }
  ]
}
```

### 6.3 字段说明

#### 顶层字段

| 字段 | 类型 | 必填 | 说明 |
|---|---|---:|---|
| `schemaVersion` | string | 是 | 配置结构版本 |
| `appVersion` | string | 是 | 生成配置的应用版本 |
| `globalSettings` | object | 是 | 全局设置 |
| `groups` | array | 是 | 分组列表 |

#### globalSettings

| 字段 | 类型 | 必填 | 说明 |
|---|---|---:|---|
| `launchAtStartup` | boolean | 是 | 是否开机启动 |
| `minimizeToTray` | boolean | 是 | Dashboard 关闭是否转入托盘 |
| `animationDurationMs` | number | 是 | 动画时长 |
| `itemSpacingPx` | number | 是 | 展开项间距 |
| `logLevel` | string | 是 | `error` / `warn` / `info` / `debug` |
| `collapseModeDefault` | string | 是 | 默认收起模式 |
| `expandDirectionDefault` | string | 是 | 默认展开方向 |

#### groups[]

| 字段 | 类型 | 必填 | 说明 |
|---|---|---:|---|
| `id` | string | 是 | 分组唯一 ID |
| `name` | string | 是 | 分组名称 |
| `enabled` | boolean | 是 | 是否启用 |
| `expandDirection` | string | 是 | `left` / `right` / `center` |
| `collapseMode` | string | 是 | `auto_on_leave_or_blank_click` / `manual_by_wheel` |
| `anchorPolicy` | object | 是 | 锚点策略 |
| `desktopBinding` | object | 是 | 桌面绑定信息 |
| `items` | array | 是 | 组内应用项 |
| `runtimeState` | object | 否 | 运行态缓存 |

#### anchorPolicy

| 字段 | 类型 | 必填 | 说明 |
|---|---|---:|---|
| `source` | string | 是 | V1 固定为 `first_item` |
| `allowAutoPromoteOnAnchorMissing` | boolean | 是 | 锚点缺失时是否允许递补 |
| `respectUserDeletion` | boolean | 是 | 是否尊重用户删除行为 |

#### desktopBinding

| 字段 | 类型 | 必填 | 说明 |
|---|---|---:|---|
| `desktopFolder` | string | 是 | 桌面目录路径 |
| `managedAnchorShortcutPath` | string | 否 | 当前锚点快捷方式路径 |
| `lastKnownAnchorShortcutName` | string | 否 | 上次确认的锚点名称 |
| `lastKnownAnchorTargetPath` | string | 否 | 上次确认的锚点目标路径 |

#### items[]

| 字段 | 类型 | 必填 | 说明 |
|---|---|---:|---|
| `id` | string | 是 | 应用项唯一 ID |
| `name` | string | 是 | 应用显示名 |
| `type` | string | 是 | V1 推荐 `shortcut` |
| `shortcutPath` | string | 否 | 快捷方式路径 |
| `targetPath` | string | 是 | 最终启动目标 |
| `arguments` | string | 否 | 启动参数 |
| `workingDirectory` | string | 否 | 工作目录 |
| `iconSource` | string | 是 | 图标来源 |
| `enabled` | boolean | 是 | 是否启用 |
| `order` | number | 是 | 排序, 0 为锚点 |

#### runtimeState

| 字段 | 类型 | 必填 | 说明 |
|---|---|---:|---|
| `status` | string | 否 | `healthy` / `warning` / `error` |
| `lastExpandedAt` | string/null | 否 | 最近一次展开时间 |
| `lastAnchorValidationAt` | string/null | 否 | 最近一次校验时间 |
| `lastSelfHealAt` | string/null | 否 | 最近一次自愈时间 |
| `lastErrorCode` | string/null | 否 | 最近错误码 |
| `lastErrorMessage` | string/null | 否 | 最近错误描述 |

---

## 7. 状态机与异常策略

### 7.1 分组状态机

```text
IDLE
  -> (wheel on anchor) -> EXPANDING
EXPANDING
  -> (animation complete) -> EXPANDED
EXPANDED
  -> (leave/click blank if auto mode) -> COLLAPSING
  -> (wheel again if manual mode) -> COLLAPSING
  -> (launch item if auto-collapse enabled) -> COLLAPSING
COLLAPSING
  -> (animation complete) -> IDLE
```

### 7.2 异常分类

#### A 类: 可自动恢复

- Explorer 刷新导致桌面视图短暂不可用
- 锚点快捷方式临时缺失
- 配置文件短时间内被覆盖写入

策略:

- debounce
- 重试发现桌面状态
- 若策略允许则做锚点递补

#### B 类: 需用户确认

- 用户明确删除锚点
- 目标程序不存在
- 分组已无可用候选项
- 配置结构损坏

策略:

- 记录 warning / error
- 通过托盘或 Dashboard 提示
- 不自动无限重建

#### C 类: 静默降级

- 非标准桌面上下文
- 命中识别失败
- 多显示器 / DPI 状态暂时无法可靠映射

策略:

- 忽略本次交互
- 保持系统其他能力正常

---

## 8. 非功能需求

### 8.1 性能

1. Core 空闲 CPU 占用应接近零。
2. 常驻内存应保持轻量。
3. 单次展开响应应保持短延迟。
4. Hook 回调不得执行耗时业务逻辑。

### 8.2 稳定性

1. Dashboard 崩溃不应影响 Core 已运行能力。
2. Core 对配置损坏应具备回退机制。
3. Explorer 重启后应支持重新发现桌面状态。
4. 应用退出时必须释放 Hook 和 Overlay 资源。

### 8.3 信任感

1. 不采集与产品目标无关的输入信息。
2. 不上传用户桌面数据。
3. 不做用户难以理解的“自动重建”行为。
4. 自动修复应可解释、可关闭。

---

## 9. 验收标准

### 9.1 功能验收

1. 用户可创建分组并保存。
2. 第一项可作为锚点生效。
3. 滚轮命中锚点时可展开组内应用。
4. 展开方向支持 left / right / center。
5. 收起模式支持自动与手动。
6. Dashboard 可拖拽排序并持久化。
7. 锚点缺失时可按策略递补。
8. 配置变更后 Core 可热重载。

### 9.2 体验验收

1. 未展开时桌面观感接近原生。
2. 不出现显眼的常驻背景板或悬浮面板。
3. 动画轻量、统一、不过度抢眼。
4. Core 无法可靠命中时表现为静默不响应, 而非异常闪烁。

### 9.3 稳定性验收

1. Dashboard 关闭后 Core 继续可用。
2. Explorer 重启后可恢复监听与状态发现。
3. 配置文件损坏不会导致整体崩溃。
4. 应用退出后系统资源释放完整。

---

## 10. 后续迭代规划

### V1.1

1. 新应用接管建议
2. 异常恢复中心
3. 更多动画参数

### V1.2

1. 分组模板
2. 更完整的多显示器 / DPI 兼容
3. Dashboard 快捷键唤起
4. 更稳健的受管锚点标识机制

### V2.0

1. 更现代的 Dashboard 视觉升级
2. 更强的用户意图判断与自愈策略
3. 更高级的分组规则与推荐
4. 更完善的 IPC 替代纯 JSON 同步

---

## 11. 结论

这款产品的价值不在于“创造一个新的桌面”, 而在于“在几乎不被察觉的前提下改善原生桌面的收纳效率”。

V1 的成功标准不是功能堆叠, 而是以最克制、最可信的方式完成一个真实可用的闭环: 桌面仍然像原来的桌面, 只是一个图标背后开始有了整组应用的组织能力。
