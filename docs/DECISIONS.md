# Decision log

Why the product is shaped the way it is. Every entry is a call that was made
once, cost something to make, and would otherwise be re-litigated every few
months.

This file is the **past**. [ROADMAP.md](ROADMAP.md) is the future,
[PRODUCT.md](PRODUCT.md) is the commercial frame, [FEATURES.md](FEATURES.md) is
what the code does today, and [STYLE.md](STYLE.md) is the visual language. When
a roadmap item ships, its reasoning lands here and the roadmap entry is deleted
rather than moved to a "done" pile.

Entries are grouped by the kind of decision, newest first within each group.

---

## The rules that came out of all this

Read these first; the rest of the file is the evidence for them.

1. **Does it change a decision the driver makes in the car?** If not, it's out,
   however good it looks on a feature grid.
2. **Is it in a unit the driver already has, and can they tell when it's
   wrong?** Uncertainty is fine; illegibility isn't. "Closing 0.3s/lap, contact
   in 1 lap" is a forecast and it's fine. `49 CPI` is not.
3. **A toggle is a staging area for something fixable, not a way to keep
   something that doesn't work.** If there's no path to fixing it, delete it —
   the toggle would be permanent, which is exactly the hedge that "the default
   *is* the product" exists to avoid.
4. **Measure, don't model.** Where the sim publishes a number, use it. Where it
   doesn't, measure it from the field or from the driver's own laps and *state
   the measurement on screen* so the answer is falsifiable. Invent a constant
   only when there is nothing else, and then say so.
5. **Prefer the sim's own vocabulary.** Class colours, licence colours, sector
   numbers, purple for fastest. Anything a driver already reads without being
   taught is worth more than a better scheme they'd have to learn.
6. **Degrade visibly, never silently.** A readout with missing inputs shows
   nothing, or shows how much it has learned. It never shows a confident guess.
7. **Time, not lap counts.** Gaps, laps-down and rejoin positions all reason in
   seconds, because a completed-lap difference flickers every time the leader
   crosses the line.

---

## Product shape

### The default *is* the product — no column pickers, no layout editor

The paid competitors sell customization hard (iOverlay's 21 standings columns
are its core pitch) and irDashies gives full customization away free. That
settles it twice over: a customization race has no prize, and it was the
anti-feature anyway. Every column here earns its place by being the one a race
engineer would call out.

What *is* allowed:

- **Subtractive content toggles** — remove what a given driver doesn't act on,
  never rearrange what remains. First case shipped: hide the licence/iRating
  chips.
- **Resize** — see below; it isn't customization.
- **Per-session-type profiles** — the practice layout genuinely isn't the race
  layout. On the roadmap.

Still out: column pickers, reordering, per-column widths, fonts, themes, a
layout editor.

### Every toggle is a real choice — the `EXPERIMENTAL` chip is gone

Two settings shipped wearing an amber `EXPERIMENTAL` chip: a setting off by
default because the feature behind it was *unfinished*, with the hint line
saying what was missing. Honest at the time, and unshippable in something
people pay for — a settings window that admits to two half-built features is a
settings window nobody trusts.

Rule 3 forced both to resolve rather than be relabelled, and they resolved in
opposite directions.

- **Catch/defend trend: deleted.** The fix turned up somewhere else, so the
  column became the same number twice — [below](#catchdefend-pace-trend--built-then-deleted).
- **Manufacturer badges: untagged, still opt-in.** The premise was wrong. The
  mark set isn't incomplete: the four fallbacks (Dallara, Ligier, Radical, Ruf)
  are *wordmark* logos, and a wordmark at 22×14px is 3px a letter, so the
  abbreviation is the intended rendering and always was. What's actually true of
  the column is that it **identifies rather than decides** — a real reason to be
  opt-in, and no reason at all to be tagged as unfinished.

The general form: a toggle is a staging area for something **fixable**. If the
thing can't be fixed it gets deleted (the safety chip); if it gets fixed
elsewhere it gets deleted (the trend column); if it was never broken the tag
comes off and the toggle stands on its merits. What a toggle may never be is a
place to leave a feature indefinitely with a label apologising for it.

### Resize is not customization — drag-to-resize (shipped)

Every competitor, paid and free, lets you size the widgets, and a fixed 616px
standings is a different widget on 1080p than on a 49" ultrawide. So: **scale,
don't reflow.** The panel keeps its designed proportions and only its size
changes, which keeps "the default is the product" intact while making the
default fit.

Details that took work: the grip is hidden until you hover the widget (racing,
the mouse is nowhere near these panels); the band stops at 80% because that's
where the smallest captions stop being readable, not where the layout breaks;
and the drag is measured from a fixed origin, so running past the end of the
band and coming back lands exactly where it should.

### The first impression is three panels, not five (defaults pass, shipped)

A new user used to get four visible panels at once. Now the default layout is
the three readouts the sim doesn't give you — **standings + relative + fuel** —
with the radar self-hiding until a car is near.

The track map joined the delta bar as opt-in: it's the least decision-dense
panel and, unlike the radar, it doesn't hide itself. The same pass moved the
fuel widget clear of the standings' right edge (`600` → `664`), which it had
overlapped by ~40px on first run.

### One card at first run, and only in the pits (shipped)

A zero-config product still has to say that it's zero-config. The app used to
appear and say nothing, which wasted the first thirty seconds of a pitch that
is entirely *the decisions are already made* — and, worse, left the surfaces
that hide themselves (the radar, all three strategy strips) looking like
widgets that don't work. "A panel you can't see isn't a broken one" is a
sentence the product needed to say out loud exactly once.

Not a tour, not a wizard, not a settings walk-through: one card, three points,
one button. The alternative — a stepped introduction to a six-panel overlay —
would be a bigger act of configuration than the app itself asks for.

**The rule that shaped the code is when it may appear.** It is offered only
before the driver first leaves the pits, and never again in that run of the
app. The tempting version — "show it whenever they're stopped and haven't seen
it" — puts a card over the middle of the screen at a mid-race stop, on top of
the fuel and pit-exit panels being read to make that stop's decision. Same
principle as the trial nag in [ROADMAP § 1.3](ROADMAP.md#13-licence-key-and-trial--sm):
an overlay that interrupts a session has failed at being an overlay. Launching
mid-session therefore shows nothing at all, and the card is still owed at the
next launch.

Two smaller calls follow from that. It counts as read after 30 seconds on
screen as well as on the button, so "never again" doesn't depend on the user
finding the button — a card they read and drove away from shouldn't come back.
And it's `ShowActivated="False"`: it's the only window the app raises while the
sim is already running, and activating a topmost window over a fullscreen game
is how you get alt-tabbed out of one.

### One sim, on purpose

RaceLab covers seven. Every sim added is a second telemetry model, a second set
of edge cases, and a diluted default — and the whole product is the defaults.
iRacing is also the only sim whose population is large enough to support a paid
tool on its own.

### VR is off the table

It would mean a second rendering stack (WPF layered windows can't reach an
HMD), but the reason is focus, not difficulty.

### No accounts, no cloud, no telemetry-home

Team fuel sharing, driver stats and a companion site all need a backend, and a
backend needs accounts, invites, uptime and a privacy story. The app reads
shared memory and writes one JSON file. That's a feature, and
[PRODUCT.md](PRODUCT.md) says it out loud.

---

## Features that shipped

| Shipped | The call behind it |
|---|---|
| **Standings pit status** | `PIT` takes over the Int column — Int is meaningless for a car in its box; Gap, which says where they rejoin, is kept. |
| **Position-change arrows** | Blank, not `0` or `–`, for a car still on its starting position: a column of zeroes down a 20-car field is noise. Counted in **class** positions to match the P column beside it. iRacing publishes no starting position, so it's latched from the first frame each car is seen in a race — which means it's the grid if the overlay was already running, and the caveat is documented rather than guessed around. |
| **Delta bar** | One reference (your session best), not a chooser — one number is the product. Holds the finished lap's figure 5s at the line, where the sim zeroes it exactly as it becomes worth reading. **Off by default**: it restates the sim's own black box, so it earns a standing panel only for drivers who want it always up. |
| **Radar density pass** | Turned out to be a defect, not a spacing question: `PixelsPerMeter` was constant while range was a setting, so the canvas and the range disagreed everywhere. Scale now derives from range; the default range *is* the density control. |
| **Radar unresolved geometry** | Lateral offset is inferred, so a car level with you lands on the centreline. A blip drawn closer than a car's width inside the overlap box is a position no two cars can occupy — the geometry saying *I don't know*. It defers to iRacing's `CarLeftRight` and dims, rather than drawing inference as confidently as measurement. |
| **Configurable refresh rate** | The offered rates are exactly the divisors of iRacing's 60 Hz broadcast, so the number shown is the number delivered. A free-form slider would round and then lie. |
| **Pit-exit projection** | Lane length isn't published, so the cost is *measured* — off the whole field's stops, because a figure that waits for your own first stop arrives after the decision. The strip states the loss it used, so it's falsifiable rather than oracular. |
| **Traffic forecast** | Gap from the relative's own `EstTime` delta, closing rate from the sim's per-class pace, meeting point named by timing sector. Self-hides in single-class racing and beyond three laps — a warning you can't act on is noise. |
| **Track map** | The gap both competitors filled with a track database, filled instead by walking the shape the radar already learns: a heading plus a distance is a step, so a lap of steps *is* the outline. No database means no missing circuit and nothing stale after a resurface — and the cost is the first lap, which the widget spends saying how much it has learned rather than drawing half a track. Cars are class-coloured dots and nothing else; at map scale a field of numbered marks is mush. |
| **Push-or-save tradeoff** | Both ways out priced in seconds. What saving costs is regressed from the driver's own laps, and the fit is refused more often than it's offered (sign checked, outliers dropped, no reading past the observed burn range). No verdict: two numbers in the same unit are the sentence. |
| **Pit window** | The "when" the fuel widget never said, in lap numbers off the driver's own dash. The opening edge is the *same* inequality the "add" figure solves, carrying the same half-lap buffer, so the window and the litres beside it can't contradict each other on screen. The closing edge subtracts the lap in progress (`LapDistPct`) rather than flooring laps-in-the-tank, because both terms shrink together — otherwise the edge creeps back a lap part way through every lap, the flicker the standings' time-derived laps-down was written to avoid. The countdown names its edge ("opens in 3" / "closes in 3"): the same number is opposite advice on either side. No colour — arithmetic, not a warning, and amber on that widget is already overloaded. Silent without a tank capacity, exactly as the gauge is; in a multi-stop race there *is* no earliest useful lap, so it opens immediately and the `+n stops` note carries the rest. |
| **Stint plan** | Where the stops fall, not how many — the `+n stops` note could already count them. The plan is **built on the pit window rather than beside it**: the first stop *is* the window's closing lap, so two lines six pixels apart can't name different laps for the same stop, and one set of refusals covers both. The rule laid out is the engineer's — run every stint to the fuel's limit, take only what's needed at the last stop — because stopping earlier than you must either adds a stop or wastes fuel you paid to carry, which makes the latest legal lap the reference every earlier choice is made against. Litres are **whole**: a fill two stops out is a plan, and `65.00` would dress it up as a measurement. It stays away below two stops (a one-stop plan repeats the two lines above it) and above three (a twelve-hour race has thirty stops in it; a strip listing them is a spreadsheet), with a `+n more` count so nothing is dropped silently. |
| **Stint outlook** | The roadmap called it tyre degradation; the shipped readout is called **STINT**, because that is what could honestly be measured. A slope through a stint is tyres going off and a tank emptying pulling opposite ways, and separating them needs a seconds-per-litre-of-*weight* figure the sim never publishes — so the widget reports the driver's own lap times and which way they're moving, and says so. The mixing is what makes a *losing* reading safe: fuel burn-off has been flattering the later laps all along, so an upward line understates the tyres rather than inventing them. The sign is never dropped (`-0.04` and `+0.18` are opposite calls at the same magnitude), and a trend under 0.03 s/lap is reported as **no reading** — a materiality floor, not a rounding one, since across a whole stint it's half a second. The `worth ~n laps` half is one line of arithmetic over two measured numbers (`r·n(n−1)/2 = pit loss`) with the reset-to-stint-start assumption stated and the pit loss it spent shown, and it refuses past one whole observed stint — the same extrapolation limit the save-cost fit already had. |
| **Projected finish** | The catch/defend rate, in the form that works. Per row it was `▲ 0.2` beside a name and had to be taught before it meant anything, so it was deleted; aggregated over the class it is a **position** and a count of places, which need no teaching at all. The gap is `F2Time`, so lapped traffic sorts itself out without laps being counted. Two things make it honest rather than oracular: the assumptions ride on the same line (`over 6 laps at current pace` — run forward, not raced), and it self-suppresses past **ten laps** from the flag, because a minute of gaps cannot vouch for a race with tyres, fuel and traffic still to come. "Holding" gets words rather than a `▲0` — a glyph with a zero beside it is the position-change column's old failure. No colour on the arrow: green/red would collide with the delta column, and `▲`/`▼` is already red in the standings and amber on the fuel widget. |
| **Rivals' stops** | The pit-exit arithmetic pointed the other way, and the reason it works at all is what it *doesn't* need: the sim publishes no rival fuel data, so anything that guessed when they'd stop would be a model wearing a number's clothes. This guesses nothing — a rival's gap is the difference in `F2Time` and their stop adds the same field-learned lane cost, so `gap + pitLoss` is true whenever they choose to go. The nearest rival ahead leads, because covering an undercut is the decision; with nobody ahead in class the question turns round and the car behind becomes the headline. Restricted to one on each side: twelve of these is a spreadsheet. A rival **already in the lane** is skipped — their gap is moving at pit-lane speed, so adding a whole lane cost would count it twice — and so is a car with no roster number, since the strip's whole job is naming it. |
| **Splash-and-dash pricing** | Real races trade a full stop for a short splash far more often than they trade it for either extreme, and the push-or-save strip priced only the extremes. The sim publishes **no fill rate**, so the stationary half of a stop can't be computed — but the *quickest stop the field has actually made* is a measurement of what a short stop costs at this track, and that is what's quoted. Minimum rather than median: the median is a typical **full** service, which is the wrong thing to price a splash against. Two gates keep it honest — the fill must be inside a quarter of a tank (otherwise it's somebody's short stop against your long one) and the lane's quickest must be 2s under its typical (otherwise "stop" and "splash" are the same call twice). The `~` is load-bearing, and the typical loss stays on screen beside it: this is a floor from someone else's stop, not a computed figure. |
| **Caution stop price** | The roadmap held this as *research first*, blocked on sample scarcity: "most sessions produce no cautious stops at all, and a median of two is not a median." Reading the tracker dissolved the premise — `PitLossTracker` measures **the whole field**, and a full-course caution empties the field into the pit lane at once, so the samples arrive in a bunch or not at all. The scarcity was in *cautions per session*, not stops per caution, and a feature that costs nothing when it's silent doesn't need cautions to be common. What survives the dissolution is the residual: on the *first* caution of a race the third sample lands after the flag, and whether it lands while the lane is still worth diving into is the one thing only a real race shows — so it's in [Only a real session can answer](ROADMAP.md#only-a-real-session-can-answer) rather than claimed. Three calls follow from the split. **Only `Caution`/`CautionWaving` count**: a sector yellow reads as YELLOW at a glance and should, but it leaves the field at racing speed, so it decides nothing about what a stop costs. **The caution bucket filters on the box, not the clock** — the green floor discards anything under 5 s as a car that never really stopped, which would throw out exactly the cheap stops this exists for, so `InPitStall` does that job instead; green keeps its floor, so nothing that already worked depends on the new signal. And **a stop measured across a flag change is discarded**, in both buckets: a caution thrown mid-service compresses the field toward the stopped car and a restart spreads it back out, so the two ends of the measurement are taken against fields of different shapes. That last one is a fix to the green figure too, which had been quietly banking those. |
| **Multi-stop fuel honesty** | "Add" is what goes in at the next stop, and a stop takes at most a tankful — so it's capped at capacity and a `+1 stop` note says how many refuels still follow. Capacity, not the empty space right now: the fill lands at a future low-fuel stop. Naming 90 L into a 65 L tank was the bug. With no capacity from the SDK it degrades to the old uncapped figure. |
| **Subtractive rating-chip toggle** | The first *subtractive* content toggle: one switch (on by default) hides the licence and iRating badges — and your own projected-iRating chip — across the standings *and* the relative, for the constituency that races better without rating numbers on screen. Columns close up so driver names reclaim the width; the projected chip's tracker keeps running, so re-enabling is instant. It can't become a column-picker by the back door because it only ever takes away. |
| **Global hotkeys** | The one interaction that happens *while driving*, so every part of it is shaped by being pressed blind: each action is a **toggle**, never a show/hide pair, and pressing "all overlays" twice always restores the whole screen whatever was hidden individually first. Hiding is **momentary and not persisted** — the tray checkboxes already own "I don't want the radar", and an app quit while hidden would come back blank and look broken. **Nothing is bound out of the box**, which is where zero-config yields: `RegisterHotKey` takes a chord from every other program on the machine, and doing that to someone who never asked is an outward-facing side effect, not a sensible default. A chord needs Ctrl, Alt or Win in it, because a bare `F9` would take F9 from iRacing's own black boxes. Refusals surface as a tray balloon: a hotkey that silently does nothing is indistinguishable from a broken app. |
| **Colour-blind palette** | One preset, not per-deficiency modes — the meaning-hues carry a *second* channel almost everywhere (glyph, sign, label), so a colour-blind driver loses salience, rarely information. The exceptions were the gain/loss pair (near-identical luminance, they collapse together), the fastest-lap, the lap tints and the radar glow; the preset re-points those and leaves the sim's own class/licence colours alone. Design calls were made against **simulated** renders, not by eye, and the guarantee is a **tested invariant** (`Core.Theme.ColorVision`). First mover — no mainstream overlay ships one. |

---

## Features that were built and then withdrawn

### Projected Safety Rating chip — deleted

It shipped as corners-per-incident (`▲ 49 CPI`) because iRacing has never
published the CPI-to-SR conversion. That reasoning held, and it was the
problem: CPI isn't a unit drivers think in, and the arrow was measured against
a baseline only this app knew.

**Deleted rather than toggled off**, because unlike the badge it had no fixable
path — the toggle would have been permanent. This is where rule 3 came from.
The whole implementation is intact at commit `7abef1b` and returns with a
cherry-pick if a better unit ever turns up.

### Catch/defend pace trend — built, then deleted

The maths passed both tests; the **presentation** failed the second. On the row
it was a bare `▲ 0.2` with no unit and no referent, sat between an iRating badge
and a delta — one more number to decode. So it shipped off by default, behind a
toggle, on the reasoning that the path was fixable.

The fix arrived somewhere else. The [projected finish](FEATURES.md#projected-finish--corestrategyfinishprojector)
strip aggregates exactly these rates into a **position** and a count of places,
which need no teaching at all — and a per-row rate sitting next to an aggregate
of the same rates is the same number twice, in the version nobody can read. The
column, its tracker (`PaceTrendTracker`), its formatter and its setting were
deleted at that point rather than kept as a second opinion.

**Why deleted and not left off:** rule 3 — a toggle is a staging area for
something fixable, never a way to keep something that doesn't work. The stage
had done its job. The regression the deletion leaves behind is a settings-file
one: `showPaceTrend` sits in every file written before this, so
`OverlaySettingsSerializer` skipping an unrecognised key is now covered by a
test of its own.

The whole implementation is intact in git history and returns with a revert if
a legible per-row form is ever found.

### iRating colour bands — removed

The iRating badge was briefly banded into four tiers (grey/teal/violet/magenta
by rating). Nothing in the sim colours iRating that way, so the bands had to be
learned before they meant anything, and they spent four hues on a number that
is already perfectly legible as a number. **A number that reads fine as a
number doesn't need a palette.**

### The setup widget — folded into the fuel panel

It spent a whole window's worth of chrome — border, shadow, header, connection
dot — on two lines of text, and it says the same kind of thing the fuel widget
does ("what is my car running"), read in the same place (the pits, not at
speed).

---

## Engineering calls

### Core is pure and tested; App and Infrastructure are glue and aren't

Every calculation lives in `Core` with no WPF and no SDK reference, which is
what makes it unit-testable without a simulator or a UI thread. The WPF windows
and the SDK adapter are deliberately not unit tested — they're thin translation
layers, and the coverage that matters is underneath them.

The one place this bit back is `SimulatedTelemetrySource`, which is glue *and*
stateful *and* mutated from two threads. A real `IndexOutOfRangeException`
shipped there. The convention that came out of it: stress-test that file with a
throwaway console harness before trusting a change, and prefer a deterministic
rebuild over incremental index arithmetic.

### Render offscreen; don't screen-scrape and don't guess

The widgets are borderless with no taskbar entry, so capture tooling can't
resolve them and a headless session can't see them. `scripts/render.ps1` draws
every widget to a PNG using the same greyscale antialiasing the live layered
windows get, so text weight comes out faithful. That harness is how the
typography pass was verified and how the manufacturer badges were sized.

What a render still can't settle — motion, a real track background, the graded
radar glow, how it reads at racing speed — gets said out loud rather than
claimed.

### Dev builds and the installed app are different artifacts

Different exe name, product, version, settings folder and mutex. A dev run must
never write over a layout arranged for real racing, and — discovered the hard
way — an unsigned local build whose identity is byte-identical to a shipped
release is exactly what Windows' reputation-based Smart App Control blocks.

### The repo must stay public

`UpdateService` reads the release feed with no token, so a private repo answers
404 and every installed copy silently believes it's up to date. This cost three
undeliverable releases before anyone noticed, and it's why a manual update check
now distinguishes "up to date" from "couldn't check".

### The app owns its entry point

Velopack needs `VelopackApp.Build().Run()` before any UI, so `App.Main` replaces
the one WPF generates — hence `<StartupObject>` and `App.xaml` demoted from
`ApplicationDefinition` to `Page`.

---

## Claims that were corrected

Checked against the world in the [July 2026 audit](AUDIT-2026-07.md) and kept
correct since. Recorded because the temptation to restate the strong version is
permanent.

| We said | The truth |
|---|---|
| "Nobody has pit-exit position projection" | **CrewChief speaks one**, from a benchmark stop practised in advance, on request. The honest claim: **no overlay draws one**, and ours learns the lane cost from the whole field live and states it. |
| "The traffic forecast is unique" | iOverlay and irDashies both warn that faster traffic is coming. Ours is the only one that says **where and when** (lap + sector). Narrowed, survives. |
| The market is RaceLab and iOverlay | **irDashies** — free, open source, 20+ widgets, shipping fast — is the fastest-moving front, and it dissolves "free" as a differentiator. |
| "Five widgets" | Six: standings, relative, fuel, radar, track map, delta. |
</content>
</invoke>
