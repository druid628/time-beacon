# TimeBeacon — Product and Technical Specification

**Status:** Draft for implementation  
**Version:** 0.3  
**Last updated:** December 12, 2026  
**Target platform:** Windows 10 and Windows 11, x64 and Arm64 where practical

## 1. Purpose

Build a small, calm Windows desktop widget that helps a child understand how long they have actively used the computer and see useful battery information. The widget is an awareness aid, not a surveillance or enforcement tool.

The application must be visible on the desktop without covering ordinary application windows. A global keyboard shortcut temporarily brings it in front of the active window for up to five seconds. Pressing Escape dismisses it sooner. The child can also start a countdown timer; when it expires, a persistent **Time is up** notice remains above ordinary windows until the current Windows session is locked, suspended, signed out, or shut down.

## 2. Product principles

- **Inform, do not shame.** Use neutral labels and colors. Do not display judgmental warnings, scores, streaks, or comparisons.
- **Glanceable.** The four primary values must be understandable within a few seconds.
- **Predictable.** Explain exactly what counts as active time.
- **Private by design.** Do not record applications, websites, keystrokes, window titles, screenshots, or content.
- **Quiet and efficient.** No continuous animation, network traffic, or high-frequency polling.
- **Child-visible.** The child should know the widget is present and what it measures.

## 3. Definitions

### 3.1 Active screen time

Time during which all of the following are true:

1. Windows is signed in and unlocked.
2. The computer is awake.
3. The user has provided keyboard, mouse, touch, pen, or equivalent input within the configured idle threshold.

The default idle threshold is **5 minutes**. Time after the threshold is not counted. When activity resumes, a new active session begins.

“Online” in the interface means **active screen time**, not merely having an internet connection. The UI should use **Screen time today** rather than **Online today** to prevent misunderstanding.

### 3.2 Current session

A continuous period of active screen time. A session starts when the application observes activity after launch, sign-in, unlock, wake, or an idle period. A session ends when Windows locks, sleeps, signs out, shuts down, or the idle threshold is reached.

The displayed session time excludes the idle threshold itself. For example, after five minutes without input, the session display stops at the last observed active interval rather than adding five idle minutes.

### 3.3 Screen time today

The sum of completed and current active sessions for the local calendar day. It resets at local midnight. The application must handle daylight-saving time changes and manual clock changes without producing negative time or counting the same interval twice.

### 3.4 Last unplugged

The most recent observed transition from external power to battery power, recorded as:

- local date and time;
- battery percentage at or immediately after the transition; and
- the underlying UTC timestamp for reliable persistence.

The value persists across restarts. If no unplug event has ever been observed, display **Not recorded yet**.

### 3.5 Countdown timer

A child-started, single countdown for a duration of 1–180 minutes. The countdown uses monotonic elapsed time while Windows remains awake so wall-clock changes cannot add or remove time.

Only one countdown may be active. Starting a replacement timer requires confirmation. Locking Windows, closing the lid when that causes sleep, suspending, signing out, or shutting down ends the current screen-time session and cancels the countdown or expired alert. On the next unlock, wake, or sign-in, no timer alert is shown unless a new timer is started.

If the application crashes and restarts while Windows remains unlocked and awake, it should recover the countdown using a persisted UTC deadline. Recovery must never extend an expired timer. A deliberate session-ending event takes precedence over recovery.

## 4. User experience

### 4.1 Default desktop state

The widget is a borderless, compact window that:

- is visible when the desktop is visible;
- remains behind normal application windows;
- is not always-on-top in its default state;
- does not appear in Alt+Tab;
- does not create a normal taskbar button;
- can be moved while an explicit **Move widget** mode is enabled;
- remembers its location per display configuration;
- remains within a visible screen work area after monitor or resolution changes; and
- supports 100%–200% Windows display scaling.

The implementation must prefer supported window behavior. It must not depend on undocumented parenting to the Windows `WorkerW`/`Progman` desktop windows for the first release. If Windows “Show desktop” behavior cannot be made consistent with supported APIs, that limitation must be documented rather than hidden behind fragile shell integration.

### 4.2 Temporary foreground state

Default shortcut: **Ctrl+Alt+T**.

When the shortcut is pressed:

1. Bring the widget in front of ordinary windows without permanently changing its default desktop behavior.
2. Do not steal keyboard focus from the active application unless required to detect Escape reliably.
3. Start a five-second dismissal timer.
4. If the shortcut is pressed again, restart the timer.
5. If Escape is pressed while the temporary foreground state is active, dismiss immediately.
6. On timeout or Escape, restore the widget to its desktop-level state and return focus to the previously active window if focus was taken.

Escape must only be consumed while the temporary foreground state is active. The application must never interfere with Escape in other applications at other times.

The shortcut must be configurable because another application may already own it. Registration failure must show a clear settings message and offer another combination.

### 4.3 Countdown timer interaction

The widget includes a clearly labeled **Set timer** control. Activating it opens a compact timer panel with:

- quick choices for **5**, **10**, **15**, **20**, and **30 minutes**;
- a **Custom** duration from 1–180 minutes;
- a single, clear **Start timer** action; and
- **Cancel** without changing an existing timer.

While a timer is active, the widget shows the remaining time prominently, rounded up to the next whole second, and offers **Cancel timer** and **Change timer**. Both actions require confirmation to prevent an accidental click. The timer continues through ordinary idle periods because it represents elapsed real time, not active screen time.

When the countdown reaches zero:

1. Show a calm, centered, always-on-top notice reading **Time is up**.
2. Include the supporting text **Lock the computer or close the lid when you’re finished.** Do not use scolding language, flashing color, or an alarm loop.
3. Do not provide a close, snooze, dismiss, Escape, or timeout action.
4. Keep the notice above ordinary windows, including when focus changes.
5. Do not block Windows security controls, Ctrl+Alt+Delete, the taskbar, assistive technology, or operating-system lock/sleep commands.
6. Remove the notice only after an observed session-ending event: lock, suspend/sleep, sign-out, or shutdown.

Closing the lid only counts when Windows reports suspend/sleep or lock; some laptops are configured to do nothing when the lid closes. The interface must say **Lock the computer or close the lid** rather than promise that every lid closure ends the alert.

The application can prevent dismissal through its normal UI, but version 1 does not attempt to resist Task Manager termination, process killing, or uninstalling. Exclusive full-screen applications may prevent a desktop window from appearing above them; this limitation must be tested and documented.

### 4.4 Information hierarchy

Display these values in this order:

1. **Screen time today** — `2h 14m`
2. **This session** — `38m`
3. **Battery** — `67% · On battery` or `92% · Charging`
4. **Last unplugged** — `3:42 PM at 81%`
5. **Timer** — `Set timer` or `9:42 remaining`

When the last unplug event occurred on another day, include a short date. When no battery is present, display **Battery not available** and hide or replace unplug details appropriately.

### 4.5 Visual and accessibility requirements

- Use plain language, large numerals, and a restrained visual hierarchy.
- Default body text must be at least 14 effective pixels; primary values at least 24 effective pixels.
- Meet WCAG 2.2 AA contrast: 4.5:1 for normal text and 3:1 for large text and meaningful UI graphics.
- Never use color as the only indication of charging, low battery, or elapsed time.
- Respect Windows text scaling, high-contrast themes, reduced-motion preferences, and light/dark app mode where feasible.
- Do not animate the clock or battery values. A subtle, optional entrance/fade for temporary foreground display may last no more than 150 ms and must be disabled under reduced motion.
- Expose readable automation names and values to Windows accessibility tools.
- The widget must remain usable by keyboard, including settings and move mode.
- The timer editor must have logical focus order, readable field labels, and no keyboard trap.
- The expired alert must be announced once as an assertive accessibility notification, then remain readable without repeating continuously.

## 5. Functional requirements

### FR-1: Active-time accounting

- Sample last-input state no more frequently than once per second while the user is active.
- Use monotonic elapsed time for duration calculations; do not derive durations by repeatedly subtracting wall-clock timestamps.
- Subscribe to session lock/unlock and power suspend/resume events where supported.
- Flush accumulated time on lock, suspend, sign-out/application exit, day rollover, and at a low-frequency safety interval.
- After an abnormal termination, lose no more than one minute of accumulated time.
- Count only the current Windows user's activity.

### FR-2: Daily rollover

- Close the prior day's active interval at local midnight.
- Begin the new day's total at zero without requiring an application restart.
- Preserve enough local data to recover correctly if the app was not running at midnight.

### FR-3: Battery state

- Display current percentage, AC/battery state, and charging state when reported by Windows.
- Detect AC-to-battery transitions using Windows power notifications, with low-frequency status sampling as a recovery mechanism.
- Persist the last unplug event promptly and atomically.
- Handle devices without a battery and temporarily unavailable/unknown battery readings.
- Do not infer an unplug event when Windows reports an unknown power state.

### FR-4: Startup and single instance

- Offer **Start when I sign in** in Settings, disabled by default until the user enables it.
- Implement sign-in startup per user without administrator rights. The installed executable path must be quoted correctly and updated after an upgrade.
- Run as a single instance per Windows user.
- A second launch should briefly reveal the existing widget, then exit without starting duplicate timers or event subscriptions.
- Single-instance coordination must not prevent another Windows user from running their own independent instance.
- Normal operation must not require administrator rights or a Windows service.

### FR-5: Settings

Provide a small settings window accessible from a notification-area icon or widget context menu. Include:

- start at sign-in;
- idle threshold (1–30 minutes, default 5);
- global shortcut;
- widget position reset;
- light, dark, or follow-system theme;
- optional 12/24-hour time format; and
- a simple 31-day history list;
- concise **What is counted?** and **Privacy** explanations.

Settings that change time semantics apply prospectively and must not rewrite historical totals.

### FR-6: Local history

- Retain daily totals for 31 days to support recovery and future display improvements.
- Show a plain newest-first list containing date and total active screen time; a chart and parent dashboard are not required.
- Complete the preceding day's record at local midnight and prune records older than the most recent 31 local dates.
- If the application was not running at midnight, archive the saved prior-day total on next launch before starting the new day.
- Provide **Delete local history** with confirmation. Preserve appearance settings but reset totals and the last-unplug record.

### FR-7: Countdown timer and expired alert

The time-awareness reflection and transition-task extension is specified in
[`time-awareness-transition-assistance.md`](time-awareness-transition-assistance.md).

- Permit exactly one active timer with a duration from 1–180 minutes.
- Calculate active countdown duration using the monotonic clock while the machine is awake.
- Show remaining time to the nearest second without using a CPU-intensive update loop.
- Persist the timer's start time, duration, UTC recovery deadline, and current Windows-session identity promptly after start or change.
- Recover an active or expired timer after an application crash only when the same Windows session is still active.
- Continue the countdown during user idle time.
- Cancel the timer and clear any expired alert on lock, suspend/sleep, sign-out, or shutdown.
- Display the expired alert above ordinary windows until a session-ending event is observed.
- Do not allow Escape, the temporary-widget shortcut, focus loss, clicking outside, or elapsed time to dismiss the expired alert.
- Do not play repeating sound by default. A future optional one-time sound may be added only with a visible setting and accessible alternative.
- While the expired alert is active, a normal application-exit command should explain that locking or sleeping ends the session instead of silently closing the alert. This does not include forced process termination.

### FR-8: Position persistence

- Save the widget's device-independent left/top coordinates after a completed move, not continuously for every drag pixel.
- Restore the saved position at startup when it intersects a current monitor work area.
- If the monitor was removed, resolution changed, scaling changed, or the coordinates are invalid, move the widget fully inside the nearest/primary work area.
- **Reset widget position** in Settings places the widget in the lower-right area of the primary work area with a comfortable margin.
- Position storage is per Windows user. Version 1 may store one preferred position rather than a distinct position for every monitor topology.

### FR-9: Installer and upgrades

- Produce a signed-ready, per-user Windows installer for x64; add Arm64 once validated on Arm64 hardware.
- Install under the user's local application directory without an elevation prompt.
- Include the .NET Desktop Runtime by publishing self-contained, unless measured package size leads to a documented framework-dependent decision.
- Create Start menu and uninstall entries; a desktop shortcut is optional and disabled by default.
- Upgrades must preserve `%LOCALAPPDATA%\TimeBeacon` settings/history and replace application files safely. The first TimeBeacon launch migrates the legacy `%LOCALAPPDATA%\TimeWidget` directory when present.
- Uninstall must remove application files and startup registration. It should preserve local history by default and offer an explicit option to remove user data where supported by the installer technology.
- Installer builds must be reproducible from a checked-in PowerShell script and installer definition. Code signing credentials are supplied only by the release environment and are never stored in the repository.

## 6. Privacy and security

The application must:

- operate entirely on the local computer;
- make no network requests during normal operation;
- collect no browsing history, URLs, window titles, application names, typed content, or screenshots;
- store data only in the current user's local application-data directory;
- avoid administrative privileges, kernel drivers, services, and invasive hooks;
- avoid logging raw input events; and
- document all stored fields in the Privacy view.

The global hotkey should use Windows hotkey registration, not a persistent low-level keyboard logger. If an Escape listener is needed during the five-second foreground state, it must exist only for that state and must not record keys. The timer alert must not simulate a Windows security screen or prevent access to genuine system controls.

## 7. Recommended technical design

### 7.1 Framework

Use **C# with WPF on .NET 10 LTS** (`net10.0-windows`). “.NET Core” is the former product name; current releases are simply called .NET.

WPF is recommended because this application is Windows-only, small, XAML-based, and requires precise control over native window styles, z-order, accessibility, and global shortcuts. It avoids the cross-platform and packaging overhead of .NET MAUI, and it is a more mature fit for this desktop utility than introducing the Windows App SDK solely for a single compact window.

Use a framework-dependent build initially. Provide an optional self-contained installer if deploying the .NET Desktop Runtime separately is undesirable; compare installed size and startup/memory measurements before choosing the final package mode.

### 7.2 Solution shape

Keep the architecture small:

```text
src/
  TimeWidget.App/            WPF shell, views, startup, native integration
  TimeWidget.Core/           time accounting and domain models, no WPF dependency
tests/
  TimeWidget.Core.Tests/     deterministic unit tests
  TimeWidget.App.Tests/      focused integration tests where practical
```

Do not add a database, web server, background service, generic repository, mediator, or dependency-injection framework unless implementation evidence demonstrates a need. WPF's application composition root can construct the small service graph explicitly.

### 7.3 Native Windows integration

Use narrowly wrapped P/Invoke or supported .NET APIs for:

- `GetLastInputInfo` for system idle duration;
- `GetSystemPowerStatus` and/or registered power notifications for power state;
- `RegisterHotKey`/`UnregisterHotKey` for the global shortcut;
- `SetWindowPos` and extended window styles for temporary z-order behavior;
- Windows session lock/unlock notifications; and
- power suspend/resume notifications.

Native wrappers must be isolated behind small interfaces so core timing logic can be tested without Windows or real time.

### 7.4 Time model

Inject separate abstractions for:

- wall-clock UTC/local time, used for labels and day boundaries; and
- monotonic elapsed time, used for durations.

The accounting engine should receive state transitions such as `ActivityObserved`, `IdleThresholdReached`, `Locked`, `Unlocked`, `Suspending`, `Resumed`, and `MidnightReached`. A separate countdown state machine should receive `Started`, `Changed`, `Cancelled`, `Expired`, and session-ending events. Both should return updated immutable snapshots for display and persistence.

### 7.5 Persistence

Store versioned JSON under `%LOCALAPPDATA%\TimeBeacon\`:

```text
settings.json
state.json
```

Write to a temporary file in the same directory, flush, then atomically replace the prior file. Keep one recoverable backup. Persist UTC timestamps in ISO 8601 round-trip format and durations as integer seconds. Reject or safely migrate unknown schema versions; never silently discard readable user history.

`settings.json` contains preferences and the widget position. `state.json` contains today's total, up to 31 completed daily totals, last-unplug data, and recoverable timer state. Startup registration is stored in the current user's Windows startup configuration and must be reconciled with the displayed setting.

### 7.6 UI update cadence

- Update displayed active times once per second while the widget is visible.
- Reduce to once per minute when fully obscured or when the session is idle, if visibility detection is reliable.
- Refresh battery data on power notifications and no more frequently than once per minute as a fallback.
- Use one shared dispatcher timer rather than separate timers for every value.
- Perform no work while the machine is suspended.
- Reuse the shared one-second UI tick for an active countdown; do not create a busy-wait or sub-second polling loop.

## 8. Performance and battery targets

Measure on a representative Windows laptop in Release mode after a five-minute warm-up.

- Idle CPU while the user is active: **under 0.2% average** over 10 minutes.
- CPU while locked or idle: **effectively 0%, under 0.05% average** where measurement permits.
- Private working set after warm-up: **under 80 MB**, with a stretch target below 60 MB.
- No sustained disk writes more often than once per minute.
- No network activity in normal operation.
- No polling loop faster than once per second.
- Cold start to visible widget: **under 1 second** on a typical supported laptop.
- No measurable prevention of Windows sleep or display timeout.

Use EventPipe/`dotnet-counters`, Windows Task Manager or Performance Recorder, and real power/battery observation before claiming these targets are met. Native AOT is not a first-release requirement; assess it only if measured startup or memory use justifies the added WPF deployment complexity.

## 9. Reliability and edge cases

The application must behave safely when:

- the device has no battery or reports an unknown percentage;
- the charger changes state while the app is not running;
- Windows resumes after crossing midnight;
- the clock or time zone changes;
- daylight-saving time starts or ends;
- the application crashes during a write;
- the selected hotkey is unavailable;
- a second process starts while the first is initializing;
- startup registration points to an older installation path;
- a monitor is removed or display scaling changes;
- Explorer restarts;
- multiple user sessions exist;
- Fast User Switching occurs; or
- a timer expires while another application has focus;
- an exclusive full-screen application is active;
- the lid-close action is configured to do nothing;
- the app restarts during an active or expired timer;
- the app is upgraded with older persisted data.

If the charger was unplugged while the application was not running, the application must not invent a timestamp or percentage. Continue showing the last observed event, clearly labeled, until a new transition is observed.

## 10. Out of scope for version 1

- Blocking applications, automatically locking the computer, or enforcing operating-system time limits beyond the persistent timer notice.
- Parent accounts, remote dashboards, cloud synchronization, or telemetry.
- Website/application tracking or categorization.
- Internet-connectivity duration.
- Repeating audio alarms, rewards, streaks, or behavioral scoring.
- Mobile or non-Windows versions.
- Tamper prevention or attempts to hide the application from the child.

## 11. Acceptance criteria

1. With the desktop visible, the widget is visible; opening or focusing a normal application covers the overlapping portion of the widget.
2. Pressing the configured shortcut displays the widget above the active application within 250 ms.
3. The temporary display returns to desktop level after five seconds, within a 250 ms tolerance.
4. Pressing Escape during temporary display dismisses it immediately and Escape behaves normally at all other times.
5. Repeating the shortcut during temporary display restarts the five-second timer.
6. Lock, sleep, sign-out, and idle time beyond the configured threshold do not increase screen-time totals.
7. Activity after idle, unlock, or resume starts a new session.
8. Screen time today equals the sum of today's active intervals within a two-second tolerance.
9. The daily total resets at local midnight without losing the preceding day's saved total.
10. Unplugging external power updates the displayed timestamp and battery percentage within two seconds on supported hardware.
11. Restarting the app preserves today's total, settings, widget position, and last observed unplug event.
12. A crash or forced termination loses no more than one minute of already observed active time.
13. No history of applications, websites, window titles, or input content is created.
14. The app passes keyboard-only use, high-contrast inspection, 200% text scaling, and screen-reader label checks for its displayed values and settings.
15. Release measurements meet the performance targets in Section 8 or the release notes document and justify any variance.
16. The child can start a timer using a quick preset or custom duration from 1–180 minutes.
17. An active timer remains accurate within one second during ordinary use and continues through user idle periods.
18. At zero, a **Time is up** notice appears above ordinary windows within one second and is announced once by supported assistive technology.
19. Escape, clicking outside, changing focus, the widget hotkey, and waiting do not dismiss the expired alert.
20. Locking or suspending Windows removes the alert and clears the timer; it does not reappear after unlock or resume.
21. Closing the lid clears the alert only when Windows reports lock or suspend according to the laptop's configured lid action.
22. Ctrl+Alt+Delete, Windows lock/sleep commands, the taskbar, and assistive technology remain usable while the expired alert is present.
23. Cancelling or replacing an active timer requires confirmation.
24. Restarting the app after an unexpected crash in the same active Windows session does not extend or silently discard an active/expired timer.
25. Enabling **Start when I sign in** creates per-user startup registration for the current executable; disabling it removes that registration.
26. Launching the executable twice results in one running instance, and the second launch reveals the existing widget.
27. Moving the widget, restarting, and reopening restores it to the saved visible position within display-scaling tolerance.
28. A saved position from a disconnected monitor is corrected into the primary work area on the next launch.
29. Settings changes persist across restart; changing the idle threshold applies prospectively without rewriting recorded totals.
30. The history view shows at most 31 newest-first daily totals, correctly archives midnight/launch rollovers, and deletes history only after confirmation.
31. The x64 installer installs and uninstalls without administrator rights, supports an in-place upgrade, preserves user data during upgrade, and removes startup registration during uninstall.

## 12. Testing strategy

### Unit tests

Use a fake wall clock and fake monotonic clock to test:

- active/idle transitions and threshold boundaries;
- lock/unlock and suspend/resume;
- midnight, DST, time-zone, and manual-clock changes;
- session reset semantics;
- state serialization, migration, backup, and corruption recovery; and
- charger transition rules, including unknown states;
- countdown start, replacement, cancellation, expiry, crash recovery, and session-ending transitions; and
- wall-clock changes that occur during a monotonic countdown.
- 31-day history rollover, ordering, pruning, and deletion; and
- settings schema defaults and migration.

### Integration and manual tests

- Test global hotkey registration, collision handling, repeat presses, Escape, and focus restoration.
- Test timer entry, quick presets, confirmation flows, expiry, persistent z-order, and screen-reader announcement.
- Verify that lock, suspend, lid-close policies, sign-out, and forced app restart produce the specified timer state.
- Verify desktop/foreground z-order across Windows 10 and 11, Explorer restart, Show Desktop, virtual desktops, and multiple monitors.
- Test AC/battery transitions on at least two laptop models if available.
- Exercise sleep, hibernate, lock, Fast User Switching, and app termination.
- Run accessibility checks with Windows High Contrast, 200% text scale, keyboard navigation, and Narrator or NVDA.
- Record CPU, memory, disk, startup, and battery-impact measurements from a Release build.
- Test concurrent launches, startup enable/disable, position recovery after monitor removal, installer upgrade, and uninstall.

## 13. Delivery milestones

1. **Core timing prototype:** deterministic accounting engine and tests.
2. **Desktop widget:** WPF UI, desktop-level behavior, positioning, and accessibility labels.
3. **Windows integration:** global shortcut, temporary foreground state, session events, and power state.
4. **Countdown timer:** timer entry, active countdown, persistent expiry alert, recovery, and session-ending behavior.
5. **Persistence and settings:** versioned local state, 31-day history, position persistence, startup option, and privacy explanation.
6. **Packaging:** repeatable self-contained publish and per-user installer with upgrade/uninstall behavior.
7. **Hardening:** edge-case testing, performance measurements, accessibility verification, and signing-ready release output.

## 14. Open product decisions

These choices do not block a first prototype but should be confirmed before final UI work:

- Final application name.
- Whether the default idle threshold should remain five minutes.
- Whether the default shortcut should remain Ctrl+Alt+T.
- Whether the timer should offer an optional one-time sound (default remains silent).
- Whether settings should be freely accessible or protected by a parent-controlled Windows account boundary. Version 1 should not add a PIN without a clear need.

## 15. Technology references

- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)
- [WPF documentation](https://learn.microsoft.com/dotnet/desktop/wpf/)
- [WPF overview](https://learn.microsoft.com/dotnet/desktop/wpf/overview)

