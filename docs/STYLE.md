# Style — the visual language

What the overlay looks like on purpose, the system behind it, what must never
change, and the moves queued next.

[FEATURES.md](FEATURES.md) records what *is* — every brush key, every
measurement, every implementation note. **This file is the judgement**: why
those values, what they mean, and what happens when a new one is needed.
Roadmap sequencing for the visual work is in
[ROADMAP.md § the styling track](ROADMAP.md#the-styling-and-colour-track).

> **Rule zero: look at it.** `.\scripts\render.ps1` draws every widget to
> `out\*.png` using the same greyscale antialiasing the live layered windows
> get. Render before and after any visual change and actually open the PNGs.
> This is the highest-value habit in the repo, and every finding in *The next
> pass* below came out of doing it rather than reasoning about it.

---

## The identity — protected

The overlay reads as **lightweight and terminal-lite**: dark, near-opaque
top-lit panels the track shows through faintly, soft 6px corners, restrained
colour that always means something. That understatement *is* the product's
feel. Every refinement must sharpen it, not sand it off.

Protected, explicitly:

- **Dark panels, light text.** RaceLab's timing widgets are the opposite —
  white broadcast-TV rows with dark text. That's their identity; ours is the
  dark material. Never flip it, and never add a light theme.
- **The panel material** — near-opaque, top-lit gradient, 1px top highlight,
  soft 6px corners, drop-shadow lift. Uniform across widgets.
- **The warm amber player row** — wash *plus* outer glow. RaceLab uses a flat
  khaki fill; ours reads as *lit* and is better.
- **Hue = meaning.** No decorative colour, ever. See
  [Colour](#colour--the-system).
- **The sim's own vocabulary** — class colours, licence colours, purple for
  fastest, sector numbers. Familiarity beats a better invented scheme.
- **Segoe UI Variable at the correct optical sizes**, tabular numerals, weights
  one step heavy to survive greyscale AA.
- **Chips as tint + 1px hue edge.**
- **The radar stays chrome-free** — no panel, no border. It lives in the
  forward view, where a box would occlude more than it explains.

Deliberately **not** borrowed, because they're RaceLab's signature rather than
ours: seven-segment/LCD readout fonts, italic "speed slash" accents,
carbon-fibre textures, glossy pill gauges, white row backgrounds.

## What actually makes a timing overlay read well

Studied from live screenshots rather than marketing renders. Four habits, and
they're still the whole brief:

1. **Ruthless glance hierarchy.** The one number read at 200kph is the largest,
   heaviest thing in the row; everything else steps down behind it. *(Done on
   the relative — the delta is the headline. Not yet done on the fuel widget,
   where the engineer's calls are the same size as the burn readouts.)*
2. **Solid, confident colour where colour is the message.** Fully saturated
   class blocks with dark text read across a cockpit; muted washes don't.
   *(Done — the standings class name-plates.)*
3. **Instruments, not number sheets, for continuous quantities.** A quantity
   with a natural zero and maximum deserves a bar the eye reads without parsing
   digits. *(Done — the fuel tank gauge. It remains the only bar in the app,
   correctly: fuel is the only quantity that qualifies.)*
4. **Per-widget personality inside one family.** Each widget should look like
   what it is while sharing DNA. *(Not done. It's why the fuel widget reads as
   "a smaller standings" — see move 1 below.)*

---

## The material

| Element | Value | Why |
|---|---|---|
| Panel fill | `#242A34` → `#1A1D23` → `#0E0F13` vertical, `F0` alpha (~94%) | Wider than a flat fill on purpose: a lighter, cooler top falling to a deep bottom reads as **lit from above**, which is what stops a panel looking like a flat console rectangle. An earlier ~80% blanket transparency read as too see-through; a still earlier near-flat fill read as "terminal". |
| Corner radius | `6px` | Softened from an earlier near-square `3px`. |
| Top highlight | `#3DFFFFFF`, 1px | The catch light along the top edge. |
| Border | top-lit gradient, bright at the top edge dimming down the sides | A bevel, not a hairline — it keeps the widget a distinct object over busy scenery. |
| Zebra stripe | `#0DFFFFFF` | Faint enough to be structure, not decoration. |
| Header band | `#1FFFFFFF` | Makes a table read as having a head. |
| Separator | `#38FFFFFF` | |
| Row hover | `#14FFFFFF` | |
| Lift | `DropShadowEffect` | |

The material stays a **low-saturation neutral** so that colour is available for
things that carry meaning. That's the whole reason it works.

**Spacing rhythm:** 10px panel inset, 6px between blocks. The fuel widget once
ran 18/12 with every figure at 19px, which made a panel carrying eight numbers
as tall as a twelve-car standings table.

---

## Colour — the system

### Roles

Colour here falls into four groups, and the group decides the rules.

| Group | Members | Rule |
|---|---|---|
| **Material** | panel, stripe, separator, header band, hover, border | Neutral. No hue. Never carries meaning. |
| **Text** | `TextPrimary #FBFCFF`, `TextSecondary #D8E3F5`, `TextMuted #98A9C6` | Three clearly separated steps. `TextMuted` is deliberately kept well clear of the panel — a dimmer earlier value made captions read as grey noise rather than a quiet tier. |
| **Brand** | `Accent #39A7FF`, `AccentDim` | Reserved for window header labels and the "on" state of a control. **Not a status colour.** |
| **Meaning** | the table below | One hue, one meaning. Bound `{DynamicResource}` so the colour-blind preset can swap them live. |

### The meaning hues

| Signal | Key | Default | Second channel | Colour-blind preset |
|---|---|---|---|---|
| Gain | `Positive` | `#33D689` | sign / glyph / label | **teal** |
| Loss | `Negative` | `#FF5C6C` | sign / glyph / label | **orange** |
| Attention | `Warning` | `#FFB03D` | always a word (`PIT`, `DAMP`, `MOD`, `RACE`) or a count | unchanged |
| "This is you" | `PlayerHighlight` / `PlayerBorder` / `PlayerGlowColor` | `#FFB03D` at three alphas | position in the list, and the glow | unchanged |
| Session fastest | `FastestLap` | `#C08BFF` | none — **hue only** | saturated blue-violet |
| Being lapped | `LapAheadText` | `#FF7A85` | none — **hue only** | amber |
| Lapping | `LapBehindText` | `#6FB4FF` | none — **hue only** | unchanged (blue survives CVD) |
| Radar: you | `RadarPlayer` | `#37D14A` | dead centre of the canvas | unchanged |
| Radar: danger | `DangerGlow` | red radial | which side it's on | hot orange-red |
| Rating (neutral) | `IRatingText` | `#B9C6DC` | — | deliberately *not* a scale ([why](DECISIONS.md#irating-colour-bands--removed)) |

Everything else on screen is the **sim's own**: `CarClassColor` per class, and
iRacing's licence-class colours (`LicenseRookie` through `LicensePro`). Those
are never re-pointed, including by the colour-blind preset — inventing
replacements would cost exactly the familiarity that made them worth adopting,
and the licence chip already carries its letter.

### Two things about this palette that are true and worth knowing

**1. The licence palette and the meaning palette overlap exactly.**
`LicenseB` is `#33D689`, byte-identical to `Positive`. `LicenseA` is `#39A7FF`,
byte-identical to `Accent`. `LicenseRookie` is `#FF5C6C`, byte-identical to
`Negative`. This is **accepted, not a bug** — the licence hues come from the
sim and win, and a chip containing `B 3.44` is never mistaken for a `▲2`. The
rule it produces: **the meaning palette must never be derived from, or tuned
against, the licence palette.** They are two independent systems that happen to
share three values. (Pleasantly, the colour-blind preset moves `Positive` and
`Negative` and therefore dissolves two of the three overlaps as a side effect.)

**2. Amber carries two families, and that's deliberate.**
`Warning #FFB03D` is "this is you" *and* "pay attention" — the player row, the
`PIT` chip, the `DAMP` badge, the incident count as it approaches the limit,
the session chip in Qualify/Race, the `MOD` tag. Six uses.

They don't collide because they're never the same object:

> **Amber as a full-row wash with a glow means *you*. Amber as a 16px chip
> means *attention*. Nothing else may be amber.**

That rule holds everywhere today with two exceptions, both on the fuel widget's
strategy strips and both for move 3 to settle:

- The pit-exit strip's places-lost `▼6` — amber, and neither a wash nor a chip.
- The caution-stop strip's `PIT UNDER YELLOW` caption. This one has the
  strongest claim to the hue in the app: amber there is **the flag's own
  colour**, and iRacing is waving it at the driver while they read the line.
  It's the one meaning of amber nobody has to be taught. The strip's *figure*
  is deliberately left `TextPrimary` — it's a pit loss in seconds exactly like
  the three above it, and colouring it apart would imply a different kind of
  quantity. So the caption is the only new amber, and it argues that when move
  3 sorts the families out, "a flag is flying" should be the meaning amber
  keeps rather than one it sheds.

### Adding a colour — the checklist

1. Does it mean **exactly one** thing that nothing else already means? If a
   hue already means it, use that hue.
2. Does it carry a **second channel** — a glyph, a sign, a word, a position? If
   hue is the only channel, it must be justified the way `FastestLap` is (the
   sim's own convention) rather than chosen.
3. Does a driver need to be **taught** it? Then it's not a colour problem, it's
   a feature problem. (`49 CPI` and the four iRating bands both died here.)
4. Does it survive **deuteranopia and protanopia**? Check with
   `Core.Theme.ColorVision`, not by eye.
5. Is it in `Core.Theme.MeaningPalette` with both variants defined, bound with
   `{DynamicResource}`, and covered by a test?
6. Render it. Look at the PNG. At 80% scale too.

---

## Typography

Segoe UI Variable ships **three optical sizes** and they are not
interchangeable — picking the wrong one is a rendering bug, not a taste call.

| Resource | Family | Band |
|---|---|---|
| `FontSmall` | Segoe UI Variable Small | ≤11px — captions, badges, `PIT` |
| `FontText` | Segoe UI Variable Text | 12–28px — window default, rows |
| `FontDisplay` | Segoe UI Variable Display | ≥29px — the big fuel readout |

Two things compound and are why weights run one step heavier than they would in
a normal window:

- **`AllowsTransparency="True"` disables ClearType.** WPF falls back to
  greyscale antialiasing on layered windows, which thins stems. There is no way
  to get ClearType back without giving up the transparent overlay. (The
  settings window is a normal window precisely so its text keeps subpixel
  rendering.)
- Widget text is small and sits over moving scenery.

So: names, positions, gaps and captions are `Bold`, not `SemiBold`; secondary
figures are `SemiBold`, not `Normal`. WPF maps both `SemiBold` and `DemiBold`
to weight 600 — there is nothing between 600 and `Bold` 700.

Every numeric field sets `Typography.NumeralAlignment="Tabular"`, or ticking
values jitter and right-aligned columns read ragged.

**Hierarchy that's already earned:** the relative's delta at `16px` Bold against
a `13px` name and `11px` position; the standings' session strip splitting the
remaining figure (`17px`) from the session label (`13px` secondary), because a
single `"RACE · 3:24"` string could only ever carry one size.

---

## Chips

Every badge in the app is the same object: `CornerRadius 2`, `Padding 4,0`,
`Height 16`, 1px edge, `FontSmall` Bold at 10px. That geometry lives **only**
in the `Chip`/`ChipText` styles.

Tinted chips follow one formula: **`#3D<hue>` fill, `#66<hue>` edge, full-hue
text**. A bare tint with no edge has no boundary at this size and looks like
text sitting on a smudge.

The edge was `#8A<hue>` until a row-hierarchy audit: a bright edge *and* bright
text made the licence chip out-shout the driver name beside it, so a row read
chips-first. Dropping the edge alone was enough; the row now runs **delta →
name → chips**. Two chips keep the louder `#8A` edge on purpose — `PIT` and the
projected-iRating chip are *event flags*, not steady furniture, and are meant
to catch the eye when they appear.

**Vertical centring is not `VerticalAlignment="Center"`.** A 10px line box is
~13.3 DIP tall but its caps are ~7 DIP, with ~4 DIP of ascent gap above against
~2.3 DIP below. Chips never contain a descender, so that lower space is dead:
centre the line box and the glyph lands visibly low. `ChipText` top-aligns and
lifts half a DIP, which centres the **glyph**. A whole `-1` overshoots. Verify
any change by counting pixels on a 2x render — the asymmetry is much easier to
measure than to eyeball.

---

## Motion

**Today there is essentially none**, and that is closer to right than wrong: a
racing overlay that animates is a racing overlay that distracts. The only
moving element is the setup reminder's amber pulse at ~0.7 Hz — far below the
3–30 Hz photosensitivity hazard band, and it has an off switch.

The rules for the little that should be added (see move 4):

- **State *changes* only.** Never a continuous value. Nothing that ticks — the
  delta, the gaps, the fuel figure — may ever animate; motion on a number
  that's already moving is noise squared.
- **≤200ms, ease-out, and it must survive being missed.** The information has
  to be in the resting state too; the motion only says *this just changed*.
- **No looping** except the setup flash, which is a deliberate alarm.
- **No motion on appearance of something the driver must read immediately.** A
  strategy strip may fade in; a danger glow may not.
- **A "reduce motion" setting** ships with the first animation, not after.

---

## Per-widget personality

The widgets are deliberately uniform, which was the right call at MVP and is
now the reason the fuel widget reads flatter than it should. The family is the
material, the type scale, the chips and the spacing rhythm. Within that,
each widget is allowed to look like what it is:

- **Standings** — a timing screen. Dense, tabular, banded by class.
- **Relative** — a glance. Six rows, one headline number each.
- **Fuel** — an *instrument panel plus an engineer's notes*. This is the split
  that isn't drawn yet: readings above, calls below. See move 1.
- **Radar** — no chrome at all. Protected.
- **Track map** — a diagram. Casing under ribbon so a lap that doubles back
  doesn't merge into a smudge; nothing on the cars but their class colour,
  because at map scale a field of numbered marks is mush.
- **Delta** — one number and a bar, fixed width so nothing reflows as the sign
  changes.
- **Welcome card** — prose. The only surface in the app meant to be *read*
  rather than glanced at, and the only one that gets to break the widgets'
  density: 404px wide, 20px padding, a 20px heading and 12px body copy where a
  widget would run 10–15px. It stays inside the family — same panel material,
  same 6px radius, same accent captions — so it reads as this app talking, not
  as a Windows dialog that turned up. It carries the app's one **primary
  button**, built as the chip idiom at button size (tinted accent fill, a 1px
  edge in the same hue, vivid text) rather than as a solid accent block, which
  at that size would be the loudest thing the app has ever drawn.

---

## The next pass

Each move: the problem, the evidence, the change, and what could go wrong. One
move per commit, render before and after. If a move fights the protected list,
**the protected list wins** — bring the conflict back to this file rather than
compromising in XAML.

### 1. Give the strategy strips their own voice — *the biggest one*

**Problem.** The pit window, the pit-exit projection and the push-or-save
tradeoff are the most valuable things in the product and the only ones no
competitor draws. On the panel they are typographically identical to
`USED / LAP`.

**Evidence.** `out/fuel-save.png`: six hairline-separated blocks running down
one panel — tank, burn figures, to-finish, pit window, saving costs,
if-you-pit-now, setup — all in the same caption-over-figure register, all the
same weight. A driver scanning it cannot tell a *reading* from a *call*. The
pit window made this worse rather than better: it's the most actionable line on
the widget and it renders exactly like the burn average four rows above it.

The stint plan (`out/fuel-stint-plan.png`) is the first line that *doesn't* fall
into this trap, and only because it had somewhere to belong: it is drawn as a
continuation of the pit window rather than as a seventh block — no separator of
its own, 4px under it, 12px bold in `TextSecondary` against the window's 16px
`TextPrimary`. The pair reads as one call with its working shown underneath.
That subordination is the shape move 1 wants for the whole lower half; it just
can't be reached one strip at a time.

**Move.** Split the fuel widget into two zones in the same material: readings
above, engineer's calls below, separated by something stronger than the current
hairline — a 2px structural rule and a step in the caption treatment. **No new
colour**; this is hierarchy, not decoration. The calls keep their existing type
sizes; what changes is that they read as a group with a different job.

**Risk.** It could read as two widgets crammed into one panel. Mitigation: the
rule is structural and neutral, not a fill or a hue, and the panel's own
material continues unbroken behind it. Check at 80% scale, where a 2px rule is
1.6px.

### 2. Fix the `Last` column

**Problem.** `Last` shows a car's last lap minus its own best, rendered
`Negative` when slower. Almost every lap is slower than that car's best, so the
column is red almost always. A hue that fires on 95% of rows is not carrying
information; it's texture.

**Evidence.** `out/standings.png`: 23 of 23 car rows red.

**Move.** Colour it only where it says something: neutral inside a normal band,
`Positive` when the car has just improved its own best, `Negative` only past a
threshold that means traffic or a mistake rather than a normal lap (start at
+2% of the car's best and tune on a real field). The number itself is unchanged
and still signed, so nothing is lost when the hue goes quiet.

**Risk.** The threshold is a tuned constant, which rule 3 dislikes. Mitigation:
express it as a percentage of that car's own best rather than an absolute, put
it in `Core` with tests, and verify against a real multiclass field before
picking the number.

### 3. Resolve the amber outlier

**Problem.** The `▼n` glyph means "places lost" in two widgets and is red in
one and amber in the other. The standings' position-change arrow is `Negative`;
the pit-exit strip's places-lost is `Warning`. The relative's projected-finish
strip now draws the same glyph a **third** time and deliberately declined to
pick — it renders in `TextSecondary`, no hue at all, until this move settles the
question. Three widgets is where a rule stops being optional.

**Evidence.** The XAML comment on the pit-exit arrow argues the case honestly —
*"losing places to a stop you had to make is the cost of racing, not a warning;
red here is the fuel margin's, and it means you do not finish"*. That reasoning
is right about tone and wrong about mechanism: a driver reads the glyph before
the hue, and the same glyph now has two colours.

**Move.** Take the pit-exit `▼n` to `Negative`, matching the standings, and
carry the "this isn't an alarm" intent with **size and weight** instead —
which is where tone belongs. That leaves amber meaning exactly two things,
distinguished by object (wash-with-glow = you, chip = attention), which is a
rule that can be stated in one line and checked.

**Then decide what to do with the caution caption.** `PIT UNDER YELLOW` is
amber and is a caption, not a chip or a wash, so it breaks the same rule the
`▼n` does — but on the strongest possible grounds, since amber there *is* the
flag being waved. Two ways out, both defensible: widen the rule to three
objects ("a caption in the flag's colour means that flag is out"), or make it a
chip like the session/`PIT`/`DAMP` badges and let the existing rule cover it.
Settle it with a render of the fuel widget, not in prose — the caption sits
directly above two uncoloured strategy captions, and whether a chip there reads
as emphasis or as clutter is a thing to look at.

**Risk.** Low. It is one brush reference and a render.

### 4. Motion, sparingly

**Problem.** Nothing moves, so nothing announces itself. A position swap, a new
session-fastest lap and a strategy strip appearing are all *events* the driver
should notice, and all three currently just silently differ from the previous
frame.

**Move.** Four transitions, under the rules in [Motion](#motion): a brief
background flash on the two rows that swapped position; the fastest-lap purple
fading in rather than switching; a strategy strip fading in with a 2px rise
rather than popping; the flag chip cross-fading. Plus the reduce-motion
setting, in the same commit.

**Risk.** This is the move most likely to cheapen the product, and a render
cannot judge it at all. Ship it behind the setting, look at it in a real
session, and be willing to delete it — a widget that is calm is worth more than
one that is lively.

### 5. Design the waiting and learning states

**Problem.** The first thing a new user sees is a widget with no data. Today
that's "Waiting for iRacing" and, on the radar, a small lowercase `radar`
placeholder. Both read as *broken* rather than *not yet*.

**Evidence.** The track map already solves this properly — it draws a climbing
coverage percentage over `LEARNING TRACK`, which reads as a widget doing its
job. That's the model; nothing else follows it.

**Move.** One shared "not yet" treatment across every widget: the widget's own
caption, one line saying what it's waiting for, and a figure where there is one
to show. Applies to pre-connection, the radar's first lap, and the strategy
strips before they have enough samples — the last of which currently just
aren't there, which is correct behaviour presented as absence.

**Risk.** Overdoing it. These states must stay smaller and quieter than the
real thing, or the empty app looks busier than the working one.

### 6. Panel opacity as the one adjustable material property

**Problem.** The panel is ~94% opaque against every possible background. Over a
night race at Le Mans that's fine; over snow at Daytona or a bright desert
circuit the contrast budget is different, and low-vision users have no lever at
all beyond scale.

**Move.** One bounded slider (say 85–100%), applied to the panel fill alpha
only — not the text, not the chips. It is a legibility control in the same
class as UI scale and the colour-blind palette, not a theme.

**Risk.** It's a step toward "themes", which are a non-goal. Mitigation: bound
it so no setting can produce a bad-looking panel, and never expose the colour
itself.

### 7. A brand mark

**Problem.** The app icon (azure radar ring, warm centre dot, dark rounded
panel) is good and is generated from `tools/MakeAppIcon.ps1`, but there is no
wordmark — and Phase 1 needs one for the installer, the site and the first-run
card.

**Move.** A wordmark built from the same geometry and the same accent/warm
pairing, so the site, the installer and the widgets read as one product. Keep
it generated where possible, for the same reason the icon is.

### 8. Audit the standings' left gutter — *low confidence, look first*

With the manufacturer badge column off (the default), the space between the
position/arrow group and the car number reads airy at 1x. It may be correct —
the arrow column has to reserve its width whether or not a car has moved — but
it's the one place in `out/standings.png` where the density drops out of step
with the rest of the table. Measure it at 1x before changing anything.

---

## What a render still cannot settle

Say so rather than claiming it looks right:

- The *graded* radar glow — a car fading out as it drifts away needs real
  side-by-side geometry.
- Whether left/right matches iRacing's live `Yaw` sign.
- The resize grip's hover fade, and whether it's easy to hit on a small panel.
- Chip and text contrast over **moving track scenery** rather than a flat
  backdrop.
- Anything about motion, or how any of it reads at racing speed.

## Workflow

- One move per commit; `render.ps1` before and after; open the PNGs.
- Render at 80% and 200% too when the move touches spacing or type — the band
  is 80–200% and the floor is where the smallest captions stop being readable.
- Render both palettes for a colour move: `.\scripts\render.ps1 -ColorBlind
  -OutDir out-cb`, and run the PNGs through a CVD simulation rather than
  guessing.
- If a move fights the protected list, the protected list wins.
- When a move lands, update [FEATURES.md](FEATURES.md) in the same commit if it
  changes anything that file describes, and delete the move from this list —
  the reasoning that survives goes to [DECISIONS.md](DECISIONS.md).
</content>
</invoke>
