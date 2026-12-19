# TimeBeacon engineering context

## Current baseline

- .NET 10.0.405, C# 14, nullable enabled, implicit usings enabled, warnings as errors.
- WPF application targeting `net10.0-windows`.
- Platform-neutral core library targeting `net10.0`.
- MSTest 4 test project.
- Root solution: `TimeWidget.slnx`.
- User-facing name and executable: **TimeBeacon** / `TimeBeacon.exe`.
- Internal projects and namespaces intentionally remain `TimeWidget.*`.

WPF is Windows-only. Do not imply that the UI can run on macOS or Linux merely because the .NET
SDK is cross-platform. Cross-compilation from macOS is supported; actual execution is not.

## Project boundaries

```text
src/TimeWidget.Core/        platform-neutral domain logic
src/TimeWidget.App/         WPF UI, Windows events, registry, power, and native interop
tests/TimeWidget.Core.Tests deterministic platform-neutral tests
installer/                  Inno Setup definition
scripts/                    packaging scripts
packaging/                  files included with distributable packages
doc/spec/                   committed behavior and acceptance criteria
doc/plans/future/           considered but not yet committed future behavior
```

Keep time accounting, countdown state, daily history, transition normalization, and reflection
deduplication in the core project. Keep WPF windows, dispatchers, accessibility presentation,
Windows registry, global hotkeys, session events, battery APIs, and z-order behavior in the app.

## Architecture preferences

- Keep the composition small and explicit. Do not add MediatR, a generic repository, a database,
  a web server, or a DI framework without a concrete need.
- Prefer compile-time, typed code over reflection and dynamic behavior.
- Use monotonic elapsed time for durations and wall-clock time only for labels, local-day
  boundaries, persistence timestamps, and crash-recovery deadlines.
- Isolate native calls behind narrow wrappers and preserve testability of core state machines.
- Treat lock, sleep, sign-out, shutdown, idle crossing, midnight, clock changes, crashes, and
  display topology changes as normal states, not rare exceptions.

## Persistence and migration

Current user data lives under `%LOCALAPPDATA%\TimeBeacon` in versioned JSON. The app migrates the
legacy `%LOCALAPPDATA%\TimeWidget` directory on first TimeBeacon launch when possible.

- `settings.json` contains preferences and widget position.
- `state.json` contains active totals, session state, completed-day history, last unplug data,
  timer recovery, transition task, captured comparison state, and reflection records.
- Write through a temporary file, flush, and atomically replace the primary file.
- Keep a recoverable backup where implemented.
- Migrations must preserve readable existing user data. Never silently discard it.
- Bound retained data: 31 completed daily totals and 365 days of reflection records.
- **Delete local history** removes daily totals, unplug history, and reflection records while
  preserving appearance/settings unless the specification changes.

## Windows integration

- `GetLastInputInfo` supplies idle duration.
- Windows power status/notifications supply battery and AC transitions.
- `RegisterHotKey` supplies the global reveal shortcut; do not install a persistent keyboard
  hook or log input.
- Session and power events end/restart active sessions and clear expired timer UI as specified.
- Startup is per-user through HKCU and requires no administrator rights or Windows service.
- Single-instance coordination is per Windows user.
- Prefer supported z-order APIs. Do not depend on undocumented `WorkerW`/`Progman` parenting
  without an explicit, tested product decision.

## Performance and battery discipline

- Reuse the shared one-second UI tick; do not add busy waits or sub-second polling.
- Drive battery updates primarily from notifications, with low-frequency recovery polling.
- Do no work while suspended and never inhibit Windows sleep/display timeout.
- Avoid continuous animation, network traffic, frequent disk writes, and unbounded histories.
- The updater is the sole approved network client: one daily public GitHub Release check when
  enabled, plus a user-approved installer download with mandatory SHA-256 verification.
- Measure claims on representative Windows hardware before trading clarity for micro-optimizations.

## Testing expectations

Add deterministic core tests for threshold boundaries, midnight/DST/clock changes, recovery,
deduplication, migration, pruning, and session-ending behavior. Windows manual/integration tests
must cover real battery changes, lock/sleep/lid behavior, z-order, shortcut collisions, multiple
monitors, scaling, High Contrast, screen readers, startup, installer upgrade, and uninstall.

Current CI compiles the WPF application and runs tests on `windows-latest` for pushes and pull
requests targeting `main`.
