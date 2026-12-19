# Contributing to TimeBeacon

Thank you for helping improve TimeBeacon. Contributions must preserve its purpose: helping a child
notice time and prepare for transitions without shame, hidden monitoring, or unnecessary data
collection.

## Before you start

For a substantial feature or a change to product behavior, open or discuss an issue before doing
the work. Read the relevant specifications under `doc/spec/`. Future plans under
`doc/plans/future/` are ideas, not approved requirements.

Keep changes focused. Do not add a dependency, telemetry, network behavior, application or website
tracking, key logging, screenshots, or remote reporting without prior agreement and an explicit
privacy/product decision.

## Make a contribution

1. Branch from `main` and make one focused change.
2. Follow the [TimeBeacon coding standard](doc/coding-style/README.md).
3. Add or update deterministic tests for changed behavior and bug fixes.
4. Update relevant specifications and documentation when behavior or acceptance criteria change.
5. Add notable changes under `Unreleased` in `CHANGELOG.md`.
6. Run the required checks below.
7. Check that the branch contains no passwords, API keys, tokens, certificates, or other secrets.
8. Open a pull request and fully complete the pull request template. Link the issue when one exists
   and clearly explain the purpose, implementation, test evidence, risks, and limitations.

## Tests must pass

Passing tests are a strict requirement. Do not open a pull request with failing tests. Contributors
are responsible for fixing tests affected by their changes and for adding tests that protect new
behavior.

Run focused checks while developing, then run:

```text
dotnet build src/TimeWidget.App/TimeWidget.App.csproj --configuration Release
dotnet test tests/TimeWidget.Core.Tests/TimeWidget.Core.Tests.csproj --configuration Release
dotnet format TimeWidget.slnx --no-restore --verify-no-changes
```

The WPF application cannot run on macOS or Linux. Cross-compilation and platform-neutral tests do
not replace Windows validation for UI, window behavior, power and battery events, session changes,
startup, installation, updates, or accessibility. State exactly what you tested; do not check a
box for a command or manual check that did not run. A passing Windows CI run is required before
merge. The Gitleaks secret-scanning job must also pass. If Gitleaks reports a real secret, revoke or
rotate it immediately; removing it from the latest commit does not remove it from Git history.

## Pull request expectations

A pull request should be small enough to review and should:

- link the issue it resolves, or state that no issue exists;
- explain the problem, purpose, and user-visible result;
- describe how the change was tested and on which operating system;
- include screenshots or recordings for visible UI changes;
- call out data migrations, privacy or security impact, accessibility impact, and known risks; and
- contain no secrets, generated build artifacts, or unrelated cleanup.

When the pull request is complete and ready for CODEOWNERS review, mark it ready for review in
GitHub and apply the `Ready for Review` label.

Maintainers may close a pull request that ignores the template, has failing tests, or conflicts
with TimeBeacon's product, privacy, accessibility, or architecture requirements.
