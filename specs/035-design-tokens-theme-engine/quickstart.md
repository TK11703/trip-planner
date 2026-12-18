# Validation Guide: Design Tokens and Theme Engine

**Feature**: `035-design-tokens-theme-engine`

## Automated

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Web.Tests       # token literals, contrast, doc sync, selector, mode names
dotnet test tests/TripPlanner.Database.Tests  # 029 migration (requires Docker for Testcontainers)
dotnet test tests/TripPlanner.Api.Tests       # PUT/GET system
dotnet test tests/TripPlanner.E2E.Tests       # system-mode flow, persistence, both color schemes
```

## Manual (about 10 minutes)

1. **System follows device**: clear cookies; set the OS/browser to dark; open `/`; the page is dark from first paint. Switch the OS to light; the page switches without reload. The theme control shows System selected.
2. **Manual override**: choose Light on a dark device; reload and navigate three pages; stay light. Choose System; follows device again.
3. **Account sync**: sign in, choose Dark; sign in on a second browser profile; it opens dark. Choose System on one; the other follows the device after reload.
4. **Save failure**: stop the API; choose Dark; the page goes dark and a status message reports the account save failed.
5. **Re-tune**: change `--tp-primary` Day value in `tokens.css`; reload; every primary button, link, and active mark changes in light mode only. Revert.
6. **Contrast guard**: lower `--tp-muted` Day toward `#999999`; run `dotnet test tests/TripPlanner.Web.Tests --filter PaletteContrast`; it fails naming the pair. Revert.
7. **Forced colors**: enable Windows high contrast; text, borders, and focus remain visible.
8. **Literal scan**: `dotnet test --filter NoRawColorLiterals` passes.

## Before/after record

Fill after T036: hex literals (166 → 0 outside tokens), rgba (44 → 0), `!important` (24 → target 0), starter stylesheets (1 → 0).
