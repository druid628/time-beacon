# TimeBeacon product context

## Who this is for

TimeBeacon is being built first for a neurodivergent 11-year-old who has difficulty sensing
how much time has passed while using a screen and can benefit from explicit transition support.
The broader intended audience is neurodivergent children with similar time-perception and task-
transition challenges.

The child is the primary user—not merely the subject of a parent's monitoring. The application
is a visible guide that helps the child understand time and prepare for what comes next.

## Product purpose

TimeBeacon helps the child:

- see active screen time for today and the current session;
- understand battery state and charger changes;
- set a concrete countdown for a remaining activity window;
- name the next task before the timer expires;
- receive a clear, persistent transition prompt at expiry; and
- practice estimating elapsed time, then compare that estimate with active-session time in a
  neutral way.

The long-term goal is improved time awareness and easier transitions—not obedience, punishment,
or maximizing a score.

## Non-negotiable experience principles

- **Inform, never shame.** Do not use “bad,” “failed,” “too much,” guilt, red/green judgment,
  grades, rankings, streak pressure, or comparisons with other children.
- **Neutral reflection.** Prefer “You estimated X. This active-screen session was Y.” Do not
  tell the child they were wrong or claim to know how the duration felt.
- **Predictable transitions.** Explain what will happen and when. Preserve the next-task prompt
  through recoverable crashes. Avoid surprise sounds or escalating alerts.
- **Calm presentation.** No flashing, pulsing, alarm loops, animated gradients, or saturated
  full-screen warnings. Respect reduced motion and sensory comfort.
- **Glanceable and concrete.** Use plain language, large readable values, stable layouts, and
  explicit units.
- **Child-visible and understandable.** Never disguise the app, its measurements, or its stored
  information from the child.
- **Reversible customization.** Settings should be previewable, recoverable, and difficult to
  configure into an inaccessible state.

## Privacy boundary

TimeBeacon is local-only by design. It may store active-time totals, timer state, the child's
optional next-task text, time estimates, comparison records, settings, and battery/unplug data.

It must not record or transmit:

- websites or URLs;
- application usage or window titles;
- keystrokes or typed content outside explicitly labeled TimeBeacon fields;
- screenshots, messages, or document content;
- hidden behavioral telemetry; or
- remote parent surveillance data.

Normal timing, battery, transition, and reflection behavior requires no network connection. The
user-controllable application updater may contact only TimeBeacon's public GitHub Release endpoint
and may download a user-approved installer. It sends no stored TimeBeacon data or telemetry. Any
other data collection or remote feature remains a product-boundary change requiring explicit
approval, privacy documentation, and changelog entries—not an incidental engineering decision.

## Time semantics

“Screen time” means active screen time, not merely internet connectivity. Count it while Windows
is awake, unlocked, and recent input is within the configured idle threshold. Exclude lock,
sleep, sign-out, shutdown, and the idle grace period after the threshold is reached.

The time-estimation comparison captures current active-session time once when the timer expires.
Time spent answering the reflection question must not change that captured value.

## Expiry behavior

The persistent **Time is up** screen supports transition rather than punishment. It may show the
child's next task and ask for a time estimate. It remains until Windows locks, sleeps, signs out,
or shuts down, but must never imitate or block the Windows security screen, Ctrl+Alt+Delete,
assistive technology, or operating-system lock/sleep controls.

## Accessibility baseline

- Target WCAG 2.2 AA contrast: 4.5:1 for ordinary text and 3:1 for large text and meaningful UI.
- Never use color as the only signal.
- Support keyboard-only use, logical focus, readable automation names, Narrator/NVDA, Windows
  High Contrast, reduced motion, and at least 200% text scaling.
- Avoid focus theft for brief reminders. Persistent forms must remain operable without trapping
  access to Windows security and assistive features.

## Product sources of truth

- `doc/spec/windows-time-widget.md`
- `doc/spec/time-awareness-transition-assistance.md`
- `doc/spec/application-updates.md`
- `doc/plans/future/color-customization.md`
- `doc/plans/future/countdown-warnings.md`
- `doc/plans/future/mini-mode.md`

Future plans are not current requirements until explicitly promoted into a specification and
implementation scope.
