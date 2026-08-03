# iRacing Overlay — working guide

Lightweight, always-on-top WPF telemetry overlay for iRacing — **a race
engineer, not a dashboard**. Zero-config and opinionated: the default *is* the
product, and the differentiator is the strategy layer (pit-exit projection,
push-or-save, multiclass traffic forecast) that no other overlay draws. Heading
for a paid 1.0; see [docs/PRODUCT.md](docs/PRODUCT.md).

Six widgets: **standings** (full class-grouped field), **relative** (compact
glance widget, with the traffic forecast strip), **fuel** (strategy calculator,
plus the setup reminder that flashes for the first minute of Qualify/Race),
**radar** (blind-spot proximity, built on iRacing's own CarLeftRight signal plus
a track shape learned from your own driving), **track map** (no track database)
and **delta**. The last two ship off by default.

A one-time **welcome card** greets a new user in the pits and is never seen
again — it may only appear before the driver first leaves the pit lane, so it
can't land over a mid-race stop.

The theme is near-opaque with a top-lit panel material, soft 6px corners and a
warm glow on your own row; a tray-menu UI-scale control sizes every widget
together, and each widget has a corner resize grip. An opt-in colour-blind
palette re-points the meaning-hues under a tested CVD invariant. A system tray
icon controls the app; demo mode also shows a dev control panel. **Global
hotkeys** (opt-in, keyboard, `RegisterHotKey`) show and hide the overlay from
the car — momentary, never persisted.

## The docs, and which one to touch

- [README](README.md) — the pitch, install, usage.
- [docs/FEATURES.md](docs/FEATURES.md) — what the code does **now**.
- [docs/ROADMAP.md](docs/ROADMAP.md) — what's next, in phases. Delete an entry
  when it ships; don't keep a "done" pile.
- [docs/DECISIONS.md](docs/DECISIONS.md) — **why** the product is shaped this
  way, including what was built and then deleted. Shipped reasoning lands here.
- [docs/STYLE.md](docs/STYLE.md) — the visual language and the queued moves.
- [docs/PRODUCT.md](docs/PRODUCT.md) — audience, market, pricing, trust.
- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) — the dev workflow.
- [docs/AUDIT-2026-07.md](docs/AUDIT-2026-07.md) — a dated snapshot. Don't edit
  it; write a new dated audit instead.

## Build & run

Use the scripts — they locate the SDK themselves (it may be a per-user install
that isn't on PATH) and stop a running overlay that would lock the output DLLs:

```powershell
.\scripts\build.ps1
.\scripts\test.ps1                  # -Filter FuelCalculatorTests to narrow
.\scripts\run-demo.ps1              # detached launch, no iRacing needed
.\scripts\render.ps1                # every widget -> out\*.png, then look at them
.\scripts\soak-demo.ps1             # threaded soak of the demo source's timer/locks
```

Don't hand-write `$env:PATH` fix-ups in commands or docs — `scripts/_common.ps1`
owns that, in one place.

## Definition of done — every change

- **Build clean.** `TreatWarningsAsErrors` is on; a warning is a failure. Never leave
  the tree in a state that doesn't build or has failing tests.
- **Tests.** Any logic in `Core` gets xUnit coverage. Bug fixes get a regression test.
  UI/SDK glue is exempt — that's why the logic lives in `Core` (see below).
- **Docs.** See the doc map above for which file. In short: FEATURES.md in the
  *same commit* as anything that invalidates it (it must stay accurate, not
  aspirational); the shipped ROADMAP entry deleted and its surviving reasoning
  moved to DECISIONS.md; STYLE.md for any visual change. Don't restate the same
  thing in two docs — cross-link instead. That duplication is what made the
  previous roadmap drift.
- **Commit** in feature-sized chunks, conventional-commit style
  (`feat(core):`, `fix(app):`, `docs:`), each commit building green. **Always
  commit finished changes** without waiting to be asked — this is standing
  authorization, so don't stop to request it (branch first if on `main`).
- **After creating a PR, switch back to `main` immediately** (`git checkout main`)
  so the working tree is never left parked on a just-published feature branch.

## Architecture

Clean-architecture-lite; dependencies point inward, `App → Infrastructure → Core`.

- **`Core`** — pure domain: fuel/relative calculators, telemetry & session contracts,
  formatting. No UI, no SDK, no `-windows` TFM. This is the tested layer.
- **`Infrastructure`** — `ITelemetrySource` adapters: IRSDKSharper (live) and the
  simulated `--demo` source. Reuse buffers for the `CarIdx*` arrays; no per-frame allocs.
- **`App`** — WPF windows + view models + the composition root in `App.xaml.cs`
  (manual DI; swap in a container only when wiring outgrows it). Also has
  `UseWindowsForms` on (for the tray icon) alongside `UseWPF` — any type name that
  exists in both `System.Windows.*` and `System.Drawing`/`System.Windows.Forms`
  (seen so far: `Application`, `Color`, `Brush`) is ambiguous under the two SDKs'
  global usings. Fully qualify it, or add an explicit `using X = System.Windows.
  Media.X;` alias at the top of the file if it's used more than once or twice.

## Patterns to keep

- **New widget = Core calculator (pure, tested) + view model + window.** Keep the maths
  out of the view model; the app stays a thin shell over `Core`.
- Telemetry events arrive on **background threads**; marshal to the UI thread in the
  composition root before touching a view model.
- List widgets update **row slots in place**, not by rebuilding the collection, so
  ordering swaps don't flicker. The relative uses fixed slots; the standings uses a flat
  `ObservableCollection` (headers interleaved with rows) that only changes length when the
  field size does. Follow one of these for any new list.
- Prefer **time-based** reasoning over lap-count differences for gaps/laps-down. A raw
  completed-lap difference flickers to "+1L" for a car only tenths behind whenever the
  leader crosses the line; the standings derives laps-down from the time gap versus the
  class leader's best lap instead. (Found via a scratchpad dump harness — when a
  demo/live value looks wrong, instrument it rather than reason about it.)
- SDK vars missing on older sim builds must **degrade gracefully** (see the
  `GetIntOrDefault`/`GetFloatOrDefault` helpers), never throw.
- Format numbers with `InvariantCulture`; shared display logic goes in `Core/Formatting`.
- **Flashing/pulsing UI** (e.g. the setup reminder): a `Storyboard` inside a `Style`'s
  `DataTrigger.EnterActions` can't use `Storyboard.TargetName` to reach a sibling-named
  brush - `Style` triggers only have access to the element the style is attached to. Give
  that element its own local (non-shared, non-`StaticResource`) brush and target it via a
  property path instead, e.g. `Storyboard.TargetProperty="(Border.Background).
  (SolidColorBrush.Color)"`.
- A widget window closing must **hide, not exit the app** — subscribe
  `Closing += HideInsteadOfClose` in `App.xaml.cs` and add the window to
  `TrayIconService` (see [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md)). Only
  `App.RequestExit()` should ever call `Shutdown()`.
- New demo-only controls go on `IDemoControls`, implemented by
  `SimulatedTelemetrySource` under its `_gate` lock (mutated from the UI thread,
  read from the background timer thread every tick). This file has no automated
  tests — a real `IndexOutOfRangeException` shipped here once — so **grid maths
  doesn't live in it**: `Core/Demo`'s `DemoFieldPlanner` (class split) and
  `DemoFieldBuilder` (identity, pace, start position, count clamp) are pure
  functions of `(preset, carCount)` and are tested. Put new layout logic there,
  not inline. The source keeps only the timer, locks and event plumbing — for
  changes to those run `.\scripts\soak-demo.ps1`, which hammers them from four
  threads and checks every snapshot. A tick failure is caught and reported via
  `ErrorOccurred` rather than killing the process (it runs on a thread-pool
  timer callback, where an unhandled exception is fatal). See
  [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md#dev-control-panel-demo-mode).
- **Prefer real sim data over invented colours/values when one exists.** The
  relative widget's class colouring uses iRacing's own `CarClassColor` rather
  than a made-up palette, and the license badge uses iRacing's actual
  license-class colours — both read as instantly familiar to anyone who's
  used the sim, which an invented scheme wouldn't. Check the SDK model
  (`IRacingSdkSessionInfo` via reflection, or the IRSDKSharper docs) before
  hardcoding a value that the sim might already provide.
- **Match the font's optical size to the text size.** Segoe UI Variable ships as
  three families - Small (<=11px), Text (12-28px), Display (>=29px) - exposed as the
  `FontSmall`/`FontText`/`FontDisplay` resources. Display at row size renders spindly
  and washed out; that (not the palette) was why the widgets read as "terminal text".
  Also: `AllowsTransparency="True"` disables ClearType, so overlay text gets greyscale
  AA and needs one weight step more than normal - `Bold` where you'd reach for
  `SemiBold`. WPF maps `SemiBold` and `DemiBold` to the same 600, so there is nothing
  between 600 and `Bold`. Numeric columns need `Typography.NumeralAlignment="Tabular"`
  or the digits jitter as they tick. See docs/FEATURES.md § Typography.
- Keep colour **purposeful, not decorative**: each hue should mean one thing
  (class, license tier, projected-iRating direction, lap status, "this is you").
  Don't reach for the same accent colour for everything — that's what made the
  first pass at the relative widget feel flat ("too much blue") before this
  rework. The corollary is that a hue must **earn** its meaning: the iRating
  badge was banded into four colours and they were removed again, because
  nothing in the sim colours iRating that way, so the bands had to be learned
  before they meant anything. A number that reads fine as a number doesn't need
  a palette.
- **Packaging is Velopack → GitHub Releases** (self-contained, no runtime install
  for users; CI in `.github/workflows/release.yml` fires on a `v*` git tag). The
  app owns its entry point (`App.Main`, which runs `VelopackApp.Build().Run()`
  before any UI) instead of the one WPF generates — hence the csproj's
  `<StartupObject>` and `App.xaml` demoted from `ApplicationDefinition` to `Page`.
  Don't re-add `StartupUri`, and keep the vpk CLI version pinned to the `Velopack`
  NuGet version. In-app auto-update (`Services/UpdateService.cs`) runs off this same
  public feed — background check/download, tray-driven restart, and it no-ops unless
  `UpdateManager.IsInstalled` (so `dotnet run`/demo is unaffected). See
  [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md#releasing).
- **The GitHub repo must stay public.** `UpdateService` reads the release feed
  with no token, so a private repo 404s and every installed copy silently believes
  it's up to date. This already cost three undeliverable releases.
- **One copy per flavour runs at a time** (`SingleInstanceGuard`, named mutex,
  claimed before any window exists). Installed and source builds use different
  mutex names *and* different settings files (`SettingsLocation`) — a dev run
  must never write over a layout arranged for real racing.
- **The app icon is generated, not hand-drawn**: `tools/MakeAppIcon.ps1` emits
  `Assets/app.ico`. Sizes ≤64px must stay classic DIB entries — `System.Drawing.Icon`
  (and therefore `NotifyIcon`) can't decode PNG-compressed ones.
- **Persisted settings** (window positions + UI scale) follow the same split:
  the pure model/serializer/validation (`Core.Settings` — `OverlaySettings`,
  `OverlaySettingsSerializer`, `LayoutGuard`) is tested; the file I/O + WPF wiring
  (`Services/SettingsService`, saved to `%LocalAppData%\IRacingOverlay\settings.json`
  so it survives updates) is untested glue. Restore is guarded by
  `LayoutGuard.IsOnScreen` so a layout saved on an unplugged monitor doesn't strand
  a widget off-screen; saves are debounced. Anything else worth remembering across
  runs belongs in `OverlaySettings`, not a new file.

## Behaviour

- Scope: minimal but extensible, heading for a paid 1.0. Proceed on reversible work
  without asking; stop for destructive or scope-changing decisions.
- **Three tests before any feature** ([ROADMAP](docs/ROADMAP.md#how-something-gets-on-this-list)):
  does it change a decision the driver makes in the car; is it in a unit the driver
  already has and can they tell when it's wrong; can it be measured rather than
  modelled. A toggle is a staging area for something fixable, never a way to keep
  something that doesn't work.
- I can't see the rendered WPF UI from a headless session — but `.\scripts\render.ps1`
  writes every widget to `out\*.png`, and I can look at those. **Do that on any styling
  change** rather than guessing; it's the highest-value habit in this repo. Screen-capturing
  the running app doesn't work — the widgets have no taskbar entry to target. See
  [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md#debugging). Where a render still can't settle it
  (motion, real track background, the graded radar glow, how it feels at racing speed), call
  it out for a human eye rather than claiming it looks right.
