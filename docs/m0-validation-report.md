# M0 Validation Report

## Scope

This report captures the current M0 evidence for the Desktop Organizer V1 proof-of-concept branch.

## Environment

- Workspace: `D:\codehub\ai_lab\desktop_manager\.worktrees\desktop-organizer-v1`
- SDK: .NET SDK 8.0.419 from `D:\DevEnvironment\dotnet`
- OS: Windows 10.0.26200 x64

## Automated Evidence

### TV-01: Global Wheel Hook Availability

Command pattern used:

```powershell
DesktopOrganizer.Core.exe wheel-probe
```

Observed output after injecting a synthetic wheel event:

```text
wheel-probe active; press Ctrl+C to stop.
wheel delta=120 x=70 y=123 at=2026-04-03T13:16:53.4816652+00:00
```

Status: PASS (first positive evidence)

### TV-02: Desktop Icon Hit Recognition

Command pattern used:

```powershell
DesktopOrganizer.Core.exe desktop-probe
```

Observed output on the real desktop:

```text
desktop icons captured=51
icon name=CC Switch left=0 top=5 width=74 height=72
...
cursor-hit name=CC Switch x=37 y=41
```

Status: PASS (first positive evidence on standard desktop)

Explorer restart recovery validation:

```text
desktop icons captured=51
icon name=CC Switch left=0 top=5 width=74 height=72
...
cursor-hit none x=2288 y=693
```

Interpretation:

- Explorer can be stopped and restarted.
- `desktop-probe` continues to enumerate real desktop icons after restart.

Status: PASS (Explorer restart recovery baseline)

### TV-03: Transparent Overlay Rendering Shell

Command pattern used:

```powershell
DesktopOrganizer.Core.exe overlay-probe
```

Probe exports a self-captured preview through `DESKTOP_ORGANIZER_OVERLAY_CAPTURE_PATH`.

Observed output:

```text
overlay-probe showing at x=400 y=400
overlay-probe preview=D:\codehub\ai_lab\desktop_manager\.worktrees\desktop-organizer-v1\artifacts\m0-overlay-preview.png
overlay-probe completed
whiteCount=748 blueCount=776
```

Interpretation:

- White and blue outline pixels are present in the exported preview.
- The overlay form opens and closes without build or runtime errors.

Status: PASS (rendering shell evidence)

Directional live probe evidence:

```text
direction=left whiteCount=1003 blueCount=776
direction=center whiteCount=62 blueCount=779
```

Interpretation:

- `Left` and `Center` directions now both render visible child geometry in live probe previews.
- The earlier left-direction clipping bug was fixed by scene normalization.

Status: PASS (directional rendering baseline)

### TV-04: Single-Group Closed Loop Skeleton

Command pattern used:

```powershell
DesktopOrganizer.Core.exe m0-demo
```

Observed output after moving the cursor onto a known desktop icon, injecting a wheel event, and clicking the first child target:

```text
m0-demo active; move cursor over a desktop icon and send mouse wheel. Press Ctrl+C to stop.
m0-demo hit name=CC Switch x=37 y=41 delta=120
m0-demo overlay-show x=37 y=41
m0-demo child-launch target=powershell.exe
m0-demo overlay-closed
```

Interpretation:

- Wheel event is captured.
- Screen coordinate is resolved to a real desktop icon.
- Overlay opens and auto-collapses on the same flow.
- First child target is clickable and launches a hidden process without disturbing the desktop session.

Status: PASS (base loop with click-to-launch proof)

Recording artifact:

- `artifacts/m0-demo-loop.gif`

Interpretation:

- The branch now contains a lightweight animated recording artifact for the expand/collapse probe sequence.

## Remaining Non-Blocking Gaps

The following items remain for post-M0 hardening, but they are not blocking the transition to M1:

1. DPI and multi-monitor behavior still need broader baseline coverage across more icon placements.
2. Overlay proof still relies on self-captured previews more than external compositor capture.

## Supporting Test Evidence

- `dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj` => 16 passing tests
- `dotnet test tests/DesktopOrganizer.Core.Tests/DesktopOrganizer.Core.Tests.csproj` => 18 passing tests
- `OverlayLayoutCalculatorTests` => 3 passing tests covering `Left`, `Right`, and `Center`
- `OverlayHitTesterTests` => 2 passing tests covering child click resolution
- `OverlaySceneLayoutTests` => 2 passing tests covering non-negative scene normalization

## Current Recommendation

M0 is complete enough to enter M1. All P0 items now have positive evidence, the branch includes a repeatable expand/collapse recording artifact, and the remaining gaps are hardening concerns rather than feasibility blockers.
