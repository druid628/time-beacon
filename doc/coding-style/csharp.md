# C# and XAML style

## Toolchain and project boundaries

- Target the SDK pinned in `global.json`, .NET 10, and C# 14.
- Keep nullable reference types and implicit usings enabled. New warnings MUST be fixed because the
  repository treats warnings as errors.
- Platform-neutral timing, persistence models, recovery, history, transition, reflection, and
  update policy belong in `TimeWidget.Core`.
- WPF, XAML, the registry, Windows session and power events, native interop, and global shortcuts
  belong in `TimeWidget.App`.
- Internal project and namespace names remain `TimeWidget.*`; the user-facing product and
  executable are named **TimeBeacon**.
- New dependencies and abstraction layers require a demonstrated need. Prefer the existing small,
  explicit composition.

## Files and formatting

- Use UTF-8, four spaces, and a final newline. Do not use tabs for indentation.
- Use file-scoped namespaces and place `using` directives above the namespace.
- Remove unused usings. Sort `System.*` first and then other namespaces alphabetically, with a
  blank line between groups when more than one group is present.
- Prefer one top-level type per file, with the file named after that type. Small, inseparable value
  types MAY share a file.
- Use Allman braces. Braces are required for every control-flow body, including a one-line body.
- Use one statement and one declaration per line. Avoid consecutive blank lines and trailing
  whitespace.
- Keep lines readable. Wrap long signatures, conditions, and initializers; URLs and user-visible
  strings MAY exceed the usual width when wrapping would reduce clarity.
- Put each member of a multi-line object or collection initializer on its own line and use a
  trailing comma where the syntax permits it.
- Let `dotnet format` settle mechanical formatting rather than hand-aligning code with spaces.

## Naming and member layout

| Item | Style | Example |
| --- | --- | --- |
| Namespace, type, method, property, event, enum member | `PascalCase` | `ScreenTimeEngine` |
| Interface | `I` + `PascalCase` | `IUpdateService` |
| Private instance field | `_camelCase` | `_idleThreshold` |
| Parameter and local | `camelCase` | `idleDuration` |
| Constant | `PascalCase` | `MaximumHistoryDays` |
| Generic parameter | `T` or descriptive `TName` | `TItem` |
| Asynchronous method | `Async` suffix | `CheckForUpdatesAsync` |
| Test class | `<Type>Tests` | `CountdownTimerTests` |

- Names MUST use product language consistently. Prefer specific nouns over vague names such as
  `Manager`, `Helper`, or `Service`.
- Boolean names SHOULD read as a state or question: `IsActive`, `HasExpired`, `CanInstall`.
- Event handlers SHOULD use `On<Event>`.
- Declare explicit accessibility for types and members.
- Order members as constants and static fields, instance fields, constructors, public properties
  and events, public methods, internal or protected methods, private methods, then nested types.
- Mark fields `readonly` when they are assigned only during construction.
- New classes SHOULD be `sealed` unless inheritance is part of their design. Static classes are
  reserved for stateless operations.

## Language and API design

- Nullability is part of the contract. Use `?` only when absence is a real state, and avoid the
  null-forgiving operator. A new `!` requires an explanation the compiler cannot express.
- Use `var` when the type is clear from the right-hand side; use an explicit type when it improves
  understanding.
- Prefer pattern matching, switch expressions, collection expressions, and target-typed `new`
  when they make the code clearer.
- Use `nameof` instead of repeating a symbol name in a string.
- Use `is null` and `is not null` for null checks.
- Specify `StringComparison` for non-display comparisons. Use invariant culture for persisted or
  protocol values and the user's culture for display.
- Use monotonic elapsed time for durations. Use wall-clock time only for labels, persistence,
  local-day boundaries, and recovery deadlines. Inject or supply time to code that tests depend on.
- Task-returning methods MUST end in `Async`. Pass a `CancellationToken` through operations that
  can take time, perform network or file I/O, or be canceled by the UI.
- Do not block on tasks with `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()`.
- `async void` is allowed only for framework event handlers. Delegate substantive work to a
  `Task`-returning method and prevent exceptions from escaping the handler.
- Catch the narrowest exception that can be handled. Never swallow an exception silently, display
  a raw exception message to a child, or rethrow with `throw ex;`.
- Comments and XML documentation explain purpose, contracts, edge cases, or a non-obvious reason.
  They SHOULD NOT restate the code. A `TODO` MUST link to an issue.

## TimeBeacon product rules

- Code and copy MUST inform without shame. Do not introduce scores, grades, guilt, streak pressure,
  red/green judgment, or comparisons with other children.
- Do not add telemetry, website or application tracking, keystroke logging, screenshots, hidden
  monitoring, or remote reporting without an explicit product decision and corresponding privacy
  specification.
- Secrets, credentials, private keys, signing material, and access tokens MUST NOT be committed.
  Gitleaks scans complete Git history in CI; a detected real secret MUST be revoked or rotated even
  if a later commit removes it.
- Update checks are the only currently approved network behavior. They MUST remain user-controlled,
  GitHub-release-only, free of TimeBeacon user data, and subordinate to active timer flows.
- Persistence changes MUST preserve readable user data, use the established safe-write approach,
  and include deterministic migration or recovery tests.
- Treat lock, sleep, sign-out, shutdown, idle crossing, midnight, clock changes, crashes, and
  display changes as expected states.

## WPF and XAML

- Keep view layout and Windows-specific interaction in `TimeWidget.App`; keep testable state
  transitions in `TimeWidget.Core`.
- Use two-space indentation for XAML and keep attributes consistently wrapped. When an element
  has several attributes, place one attribute per line.
- Use resources for colors and reusable styles. Do not encode meaning by color alone.
- Interactive controls MUST have useful accessible names, logical focus and tab order, and usable
  keyboard behavior.
- Preserve support for Windows High Contrast, reduced motion, screen readers, and at least 200%
  text scaling. Ordinary text SHOULD meet WCAG 2.2 AA contrast.
- Do not add flashing, pulsing, alarm loops, surprise sounds, continuous animation, focus theft for
  brief reminders, or a keyboard trap.
- Reuse the shared one-second UI tick. Do not add busy waits or unnecessary high-frequency polling.
- Subscribe and unsubscribe symmetrically from Windows and .NET events. Dispose native handles and
  cancellation resources deterministically.

## Tests

- Tests are part of the change, not follow-up work. Every bug fix MUST include a regression test
  that fails without the fix when the behavior can be tested deterministically.
- Use MSTest attributes: `[TestClass]`, `[TestMethod]`, and `[DataRow]` for meaningful input tables.
- Name tests `Method_State_Expected`, for example `Advance_WhenDurationElapses_ExpiresExactlyOnce`.
- Use Arrange, Act, Assert structure. Comments are optional when the phases are already obvious.
- Assert observable behavior with the most specific assertion available. Do not test private
  implementation details merely to increase coverage.
- Tests MUST be deterministic: inject time and external state; do not sleep or depend on network,
  local clock timing, test order, or mutable shared state.
- Cover boundaries and failures, especially idle thresholds, local midnight and clock changes,
  crash recovery, migrations, pruning, duplicate prevention, and session-ending behavior.
- Windows-only visual, power, battery, session, startup, installer, and accessibility behavior MUST
  be validated on Windows or by the Windows GitHub Actions workflow.

## Required checks

Do not open a pull request unless all applicable tests pass. Run the narrowest useful tests while
working, then finish with:

```text
dotnet build src/TimeWidget.App/TimeWidget.App.csproj --configuration Release
dotnet test tests/TimeWidget.Core.Tests/TimeWidget.Core.Tests.csproj --configuration Release
dotnet format TimeWidget.slnx --no-restore --verify-no-changes
```

If a check cannot run on the current machine, do not mark it as passing. Explain the limitation in
the pull request and obtain passing Windows build/test and Gitleaks CI runs before merge.

Notable behavior, fixes, security work, privacy changes, accessibility changes, packaging changes,
and contributor-workflow changes MUST update `CHANGELOG.md`. Behavioral acceptance criteria belong
in `doc/spec/`; uncommitted ideas belong in `doc/plans/future/`.
