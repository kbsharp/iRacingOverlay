# iRacing Overlay

**A race engineer for iRacing, not another dashboard.**

A lightweight, always-on-top telemetry overlay that has already made the
decisions for you. No column pickers, no layout editor, no setup evening — six
widgets that are right by default, plus a strategy layer that answers the
questions the sim won't: *where do my stops fall, is this stint still worth
staying out on, what does a stop cost me — and what would it cost the car I'm
covering?*

Everything on screen is either published by the sim, measured live from the
field, or arithmetic over those — and where the inputs aren't there, a readout
says so rather than guessing.

> **Working name.** The product needs a real one before it can be anything more
> than a tool for friends; see [docs/PRODUCT.md](docs/PRODUCT.md#naming).

## The widgets

**Standings** — the full, class-grouped field. Colour-tinted class banners with
a solid name-plate and **Strength of Field**, then each car by class position
with a **position-change arrow** (▲2 / ▼1 against where it started), car
number, driver, licence and iRating badges, an optional manufacturer badge,
interval to the car ahead, gap to the class leader, best lap (session-fastest in
purple) and last-lap delta. A car in the lane takes a `PIT` badge in place of
its interval. Up to a full 40-car multiclass grid, all from the sim's real
timing.

**Relative** — the flagship glance. The three cars ahead and behind you on
track with live time deltas, each row carrying its class's actual colour from
the sim; lapping cars red, lapped cars blue, pitting cars flagged, your own row
lit in warm amber. A session strip on top shows time or laps remaining, the lap
counter, a flag chip when one is flying, brake bias, track and air temps, a
wetness badge, and your incidents against the session's limit. In multiclass
racing a **traffic forecast** names where faster traffic reaches you — *"GTP #7
reaches you next lap, sector 3"*. In the closing laps it also projects **where
you finish** — *"at the flag P4, ▼1 from here, over 6 laps at current pace"* —
by running every in-class rival's measured closing rate out to the flag.

**Fuel** — a strategy calculator, not a burn readout. Level, laps in tank and a
tank gauge; average and last-lap burn; fuel to finish, the margin you'll finish
with, litres to add at the next stop (capped at a tankful, with `+1 stop` when
more follow) and a save-per-lap target. It names the **laps the stop can be
taken on** — *"pit window L16 – L24, opens in 3"* — the earliest lap one fill
still reaches the finish from, and the last lap the tank can complete. For an
endurance stint it lays out **where the rest of the stops fall** — *"stops:
L24 · 65L, L49 · 65L, L74 · 16L"* — and says **which way this stint is going**
— *"+0.18s/lap, worth ~18 laps"* — off your own lap times, with the sample it
used printed underneath.

In a race it projects **where a stop would put you back on track** — *"if you
pit now: P12 ▼6, 19.4s behind #63, 33.9s clear of #33"* — using a pit-lane cost
it learns by watching the whole field stop, and it shows that cost so you can
see what the answer assumed. Then the same arithmetic pointed at the people
you're racing: **what a stop would cost them** — *"if #56 pits now, 29s behind
you"* — which is what decides whether the car you're covering can undercut you
at all. And when a **full-course caution** comes out it prices the stop the
whole race is about to make — *"pit under yellow: 11s, saves 18s · vs 29s
green"* — both halves measured off the field, so the saving between them is
measured too. When the tank won't reach the finish it prices every way out —
*"saving costs 7.1s, vs 29s to pit; 0.5s/lap slower for 14 laps · splash ~24s"*
— learning what saving costs *you* from your own laps. Along the bottom, the
**loaded setup file**, with the panel pulsing for the first minute of Qualifying
or Race to catch the classic "raced on the qualifying setup" mistake.

**Radar** — an LMU-style top-down proximity radar. Nearby cars at their real
positions relative to you, *angled to match the track* through corners. It
hides itself when nobody's near and reappears the moment a car comes into
range. iRacing exposes no position for other cars, so the radar learns the
track's shape from your own driving over the first lap; until then it falls
back to the sim's coarse left/right spotter signal. **Being purely visual, it
is a spotter for drivers who can't use the audio ones.**

**Track map** — the circuit from above with the whole field on it: where the
pack has strung out, which way a rival went, how much clear track is ahead. It
needs **no track database** — like the radar it learns the shape from your own
driving, so it's never missing a circuit and never stale after a resurface.
*(Off by default; one tray click away.)*

**Delta** — how far up or down the lap you're on is against your session best,
as a signed number and a bar growing from the centre. It uses iRacing's own
delta rather than a second opinion, but adds the part the sim doesn't: it
**holds the finished lap's number for five seconds at the line**, where the sim
resets it to zero just as it becomes worth reading. *(Off by default.)*

Plus a **colour-blind palette** — one opt-in preset, guaranteed by a tested
invariant rather than by eye, that keeps every meaning-carrying colour apart
under red-green colour vision deficiency. No mainstream overlay ships one.

## Install

No .NET, Visual Studio, or iRacing SDK needed — just Windows and iRacing. The
installer bundles everything else.

1. Open the [**Releases**](../../releases) page and download **`Setup.exe`**
   from the latest release.
2. Run it. Windows SmartScreen will flag an **"unknown publisher"** — the build
   isn't code-signed yet ([signing is the top roadmap
   item](docs/ROADMAP.md#11-sign-the-installer--p0-blocks-everything-commercial)).
   Click **More info → Run anyway**.
3. It installs per-user to `%LocalAppData%\IRacingOverlay`, adds a Start-menu
   shortcut, and launches automatically.

**Updates are automatic.** On launch the app quietly checks GitHub for a newer
release and downloads it in the background. When one is ready, the tray icon
shows a **"Restart to install update"** item — it never restarts mid-session on
its own, so you install it between races on your own schedule. You can also
trigger a check anytime from the tray's **Check for updates**.

## Using it

- **The first time you sit in the car**, a card appears in the middle of the
  screen naming the panels that are up and pointing at the tray icon. Press
  *Got it* and it's gone for good — it never appears once you're out on track,
  and never comes back at a pit stop.
- **Control the app from the system tray icon**, not the terminal: tick or
  untick each widget, set the **UI scale** (80–200%, every widget together),
  choose a **refresh rate**, open **Settings…**, or Exit. Windows hides new tray
  icons behind the taskbar's **`^`** overflow arrow the first time — click it to
  find the icon, and drag it onto the taskbar to pin it.
- **Drag each widget** anywhere with the left mouse button. **Resize one by
  hovering it and dragging the grip at its bottom-right corner** — the grip
  appears only while the mouse is over the widget, so nothing sits on screen
  while you're driving. Widgets scale rather than reflow, so a resized panel
  keeps its layout.
- **Bind a hotkey to show and hide the overlay** in Settings → Hotkeys — the one
  thing here you'll want to do without taking your hands off the wheel. One for
  all the overlays at once, or one per widget; click the key box and press the
  combination you want. It needs Ctrl, Alt or Win in it, and nothing is bound
  until you bind it, because these work everywhere in Windows and shouldn't take
  a key combination off you without being asked. Hiding lasts until you press the
  key again — it isn't remembered across a restart. Keyboard only for now: a
  wheel button doesn't reach Windows as a keystroke.
- **Positions, sizes and the UI scale are remembered between runs** (in
  `%LocalAppData%\IRacingOverlay\settings.json`). A layout saved on a monitor
  you've since unplugged falls back to the default rather than opening
  off-screen. Settings → General has a **Reset widget positions and sizes**
  button.
- **Settings…** opens a normal window with everything that doesn't fit in a
  menu: per-widget scale and click-through, units (litres/gallons, °C/°F), the
  colour-blind palette, the tuning numbers (fuel safety margin, setup flash
  duration, radar range, how many cars each list shows), the hotkeys above, and
  start-with-Windows.
  There's no OK/Apply — changes apply as you make them, so you can watch the
  overlay react.
- **Click-through** makes a widget ignore the mouse so clicks reach the sim. A
  click-through widget can't be dragged or resized, so switch it back off in
  Settings if you need to move it.
- Closing a widget window just **hides** it — use the tray icon to bring it
  back. The tray's **Exit** is what actually quits the app.
- iRacing must run in **windowed or borderless** mode; overlays are not visible
  over exclusive fullscreen.
- If no data appears while driving, check that `irsdkEnableMem=1` is set in
  iRacing's `app.ini` (it is by default).

## Documentation

| | |
|---|---|
| [docs/ROADMAP.md](docs/ROADMAP.md) | What gets built next and why — five phases toward a paid 1.0 |
| [docs/PRODUCT.md](docs/PRODUCT.md) | Who it's for, the market, pricing, trust, and what has to be true first |
| [docs/FEATURES.md](docs/FEATURES.md) | Exactly what's implemented — every field, calculation and known limitation |
| [docs/STYLE.md](docs/STYLE.md) | The visual language: material, colour system, typography, and the next pass |
| [docs/DECISIONS.md](docs/DECISIONS.md) | Why the product is shaped this way — including what was built and then deleted |
| [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) | Setup, commands, debugging, releasing, and how to add a widget |
| [docs/AUDIT-2026-07.md](docs/AUDIT-2026-07.md) | The July 2026 deep-dive audit — a dated snapshot, kept as evidence |

## Build and run from source

For development. End users should use the [installer](#install) instead. The
fastest path — one command, and the app keeps running after the terminal
closes:

```powershell
.\scripts\run-demo.ps1
```

```powershell
.\scripts\run-live.ps1
```

To build and test:

```powershell
.\scripts\build.ps1
```

```powershell
.\scripts\test.ps1
```

To see the widgets without a screen — every widget rendered offscreen to
`out\*.png`:

```powershell
.\scripts\render.ps1
```

Prefer the scripts over raw `dotnet` commands: they locate the SDK themselves
(it may be a per-user install that isn't on PATH) and stop a running overlay
that would lock the output DLLs.

**Demo mode** also opens a dev control panel: add or remove cars up to a full
40-car grid, switch race preset (IMSA multiclass, GT3, Porsche Cup, MX-5),
drain fuel, cycle wetness, add an incident, cycle the raised flag, toggle the
player into the pits, cycle sessions, cycle the radar's spotter states — all
live, no rebuild.

### Prerequisites

- **To use it:** Windows 10/11 and iRacing — nothing else.
- **To build:** additionally the
  [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) —
  `winget install Microsoft.DotNet.SDK.8`.

There is **no separate iRacing SDK to install**: telemetry is read from the
sim's shared memory via the
[IRSDKSharper](https://github.com/mherbold/IRSDKSharper) NuGet package, restored
automatically on first build.

## Architecture

Clean-architecture-lite; dependencies point inward (App → Infrastructure →
Core):

| Project | Role |
|---|---|
| `src/IRacingOverlay.Core` | Domain: every calculator, telemetry contracts, formatting, settings model, theme maths. No UI or SDK dependencies. |
| `src/IRacingOverlay.Infrastructure` | `ITelemetrySource` adapters: IRSDKSharper (live) and a simulated source (demo). |
| `src/IRacingOverlay.App` | WPF presentation: overlay windows, view models, composition root, tray icon. |
| `tests/IRacingOverlay.Core.Tests` | 761 xUnit tests for the domain layer. |

All widget maths live in `Core` and are unit-tested; the app is a thin shell
over it. See [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) for the full rundown and
the pattern for adding a widget.

## Privacy

The app makes exactly two kinds of network request: a GitHub release check for
updates, and nothing else. It sends no telemetry, has no account, and stores one
JSON file on your machine.

## Credits

Manufacturer badge marks come from [Simple Icons](https://simpleicons.org),
released under CC0. The logos themselves remain the respective manufacturers'
trademarks and are used here only to identify the car a driver is in.

Not affiliated with iRacing.com Motorsport Simulations, LLC.
</content>
</invoke>
