# Future Plan: 10- and 5-Minute Countdown Warnings

**Status:** Future consideration  
**Created:** December 12, 2026  
**Depends on:** Stable countdown timer and temporary foreground-window behavior

## Purpose

Give the child two predictable transition reminders before a countdown reaches zero:

- **10 minutes remaining**
- **5 minutes remaining**

The reminders should make the approaching transition easier to anticipate without stopping work, stealing focus, or feeling punitive. The existing persistent **Time is up** behavior remains unchanged.

## Proposed behavior

### Warning thresholds

- Show the 10-minute warning once when a running timer crosses from more than 10 minutes to 10 minutes or less.
- Show the 5-minute warning once when it crosses from more than 5 minutes to 5 minutes or less.
- A timer started at exactly 10 minutes does not immediately show a 10-minute warning; the selected duration is already visible during setup.
- A timer started between 5 and 10 minutes receives only the 5-minute warning.
- A timer started at exactly 5 minutes or less receives no advance warning; the selected duration is already visible during setup.
- Replacing a timer starts a new warning lifecycle based on the replacement duration.
- Canceling or ending the timer clears its warning state.

Threshold detection must use the prior and current remaining durations rather than testing for an exact second. This prevents a busy UI thread or delayed tick from skipping a reminder.

### On-screen reminder

At each threshold, display a compact, calm reminder above ordinary windows:

```text
10 minutes remaining
Your timer is still running.
```

and:

```text
5 minutes remaining
Your timer is still running.
```

The reminder:

- appears without taking keyboard focus from the current application;
- remains visible for five seconds;
- can be dismissed early with Escape only while it is visible and focused through the widget shortcut behavior;
- does not pause or modify the countdown;
- contains no snooze, add-time, or cancel-timer action;
- does not flash, pulse, or cover the whole screen; and
- uses text and an optional clock icon, not color alone.

If the main widget is already temporarily visible in the foreground, update and emphasize its timer area for five seconds instead of opening a second overlapping reminder.

### Sound

Warnings are silent by default. A future setting may allow one short system notification sound per warning. It must never repeat, grow louder, or bypass Windows volume and accessibility controls.

### Accessibility

- Announce the reminder once as a polite accessibility notification.
- Do not repeatedly announce the changing countdown.
- Use at least 18 effective pixels for the remaining-time message.
- Maintain WCAG 2.2 AA contrast and Windows High Contrast compatibility.
- Do not steal focus or interrupt typing, games, assistive technology, or Windows security controls.
- Respect reduced-motion settings; no entrance animation is required.

## Settings

Add a **Countdown reminders** group under Settings:

- **Show 10-minute reminder** — on by default
- **Show 5-minute reminder** — on by default
- **Play one reminder sound** — off by default, only if sound is implemented

The two visual reminders may be enabled independently. Changing a reminder setting while a timer is running applies prospectively:

- Enabling a warning after its threshold has already passed does not show a late warning.
- Disabling a warning before its threshold prevents it from appearing.

The settings explanation should say: **These reminders appear briefly. “Time is up” stays visible until the computer is locked or goes to sleep.**

## Recovery and session behavior

- Persist whether each warning has already been shown with recoverable timer state.
- Do not repeat a warning after an application crash or restart.
- If recovery discovers that one or both thresholds were crossed while the application was not running, do not show stale warnings immediately at startup.
- Lock, suspend, sign-out, shutdown, timer cancellation, and timer replacement clear the associated warning lifecycle.
- Ordinary user idle time does not stop the countdown or suppress a threshold crossing.
- If the computer is asleep when a threshold passes, the timer is canceled under the current session-ending rules, so no reminder appears after resume.

## Data model

Extend recoverable timer state with explicit warning flags and the settings schema with reminder preferences:

```json
{
  "timer": {
    "originalSeconds": 1200,
    "deadlineUtc": "2026-12-12T22:30:00.0000000+00:00",
    "tenMinuteWarningShown": true,
    "fiveMinuteWarningShown": false
  },
  "settings": {
    "showTenMinuteWarning": true,
    "showFiveMinuteWarning": true,
    "playReminderSound": false
  }
}
```

Migration from earlier settings defaults both visual warnings to enabled and sound to disabled. An active timer recovered from the older schema must infer passed thresholds from its remaining duration and mark them as already handled rather than showing them late.

## Technical approach

The platform-neutral countdown state machine should produce one-time domain events:

```text
TenMinutesRemaining
FiveMinutesRemaining
Expired
```

On each monotonic advance:

1. Capture the prior remaining duration.
2. Subtract elapsed monotonic time.
3. Detect each threshold crossed between the prior and new duration.
4. Emit enabled, not-previously-shown warnings in chronological order.
5. Emit `Expired` last if a delayed tick crosses warnings and zero together.

If one delayed advance crosses both warning thresholds and expiry, suppress the stale warnings and show only **Time is up**. If it crosses both warning thresholds but remains above zero, show only the most urgent newly crossed warning—normally **5 minutes remaining**—to avoid stacking notices.

The WPF layer owns presentation and accessibility announcements. The core countdown state machine must not reference WPF, sounds, windows, or dispatcher timers.

## Performance requirements

- Reuse the existing one-second countdown update; add no polling loop or additional periodic timer.
- Threshold checks must be constant-time and allocation-free during ordinary ticks.
- Persist changed warning flags with the existing timer-state write, not a new high-frequency write schedule.
- No network activity.

## Acceptance criteria

1. A timer longer than 10 minutes shows one 10-minute and one 5-minute reminder at the correct crossings.
2. A timer between 5 and 10 minutes shows only one 5-minute reminder.
3. Timers started at exactly 10 minutes, exactly 5 minutes, or below 5 minutes do not show an immediate reminder.
4. Each reminder remains for five seconds, does not take keyboard focus, and does not pause the timer.
5. A delayed UI tick cannot skip an eligible threshold.
6. A delayed tick crossing both thresholds shows only the most urgent applicable reminder.
7. A delayed tick reaching zero shows only the persistent **Time is up** alert.
8. Changing or canceling a timer resets or clears warning state correctly.
9. A crash/restart does not repeat already-shown warnings or display stale missed warnings.
10. Settings can independently disable either warning and apply prospectively to a running timer.
11. Visual warnings work without sound, color perception, mouse input, or animation.
12. Screen readers announce each visible warning once without moving focus.
13. Windows High Contrast and 200% text scaling preserve readable, unclipped reminder content.
14. Steady-state CPU, disk, and network behavior remain within the base widget's targets.

## Testing strategy

### Unit tests

- Exact, just-above, and just-below threshold transitions.
- Timers originally set to 10, 5, and fewer than 5 minutes.
- One advance crossing one threshold, both thresholds, or thresholds plus expiry.
- Warning-disabled combinations.
- Replacement, cancellation, lock, suspend, and recovery state.
- Migration from timer state without warning flags.
- No duplicate events across repeated updates or restart.

### Windows and accessibility tests

- Reminder z-order over normal, maximized, borderless, and full-screen applications.
- No focus loss while typing when a warning appears.
- Escape interaction and five-second automatic dismissal.
- Behavior when the main widget is already temporarily foregrounded.
- Narrator/NVDA announcement exactly once.
- High Contrast, reduced motion, 100%–200% scaling, multiple monitors, and virtual desktops.
- Optional sound follows Windows volume, mute, and output-device settings.

## Delivery phases

1. **Core events:** threshold-crossing state, recovery flags, migration, and unit tests.
2. **Reminder window:** non-activating five-second visual presentation and widget reuse behavior.
3. **Settings:** independent reminder controls and optional one-shot sound preference.
4. **Validation:** focus testing, accessibility review, performance verification, and Windows hardware testing.

## Open decisions

- Whether the reminder duration should remain fixed at five seconds or be adjustable later.
- Whether the optional sound is helpful or unnecessarily disruptive for the child.
- Whether reminder wording should use **remaining**, **left**, or a child-chosen phrase.
- Whether future versions should support additional parent-defined thresholds; version 1 of this feature should remain fixed at 10 and 5 minutes.

## Explicitly out of scope

- Automatically adding time from the reminder.
- Repeating, escalating, or increasingly loud warnings.
- Warning notifications unrelated to a child-started countdown.
- Parent-defined arbitrary thresholds in the first release.
- Replacing the persistent **Time is up** behavior.

