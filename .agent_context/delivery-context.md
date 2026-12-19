# TimeBeacon delivery and documentation context

## Documentation discipline

Behavioral requirements belong in `doc/spec/`. Ideas not yet committed to implementation belong
in `doc/plans/future/`. When a future plan is approved for implementation, update or create the
relevant specification before or alongside the code.

Keep `README.md` focused on what exists, how to build/test it, how releases work, and the manual
Windows smoke test. Keep detailed rationale and acceptance criteria in specifications.

## Changelog discipline

`CHANGELOG.md` is required project state, not optional release cleanup.

- Follow Keep a Changelog 1.0.0 categories: Added, Changed, Deprecated, Removed, Fixed, Security.
- Record notable changes immediately under `Unreleased` in the same work that introduces them.
- Use ISO `YYYY-MM-DD` dates for releases and Semantic Versioning.
- Keep newest releases first and make headings/comparison links linkable.
- Write curated user/maintainer impact, not commit hashes or implementation trivia.
- Call out breaking behavior, data migrations, privacy changes, and yanked releases plainly.

There are no published version sections yet. Do not invent historical releases. At the first
release, move applicable Unreleased entries into the tagged version and update footer links.

## GitHub Actions

- Default branch: `main`.
- `.github/workflows/ci.yml` runs on pushes and pull requests targeting `main`.
- CI uses `windows-latest` so WPF/XAML and Windows-target compilation fail before release.
- `.github/workflows/release.yml` runs when a GitHub Release is published.
- `.github/workflows/release-drafter.yml` maintains a draft release from merged work on `main`.
- The release job must restore, compile the WPF app, and run tests before packaging.
- GitHub Release tags must be `vMAJOR.MINOR.PATCH` or `MAJOR.MINOR.PATCH`.
- Release permissions should remain least-privilege; the current job needs only
  `contents: write` to attach assets.
- Do not introduce long-lived GitHub tokens or signing credentials into the repository.
- Release Drafter uses the short-lived repository token with only `contents: write` and
  `pull-requests: read` permissions; it must never publish automatically.

## Release outputs

The Windows release workflow creates and attaches exactly:

```text
TimeBeacon-<version>-win-x64-portable.zip
TimeBeacon-<version>-win-x64-setup.exe
```

The portable ZIP is self-contained and includes `packaging/PORTABLE-README.txt`. The per-user
installer is built with pinned Inno Setup, installs without elevation, creates Start menu and
uninstall entries, preserves data across upgrades, and removes startup registration on uninstall.

Build artifacts under `artifacts/` are ignored and must not be committed.

## Signing and release safety

Current builds are unsigned and may trigger Microsoft Defender SmartScreen. Do not claim they
are trusted/signed. Before broad distribution, introduce code signing through protected release
secrets or an external signing service; never commit private keys or certificates.

Do not publish, tag, push, create a GitHub Release, or rerun a release workflow unless the user
explicitly asks for that external action. Author and validate pipeline changes locally, then hand
off the exact release steps.

## Release checklist

1. Ensure the relevant specification and `CHANGELOG.md` are current.
2. Run Release build, tests, and formatting verification.
3. Complete Windows smoke tests proportional to the change.
4. Move Unreleased changelog entries into the new ISO-dated version section.
5. Commit and push the release commit.
6. Publish a GitHub Release from the matching semantic tag.
7. Confirm both release assets are attached and downloadable.
8. Exercise install/upgrade/uninstall and record any release-blocking issue.
