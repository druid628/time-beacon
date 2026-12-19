# TimeBeacon Application Updates

**Status:** Committed for version 0.3.1

**Created:** December 19, 2026

**Repository:** `https://github.com/druid628/time-beacon`

## Purpose

Keep installed copies of TimeBeacon current without requiring a family to monitor GitHub releases
manually. Update behavior must remain calm, transparent, user-controlled, and subordinate to the
child's active timer and transition experience.

## Release source

TimeBeacon uses only the latest published, non-prerelease GitHub Release returned by:

```text
https://api.github.com/repos/druid628/time-beacon/releases/latest
```

Release tags and installer assets must follow these formats:

```text
vMAJOR.MINOR.PATCH
TimeBeacon-MAJOR.MINOR.PATCH-win-x64-setup.exe
```

Drafts, prereleases, malformed versions, assets in a state other than `uploaded`, unexpected asset
names, non-HTTPS URLs, and URLs outside `github.com` are not eligible for installation. Version
comparison uses the three numeric Semantic Versioning components and does not downgrade.

## Automatic and manual checks

- **Check once a day for TimeBeacon updates** is enabled by default and can be disabled in Settings.
- An automatic attempt occurs at application startup when at least 24 hours have elapsed since the
  last attempt.
- Record the attempt time before making the request so offline or failing networks do not cause a
  request on every application launch.
- Automatic failures are silent. They must not interrupt the child, retry continuously, or prevent
  normal operation.
- **Check now** in **About & privacy → Updates** bypasses the 24-hour interval and reports a concise
  success or failure result.
- Concurrent automatic and manual requests share one in-progress check.

No background timer is added solely for updates. If TimeBeacon remains open for several days, the
next automatic check may wait until the next application start; this avoids continuous wakeups and
is acceptable for version 0.3.1.

## Timer-safe presentation

An update must never compete with a countdown or the persistent **Time is up** transition flow.

- A release check may finish silently while a timer is running or expired.
- Do not display an update button, update status, prompt, download window, or other indication while
  the countdown state is running or expired.
- Hide the update controls in Settings while a timer is running or expired.
- Keep a discovered release only in memory until the timer lifecycle clears.
- Reveal the calm **Update available** action after the timer is canceled or after the Windows
  session ends and TimeBeacon is next active without a timer.
- Recheck timer and session state immediately before beginning installation.

Update UI must not become topmost, steal focus automatically, flash, play a sound, or use color as
its only indication.

## Download and installation flow

1. The user activates **Update available** or **Download and install**.
2. TimeBeacon identifies the version and explains that it will close and reopen.
3. The user explicitly confirms before any installer download begins.
4. Show a cancellable download window with text and progress.
5. Download to `%LOCALAPPDATA%\TimeBeacon\updates` using a temporary `.download` file.
   Remove older completed or partial TimeBeacon installer downloads so the cache remains bounded.
6. Enforce the release asset's declared size and a 250 MiB absolute limit.
7. Require GitHub's `sha256:` asset digest and compare it with the downloaded bytes.
8. On any cancellation, size mismatch, digest mismatch, network failure, or write failure, delete the
   temporary file, install nothing, and keep TimeBeacon usable.
9. Save screen-time, countdown, reflection, settings, and position state before launching Setup.
10. Launch the verified per-user Inno Setup installer in silent update mode, close TimeBeacon, and
    have the installer reopen the new version.

The existing installer identity and installation directory must remain stable so the update is an
in-place replacement. Local settings and history under `%LOCALAPPDATA%\TimeBeacon` remain intact.
An active timer is not present during installation by requirement, but persisted state is still
saved defensively.

## Integrity and signing

GitHub's release-asset SHA-256 digest is mandatory. It detects a corrupted or substituted download
that does not match the metadata received over HTTPS. It is not a substitute for Authenticode code
signing and does not protect against a compromised GitHub repository or release publisher.

Until release signing is configured:

- clearly state that Windows may show an unknown-publisher or SmartScreen warning;
- never claim that an installer is signed or trusted by Windows; and
- do not weaken or bypass Windows security prompts.

Future signed releases should verify the expected Authenticode publisher in addition to SHA-256
before execution.

## Privacy and networking

Update checks are the only approved network behavior in this version. TimeBeacon sends an HTTPS GET
request to GitHub's public release API with a generic `TimeBeacon-Updater` user agent. It does not
send authentication, screen-time totals, battery information, timer text, estimates, settings,
device identifiers, usernames, websites, application activity, or telemetry.

GitHub and normal internet infrastructure can observe ordinary connection metadata such as the
public IP address, request time, and requested repository endpoint. Downloading an installer also
reveals which release asset was requested. Disabling automatic checks prevents scheduled requests;
a user can still choose **Check now**.

## Accessibility

- Update actions and progress must be operable by keyboard and exposed with meaningful automation
  names.
- Status changes use polite live regions and are not announced every downloaded byte.
- Progress is expressed numerically as well as visually.
- Controls remain usable at 200% text scaling and in Windows High Contrast.
- Canceling is always safe before installer launch.
- Errors use neutral, actionable language and do not blame the child.

## Performance and resilience

- At most one automatic release API request per 24-hour period per Windows user.
- Use asynchronous network and file I/O; never block the WPF UI thread.
- Stream the installer to disk while hashing; do not buffer the installer in memory.
- Limit download memory to a reusable buffer of approximately 80 KiB.
- Do not add continuous polling or prevent Windows sleep.
- A missing network, GitHub outage, rate limit, malformed response, or read-only profile must not
  affect timing, battery display, persistence, or application startup.

## Acceptance criteria

1. A version newer than the installed version is detected from the repository's latest published
   GitHub Release.
2. The same or an older version is reported as up to date and never installed.
3. Automatic checks occur no more than once per 24 hours and can be disabled.
4. Manual checks work independently of the automatic-check preference.
5. No update awareness or prompt appears while a timer is running or expired.
6. A silently discovered update becomes visible only when TimeBeacon is active with no timer.
7. Installation requires explicit confirmation and provides cancellable download progress.
8. The installer filename, HTTPS host, uploaded state, size, and SHA-256 digest are all validated.
9. A missing or mismatched digest prevents execution and leaves the existing app intact.
10. Successful installation preserves settings/history and reopens TimeBeacon.
11. Offline and GitHub-error paths remain silent for automatic checks and understandable for manual
    checks.
12. Update checks transmit no TimeBeacon user data or telemetry.
13. Keyboard, screen-reader, High Contrast, and 200% text-scaling checks pass on Windows.

## Windows validation

- Install 0.3.1 over an older per-user build and confirm data and startup registration persist.
- Exercise automatic and manual checks while online, offline, and rate-limited.
- Test cancelation at the beginning, middle, and end of a download.
- Corrupt a downloaded file and alter/missing digest metadata in a controlled test response.
- Confirm no UI appears when a running timer crosses into expiry while an update check completes.
- Cancel a timer after an update was discovered and confirm the action then becomes visible.
- Validate installer close/reopen behavior and the unknown-publisher experience on Windows.
- Test Narrator/NVDA, keyboard-only interaction, High Contrast, and 100%–200% scaling.
