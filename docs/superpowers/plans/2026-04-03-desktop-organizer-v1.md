# Desktop Organizer V1 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Windows-only V1 desktop organizer that groups shortcuts behind a single anchor icon, expands children on mouse wheel, and provides a WPF Dashboard for configuration.

**Architecture:** Use a .NET 8 solution with three projects: `DesktopOrganizer.Core` for the background resident process and shell-sensitive integrations, `DesktopOrganizer.Dashboard` for the on-demand WPF configuration UI, and `DesktopOrganizer.Shared` for configuration contracts and shared models. Keep all Explorer-sensitive logic in thin, defensive adapters and make JSON config the single persistent source of truth.

**Tech Stack:** C# / .NET 8, WPF, Win32 P/Invoke, System.Text.Json, xUnit, FluentAssertions, optional source-generated interop if needed.

---

## File Structure

### Solution Root

- Create: `DesktopOrganizer.sln`
- Create: `Directory.Build.props`
- Create: `README.md`
- Create: `.gitignore`

### Shared Contracts

- Create: `src/DesktopOrganizer.Shared/DesktopOrganizer.Shared.csproj`
- Create: `src/DesktopOrganizer.Shared/Configuration/AppConfig.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/GlobalSettings.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/GroupConfig.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/AnchorPolicy.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/DesktopBinding.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/ItemConfig.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/RuntimeState.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/Enums.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/ConfigStore.cs`

### Core Runtime

- Create: `src/DesktopOrganizer.Core/DesktopOrganizer.Core.csproj`
- Create: `src/DesktopOrganizer.Core/Program.cs`
- Create: `src/DesktopOrganizer.Core/Bootstrap/CoreHost.cs`
- Create: `src/DesktopOrganizer.Core/Input/MouseWheelHook.cs`
- Create: `src/DesktopOrganizer.Core/Input/WheelEvent.cs`
- Create: `src/DesktopOrganizer.Core/Desktop/DesktopContextResolver.cs`
- Create: `src/DesktopOrganizer.Core/Desktop/DesktopIconSnapshot.cs`
- Create: `src/DesktopOrganizer.Core/Overlay/OverlayWindow.cs`
- Create: `src/DesktopOrganizer.Core/Overlay/OverlayLayoutCalculator.cs`
- Create: `src/DesktopOrganizer.Core/Groups/GroupStateEngine.cs`
- Create: `src/DesktopOrganizer.Core/Groups/GroupSession.cs`
- Create: `src/DesktopOrganizer.Core/Shortcuts/ShortcutManager.cs`
- Create: `src/DesktopOrganizer.Core/Shortcuts/AnchorPromotionPolicy.cs`
- Create: `src/DesktopOrganizer.Core/Watchers/ConfigFileWatcher.cs`
- Create: `src/DesktopOrganizer.Core/Watchers/DesktopFileWatcher.cs`
- Create: `src/DesktopOrganizer.Core/Tray/TrayController.cs`

### Dashboard UI

- Create: `src/DesktopOrganizer.Dashboard/DesktopOrganizer.Dashboard.csproj`
- Create: `src/DesktopOrganizer.Dashboard/App.xaml`
- Create: `src/DesktopOrganizer.Dashboard/App.xaml.cs`
- Create: `src/DesktopOrganizer.Dashboard/MainWindow.xaml`
- Create: `src/DesktopOrganizer.Dashboard/MainWindow.xaml.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/MainWindowViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/GroupEditorViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/AppPickerViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/RepairCenterViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/SettingsViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/Views/GroupEditorView.xaml`
- Create: `src/DesktopOrganizer.Dashboard/Views/AppPickerDialog.xaml`
- Create: `src/DesktopOrganizer.Dashboard/Views/RepairCenterView.xaml`
- Create: `src/DesktopOrganizer.Dashboard/Views/SettingsView.xaml`
- Create: `src/DesktopOrganizer.Dashboard/Services/DashboardConfigService.cs`

### Tests

- Create: `tests/DesktopOrganizer.Shared.Tests/DesktopOrganizer.Shared.Tests.csproj`
- Create: `tests/DesktopOrganizer.Shared.Tests/Configuration/ConfigStoreTests.cs`
- Create: `tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj`
- Create: `tests/DesktopOrganizer.Core.Tests/Desktop/DesktopLayoutProjectionTests.cs`
- Create: `tests/DesktopOrganizer.Core.Tests/Groups/GroupStateEngineTests.cs`
- Create: `tests/DesktopOrganizer.Core.Tests/Overlay/OverlayLayoutCalculatorTests.cs`
- Create: `tests/DesktopOrganizer.Core.Tests/Shortcuts/AnchorPromotionPolicyTests.cs`
- Create: `tests/DesktopOrganizer.Core.Tests/Configuration/ConfigReloadTests.cs`

---

### Task 1: Bootstrap the Solution

**Files:**
- Create: `DesktopOrganizer.sln`
- Create: `Directory.Build.props`
- Create: `.gitignore`
- Create: `README.md`
- Create: `src/DesktopOrganizer.Shared/DesktopOrganizer.Shared.csproj`
- Create: `src/DesktopOrganizer.Core/DesktopOrganizer.Core.csproj`
- Create: `src/DesktopOrganizer.Dashboard/DesktopOrganizer.Dashboard.csproj`
- Create: `tests/DesktopOrganizer.Shared.Tests/DesktopOrganizer.Shared.Tests.csproj`
- Create: `tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj`

- [ ] **Step 1: Create the solution and project skeleton**

Run:

```bash
dotnet new sln -n DesktopOrganizer
dotnet new classlib -n DesktopOrganizer.Shared -o src/DesktopOrganizer.Shared
dotnet new classlib -n DesktopOrganizer.Core -o src/DesktopOrganizer.Core
dotnet new wpf -n DesktopOrganizer.Dashboard -o src/DesktopOrganizer.Dashboard
dotnet new xunit -n DesktopOrganizer.Shared.Tests -o tests/DesktopOrganizer.Shared.Tests
dotnet new xunit -n DesktopOrganizer.Core.Tests -o tests/DesktopOrganizer.Core.Tests
```

- [ ] **Step 2: Add all projects to the solution and wire references**

Run:

```bash
dotnet sln DesktopOrganizer.sln add src/DesktopOrganizer.Shared/DesktopOrganizer.Shared.csproj
dotnet sln DesktopOrganizer.sln add src/DesktopOrganizer.Core/DesktopOrganizer.Core.csproj
dotnet sln DesktopOrganizer.sln add src/DesktopOrganizer.Dashboard/DesktopOrganizer.Dashboard.csproj
dotnet sln DesktopOrganizer.sln add tests/DesktopOrganizer.Shared.Tests/DesktopOrganizer.Shared.Tests.csproj
dotnet sln DesktopOrganizer.sln add tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj
dotnet add src/DesktopOrganizer.Core/DesktopOrganizer.Core.csproj reference src/DesktopOrganizer.Shared/DesktopOrganizer.Shared.csproj
dotnet add src/DesktopOrganizer.Dashboard/DesktopOrganizer.Dashboard.csproj reference src/DesktopOrganizer.Shared/DesktopOrganizer.Shared.csproj
dotnet add tests/DesktopOrganizer.Shared.Tests/DesktopOrganizer.Shared.Tests.csproj reference src/DesktopOrganizer.Shared/DesktopOrganizer.Shared.csproj
dotnet add tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj reference src/DesktopOrganizer.Core/DesktopOrganizer.Core.csproj
dotnet add tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj reference src/DesktopOrganizer.Shared/DesktopOrganizer.Shared.csproj
```

- [ ] **Step 3: Add shared build settings**

Write `Directory.Build.props` with a single source of truth for target framework, nullable, implicit usings, and warning level.

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net8.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```

- [ ] **Step 4: Run the first build**

Run:

```bash
dotnet build DesktopOrganizer.sln
```

Expected: build succeeds with an empty but valid solution.

---

### Task 2: Define Shared Configuration Contracts and Atomic Config Storage

**Files:**
- Create: `src/DesktopOrganizer.Shared/Configuration/AppConfig.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/GlobalSettings.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/GroupConfig.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/AnchorPolicy.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/DesktopBinding.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/ItemConfig.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/RuntimeState.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/Enums.cs`
- Create: `src/DesktopOrganizer.Shared/Configuration/ConfigStore.cs`
- Test: `tests/DesktopOrganizer.Shared.Tests/Configuration/ConfigStoreTests.cs`

- [ ] **Step 1: Write the failing configuration tests**

Write tests for:

1. load valid config
2. save config atomically
3. reject malformed config
4. preserve ordering of items by `order`
5. persist the explicit-dashboard-delete tombstone without losing the last known good config

```csharp
[Fact]
public async Task SaveAsync_writes_temp_then_replaces_target_file()
{
    // Arrange / Act / Assert
}
```

- [ ] **Step 2: Run the shared tests and confirm failure**

Run:

```bash
dotnet test tests/DesktopOrganizer.Shared.Tests/DesktopOrganizer.Shared.Tests.csproj --filter ConfigStore
```

Expected: fail because configuration types and store do not exist yet.

- [ ] **Step 3: Implement the configuration model**

Use explicit, immutable-friendly records or classes with required properties.

```csharp
public sealed class AppConfig
{
    public required string SchemaVersion { get; init; }
    public required string AppVersion { get; init; }
    public required GlobalSettings GlobalSettings { get; init; }
    public required IReadOnlyList<GroupConfig> Groups { get; init; }
}
```

Model requirements:

1. `GroupConfig` must include group name, expand direction, collapse mode, and item list.
2. `AnchorPolicy` must include `RespectUserDeletion`.
3. `DesktopBinding` must include the managed anchor path.
4. `RuntimeState` must carry a V1-safe tombstone marker for explicit Dashboard-initiated anchor removal, such as `AnchorSuppressedByUser` and `AnchorSuppressedAt`.

- [ ] **Step 4: Implement `ConfigStore` with atomic write semantics**

Requirements:

1. write to `*.tmp`
2. flush to disk
3. replace target file atomically
4. throw a domain-specific exception on malformed input

- [ ] **Step 5: Re-run tests**

Run:

```bash
dotnet test tests/DesktopOrganizer.Shared.Tests/DesktopOrganizer.Shared.Tests.csproj --filter ConfigStore
```

Expected: all `ConfigStore` tests pass.

---

### Task 3: Create the Core Host, Logging, and Tray Skeleton

**Files:**
- Create: `src/DesktopOrganizer.Core/Program.cs`
- Create: `src/DesktopOrganizer.Core/Bootstrap/CoreHost.cs`
- Create: `src/DesktopOrganizer.Core/Tray/TrayController.cs`
- Modify: `src/DesktopOrganizer.Core/DesktopOrganizer.Core.csproj`

- [ ] **Step 1: Add a smoke test for Core host startup if feasible**

If host construction can be tested without shell integration, add a simple unit test that ensures dependencies wire correctly. If not feasible yet, document why and defer until the first testable service exists.

- [ ] **Step 2: Implement `Program.cs` and `CoreHost`**

Core host responsibilities:

1. load config
2. initialize tray
3. initialize hook pipeline
4. initialize watchers
5. block until shutdown

```csharp
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        using var host = CoreHost.Create(args);
        return host.Run();
    }
}
```

- [ ] **Step 3: Implement a minimal tray menu**

Menu items:

1. Open Dashboard
2. Pause Core
3. Resume Core
4. Exit

- [ ] **Step 4: Run a build to confirm the Core boots**

Run:

```bash
dotnet build src/DesktopOrganizer.Core/DesktopOrganizer.Core.csproj
```

Expected: Core project builds successfully.

---

### Task 4: Build the Mouse Wheel Hook Pipeline

**Files:**
- Create: `src/DesktopOrganizer.Core/Input/WheelEvent.cs`
- Create: `src/DesktopOrganizer.Core/Input/MouseWheelHook.cs`
- Modify: `src/DesktopOrganizer.Core/Bootstrap/CoreHost.cs`

- [ ] **Step 1: Write a unit test for wheel delta normalization if logic is extractable**

Add a small test around conversion from raw mouse data to direction enum or signed delta.

- [ ] **Step 2: Implement the wheel event contract**

```csharp
public sealed record WheelEvent(
    Point ScreenPoint,
    int Delta,
    DateTimeOffset Timestamp);
```

- [ ] **Step 3: Implement `MouseWheelHook`**

Requirements:

1. install `WH_MOUSE_LL`
2. filter only `WM_MOUSEWHEEL`
3. enqueue `WheelEvent`
4. always call next hook
5. avoid IO or COM in callback

- [ ] **Step 4: Add structured logging around install and uninstall**

- [ ] **Step 5: Run targeted build**

Run:

```bash
dotnet build src/DesktopOrganizer.Core/DesktopOrganizer.Core.csproj
```

Expected: hook pipeline compiles without warnings.

---

### Task 5: Implement Desktop Discovery and Hit-Testing Spike

**Files:**
- Create: `src/DesktopOrganizer.Core/Desktop/DesktopContextResolver.cs`
- Create: `src/DesktopOrganizer.Core/Desktop/DesktopIconSnapshot.cs`
- Create: `tests/DesktopOrganizer.Core.Tests/Desktop/DesktopLayoutProjectionTests.cs`
- Modify: `src/DesktopOrganizer.Core/Bootstrap/CoreHost.cs`

- [ ] **Step 1: Write tests for pure geometry logic**

Keep Explorer-specific interop out of the unit tests. Test only rectangle hit-testing, distance calculations, and expansion anchor math.

```csharp
[Fact]
public void HitTest_returns_null_when_point_is_outside_all_icon_bounds()
{
}
```

- [ ] **Step 2: Run the desktop tests and confirm failure**

Run:

```bash
dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj --filter DesktopLayoutProjection
```

Expected: fail because projection and snapshot types do not exist yet.

- [ ] **Step 3: Implement `DesktopIconSnapshot` and pure hit-test helpers**

```csharp
public sealed record DesktopIconSnapshot(
    string DisplayName,
    string FullPath,
    Rect Bounds);
```

- [ ] **Step 4: Implement `DesktopContextResolver` behind a thin interface**

Responsibilities:

1. detect whether current context is the standard desktop
2. obtain desktop icon snapshots
3. map screen coordinates to a snapshot
4. return null when discovery is unreliable

- [ ] **Step 5: Add a manual spike harness for real Explorer validation**

Do not unit test Explorer internals. Add a debug-only command or log mode that prints the resolved icon for the current cursor position.

- [ ] **Step 6: Re-run desktop tests**

Run:

```bash
dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj --filter DesktopLayoutProjection
```

Expected: geometry tests pass.

---

### Task 6: Build Overlay Layout and Transparent Window Rendering

**Files:**
- Create: `src/DesktopOrganizer.Core/Overlay/OverlayLayoutCalculator.cs`
- Create: `src/DesktopOrganizer.Core/Overlay/OverlayWindow.cs`
- Test: `tests/DesktopOrganizer.Core.Tests/Overlay/OverlayLayoutCalculatorTests.cs`

- [ ] **Step 1: Write failing layout tests for left, right, and center expansion**

```csharp
[Theory]
[InlineData(ExpandDirection.Right)]
[InlineData(ExpandDirection.Left)]
[InlineData(ExpandDirection.Center)]
public void Calculate_returns_expected_item_positions(ExpandDirection direction)
{
}
```

- [ ] **Step 2: Run the overlay tests and confirm failure**

Run:

```bash
dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj --filter OverlayLayoutCalculator
```

Expected: fail because layout calculator does not exist yet.

- [ ] **Step 3: Implement `OverlayLayoutCalculator`**

It should calculate item positions from:

1. anchor bounds
2. item count
3. spacing
4. direction

- [ ] **Step 4: Implement `OverlayWindow` as a thin rendering shell**

Requirements:

1. top-level transparent window
2. click-through for empty area
3. explicit show / update / hide lifecycle
4. no business logic in rendering class

- [ ] **Step 5: Re-run the layout tests**

Run:

```bash
dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj --filter OverlayLayoutCalculator
```

Expected: all layout tests pass.

---

### Task 7: Implement Group State Engine and Launch Flow

**Files:**
- Create: `src/DesktopOrganizer.Core/Groups/GroupStateEngine.cs`
- Create: `src/DesktopOrganizer.Core/Groups/GroupSession.cs`
- Create: `src/DesktopOrganizer.Core/Shortcuts/ShortcutManager.cs`
- Test: `tests/DesktopOrganizer.Core.Tests/Groups/GroupStateEngineTests.cs`

- [ ] **Step 1: Write failing state-transition tests**

Test cases:

1. idle -> expanding on wheel over anchor
2. expanded -> collapsing on auto-leave
3. expanded -> collapsing on manual second wheel
4. item launch triggers collapse when configured

- [ ] **Step 2: Run the group-state tests and confirm failure**

Run:

```bash
dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj --filter GroupStateEngine
```

Expected: fail because group state engine does not exist yet.

- [ ] **Step 3: Implement the state engine**

```csharp
public enum GroupVisualState
{
    Idle,
    Expanding,
    Expanded,
    Collapsing
}
```

- [ ] **Step 4: Implement `ShortcutManager` launch behavior**

Requirements:

1. launch from item config
2. respect arguments and working directory
3. report launch failures cleanly

- [ ] **Step 5: Re-run the state tests**

Run:

```bash
dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj --filter GroupStateEngine
```

Expected: state engine tests pass.

---

### Task 8: Build Dashboard Configuration Editing

**Files:**
- Create: `src/DesktopOrganizer.Dashboard/App.xaml`
- Create: `src/DesktopOrganizer.Dashboard/App.xaml.cs`
- Create: `src/DesktopOrganizer.Dashboard/MainWindow.xaml`
- Create: `src/DesktopOrganizer.Dashboard/MainWindow.xaml.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/MainWindowViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/GroupEditorViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/AppPickerViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/RepairCenterViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/ViewModels/SettingsViewModel.cs`
- Create: `src/DesktopOrganizer.Dashboard/Views/GroupEditorView.xaml`
- Create: `src/DesktopOrganizer.Dashboard/Views/AppPickerDialog.xaml`
- Create: `src/DesktopOrganizer.Dashboard/Views/RepairCenterView.xaml`
- Create: `src/DesktopOrganizer.Dashboard/Views/SettingsView.xaml`
- Create: `src/DesktopOrganizer.Dashboard/Services/DashboardConfigService.cs`

- [ ] **Step 1: Build the minimal view-model contracts first**

Define view models for:

1. group list
2. selected group editor
3. global settings editor
4. app picker dialog
5. repair center / health state summary

- [ ] **Step 2: Implement config loading and saving in `DashboardConfigService`**

Use `ConfigStore` from the shared project. Dashboard is the default config writer.

- [ ] **Step 3: Implement the WPF main window layout**

The UI must include:

1. left-side group list
2. right-side editor pane
3. save / cancel actions
4. drag-and-drop reorder for group items
5. create group and delete group actions
6. group name editor
7. expand direction selector
8. collapse mode selector
9. group health badge or status line
10. repair entry that opens `RepairCenterView`

- [ ] **Step 4: Implement item management flows**

Required flows:

1. import from current desktop shortcuts
2. add existing `.lnk` manually
3. remove item from group
4. persist item order

- [ ] **Step 5: Wire sorting so the first item becomes the anchor candidate**

- [ ] **Step 6: Add explicit verification for Dashboard save and Core reload**

Manual verification script:

1. create a group
2. rename the group
3. add at least two items
4. reorder items so item B becomes first
5. save configuration
6. confirm JSON reflects the new order and group metadata
7. confirm Core reloads and maps item B as the new anchor candidate

- [ ] **Step 7: Build the Dashboard project**

Run:

```bash
dotnet build src/DesktopOrganizer.Dashboard/DesktopOrganizer.Dashboard.csproj
```

Expected: Dashboard builds cleanly.

---

### Task 9: Add File Watchers, Hot Reload, and Anchor Promotion Policy

**Files:**
- Create: `src/DesktopOrganizer.Core/Watchers/ConfigFileWatcher.cs`
- Create: `src/DesktopOrganizer.Core/Watchers/DesktopFileWatcher.cs`
- Create: `src/DesktopOrganizer.Core/Shortcuts/AnchorPromotionPolicy.cs`
- Test: `tests/DesktopOrganizer.Core.Tests/Shortcuts/AnchorPromotionPolicyTests.cs`
- Test: `tests/DesktopOrganizer.Core.Tests/Configuration/ConfigReloadTests.cs`

- [ ] **Step 1: Write failing tests for anchor promotion policy**

Cases:

1. promote next enabled item when anchor missing
2. do not auto-promote when `respectUserDeletion=true` and the config contains a Dashboard-written tombstone that marks the anchor as explicitly suppressed by the user
3. return warning result when no eligible replacement exists

- [ ] **Step 2: Write failing tests for config reload debounce**

Cases:

1. multiple file write events collapse into one reload
2. malformed config does not replace last known good config

- [ ] **Step 3: Run the watcher and promotion tests and confirm failure**

Run:

```bash
dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj --filter "AnchorPromotionPolicy|ConfigReload"
```

Expected: fail because watchers and policy types do not exist yet.

- [ ] **Step 4: Implement `AnchorPromotionPolicy`**

It should return an explicit result object with:

1. action taken
2. replacement item if any
3. warning message if manual review is required

V1 deletion rule:

1. Treat deletion as explicit only when it was initiated through Dashboard and persisted as a tombstone in config.
2. Treat raw filesystem disappearance as ambiguous, not explicit user intent.
3. When disappearance is ambiguous and `respectUserDeletion=true`, degrade to warning / no auto-promotion until the user confirms repair.

- [ ] **Step 5: Implement file watchers with debounce and last-known-good rollback**

Watcher requirements:

1. debounce repeated change events
2. keep the last known good config in memory
3. never let a malformed config replace the active config
4. only clear a tombstone when Dashboard or a deliberate repair action does so

- [ ] **Step 6: Re-run the watcher and promotion tests**

Run:

```bash
dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj --filter "AnchorPromotionPolicy|ConfigReload"
```

Expected: all selected tests pass.

---

### Task 10: Integrate the End-to-End Happy Path

**Files:**
- Modify: `src/DesktopOrganizer.Core/Bootstrap/CoreHost.cs`
- Modify: `src/DesktopOrganizer.Core/Input/MouseWheelHook.cs`
- Modify: `src/DesktopOrganizer.Core/Desktop/DesktopContextResolver.cs`
- Modify: `src/DesktopOrganizer.Core/Overlay/OverlayWindow.cs`
- Modify: `src/DesktopOrganizer.Core/Groups/GroupStateEngine.cs`
- Modify: `src/DesktopOrganizer.Core/Shortcuts/ShortcutManager.cs`

- [ ] **Step 1: Wire the wheel event pipeline into desktop hit-testing**

- [ ] **Step 2: Map hit-tested anchor to configured group**

- [ ] **Step 3: Render overlay from current group state**

- [ ] **Step 4: Route item click back into `ShortcutManager`**

- [ ] **Step 5: Add guarded logging for null / unreliable desktop context**

- [ ] **Step 6: Perform a manual happy-path check**

Manual verification script:

1. start Core
2. verify tray icon exists
3. hover anchor and wheel once
4. verify overlay expands
5. click child item
6. verify target launches
7. verify overlay collapses according to mode

Expected: all seven steps work in order on a standard desktop.

---

### Task 11: Run Full Verification and Prepare Packaging Baseline

**Files:**
- Modify: `README.md`
- Create: `samples/desktop-organizer.sample.json`
- Create: `docs/known-issues.md`

- [ ] **Step 1: Run the full automated test suite**

Run:

```bash
dotnet test DesktopOrganizer.sln
```

Expected: all test projects pass.

- [ ] **Step 2: Run a full build**

Run:

```bash
dotnet build DesktopOrganizer.sln
```

Expected: solution builds with zero warnings.

- [ ] **Step 3: Document setup, desktop assumptions, and known limitations**

README must cover:

1. supported OS
2. Explorer dependency
3. standard desktop only
4. known DPI / multi-monitor caveats
5. config file location

- [ ] **Step 4: Produce a sample config file**

- [ ] **Step 5: Record at least one manual verification run**

Capture:

1. standard desktop happy path
2. config edit -> Core reload
3. anchor-missing recovery path

---

## Atomic Commit Checkpoints

Use small, green-build commits so low-context workers can stop safely at any checkpoint.

1. `chore: bootstrap desktop organizer solution`
2. `feat: add shared config contracts and atomic config store`
3. `feat: add core host and tray skeleton`
4. `feat: add wheel hook pipeline and desktop hit-test spike`
5. `feat: add overlay layout and transparent window shell`
6. `feat: add group state engine and shortcut launch flow`
7. `feat: add dashboard configuration editor`
8. `feat: add watchers hot reload and anchor promotion policy`
9. `feat: integrate end-to-end desktop organizer flow`
10. `docs: add setup notes sample config and known issues`

Each checkpoint requires:

1. relevant tests pass
2. project build is green
3. any new manual verification note is captured before moving on

---

## Verification Checklist

Before calling the implementation complete, verify all of the following:

1. `dotnet test DesktopOrganizer.sln` passes.
2. `dotnet build DesktopOrganizer.sln` passes.
3. Standard desktop happy path works manually.
4. Dashboard save triggers Core reload.
5. Invalid config falls back to last known good config.
6. Anchor-missing policy behaves according to `respectUserDeletion`.
7. Overlay does not leave a stuck window or focus artifact.

---

## Scope Guards

Do not add these during V1 execution:

1. cloud sync
2. keyboard launcher
3. Explorer window support beyond the desktop surface
4. theme system
5. nested groups
6. auto-classification

---

## Handoff Notes

1. The hardest implementation area is still `DesktopContextResolver`; treat it as a discoverable adapter, not as a permanently stable Windows contract.
2. Keep all shell-sensitive code small, logged, and replaceable.
3. Prefer unit tests for pure logic and manual verification for Explorer-coupled behavior.
4. If desktop hit-testing remains unreliable after focused effort, reduce V1 scope before expanding the Dashboard.
