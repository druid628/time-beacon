# TimeBeacon agent instructions

These instructions apply to the entire repository.

## Load project context first

Before planning, reviewing, or changing this project:

1. Read [`.agent_context/config.json`](.agent_context/config.json).
2. Read every context file listed there in ascending `priority` order.
3. Lower priority numbers carry greater authority when guidance conflicts.
4. Then read the relevant specification, implementation neighbors, tests, and README.

Do not treat the product as a generic screen-time tracker. The primary user and product
ethos in `.agent_context/product-context.md` are design and correctness requirements.

## Changelog is part of every notable change

Update [`CHANGELOG.md`](CHANGELOG.md) in the same change whenever work adds, changes,
deprecates, removes, fixes, or secures notable behavior. Add the entry under
`## [Unreleased]` using the appropriate Keep a Changelog heading.

- Write for people using or maintaining TimeBeacon, not as a commit-log dump.
- Mention user-visible behavior, data/schema migrations, privacy changes, accessibility
  changes, packaging, CI/release behavior, and meaningful bug fixes.
- Pure refactors, formatting, and test-only maintenance need no entry unless they materially
  affect supported behavior or contributor workflow.
- Never rewrite an already published release to hide a breaking change. Add a correction or
  mark a release as yanked when appropriate.
- When cutting a release, move the relevant Unreleased entries into
  `## [X.Y.Z] - YYYY-MM-DD`, retain a fresh empty Unreleased section, and update comparison
  links at the bottom of the file.

The changelog follows [Keep a Changelog 1.0.0](https://keepachangelog.com/en/1.0.0/) and
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## Working rules

- Preserve unrelated user changes in this worktree.
- Keep `TimeWidget.*` internal project and namespace names unless a deliberate migration is
  requested. The user-facing product and executable are named **TimeBeacon**.
- Keep platform-neutral behavior in `TimeWidget.Core`; isolate WPF and Windows-native code in
  `TimeWidget.App`.
- Add or update deterministic tests for timing, persistence, recovery, history, and reflection
  behavior.
- Avoid new dependencies and abstraction layers unless they solve a demonstrated need.
- Never add telemetry, network reporting, website/app tracking, key logging, screenshots, or
  hidden monitoring without an explicit product decision that also updates product/privacy
  specifications.
- Update relevant specifications when behavior or acceptance criteria change.

## Verification

For ordinary changes, run the narrowest relevant checks and finish with:

```text
dotnet build src/TimeWidget.App/TimeWidget.App.csproj --configuration Release
dotnet test tests/TimeWidget.Core.Tests/TimeWidget.Core.Tests.csproj --configuration Release
dotnet format TimeWidget.slnx --no-restore --verify-no-changes
```

WPF cannot run on macOS. A Mac can compile the Windows target and run the platform-neutral
tests, but visual, window-layer, power, battery, session, startup, installer, and accessibility
validation must happen on Windows or in the Windows GitHub Actions workflows.
