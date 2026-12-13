# Time-Awareness Reflection and Transition Assistance

**Status:** Approved for initial implementation  
**Version:** 0.1  
**Created:** December 12, 2026  
**Extends:** `windows-time-widget.md` countdown flow

## Purpose

Extend the countdown timer so it helps the child:

1. remember what comes next when the timer ends; and
2. practice estimating elapsed screen time without judgment.

The feature records estimate-versus-actual observations locally so a future metrics view can show whether time estimates are becoming more accurate.

## Terminology

- **Transition task:** the activity the child intends to do after the timer, such as “feed the dogs.”
- **Estimated time:** how long the child believes the current active-screen session has lasted.
- **Actual session time:** the widget's current active-screen session total when the countdown expires. It is not the countdown duration and excludes lock, sleep, and idle time according to the main specification.
- **Reflection record:** the locally stored estimate, actual session time, timer duration, transition task, and submission timestamp.

## Timer setup

Add an optional text field immediately above the timer-start controls:

**What do you need to do when time is up?**

Example placeholder: **Feed the dogs**

Requirements:

- Optional; an empty value must not prevent starting a timer.
- Maximum 100 characters after trimming.
- Single line; remove embedded carriage returns, line feeds, and control characters.
- Preserve ordinary punctuation, capitalization, and non-English text.
- The value belongs to that timer only and is cleared after cancellation or the screen-time session ends.
- Replacing a timer replaces its transition task after confirmation.
- Persist with recoverable timer state so an application crash does not lose it.

## Time-is-up flow

When the countdown expires, capture the current actual session time and keep that captured value fixed for the reflection. Time spent answering must not change the comparison.

The persistent foreground screen shows:

```text
TIME IS UP
Time to: feed the dogs

How long do you think this screen-time session was?
[ 5 minutes --------------------------- 5 hours ]
[ Submit estimate ]
```

If no transition task was entered, show **Your timer has ended** instead of an empty **Time to:** label.

### Estimate control

- Range: 5 minutes through 5 hours.
- Step: 5 minutes.
- Default: the midpoint, 2 hours 30 minutes, until user testing indicates a better neutral default.
- Show the selected value as readable text while the slider moves, for example **1 hour 20 minutes**.
- Support arrow keys, Page Up/Page Down, Home, and End through standard slider behavior.
- Provide an accessible name, minimum, maximum, current value, and associated question.
- Do not show the actual session time before submission.

The estimate range limits the child's answer, not the measured value. Actual session time may be below five minutes or above five hours and must be stored/displayed accurately.

### After submission

Replace the question and slider with a neutral comparison:

```text
You estimated 16 minutes.
This active-screen session was 4 hours 43 minutes.
```

Use five-minute slider increments in the actual UI, so the production estimate would be 15 or 20 minutes rather than 16. The example above illustrates the requested wording only.

Preferred wording avoids “wrong,” “off by,” scores, red/green judgment, praise, disappointment, or claims about feelings. It states both values plainly. A supporting line may say **Noticing the difference can make time easier to recognize.**

After submission:

- save exactly one reflection record;
- prevent resubmission or editing for that expired timer;
- keep the comparison visible;
- retain the existing rule that the screen closes only after lock, sleep, sign-out, or shutdown; and
- keep Windows security controls and assistive technology available.

## Persistence and privacy

Store reflection records in `state.json` with:

```json
{
  "submittedAtUtc": "2026-12-12T22:30:00Z",
  "estimatedSeconds": 1200,
  "actualSessionSeconds": 16980,
  "timerDurationSeconds": 900,
  "transitionTask": "feed the dogs"
}
```

Requirements:

- Local-only; no network or telemetry.
- Retain up to 365 days of records for future longitudinal metrics.
- Prune records older than 365 local dates during normal state saves.
- Include reflection records when **Delete local history** is confirmed.
- Transition tasks may contain personal routines; disclose their storage in the Privacy view.
- Never record websites, applications, window titles, typed content outside this single field, or unsubmitted slider movements.
- A reflection record is written only after **Submit estimate**.

If the app crashes after expiry but before submission, recover the persistent question with the originally captured actual session time. If it crashes after submission, recover the submitted comparison without creating a duplicate record.

## Data model

Recoverable timer state gains:

- `timerTransitionTask`
- `capturedActualSessionSeconds`
- `submittedEstimateSeconds`

Reflection history gains an append-only record identifier derived locally (GUID) so recovery can avoid duplicates.

The initial implementation may retain these fields in the existing versioned JSON document. A schema-version increment and migration must preserve current totals, daily history, timer recovery, settings, and last-unplug data.

## Accessibility and interaction

- Place initial keyboard focus on the estimate slider or its value text, not on a destructive/system action.
- Use a minimum 44×44 effective-pixel submit target.
- The question, slider, selected value, and submit button must have a logical reading and tab order.
- Announce the post-submit comparison once as a polite status update.
- Do not encode accuracy using color alone.
- Support Windows High Contrast and 200% text scaling without clipping; the expiry window may grow or scroll vertically.
- The window remains persistent, but the form itself must not create a keyboard trap: Windows security and lock commands remain available.
- Transition text is rendered as plain text, never markup.

## Performance

- Reuse the existing expiry and persistence paths.
- Do not add polling or network activity.
- Do not persist every slider movement.
- Persist once on timer start/change, once on expiry capture, and once on reflection submission, in addition to existing safety saves.
- Bound retained reflection history to prevent unbounded state growth.

## Acceptance criteria

1. Timer setup accepts an optional, trimmed transition task of at most 100 characters.
2. A timer with “feed the dogs” shows **Time to: feed the dogs** at expiry.
3. A timer without a task shows **Your timer has ended** and no empty label.
4. Expiry captures current active-session time once; answering time does not increase the comparison value.
5. The estimate slider spans 5–300 minutes in five-minute steps and exposes its value textually and accessibly.
6. Actual session time is hidden until submission.
7. Submitting shows neutral estimate-versus-actual wording and keeps the persistent expiry screen open.
8. Exactly one reflection record is stored per expired timer, even after repeated input or crash recovery.
9. Lock, sleep, sign-out, or shutdown clears the expiry UI according to existing behavior without deleting a submitted record.
10. Crash recovery restores the task, captured actual time, and submitted/unsubmitted reflection state.
11. Replacing or canceling a running timer replaces or removes its transition task.
12. Delete local history removes daily totals, last-unplug data, and reflection records after confirmation.
13. Records older than 365 days are pruned without affecting newer records.
14. The flow works with keyboard only, Narrator/NVDA, High Contrast, and 200% text scaling.
15. No transition task or reflection information leaves the computer.

## Initial metrics reserved for later

This implementation stores data but does not yet add a metrics dashboard. A future view may derive:

- absolute difference between estimate and actual;
- estimate-to-actual ratio;
- median accuracy by week;
- trend over time; and
- number of completed reflections.

Metrics must avoid grades, rankings, streak pressure, “good/bad” labels, or comparisons with other people. Improvement should be described as increased closeness or awareness, not compliance.

## Testing strategy

### Unit tests

- Transition-task normalization, trimming, maximum length, and control-character removal.
- Estimate range/step validation.
- Actual-session capture remains fixed after expiry.
- One-record-only submission and duplicate recovery.
- 365-day pruning and history deletion.
- Migration from state without reflection fields.

### Windows and accessibility tests

- Quick preset and custom timer setup with/without a transition task.
- Slider mouse, touch, keyboard, and screen-reader behavior.
- Long transition text, non-English text, scaling, and High Contrast.
- Crash before submission, crash after submission, lock, suspend, and sign-out.
- Persistent window z-order without blocking Ctrl+Alt+Delete or Win+L.

