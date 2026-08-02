# Roadmap

What gets built next, in what order, and the judgement behind each call.

This file is the **future only**. Once something ships, its entry is deleted
and the reasoning that survives goes to [DECISIONS.md](DECISIONS.md); what the
code does today is [FEATURES.md](FEATURES.md); the commercial frame the
ordering serves is [PRODUCT.md](PRODUCT.md); the visual work is
[STYLE.md](STYLE.md).

---

## How something gets on this list

Three tests. All three, or it isn't here.

> **1. Does it change a decision the driver makes in the car?**

If it doesn't, it's out, however good it looks on a feature grid. Heart-rate
monitors, G-force meters and boost boxes are decoration; a number that says
*pit now, not next lap* is the product.

> **2. Is it in a unit the driver already has, and can they tell when it's wrong?**

Not a rule against forecasts. "Closing 0.3s/lap, contact in 1 lap" is a
prediction and it's fine — seconds and laps are units every driver owns, and a
lap later you can see whether it was right. Same as "60% chance of rain":
legibly uncertain, in units you understand, checkable after the fact. What
fails is a number you must be *taught* before it says anything (`49 CPI`), or
one measured against a baseline only this app can see. **Uncertainty is fine;
illegibility isn't.**

> **3. Can it be measured, or is it a model wearing a number's clothes?**

Every figure on screen traces to something the sim published, something we
measured off the field or the driver's own laps, or arithmetic over those — and
where the inputs aren't there, the readout says so instead of guessing. A
feature that needs an invented constant to work isn't ready; it's a research
item.

---

## Where this is going

**A race engineer for iRacing, sold once, that never asks you to configure it.**

The six widgets are close to finished. The thing that makes this a product
rather than a nicer irDashies is the **strategy layer** — the calls a race
engineer makes on the radio, drawn continuously, each one showing the
measurement it used so you can tell when it's wrong. Three of those calls exist
(pit-exit projection, push-or-save, traffic meeting point). The rest of the
engineer's job — *when* is the window, how long is the stint worth, where do
you actually finish, who jumps you if they stop — is Phase 2, and it's the
reason anyone pays.

Everything in Phase 1 exists so that Phase 2 can be sold to a stranger.
Everything after is the difference between a good tool and one people
recommend.

## The plan at a glance

| Phase | Goal | Shipping as |
|---|---|---|
| **1 — Make it a product** | A stranger can install and pay for this without an act of faith | `0.12` → `1.0` |
| **2 — Finish the race engineer** | The strategy layer answers the whole pit-stop question, not a third of it | `1.1` → `1.3` |
| **3 — Don't crash** | The two worst incident types get a visual warning | `1.4` |
| **4 — Racecraft** | Where you're losing the lap, in the sim's own sectors | `1.5` |
| **5 — After 1.0** | Weather trend, layout tooling, the long tail | — |

The **styling and colour track** runs alongside all of them; see
[the styling track](#the-styling-and-colour-track) and [STYLE.md](STYLE.md).

---

## Phase 1 — Make it a product

Nothing here is a widget. All of it is what stands between "an excellent,
principled overlay" and "a thing someone will pay for", and it is roughly in
priority order.

### 1.1 Sign the installer — **P0, blocks everything commercial**

SmartScreen's "unknown publisher" is a trust tax on every single download, and
the README currently instructs users to click through exactly the prompt that
protects them from malware. That advice cannot ship alongside a checkout page.

The blocker was always money rather than engineering; Azure Trusted Signing has
changed the arithmetic (~$10/mo *(verify)*, no hardware token, works in CI).
Options and costs are in [PRODUCT.md § Trust](PRODUCT.md#trust). Ship it, then
delete the "More info → Run anyway" paragraph from the README.

### 1.2 A name, a wordmark, a website

The product cannot be called "iRacing Overlay" and be charged for —
[PRODUCT.md § Naming](PRODUCT.md#naming) recommends **Pitwall** and lists the
checks. This blocks the certificate (which bakes in a publisher name), the
domain, the checkout and the licence key format, so it is second only to
deciding to do it at all.

Scope: name, one-page site with three screenshots and a changelog, a privacy
statement (three sentences — the app has nothing to disclose, which is the
point), and a `LICENSE` file, which the repo currently lacks entirely.

### 1.3 Licence key and trial — **S/M**

14-day full-feature trial, then a one-time key. Ed25519-signed key validated
offline against a public key compiled into the app; no account, no server, no
machine binding. The check belongs in `Core` (pure, tested: expiry maths,
signature verification, clock-rollback tolerance) with the storage and the
nag-free UI as glue, exactly like settings.

**The trial must never interrupt a session.** One card in the settings window,
one line in the tray menu, and nothing at all over the sim. A racing overlay
that pops a dialog at 200kph has failed at being a racing overlay.

### 1.4 First run — **S, outsized value**

Today the app appears and says nothing. For a product whose entire pitch is
"the decisions are already made", the first 30 seconds should say so: one
dismissible card, in the pits, naming the three default panels, pointing at the
tray icon (which Windows has hidden behind the `^` chevron), and saying that
the radar and the strategy strips appear on their own when they have something
to say. Never shown again.

This is also where "widgets that self-hide" stops reading as "widgets that are
broken", which is currently a real first-contact risk with the radar and all
three strategy strips.

### 1.5 Global hotkeys — **M**

Bind a key or a wheel button to show/hide all overlays, or one of them. Every
competitor has this and it is the one interaction that genuinely happens *while
driving* — the standings are wanted on a straight and in the way through a
chicane.

`RegisterHotKey` on a message-only window; the binding lives in
`OverlaySettings`; conflicts are reported rather than swallowed. Wheel buttons
arrive as joystick input rather than keystrokes, so either read them via the
sim's own `dc`/button telemetry where possible, or scope v1 to keyboard and say
so.

### 1.6 Per-session-type profiles — **M**

The practice layout genuinely isn't the race layout: practice wants the delta
bar and the track map, a race wants the relative and the strategy strips.
Extend the settings model with a session-type dimension (Practice / Qualify /
Race) over the existing per-widget maps, defaulting to "same as now" so nothing
changes for anyone who doesn't touch it.

This is the customization axis that fits the product — it removes a decision
rather than adding a control matrix. Column pickers remain out
([DECISIONS.md](DECISIONS.md#the-default-is-the-product--no-column-pickers-no-layout-editor)).

### 1.7 Retire both `EXPERIMENTAL` chips — **S, principled**

A paid 1.0 should not ship a settings window with two amber "this bit isn't
finished" labels. Rule 3 says a toggle is a staging area, so each one now gets
resolved:

- **Manufacturer badges.** The mark set is *not* actually incomplete — the four
  fallbacks (Dallara, Ligier, Radical, Ruf) are wordmark logos whose
  abbreviation is the intended final rendering, which the docs already say. So
  the honest options are: drop the EXPERIMENTAL tag and leave it opt-in on its
  merits, or delete it as an identification aid rather than a decision aid.
  **Recommendation: keep, untag, stay opt-in** — it costs nothing when off and
  it genuinely helps in GT3 fields. Decide with the relative-widget question
  under [Research first](#research-first).
- **Catch/defend pace trend.** Phase 2.4 gives its maths a legible home
  (projected finishing position). Once that lands, the row column either
  carries a unit (`-0.4s/lap`) and loses the tag, or it goes and the countdown
  alone stays. Either way the chip goes.

### 1.8 Diagnostics you can hand over — **S**

The app collects no telemetry on purpose, so support depends entirely on the
user being able to describe what happened. A *Copy diagnostics* button in
Settings → General that puts version, install kind, sim-connected state, which
SDK variables came back absent, the active track/car, and the tail of
`update.log` on the clipboard turns a three-day issue thread into one message.

---

## Phase 2 — Finish the race engineer

**This is the reason to pay.** Everything here is measured or published
arithmetic, all of it in laps and seconds, and none of it is drawn by any
overlay on the market.

### 2.1 Pit window — **the highest value-per-line item in the app. M**

```
PIT WINDOW    L18 – L24        open in 3
```

The fuel widget already knows how much to add. It has never said **when**.

- **Opens** at the earliest lap where one fill reaches the finish — i.e. where
  remaining laps × burn ≤ usable capacity. Stop before it and you've thrown a
  fill away.
- **Closes** at the last lap before the tank runs dry at current burn.
- **"open in 3"** counts down, and the panel says which side of the window you
  are on.

Every input already exists and is measured: rolling burn (`FuelCalculator`),
usable capacity (`SessionMetadata.TankCapacityLiters`), laps remaining
(`FuelStrategyCalculator.EstimateRaceLapsRemaining`). Degrades to nothing
without capacity, exactly as the tank gauge does. Multi-stop races get the
*next* window, with the existing `+1 stop` note carrying the rest.

RaceLab draws a pit-window bar; nobody draws one whose edges are computed from
your own measured burn *and* stated in laps you can act on.

### 2.2 Stint plan — **M**

The multi-stop count (`+2 stops`) says how many are left but not where they
fall. For an endurance stint the plan is the decision:

```
STOPS   L18 · 62L      L37 · 62L      L54 · 41L
```

Straight arithmetic on top of 2.1 — fill to capacity at each stop, last stop
takes only what's needed. Refuses when race length is unknown. This is what
turns the fuel widget from a calculator into the thing an endurance driver
leaves open all race.

### 2.3 Tyre degradation and the stint that's worth it — **M/L, the second moat item**

```
PACE   -0.04 s/lap        stint best ~14 laps
```

Lap time regressed against lap-in-stint, the same least-squares machinery as
`SaveCostTracker` and refused just as aggressively: minimum clean laps, outliers
past 105% of the stint best dropped, sign checked, no reading past the observed
stint length, nothing at all across a pit stop or a session change.

The decision it changes is real and currently unserved: whether to extend a
stint or take the stop. Where the fit is good *and* a learned pit loss exists,
the second half follows for free — the stint length beyond which the pace lost
exceeds the stop's cost, in the same seconds both are already priced in.

Nobody draws honest degradation. Most tools that try use a modelled tyre curve;
this one would use only your last dozen laps and say nothing when they don't
say anything.

### 2.4 Projected finishing position — **M**

```
AT THE FLAG    P8        ▲2 from here
```

The catch/defend maths was built, tested and then switched off because
`▲ 0.2` on a row means nothing without teaching. The maths was never the
problem. Aggregated, it produces a number that needs no teaching at all: apply
each nearby car's closing rate over the remaining laps and count who ends up
where.

Reuses `PaceTrendTracker` wholesale, states the assumption it makes (everyone
holds current pace, nobody stops), and self-suppresses when the rates aren't
confident or the flag is too far out for a projection to mean anything —
exactly as the traffic forecast does past three laps.

This also resolves the parked pace-trend column one way or the other (see 1.7).

### 2.5 Who jumps you if they stop — **M**

```
IF #63 STOPS NOW   they rejoin 4.1s behind you
```

The pit-exit projector already turns a learned lane cost plus `F2Time` into a
rejoin position. Running it for the cars *around* you answers the other half of
the stop decision — whether the car you're covering can undercut you at all.

Crucially this needs **no rival fuel data** (which the sim doesn't publish): it
is entirely their current gap plus the same field-learned pit loss, so it stays
inside rule 3. Restrict to the nearest one or two rivals in class; a list of
twelve is a spreadsheet, not a call.

### 2.6 The splash-and-dash case — **S**

`FuelSavePlanner` currently prices saving as though it removes a whole stop.
Real races often trade a full stop for a short splash. Price that middle option
too, using the same learned lane cost and a stationary time bounded by what the
field's stops have actually taken.

Honest limit, to be stated: the sim doesn't publish a fill rate, so the
stationary portion is inferred from observed stops rather than computed. If
that can't be bounded credibly, the feature is one line of text — "a splash
would cost less" — and no number, which is better than a number nobody can
check.

### 2.7 Pit cost under a caution — **research first**

A stop under yellow costs a fraction of a green-flag stop, and taking it is the
single biggest strategy swing in any race that has full-course cautions. The
flag state is published; `PitLossTracker` would simply need to bucket its
samples by the flag that was flying.

The open question is sample scarcity — most sessions produce no cautious stops
at all, and a median of two is not a median. Answer it against real race data
before building; see [Research first](#research-first).

---

## Phase 3 — Don't crash

Both items prevent the two worst incident types in the sport, and both have
prior art in irDashies to study rather than guess at. Neither is glamorous;
both are what a driver would actually thank you for.

### 3.1 Rejoin indicator — **M**

You're off, facing the wrong way, and the field is coming. The decision is
*go now or wait*, made in a second, with no mirrors that help.

We already place every car by lap fraction and know the player's off-track
state, so the raw material is there. What has to be established first is what
signal quality the telemetry actually supports for "safe gap to rejoin into" —
closing speed matters more than distance, and the sim publishes other cars'
speed only indirectly. Study before designing.

### 3.2 Slow car ahead — **M**

A car crawling back to the pits, or stationary at the exit of a blind corner,
is the other pile-up. The threshold has to be a **closing speed**, not a gap —
and that is the part that needs establishing first. `PaceTrendTracker`'s rate
is a 45-second least-squares slope in seconds-per-lap, deliberately slow so it
can't flicker; a car that has just parked needs the opposite instrument. Either
a much shorter window with a much higher bar, or a different derivation
entirely.

The genuine open question is whether a *visual* warning beats the audio spotter
and CrewChief that most drivers already run — or complements them, which it
certainly does for the deaf and hard-of-hearing drivers the radar was already
right for. That constituency alone probably settles it.

### 3.3 Settle the radar's two live unknowns — **S**

Not new features; unfinished business that a paid product shouldn't carry.
Confirm against the live sim that iRacing's `Yaw` sign puts a car on your left
on your left (a one-line fix if mirrored), and settle whether the 40 m default
range feels right now that the canvas scales to it. Both are in
[Only a real session can answer](#only-a-real-session-can-answer).

---

## Phase 4 — Racecraft

The one thing the app doesn't help with today is *driving faster*. It's a
smaller lane than strategy — irDashies already ships sector deltas — but the
machinery is now nearly free, because `TrackSectors` and the sim's
`SplitTimeInfo` boundaries already exist for the traffic forecast.

### 4.1 Sector deltas — **M**

`S1 -0.12   S2 +0.31   S3 -0.04` against your own best sectors, on the delta
widget. Same discipline as the delta bar: the sim's numbers, made readable —
held at each sector boundary rather than resetting the instant they become
worth reading.

### 4.2 Theoretical best — **S**

Best sectors summed. One line under the sector row, and the honest framing:
it's a lap nobody drove.

### 4.3 Where you're losing it — **S, the engineer's version**

The one sector with the biggest deficit, named, and nothing else:
`LOSING S2 · -0.31`. That is what an engineer says on the radio, and it's the
only part of 4.1 that changes what you do on the next lap rather than after the
session.

---

## Phase 5 — After 1.0

- **Weather trend strip.** The forecast version is blocked (see
  [Research first](#research-first)); the measured-trend version — track
  wetness and temperature moving in a stated direction over the session — is
  buildable and honest. Held until the research question is answered.
- **Multi-monitor and triple-screen placement.** The layout guard already
  rescues off-screen widgets; what's missing is help *placing* them on a
  triple, where the centre screen is the only sane home for anything and
  nothing knows that.
- **Keyboard nudge for window placement.** Noted in the accessibility audit as
  the one motor-accessibility gap: everything is mouse-drag today.
- **Localisation.** Only after the copy stops changing.

---

## The styling and colour track

Runs alongside every phase; one move per commit, `render.ps1` before and after.
Full detail, including the protected identity that none of it may sand off,
lives in [STYLE.md](STYLE.md). The headline moves it queues:

1. **Give the strategy strips their own voice.** The pit-exit and push-or-save
   calls — the most valuable things in the app — currently look exactly like a
   burn readout. An engineer's call should read as a call.
2. **Fix the `Last` column.** It renders red on virtually every row, because
   almost every lap is slower than that car's own best. A hue that fires 95% of
   the time carries no information.
3. **Resolve the amber overload.** Amber currently means "this is you", "in the
   pits", "damp", "approaching the incident limit", *and* "places lost at a
   stop" — while the same `▼n` glyph is red in the standings and amber on the
   fuel widget.
4. **Motion as information, sparingly.** Nothing in the app moves except the
   setup flash. A handful of state *changes* — a position swap, a new fastest
   lap, a strategy strip appearing — deserve a sub-200ms transition so they're
   noticed rather than discovered.
5. **Design the empty and learning states.** "Waiting for iRacing" and the
   radar's first lap are the first thing a new user sees, and they're the least
   designed surfaces in the app.
6. **A brand mark that isn't only an icon**, for the installer, the site and
   the first-run card.

---

## Research first

Passes the decision test, but an open question decides whether there's a
feature at all — so the research comes before the build.

- **Weather forecast strip.** The decision is real — with dynamic weather,
  "what's it doing in 20 minutes?" is a tyre and pit call — but the data isn't
  reachable. Confirmed August 2026: iRacing's in-sim black box shows a
  multi-hour forecast, but **that forecast is not exposed to the SDK** — only
  *current* conditions are (`TrackWetness`, `Precipitation`,
  `WeatherDeclaredWet`, `AirTemp`, `TrackTempCrew`; `WeekendOptions` carries
  the *declared* setup conditions, not a series). IRSDKSharper models no
  forecast. So the item as first written cannot be built. The honest version
  left is a **measured trend** — the conditions the sim does publish, tracked
  over the session and shown with their observed direction ("drying", track
  temp falling 0.3 °C/min), cautiously extrapolated. That passes all three
  tests. The open question is whether the *trend* changes a call the current
  reading doesn't — a driver who can feel the rain starting may not need a
  strip to say so. Answer it in a real wet session, not by reasoning.
  ([iRacing weather](https://www.iracing.com/weather/),
  [SDK docs](https://sajax.github.io/irsdkdocs/yaml/weekendinfo.html).)
- **Pit cost under caution (2.7).** How many sessions actually produce enough
  under-yellow stops for a median? If the answer is "one in ten races", the
  feature is a single sample and a lie. Check against real race data first.
- **Manufacturer badge on the relative.** It ships on the standings and moving
  it looks like half an hour of markup. Two things say otherwise. **(1)** An
  unrecognised car resolves to `Unknown` and the cell collapses; on a long
  standings list that reads as a gap, but on the relative's six rows a blank
  next to the car you're fighting is the one place the badge had a job. What
  fraction of a real relative's rows resolve, across the classes people
  actually race? **(2)** The relative already colours by `CarClassColor`, and
  in a single-make field every badge is identical — a column of the same mark,
  costing width on the densest row in the app. Answer both with real multiclass
  sessions.
- **Rejoin indicator and slow-car-ahead (3.1, 3.2).** What signal quality does
  the telemetry support for "safe gap", and does a visual warning beat the audio
  calls most drivers already run? Study irDashies' versions in real traffic
  before designing anything.

---

## Only a real session can answer

Renders and tests can't settle these; they need a human eye at racing speed.
Each one is a small change gated on someone actually driving.

- **Radar range and handedness** — does 40 m feel right, does a car on your
  gearbox (now overlapping the player mark by about half a blip) read clearly,
  and does a car actually on your left appear on your left?
- **Pit-exit strip** — does it earn its space for the whole race, or only near
  a stop? It's live from the third observed stop onward, which is always-true
  information but not always a live decision.
- **Traffic forecast** — do the three-lap horizon and the "this lap / next lap
  / in N laps" granularity feel right against the gaps a real multiclass field
  produces, rather than the demo's tight pack?
- **Track map fidelity** — the outline is the *player's line*, not a surveyed
  centreline. Does a real circuit come out recognisable, or does a wide moment
  leave a corner shaped wrong until it's driven again? And is 208 px enough to
  place a rival on a long track like Spa?
- **Push-or-save strip** — does a driver's natural burn variation reach the 6%
  spread the fit requires often enough for the strip to appear when it's
  wanted? If it usually needs you to have *already* been saving, the thresholds
  want revisiting.
- **The fuel bar and the delta emphasis at racing speed**, and chip contrast
  over moving scenery rather than a flat backdrop.

---

## Parked — good, but not core

Real features competitors ship, which fail the in-car decision test. They serve
self-review and streaming, not the driver mid-race. Revisit once the core is
strong and the product is paid for.

- **Input telemetry trace** (throttle/brake/steering).
- **Lap-time log or graph** (stint review). Note that Phase 2.3's degradation
  fit gives the *decision-shaped* half of this without the chart.
- **Speed readout** — the car's own dashboard has a speedometer a glance away.
  Cheap to add if a specific use turns up (a pit-limiter cue *would* be a
  decision); as a bare speed block, parked.
- **Post-session debrief.** Between-races user, different product.

## Non-goals — on purpose

- **VR.** Off the table; the reason is focus, not difficulty.
- **Multi-sim.** Every sim added is a second telemetry model and a diluted
  default, and the default is the product.
- **Gimmick data blocks** — heart rate, G-force, boost box, overtake flashes.
- **Full column-level customization.** The paid competitors sell it and
  irDashies gives it away free, which settles it. Subtractive show/hide toggles
  are fine; a layout editor is not.
- **Streaming toolkit** (Twitch chat, garage cover, scene tools, Stream Deck).
- **Team fuel sharing.** Needs accounts, a backend and invite management —
  Garage 61 and iRacePlan own that niche.
- **Series/stats module, replay, driver tagging, tools manager.** Platform
  features for the *between-races* user; this app serves the in-the-car one.
- **Usage telemetry.** No analytics, no crash reporting home. The cost is real
  and is accepted in [PRODUCT.md](PRODUCT.md#how-success-gets-measured-without-telemetry).
</content>
</invoke>
