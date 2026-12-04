# Style Guide

## Card Shimmer Border Effect

A hover-triggered "light sweep" animation applied to card borders, giving the
appearance of light traveling around the edges. Implemented in pure CSS (no JS)
using a dual-layer `background` trick, and automatically follows the active
MudBlazor theme's `Primary` palette color (light/dark mode aware).

**Status:** Implemented on `.module-card` (dashboard module cards). Not yet
rolled out to other cards (`CertificateCard`, `NotificationCard`, etc.) —
candidate for a future pass if we like how it reads across the app.

### Where it lives

- `frontend/BusinessAsUsual.Web/wwwroot/css/pages/Dashboard.css` — `.module-card`
  rule + `@keyframes shimmer-sweep`.
- `frontend/BusinessAsUsual.Web/Pages/Dashboard.razor` — cards use
  `Class="pa-4 module-card"` on the `MudPaper`.

### How it works

1. The card gets a `1px solid transparent` border.
2. `background` is a two-layer shorthand:
   - Layer 1 (`padding-box`): solid card surface color, clipped to *inside*
     the border — this is the real card background.
   - Layer 2 (`border-box`): an oversized diagonal `linear-gradient` with a
     bright band in the middle, clipped to the border ring only.
3. `background-size: 100% 100%, 300% 300%` gives the gradient layer room to
   slide without the bright band disappearing off-canvas mid-sweep.
4. On `:hover`, an `animation` slides the gradient layer's
   `background-position`, sweeping the bright band across the border.

### Theme color integration

The bright band uses `rgba(var(--mud-palette-primary-rgb), alpha)` instead of
a hardcoded color. MudBlazor auto-generates `--mud-palette-primary-rgb` (and
equivalents for `secondary`, etc.) and updates it automatically when switching
between `PaletteLight` / `PaletteDark` (see `Themes/BusinessTheme.cs`), so the
shimmer color stays theme-correct with zero extra code.

### Reference implementation

```css
.module-card {
    position: relative;
    padding: 24px;
    border-radius: 12px;
    cursor: pointer;
    transition: transform 0.15s ease, box-shadow 0.15s ease;
    display: flex;
    flex-direction: column;
    gap: 8px;

    border: 1px solid transparent;
    background:
        linear-gradient(var(--mud-palette-surface, #fff), var(--mud-palette-surface, #fff)) padding-box,
        linear-gradient(
            115deg,
            transparent 20%,
            rgba(var(--mud-palette-primary-rgb), 0.15) 35%,
            rgba(var(--mud-palette-primary-rgb), 0.9) 50%,
            rgba(var(--mud-palette-primary-rgb), 0.15) 65%,
            transparent 80%
        ) border-box;
    background-size: 100% 100%, 300% 300%;
    background-position: 0 0, 200% 0;
}

    .module-card:hover {
        transform: translateY(-4px);
        box-shadow: 0 8px 24px rgba(0,0,0,0.15);
        animation: shimmer-sweep 1.4s ease-in-out;
    }

@keyframes shimmer-sweep {
    to {
        background-position: 0 0, -100% 0;
    }
}
```

### Tuning knobs

| Knob | Where | Effect |
|---|---|---|
| `1.4s ease-in-out` (animation duration) | `.module-card:hover` | Sweep speed. Slower (2–2.5s) reads as more "premium"; faster feels like a loading spinner. |
| `115deg` (gradient angle) | gradient in `background` | Direction the light sweeps from/to. Try `45deg`/`135deg` for different corner starting points. |
| `0.9` alpha (middle stop) | gradient color stops | Brightness/intensity of the highlight band. |
| `--mud-palette-primary-rgb` | gradient color stops | Swap to `--mud-palette-secondary-rgb` (or another palette slot) for a different accent color. |
| `infinite` (not currently set) | `animation` shorthand | Add to loop the sweep continuously while hovered instead of a single pass. |

### Known limitations

- Relies on `--mud-palette-primary-rgb` being emitted by the installed
  MudBlazor version. If the shimmer stops rendering after a MudBlazor
  upgrade/downgrade, check that this CSS variable still exists; fall back to
  a hardcoded `rgba(255, 136, 0, alpha)` if not.
- Border-box background clipping respects `border-radius` automatically, so
  rounded corners "just work" — no extra masking needed.
