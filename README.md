# TimeBeacon

A calm Windows desktop widget that makes active screen time, session time, battery state,
the last charger-unplug event, and a child-started countdown timer easy to see.

The product and technical specification is in
[`doc/spec/windows-time-widget.md`](doc/spec/windows-time-widget.md).
Notable changes are recorded in [`CHANGELOG.md`](CHANGELOG.md).

For help installing and using the application, read the
[`TimeBeacon user guide`](doc/user-guide.md). Contributors should start with
[`CONTRIBUTING.md`](CONTRIBUTING.md) and the
[`TimeBeacon coding standard`](doc/coding-style/README.md).

## License

TimeBeacon is open-source software licensed under the
[Apache License 2.0](LICENSE).

## Current prototype

The first vertical slice includes:

- a WPF desktop card built for .NET 10;
- active screen-time and current-session accounting with a five-minute idle threshold;
- current battery/charging state and observed charger-unplug information;
- Ctrl+Alt+T temporary foreground display with five-second/Escape dismissal;
- 5, 10, 15, 20, and 30-minute presets plus a custom 1–180 minute timer;
- an optional post-timer activity prompt for transition assistance;
- an expiry reflection that compares estimated and actual active-session time;
- local, deduplicated reflection records reserved for future awareness metrics;
- a persistent, always-on-top **Time is up** notice cleared by lock or suspend;
- local atomic JSON persistence under `%LOCALAPPDATA%\TimeBeacon`;
- timer crash recovery within the same Windows session;
- a settings window for startup, idle threshold, shortcut, theme, time format, and position reset;
- per-user startup-at-sign-in registration;
- single-instance enforcement that reveals the existing widget;
- position persistence with primary-work-area recovery;
- a newest-first 31-day local history; and
- daily and manual GitHub Release update checks with verified, user-approved installer handoff;
- a repeatable self-contained x64 installer definition;
- a platform-neutral core test suite.

This remains a pre-release build until the window, session, battery, startup, upgrade,
and accessibility behaviors have been exercised on Windows hardware.

## Build and test

Use the .NET 10 SDK on Windows:

```powershell
dotnet restore TimeWidget.slnx
dotnet build src/TimeWidget.App/TimeWidget.App.csproj --configuration Release
dotnet test tests/TimeWidget.Core.Tests/TimeWidget.Core.Tests.csproj --configuration Release
```

Run the prototype:

```powershell
dotnet run --project src/TimeWidget.App/TimeWidget.App.csproj
```

The WPF shell requires Windows. The core library and its tests are platform-neutral.

## Build the installer

Install the .NET 10 SDK and [Inno Setup 6](https://jrsoftware.org/isinfo.php), then run
this from PowerShell on Windows:

```powershell
./scripts/build-installer.ps1 -Version 0.1.0
```

The script creates a self-contained x64 publish and writes the per-user installer under
`artifacts/installer`. Installing and running the app does not require administrator
rights. Release signing can be added by the release environment without storing a
certificate in this repository.

## Continuous integration and releases

GitHub Actions restores and compiles the complete WPF solution, runs the core tests on
`windows-latest`, and scans the complete Git history with Gitleaks for pushes and pull requests
targeting `main`. Draft pull requests skip both jobs until they are marked ready for review. These
checks catch committed secrets, XAML, Windows API, and WPF compilation failures before release
packaging.

Release Drafter maintains a draft release from merged pull requests on `main`. Publishing that
draft still requires an explicit maintainer action and triggers the release packaging workflow.

To publish a release:

1. Push the release commit and create a GitHub Release from a tag such as `v0.3.0`.
2. Publish the GitHub Release. Draft releases do not start packaging.
3. The release workflow checks out that tag, restores, builds, and runs all tests on Windows.
4. Only after tests pass, it installs the pinned Inno Setup compiler and builds the packages.
5. The workflow attaches exactly these two files to the GitHub Release page:

```text
TimeBeacon-0.3.0-win-x64-portable.zip
TimeBeacon-0.3.0-win-x64-setup.exe
```

Release tags must be `vMAJOR.MINOR.PATCH` or `MAJOR.MINOR.PATCH`. The release workflow has
only `contents: write` permission, uses GitHub's short-lived repository token, and requires
no custom secret. The generated executable and installer remain unsigned until release
code-signing is configured.

## Manual checks for the first Windows run

1. Leave TimeBeacon on the desktop and confirm a normal app covers it.
2. Press Ctrl+Alt+T and confirm it appears for five seconds; press Escape to dismiss early.
3. Start a one-minute custom timer and confirm the expired notice stays above normal apps.
4. Lock Windows with Win+L and confirm the expired notice clears and does not return.
5. Unplug the charger and confirm the battery percentage and unplug time update.
6. Let the machine idle past five minutes and confirm the current active session ends.
7. Enable startup in Settings, sign out/in, and confirm only one widget starts.
8. Move the widget, restart it, and confirm its position is restored on-screen.
9. Change the idle threshold and shortcut, restart, and confirm both settings persist.
10. Advance across local midnight (or use a controlled test machine clock) and confirm the prior day appears in History.
11. Install over an older build and confirm settings/history remain; uninstall and verify the startup entry is removed.

