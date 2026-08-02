# Product

Who this is for, what it competes with, how it gets paid for, and what has to
be true before any of that is honest.

[ROADMAP.md](ROADMAP.md) is what gets built and in what order.
[DECISIONS.md](DECISIONS.md) is why the product is shaped this way.
[FEATURES.md](FEATURES.md) is what the code does today.

> **Status: this file is a plan, not a description.** Nothing here is
> operational yet — no name, no price, no signature, no site. Every figure
> marked *(verify)* is a starting estimate that must be checked against a live
> quote before it's committed to. The point of writing it down is that the
> roadmap ordering only makes sense against it.

---

## The one-sentence version

**A race engineer for iRacing, not another dashboard.** Six widgets that are
already decided for you, and a strategy layer that answers the questions the
sim won't: what does a stop cost me, where do I come out, is saving cheaper
than stopping, and when does that GTP reach me.

## Who it's for

**The solo racer who takes the race seriously and has nobody on the radio.**
Mid-pack to front-running, races several times a week, mostly multiclass or
endurance-flavoured, runs a triple or an ultrawide, and does *not* want to
spend an evening arranging widgets. They already know their delta and their
lap times. What they don't have is anyone to tell them whether to box now.

Three secondary constituencies, each of which the product serves without
being redesigned for them:

- **Endurance and team drivers** — the fuel and stint maths is the whole stint.
  (Team *coordination* is a non-goal; Garage 61 and iRacePlan own that.)
- **Deaf and hard-of-hearing racers** — every spotter in this sport is audio.
  A visual proximity radar built on the sim's own spotter signal *is* the
  accessible spotter, and the colour-blind palette is the only one in the
  market. This is a real, underserved audience and the product is already
  built for them by accident of principle.
- **Drivers coming off a competitor** who are tired of a configuration
  surface. "It's already set up" is the pitch.

Explicitly **not** for: streamers (no scene tools), stat-trackers (no
between-races module), multi-sim users, or anyone whose main want is to design
their own layout.

## The market, honestly

Verified July 2026; re-check before launch.

| | What it is | Price | What it wins on |
|---|---|---|---|
| **RaceLab** | 29 overlays, 7 sims, VR, layout library, Stream Deck, streaming tools | free + €4.90/mo Pro | breadth, polish, brand |
| **iOverlay** | iRacing-only, pick-your-columns, VR, Twitch | free + €2.50–4.95/mo Pro | customization depth |
| **irDashies** | free, open source, 20+ widgets, resize/snap, driver tagging, weather, rejoin indicator | free | velocity, price, openness |
| **CrewChief** | free voice race engineer — not an overlay, but a substitute for parts of the strategy layer | free | it talks, and half the grid already runs it |
| **SimHub packs** | e.g. benofficial2's overlay pack | free | ecosystem |
| **Garage 61 / iRacePlan** | endurance team stint & fuel planning with live timing | freemium | the *team* use case |

**What that market says.** Price is not a differentiator — irDashies is free
and moving fast. Breadth is not a differentiator — RaceLab has 29 overlays.
Customization is not a differentiator — it's given away free. The open lane is
**judgement**: a tool that has already made the decisions, and a strategy layer
that no overlay draws.

**Where we actually lead today**

| | Us | Anyone else |
|---|---|---|
| Pit-exit position projection, drawn and continuous, with the learned lane cost stated on screen | ✅ | CrewChief *speaks* one from a pre-practised benchmark stop; no overlay draws one |
| Push-or-save priced in seconds, from your own laps | ✅ | nobody |
| Traffic meeting point by **lap and sector** | ✅ | others warn "traffic behind"; none says where |
| Track map with **no track database** | ✅ | everyone else ships stored outlines |
| Colour-blind palette with a tested CVD invariant | ✅ | nobody |
| Setup-file reminder | ✅ | nobody |

**Where we're behind, and it's felt daily:** an unsigned installer, no name, no
website, no sector deltas, no rejoin indicator, no pit window, no hotkeys.
[ROADMAP.md](ROADMAP.md) Phase 1 and 2 are exactly that list.

---

## Money

### The model: one product, one price, buy it once

**Recommended: a single paid app with a 14-day full-feature trial, no account,
no subscription, one-time payment, all `1.x` updates included.**

Three reasons, in order of weight:

1. **A free/Pro split is a feature matrix, and the feature matrix is the
   anti-feature.** The whole identity is "one opinionated product, already
   decided". Two tiers means every roadmap item comes with a tiering argument,
   and the free tier becomes a deliberately worse product we also have to
   maintain. That's the customization fight in different clothes.
2. **"Buy it once" is a weapon against the two incumbents**, who both charge
   monthly. €4.90/mo is €59/year, forever. A one-time price roughly half of one
   competitor-year is an easy sentence: *one payment, no account, no cloud,
   works offline.*
3. **It's the cheapest thing to build.** A signed licence key validated
   offline against a public key baked into the app. No server, no accounts, no
   uptime, no GDPR surface. It fits the "no backend" decision the app has
   already made everywhere else.

**Price: £24 / €29 / $29 one-time** *(verify against conversion once there's a
trial funnel to measure)*. Deliberately not £9 — a serious tool priced like an
impulse buy reads as a hobby project, and this one competes on being trusted.

**The trial is the free tier.** 14 days, everything on, no nag over the sim —
one card in the settings window and one line in the tray menu. A racing overlay
that interrupts a race to sell you something has failed at being a racing
overlay.

**Fallback if conversion is hopeless.** The only honest place to draw a free
line is the **strategy layer** — free forever gets the six widgets and the fuel
*readouts*; the licence adds the engineer's calls (pit-exit, push-or-save,
traffic forecast, pit window, stint deg, projected finish). That's a real
product boundary rather than a grid, and it's the boundary the competitors
can't cross. Hold it in reserve; don't open with it.

**Not doing:** subscriptions, a launcher, in-app purchases, ads, affiliate
links, paid cosmetics, or anything that needs an account.

### What has to exist before anyone can be charged

Ordered as blockers, not preferences.

1. **A name that isn't "iRacing Overlay".** `iRacing` is a trademark of
   iRacing.com Motorsport Simulations. Descriptive use ("for iRacing", "reads
   iRacing telemetry") is normal and fine; *naming a commercial product after
   it* is not a fight worth having on day one. See [Naming](#naming).
2. **Confirmation that a paid third-party tool is permitted.** iRacing has a
   third-party developer / API policy and a trademark policy. **Read them, and
   ask, before taking money** — this is a 20-minute email and an existential
   risk if skipped. Every paid competitor in the table exists, which is strong
   evidence it's fine, but evidence isn't permission.
3. **A code-signing certificate.** See [Trust](#trust).
4. **A merchant of record**, so VAT/sales tax isn't a personal problem:
   Lemon Squeezy or Paddle. They handle EU VAT, US sales tax, invoicing and
   refunds, at roughly 5% + 50¢ *(verify)*.
5. **A LICENSE file and a source decision.** The repo currently has neither a
   licence nor a stated stance. Charging for a public repo with no licence is
   legally ambiguous in both directions. Pick one:
   - **Source-available, paid binaries** (e.g. PolyForm Noncommercial or a
     custom "read it, don't ship it" licence) — keeps the audit trail that
     makes this repo's discipline credible, keeps the auto-update feed public,
     and stops someone shipping a rebranded build. **Recommended.**
   - Closed source with a public release-only repo — safer commercially,
     loses the thing that makes the engineering claims checkable.
   - Fully open source — abandons the paid model; only pick this if the answer
     to "how does this get paid for" becomes "it doesn't".
6. **A privacy statement**, which in this case is three sentences and a
   selling point: *the app makes exactly two kinds of network request — a
   GitHub release check and a licence validation — sends no telemetry, has no
   account, and stores one JSON file on your machine.*
7. **A refund promise.** 14 days, no questions. It costs almost nothing at
   this price and it removes the last objection to an unfamiliar name.

### Naming

The product needs a name before it needs anything else on this list — the
installer, the certificate, the domain and the licence key all bake it in.

**Recommended: `Pitwall`.** The pit wall is literally where the race engineer
sits; it's one word, sim-racing-native without being a gag, and the product
*is* your pit wall. Reads well as a wordmark and pairs with the existing dark
panel identity.

Alternates, in order: **Boxbox** (the radio call to pit — playful, memorable,
harder to take seriously in a support email), **Standby** (the engineer's word,
but ambiguous as a software name), **Sector**, **Racecraft** (likely taken).

Checks before committing: `.app`/`.com` availability, a UK/EU trademark search
in class 9, an existing-product search on Steam and GitHub, and no collision
with an iRacing series or team name.

---

## Trust

For a Windows app downloaded from GitHub and pointed at a paid checkout,
**trust is the product surface that decides conversion**, not the widgets.

### Code signing — the single biggest gap

Today SmartScreen shows "unknown publisher" and the install instructions tell
users to click through it. That's acceptable for a handful of friends and
disqualifying for a paid product: the same click-through advice is what every
piece of malware asks for.

Options *(all figures verify before purchase — this market changes)*:

| | Rough cost | Notes |
|---|---|---|
| **Azure Trusted Signing** | ~$10/mo | Cheapest credible route. Microsoft-run, no hardware token, certificates issued per-signing. Identity validation required; individual/sole-trader enrolment exists but has waiting periods. **Try this first.** |
| OV certificate | ~£200–400/yr | Since 2023 all publicly trusted code-signing keys must live in FIPS-grade hardware, so this means a USB token or a cloud HSM — awkward with GitHub Actions. Reputation builds gradually. |
| EV certificate | ~£350–600/yr | Immediate SmartScreen reputation. Same hardware constraint. |

Whichever route: the signing step belongs in `release.yml`, the certificate
material belongs in GitHub Actions secrets or a cloud signing service, and the
README's "click More info → Run anyway" paragraph gets deleted the day it works.

### The rest of the trust surface

- **A website.** One page: what it is, three screenshots, the price, download,
  a changelog. Static, on the same domain as the checkout.
- **A visible changelog**, and an in-app *What's new* card after an
  auto-update. Silent updates to a racing overlay are unnerving.
- **A support channel that answers.** GitHub Issues for bugs; a small Discord
  is the sim-racing norm and doubles as the feedback loop the app can't get
  from telemetry, because it doesn't collect any.
- **Never restart mid-session.** Already true and already documented; it's a
  trust feature and should be said on the website, not just in the code.

---

## How success gets measured, without telemetry

The app collects nothing, so every metric is external. That's a constraint
worth accepting; it also means the numbers are few and honest.

| Signal | Source | What it tells you |
|---|---|---|
| Downloads per release | GitHub Releases API | reach |
| Trial starts → purchases | merchant-of-record dashboard | whether the product converts |
| Refund rate | same | whether it disappoints |
| Issue volume per release | GitHub | quality regressions |
| Update-adoption curve | release-asset download counts over time | whether auto-update actually works |
| Unprompted mentions | Discord, Reddit, iRacing forums | positioning |

Deliberately absent: usage analytics, feature-adoption stats, crash telemetry.
The cost is real — we will never know which widget people actually leave on.
The compensation is asking, in the one place there is to ask.

---

## Risks worth writing down

| Risk | Mitigation |
|---|---|
| **iRacing changes the SDK or its third-party policy** | The whole product depends on shared memory. Degrade-gracefully is already the rule; the policy question gets asked *before* launch, not after. |
| **irDashies ships the strategy layer** | It's open source and fast. The defence is not secrecy, it's that our version is measured and self-checking — and that shipping it first, well, is worth more than shipping it alone. |
| **Nobody pays for what a free tool nearly does** | The 14-day trial is the test. If it fails, the strategy-layer free line is the fallback, not a price cut. |
| **Support load from one person** | Zero-config is also a support strategy: no layout editor means no layout support. Keep it that way. |
| **A bad release reaches everyone automatically** | Already mitigated — updates download silently but only apply when the user restarts. Keep the release checklist. |
| **The name collides with something** | Do the searches before the certificate, not after. |
</content>
</invoke>
