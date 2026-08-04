# Feature inventory

A detailed record of everything currently implemented, so it can be checked
against instead of re-derived from memory when planning new work. If this
drifts from the code, the code wins — but please update this file in the same
commit as the change that invalidates it.

**This file is the present tense.** What's planned is
[ROADMAP.md](ROADMAP.md); *why* the product is shaped this way, including what
was built and then deleted, is [DECISIONS.md](DECISIONS.md); the visual
judgement behind the styling described here is [STYLE.md](STYLE.md); the
commercial frame is [PRODUCT.md](PRODUCT.md). For setup, build and test
commands see [DEVELOPMENT.md](DEVELOPMENT.md); for the short pitch and
prerequisites, the [README](../README.md).

**Six widgets:** [standings](#standings--standingswindow--standingsviewmodel--standingscalculator),
[relative](#relative--relativewindow--relativeviewmodel--relativecalculator),
[fuel](#fuel--fuelwindow--fuelviewmodel--fuelcalculator--fuelstrategycalculator--laptimetracker),
[radar](#radar--radarwindow--radarviewmodel--coreradar),
[track map](#track-map--trackmapwindow--trackmapviewmodel--coremap) and
[delta](#delta--deltawindow--deltaviewmodel--coredeltadeltacalculator). The
last two ship off by default.

## Widgets

### Standings — `StandingsWindow` / `StandingsViewModel` / `StandingsCalculator`

The full, class-grouped field table — the "big" widget, anchored top-left by
default. Every car ordered by position within its class, with best/last lap
times and gaps.

**Layout:** 616px wide, borderless, always-on-top, draggable, resizable by its corner grip, right-click →
Exit. Soft-cornered (`6px`), near-opaque with a top-lit panel material —
styled after RaceLab/iOverlay/LMU standings. Default position top-left
(`Left=24, Top=24`), then restored from
saved settings. No widget-name label — the class banners and columns identify
it; the top strip carries session type + time/laps remaining + the same
`Ln/total` lap counter as the relative widget + the
[projected-iRating chip](#projected-irating--iratingchipviewmodel--corerating)
+ car count. Within that strip the **remaining figure is the headline**
(`17px` here, `15px` on the relative) against the session label's quieter
`13px`/`12px` secondary tone — `SessionFormat.Header` splits the two so they
can be typeset separately, since a single `"RACE · 3:24"` string could only
ever carry one size and left the strip reading as a row of equal-weight
tokens. The separator hides when the session is unlimited and has no lap
count, so no stray `·` is left behind.
Under that strip, the column captions sit on a full-bleed **header band**
(`HeaderBand` fill, `Separator` underline) so the table reads as having a head
rather than a floating row of grey labels.

**Rows** are grouped by class. Each class shows a colour-tinted **banner** (a
translucent wash of the sim's `CarClassColor`) carrying a solid **class
name-plate** — the short name in a filled block of the class colour, like a
number-board — plus its **Strength of Field** (`StrengthOfField.Compute`,
iRacing's real SoF formula) and a car count. The plate exists because the
translucent wash alone left three classes reading as three similar dark tints
at a squint; a solid block of the sim's own class hue is what makes multiclass
grouping legible from the cockpit. Its label flips between dark and light by
`RatingFormat.PrefersDarkText` (Rec. 601 relative luminance, threshold `0.55`),
since class colours are series-defined and a dark fill would otherwise swallow
a dark label. Under it, its cars ordered by position, each with a
full-height class-colour bar flush to the panel's left edge, and alternating
(zebra) row shading. Each car row: class position, a **position-change arrow**
(see below), car number,
an optional **manufacturer badge**, driver name, a license badge and a neutral iRating
badge (the same chips as the relative), then **Int** (interval to the car
ahead, replaced by a **PIT** badge while that car is in the lane), **Gap** (to the class
leader), **Fastest** (best lap, purple when session-best), and **Last**
(last-lap delta to that car's own best, red when slower).

**PIT badge.** A car on pit road or in its stall shows the same amber `PIT` chip
the relative uses (shared `PitBadgeBackground` style) in place of its **Int**
value, and its name dims. Int is the one number in the row it costs nothing to
lose — a car sitting in its box has no meaningful interval to the car ahead —
while **Gap**, which is what tells you where they rejoin, stays put. That keeps
the pit state visible without a column that would sit empty for most of a race.

**Position-change arrows — `StartPositionTracker` (Core).** A 26px column right
of the class position showing places gained or lost since the race started:
`▲2` in green, `▼1` in red, and **nothing at all** for a car still on its
starting position. Blank rather than a dash is deliberate — a column of "0"s or
"–"s down a 20-car field is noise, and the arrows are only worth their space
where something actually moved. The glyph carries the sign, so the number stays
unsigned (`StandingsFormat.PositionChange`). Green-gain/red-loss reuses the
`Positive`/`Negative` pair the projected-iRating chip already means gain and
loss with, so the direction needs no learning.

The count is **class positions**, matching the P column beside it — in a
multiclass race, places gained means places gained *in your class*.

iRacing exposes no "starting position" variable, so it has to be latched from
telemetry. `StartPositionTracker` records each car's class position the **first**
time it sees that car in a race session and never revises it. Before the green,
positions are grid order, so an overlay already running when the race begins
records the grid — the normal case for a tray app left running across a session.

- **Race sessions only.** Practice and qualifying order cars by lap time, so
  "places gained" there would be counting improved laps, not overtakes. Outside
  a race the column is empty everywhere.
- **Cars are latched individually.** A car whose position reads 0 on the first
  frame (iRacing reports 0 before it classifies a car) is simply recorded a frame
  or two later, still on the grid. A car that joins late is baselined where it
  joined rather than left arrow-less for the rest of the race. A car that
  disconnects and returns keeps its original baseline.
- **A session-number change resets everything**, so qualifying order never leaks
  into the race's baseline, and a heat → feature pair counts separately.
- Falls back to the overall position for a session that leaves
  `CarIdxClassPosition` at 0.

**Manufacturer badge — off by default, opt-in.** `OverlaySettings.ShowManufacturerBadges`
(Settings → Tuning, "Manufacturer badges in the standings", tagged EXPERIMENTAL)
gates the whole column. It defaults to **off**, including for an existing
settings file, because the mark set is incomplete: a mixed field renders some
cars as a vector logo and others as a text abbreviation (see below), which reads
as inconsistent rather than as a deliberate scheme. Switching it off collapses
the column to zero width — the "CAR" caption and the 30px cell both go, and the
driver name reclaims the space, so there's no empty gutter left behind. The rows
pick the change up on the next telemetry frame (~66ms); the caption band updates
immediately. Turn it on to get everything described below.

Each car row then carries a badge for the car's make,
derived from the sim's roster. iRacing exposes no manufacturer field — only a
`CarPath` folder token (`ferrari296gt3`) and `CarScreenName` — so
`ManufacturerResolver` (Core) brand-matches those strings to a `Manufacturer`;
an unrecognised car resolves to `Manufacturer.Unknown` and the badge is simply
omitted (the cell collapses for that row, never a placeholder glyph). The badge
is deliberately **neutral/monochrome**, not another coloured tier, so it reads
as iconography in the panel material rather than competing with the class /
license hues — it takes its colour from the theme, not from the mark.

Marks are the single-path 24×24 glyphs from [Simple Icons](https://simpleicons.org)
(CC0), embedded as WPF path geometry in `ManufacturerMarks` (App) and parsed
once at startup. Two details matter there: every path is prefixed `F1` to
select the **nonzero** fill rule (SVG's default; WPF's mini-language defaults
to even-odd, which renders any mark with a hole — the BMW roundel, the Audi
rings — inverted), and the marks are drawn into a box **wider than it is tall**
(22×14), because several are very wide and flat and collapse to a hairline when
fitted into a square.

Four makes iRacing fields have no CC0 mark upstream — **Dallara, Ligier,
Radical and Ruf** — and fall back to a short brand abbreviation (`DAL`, `LIG`)
in the same chip, so those rows still identify the car. All four are *wordmark*
logos, and a wordmark fitted to the 22×14 badge box gives roughly 3px per
letter — illegible at row size — so the abbreviation is the intended final
rendering rather than a stopgap. **Mercedes** was in this group until its star
was hand-authored: unlike the wordmarks it's pure geometry (a ring plus a
six-vertex star polygon), so it needed no upstream artwork and reads cleanly at
14px. See `ManufacturerBadge` (App) for the mark/abbreviation split.

The per-class cap is **12 cars by default** (`WidgetTuning.StandingsMaxPerClass`,
adjustable 5–60 in Settings); if the player falls outside that window, their row
is appended so it's always visible.

**Lap times & the fastest-lap highlight:** best/last come from
`CarIdxBestLapTime`/`CarIdxLastLapTime` (formatted `m:ss.fff` by
`StandingsFormat.LapTime`, placeholder when a car has no valid lap yet). The
single fastest valid best lap in the whole field is flagged
`IsSessionBestLap` and rendered in purple, matching iRacing's own timing.

**Gaps & interval** come from `CarIdxF2Time` (a car's time behind the session
leader). The **gap** shown is that value minus the class leader's; the
**interval** is the difference to the car directly ahead in class — both read
correctly regardless of whether F2Time is measured against the overall or
class leader, since they're differences either way. Laps down is derived from
the time gap versus the class leader's best lap (`(int)(gap / leaderBest)`),
**not** a raw completed-lap difference — the latter flickers to "+1L" for a
car only tenths behind whenever the leader has just crossed the line. It falls
back to the completed-lap difference only when no lap time is known.
`StandingsFormat.Gap` renders "+n.n", "+nL" when a lap or more down, or blank
for the class leader / car ahead. **Last** is the last lap minus that car's
own best (`SessionFormat.Delta`, signed).

**In-place updates:** the list is a single flat `ObservableCollection`
(`StandingsViewModel.Items`) of `StandingsRowViewModel` items, each of which
is either a class header or a car row. The collection only changes length
when the field size changes; otherwise every frame updates the existing slots
in place, so position swaps are flicker-free with no per-frame collection
churn.

**Known limitations:**
- Gaps/interval are a transform of `CarIdxF2Time`. In practice and qualifying,
  iRacing reports a best lap time in F2Time rather than a race gap, so those
  columns are only meaningful in race sessions.
- 12 cars per class by default, plus the player if outside that. Verified
  rendering a 40-car three-class demo grid; a single class larger than the
  configured cap truncates (plus player). Adjustable 5–60 in Settings.
- Four makes (Dallara, Ligier, Radical, Ruf) have no CC0 vector mark and show a
  brand abbreviation instead. All four are wordmarks, so the abbreviation is the
  intended rendering, not a stopgap (see the badge section above). McLaren's
  upstream mark is a wordmark too, so it reads denser than the others at row size.
- **Position-change arrows can't be right if the overlay is launched mid-race.**
  The baseline is then wherever the field was when the overlay attached, not the
  grid. There is no telemetry signal that separates that from a genuine race
  start — as far as the sim is concerned they are the same frame — so the tracker
  latches what it sees rather than guessing. Start the overlay before the race
  (or leave it running, which is what the tray icon is for) and the baseline is
  the grid.
- Demo-mode gaps are exaggerated (tens of seconds between adjacent positions)
  because the fake F2Time is scaled from the demo's track-position spread;
  real sessions show true sub-second gaps.

### Relative — `RelativeWindow` / `RelativeViewModel` / `RelativeCalculator`

The flagship glance widget: the cars nearest the player on track, ordered
farthest ahead to farthest behind, with a session info strip on top.
Deliberately **compact** — it complements the full standings rather than
duplicating it.

**Layout:** 470px wide, 24px zebra-striped rows, soft-cornered top-lit panel to
match the standings, borderless, always-on-top, draggable, resizable by its corner grip, right-click →
Exit. Default position lower-left (`Left=24, Top=760`) so it sits at the
bottom opposite the top-left standings, then restored from saved settings. No
widget-name label — the session strip heads it.

**Session strip (top):**
- Either time remaining (`m:ss` / `h:mm:ss`) or laps remaining, whichever the
  session reports — `RelativeViewModel.UpdateHeader`. **No session-type label
  here**, unlike the standings: this strip has no room for one (see *Strip width
  budget* below), and it is the least load-bearing token on it — you know which
  session you are in, and the flag chip beside the clock carries the race state
  that actually changes what you do.
- Lap counter (`SessionFormat.LapCounter`) — `Ln/total` when the session has a
  scheduled lap count (from `Session: SessionLaps` in the session-info YAML,
  carried on `SessionMetadata.SessionLapsByNum`), or just `Ln` for a timed
  session, where the sim reports the distance as "unlimited". The current lap
  is clamped to the total, so the cool-down lap shows `L25/25` and not
  `L26/25`. Blank before the player has started a lap.
- Flag chip — the highest-priority raised flag (`SessionFlagResolver`), shown
  in the marshals' own colours rather than the panel palette. iRacing sets many
  `SessionFlags` bits at once, so the resolver picks one: personal flags
  (`DQ` > `BLACK` > `REPAIR`) outrank track flags, then `RED` > `YELLOW` >
  `BLUE` > `FINISH` > `WHITE` > `GREEN`. Any of the yellow/caution/waving bits
  read as `YELLOW`. The plain green bit stays set for a whole green-flag run,
  so it shows nothing on its own — only the green-held/start-go bits raise a
  `GREEN` chip. Hidden when nothing is flying.
- [Projected iRating chip](#projected-irating--iratingchipviewmodel--corerating)
  — arrow + points at stake. Hidden outside a race and until the player's first
  completed lap; captured once the flag is out.
- Brake bias (`nn.n`, prefixed by a stroked brake-disc mark rather than a "BB"
  label) — hidden entirely when the car has no adjustable bias (value is 0).
- Track temp / air temp (`TRK n° / AIR n°`).
- Wetness badge — only rendered when the track is at least `VeryLightlyWet`;
  dry conditions show nothing rather than a "DRY" badge.
- Incident count — `Nx/limitx` against the session's incident cap (from
  `WeekendOptions: IncidentLimit`), falling back to `Nx` when the session is
  unlimited. Colour-graded by `SessionFormat.IncidentLevel`: amber from 70% of
  the limit, red from 90%, so it warns before the limit rather than after.

**Strip width budget.** The strip is a `Grid`, and deliberately not a
`DockPanel`. Under a `DockPanel` the left-hand tokens claimed width first and
the right-hand telemetry group — being the last child — got whatever remained,
which at 470px was routinely nothing: it collapsed to zero width and drew
straight *over* the flag chip. Now the right group sits in an `Auto` column,
which `Grid` measures **before** the star column, so it always reserves its real
width and nothing can overlap it — including any chip added to the strip later.

All columns are `Auto` with a single trailing `*` spacer, so the tokens pack
left. **Do not make the label column a star** — even a capped one. A star column
claims its whole width for a short label like `RACE` and shoves every token after
it toward the middle of the strip.

The relative carries no session-type label at all, because at 470px it does not
fit one alongside the flag chip, the projected-iRating chip, brake bias, both
temps, wetness and incidents. Three alternatives were tried and rejected, each
worse than omitting it:
- `TextTrimming` on its own renders a `..` stub — it costs width and conveys
  nothing.
- A capped star column fixes the overflow but causes the centre-drift above.
- Collapsing the label below a legibility threshold needs an `ActualWidth`
  binding, which latches at zero: a `Collapsed` element reports `ActualWidth` 0,
  so it can never measure its way back to visible.

The standings keeps its label — at 560px it has the room — and shortens it with
`SessionFormat.ShortType`, which reduces the session to one word ("Open Qualify"
and "Lone Qualify" both read `QUALIFY`, "Heat Race" reads `RACE`). An
unrecognised name passes through uppercased rather than being dropped.

**Row list:** fixed 3-ahead / player / 3-behind slots (`slotsPerSide = 3` in
both `RelativeCalculator.Compute` and `RelativeViewModel`). Rows are updated
in place each frame rather than rebuilt, so the list is allocation-free and
the layout doesn't jump. Each row shows: race position, a class-colour bar,
car number, driver name, a license badge and iRating badge, a PIT badge when
the car is on pit road or in a pit stall, an optional
[catch/defend trend](#catchdefend-pace-trend--corerelativepacetrendtracker)
(off by default), and a signed time delta (`+n.n` / `-n.n`). Zebra striping is fixed per slot
(`RelativeRowViewModel.IsAltRow`) so it stays stable as rows update in place.
Below the rows, a
[multiclass traffic forecast](#multiclass-traffic-forecast--corestrategytrafficforecaster)
strip appears when a faster class is closing from behind.

**Row hierarchy:** the delta is the headline — `16px` Bold, a clear step above
the driver name at `13px`, with the position and car number recessive at
`11px` `FontSmall`. The delta is the one number read at 200kph, so the eye must
land on it first; at its previous `13px` it tied with the name and the row read
as a set of equal-weight tokens.

**Colour coding** (the widget's main visual identity — deliberately not
blue-dominated; blue is reserved for the header label and the A-license
badge specifically):
- **Class bar** (4px, left edge of every row): the car's class colour exactly
  as reported by the sim (`CarClassColor`), not an invented palette. Single-
  class sessions show one colour throughout; multiclass sessions show each
  nearby car's real class colour. `RatingFormat.NormalizeHexColor` converts
  iRacing's decimal-packed `0xRRGGBB` int (its real wire format, e.g.
  `"16750899"` → `#FF9933`) to a CSS-style hex string; a hex-string value is
  also accepted defensively. Unparseable/missing colour falls back to grey.
- **License badge**: a filled chip using iRacing's own license-class colours,
  so it reads instantly to anyone who's played the sim — Rookie red, D
  orange, C yellow, B green, A blue, Pro gold. `RatingFormat.
  ParseLicenseTier` reads the leading letter of the sim's `LicString` (e.g.
  `"B 3.44"` → `LicenseTier.B`).
- **iRating badge**: a filled chip in a single neutral tone (`IRatingText`).
  It was briefly banded into four tiers (grey/teal/violet/magenta by rating);
  that was dropped. Nothing in the sim colours iRating that way, so the bands
  had to be learned before they meant anything, and they spent four hues on a
  number that is already perfectly legible as a number. Colour now goes to the
  tiers a driver reads at a glance — class, license, "this is you" — and to the
  [projected-change chip](#projected-irating--iratingchipviewmodel--corerating),
  where green and red mean exactly one thing.
- **Both chips hide together** via the subtractive `ShowRatingChips` toggle (on by
  default; see *Settings*), which also collapses their columns and the session
  strip's projected-iRating chip — for drivers who race better without rating
  numbers on screen.
- Both badges are **tint fill + a 1px edge in the same hue**. The edge is what
  makes them read as chips: at 16px tall a bare tint fill has no boundary and
  just looks like the text is sitting on a smudge. **On the player row** the
  translucent tint is swapped for an opaque dark backing (an `IsPlayer`
  `DataTrigger`): otherwise the warm amber wash bleeds up through the tint and
  murders the contrast — the hue edge + text still carry the meaning. Same treatment on the
  relative's PIT badge and the fuel margin badge.
- **Player row**: a warm amber background wash plus a warm amber **outer glow**
  (a zero-depth `DropShadowEffect` on the row) so your own line reads as lit, not
  just tinted — the single most important row to find at a glance, in both the
  relative and a full-field standings. Intentionally warm, not the blue accent,
  so "this is you" doesn't compete with the class/license/iRating colours now on
  every row.
- Lapped/lapping name colouring (below) and the PIT/wetness amber badges are
  unchanged from before this pass.

**Delta calculation:** uses iRacing's `CarIdxEstTime` (the sim's own estimate
of time-to-reach-current-position-on-lap), which is more accurate through
corners than a plain `distance × lap time` estimate. Because `EstTime` resets
at the start/finish line, a raw subtraction breaks for any car on the other
side of the line from the player; `RelativeCalculator.ComputeDelta` detects a
>0.5-lap `LapDistPct` gap and corrects by ±one lap time. Lap time comes from
the roster's `ClassEstLapTimeSeconds` when available, else a 120s fallback
(`FallbackLapTimeSeconds`).

### Catch/defend pace trend — `Core.Relative.PaceTrendTracker`

> **Off by default, opt-in** (`OverlaySettings.ShowPaceTrend`, settings window,
> marked EXPERIMENTAL). The calculation below is sound and unchanged; the
> *column* was switched off because it doesn't say what it is. On the row it's a
> bare `▲ 0.2` with no unit and no referent — never "seconds per lap", never per
> lap toward what — sitting between an iRating badge and a delta that are also
> small numbers. It has to be explained before it reads, which is the test the
> removed safety chip failed in a louder way. Staged rather than deleted because
> the fix is presentational, not conceptual —
> [DECISIONS.md](DECISIONS.md#catchdefend-pace-trend--off-by-default-pending-a-legible-form)
> has the history and
> [ROADMAP.md § 2.4](ROADMAP.md#24-projected-finishing-position--m) has the
> plan: the same rate calculation drives a projected finishing position, which
> needs no teaching, and the row column then either carries a unit or goes.
> When off, the column collapses to zero width and the name column reclaims
> the space.

A delta says where someone is; the trend says where they will be. Each
non-player row carries a compact forecast to the left of the delta:

| Element | Meaning |
|---|---|
| `▼` / `▲` | The gap is shrinking / growing |
| `0.4` | How fast, in **seconds per lap** (unsigned; the arrow carries the sign) |
| `3L` | Laps until the gap runs out — only when it's closing *and* lands before the flag |

**Rate:** a **least-squares slope** of gap magnitude against session time over
a rolling 45s window (`WindowSeconds`), multiplied by the class lap time to
give seconds per lap. It is deliberately not a two-frame difference: deltas
jitter by tenths corner to corner (traffic, a lift, `EstTime` granularity), and
a two-point rate reads "closing 4s/lap" one frame and "pulling away" the next.
`RateSecondsPerLap` is signed so **positive means closing**, which is the
direction a driver cares about.

**Reported only when the window earns it:** at least 6 samples
(`MinSamples`) spanning at least 12s (`MinSpanSeconds`). A guess from three
frames is worse than no number.

**Noise floor:** under 0.05 s/lap (`HoldingThresholdPerLap`) the gap is
`Holding` and nothing is drawn — that's inside the range a driver can't act on.

**Laps to contact:** `gap ÷ closing rate`, floored to a whole lap (a promised
6 that turns out to be 5 is a worse promise than one that turns out to be 7),
and suppressed beyond 40 laps (`MaxLapsToContact`) where it is arithmetic
rather than a forecast. `ArrivesBeforeFlag` compares it against
`FuelStrategyCalculator.EstimateRaceLapsRemaining` — the same estimate the fuel
widget uses, so it works for timed races as well as lap-limited ones. A battle
that misses the flag shows **no lap count and no colour**: it isn't a decision.

**Colour** (`PaceTrendFormat.Tone`) reports what the trend means for the
player, independently of the arrow's gap direction:
- **Green** (`Gain`) — you're catching a car ahead, and you get there in time.
- **Amber** (`Threat`) — a car behind is catching you, and they get there in time.
- **Muted grey** — everything else. Only a battle that actually lands earns a
  hue, so the one row worth looking at is the one that lights up.

The laps figure stays muted even on a coloured row: the rate is the signal,
the countdown is the detail. The whole group sits **left** of the delta so the
eye still lands on the delta first — where they are now outranks where they'll be.

**History is discarded on discontinuity**, never regressed across:
- Either car entering the pits (the gap is then running away at pit-lane speed).
- A single-frame gap jump over 3s (`DiscontinuitySeconds`) — a tow, a reset,
  an off.
- Session time running backwards (session restart, replay scrub), or the
  session number changing.
- A car dropping out of the relative for longer than the window (pruned, so it
  doesn't reappear laps later with a rate regressed across the absence).

A frame replayed at the same session time (a settings change re-renders the
last snapshot) is ignored rather than double-weighted.

**Known limitations:**
- The rate is pace-only in aggregate — it can't tell a genuinely faster car
  from one that just had a clean lap through traffic. Over a 45s window that
  mostly averages out, but a single big traffic loss will briefly read as
  "closing".
- Both cars are assumed to keep their current pace. A forecast doesn't know
  about the pit stop either of you is about to make.

**Lapped/lapping colour coding:** `RelativeCalculator.Classify` compares
total race progress (`lap + lapDistPct`) between the two cars; >0.5 laps
ahead is coloured red (lap-ahead — they're lapping the player), >0.5 behind
is coloured blue (lap-behind — the player is lapping them). A car that has
just crossed the line right in front of the player (lap counter +1, distance
~0) is correctly classified same-lap, not lap-ahead.

**Filtering:** pace cars and spectators are excluded (filtered out of the
roster in `IrsdkTelemetrySource.HandleSessionInfo` before it ever reaches
`RelativeCalculator`); cars not currently "in world" (`CarTrackSurface.
NotInWorld`, e.g. not yet spawned) are excluded per-frame.

**Known limitations:**
- Class colouring is per-row, not grouped — the relative always shows the
  nearest cars regardless of class, which is the point of the widget; the
  standings is where the field is grouped.
- If the player's own car isn't found "in world" for a frame (e.g. between
  sessions), all rows are hidden rather than showing stale data.
- Roster (names/numbers/iRating/license/class) only refreshes when the sim
  re-broadcasts session info; mid-session driver swaps may lag briefly.
- No manufacturer badge here — the standings has one, off by default. Whether
  it belongs on the relative's six much denser rows is an open research
  question, not a queued task
  ([ROADMAP.md](ROADMAP.md#research-first)).

### Multiclass traffic forecast — `Core.Strategy.TrafficForecaster`

A strip below the relative's rows, for the multiclass question a solo racer
has no spotter for: faster traffic is coming — **where** does it reach me, and
**when**? It reads as a sentence in the approaching class's own colour:

```
▌ GTP #7  reaches you  next lap · sector 3
```

Shown only when there's something to yield to, and **collapsed** (not just
hidden) otherwise, so the panel gives the line back: single-class racing never
carries it, and neither does a multiclass session until a faster car is close
enough to plan around.

**Every part is measured or published, none invented** — the same discipline
as the [pit-exit projection](#pit-exit-projection--corestrategy-pitlosstracker--pitexitprojector):

- **The gap** is the same on-track separation the relative's own deltas use —
  iRacing's `CarIdxEstTime`, corrected across the start/finish line
  (`RelativeCalculator.TrackGapSeconds`, shared so the forecast measures the gap
  the same way the rows do). A real separation, not a model.
- **The closing rate** is the difference between the two classes' estimated lap
  times (`RosterDriver.ClassEstLapTimeSeconds`) — the sim's own per-class pace.
  A same-class car is the [catch/defend trend](#catchdefend-pace-trend--corerelativepacetrendtracker)'s
  job and never appears here; a slower class isn't a threat and is dropped
  (`MinClosingSecondsPerLap` = 0.3 s/lap).
- **The meeting point** is where the player will be after that many laps
  (`frac(playerPct + lapsToContact)`), named by the timing **sector** it lands
  in (`TrackSectors.SectorAt`, from the sim's `SplitTimeInfo` sector boundaries
  carried on `SessionMetadata.SectorStartPcts`). With no boundaries reported the
  strip names no sector and shows only the timing.

**Only the car worth acting on:** the nearest faster-class car currently
**behind** the player and within `MaxLapsToContact` = 3 laps. A warning you
can't act on yet is noise; this is the one that changes the next corner. Cars
in the pits (either side) are ignored, as is a player in the lane.

**Timing** (`TrafficFormat`): "this lap" while it arrives before the player
next crosses the line, "next lap" through the one after, then "in N laps".
The sector is the driver's own unit off their timing screen, so nothing here
has to be taught before it reads.

**Known limitations:**
- Pace is per-**class**, not per-car: a slow car in a fast class is forecast at
  its class's pace. Coarse, but it's the sim's own figure and the sector call is
  checkable a lap later.
- It assumes today's pace holds. A faster car stuck in its own battle isn't
  really closing at class pace, so the forecast is advisory — like every readout
  here, right by default and visibly wrong when it's wrong, never oracular.
- It forecasts the car **now behind** you; one still more than half a lap back
  enters the window (and the forecast) as it comes round, not before.

### Projected finish — `Core.Strategy.FinishProjector`

A strip under the relative's rows saying where the last minute of racing puts
the player at the flag.

```
AT THE FLAG  P4  ▼1 from here                over 6 laps at current pace
```

**This is the catch/defend maths, in the form that works.** The per-row version
was built, tested and switched off because `▲ 0.2` beside a driver's name is a
rate nobody can read without being taught it
([DECISIONS.md](DECISIONS.md#catchdefend-pace-trend--off-by-default-pending-a-legible-form)).
The maths was never the problem. Aggregated over the class it produces a
position and a count of places — two things every driver already owns.

**The gap is `F2Time`**, the same currency the standings' gaps and the pit-exit
projection use, which is what makes lapped traffic sort itself out without laps
being counted separately. A least-squares slope through a **60-second** window of
those gaps is the rate, converted to seconds per lap; running each rival's rate
forward over the laps that are left and counting who ends up ahead gives the
position.

**Both assumptions ride on the same line** — `over 6 laps at current pace`. The
rates are run forward, not raced: nobody stops again and nobody finds anything.
That is what "from here" means, and the strip says so rather than leaving it to
be inferred.

**Holding station is an answer**, so it gets words rather than a `▲0`: `holding
P8`. A glyph that fires with a zero beside it is the same failure as a column of
zeroes in the position-change column.

**When it's absent:**
- Outside a race — `F2Time` carries a best lap time there, not a gap.
- **More than 10 laps from the flag.** A minute of gaps cannot vouch for a race
  that still has tyres, fuel loads and traffic to get through. Same
  self-suppression as the traffic forecast past three laps, at the scale this
  question is asked on.
- When **no rival's gap** is moving in a way that minute can vouch for — eight
  samples spanning twenty seconds, with the history thrown away on any
  single-frame jump over 3s (a stop, a tow, a lapping) and on a session change.
  Rivals without a usable rate are taken as holding station, which moves nobody.
- Other classes never count: a GTP car ahead is not a place in a GT3 driver's
  race.

**No colour on the arrow.** Green/red here would collide with the delta column,
and `▲`/`▼` is already red in the standings and amber on the fuel widget — this
strip stays out of that argument until [STYLE.md](STYLE.md) move 3 settles it.

`render.ps1 relative-finish` stages six laps to the flag with the player's own
class closing and escaping around them. The demo can't produce it: its race is a
four-minute countdown and its field holds station.

### Projected iRating — `IRatingChipViewModel` / `Core.Rating`

A chip in the session strip of **both** the standings and the relative: an
arrow and the points currently at stake (`▲ 42` / `▼ 18`). The standings —
being wider — also shows where the rating lands (`▲ 42  2042`); the relative
stays compact. Green for a gain, red for a loss, reusing the existing
`Positive`/`Negative` pair rather than inventing a hue.

**The maths** (`IRatingCalculator`) is the community-reconstructed Elo model
iRacing is understood to use. Each driver's race performance is a draw from an
exponential distribution scaled by their rating, which gives a closed form for
one driver beating another:

```
f(R) = 2^(-R/1600)
P(i beats j) = (1 - f_i)·f_j / (f_i + f_j - 2·f_i·f_j)
```

Summed over the field, that is how many drivers you were *expected* to beat;
the surplus over how many you actually beat, scaled by 200/n, is the change.
Both sums equal `n(n-1)/2`, so the field's changes are **zero-sum** — rating is
transferred, never minted. Treat the output as an estimate good to a few
points, not a guarantee.

**The behaviour** (`IRatingTracker`) is the part that matters in a real race:

- **Race sessions only.** Practice and qualifying never move iRating, so the
  chip is absent there entirely.
- **Your class only.** iRacing rates each class separately; a lone entry in its
  class has no field to be rated against and shows nothing.
- **Nothing before your first completed lap** (`Pending`). Grid order is a
  qualifying result — projecting off it reports on a race that hasn't happened.
- **The field is sticky.** A driver who disconnects stays in the field at their
  rating and is classified behind everyone still circulating, ordered by laps
  completed, which is how iRacing classifies a DNF. Inheriting their position is
  correct and *is* worth points; what would be wrong is the field silently
  shrinking to the survivors, because winning a 10-car race pays more than
  winning a 7-car one.
- **The value is captured at the flag** (`Final`). Once the player crosses the
  line under the checkered — or leaves the world after it — the projection
  freezes and the chip fills in. Within a minute of a race ending most of the
  grid has disconnected; a still-live number would drift towards a fantasy
  result long after the real one was settled.
- A session-number change resets everything.

**Limitations:** the constant (200 points per driver of surplus) is calibrated,
not official, so the figure can differ from the sim's by a handful of points;
iRacing's own protections (the reduced change for very new accounts, and
whatever it does with disconnects at the margin) aren't modelled.

### Fuel — `FuelWindow` / `FuelViewModel` / `FuelCalculator` + `FuelStrategyCalculator` + `LapTimeTracker`

A strategy calculator, not just a burn-rate readout — the numbers shown are
the ones a driver acts on mid-race.

**Layout:** 252px wide, same borderless/transparent/topmost/draggable/resizable
behaviour as the relative. Default position on first launch (`Left=664, Top=24`,
heading the right-hand column clear of the standings' right edge — it used to
start at `Left=600`, ~40px over that edge, until the July 2026 defaults pass
nudged it right), then restored from saved settings.

Spacing is deliberately on the **same rhythm as the list widgets**: a 10px panel
inset and 6px between blocks, with the headline readout at 26px and the labelled
figures at 15px (the shared `Value` style). The panel previously ran an 18/12
inset with 8–10px gaps and every figure at 19px, which made a widget carrying
eight numbers as tall as a twelve-car standings table — the numbers are
unchanged, only the space around them.

**Displayed fields:**
- Current fuel level (`nn.nn L`) and laps of running left in the tank at
  current burn (`FuelEstimate.EstimatedLapsRemaining`).
- **Tank gauge** — a slim `6px` bar under the headline figure: fill = current
  fuel against usable tank capacity, with a 2px tick at the fuel needed to
  finish. Green fill when the level clears the tick, red when short — the same
  `Positive`/`Negative` pair, and the same question, as the margin badge below
  it. Flat fill, 1px edge, no gloss: an instrument drawn in the panel material,
  not a borrowed pill gauge. Fuel is the one quantity in the app with a natural
  zero *and* a natural maximum, which is why it gets a bar and the timing
  widgets stay number sheets. Geometry is expressed as `Grid` star weights
  (`GaugeFillWeight` and friends), so the bar follows the tray UI-scale with no
  magic pixel width to keep in sync.
- Used/lap, last lap (both from `FuelCalculator`'s rolling average).
- Race laps remaining (whole laps, from `FuelStrategyCalculator.
  EstimateRaceLapsRemaining`).
- **To finish**: total fuel needed to reach the end of the race
  (`avgLitersPerLap × raceLapsRemaining`).
- **Margin badge**: laps of fuel spare (green) or short (red) at the finish,
  labelled "LAPS SPARE"/"LAPS SHORT". Hidden entirely (`HasStrategy = false`)
  until both a burn average and a race length are known. Styled as the same
  tint-plus-edge chip as the license/iRating badges, and sharp-cornered
  (`CornerRadius="3"`) — it was the last rounded `8px` pill left over from the
  pre-flat theme.
- **Add**: litres to add at the next stop to finish with a half-lap safety
  buffer (0 when already enough). Capped at one tankful when capacity is known,
  so it never names more litres than a stop can take — a `+1 stop` (or `+2
  stops`) note beside it then says how many stops still follow the next. The cap
  is a full tank, not the empty space right now, because the fill lands at a
  future low-fuel stop, not on top of what's in the tank this instant.
- **Save to**: the burn rate per lap that would still make it to the finish
  on current fuel without stopping — a save target when the driver is short.
  What driving to it *costs* is priced by the push-or-save strip below.
- **Pit window**: the laps the next stop can be taken on — see
  [Pit window](#pit-window--corestrategypitwindowcalculator) below.

**`FuelCalculator`** (per-lap burn): detects lap changes from raw
`(lap, fuelLevel)` frames.
- Rolling window, default last 5 laps (`windowSize`).
- Mid-lap fuel *increase* over 0.2 L (`RefuelThresholdLiters`) is treated as a
  pit stop and invalidates that lap's measurement — small fuel-reading noise
  under that threshold is not.
- A lap-counter jump of more than +1 (missed a lap's telemetry) is not
  recorded — the interval isn't a clean single lap.
- A lap-counter *decrease* (tow back to pits, session restart) re-baselines
  the current-lap tracking but keeps prior recorded laps in the average —
  they're still representative of this car/track/fuel load.

**`FuelGaugeCalculator`** (the tank gauge's two positions):
- `Compute(fuelLiters, tankCapacityLiters, fuelToFinishLiters)` → `FuelGauge`
  (`HasGauge`, `FillFraction`, `ShowTick`, `TickFraction`, `ClearsTick`).
- **No capacity means no gauge.** A missing/zero/NaN capacity returns
  `HasGauge = false` and the bar is hidden — a bar drawn against a guessed
  maximum reads "half full" when it isn't, which is worse than no bar.
- Fractions are clamped to 0–1: an overfull tank is a full bar, and a
  to-finish figure beyond one tankful pins the tick at the end rather than
  silently rescaling the bar.
- `ClearsTick` is inclusive at the boundary, matching the margin badge — zero
  laps spare is still "will finish", so the bar must not flip red at exactly
  enough.
- Capacity comes from session info as `DriverCarFuelMaxLtr × DriverCarMaxFuelPct`
  (`SessionMetadata.TankCapacityLiters`) — **usable** capacity, since series
  rules routinely cap max fuel below the car's physical tank. Both SDK vars are
  absent on older builds and degrade to 0, which hides the gauge.

**`LapTimeTracker`** (rolling lap time): same detection pattern as
`FuelCalculator` (rolling window default 5, ignores multi-lap jumps,
re-baselines on lap-counter decrease). Feeds `FuelStrategyCalculator.
EstimateRaceLapsRemaining` for timed races.

**`FuelStrategyCalculator`**:
- `Compute(currentFuel, avgLitersPerLap, raceLapsRemaining, safetyMarginLaps
  = 0.5, tankCapacityLiters = 0)` — returns `FuelStrategy.Unknown` until both
  burn average and race length are known (not just "some data" — a null in
  either input short-circuits the whole result).
- When `tankCapacityLiters` is known and the fuel to add outruns one tankful,
  `FuelToAddLiters` is capped at capacity and `AdditionalStops` counts the
  refuels still owed after the next one (`ceil(deficit / capacity) − 1`). With
  capacity 0 (SDK var absent, or a `dotnet run` without session info) the figure
  is left uncapped and `AdditionalStops` stays 0 — the pre-cap behaviour.
- `EstimateRaceLapsRemaining` prefers the sim's own lap count for lap-limited
  races (`SessionLapsRemainEx`, sentinel `32767` = unlimited/timed). For
  timed races it derives laps from time remaining ÷ average lap time,
  **rounded up** — the lap in progress must still be completed. Returns null
  for an unlimited/unknown-length session with no usable lap time yet.
- iRacing's "no time limit" sentinel (~604800s / one week) is treated as
  unlimited, matching `SessionFormat.TimeRemaining`.

**Known limitations:**
- No per-stop split for multi-stop strategies — "Add" caps at a tankful and
  says how many stops follow (`+1 stop`), but it doesn't yet plan the litres for
  each individual stop across the run.
- Safety margin defaults to 0.5 laps; configurable 0–5 in Settings.
- Demo mode always simulates a short (~4 minute) timed race so the margin
  reads comfortably positive; the red "short" state is real code but isn't
  exercised by the demo without editing `SimulatedTelemetrySource`.

#### Setup strip — `SetupReminderTracker`, rendered by the fuel widget

A reminder, not a data readout: it exists to catch the "raced on the low-fuel
qualifying setup" mistake — forgetting to load the race setup before Qualifying
or Race starts.

This **was a widget of its own** (`SetupWindow` / `SetupViewModel`) until it was
folded into the fuel panel. It spent a whole window's worth of chrome — border,
shadow, header, connection dot — on two lines of text, and it says the same kind
of thing the fuel widget does ("what is my car running"), read in the same place
(the pits, not at speed). `SetupViewModel`'s logic moved into `FuelViewModel`
verbatim; `SetupReminderTracker` in `Core` is untouched.

`WidgetIds` no longer lists `"SetupWindow"`. A `settings.json` written before the
merge still carries its keys — every per-widget map is read by lookup, so the
stale entries are simply never consulted.

**Displayed fields** (one line, below the fuel figures, above nothing):
- A session-type chip (e.g. "RACE", "QUALIFY", "PRACTICE") — amber when the
  session is a Qualify or Race, neutral grey otherwise, so even without the
  flash a glance tells you whether the setup matters right now.
- The currently loaded setup file name (iRacing's `DriverSetupName`, `.sto`
  extension stripped by `SetupFormat.DisplayName`).
- A "MOD" tag when `DriverSetupIsModified` is set — the loaded setup has been
  changed since it was last loaded/saved. (Was "MODIFIED"; shortened to fit the
  single line.)

**Switching it off:** `OverlaySettings.ShowSetupReminder` (Settings → Tuning,
"Show the setup reminder on the fuel widget"). Defaults to **on**, including for
a settings file written before the property existed, so the merge doesn't
silently take the reminder away from anyone who had the widget. Off hides the
strip *and* suppresses the flash — `FuelViewModel.ShouldFlash` is gated on the
setting as well as the tracker, so switching it off mid-pulse stops the
animation rather than waiting for the window to expire.

**The flash:** the whole *fuel* panel pulses a soft amber wash (`#00FFB03D` ↔
`#70FFB03D`, 0.7s each way, looping) for the first 60 seconds of any session
whose type contains "Race" or "Qualif" (case-insensitive — covers "Race",
"Heat Race", "Qualify", "Open Qualify", "Lone Qualify"). It does **not**
flash for Practice or Warmup. `SetupReminderTracker.Update` is fed every
telemetry frame and detects the session transition by watching
`TelemetrySnapshot.SessionNum` change; the flash window is measured relative
to `SessionTimeSeconds` at that transition, so it's correct whether
`SessionTime` is session-relative or cumulative. Launching the overlay
*during* an already-running Qualify/Race session still flashes immediately
(there's no "already seen it" state carried across app restarts).

Implementation note: the flash animates a `ColorAnimation` targeting the
implicit style-owner element via a property path
(`(Border.Background).(SolidColorBrush.Color)`) rather than
`Storyboard.TargetName` — WPF doesn't allow a `Style`'s triggers to target a
sibling-named brush by name, only the element the style is attached to (or
elements inside a `ControlTemplate`). Verified by sampling the same pixel
from two screenshots ~0.7s apart and confirming the RGB value actually
changed, since a single static screenshot can't prove an animation is
running.

**Known limitations:**
- The flash window defaults to 60 seconds; configurable 5–300 in Settings.
- No acknowledge/dismiss action — the flash simply times out. (Deliberate:
  the request was for a passive visual reminder, not an interactive one.)
- Demo mode starts already in "Race" (matching the existing fuel-strategy
  demo scenario) so the flash is visible from app startup; use the dev
  panel's "Cycle session" button to see Practice → Qualify → Race
  transitions and re-trigger it on demand.

### Pit window — `Core.Strategy.PitWindowCalculator`

A strip on the fuel widget naming **when** the next stop can be taken, in the
lap numbers already on the driver's own dash. The rest of the widget says how
much to add; this is the other half of the question.

```
PIT WINDOW   L16 – L24                     opens in 3
```

Two edges, both arithmetic over figures the widget already measures:

- **Opens** at the earliest lap from which one fill still reaches the finish.
  Stopping before it means the fill needed is bigger than the tank holds, so a
  tankful has been thrown away. Derived by rearranging the same inequality the
  **Add** figure solves — `lapsLeftAfterTheStop × burn + buffer ≤ capacity` —
  and it carries the *same* half-lap safety buffer, so the two can never
  contradict each other on screen.
- **Closes** at the last lap the fuel in the tank can complete.

**The closing edge uses the lap fraction** (`LapDistPct`), not just
`fuel ÷ burn`. Laps-in-the-tank is measured from wherever the car is on the lap,
so a naive floor drops the closing lap by one part way through *every* lap as
the fuel for the metres already driven disappears. Subtracting the rest of the
lap in progress makes both terms shrink together, and the edge only moves when
the burn average does — the same anti-flicker discipline as the standings'
time-derived laps-down.

**The countdown names the edge it counts to** — "opens in 3" before, "closes in
3" inside, "closes this lap" on the last one. The same number is opposite advice
on either side of the window, so the verb carries the meaning, not the figure.

**No colour.** Both edges are arithmetic, not a warning, and amber on this
widget is already carrying "in the pits", "places lost at a stop" and the setup
flash.

**When it's absent:**
- While the tank reaches the finish — there's no stop to place, the same
  suppression the push-or-save strip uses.
- Without a tank capacity, exactly as the tank gauge degrades: the opening edge
  would otherwise be a guess at how big a fill can be.
- Without a burn average, a race length, or a lap number (before the green).
- When a fill can't cover a lap — a guard against a capacity arriving in the
  wrong unit.

**Multi-stop races** get the *next* window. When a single fill was never going
to reach the flag, there is no earliest useful lap — stopping now wastes nothing
you were going to use — so the window opens immediately and is bounded only by
the tank, with the **Add** figure's `+n stops` note carrying the rest.

`render.ps1 fuel-window` stages a one-stop race whose window hasn't opened yet;
`fuel-save` and `fuel-multistop` show the open and the multi-stop cases.

### Stint plan — `Core.Strategy.StintPlanner`

A line under the pit window naming **where the rest of the stops fall**, in lap
numbers and litres. The `+n stops` note beside **Add** could always count them;
this places them.

```
PIT WINDOW   L13 – L24                    closes in 11
STOPS   L24 · 65L   L49 · 65L   L74 · 16L
```

**The rule is the engineer's one**: run every stint as long as the fuel allows,
and take only what's needed at the last stop. Stopping earlier than you must
either adds a stop or throws away fuel you already paid to carry, so the latest
legal lap is the plan and every earlier lap is a choice the driver makes against
it.

**Built on the pit window, not beside it.** The first stop lands on the window's
own closing lap — the last lap the fuel in the tank completes — so the two lines,
drawn six pixels apart, can never name different laps for the same stop. Every
stint after it is a tankful at the measured burn, less the same half-lap buffer
the **Add** figure reserves. It refuses in exactly the cases the window refuses
(no burn, no capacity, no race length, no lap number, a tank too small for a
lap), because it *is* the window plus arithmetic.

**Whole litres.** A fill two stops out is a plan, not a reading; printing
`65.00` would dress it up as a measurement. `UnitFormat.FuelWhole` converts to
gallons at format time like every other fuel figure.

**Only from two stops upward.** A one-stop plan would repeat the closing lap on
the line above it and the **Add** figure on the line above that. The strip earns
its space when there is a *sequence* to see.

**Only the next few.** Three stops when that's all there is, otherwise two and a
`+n more` count — a twelve-hour race has thirty stops in it and a strip listing
them is a spreadsheet. Nothing is hidden without saying so.

`render.ps1 fuel-stint-plan` stages a three-stop endurance race, which is also
the widest line the strip can draw; `fuel-multistop` shows the two-stop case.

### Stint outlook — `Core.Strategy` (`StintPaceTracker` + `StintOutlookPlanner`)

The other half of *when to stop*. Everything above it on the widget is about
fuel; this is about the tyres and the clock — which way this stint's lap times
are going, and how long staying out keeps being worth it.

```
STINT   +0.18s/lap                       worth ~18 laps
lap 12 · 12 laps fitted · vs 29s to pit
```

**Called `STINT`, not degradation, and that is the honest part.** The slope
through a stint is two effects pulling against each other: tyres going off make
laps slower, a tank emptying makes them faster. Separating them needs a
seconds-per-litre-of-*weight* figure the sim never publishes — and inventing one
is the move this project doesn't make ([ROADMAP rule 3](ROADMAP.md#how-something-gets-on-this-list)).
So the readout is what was measured: the driver's own lap times, and which way
they're moving, checkable against their own timing screen a lap later.

That the two are mixed makes a *losing* reading **conservative rather than
misleading** — fuel burn-off has been flattering the later laps the whole time,
so if the line still slopes up, the tyres are giving away at least that much.

**The sign is the reading.** `-0.04s/lap` says the stint is still coming to the
driver and there is nothing to fix; `+0.18s/lap` says it's going away. Same
magnitude, opposite calls, so the sign is never dropped — the same rule the
delta bar follows, and the same two decimals.

**`worth ~n laps`** is the second half, and it follows from two measured
numbers. A stint losing `r` seconds a lap has by its `n`th lap given away
`r · n(n−1)/2` against the pace it started on; set that equal to the learned pit
loss and solve for `n`. Past that many laps, staying out has cost more than
stopping would have. **The assumption is stated**: it treats a stop as resetting
the car to the pace this stint began at, and the working line shows the pit loss
it spent, exactly as the pit-exit strip does.

**Refused more often than answered:**
- Fewer than **six clean laps** in the stint — a slope through four points is a
  coincidence, the same bar the save-cost fit sets.
- Laps more than **5%** off the stint's best are dropped: traffic, a mistake or a
  spin late in a stint would invent a degradation that isn't there. It doubles as
  a bound on how steep a reported trend can get.
- Trends under **0.03 s/lap** aren't reported at all. That's a materiality floor,
  not a rounding one: across a twenty-lap stint it's half a second, inside the
  scatter the outlier filter is already wading through.
- No `worth ~n` while the laps are getting **quicker** (nothing is being given
  up), or before the lane's cost has been learned.
- No `worth ~n` further than **one whole observed stint** past the laps actually
  driven — the same extrapolation limit the push-or-save fit applies.
- **Everything is thrown away** at a pit stop, a tow, a lap counter going
  backwards, or a session change. The laps before a stop describe tyres that
  aren't on the car any more.

**No colour.** Getting slower through a stint is what tyres do, not a warning,
and the sign already says which way it's going.

`render.ps1 fuel-stint` stages a stint going away at 0.18 s/lap against a learned
29 s stop. The demo can't produce this one on its own, which is the tracker
working: every demo lap takes exactly the same time, so a slope through them is
correctly nothing at all.

### Pit-exit projection — `Core.Strategy` (`PitLossTracker` + `PitExitProjector`)

A strip at the bottom of the fuel widget answering the question the rest of that
widget can't: not *can I reach the finish*, but *what does stopping cost me*.

```
IF YOU PIT NOW   P12 ▼6                       costs 29s
19.4s behind #63 · 33.9s clear of #33
```

**`PitLossTracker` — learning what a stop costs here.** The figure can't be
computed: iRacing publishes a pit speed limit but no pit-lane length, and the
loss also depends on where entry and exit rejoin the racing line. So it's
measured — and measured from **the whole field, not just the player**, because a
number that only arrives after your own first stop arrives after the decision it
was meant to inform.

The measurement is a car's growth in `F2Time` (time behind the session leader)
across its visit to pit road, which is exactly "how far back did the stop drop
them" in the same currency the projection then spends. Wall-clock time in the
lane would need the racing-pace time for that stretch subtracted back off;
`F2Time` has already done that subtraction, because it's measured against cars
that stayed out.

- A stop is only counted when **both** pit-road edges were seen. A car already in
  the lane when the app started watching has no "before", and measuring from the
  first in-lane frame would report a fraction of the real loss — the stop would
  look cheap, the one direction the error must not go.
- Entry is the last `F2Time` seen **on track**, not the first in-lane value:
  `F2Time` is already climbing by then.
- Median of the last 12 stops, not a mean — one stop ruined by a queue or a slow
  release must not move the number the driver acts on.
- Losses outside 5–120 s are discarded as drive-throughs, pit-road cuts, damage
  repairs or a car sat out a session. The bounds are wide on purpose: they reject
  non-stops, they don't nudge the figure toward what a stop "should" cost.
- Needs **3 stops** before it reports anything, and resets on session change — a
  practice lane and a race lane are not the same measurement.
- A disconnect mid-stop drops that car's history rather than banking a
  half-measured stop when it reappears.
- `F2Time` of 0 is kept, not treated as missing: that's the leader, who pits like
  everyone else. Negative means "no classified gap yet" and is ignored.
- **Two buckets, split by the flag flying at pit entry** — green and full-course
  caution. See [Caution stops](#caution-stop-price--corestrategycautionstoppricer)
  below; each learns on its own and neither pollutes the other.
- A stop measured **across a flag change** is discarded entirely. A caution thrown
  mid-service compresses the whole field toward the stopped car; a restart while
  it's in the box spreads the field back out. Either way the two ends of the
  measurement are taken against fields of different shapes, and the answer belongs
  to neither bucket.

**What it deliberately doesn't do** is split the drive-through from the time
stood still. That split needs a fuel fill rate the sim never publishes, so the
service half would be a constant nobody could check — and the projection's whole
claim is that every part of it is measured. Instead the observed total is
reported, and **shown on the widget** ("costs 29s") so the driver can see the one
learned number the answer is scaled by.

**`PitExitProjector` — reading off where you land.** Adds the pit loss to the
player's `F2Time` and counts who ends up on each side. Because every car's
`F2Time` is its time behind the leader, the difference between two cars' `F2Time`
is the gap between them — the same derivation the standings uses for every gap
and interval it shows.

Working in `F2Time` rather than lap counts is what makes lapped traffic behave: a
car a lap down already carries a whole lap time in its `F2Time`, so it sorts
behind the player without laps ever being counted separately. That's the same
time-based reasoning that keeps the standings' laps-down from flickering.

**Displayed fields:**
- **Projected class position** ("P12") — your class is your race; the overall
  position is computed too but isn't shown, to keep the line to one figure.
- **Places given up** ("▼6"), amber — the same hue the relative uses for a place
  you lose. Absent when the stop costs nothing, because "▼0" is a figure to read
  and then dismiss.
- **The pit loss spent** ("costs 29s"), whole seconds — a learned median quoted to
  a tenth would claim a precision it doesn't have. Reads "costs 11s under yellow"
  when the caution figure was the one available: under a caution this roughly
  halves, and a number that changes that much without saying why reads as a fault.
- **Who you'd land between** ("19.4s behind #63 · 33.9s clear of #33"), each gap
  with its unit and the car it's measured against. Degrades to "still leads the
  class", to just one side, or to "clear track".

**Known limitations:**
- **It projects against the field as it stands right now.** It can't know who else
  is about to stop, and everyone's stop moves everyone else. This is the same
  limitation every pit-exit tool has, and it's why the strip reports the gaps it
  used rather than only a position.
- Race sessions only. Outside a race `F2Time` carries a best lap time rather than
  a gap to the leader, which would project nonsense — so the strip is absent.
- Nothing is shown until 3 stops have been observed. Early in a race, or in a
  small field where nobody has stopped, the strip simply isn't there.
- Service time is whatever the field has been taking, not what *your* stop will
  take. A splash-and-dash when the field is changing tyres will beat the
  projection; a tyre change when the field is splashing will miss it.
- The demo can't produce it (its one pitted car never leaves the box), so
  `render.ps1 fuel-pit-exit` stages three real pit-road crossings on a warmed-up
  demo frame and runs them through the real tracker, projector and bindings.

### Rivals' stops — `Core.Strategy.RivalStopProjector`

The same arithmetic pointed the other way. The strip above says what stopping
costs *you*; this says what it would cost the people you're racing — which is
what decides whether the car you're covering can undercut you at all.

```
IF #56 PITS NOW  29s behind you
#5 rejoins 35s behind · costs them 29s
```

**It needs no rival fuel data**, which matters because the sim publishes none.
Nothing here guesses when they'll stop or how much they'll take: a rival's gap
is the difference in `F2Time`, and their stop adds the same field-learned lane
cost to theirs, so the answer is `gap + pitLoss` — true whenever they choose to
go.

**The nearest rival ahead leads**, because covering an undercut is what this is
for; the nearest behind takes the working line. With nobody ahead in class the
question turns round — *can they jump you by stopping first* — and the car
behind becomes the headline. A list of twelve would be a spreadsheet, not a
call.

**"Ahead of you" is the interesting answer.** A rival far enough up the road
that even a stop leaves them there is the version that says *stop covering
them*, so the side is spelled out rather than left on a minus sign.

**When it's absent:** outside a race, before three stops have taught the lane's
cost, with nobody in the player's class carrying a classified gap, or for a car
without a roster number — the whole strip names the car, so one that can't be
named is skipped rather than allowed to shadow one that can. A rival **already
in the lane** is skipped too: they're taking it, and their gap is already moving
at pit-lane speed, so adding a whole lane cost on top would count it twice.

The lane cost sits on the working line rather than beside the headline: the
caption already carries a car number, and the two together left the answer
nowhere to be drawn. It is **not** qualified with "under yellow" the way the
player's own strip is — the line already runs to the panel's width with a second
car on it, and adding the words trimmed the cost off the end. The qualifier is
said once, three lines above, beside the same figure.
`render.ps1 fuel-pit-exit` shows it under the player's own projection, off the
same three staged stops.

### Caution stop price — `Core.Strategy.CautionStopPricer`

A stop under a full-course caution costs a fraction of a green-flag one, and
taking it is the biggest single strategy swing in any race that has cautions.
The strip appears **only while a caution is actually flying**:

```
PIT UNDER YELLOW  11s                            saves 18s
vs 29s green · 5 caution stops
```

**Both figures are measured, so the saving between them is too.** `PitLossTracker`
keeps two sample buckets, decided by the flag at pit entry; the strip is that
subtraction and nothing else. No fill rate, no pace-car speed, no constant.

**Only `Caution`/`CautionWaving` count** — not the plain and waving yellows that
`SessionFlagResolver.Resolve` folds in with them. At a glance those all mean
"lift", but for strategy they don't: a sector yellow leaves the rest of the field
at racing speed, so stopping under one costs exactly what stopping normally does.
`SessionFlagResolver.IsFullCourseCaution` is the narrower test.

**The caution bucket filters differently.** Green discards anything under 5 s as a
car that never really stopped; under a caution a 3 s stop is the whole point of
the feature, so the time floor would throw out exactly the samples wanted. What
separates a service stop from a car cutting through the lane there is that it
**stood in its box** (`CarTrackSurface.InPitStall`), which the sim publishes
directly. Green keeps its existing floor untouched, so nothing that already
worked depends on the new signal.

**While a caution is priced, both "if you pit now" strips spend that figure** and
say so — otherwise the widget would claim a stop costs 29 s three lines under a
strip saying it costs 11. The stint outlook and push-or-save above deliberately
keep the green figure: those are horizon questions about a race that will go
green again, not about the next thirty seconds.

**When it's absent:**
- No full-course caution flying. Outside one there is no decision, and a caution
  price under green would be a number waiting for a use rather than a call.
- Fewer than 3 stops seen under a caution. In practice this means **the first
  caution of a race, until the lane fills** — the samples arrive in a bunch,
  because a caution empties the field into the pit lane at once, but they arrive
  after the flag. Pricing it off the green figure meanwhile would say a yellow
  stop costs about twice what it does, so the strip stays silent instead.
- Series without full-course cautions (most road racing) never fill the bucket at
  all. The cost of that is zero: the strip simply never appears.

**"saves 18s" is dropped** when the green cost isn't learned yet, and when the
caution stop isn't actually cheaper — "saves -2s" is a figure to decode, and the
cost above already says everything there is to say. The sample count travels on
the working line because 3 stops and 12 are different degrees of confidence in
the same number, and that's the only place to tell them apart.

**The caption is amber and the figure is not.** Amber here is the flag's own
colour — the one meaning of it a driver owns without being taught, since iRacing
is waving it at them while they read this — and the caption is the part that says
a caution is out. The number is a pit loss in seconds exactly like the three
above it; colouring it apart would imply it were a different kind of quantity.

`render.ps1 fuel-caution` stages three green stops and then three under caution on
a warmed-up demo frame, so the saving on screen is a real subtraction of two real
medians.

### Push-or-save tradeoff — `Core.Strategy` (`SaveCostTracker` + `FuelSavePlanner`)

A strip on the fuel widget that prices the two ways out of being short on fuel,
both in seconds, so they can be compared at a glance.

```
SAVING COSTS   7.1s                        vs 29s to pit
0.5s/lap slower for 14 laps · splash ~24s
```

The widget already showed a **save target** ("SAVE TO 2.10 /lap"). What it never
said was what driving to that number costs — so a driver could see the target and
still have no idea whether saving beat simply stopping. This answers that, and
answers it with the pit loss the pit-exit strip already learned.

**`SaveCostTracker` — learning what saving costs *this* driver.** How much a
lift-and-coast costs depends on the car, the track, the tyres and the driver, so
there is no constant to look up. It's measured: every completed clean lap
contributes one point of `(litres burned, lap time)`, and the least-squares slope
through the window is the exchange rate — **seconds of lap time per litre per
lap**.

- Window of the last **12 laps** — a stint's worth, since tyres go off and the
  track rubbers in.
- Needs **6 clean laps** in the window. A slope through four points is a
  coincidence.
- Lap detection mirrors `FuelCalculator` (single clean lap step, no mid-lap refuel
  over 0.2 L, re-baselines on a lap-counter decrease), and additionally drops any
  lap that **touched pit road** — an in- or out-lap is neither a normal burn nor a
  normal lap time. A lap that *starts* in the lane is dropped too.
- Laps slower than **105%** of the window's best are discarded as traffic, a
  mistake or a spin. Such a lap burns less fuel *and* loses time, which is the
  exact opposite of the relationship being measured — one of them can flip the
  slope's sign on its own.
- The burn range has to be **≥ 6% of the mean burn**. Below that every lap was
  driven the same way, and the slope is lap-time noise divided by almost nothing.
- The **sign is checked, not assumed**. Burning more means driving harder, so lap
  time should fall as litres rise; a fit that comes out the other way is noise
  winning, and the tracker reports nothing instead.
- Those last two guards jointly bound how steep a reported rate can get: no kept
  lap is more than 5% off the best, so the fit has only that much lap time to
  spread across a burn range that must be real. A wild exchange rate has nowhere
  to come from.

**`FuelSavePlanner` — pricing the choice.** Takes the `FuelStrategy` (save target,
laps remaining, whether saving is needed at all), the current burn, the learned
exchange rate and the learned pit loss:

- Cost per lap = exchange rate × (current burn − save target).
- Total = cost per lap × whole laps remaining — **the figure that compares with a
  stop**.
- Returns nothing while `WillFinish` is true. Making it on what's in the tank is
  not a decision, and the strip only exists while there is one.
- Returns nothing when the target is **more than one observed burn range below the
  leanest lap driven**. Past that the slope would describe driving nobody has
  done, which is how a measured number turns into a modelled one.
- No verdict is returned. Two numbers in the same unit are the sentence; a
  recommendation would only hide which of them was doing the work.

**The third way out — `splash ~24s`.** Real races trade a full stop for a short
splash far more often than they trade it for either extreme, so that middle
option is priced too. The sim publishes **no fill rate**, so the stationary half
of a stop cannot be computed — but the **quickest stop the field has actually
made** (`PitLossTracker.FastestLossSeconds`) is a measurement of what a short
stop costs here, and that is the figure quoted. Minimum rather than median on
purpose: the median is a typical *full* service, which is the wrong thing to
price a splash against.

It only appears when both gates pass:
- The fill being priced is **≤ 25% of the tank**. Beyond that, quoting the
  field's quickest stop would be quoting somebody else's short stop against your
  long one. No tank capacity means no splash figure, the same silence the gauge
  and the pit window keep.
- The field's quickest stop is at least **2s** under its typical one. Under that
  the lane simply doesn't vary here, and "stop" and "splash" are the same call
  written twice.

The `~` is load-bearing. This is a stop somebody else made standing in for one
nobody has measured — not a number computed from a rate the sim never gave.

**Displayed fields:**
- **Total cost of saving** ("7.1s") — a tenth below ten seconds, whole seconds
  above. Quoting "34.2s" against a pit loss shown as "29s" would claim a precision
  neither estimate has.
- **The alternative** ("vs 29s to pit") — omitted until 3 stops have been observed.
  The strip still prices saving in that case; it just has nothing honest to weigh
  it against yet.
- **The working** ("0.5s/lap slower for 14 laps · splash ~24s") — the rate with
  its unit and the laps it runs for, which is the part a driver can check on the
  next lap, plus the splash when there is one. The splash rides here rather than
  beside the pit figure because the headline row has no width left for it.
- **No colour and no toggle.** A hue here would collide with the green/red the
  margin badge owns, and the strip is either a live decision or it isn't on
  screen — the same reason the pit-exit and traffic strips carry no setting.

**Known limitations:**
- **It can only price saving once you've varied your burn.** A driver who has
  driven every lap identically gets no strip, because their own laps genuinely
  haven't said what saving costs them. That is the honest state, not a gap.
- The exchange rate is a straight line through a stint. Real fuel saving isn't
  linear at the extremes — the last tenth of a litre costs more than the first —
  which is why the planner refuses to read far past the observed range.
- The headline still prices saving as *removing* the stop; the splash figure sits
  alongside it as a third option rather than being folded into the comparison.
  ("Add" upstream caps at a tankful and flags `+1 stop` in a multi-stop race, but
  this strip prices a single remaining stop.)
- The splash figure is somebody else's stop. If the field's quickest was a car
  taking nothing at all, it's a floor rather than an estimate — which is what the
  `~` says and why the typical loss stays on screen beside it.
- Both halves are estimates of *typical* behaviour: the pit loss is what the field
  has been taking, not what your stop will take (see the pit-exit strip's
  limitations), and the save cost is your recent laps, not this one.
- The demo can't produce it — its race is comfortable and its lap times don't
  respond to burn — so `render.ps1 fuel-save` stages a ten-lap stint plus three
  pit-road crossings and runs them through the real trackers, planner and
  bindings. Those three stops cost 29s, 31s and 24s rather than matching, so the
  splash figure has something to be quicker *than*.

### Radar — `RadarWindow` / `RadarViewModel` + `Core.Radar`

A top-down proximity radar, LMU-style: the player car sits dead centre facing
up, with the nearby field drawn as car icons at their real positions relative to
you — **angled to match the track**, so a car alongside through a corner leans
the way the corner does. The whole widget **hides itself when nobody is near**
and reappears the instant a car comes into range.

**Layout:** a fixed 150×240 field (`RadarLayout`). Unlike every other widget the
radar is **chrome-free** — no panel, no border, no background, just marks floating
over the track — because it lives in the driver's forward view where a box would
occlude more than it explains. Its one piece of furniture is a dashed line level
with the player's axles, to judge overlap against. Still borderless/topmost/
draggable/resizable. **No header label** — a radar is self-evident. Fixed position on first
launch (`Left=600, Top=470`, right column).

**How it works — reconstructing positions iRacing won't give you.** iRacing's
telemetry exposes each car's `LapDistPct` (how far round the lap it is) but *no*
world position or heading for other cars — only the **player's** heading
(`Yaw`). So the radar learns the track's shape from the player's own driving and
reuses it to place everyone else. Pure, tested logic lives in `Core.Radar`:
- **`TrackMap`** records the player's heading into 720 buckets keyed by
  `LapDistPct`, filling every bucket driven through between samples (so one clean
  lap maps the whole track, not several). A large forward jump — teleport, tow,
  reset — fills only the current bucket, so it can't smear a false line. It
  reports `IsReady` once ≥55% of the lap is mapped (about one lap).
- **`RadarGeometry`** walks that heading table from the player's `LapDistPct` to
  another car's, integrating the track's curve, to recover the car's position
  (`RightMeters`/`ForwardMeters`) **and** orientation (`RelativeAngleRad`) in the
  player's local frame. On a straight the walk is a straight line (cars sit
  directly ahead/behind, parallel); through a corner it bends, so the car ends up
  off to the side and rotated.
- **`RadarCalculator`** builds the `RadarBlip` list for every rostered car within
  range (`DefaultRangeMeters` = 40 m along the track, configurable 15–200 m via
  `WidgetTuning.RadarRangeMeters`), excluding pit and pace/spectator cars, then
  grading each side's danger (see below).
- **`TrackLengthParser`** turns iRacing's `WeekendInfo:TrackLength` (`"3.70 km"`,
  occasionally miles) into the metres the geometry needs.

`RadarViewModel` owns the `TrackMap`, feeds it the player's heading each frame
(only while on track and moving >3 m/s), runs the calculator, and maps metres to
canvas pixels in `RadarBlipViewModel` (fixed-size icons, positions scaled).
Blip slots update in place — the collection only resizes when the number of
nearby cars changes.

**The canvas scales to the range, not the other way round.** `RadarLayout` is a
240 px-tall window on screen and the range is a setting, so the scale is derived
(`RadarLayout.ScaleFor`) as "the range fills the canvas": a car at the limit of
range always sits exactly at the top or bottom edge, whether the range is 15 m or
200 m. This is also what makes the lateral axis readable — the separation the
danger model grades is only a few pixels wide if the scale is set for a range
nobody asked for. The canvas is 234 px wide because that is the widest a car can
ever be placed: lateral offset comes from walking the learned track shape, so it
is bounded by the arc walked, which the calculator has already bounded by the
range. Nothing is ever clipped off the side, at any range setting.

**Visual behaviour:**
- The widget is visible only when there's something to show: the positional radar
  once the track is mapped and a car is in range, the spotter fallback (below)
  during the first lap, or a small "radar" placeholder before the sim reports (so
  the auto-hiding widget can still be dragged into place).
- **Traffic is white, you are green, danger is red** — three colours, one meaning
  each. Opponents are deliberately *not* class-coloured here (they are in the
  standings and relative widgets): at a blind-spot glance "is that me or them"
  beats "what class is that", and a green-class opponent next to a green player
  mark was genuinely ambiguous. (The colour-blind palette moves the danger glow
  to a hot orange-red that stays bright under protanopia — see the
  [colour-blind palette section](#colour-blind-palette-coretheme-servicespaletteservice).)

**Proximity glow.** The thing you actually read at speed is a red glow off the
door on the side a car is on, fading with how much it matters rather than blinking
on and off at a threshold. `RadarDanger` (pure, tested) grades each side 0–1 from
the blips: intensity peaks with a car level and close alongside, and falls to zero
past 9 m lateral or 7 m longitudinal. Crucially it ignores cars within
`MinLateralMeters` (1.2 m) of your own line — a train running nose-to-tail on the
racing line is queued traffic, not a side-by-side, and grading it as danger lit
both glows solid for whole laps in the first pass.

**Cars the geometry can't place.** The walk derives lateral offset from a car's
*along-track* offset bent through the track's shape, so a car genuinely level with
you has almost the same `LapDistPct` and lands on the centreline whatever lane it
is really in — indistinguishable from an empty mirror, and on a straight that is
every side-by-side car there is. The radar admits this rather than drawing the
guess as confidently as a measurement. A blip closer than a car's width
(`RadarDanger.MinLateralMeters`) while inside the overlap box is treated as the
geometry saying *I don't know*, and iRacing's own `CarLeftRight` spotter — the only
real lateral information the sim gives — is consulted:
- **Spotter names one side and exactly one car is stacked**: the blip moves to the
  centre of that lane (`RadarDanger.NeighbouringLaneMeters`, 3 m). Coarse on
  purpose — the sim reports a side, so the blip claims a side and nothing finer.
- **Two stacked cars, or cars reported both sides**: the spotter names a *side*,
  not a *car*, so the attribution is ambiguous. Nothing is moved; the blips are
  flagged `LateralUnresolved` and drawn at 45% opacity — present, plainly less
  certain than the marks around them — while the glow still fires on every side
  reported. An unknown side is not an absent car.
- **Spotter says `Clear`**: that is an answer, not an absence of one. Nobody is
  alongside, so a car on the centreline really *is* queued in your lane; it is left
  alone and grades no danger.

Unresolved cars are graded for the glow as if in the neighbouring lane — the same
assumption used to place an attributable one — so resolving the ambiguity changes
where a blip sits, never how hard the glow burns. Cars outside the overlap box
aren't a side-by-side question at all and keep their geometric placement, so the
corner-angled read of the field ahead is untouched.

**First-lap fallback.** Until `TrackMap.IsReady`, there's no shape to place cars
against, so the widget falls back to iRacing's coarse `CarLeftRight` spotter
signal, via `RadarFormat`'s `HasCarLeft`/`HasCarRight` classifiers. It drives the
same glow at full strength with no blips — same visual language, less detail —
rather than a separate set of blocks. Once the lap is mapped, the positional radar
takes over.

**Known limitations:**
- **Needs ~one lap to learn the track** (per session / track). Before then it's
  the coarse left/right fallback.
- **Lateral offset for a car level with you isn't measurable**, on a straight or
  anywhere else — there is no per-car lateral telemetry. The spotter covers the
  case (above), but only as far as the sim's own resolution goes: one side, no
  distance, and no answer at all when two cars are stacked or cars are reported
  both sides. The angle the geometry *can* show is still correct.
- **Left/right handedness assumes iRacing's `Yaw` is anticlockwise-positive**
  (standard, and what the geometry expects). Worth a live confirmation against the
  sim that a car actually on your left shows on your left — if mirrored, it's a
  one-line sign flip in `RadarBlipViewModel`/`RadarGeometry`.
- No audio cue — visual only.
- Demo mode synthesises a circuit (`SimulatedTelemetrySource.DemoHeading`, 3000 m
  — a full turn over the lap plus a three-lobed weave, so it is a closed lap with
  real corners) and seats the field in a pack around the player, so the radar
  populates with visibly angled cars; the dev panel's "Cycle radar" button still
  steps the `CarLeftRight` fallback through its states.

### Track map — `TrackMapWindow` / `TrackMapViewModel` + `Core.Map`

The circuit seen from above with the whole field placed on it, so a glance
answers *where is everyone* — where the pack has strung out, which way a rival
went, how much clear track is ahead — as against the radar's *who is beside me
right now*.

**No track database.** Both competitors ship a track map and both need a stored
outline per circuit; ours is walked out of the shape the radar already learns
from the player's own driving, so it is never missing a track and never stale
after a resurface. The cost is the first lap, which the widget spends saying so.

**Layout:** a 208 px square canvas in the standard panel, with the usual `TRACK`
caption and connection dot. Square because the outline is scaled uniformly into a
unit box — a rectangle would only add blank space on one axis for every circuit
whose proportions don't match it. Fixed position on first launch (`Left=1180,
Top=470`).

**Ships off by default.** With the delta, the track map is the second opt-in
widget: it's the least decision-dense panel — the shape of the field at a glance,
not a call to make — and unlike the radar it doesn't hide itself when it has
nothing to say. So it stays out of the default layout (standings + relative +
fuel, with the radar self-hiding) and is one tray click away for the drivers who
want it. Its key is in `OverlaySettings.DefaultOffWidgets`, so an absent settings
key hides it on a fresh install and for an existing file alike.

**How it works.** `Core.Map` is pure and tested:
- **`TrackOutline.Build`** walks the learned `TrackMap` (the radar's, shared by
  type not by instance — each view model owns one): a heading plus a distance is a
  step, so one step per bucket traces the outline of the track itself. Two
  corrections make the trace presentable. **Closure** — small heading errors
  accumulate over a lap, so the raw walk ends short of where it started; the miss
  is spread back over the lap in proportion to distance travelled (the surveyor's
  compass rule), which shuts the loop without visibly bending any one part of it.
  **Normalisation** — the result is scaled *uniformly* and centred into the unit
  box; a circuit stretched to fill a square stops being the circuit the driver
  knows, and the spare space either side of a long thin track is the honest cost
  of that. `At(lapDistPct)` interpolates between buckets, so a car crosses the
  drawn line smoothly rather than snapping. It also holds a **higher readiness bar
  than the radar**: 90% of the lap, not `TrackMap.IsReady`'s 55%. The radar only
  ever looks at the stretch around the player, which is always learned; the
  outline draws the whole lap, where an unlearned bucket is filled from the
  nearest heading that was — so a half-mapped lap comes out as a real-looking
  circuit with a straight line through everything not yet driven. A single clean
  lap fills every bucket, so the extra wait is the back half of the out-lap.
- **`TrackMapCalculator`** picks the field: everyone in the roster who is in the
  world, with pit-lane cars **kept and flagged** (unlike the radar, which drops
  them — "my rival is in the lane" is exactly what the map gets glanced at for).
  The player is placed last in the list so their mark draws on top.
- **`TrackMap.Reset`** clears the learned shape; both this widget and the radar
  call it when the session's track length changes, since the buckets are keyed by
  lap fraction and last circuit's headings would otherwise keep being served.

`TrackMapViewModel` samples the player's heading exactly as the radar does (on
track, >3 m/s), rebuilds the outline when coverage has grown 5% since the drawn
one, and updates car slots in place. The outline is published as a frozen
`PointCollection` — telemetry arrives on a background thread, and an unfrozen
`Freezable` belongs to the thread that made it.

**Visual behaviour:**
- The track is drawn as a dark casing under a grey tarmac ribbon. The casing is
  what makes it read as a circuit rather than a wire: where the lap doubles back
  on itself the two passes stay separate instead of merging into one smudge.
- **Start/finish** is a white tick across the ribbon, square to the direction of
  travel. Without it a closed loop has no anchor and could be any circuit.
- Cars are dots in **iRacing's own class colour** — the same hue they have on the
  standings and relative. Your own car is a size up with the warm amber ring that
  means "this is you" everywhere else in the app. Nothing else is drawn on them:
  at map scale a field of numbered marks is mush, and the shape of the field is
  what the eye is there to pick up.
- Cars **in the pit lane** are drawn at 40% opacity. Their lap fraction runs along
  the lane rather than the racing line, so the mark is a rougher statement than
  the ones around it and is drawn as one.
- **While learning**, the canvas shows the coverage percentage over `LEARNING
  TRACK` instead of a part-drawn circuit. An empty panel reads as a broken widget;
  a number that climbs reads as one doing its job.

**Known limitations:**
- **Needs one lap to learn the track** (per session / track) — a little longer
  than the radar, which starts placing cars at 55% coverage.
- The outline is the *player's line*, not the track's centreline — it is drawn
  from where you actually drove, so a lap with a wide moment leaves a wide corner
  until a later lap overwrites those buckets.
- Cars are placed by lap fraction alone, so **all cars sit on one line**: two cars
  side by side on track are one dot on the map, and a car in the pits is drawn on
  the racing line (faded) rather than in the lane. iRacing publishes no lateral
  position, so this is the same limit the radar hits.
- **No sector or corner labels, no flag state per sector, and no lap-ahead/behind
  distinction** — every car on the map is drawn at its position round the lap
  whatever lap it is on.
- Rendered offscreen for review via `.\scripts\render.ps1 track-map` (finished
  circuit) and `track-map-learning` (the first-lap state).

### Delta — `DeltaWindow` / `DeltaViewModel` / `Core.Delta.DeltaCalculator`

Self-pacing against your own best lap: how far up or down the lap in progress
is, as a signed number over a bar that grows from its centre.

**Ships off by default.** Unlike the other four widgets, the delta bar starts
hidden and is opt-in from the tray menu. It restates a number iRacing already
shows in its own black box, so it earns a standing panel only for drivers who
want it always up; keeping it out of the default layout leaves that layout to
the readouts the sim doesn't already give you. Its key sits in
`OverlaySettings.DefaultOffWidgets` (alongside the track map's), so an absent
settings key hides it on a fresh install and for an existing file alike.

**Layout:** a 176-wide panel in the shared material, on the fuel widget's
10px/6px spacing rhythm. Header (`DELTA` + connection dot/status), the delta at
30px `FontDisplay` centred, a 7px bar, then a footer reading `VS BEST` and the
reference lap time. Default position `Left=600, Top=330`. Fixed width, so
nothing reflows as the number changes sign or the `LAP` chip appears.

**Fields:**

| Field | Meaning |
|---|---|
| Delta | Signed seconds against your best lap this session, two decimals, always signed (`DeltaFormat.Signed`). `—` when there's nothing to report. |
| Bar | Fills from the centre — left/green when up, right/red when down — full at ±1.00s (`DeltaCalculator.FullScaleSeconds`). A white tick marks zero. |
| `VS BEST` | The lap being measured against (`CarIdxBestLapTime` for the player, `m:ss.fff`). |
| `LAP` chip | Present only while the number shown is the finished lap's held figure rather than the live one. Deliberately colourless — green/red already say whether the lap was good. |

**The number is iRacing's, not ours.** The source is the sim's own
`LapDeltaToBestLap` (with its `LapDeltaToBestLap_OK` validity flag), not a
reconstruction from lap distance. The sim already interpolates against the
stored reference lap, and a second opinion would only differ from what the
driver sees in their own black box. Both vars degrade to `0, not valid` on a
build that doesn't report them, which shows nothing rather than a confident zero.

**What `DeltaCalculator` adds** (pure, tested) is the part the sim doesn't do —
making it readable:
- **Hold at the line.** The final delta of a lap is the one moment the number is
  worth reading in full, and it is exactly the moment the sim snaps it back
  towards zero for the new lap. The last live value of the finished lap is banked
  and shown for `HoldSeconds` (5s) instead, flagged by the `LAP` chip. Only a lap
  *gained* counts — a tow or session reset rewinds the lap counter and must not
  read as a lap completed.
- **Suppression** in the pits and out of the car, where a stale delta left on
  screen would be read as live. A held figure is dropped on pit entry too: a lap
  that ends by peeling into the lane is an in-lap, and its result is not news.
- **A deadband** of ±0.05s (`NeutralBandSeconds`), inside which the readout is
  neutral-coloured rather than flickering green/red on hundredths.
- **A session reset**, since a new session means a new reference lap.

**Colour** reuses the app's existing green/red pair — the same one that already
means gaining/losing on the relative's pace trend and the fuel margin — so it
needs no learning.

**Known limitations:**
- **Your best lap only.** iRacing also exposes deltas to the session's fastest
  lap and to optimal (best-sectors) laps; the widget deliberately shows one
  number, because self-pacing is the in-car decision and a second reference
  would need a control to choose between them.
- **No all-time best.** The telemetry has no cross-session personal best, and
  the app doesn't keep its own lap store, so "vs all-time" isn't offered rather
  than being approximated.
- Demo mode synthesises a delta that accumulates across the lap towards a
  per-lap outcome and lands on it at the line, so the hold behaviour is
  exercisable without the sim; it reports "not valid" on lap 1 and in the pits,
  as the sim does.

## First run

### Welcome card — `WelcomeWindow` / `WelcomeViewModel` / `Core.Onboarding.FirstRunTracker`

One dismissible card, shown once, in the pits. The app used to appear and say
nothing at all, which for a product whose pitch is *the decisions are already
made* wasted the first thirty seconds — and left three self-hiding surfaces
(the radar and all three strategy strips) looking broken rather than idle.

The card says three things: which panels are up and how to move and resize
them; that the radar and the strategy calls come and go on their own, so a
panel you can't see isn't a broken one; and that everything else is in the tray
icon, which Windows hides behind the `^` chevron.

**When it shows.** `FirstRunTracker` (pure, tested) is fed every telemetry
frame:

- Only while the player is **in the pits** — on pit road, in their box, or not
  in the car at all (garage, grid screen, spectating). A frame with no entry
  for the player car counts as out of the car.
- **Never after they have left the pits**, for the rest of that run of the
  app. This is the rule that matters: it means the card cannot appear at a
  mid-race stop, on top of the panels being read to decide what to do at that
  stop. Launching the overlay mid-session simply shows nothing, and the card is
  still owed at the next launch.
- Once **dismissed**, or once it has been on screen for 30 seconds of session
  time, it is done permanently — `OverlaySettings.HasSeenWelcome`, so it
  survives updates like the rest of the layout. The 30-second auto-dismiss is
  what makes "never again" independent of the user finding the button. Frame
  gaps over 5 seconds (a paused sim, a session change) don't count as reading
  time.
- The sim closing takes the card down without spending it (`Suspend`).

**Shape.** Centred on the primary display's work area rather than parked in a
corner — the one window in the app meant to be *read* — at the widgets' panel
material and 6px radius, with 12px body copy instead of row text. It is
`ShowActivated="False"`: it's the only window the app raises while the sim is
already running, and activating a topmost window over a fullscreen game is how
you get alt-tabbed out of one. Its position isn't persisted; it re-centres
whenever it appears or the UI scale resizes it.

**Wiring.** It joins the widget list (so it gets telemetry and the shared UI
scale) as `ShowsOnDemand`, which excludes it from the settings pass, the tray
toggles and layout persistence — the composition root shows and hides it from
the view model's `CardVisibilityChanged`. The window is only built at all when
the card is owed, so after the first run it doesn't exist. Demo mode always
builds it, since the demo driver is on track from the first frame and the dev
panel's *Show welcome card* is the only way to see it in a running app;
`render.ps1 welcome` is the other.

## Telemetry & session data (`Core.Telemetry`, `Core.Session`)

**`TelemetrySnapshot`** — one frame, normalised to the overlay's units
(metres/second, litres, Celsius). Required fields: session time/num/time
remaining/laps remaining, player lap/fuel/speed/gear/on-track flag, player
car index, air/track temp, wetness, brake bias %, incident count,
`CarLeftRight` (near-field proximity, see the Radar widget above), and the
full per-car `Cars` list. Also carries `Flags` — iRacing's raised
`SessionFlags` bitfield, reduced to one displayable flag by
`SessionFlagResolver` — and `PlayerYawRad`, the player car's
heading (iRacing's `Yaw`), the one heading iRacing exposes, which the radar
records around the lap to reconstruct the track shape, and
`LapDeltaToBestSeconds` / `LapDeltaToBestValid` — the sim's own running lap
delta and its validity flag, which feed the delta widget.

**`CarTelemetry`** — per-car state: car index, lap, lap distance %, `EstTime`,
on-pit-road flag, `CarTrackSurface`, race position, plus the standings fields:
class position, laps completed, best/last lap time, and `F2Time` (time behind
the session leader). iRacing reports non-positive values (typically -1) for
lap times a car hasn't set yet; the calculators treat those as "unknown".

**`CarTrackSurface`** enum mirrors iRacing's `CarIdxTrackSurface`: NotInWorld
(-1), OffTrack (0), InPitStall (1), ApproachingPits (2), OnTrack (3).

**`TrackWetness`** enum mirrors iRacing's `TrackWetness` (0 Unknown through 7
ExtremelyWet).

**`SessionMetadata`** — slow-changing roster data: `DriversByCarIdx`
(`RosterDriver`: car number, display name, iRating, license string,
class-estimated lap time, class short name, raw class colour from the sim),
`SessionTypesByNum`, the player's own `PlayerSetupName`/`PlayerSetupIsModified`
(drives the fuel widget's setup strip), `TrackLengthMeters` (parsed from
`WeekendInfo:TrackLength`, used by the radar to scale lap-fraction gaps into
metres), `IncidentLimit` (from `WeekendOptions:IncidentLimit`) and
`SessionLapsByNum` (from each session's `SessionLaps`). The last two are
written as either a number or the word "unlimited" in the YAML;
`SessionFormat.ParseLimit` turns them into an `int?`, and "unlimited" simply
means the corresponding readout drops its `/total` half. Refreshed whenever
the sim re-broadcasts session info. `RelativeRow` carries the same driver fields plus
the parsed `LicenseTier` and normalised `ClassColorHex` used
for the relative widget's colour coding (see the Relative widget section
above).

**`ITelemetrySource`** contract — `TelemetryReceived`, `SessionMetadataReceived`,
`ConnectionChanged`, `ErrorOccurred` events, plus `Start()`/`Stop()`. Events
fire on background threads; all marshalling to the UI thread happens in
`App.xaml.cs`.

## Infrastructure adapters

**`IrsdkTelemetrySource`** (live): wraps IRSDKSharper's `IRacingSdk`.
- Throttles the sim's 60Hz data frames to the configured refresh rate by setting
  `UpdateInterval` to the matching frame divisor (`Core.Telemetry.TelemetryRefresh`).
  The default is 30Hz: the text widgets would read fine at 15Hz, but the radar
  would not — its blips move continuously, and at 15Hz a car drawing alongside
  visibly steps rather than slides, so 30Hz is the cheapest rate at which that
  reads as motion. The tray's **Refresh Rate** submenu offers 60/30/20/15/10Hz;
  the change is applied live (IRSDKSharper reads `UpdateInterval` every frame), so
  it takes effect on the next frame with no reconnect. Higher is smoother, lower
  saves CPU, though the cost at 30Hz is already negligible.
- Reuses fixed-size buffers (`MaxCars = 64`) for the `CarIdx*` array reads
  every frame — no per-frame array allocation.
- SDK variables read: `SessionTime`, `SessionNum`, `SessionTimeRemain`,
  `SessionLapsRemainEx`, `Lap`, `FuelLevel`, `Speed`, `Gear`, `IsOnTrack`,
  `PlayerCarIdx`, `AirTemp`, `TrackTempCrew`, `TrackWetness`, `dcBrakeBias`,
  `PlayerCarMyIncidentCount`, `SessionFlags`, `CarLeftRight`, and the arrays `CarIdxLap`,
  `CarIdxLapDistPct`, `CarIdxEstTime`, `CarIdxOnPitRoad`,
  `CarIdxTrackSurface`, `CarIdxPosition`, plus the standings arrays
  `CarIdxClassPosition`, `CarIdxLapCompleted`, `CarIdxBestLapTime`,
  `CarIdxLastLapTime`, `CarIdxF2Time`.
- Variables that don't exist on every sim build/car (`AirTemp`,
  `TrackTempCrew`, `TrackWetness`, `dcBrakeBias`,
  `PlayerCarMyIncidentCount`, `SessionFlags`, `CarLeftRight`) go through
  `GetIntOrDefault`/`GetFloatOrDefault`/`GetBitFieldOrDefault` helpers that
  check `TelemetryDataProperties` first and
  fall back to a default (`CarLeftRight.Off` for the radar) rather than
  throwing. The standings arrays go through guarded `ReadIntArray`/
  `ReadFloatArray` helpers that clear the buffer to zero rather than throwing
  if a variable is absent.
- Session info parsing (`HandleSessionInfo`) filters out spectators
  (`IsSpectator != 0`) and the pace car (`CarIsPaceCar != 0`) when building
  the roster, and reads each driver's `CarClassShortName` and `CarClassColor`
  (iRacing's own per-class colour, normalised by `RatingFormat.
  NormalizeHexColor`) for the relative widget's class colouring.
- Also reads the player's own `DriverInfo.DriverSetupName` and
  `DriverSetupIsModified` for the fuel widget's setup strip.

**`SimulatedTelemetrySource`** (`--demo`): drives the app without iRacing
running, on a `System.Threading.Timer` ticking at the same configured rate as
live mode (default ~30Hz); it retimes the timer and advances its sim clock by the
actual tick period, so a lower rate only coarsens motion rather than slowing the
demo down. Ticks are **non-reentrant**: a tick arriving while the previous one is
still delivering its events is dropped (a `Monitor.TryEnter` guard), so
consumers see sequential, in-order events exactly as they do from the live
source's single read loop — a slow handler throttles the feed rather than
receiving concurrent frames. (Found when `tools/RenderWidget`'s warm-up, which
subscribes view models directly on the timer thread with no Dispatcher
marshalling, crashed `IRatingTracker` on overlapping ticks; verified with a
throwaway stress harness per the dev-controls convention.)
- Builds its field from a selectable **race preset** (`RacePresets`,
  `Core/Demo`) modelled on a real iRacing series — its classes, class colours,
  per-class pace, and a typical grid size. It opens on the IMSA preset (3-class
  GTP/LMP2/GTD); the dev panel's "Cycle race type" button switches to the GT3
  single-class series, the Porsche Cup single-make, or the Mazda MX-5 Cups.
- The field is generated deterministically by `RebuildField(count)`: names,
  numbers, iRatings, and licenses come in order from a 40-name roster pool;
  `DemoFieldPlanner` splits the cars across the preset's classes by share
  (largest-remainder, guaranteeing every class and the player's class a seat).
  Car 0 is always the player. Starting offsets put one car a lap ahead, one a
  lap down, and one parked in the pits — enough variety to see every relative
  widget state at once — and the same builder handles add/remove and race-type
  switches, so there is no separate "reserve roster" path.
- Class colours come from the preset (each hue meaning one class), so the
  relative widget's class-colour bar and the standings class groups have
  something meaningful to show without a live multiclass session.
- Player laps run ~15s so estimates populate within seconds of starting; other
  classes' cadence scales by their relative pace, so a faster class visibly laps
  a slower one.
- For the standings, each car also gets a simulated class position, a
  realistic-looking best/last lap (anchored to its class's base lap via
  `DemoBestLap`, so the table doesn't show silly "0:15" times from the short sim
  laps), and an F2Time derived from its track-position gap to the leader scaled
  by a 100s reference lap. That scaling makes the demo gaps look larger than a
  real race's, but the format and lapped/same-lap behaviour are correct.
- Simulated fuel burn varies per lap (`sin` modulation) so average and
  last-lap figures differ, the way real telemetry does.
- Session is a ~4 minute timed race (see Fuel widget limitations above),
  session type starting at "Race" (`DemoSessions[2]`) to match that scenario.
  The dev panel's "Cycle session" control steps through Practice → Open
  Qualify → Race, each paired with a matching setup file name
  (`practice_setup.sto` / `qualify_setup.sto` / `race_setup.sto`), and bumps
  the session number each time so the setup reminder's flash re-triggers.
- The field is a mutable `List<DemoDriver>`, not a fixed array — see
  "Dev experience" below for how it's grown/shrunk live. Growing or shrinking it
  **rebuilds the whole grid** from `Core.Demo.DemoFieldBuilder`, a pure function
  of `(preset, carCount)`, rather than adding to or truncating the existing list;
  that's what keeps the grid identical however it was arrived at. Also implements
  `IDemoControls`, which the app checks for at startup to decide whether to
  show the dev control panel.
- `CarLeftRight` defaults to `Clear` and only changes via the dev panel's
  "Cycle radar" control; it drives the radar's first-lap spotter fallback.
- The demo models a real track shape for the positional radar: `DemoHeading`
  is a weaving 3000 m circuit (`TrackLengthMeters` on the metadata), the
  player's `PlayerYawRad` follows it, and the field is seated in a pack
  straddling the player (cars 1/2 shoved a lap ahead/behind for the relative
  widget's lap-up/lap-down states, the last car in the pits). So the radar
  learns the track within a lap and shows a believably angled pack.

## Dev experience

### System tray icon — `TrayIconService`

Runs in both live and demo mode. Solves two problems: the widget windows are
borderless/topmost with no taskbar entry (so a stray Alt+F4 or a fullscreen
game can hide one with no obvious way back), and previously the *only* way to
stop the app was closing the terminal that launched it.

- Built on `System.Windows.Forms.NotifyIcon` (the `App` project has
  `UseWindowsForms` enabled alongside `UseWPF` for this — WPF has no native
  tray icon type).
- Icon is the shared app mark, `src/IRacingOverlay.App/Assets/app.ico` — see
  *Application icon* below. Loaded at `SystemInformation.SmallIconSize` so a
  scaled display gets the .ico's real 16/20/24/32px drawings instead of a
  resampled 32px bitmap; the runtime-drawn circle it replaced survives as a
  fallback if the resource can't be loaded, because the tray icon is the only
  way to quit the app.
- Context menu: a **checkbox per widget** (Standings, Relative, Fuel,
  Radar, Delta — the last unticked by default), **Dev Controls** (demo mode
  only), a **UI Scale** submenu
  (`LayoutGuard.ScalePresets` — 80/90/100/125/150/175/200%), a **Refresh Rate** submenu (60/30/20/15/10Hz, 30 the
  default), **Settings...**, **Check for updates**, **Exit** — plus a
  **Restart to install update** item that stays hidden until an update has been
  downloaded (see Auto-update below). Double-click the icon = show the Relative.
- The widget items are **checkboxes, not "Show" commands**. A menu that can only
  reveal a widget has no answer to "I don't want the radar"; ticking and unticking
  shows/hides it, and the choice is persisted (`OverlaySettings.EnabledWidgets`),
  so a widget switched off stays off across restarts. The demo-only dev panel keeps
  a plain "show" command — it's scaffolding, not a preference.
- **UI Scale** applies a `ScaleTransform` to every overlay window's content root;
  `SizeToContent` then resizes each window to fit, so the whole set scales
  together. It's the *shared* scale — a widget with its own override (set in the
  settings window) ignores it. The active scale is ticked and **persisted**.
- The menu's checkmarks are re-synced from `SettingsService.Changed`, so toggling
  a widget in the settings window moves the tick here too rather than leaving the
  two surfaces disagreeing.
- The app runs under `ShutdownMode="OnExplicitShutdown"`: closing a widget
  window hides it (`App.HideInsteadOfClose`) rather than destroying it, so
  the tray's Show items always work. The tray's **Exit** (or any window's
  right-click **Exit**) is the only path that actually ends the process
  (`App.RequestExit`).
- Windows hides newly created tray icons behind the taskbar's `^` overflow
  arrow by default — expected OS behaviour, not a bug.
- **Only one copy runs at a time** (`SingleInstanceGuard`, a named mutex claimed
  in `OnStartup` before any window or settings read). A second launch exits
  silently with code 0. Without it, double-clicking the Start-menu entry while the
  app was already running gave two tray icons and two stacks of widgets drawn on
  top of each other — invisible as a *duplicate* precisely because these windows
  have no taskbar entry, so it just looked like the overlay had gone wrong. The
  mutex name is **scoped by install kind**, so a source build and the installed
  app don't block each other: running your dev copy alongside the real one is a
  normal thing to want, and they no longer share a settings file either. An
  `AbandonedMutexException` (previous holder crashed) is treated as "the slot is
  free" — refusing to start until reboot would be worse than the duplicate.

### Application icon — `Assets/app.ico`, `tools/MakeAppIcon.ps1`

A dark rounded panel (the widgets' own material) carrying an azure radar ring
around a warm centre dot — the same accent/warm pairing the overlay uses for
"everyone else" versus "this is you", so the icon reads as the same product as
the widgets rather than generic chrome.

- Used by the **installer, Add/Remove Programs, the Start menu, the taskbar, the
  exe in Explorer** (`<ApplicationIcon>` + `vpk pack --icon`), the **tray**, and
  the **settings window** chrome. Before this the installed app had the stock
  blank-window icon everywhere.
- **Committed as a binary but generated by a script**, `tools/MakeAppIcon.ps1`,
  so the design is editable — the palette and geometry are code, not an opaque
  file nobody can change. Regenerate with
  `powershell -ExecutionPolicy Bypass -File tools/MakeAppIcon.ps1`.
- Each size is **drawn at its own size**, not scaled from one bitmap: the 16px
  entry drops the edge hairline and tightens the corner radius, which a downscale
  would turn to mush.
- Entries at 16–64px are stored as **classic DIB**, 128/256 as **PNG**.
  `System.Drawing.Icon` — which is exactly what `NotifyIcon` uses — cannot decode
  PNG-compressed entries, so an all-PNG icon renders fine in Explorer and throws
  in the tray. The two largest stay PNG because DIB would add ~320KB for no
  visible gain.

### Auto-update — `UpdateService`

Built on Velopack's `UpdateManager`, pointed at the public GitHub Releases feed
the app is published to (`.github/workflows/release.yml`). Public repo, so no
access token.

- On launch — and on demand via the tray's **Check for updates** — it checks the
  feed and, if a newer release exists, **downloads it in the background**. When
  the download is ready it reveals the tray **Restart to install update vX.Y.Z**
  item and shows a balloon notification.
- Applying an update (which restarts the app) only happens when the user clicks
  that item — **never automatically mid-session**, which matters for a racing
  overlay. `App.ApplyUpdate` disposes the tray icon and calls
  `ApplyUpdatesAndRestart`.
- **Installed copies only.** `UpdateManager.IsInstalled` is false under `dotnet
  run` or a portable unzip, so dev/demo launches no-op — no network call, no
  error. Requires the `VelopackApp.Build().Run()` bootstrap in `App.Main`.
- Failures are caught and logged to `%LocalAppData%\IRacingOverlay\update.log`;
  they never interrupt a session. A **manual** check (tray → *Check for updates*)
  does report them, though: `CheckAndDownloadAsync` returns an
  `UpdateCheckResult` whose `UpdateCheckStatus` separates `UpToDate` from
  `Failed`, and the tray says *"Couldn't check for updates"* rather than
  *"You're on the latest version"*. Those two were the same `null` return
  originally, which is how a completely broken feed went unnoticed for three
  releases — the repo was private, Velopack asked for the release feed
  unauthenticated, GitHub answered 404, and the app cheerfully reported it was
  current. The repo being public is now a load-bearing assumption of the whole
  update path; if it's ever made private again, in-app update stops working for
  everyone and `update.log` is the only place that says so.
- No automated tests — it's SDK glue (see Test coverage); the feed read was
  verified end-to-end against the live 0.6.0 release, which the installed copy
  downloaded on launch.

### Settings — `SettingsWindow` / `SettingsViewModel` / `Core.Settings`

The user-facing control surface for everything that doesn't fit in a tray menu.
Opened from the tray's **Settings...**; created lazily, since most sessions never
open it.

**It is deliberately a normal window** — a taskbar entry, real resize and snap,
and no `AllowsTransparency`. Every other window here is a borderless transparent
overlay because it sits over the sim, but that also costs it ClearType (see
Typography). The settings window is used alt-tabbed, in the pits, so it gets
proper subpixel text rendering.

**Its caption is drawn by the app, not by Windows.** A stock light title bar sat
above the dark panels looking like a different application, so the window uses
`WindowChrome` (`CaptionHeight="38"`, `GlassFrameThickness="0"`,
`UseAeroCaptionButtons="False"`) to extend the client area up over the title bar
and draws its own header there — same `PanelBackground` gradient, same 1px
`PanelTopHighlight` along the top edge, same `Separator` underline as a widget
panel. `WindowChrome` rather than `WindowStyle="None"` specifically: the latter
would cost snap layouts, Aero drag and correct maximised bounds. Anything
clickable in the caption needs `WindowChrome.IsHitTestVisibleInChrome="True"`, or
the chrome swallows the click and starts a window drag instead — that attached
property is on the `CaptionButton` style, so new caption controls get it by
inheriting from it. Minimise and close are wired in code-behind, since without
the native buttons nothing else does that.

Note this is the caption only: the *cards* now use the shared panel material, but
the window itself still isn't transparent, so the text keeps ClearType.

**The layout is two columns** (`880x820`), which keeps each column's cards to
roughly the same height rather than one long list. It no longer *all* fits at the
default size — the hotkeys card pushed both columns past the fold — so the
`ScrollViewer` is doing real work now;
`VerticalScrollBarVisibility="Auto"` means its bar is absent entirely when
nothing overflows rather than sitting there greyed out.

**There is no OK/Apply.** Every control writes straight through to
`SettingsService`, which raises `Changed`, which makes `App.ApplySettings` push
the new state at every widget. The point is watching the overlay react while you
adjust it — a form you fill in and submit would hide exactly the feedback that
makes these numbers choosable.

| Section | Controls |
|---|---|
| **Widgets** | Per widget: on/off, a scale override (the presets, plus whatever a corner drag has landed on), and click-through. |
| **Units** | Fuel litres/gallons, temperature °C/°F, speed km/h / mph. |
| **Tuning** | Fuel safety margin (0–5 laps), the setup reminder toggle + its flash (5–300 s), radar range (15–200 m), relative cars each side (1–8), standings cars per class (5–60), manufacturer badges and the relative's catch/defend trend column (both experimental, off by default), and the **driver licence & iRating chips** (on by default — a subtractive toggle that hides them, below). |
| **Hotkeys** | One recorder row per action: show/hide all overlays, or any single widget. See [Global hotkeys](#global-hotkeys--serviceshotkeyservice--controlshotkeyrecorder--corehotkeys). |
| **General** | Start with Windows; only show widgets while iRacing is running; **Reset widget positions and sizes**. |

- **An amber `EXPERIMENTAL` chip** marks a setting that's off by default because
  the feature behind it is incomplete rather than merely optional — currently the
  manufacturer badges (an incomplete mark set) and the catch/defend trend column
  (a readout that has to be explained before it reads). The hint line under it
  must say *what* is unfinished, so the tag is information rather than a warning
  label. The chip is only honest while the gap is **fixable**: a toggle is a
  staging area, not somewhere to park a feature that can never be finished —
  that one gets deleted, as the safety chip was.
- **Rating chips are a subtractive toggle** (`OverlaySettings.ShowRatingChips`, on
  by default). Unticking it hides, in both the standings and the relative, each
  driver's licence and iRating badges *and* your own projected-iRating chip in the
  session strip — the columns close up so the driver names reclaim the width, and
  the projected-iRating chip collapses (its `IRatingTracker` keeps running, so
  re-ticking shows a current figure at once rather than waiting for a lap). It's
  the first *subtractive* content toggle: it removes what a driver doesn't act on
  (a known constituency races better without rating numbers on screen) rather than
  rearranging what stays, so it fits "the default *is* the product" — the default
  still shows everything. Not experimental, so no amber chip. Applied live, no
  restart. Distinct from the sim's own class/licence *colours*, which stay.
- **Per-widget scale** overrides the shared tray scale for that widget only — a
  standings table and a radar rarely want the same size. Absent override = follow
  the shared scale. The dropdown is also where a size set by dragging a widget's
  corner grip shows up (see *Drag-to-resize*), which is why the list is per widget
  rather than one shared set of presets.
- **Click-through** (`WindowInterop.SetClickThrough`, `WS_EX_TRANSPARENT`) makes a
  widget ignore the mouse so clicks reach the sim. It's **per widget, not global**,
  because a click-through widget can't be dragged — the settings window is the only
  way back, so making it all-or-nothing would risk stranding the whole layout.
- **Units convert at format time only** (`Core.Formatting.UnitFormat`). Telemetry
  is normalised to metric on the way in and every calculation stays metric, so the
  unit can be flipped mid-session without invalidating a rolling fuel average or a
  lap-time window. Fuel keeps 2dp and temperature whole degrees in both systems so
  a column doesn't change width when the unit changes. No widget renders a speed
  yet — that preference is here ahead of a readout that uses it.
- **Tuning** feeds the Core calculators, each of which already took the value as a
  parameter. `WidgetTuning`'s defaults are the literal constants those calculators
  used before, so an untouched settings file reproduces the previous behaviour
  exactly. `SetupReminderTracker.FlashDurationSeconds` was the one held as a
  `const` and became a settable property; changing it mid-flash ends the flash on
  the next frame rather than finishing the old window.
- **Reset widget positions** forgets every saved position so each widget returns
  to its default corner next launch — the recovery path for a layout dragged
  somewhere unusable, which previously meant deleting `settings.json` by hand.
- **Start with Windows** writes a per-user `HKCU\...\Run` entry
  (`StartupService`). No elevation needed, and it matches where Velopack installs
  the app. The registered path is `Environment.ProcessPath` — under Velopack the
  stub launcher above `current\`, so the entry survives auto-updates. It persists
  **the state the registry write actually achieved**, not the one requested: a
  locked-down machine can refuse the write, and the checkbox shouldn't then claim
  an autostart entry that doesn't exist. Startup re-asserts the entry if it's meant
  to be on, in case an update moved the executable.
- **Only show widgets while iRacing is running** (on by default,
  `OverlaySettings.HideWhenSimClosed`) keeps every widget hidden until telemetry
  connects, and hides them again when the sim closes. This is what makes *Start
  with Windows* usable: without it, switching autostart on leaves a set of
  always-on-top panels sitting over the desktop for the rest of the day. The rule
  is one pure function — `Core.Settings.WidgetVisibility.ShouldShow(isEnabled,
  isSimConnected, hideWhenSimClosed)` — and it's the single decision point:
  startup, a settings change, and a connect/disconnect all route through
  `App.ShouldShow`, so there's no second path that can put a widget on screen. The
  tray icon stays visible throughout, so the app is never lost. Switch the option
  off to position widgets with iRacing shut; demo mode counts as connected, so
  `--demo` is unaffected.

**Controls are retemplated**, not stock. WPF's default CheckBox / RadioButton /
Slider / ComboBox / ScrollBar render in the system's light chrome, which against
this dark panel reads as a different application pasted into the window. The
`ControlTemplate`s live in `SettingsWindow.xaml`'s own resources rather than
`App.xaml` — the overlay widgets use none of these control types, so a set of
implicit styles in the shared dictionary would be a trap for whoever adds the
first one. Shared palette: `#262D38` fill, `#46525F` edge, `Accent` for the "on"
state.

**Known limitations:**
- The scale dropdown offers the seven presets plus whatever a corner drag has
  landed on — free resizing lives on the widget itself, not here (see
  [Drag-to-resize](#drag-to-resize--controlswidgetresizegrip--coresettingsscaledrag)).
- Two settings still carry an `EXPERIMENTAL` chip (manufacturer badges, the
  catch/defend trend column). Both are queued for resolution before 1.0 —
  [ROADMAP.md § 1.6](ROADMAP.md#16-retire-both-experimental-chips--s-principled).
- The window has no automated tests — it's WPF glue (see Test coverage). The model
  underneath it (`OverlaySettings`, `WidgetTuning`, `UnitPreferences`,
  `UnitFormat`) is fully covered. It was reviewed by rendering it offscreen via
  `tools/RenderWidget settings`.

### Global hotkeys — `Services/HotkeyService` + `Controls/HotkeyRecorder` + `Core.Hotkeys`

Show and hide the overlay without leaving the car. The one interaction in this
app that genuinely happens *while driving*: the standings are wanted on a
straight and in the way through a chicane.

**Seven bindable actions** (`HotkeyActions.All`): **all overlays at once**, plus
one per widget. Each is a **toggle**, never a separate show and hide — the key is
pressed blind at speed, and a driver who can't see the screen state can't pick
the right one of a pair.

**Nothing is bound out of the box.** A `RegisterHotKey` chord is taken from every
other program on the machine, so the app claims one only when the user has named
it. This is the one place "zero-config" yields: a default binding would be an
outward-facing side effect on behalf of someone who never asked, and a chord that
collides on their machine is a support ticket for a feature they weren't using.

**What a chord may contain** (`Core.Hotkeys.HotkeyBinding`, tested):

| Rule | Why |
|---|---|
| At least one of **Ctrl, Alt or Win** | A bare `F9` registered system-wide takes F9 from every program including iRacing's own black boxes. Shift alone would cost the user every capital A they type — so Shift is a fine *addition* to a chord and never the thing holding it. |
| **No layout-dependent punctuation** | `VK_OEM_1` is `;` on a US keyboard and `ü` on a German one, so a name for it in `settings.json` would be a lie somewhere. Letters, digits, F1–F24, the numeric pad, the editing block and the arrows are bindable. |
| **No Tab, no Escape** | Alt+Tab and Ctrl+Shift+Esc belong to Windows; a chord that successfully took one of their neighbours would be worse than one that failed to register. Escape is then free to mean "never mind" in the recorder. |

Chords round-trip through `settings.json` as strings (`"AllWidgets":
"Ctrl+Alt+F9"`) — one representation for the file and the screen, so what the
user sees is what the file holds. Parsing is order- and case-insensitive; writing
is canonical (`Ctrl, Alt, Shift, Win`, then the key), so a hand-edited file
settles on one spelling. Anything unusable in the file — an unknown action, an
unparseable chord, the same chord twice — is dropped on load by
`HotkeyMap.Sanitize` rather than carried, so what survives is exactly what gets
bound.

**One chord fires one thing.** Assigning a chord takes it from whichever action
had it (`HotkeyMap.With`), because Windows delivers `WM_HOTKEY` to a single
registration — a map holding it twice has a lie in it. The row it was taken from
goes blank in front of the user, which is how every keybinding UI does it.

**Hiding is momentary and is not persisted** (`Core.Hotkeys.HotkeySuppression`).
It lives for the process and starts empty. Two reasons: the per-widget checkboxes
in the tray and the settings window already own "I don't want the radar", and an
app quit while hidden would come back to a blank screen indistinguishable from a
broken one. It's a third switch alongside `WidgetVisibility.ShouldShow`'s two
(the user's toggle, and the sim being up), kept separate so none can overwrite
another.

Three toggle cases, and the third is the one worth stating:

- **All overlays** hides everything; from a blank screen one press brings
  **everything** back, including widgets that had been hidden individually first
  — a driver hunting for a second key to finish the job is a driver looking at
  the wrong thing. From a *partly* hidden screen it clears the rest rather than
  revealing: at speed that key means "get it off my screen", and a panic key that
  put the standings back entering a chicane would be the wrong way round.
- **A single widget** toggles on its own.
- **A single widget pressed while everything is hidden** brings back that one and
  leaves the rest hidden. Otherwise the press would change nothing visible, which
  reads as a broken key.

**Registration is `RegisterHotKey` on a message-only window** — an `HwndSource`
parented to `HWND_MESSAGE`, which Windows never shows, focuses or puts in the
taskbar. This is the only kind of hotkey that works while iRacing has the
foreground: WPF's own `InputBinding`s need focus and the overlay windows never
have it. `MOD_NOREPEAT` is always set, or a held key would strobe the overlay at
the keyboard repeat rate.

**Refusals are reported, not swallowed.** Registration is system-wide and
exclusive, so a chord another program already owns comes back as
`ERROR_HOTKEY_ALREADY_REGISTERED` and surfaces as a tray balloon naming the
chord. A hotkey that silently does nothing is indistinguishable from a broken
app. `HotkeyService.Apply` no-ops when the bindings are unchanged, so
`App.ApplySettings` can hand it every settings change without re-taking chords or
repeating the message on each scale drag.

**The service lets go of every chord while the settings window is open**
(`Suspend`/`Resume`). A chord this app holds is delivered to this app as
`WM_HOTKEY` and never reaches the focused window as a keystroke — so without this,
the one combination you could never re-record in the key box is the one you had
already bound. Nothing is lost: the settings window is open in the pits, which is
exactly when a show/hide key has nothing to do.

**The recorder** (`Controls/HotkeyRecorder`) is a button you click and then press
the combination into, rather than two dropdowns — the question being answered is
"is this comfortable to hit blind", and only pressing it answers that. It
swallows every key while listening (or Alt would open a menu, Tab would move
focus and Space would re-click the button), unwraps the `Key.System` /
`SystemKey` shape Alt combinations arrive in, and **rejects an unusable chord in
place** — the box says `Hold Ctrl, Alt or Win` and keeps listening, so the user
finds out here rather than mid-race. At rest it wears the same `#262D38` fill and
`#46525F` edge as the combo boxes; listening, it goes accent-edged with accent
text, which is the only cue that the next key pressed is about to be taken rather
than typed.

**Keyboard only, deliberately.** A wheel button arrives as joystick input and
never reaches `RegisterHotKey`; binding one needs the sim's own `dc`/button
telemetry, which is a different mechanism.

**Known limitations:**
- No wheel-button binding, above.
- `HotkeyService` and `HotkeyRecorder` have no automated tests — Win32 and WPF
  glue (see Test coverage). Everything they decide (`HotkeyBinding`,
  `HotkeyMap`, `HotkeySuppression`) is in `Core.Hotkeys` and is covered.
- The chord is not checked against iRacing's own bindings, which the SDK doesn't
  publish. A chord bound in both fires both.

### Drag-to-resize — `Controls/WidgetResizeGrip` + `Core.Settings.ScaleDrag`

Every widget carries a resize grip at its bottom-right corner. Drag it and the
widget scales; let go and the size is remembered like a position is.

- **It scales, it doesn't reflow.** The grip drives the same per-widget scale the
  settings window sets (`OverlaySettings.WidgetScales`), so a resized widget keeps
  its designed proportions and column widths — only its size changes. Resizing is
  not customization: the layout is the product, and this exists so one opinionated
  layout fits any monitor.
- **Hidden until hovered.** The grip rests at zero opacity and fades in (120 ms)
  while the pointer is over its widget, brightening when you point at it and going
  accent-coloured while you drag. Racing, the mouse is nowhere near these panels,
  so a permanent handle on all six would be chrome nobody ever looks at. It sits
  half in the shadow gutter outside the panel so it never covers a row.
- **One scale from two axes.** `ScaleDrag.Resize` takes the uniform scale that fits
  the drag best in the least-squares sense — of every scale available, the one
  whose corner lands closest to the pointer. Dragging along the panel's own
  diagonal tracks the pointer exactly; dragging sideways on a wide panel still
  resizes, a little less than the pointer moved. The alternative (pick one axis as
  master) makes half the drags do nothing.
- **Measured from a fixed origin**, not accumulated frame by frame: the offset
  since the drag began, against the scale the widget had then. That matters at the
  ends of the band — drag past 200% and back, and an accumulating version would
  have banked all that movement and would need it unwound before the widget
  shrank again. The window's top-left is nailed down while it grows right and
  down, so the pointer's offset *from the window* is a stable frame to measure in.
  (Thumb's own `HorizontalChange` isn't usable for this: it's measured inside the
  transform being changed, so its frame moves with the corner.)
- **The band is 80–200%** (`LayoutGuard.MinScale`/`MaxScale`), and the drag lands
  on whole percents. The floor is a legibility limit rather than a layout one: at
  80% the smallest captions land under 9px, and overlay text is already on
  greyscale AA rather than ClearType (`AllowsTransparency` disables it). The
  presets offered in the tray and the settings window (`LayoutGuard.ScalePresets`,
  80/90/100/125/150/175/200%) span the same band; a size dragged to in between is
  offered back in that widget's dropdown, so the list never claims a size the
  widget doesn't have.
- **The grip swallows the mouse press**, so a widget never moves while being
  resized (`Thumb` marks the event handled before the window's `DragMove` sees it).
  A click-through widget has no grip in reach, same as it has no drag — the
  settings window is the way back.
- **The drag doesn't broadcast.** `WidgetResizeGrip` knows nothing about settings
  or widget ids; it raises a bubbling `ScaleChanged`, and `App.ResizeWidget` — the
  one place that knows which widget a window is — applies the transform and records
  the scale *without* raising `SettingsService.Changed` until the drag ends. Same
  reasoning as window dragging: re-running the whole settings pass on every mouse
  move would repaint every brush and re-push units and tuning into every view model
  to move one window.
- **Reset covers sizes too.** A corner grip makes per-widget overrides easy to set
  by accident, and a widget carrying one silently stops following the tray's UI
  Scale — so *Reset widget positions and sizes* clears both. The shared scale is
  left alone: that's a deliberate tray choice, not part of the layout.
- The maths is unit-tested (`ScaleDragTests`); the grip control itself is UI glue,
  and was stress-tested with a throwaway harness that drives a real mouse drag —
  see [DEVELOPMENT.md](DEVELOPMENT.md#debugging).

### Layout persistence — `SettingsService` / `Core.Settings`

The UI scale and every widget's window position are remembered between runs, so
the app comes back the way it was left instead of resetting to the default
corners.

- Saved as `OverlaySettings` to **`%LocalAppData%\IRacingOverlay\settings.json`
  for the installed app, and `%LocalAppData%\IRacingOverlay.Dev\settings.json` for
  anything else** (`dotnet run`, a portable unzip, a build run straight out of
  `bin\`). `SettingsLocation.FolderNameFor` picks between them from
  `UpdateManager.IsInstalled`. Separate folders rather than two names in one,
  because the installed folder is Velopack's to create and delete on uninstall —
  a source build should leave nothing in it. They used to share one file,
  which meant a dev session loaded the layout you'd arranged for real racing and
  wrote back wherever the dev windows landed; with both open, each debounce-saved
  the whole file and the last writer won. The installed name is unchanged, so
  existing layouts survive the split — and a dev copy simply starts from defaults
  the first time. Contents:
  the shared `Scale`, a `WindowPosition` per widget, the per-widget
  enabled/scale/click-through maps, `Units`, `Tuning`, `RunAtStartup`,
  `HideWhenSimClosed` and `HasSeenWelcome` (the one entry that isn't a
  preference — see *Welcome card*). Every
  per-widget map is keyed by `WidgetIds` (whose values are the window type names
  the original layout code used, kept verbatim so existing files still restore)
  and is **sparse**: an absent key means the default, so adding a widget can't
  leave it switched off for existing users and a fresh install writes almost
  nothing.
  That path is in the Velopack install root, above the versioned `current\`
  folder, so it **survives auto-updates** and is removed on uninstall.
- Positions are captured on each window's `LocationChanged` and **debounced**
  (750 ms) so a drag doesn't hammer the disk; a final flush runs on exit and
  before an update-restart. Scale is saved when picked from the tray, and on every
  step of a corner-grip drag (debounced the same way — see *Drag-to-resize*).
- On launch, `App.RestorePosition` reapplies each saved position **only if it's
  still on a connected display** (`LayoutGuard.IsOnScreen` against the virtual
  desktop), so a layout saved on a since-unplugged monitor falls back to the
  default rather than opening off-screen. The saved scale is applied via
  `App.SetScale` and reflected as a tick in the tray's UI Scale submenu.
- The pure model, serializer (forgiving of a missing/corrupt file), scale
  sanitizing, and on-screen check live in `Core.Settings` and are unit-tested;
  the file I/O + WPF wiring is untested glue (see Test coverage).

### Dev control panel — `DevControlWindow` / `DevControlViewModel` / `IDemoControls`

Shown automatically alongside the other widgets, **only when running with
`--demo`** — it drives `SimulatedTelemetrySource` live, so it has nothing to
control in live mode and doesn't appear there.

| Control | Effect |
|---|---|
| **Cycle race type** | Steps through the demo race presets (`RacePresets`) — IMSA (3-class GTP/LMP2/GTD multiclass), the GT3 single-class series, the Porsche Cup single-make, and the two Mazda MX-5 Cups — wrapping around. Each rebuilds the field with that series' classes, class colours, per-class pace, and a typical grid size, so the standings/relative widgets can be exercised against a single-make grid, a single-class GT3 field, or a full multiclass grid. IMSA is the default the demo opens on. |
| **+ Add car** / **− Remove** | Grows/shrinks the simulated field, 3-40 cars (`MinCarCount`/`MaxCarCount`). The field is rebuilt deterministically from the active race preset for the new size (drivers drawn in order from a 40-name roster pool, split across the preset's classes); removing shrinks by one from the end. |
| **− 5 L** / **+ 5 L** | Adjusts player fuel, clamped to a 65 L tank capacity. Adding fuel mid-lap exercises the same refuel-detection path (`FuelCalculator`'s 0.2 L threshold) that a real pit stop would. |
| **Set critical (2 L)** | Drops fuel straight to 2 L, to check the fuel widget's red "LAPS SHORT" state without waiting for a real burn-down. |
| **Cycle wetness** | Steps through Dry → Very Lightly Wet → Moderately Wet → Very Wet → (wraps to Dry), to check the relative widget's wetness badge. |
| **+ Incident** | Increments the player's incident count shown in the relative session strip. The demo session carries a 17-incident limit, so repeated presses walk the readout through its amber (70%) and red (90%) states. |
| **Cycle flag** | Steps green-running (no chip) → green held → yellow → blue → white → chequered → meatball → black → (wraps), to check the session strip's flag chip and the resolver's priority order. |
| **Toggle player pit** | Flags the player's own row as pitting (surface `InPitStall`), to check the PIT badge and opacity dimming on the player's row specifically. |
| **Cycle session** | Steps Practice → Open Qualify → Race → (wraps), each with its matching setup file, bumping the session number so the setup reminder's flash re-triggers. Resets the "modified" flag, matching a freshly loaded setup. |
| **Toggle setup modified** | Flags the loaded setup as modified, to check the setup strip's "MOD" tag. |
| **Show welcome card** | Pins the one-time first-run card up regardless of where the demo driver is. The card only ever appears before the driver first leaves the pits and the demo player is on track from the first frame, so this is the only way to see it in a running app rather than in a render. "Got it" unpins and dismisses it as it would for a real user. |
| **Cycle radar** | Steps Clear → CarLeft → CarRight → CarLeftRight → TwoCarsLeft → TwoCarsRight → (wraps), to check the radar's first-lap spotter fallback (the positional radar itself is driven by the demo track shape, always on once the map is learned). |

Implementation: `SimulatedTelemetrySource` implements `IDemoControls`
(`src/IRacingOverlay.Infrastructure/Telemetry/`); all mutations happen under
the same lock the background timer thread uses to read state, since
dev-panel clicks (UI thread) and telemetry generation (timer thread) touch
the same fields concurrently.

**A real bug shipped and was caught here:** `AddCar()` originally indexed its
name/number lookup by `currentFieldSize - initialFieldSize`, which goes
negative (→ `IndexOutOfRangeException`, crashing the whole app) once
`RemoveCar()` had shrunk the field below its initial 9. It was caught via
Windows Event Log forensics after a launched instance crashed silently, then
confirmed fixed with a throwaway console harness hammering `AddCar`/`RemoveCar`
in random order for 5000 iterations plus the specific drain-to-floor-then-regrow
shape. That whole incremental-roster path has since been replaced: Add/Remove and
Cycle race type now all funnel through one deterministic `RebuildField(count)`
that regenerates the field from the active preset and a fixed roster pool, so the
class of indexing that crashed is gone by construction.

That harness is no longer throwaway. The layout it was checking now lives in
`Core.Demo.DemoFieldBuilder` — a pure function of `(preset, carCount)`, so it
has no memory of previous field sizes to get wrong — and
`DemoFieldBuilderTests` keeps it honest permanently: every preset at every grid
size from 3 to 40, the drain-to-floor-then-regrow walk, and the invariants the
source relies on (contiguous `CarIdx`, unique names/numbers, positive lap times).
See [DEVELOPMENT.md](DEVELOPMENT.md#dev-control-panel-demo-mode) for what is
deliberately left untested in the source itself, and how to check a change to
that part.

### Launch scripts — `scripts/run-demo.ps1`, `scripts/run-live.ps1`

Build the app and start it with `Start-Process` (a genuinely independent
process, not a child of the launching shell), so the terminal can be closed
immediately afterwards without stopping the app — the tray icon is the
control surface from then on.

## Formatting helpers (`Core.Formatting`)

**`TelemetryFormat`**: `Gear` (R/N/1-n), `ToKph` (m/s → rounded km/h),
`Liters` (2dp or a placeholder `–` for null), `Laps` (1dp or placeholder).

**`SessionFormat`**: `TimeRemaining` (`m:ss`/`h:mm:ss`, null for
unlimited/negative), `IRating` (`n.nk` above 1000), `Delta` (explicit-sign
1dp, e.g. `+1.2`/`-0.8`), `Wetness` (short badge text per `TrackWetness`
level), `Temperature` (rounded whole degrees with `°`), `ResolveSessionType`
(looks up and upper-cases the display name for a session number, falling
back to `"SESSION"` — shared by the relative and the fuel widget's setup strip).

**`SetupFormat`**: `DisplayName` strips the `.sto` extension from a setup
file name (case-insensitive), or returns the placeholder for a null/blank
name.

**`StandingsFormat`**: `LapTime` (`m:ss.fff`, placeholder when unset/non-
positive) and `Gap` ("+n.n" for a time gap, "+nL" when a lap or more down,
blank for the class leader, placeholder when unknown).

**`DeltaFormat`**: `Signed` renders a lap delta as `-0.34`/`+1.02` — always
signed, always two decimals, rounded before the sign is taken so a delta of
-0.002 reads `+0.00` rather than the nonsense `-0.00`.

**`RadarFormat`**: classifies iRacing's `CarLeftRight` signal into the
booleans the radar's first-lap spotter fallback binds to - `HasCarLeft`,
`HasCarRight`, `HasTwoCarsLeft`, `HasTwoCarsRight`, `IsActive`.

**`Core.Radar`** (positional radar): `TrackMap` (learns `heading(LapDistPct)`
from the player's driving), `RadarGeometry` (walks that table to place a car in
the player's local frame — position + angle), `RadarCalculator` (`RadarBlip`
list for cars in range), `TrackLengthParser` (`"3.70 km"` → metres). See the
Radar widget above for how they fit together.

**`StrengthOfField`** (`Core.Standings`): `Compute(iRatings)` returns iRacing's
real SoF for a class — `B·ln(n / Σ 2^(−ir/1600))`, weighting lower ratings
more heavily than a plain mean; ignores non-positive ratings, 0 for an empty
field.

**`RatingFormat`**: the relative widget's colour-coding logic, kept pure and
testable in `Core` even though the actual brushes live in `App.xaml`.
- `ParseLicenseTier(license)` → `LicenseTier` (Unknown/Rookie/D/C/B/A/Pro) by
  reading the leading letter of the sim's `LicString`.
- `ClassifyTrend(delta)` → `RatingTrend` (Up/Down/Flat);
  `DeltaMagnitude(delta)` → the unsigned points, for the projected-iRating chip;
  the arrow beside it carries the sign, so repeating it as a `+` reads as noise.
- `NormalizeHexColor(raw)` → `"#RRGGBB"` or null. Handles iRacing's real
  `CarClassColor` format (a decimal-packed `0xRRGGBB` int, e.g. `"16750899"`)
  and, defensively, an already-hex value (`"FFCC00"`, `"#ffcc00"`, or an
  8-digit ARGB/RGBA string).
- `PrefersDarkText(hex)` → whether a label drawn **on** a solid block of that
  colour should be dark. Rec. 601 relative luminance
  (`0.299R + 0.587G + 0.114B`) against a `0.55` threshold — the perceptual
  weights matter, since a plain RGB average calls a saturated blue "light" and
  a saturated green "dark". Anything unparseable answers "use light text", so
  the fallback grey plate can never render an invisible label. Used by the
  standings class name-plate.

## UI shell (`App.xaml`)

Shared resources used by every window — the single source of truth for the
visual style. Deliberately not blue-dominated: `Accent` is reserved for
branding (window header labels) and the A-license badge specifically; every
other colour carries a distinct meaning (class, license tier, projected-iRating direction,
lap status, "this is you").
- `PanelBackground` — a neutral graphite/charcoal vertical gradient
  (`#242A34` → `#1A1D23` → `#0E0F13`) at **~94% alpha** (`F0`): near-opaque, the
  track shows only faintly through. The gradient is deliberately wider than a
  flat fill — a lighter, slightly cooler top falling to a deep bottom reads as a
  surface **lit from above**, the material cue that stops the panel looking like
  a flat console rectangle. (An earlier ~80% blanket transparency read as too
  see-through and was dialled back; a still-earlier near-flat `#1B1D21`→`#121316`
  fill read as "terminal".) The material stays a low-saturation neutral so
  colour is reserved for things that carry meaning — class, license tier,
  lap status, "this is you".
- The look has **depth without being glassy**: panels use a `CornerRadius` of
  `6px` (softened from an earlier near-square `3px`), and the once-neutralised
  `PanelSheen` (a faint specular highlight concentrated at the top third) and
  `PanelTopHighlight` (a 1px lit "catch light" along the top edge) are revived to
  sell each panel as a raised object rather than a printed rectangle.
- `RowStripe` — a very faint white (`#0DFFFFFF`) for zebra striping on every
  other row (standings and relative).
- `PanelBorder` — a **top-lit gradient** (bright `#78FFFFFF` white along the top
  edge, dimming to a dark warm-grey down the sides), not a flat hairline: a
  subtle bevel that reads as a physical edge and keeps the widget a distinct
  object over busy track scenery.
- `Separator`, `RowHover`, `HeaderBand` — structural chrome.
- `Accent` (azure blue), `Positive` (green), `Negative` (red), `Warning`
  (amber) — status colours. `Positive`/`Negative` are the gain/loss pair; the
  colour-blind palette re-points them (see below).
- `PlayerHighlight` / `PlayerBorder` — the relative widget's "this is you"
  row wash and outline; warm amber, intentionally not `Accent`, so it doesn't
  compete with the license/class colours now on every row.
- `LicenseRookie`/`LicenseD`/`LicenseC`/`LicenseB`/`LicenseA`/`LicensePro` —
  iRacing's real license-class colours (red/orange/yellow/green/blue/gold),
  driving the `LicenseBadgeBackground`/`LicenseBadgeText` styles via
  `DataTrigger`s on `RelativeRowViewModel.LicenseTier`.
- `IRatingText` — one neutral tone for the iRating badge
  (`IRatingBadgeBackground`/`IRatingBadgeText`). Deliberately not a colour
  scale; see the [relative widget's badge notes](#relative--relativewindow--relativeviewmodel--relativecalculator).
- `TextPrimary`/`TextSecondary`/`TextMuted` — text hierarchy, three clearly
  separated steps. `TextMuted` is deliberately kept well clear of the panel
  material: an earlier dimmer value (`#7C8CAB`) made captions read as grey
  noise rather than as a quiet tier of a hierarchy.
- `LapAheadText` (red-ish) / `LapBehindText` (blue-ish) — relative row
  colouring.
- `FastestLap` (purple) — the standings' session-fastest best lap.
- `RadarPlayer` (green) and `DangerGlow` (red radial) — the radar's "this is
  you" mark and proximity glow, centralised here (not inline in `RadarWindow`)
  so the colour-blind palette can re-point them from one place.

  These six — `Positive`, `Negative`, `FastestLap`, `LapAheadText`,
  `LapBehindText`, `RadarPlayer`, plus `DangerGlow` — are the **meaning-hues**,
  the colours that carry a signal by hue alone. Widgets bind them with
  `{DynamicResource}` (not `Static`) so the colour-blind palette can swap them
  live (see below).
- `FontSmall`/`FontText`/`FontDisplay` — the three Segoe UI Variable **optical
  sizes**, and they are not interchangeable (see Typography below).
- `Caption`, `Value` and `Timing` styles for the small-uppercase-label /
  large-number / tabular-figure patterns used throughout the widgets.
- `DevButton` — flat, rounded button style used by the dev control panel
  (accent-tinted on hover, dimmed when disabled).
- `Chip`/`ChipText` — the shared badge geometry (see Chips below). Every badge
  style is `BasedOn` these, so size lives in one place.
- `PlayerGlowColor` — the player-row glow hue as a bare `Color`, because
  `DropShadowEffect.Color` takes a `Color` and not a `Brush`.

### Colour-blind palette (`Core.Theme`, `Services/PaletteService`)

One opt-in preset — **not** per-deficiency modes — that re-points the
meaning-hues onto values that stay apart under red-green colour vision
deficiency (deuteranopia/protanopia, ~8% of a male-skewed user base). Off by
default (`OverlaySettings.ColorBlindPalette`), toggled from the Settings
window's Accessibility group **and** the tray menu, and applied **live** — no
restart.

The colours are defined and tested in `Core.Theme.MeaningPalette` (pure data,
no WPF); `App/Services/PaletteService` maps each to its App.xaml resource key
and swaps the brush. It has to be a swap, not an in-place recolour, because WPF
freezes ResourceDictionary brushes read-only — which is why every consumer
binds these keys with `{DynamicResource}`.

| Signal | Default | Colour-blind | Why |
| --- | --- | --- | --- |
| Gain / loss (`Positive`/`Negative`) | green / red | **teal / orange** | The measured problem: green and red sit at near-identical luminance and collapse together under CVD. Blue↔orange is the axis red-green deficiency keeps intact; teal (not plain blue) stays clear of the accent/branding blue. |
| Fastest lap (`FastestLap`) | violet | **saturated blue-violet** | Kept in iRacing's purple family but bluer, so it stays a clear cool highlight instead of desaturating toward grey when green-blind. |
| Lap-ahead tint (`LapAheadText`) | red | **amber** | Off red; amber vs the (unchanged) blue lap-behind is clean under CVD. |
| Radar glow (`DangerGlow`) | red | **hot orange-red** | Pure red is the worst danger hue for a protan (long-wavelength dimming); orange-red carries more green energy, so it stays bright and "hot" rather than dulling. |

Left untouched on purpose: iRacing's own **class** (`CarClassColor`) and
**license** colours — inventing replacements would cost the familiarity that
made the app adopt them, and the license chip already carries its letter. The
blue lap-behind tint and green radar player mark already survive CVD (and the
player mark is spatially unambiguous, dead-centre), so they stay put.

The guarantee is a **tested invariant**, not a claim: `Core.Theme.ColorVision`
simulates deuteranopia/protanopia (documented sRGB matrices) and measures the
separation between two colours as a dichromat would see them. The tests assert
the colour-blind gain/loss and lap tints stay distinct under both deficiencies,
and separate *better* than the pair they replace. Render both palettes with
`.\scripts\render.ps1 -ColorBlind -OutDir out-cb` and run the PNGs through a CVD
simulation to review a change rather than guess.

### Chips

Every badge in the app — license, iRating, manufacturer, PIT, the fuel widget's
session chip — is the same object: `CornerRadius 2`, `Padding 4,0`,
`Height 16`, a 1px edge, `FontSmall` Bold at 10px. That geometry lives **only**
in the `Chip`/`ChipText` styles; the per-badge styles are `BasedOn` them and add
nothing but colour. They had previously been retyped at each of six call sites
and had already drifted (the fuel session chip was at radius 3 with different
padding and no edge).

Tinted chips follow one formula: **`#3D<hue>` fill, `#66<hue>` edge, full-hue
text**. A bare tint with no edge has no boundary at this size and just looks
like text sitting on a smudge.

The edge was `#8A<hue>` until the row hierarchy was audited: on the dark rows a
bright edge *and* bright text made the license chip out-shout the driver name
beside it, so a row read chips-first. Dropping the edge alone was enough — the
chip still reads as a chip, but the row now runs **delta → name → chips**. The
hue and the text are deliberately untouched: they're iRacing's own licence
colours and dimming them would cost the tier its instant read. Two chips keep
the louder `#8A` edge on purpose — **PIT** and the projected-iRating chip are
event flags rather than steady per-row furniture, and are meant to catch the
eye when they appear.

**Vertical centring is not `VerticalAlignment="Center"`.** A 10px line box is
~13.3 DIP tall but the caps and digits inside it are only ~7 DIP, and the font
leaves ~4 DIP of ascent gap above them against ~2.3 DIP below. Chips never
contain a descender, so that lower space is dead — centre the *line box* and the
glyph lands visibly low (measured 10px above the caps vs 4px below, on a 2x
render). `ChipText` therefore top-aligns the line box and lifts it half a DIP
(`Margin="0,-0.5,0,0"`), which centres the **glyph**. The correction is genuinely
fractional: a whole `-1` overshoots to 6-above/8-below.

Verify any change to this with `tools/RenderWidget` and count pixels — the
asymmetry is a couple of DIP and is much easier to measure than to eyeball.

### Typography

Segoe UI Variable ships **three optical sizes** and they are not
interchangeable — each is drawn for a size band, so picking the wrong one is a
rendering bug, not a taste call:

| Resource      | Family                      | Use for                          |
| ------------- | --------------------------- | -------------------------------- |
| `FontSmall`   | Segoe UI Variable Small     | ≤11px — captions, badges, PIT    |
| `FontText`    | Segoe UI Variable Text      | 12–28px — window default, rows   |
| `FontDisplay` | Segoe UI Variable Display   | ≥29px — the big fuel readout     |

Every window used to set `Display` as its default and then render 10–13px text
in it. Display is drawn for headlines — thin stems, tight tracking — so at row
size it rendered spindly and washed out ("terminal text"). All windows now
default to `FontText`, with `FontSmall` on captions/badges.

Two things compound this and are why weights here run one step heavier than
they would in a normal window:

- `AllowsTransparency="True"` **disables ClearType**. WPF falls back to
  greyscale antialiasing on layered windows, which thins stems further. There
  is no way to get ClearType back without giving up the transparent overlay.
- Widget text is small and sits over moving scenery.

So: driver names, positions, gaps and captions are `Bold`, not `SemiBold`;
secondary figures are `SemiBold`, not `Normal`. (WPF maps both `SemiBold` and
`DemiBold` to weight 600 — there is no step between 600 and `Bold` 700.)

Numeric fields set `Typography.NumeralAlignment="Tabular"` (via the `Timing`
and `Value` styles, or inline). Without it, proportional figures make ticking
values jitter and right-aligned columns read ragged.

A row's class-colour bar is the one colour that **isn't** a static resource —
it comes from live sim data, so it can't be a fixed set of `DataTrigger`s. The
shared `ClassColorBrush.Resolve` helper (`App/ViewModels/`) parses a row's
normalised hex string into a frozen `SolidColorBrush` (grey fallback on a
parse failure); both the relative and standings rows bind their class bar to
it directly.

All windows share: `DropShadowEffect` for panel lift, a `6px` `CornerRadius`,
`BooleanToVisibilityConverter` (`BoolToVis`) for conditional badges, and the
drag-to-move + right-click-exit interaction pattern. Default (first-run)
positions are laid out non-overlapping: standings top-left, relative
bottom-left, fuel/radar in a right column, dev controls far right — but
after that each widget's position is **restored from saved settings** (see
Layout persistence below). UI scale is applied per-window via a `ScaleTransform`
on the content root (see the tray icon section).

## Test coverage

**882 xUnit tests across 61 files**, all in `IRacingOverlay.Core.Tests` (the
`App` and `Infrastructure` projects are intentionally not unit tested — see
[DEVELOPMENT.md](DEVELOPMENT.md#testing-conventions)):

| File | Covers |
|---|---|
| `Fuel/FuelCalculatorTests.cs` | Rolling burn average, refuel detection, lap jumps/resets, window trimming |
| `Fuel/FuelStrategyCalculatorTests.cs` | Fuel-to-finish, margin, add-fuel, save target, race-laps estimation (lap-limited and timed) |
| `Fuel/FuelGaugeCalculatorTests.cs` | Tank-gauge fill/tick fractions, missing capacity, clamping, the clears-tick boundary |
| `Fuel/LapTimeTrackerTests.cs` | Rolling lap-time average, jump/reset handling |
| `Relative/RelativeCalculatorTests.cs` | Row ordering, start/finish wrap correction, lap-ahead/behind classification, roster filtering, pit flagging, license tier and class colour propagation |
| `Relative/PaceTrendTrackerTests.cs` | Closing/pulling/holding classification, sample and span minimums, noise floor, laps-to-contact projection, before-the-flag arrival, discontinuity + pit + session resets, replayed-frame handling |
| `Standings/StandingsCalculatorTests.cs` | Class grouping/ordering, within-class ordering, class-leader gaps + interval, time-based laps-down (+ lap-count fallback), last-lap delta, per-class SoF, best/last nulls, session-fastest flag, per-class truncation keeping the player, no-metadata fallback, filtering |
| `Standings/StrengthOfFieldTests.cs` | SoF formula (uniform field, empty, non-positive filtering, sub-mean weighting) |
| `Rating/IRatingCalculatorTests.cs` | Elo model: even-field win/loss symmetry, expected-finish ≈ zero change, zero-sum across the field, stronger-field win pays more, underdog vs favourite, pairwise probabilities summing to every pairing once, small-field and out-of-range guards |
| `Rating/IRatingTrackerTests.cs` | Race behaviour: practice/qualifying suppressed, grid-order suppressed until a lap is complete, own-class-only field, disconnects held in the field size while positions are inherited, retirements ordered by laps completed, live under the checkered until the player crosses the line, capture at the flag surviving an emptying grid, capture on leaving the world, session-change reset, stability across repeated frames |
| `Setup/SetupReminderTrackerTests.cs` | Race/Qualify type detection, flash window timing and boundary, session-change restart, first-frame-mid-session behaviour |
| `Onboarding/FirstRunTrackerTests.cs` | The welcome card's one showing: in the pits only, nothing once the driver has gone out (and nothing at a later stop), already-seen never shows, the auto-dismiss boundary, frame gaps and rewound session time not counted as reading time, suspend/resume, dismiss |
| `Formatting/SessionFormatTests.cs` | Time/IRating/delta/wetness/temperature formatting |
| `Formatting/TelemetryFormatTests.cs` | Gear, kph conversion, liters/laps placeholders |
| `Formatting/PaceTrendFormatTests.cs` | Gap-direction arrow, unsigned rate, laps-to-contact rounding and suppression, gain/threat/neutral tone |
| `Formatting/RatingFormatTests.cs` | License tier parsing, projected-change trend + magnitude, CarClassColor normalisation (decimal-packed and hex forms) |
| `Formatting/SetupFormatTests.cs` | Setup file name display formatting |
| `Formatting/RadarFormatTests.cs` | CarLeftRight classification into the four proximity booleans (radar fallback) |
| `Radar/TrackMapTests.cs` | Heading-bucket fill/coverage/readiness, gap-fill between samples (incl. across the line), teleport guard, nearest-bucket lookup, reset forgetting the shape without smearing the next sample |
| `Map/TrackOutlineTests.cs` | Tracing the circuit: not-ready/zero-length guards, the higher coverage bar (radar-ready but half the lap unseen still draws nothing), a circle coming out circular, the unit box, loop closure with headings that don't add up, aspect ratio kept on a long thin track, interpolation and wrapping between buckets, Y flipped into screen space, coverage carried, a lap that goes nowhere refused |
| `Map/TrackMapCalculatorTests.cs` | Placing the field: the whole grid rather than a range, the player drawn last, roster number + class colour, not-in-world and pace/spectator exclusion, pit cars kept and flagged, no-metadata fallback |
| `Radar/RadarGeometryTests.cs` | Local-frame placement: straight → ahead/behind at 0°, left/right corners → offset + rotated, reference-heading cancellation, start/finish wrap |
| `Radar/RadarCalculatorTests.cs` | Blip building: map-not-ready/zero-length guards, range gating, pit/pace-car exclusion, roster colour+number |
| `Radar/TrackLengthParserTests.cs` | `WeekendInfo:TrackLength` km/mi parsing, missing/invalid → 0 |
| `Formatting/StandingsFormatTests.cs` | Lap-time (m:ss.fff) and gap ("+n.n"/"+nL"/blank) formatting |
| `Delta/DeltaCalculatorTests.cs` | No reading before a reference lap, live delta, tone by direction + deadband, bar fill and full-scale clamp, hold at the line, hold expiry, lap counter rewinding, pit/off-track suppression, held delta dropped on pit entry, session-change reset |
| `Formatting/DeltaFormatTests.cs` | Signed two-decimal delta formatting, midpoint rounding, no negative zero |
| `Settings/OverlaySettingsSerializerTests.cs` | JSON round-trip (incl. the widget/unit/tuning fields), a removed feature's stale field ignored, missing/corrupt file → defaults, out-of-range scale sanitizing, unknown-field tolerance, pre-settings-window file shape still loading with every shipped-on widget enabled and delta still off, null maps/records → empty defaults, per-widget scale and tuning clamping, refresh-rate round-trip / off-list snap / zero sanitized / absent → 30 |
| `Settings/OverlaySettingsTests.cs` | Sparse-map defaults: absent key = enabled / shared scale / interactive (delta the one opt-in widget, off unless explicitly enabled); refresh-rate default 30; overrides win; widget ids distinct |
| `Telemetry/TelemetryRefreshTests.cs` | Default is an offered rate; offered rates are exact 60Hz divisors; frames-per-update per rate and round-trip; off-list snapped to nearest (ties toward smoother); out-of-range/zero/negative clamped, never a divide-by-zero |
| `Settings/WidgetTuningTests.cs` | Defaults match the previously hardcoded constants, in-band values untouched, out-of-band clamped, non-finite → default not band edge |
| `Settings/UnitPreferencesTests.cs` | Metric defaults, valid choices preserved, undefined enum value → metric |
| `Formatting/UnitFormatTests.cs` | Fuel L/gal, whole-unit fuel for planned fills, temperature °C/°F, speed kph/mph conversion; placeholders; equal precision across units; agreement with `TelemetryFormat.ToKph` |
| `Settings/LayoutGuardTests.cs` | Scale sanitizing (band + non-finite), on-screen validation across a multi-monitor virtual desktop |
| `Strategy/PitLossTrackerTests.cs` | Learning the lane cost: both-edges-required measurement, entry taken from the last on-track frame, already-in-lane and disconnect cases ignored, median over samples, the quickest stop learned on the same three-sample threshold, implausible stops rejected, rolling window, session reset; the caution bucket kept separate from the green one, cheap caution stops kept where the green floor would reject them, a lane cut-through rejected for never reaching its box, a local yellow not counted as a caution, a stop measured across a flag change discarded |
| `Strategy/CautionStopPricerTests.cs` | Pricing a stop under caution: the cost and the saving against green, silence under green and under a local yellow, silence while nothing has been measured under a caution, the cost still shown when the green comparison is missing, no "saves" when the caution stop isn't cheaper, singular sample wording, placeholder rather than a zero |
| `Strategy/PitExitProjectorTests.cs` | Rejoin projection: no-loss/non-race suppression, position and places lost, empty road behind, car ahead/behind naming and gaps, class vs overall counting, lapped cars sorting by time, unclassified gaps and pace cars ignored, the caution cost named as such on the readout |
| `Formatting/PitExitFormatTests.cs` | Projection as a sentence: position, suppressed zero-loss arrow, whole-second cost vs one-decimal gaps, class-leader and last-place degradations, clear track |
| `Strategy/TrafficForecasterTests.cs` | Faster-class car behind and closing forecast (gap, rate, laps, sector); same-class/slower/ahead/too-far/in-pits/off-roster/player-in-pits/null-metadata all suppressed; most-imminent picked across classes; forecast without sector boundaries |
| `Session/TrackSectorsTests.cs` | Lap fraction → 1-based sector, projected position wrapped past the line, no-boundaries/non-finite → null, single sector |
| `Formatting/TrafficFormatTests.cs` | Car label (class + number, number omitted when missing), "when · where" sentence, sector dropped when unknown, empty for no threat |
| `Strategy/SaveCostTrackerTests.cs` | Learning seconds-per-litre from the player's laps: sample minimum, exchange rate recovered from spread, flat-burn and inverted fits rejected, slow outlier lap discarded, refuel/pit-touched/pit-started/skipped laps not recorded, rolling window, reset |
| `Strategy/FuelSavePlannerTests.cs` | Pricing save vs stop: both sides in seconds, suppressed when the tank already reaches the finish or the cost isn't learned, priced without a pit loss, extrapolation limit at one observed range (inclusive), target above current burn, whole-lap rounding, zero pit loss treated as unknown; the splash priced only for a fill inside a quarter-tank against a lane whose quickest stop is meaningfully quicker, and suppressed without a capacity or a learned loss |
| `Formatting/FuelSaveFormatTests.cs` | Total cost precision (tenth under 10s, whole above), "vs 29s to pit" alternative and its absence, working line with unit + lap count and the splash clause, singular last lap, placeholders for no plan |
| `Strategy/PitWindowCalculatorTests.cs` | Naming both edges and counting down to each, the closing edge holding still across a lap, no window when the tank reaches the finish, multi-stop opening immediately, an already-passed opening clamped to the current lap, missing capacity/burn/race-length/lap number, a tank too small for a lap, the safety margin moving the opening, and the opening lap being the first whose fill fits the tank |
| `Strategy/StintPlannerTests.cs` | Laying out the stops: fills to capacity until a final stop that takes only what's needed, the first stop matching the pit window's closing lap, the count agreeing with the `+n stops` note, every stint fitting in the tank, a single stop not being a plan, suppression when the tank reaches the finish or an input is missing, an absurd race length staying bounded, and the plan holding still across a lap |
| `Formatting/StintPlanFormatTests.cs` | Three stops drawn in full, more than three drawing two plus `+n more`, gallons converted whole, placeholders for no plan and for a single stop |
| `Strategy/StintPaceTrackerTests.cs` | Reading a stint's trend off its own laps: rate recovered in both directions, sample minimum, flat and immaterial trends reported as nothing, a slow lap dropped rather than counted as degradation, the stint ended by a pit stop / a backwards lap counter / a session change, out-lap and skipped laps not recorded, reset |
| `Strategy/StintOutlookPlannerTests.cs` | The stint-worth horizon: the crossing lap where cumulative loss reaches one pit stop, no horizon while gaining time or without a learned loss, zero loss treated as unknown, the extrapolation limit at one observed stint, a horizon already passed still named |
| `Formatting/StintOutlookFormatTests.cs` | Signed trend with its unit, `worth ~n laps` and its absence, the working line with and without the pit loss it spent, placeholders for no outlook |
| `Strategy/FinishProjectorTests.cs` | Running rivals' measured rates out to the flag: a car arriving and one that can't, a pass landing before the flag, every rival aggregated rather than the nearest, other classes and non-roster cars excluded, non-race and beyond-ten-laps suppression, too few frames to rate anyone, a pit-stop-sized jump restarting the history, session reset |
| `Formatting/FinishFormatTests.cs` | Position and signed place-change as a sentence, `holding Pn` instead of a zero arrow, the stated basis with singular last lap, placeholders for no projection |
| `Strategy/RivalStopProjectorTests.cs` | Pricing a rival's stop: dropping behind vs staying ahead of the player, the car ahead leading with the one behind second, nearest on each side rather than the whole class, the class leader's question turned round, other classes / unclassified gaps / pace cars / a rival already in the lane excluded, non-race and no-learned-loss suppression, the caution cost spent without repeating the qualifier |
| `Formatting/RivalStopFormatTests.cs` | The question with the car in it, which side of the player they land, the working line carrying the second rival and the lane cost, tenth-under-ten precision, placeholders for no projection |
| `Theme/ArgbTests.cs` | Colour hex parse (`#RRGGBB`/`#AARRGGBB`, optional `#`), 8-digit round-trip, malformed rejection |
| `Theme/ColorVisionTests.cs` | Deutan/protan simulation: identity for none, greys preserved, alpha kept, luminance spanning black→white, distance metric, and the default gain/loss pair collapsing under both deficiencies |
| `Theme/MeaningPaletteTests.cs` | Both variants define every signal; default matches the App.xaml hexes; colour-blind gain/loss and lap tints stay distinct under deutan+protan and beat the pair they replace; already-safe signals left unchanged; glow keeps three stops with a transparent edge |
| `Cars/ManufacturerResolverTests.cs` | Brand-matching `CarPath`/`CarScreenName` to a `Manufacturer`; unrecognised cars resolving to `Unknown` |
| `Standings/StartPositionTrackerTests.cs` | Latching each car's first-seen class position, race-sessions-only, per-car latching, late joiners, disconnect/return, session-change reset, overall-position fallback |
| `Radar/RadarDangerTests.cs` | Grading each side 0–1: peak level-and-close, falloff past the lateral/longitudinal bounds, same-lane traffic ignored, unresolved cars graded as neighbouring-lane |
| `Session/SessionMetadataTests.cs` | Roster/metadata defaults and lookups |
| `Telemetry/SessionFlagResolverTests.cs` | One displayable flag from iRacing's simultaneous `SessionFlags` bits: personal flags outranking track flags, the priority order, caution bits reading as yellow, a plain green run showing nothing; `IsFullCourseCaution` narrower than the displayed yellow |
| `Formatting/FuelStrategyFormatTests.cs` | Margin/add/save-to/stop-count rendering and placeholders |
| `Settings/ScaleDragTests.cs` | The least-squares uniform scale from a two-axis drag, fixed-origin measurement, band clamping |
| `Settings/SettingsLocationTests.cs` | Installed vs source-build folder selection |
| `Settings/WidgetVisibilityTests.cs` | `ShouldShow(isEnabled, isSimConnected, hideWhenSimClosed)` across every combination |
| `Hotkeys/HotkeyBindingTests.cs` | Chord parsing (any order, case, `Ctrl`/`Control` spelling) and canonical writing; a bare key and Shift-alone rejected; each of Ctrl/Alt/Win sufficient; layout-dependent punctuation, Tab and Escape not bindable; malformed chords (no key, two keys, a repeated modifier); round-trip; the bindable set covering the F-key and numeric-pad rows |
| `Hotkeys/HotkeyMapTests.cs` | Assigning canonically, a chord taken from whichever action held it, reassignment leaving other actions alone, clearing (null and unregisterable), and `Sanitize` dropping unknown actions, unusable chords and duplicates deterministically |
| `Hotkeys/HotkeySuppressionTests.cs` | Empty until pressed; all-widgets clearing and restoring the screen; a single widget toggling alone; a single widget pressed while everything is hidden coming back on its own; all-widgets clearing a partly-hidden screen rather than revealing, and clearing individual hides on the way back; an unknown action changing nothing |
| `Demo/RacePresetsTests.cs` / `Demo/DemoFieldPlannerTests.cs` | The demo race presets and the largest-remainder split of a grid across their classes, guaranteeing every class and the player's class a seat |

## What isn't here

Everything planned — with the reasoning, the phase it sits in and the research
that gates it — lives in [ROADMAP.md](ROADMAP.md). Things that were built and
then removed, and the rules that came out of removing them, live in
[DECISIONS.md](DECISIONS.md). Neither list is duplicated here, deliberately:
this file drifts from the code fastest when it also tries to describe code that
doesn't exist.
