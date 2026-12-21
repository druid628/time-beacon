# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Fixed

- Restored Release Drafter after the version 8 upgrade by using its namespaced change-template
  variables.

## [0.3.1] - 2026-12-19

### Added

- End-user guidance for screen-time accounting, timers, reflection, settings, updates, privacy,
  local storage, and accessibility.
- Contributor guidance, a TimeBeacon-specific C# and XAML coding standard, and a pull request
  template with mandatory build, test, formatting, documentation, and validation checks.
- Gitleaks secret scanning for pushes and pull requests targeting `main`, with full-history scans
  and least-privilege workflow permissions.
- Weekly Dependabot updates for NuGet packages and GitHub Actions, with minor and patch updates
  grouped by ecosystem and major updates kept separate for review.
- Repository-wide CODEOWNERS configuration defining default reviewers for proposed changes.
- Daily and manual GitHub Release update checks, a calm update-available action, cancellable
  downloads, and in-place per-user installer handoff.
- Release Drafter automation that maintains a categorized patch release draft from changes merged
  into `main` without publishing it automatically.

### Changed

- Skip build, test, and Gitleaks jobs for draft pull requests until they are marked ready for
  review.
- Opened the TimeBeacon source repository to the public to support broader use and community
  contribution.
- Documented the updater's narrow GitHub-only network exception and made automatic daily checks
  user-controllable.

### Security

- Require trusted GitHub URLs, expected installer name and size, and GitHub-provided SHA-256 digest
  verification before a downloaded update installer can run.

## [v0.3.0] (13 Dec. 2026)

### Added

- Windows desktop widget for active screen time, current-session time, battery percentage,
  charging state, and the most recently observed charger-unplug event.
- Desktop-level window behavior with a configurable global shortcut that reveals the widget
  above active windows for five seconds or until Escape is pressed.
- Active-time accounting that pauses for lock, sleep, sign-out, shutdown, and configurable
  user inactivity.
- Child-started countdown timers with presets, custom durations from 1 to 180 minutes, and
  local crash recovery within the same Windows session.
- Persistent **Time is up** screen that remains visible until Windows locks, sleeps, signs
  out, or shuts down.
- Optional transition-task prompt so the expiry screen can remind the user what to do next.
- Time-awareness reflection flow with a 5-minute-to-5-hour estimate slider, a neutral
  estimate-versus-actual comparison, and locally retained reflection records for future
  metrics.
- Settings for startup at sign-in, idle threshold, global shortcut, light/dark/system theme,
  12/24-hour time, widget-position reset, and local-history deletion.
- Per-user startup registration and single-instance activation.
- Widget-position persistence with recovery into the primary work area after display changes.
- Newest-first local history containing up to 31 completed daily screen-time totals.
- Atomic, versioned JSON persistence with recoverable backups for settings, screen-time state,
  timer state, history, unplug records, and time-reflection data.
- Privacy and accessibility behavior covering local-only data, keyboard navigation, readable
  automation labels, High Contrast, text scaling, and reduced-motion considerations.
- Platform-neutral timing, countdown, history, transition-task, and reflection components with
  automated tests.
- Self-contained Windows x64 portable packaging and per-user Inno Setup installer definition.
- GitHub Actions CI that compiles the WPF application and runs tests on Windows for pushes and
  pull requests targeting `main`.
- GitHub Release automation that runs the Windows quality gate, builds the portable ZIP and
  installer, and attaches both files to the published release.
- Product, technical, and feature specifications for the base widget, transition assistance,
  and time-awareness reflection.
- Future plans for accessible color customization, 10-/5-minute countdown warnings, and an
  approximately 1-by-1.5-inch, color-customizable mini mode for session and countdown time with an
  explicit optional always-on-top control.
- Repository-wide agent instructions and structured product, engineering, and delivery context
  that preserve the neurodivergent-child-centered design intent and changelog discipline.
- Apache License 2.0 licensing, with the license included in source, portable, and installed
  distributions.

### Changed

- Renamed the user-facing application and executable from Time Widget/TimeWidget to
  TimeBeacon while retaining stable internal project and namespace names.
- Moved user data from `%LOCALAPPDATA%\TimeWidget` to `%LOCALAPPDATA%\TimeBeacon`, with
  first-launch migration for existing local settings and history.
- Updated installer identity, Start menu entries, startup registration, portable packaging,
  and documentation to use the TimeBeacon name.
- Updated the project SDK baseline to .NET 10.0.405 with C# 14, nullable reference types, and
  warnings treated as errors.

### Fixed

- Excluded the idle-detection grace period from recorded active time after the threshold is
  reached.
- Prevented daily active time from becoming negative when an idle threshold crosses midnight.
- Preserved current-session time when the application restarts in the same Windows session.
- Prevented duplicate time-reflection records during submission and crash recovery.
- Preserved timers, transition tasks, captured session duration, and submitted comparisons
  across same-session application recovery.
- Corrected saved widget positions that would otherwise appear outside the current work area.
- Removed legacy startup registration when TimeBeacon startup settings are reconciled.

[Unreleased]: https://github.com/druid628/time-beacon/compare/v0.3.1...HEAD
[0.3.1]: https://github.com/druid628/time-beacon/compare/v0.3.0...v0.3.1
[v0.3.0]: https://github.com/druid628/time-beacon/releases/tag/v0.3.0
