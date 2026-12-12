# Time Widget

A calm Windows desktop widget that makes active screen time, session time, battery state,
the last charger-unplug event, and a child-started countdown timer easy to see.

The product and technical specification is in
[`doc/spec/windows-time-widget.md`](doc/spec/windows-time-widget.md).

## Current prototype

The first vertical slice includes:

- a WPF desktop card built for .NET 10;
- active screen-time and current-session accounting with a five-minute idle threshold;
- current battery/charging state and observed charger-unplug information;
- Ctrl+Alt+T temporary foreground display with five-second/Escape dismissal;
- 5, 10, 15, 20, and 30-minute presets plus a custom 1–180 minute timer;
- a persistent, always-on-top **Time is up** notice cleared by lock or suspend;
- local atomic JSON persistence under `%LOCALAPPDATA%\TimeWidget`;
- timer crash recovery within the same Windows session; and
- a platform-neutral core test suite.

This is an early prototype. Startup-at-sign-in, a settings screen, single-instance
enforcement, installer packaging, 31-day history, screen-position persistence, and full
Windows hardware/UX validation remain to be implemented.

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

## Manual checks for the first Windows run

1. Leave the widget on the desktop and confirm a normal app covers it.
2. Press Ctrl+Alt+T and confirm it appears for five seconds; press Escape to dismiss early.
3. Start a one-minute custom timer and confirm the expired notice stays above normal apps.
4. Lock Windows with Win+L and confirm the expired notice clears and does not return.
5. Unplug the charger and confirm the battery percentage and unplug time update.
6. Let the machine idle past five minutes and confirm the current active session ends.

