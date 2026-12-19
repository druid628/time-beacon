# TimeBeacon coding standard

This standard applies to C#, XAML, tests, and supporting files in TimeBeacon. It adapts the useful
parts of the BondForge C# standard to this repository's smaller WPF architecture, MSTest suite,
privacy boundary, and child-centered product requirements.

Read [C# and XAML style](csharp.md) before changing code. Repository instructions, specifications,
and tool configuration take precedence over this guide if they conflict.

The words **MUST** and **MUST NOT** describe requirements. **SHOULD** is the normal choice; a pull
request may deviate when it explains a concrete reason. **MAY** identifies an allowed option.

## Automated formatting

The .NET SDK includes `dotnet format`, which fills the same role as tools such as `php-cs-fixer`.
It formats code and applies supported `.editorconfig`, compiler, and analyzer rules. Before opening
a pull request, run:

```text
dotnet format TimeWidget.slnx --no-restore
```

The non-modifying verification used for final checks is:

```text
dotnet format TimeWidget.slnx --no-restore --verify-no-changes
```

Formatting cannot enforce architecture, privacy, accessibility, naming quality, or test coverage.
Those remain review requirements described in [C# and XAML style](csharp.md).
