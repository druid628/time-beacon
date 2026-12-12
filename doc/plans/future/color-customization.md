# Future Plan: Color Customization

**Status:** Future consideration  
**Created:** December 12, 2026  
**Depends on:** Stable v1 widget, settings, and Windows accessibility validation

## Purpose

Let the child make the widget feel like their own by choosing colors, while preserving readability, calm presentation, and compatibility with Windows accessibility settings.

This feature should favor a small set of understandable choices over a complicated design editor. The child is the primary user: customization should be enjoyable, reversible, and difficult to configure into an unreadable state.

## Proposed experience

Add a **Colors** section under Settings → Appearance with two levels of customization.

### Color themes

Present six to eight curated theme cards first. Each card shows a miniature, realistic preview of the widget rather than a color swatch alone.

Initial theme candidates:

- **Calm blue** — the current default
- **Forest** — soft green with a warm neutral surface
- **Lavender** — muted purple with a cool neutral surface
- **Ocean** — teal and deep blue
- **Sunset** — restrained orange and plum
- **Monochrome** — neutral gray with minimal color
- **Windows light** — follows the Windows light appearance
- **Windows dark** — follows the Windows dark appearance

Theme names are descriptive and neutral. Do not label themes by gender, behavior, mood diagnosis, or performance.

Selecting a card updates an in-window preview immediately but does not change the real widget until **Save changes** is pressed. **Cancel** restores the previously saved appearance.

### Custom colors

An **Advanced: choose my colors** expander exposes three semantic choices:

1. **Background** — the widget surface
2. **Text** — primary content and large values
3. **Accent** — headings, focus indicators, and selected controls

Muted text, borders, hover states, and disabled states should be derived by the application rather than requiring the child to select every token individually.

Each color control provides:

- a visual color picker;
- an editable hexadecimal value for precise entry;
- a short label explaining where the color appears;
- keyboard operation and an accessible name/value; and
- **Reset this color**.

Provide **Restore default colors** for the entire appearance section. The action should update the preview immediately and remain reversible with **Cancel** until settings are saved.

## Safety and accessibility guardrails

### Contrast validation

The application must calculate contrast while editing:

- Normal text must reach at least **4.5:1** against its background.
- Large text and meaningful UI graphics must reach at least **3:1**.
- Focus indicators must reach at least **3:1** against adjacent colors.

If a choice fails:

1. Keep showing the selected color in the editor so the result is understandable.
2. Mark the specific pairing with text such as **Text is difficult to read on this background**.
3. Offer **Use nearest readable color**, showing the proposed correction.
4. Disable **Save changes** until all required pairings pass.

Do not communicate failure through red color alone. Include an icon, text, and a programmatically associated error.

### Windows High Contrast

When Windows High Contrast is active:

- ignore custom widget colors temporarily;
- use system color resources;
- keep the saved custom theme unchanged; and
- restore it automatically after High Contrast is turned off.

The settings preview must explain **Windows High Contrast is currently controlling these colors** rather than appearing broken or silently overriding the user.

### Color-independent meaning

Battery state, charging state, timer state, errors, and expired-time messaging must continue to use text and/or icons. Custom colors must never become the only signal.

### Sensory comfort

- No flashing, cycling, animated gradients, or automatic hue changes.
- No saturated full-window warning background when the timer expires.
- Preserve reduced-motion behavior.
- Prefer solid surfaces; gradients, if added later, require a separate design and accessibility review.

## Settings and data model

Extend the settings schema with semantic appearance values rather than control-specific colors:

```json
{
  "theme": "Custom",
  "colorThemeId": null,
  "customColors": {
    "surface": "#FFF7F4EE",
    "content": "#FF202124",
    "accent": "#FF315B7D"
  }
}
```

Requirements:

- Store colors as eight-digit ARGB hexadecimal strings.
- Require an opaque surface; transparency is out of scope for the first color-customization release.
- Validate persisted colors on load as well as during editing.
- If settings are corrupt or fail contrast validation after an upgrade, fall back to the default theme and preserve the invalid values in the settings backup for diagnosis.
- Migrate existing `System`, `Light`, and `Dark` settings without changing their appearance.
- Keep appearance settings separate from daily history so deleting history never resets colors.

## Technical approach

### Semantic color tokens

Continue using WPF dynamic resources and expand the token set only where necessary:

```text
SurfaceBrush
ContentBrush
MutedContentBrush
AccentBrush
BorderBrush
FocusBrush
ControlSurfaceBrush
ControlHoverBrush
```

Generate derived tokens from the three user-selected colors using deterministic HSL/OKLCH adjustments, then validate the final rendered pairings. Do not scatter raw user colors through individual controls.

### Services

Introduce small, testable components:

- `ColorThemeCatalog` — immutable curated theme definitions
- `ColorContrastValidator` — WCAG contrast calculations and pairing results
- `DerivedColorPalette` — generates secondary semantic tokens
- `AppearanceManager` — applies a validated palette to WPF resources
- `SystemContrastMonitor` — observes Windows High Contrast changes

Keep color math platform-neutral so it can be unit tested without WPF. `AppearanceManager` and the Windows monitor remain in the app project.

### Preview

Build the preview from the same semantic resources and representative components used by the widget. It should include:

- primary time value;
- muted label;
- battery text and icon;
- timer value;
- a button and visible keyboard-focus state; and
- a small expired-timer sample.

The preview is illustrative and does not run live timers.

## Performance requirements

- Perform color derivation and contrast validation only when a color changes, settings open, or the system accessibility theme changes.
- Do not add polling.
- Applying a theme should complete within 100 ms on a supported laptop.
- Cache immutable curated palettes.
- Theme changes must not increase the widget's steady-state CPU usage.

## Acceptance criteria

1. The user can select a curated theme, preview it, save it, and see the widget update immediately.
2. Canceling Settings leaves the previously saved widget colors unchanged.
3. The user can choose background, text, and accent colors through keyboard-accessible controls.
4. Unreadable color combinations cannot be saved, and the editor explains which pairing failed and offers a readable correction.
5. All generated normal-text, large-text, UI-component, and focus-indicator pairings meet the specified contrast ratios.
6. **Restore default colors** is previewed before save and is reversible with Cancel.
7. Custom colors persist across restart, application upgrade, and monitor changes.
8. Deleting screen-time history does not alter appearance settings.
9. Windows High Contrast temporarily replaces custom colors with system colors and restores them afterward.
10. Battery, timer, and error meaning remains understandable without perceiving color.
11. Existing Light, Dark, and Follow Windows users retain their current appearance after schema migration.
12. Corrupt or invalid stored colors fall back safely without preventing application startup.
13. Theme selection and custom editing work at 200% text scaling and with Narrator or NVDA.
14. Applying or previewing colors does not introduce continuous CPU, disk, or network activity.

## Testing strategy

### Unit tests

- Known WCAG contrast examples and boundary ratios.
- ARGB parsing, normalization, invalid input, and opacity enforcement.
- Derived-palette determinism and contrast compliance.
- Migration from the existing appearance schema.
- Invalid persisted palette fallback.
- Curated theme validation as a data-driven test so no inaccessible theme can ship.

### Windows integration and accessibility tests

- Live widget update after Save and no update after Cancel.
- Light/dark Windows theme transitions for system-following themes.
- High Contrast activation while Settings is open and while the widget is running.
- Keyboard navigation and focus visibility throughout the color editor.
- Narrator/NVDA announcements for picker values, errors, suggested corrections, and preview status.
- 100%, 150%, 200%, and custom display/text scaling.
- Color-vision simulation review to confirm state is not encoded solely by hue.

## Delivery phases

1. **Color foundation:** platform-neutral color model, contrast validator, derived palette, and tests.
2. **Curated themes:** theme catalog, theme-card UI, live preview, persistence, and migration.
3. **Custom editor:** accessible pickers, hexadecimal entry, validation, suggestions, and reset behavior.
4. **System integration:** High Contrast monitoring and Follow Windows interactions.
5. **Validation:** accessibility testing, performance measurement, upgrade testing, and Windows hardware review.

## Open decisions

- Whether custom colors should be freely editable by the child or optionally locked with other parent-level settings.
- Which six to eight curated themes should ship after testing them with the child.
- Whether to support importing/exporting a theme in a later release. This should remain local and must not introduce accounts or telemetry.
- Whether an optional one-time timer sound should share an appearance/theme concept; it should remain a separate setting even if added.

## Explicitly out of scope

- Animated, flashing, or time-changing themes.
- Background images, remote theme downloads, or a theme marketplace.
- Transparent or acrylic widget surfaces in the first release.
- Custom colors for the Windows security screen or other applications.
- Using color to score, reward, shame, or compare screen-time behavior.

