# Future Plan: Mini Mode

**Status:** Future consideration  
**Created:** December 13, 2026  
**Depends on:** Stable widget positioning, timer presentation, and Windows z-order behavior

## Purpose

Let the child reduce TimeBeacon to a small, glanceable display when the full widget would take
too much space. Mini mode keeps the most immediately useful time information visible without
turning the application into a distracting overlay.

Always-on-top behavior is optional. The child remains the primary user, so mini mode must be
visible, understandable, easy to leave, and never function as hidden monitoring.

## Form factor and visual direction

Mini mode should feel like the compact mode in classic Winamp: a deliberately small, tidy control
surface that can live near an edge of the screen without looking like a dialog box. This is visual
inspiration only; TimeBeacon should not copy Winamp branding, artwork, controls, or interaction
quirks.

The initial physical design target is approximately:

- **1 inch tall**;
- **1.5 inches wide**; and
- a **1.5:1 landscape aspect ratio**.

WPF sizes are device-independent units rather than guaranteed physical inches, and monitors report
physical dimensions inconsistently. Treat these measurements as a usability target, not a promise
of exact ruler size. Begin design exploration around **144 × 96 WPF device-independent units** at
100% scaling, then validate the perceived size on representative laptop displays at 100%, 125%,
150%, and 200% scaling.

Accessibility takes precedence over the nominal dimensions. The mini window may grow when Windows
text size, display scaling, localization, or touch-target requirements would otherwise clip content
or make controls unusable. Do not shrink text to force it into the target footprint.

The compact surface should be eligible for the planned curated and custom color themes in
[`color-customization.md`](color-customization.md). It may be colorful and personally expressive,
but must use the same contrast validation, High Contrast override, color-independent meaning, and
sensory-comfort rules. Mini mode should not introduce a separate incompatible color system.

## Proposed experience

The full widget provides a clearly labeled **Mini mode** action. Activating it replaces the full
widget with a compact window containing:

- the TimeBeacon icon or short name;
- a plain-language label for the value currently shown;
- one large time value; and
- an accessible **Expand** action that restores the full widget.

When no countdown is running, mini mode shows only the current active-session time:

```text
Current session
1h 24m
```

When a countdown is running, mini mode alternates between current-session time and remaining
countdown time at a fixed five-second interval:

```text
Current session       Timer remaining
1h 24m                08:42
```

Only one value is visible at a time. The label changes with the value so meaning never depends
on position or color. The change is immediate, with no sliding, fading, flashing, or pulsing.

Clicking or pressing Enter/Space on the displayed value switches to the other value immediately
and restarts the five-second interval. This gives the child control when the automatically chosen
value is not the one they need. Whether automatic alternation should be optional remains an open
decision for usability testing.

When the timer stops or is canceled, the display returns to current-session time. When the timer
expires, the existing persistent **Time is up** experience takes precedence and is not constrained
to the mini window.

## Optional always-on-top behavior

Add a first-class mini-mode setting:

- **Keep mini mode above other windows** — off by default

Expose the same option from both:

- **Settings → Mini mode**; and
- the mini window's keyboard-accessible context menu or options button.

Changing it from the mini window applies immediately and persists using the normal settings store.
The control must be a labeled checkbox or toggle with a clear on/off state; it must not be hidden
behind an unlabeled pin icon. An optional pin icon may supplement the text.

When disabled, mini mode behaves like the full desktop widget: it remains on the desktop and may
be covered by ordinary application windows. When enabled, it stays above ordinary windows without
taking focus.

Always-on-top mini mode must:

- be visually obvious and directly dismissible or expandable;
- never cover or imitate Windows security surfaces;
- never prevent access to task switching, system controls, assistive technology, or lock/sleep;
- preserve the existing global shortcut behavior;
- avoid appearing over the persistent **Time is up** screen; and
- yield to full-screen applications where Windows conventions or tested compatibility require it.

The setting controls only mini mode. It must not silently make the full widget permanently
always-on-top.

## Window behavior and positioning

- Use a borderless compact window with a visible drag affordance.
- Target an approximately 1-inch-by-1.5-inch footprint and 1.5:1 aspect ratio at ordinary settings,
  while allowing the window to grow for accessibility and localization.
- Provide keyboard-accessible move and expand actions; dragging cannot be the only way to move it.
- Store mini-mode position separately from full-widget position.
- Restore the last mini-mode position after restart when the application also restores mini mode.
- If a monitor is removed or its work area changes, move the mini window fully into the nearest
  available work area.
- Account for the Windows taskbar, display scaling, text scaling, multiple monitors, and virtual
  desktops.
- Provide a context-menu or accessible button action to restore the full widget if the saved mini
  window is difficult to locate.

The application should persist whether it was last in full or mini mode. A future usability test
must confirm whether restoring always-on-top automatically at sign-in is predictable; otherwise,
restore mini size but require the user to opt into topmost behavior again for that run.

## Settings and persistence

Potential settings schema additions:

```json
{
  "displayMode": "Mini",
  "miniMode": {
    "keepAboveOtherWindows": false,
    "alternateTimerAndSession": true,
    "position": {
      "left": 1420,
      "top": 32,
      "monitorDeviceName": "DISPLAY1"
    }
  }
}
```

Requirements:

- Migrate existing settings to `displayMode: "Full"` and topmost disabled.
- Keep mini settings separate from time/history data; deleting local history must not reset them.
- Validate persisted mode and coordinates on load and fall back safely to the full widget if they
  are corrupt.
- **Reset widget position** resets both full-widget and mini-mode positions.

## Accessibility and sensory comfort

- Meet WCAG 2.2 AA contrast and use Windows system colors in High Contrast.
- Support keyboard-only operation, Narrator/NVDA, and at least 200% text scaling without clipping.
- Give the changing value an accessible name that includes its meaning, such as
  **Timer remaining, 8 minutes 42 seconds**.
- Do not announce every one-second countdown update or every automatic five-second swap.
- Announce entry to mini mode and user-initiated value changes once, without stealing focus.
- Expose a stable Expand action with an adequate pointer target and visible keyboard focus.
- Never rely on color alone to distinguish session time from countdown time.
- Respect reduced motion; value changes use no transition animation.

Automatic alternation must be tested with neurodivergent children for distraction and cognitive
load. If it proves disruptive, the implementation should default to timer remaining while a timer
is active and let the user switch values manually.

## Technical approach

- Reuse the existing one-second UI tick and current session/countdown state; do not create another
  high-frequency timer.
- Derive the five-second alternation boundary from monotonic elapsed time so dispatcher delays do
  not cause rapid catch-up swaps.
- Keep display-selection logic small and platform-neutral where practical, with the WPF layer
  responsible for window styles, focus, positioning, and accessibility notifications.
- Switch z-order explicitly when the setting changes. Do not continuously reassert topmost state.
- Reuse the existing monitor/work-area position recovery rules with separate mini coordinates.
- Do not write position or mode settings on every UI tick; persist only after a mode, setting, or
  settled-position change.

## Performance requirements

- Mini mode must not add a second countdown or screen-time polling loop.
- Steady-state CPU usage should be no greater than the full widget's normal update cost.
- Alternation must not trigger disk writes.
- No continuous animation, network traffic, or repeated z-order polling.
- Measure idle CPU and memory on representative battery-powered Windows hardware before release.

## Acceptance criteria

1. The user can enter and leave mini mode using mouse and keyboard.
2. Without a timer, mini mode shows a labeled current-session duration.
3. With a running timer, mini mode alternates labeled session and remaining-time values every five
   seconds without animation.
4. The user can switch the displayed value immediately without stopping or changing the timer.
5. Canceling or ending a timer returns mini mode to current-session time.
6. Timer expiry shows the complete persistent **Time is up** experience above mini mode.
7. Optional always-on-top behavior is off by default and affects only mini mode.
8. The always-on-top option is available in Settings and directly from mini mode, applies
   immediately, persists, and exposes a labeled keyboard- and screen-reader-accessible state.
9. At ordinary Windows text settings, the design approximates a 1-inch-by-1.5-inch landscape block;
   it grows rather than clipping or shrinking text when accessibility settings require more room.
10. Topmost mini mode does not take keyboard focus when its values update or alternate.
11. Full and mini positions persist independently and recover onto a visible work area after display
   changes.
12. The saved mode survives an ordinary restart, with a documented and tested decision for whether
    topmost state is restored at sign-in.
13. Labels, controls, and values remain usable in High Contrast, with Narrator/NVDA, and at 200%
    text scaling.
14. Screen readers do not announce each tick or automatic alternation.
15. Reduced-motion users see an instantaneous text change with no animation.
16. Mini mode uses the shared accessible color-theme system when color customization is implemented.
17. Mini mode adds no new high-frequency polling, disk writes, or network activity.

## Testing strategy

### Unit tests

- Display selection with and without a running timer.
- Five-second monotonic alternation boundaries and delayed ticks.
- User-initiated switching and interval restart.
- Timer cancellation, replacement, expiry, and crash recovery.
- Settings migration, corrupt-value fallback, and separate position persistence.

### Windows and accessibility tests

- Topmost on/off behavior over normal, maximized, borderless, and full-screen applications.
- Immediate and persisted topmost changes from both Settings and the mini-mode control.
- Focus remains in the active application during ticks and automatic alternation.
- Interaction with the global reveal shortcut and persistent **Time is up** screen.
- Dragging and keyboard movement on multiple monitors, virtual desktops, and changed work areas.
- 100%, 150%, and 200% scaling, including large Windows text settings.
- Approximate physical size and readability on representative laptop display sizes and densities.
- Shared curated/custom colors, contrast validation, and High Contrast overrides when color
  customization is implemented.
- Narrator/NVDA names and announcement frequency.
- High Contrast and reduced-motion behavior.
- Restart, startup-at-sign-in, single-instance activation, and installer-upgrade persistence.
- CPU, memory, and battery-impact comparison between full and mini modes.

## Open decisions

- Whether automatic five-second alternation should be the default, optional, or replaced by showing
  timer remaining continuously while a countdown runs.
- Whether five seconds is the right interval after testing readability and distraction levels.
- Whether always-on-top should be restored at sign-in or enabled only for the current run.
- The minimum compact dimensions that remain usable at 200% text scaling.
- Whether the nominal 1.5:1 aspect ratio should flex for long localized labels or always grow
  proportionally.
- Whether the global shortcut should reveal the full widget or the current mini form.

## Explicitly out of scope

- Hiding TimeBeacon from the child or removing the Expand/exit control.
- Showing websites, application names, window titles, or other activity details.
- Flashing, animated, or sub-second countdown presentation.
- Making the persistent **Time is up** screen small or temporarily dismissible.
- Forcing mini mode or always-on-top remotely.
- Adding a Windows service, keyboard hook, or continuous z-order enforcement.
