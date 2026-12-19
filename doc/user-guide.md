# TimeBeacon user guide

TimeBeacon is a calm Windows desktop widget that helps you see active screen time, understand
how much battery remains, and prepare for a transition when a timer ends. It is an awareness aid,
not a monitoring or punishment tool.

## What TimeBeacon measures

**Screen time today** is the time that Windows has been awake, unlocked, and recently used today.
TimeBeacon stops counting after the configured idle threshold, which is five minutes by default.
It also stops counting while Windows is locked, asleep, signed out, or shut down.

**This session** is the current continuous period of active screen time. A new session begins when
you return after being idle or after Windows becomes active again.

TimeBeacon does not record the websites or applications you use. It does not record window titles,
keystrokes, screenshots, messages, or document contents.

## Use the widget

The widget shows:

- screen time for the current day;
- active time in the current session;
- battery percentage and charging state;
- the most recently observed charger-unplug time; and
- a countdown timer, when one is running.

The widget normally stays at desktop level so it does not cover other applications. Press
**Ctrl+Alt+T** to bring it to the front for five seconds. Press **Escape** to dismiss it sooner.
You can change this shortcut in Settings.

Select **Move** and drag the widget to place it somewhere comfortable. TimeBeacon remembers the
position and moves itself back onto the primary work area if a display change leaves it off-screen.

## Start a timer and prepare for what comes next

1. Optionally answer **What do you need to do when time is up?** The answer can be up to 100
   characters and is stored only on this computer.
2. Select a 5, 10, 15, 20, or 30 minute preset, or enter a custom duration from 1 to 180 minutes.
3. Select **Start custom** when using a custom duration.

Starting another timer replaces the current one after confirmation. Select **Cancel timer** to
stop a timer and clear its next-task text.

When the timer expires, TimeBeacon shows a persistent **Time is up** screen above ordinary
applications. If you supplied a next task, the screen reminds you of it. The screen remains until
Windows locks, sleeps, signs out, or shuts down; it does not block Windows security controls.

## Reflect on the length of a session

After a timer expires, TimeBeacon asks how long you think the active-screen session lasted. Choose
an estimate from 5 minutes to 5 hours in five-minute steps and submit it. TimeBeacon then shows the
estimate beside the active-session time captured when the timer expired.

The comparison is deliberately neutral. It is there to make the passage of time easier to notice,
not to grade an answer. Time spent answering does not change the captured session time.

## Settings and history

Open **Settings** to:

- start TimeBeacon when you sign in to Windows;
- choose an idle threshold from 1 to 30 minutes;
- change the global reveal shortcut;
- use the system, light, or dark theme;
- use 12-hour or 24-hour time;
- reset the widget position;
- view up to 31 completed days of screen-time totals; and
- delete local history.

Deleting local history removes daily totals, charger-unplug history, and time-reflection records.
It does not remove appearance and other settings.

## Updates

TimeBeacon can check its public GitHub Releases page once a day for a newer version. Automatic
checks can be disabled in Settings, and **Check now** remains available for a manual check.

An update never interrupts a running timer or the **Time is up** screen. Downloading and installing
an update requires confirmation. The download can be canceled, and TimeBeacon verifies its size
and SHA-256 digest before starting the installer. Current releases may be unsigned, so Windows can
show an unknown-publisher or Microsoft Defender SmartScreen warning.

Update checks send no TimeBeacon history, timer text, battery information, settings, or telemetry.
GitHub and ordinary internet infrastructure can still observe connection metadata such as the
public IP address and request time.

## Where information is stored

TimeBeacon stores settings and history as versioned JSON files under:

```text
%LOCALAPPDATA%\TimeBeacon
```

This can include screen-time totals, timer recovery state, optional next-task text, submitted time
reflections, settings, widget position, and charger-unplug information. Reflection records are
retained for up to 365 days. Normal timing, battery, transition, and reflection features work
without an internet connection.

## Accessibility

TimeBeacon is intended to support keyboard-only use, screen readers, Windows High Contrast,
reduced motion, and text scaling up to at least 200%. The persistent timer screen must not prevent
access to Windows lock, sleep, security, or assistive-technology controls.

If an accessibility behavior does not work as described, please report it as a bug and include the
Windows version, scaling level, input method, and assistive technology involved.
