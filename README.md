# De of Het? — Dutch article trainer

A web app for practising the articles of Dutch nouns (**de** or **het**) on a laptop or a phone.
Players earn points, unlock statuses and medals, and can compete in groups by opening a link
or scanning a QR code — no registration needed.

## Features

- **Quick training** — 20 words per session, one tap per answer (DE / HET), keyboard ← / → on a laptop.
- **Feedback that teaches** — on a mistake: the correct article, translation, an example sentence
  and the rule behind it (e.g. *words ending in -je are always het*).
- **Modes** — by topic, by rule (with a rule card and exceptions), *My mistakes*, *Beat the clock* (60 s),
  and *In a sentence* (de/het, deze/dit, die/dat in context). Words can be read aloud (Web Speech API).
- **Spaced repetition** — a 5-box Leitner system shows the words you miss more often.
- **Points, statuses and medals** — speed bonus, streak multipliers, daily bonus, six statuses from
  *Nieuwkomer* to *De Grote Het-Held*, seven drawn SVG medals with bronze / silver / gold.
- **Statistics** — words learned, 7-day accuracy, day streak, answers per day, hardest words.
- **Challenges** — create a room, share the link or QR code; everyone plays the same words whenever they
  like and appears on one leaderboard. Only a nickname is needed. Answer times are measured on the server.
- **Live games** — Kahoot-style over SignalR: the word on a shared screen, answers from phones,
  top 5 after every word and a podium at the end. Players can reconnect without losing points;
  the host can remove players.
- **Optional account** — e-mail + password (ASP.NET Core Identity); progress from laptop and phone is merged.
- **Admin page** — edit the word list or import it from CSV.
- **Works offline** as an installable PWA for solo training (the word list is cached).
- **Nine interface languages** — English, Nederlands, Français, Deutsch, Español, Русский, Українська, العربية, 中文:
  menus, rule explanations, medal conditions (with each language's plural forms, from one form in Chinese to six
  in Arabic), dates and word translations. Arabic mirrors the layout right to left, while Dutch words, sentences and
  the de/het buttons stay left to right. The Dutch interface shows no translations (full immersion). Switching takes
  effect at once, without reloading the page. The choice is remembered; the first visit uses the browser language.
- **Colour themes** — as on the device, light, strong light, dark, high contrast and sepia (see below).
- **Theory** — two short lessons (what de and het are; what the article changes) and a dictionary of all words with
  the player's own progress, in all nine languages (see below).

## Architecture

```mermaid
flowchart LR
    Phone[Phone / laptop browser<br/>Blazor WebAssembly PWA] -- REST --> Api[ASP.NET Core API]
    Phone -- SignalR --> Hub[LiveHub]
    Api --> Db[(SQLite<br/>EF Core)]
    Hub --> Games[LiveGameService<br/>in memory]
    Core[DeHetWoorden.Core<br/>shared logic] -.-> Phone
    Core -.-> Api
```

One ASP.NET Core app serves both the API and the Blazor client. All game rules (scoring, Leitner boxes,
medals, live game state, nickname rules) live in `DeHetWoorden.Core`, which is shared by client and server
and covered by unit tests.

- Solo progress is stored in the browser (`localStorage`); no account needed.
- Challenges are stored in the database; live games are kept in memory (they last minutes).
- Each player has a private id (only on their device) and a separate public id shown on leaderboards,
  so nobody can answer for someone else.

## Scoring

| Event | Points |
| --- | --- |
| Correct answer | +10 |
| Answer under 2 seconds | up to +5 |
| Streak of 10+ / 25+ | ×1.5 / ×2 |
| Correct on a word you missed before | +5 |
| Wrong answer | 0 (resets the streak, never subtracts) |

## Getting started

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) (LTS, supported until November 2028).

```bash
dotnet test                                      # unit, component and integration tests
dotnet run --project src/DeHetWoorden.Api        # app + API on http://localhost:5xxx
dotnet format                                    # code style from .editorconfig (CI checks it)
```

Shared build settings live in `Directory.Build.props` (target framework, nullable, the .NET analyzers)
and package versions in `Directory.Packages.props`. On GitHub Actions a warning fails the build.

The SQLite database (`dehetwoorden.db`) is created with EF Core migrations and filled with the starter
word list on first run. After changing the data model, add a migration:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/DeHetWoorden.Api --output-dir Data/Migrations
```

A database created by an older version (before migrations) is not upgraded: the app stops with a
message asking to delete the file, and a new one is created on the next start.

The database runs in WAL mode (write-ahead logging), so it is three files: `dehetwoorden.db`,
`dehetwoorden.db-wal` and `dehetwoorden.db-shm`. Keep them together on a local disk — WAL does not work
on a network share. To copy the database, either stop the app and copy all three files, or make a
consistent copy while it runs: `sqlite3 dehetwoorden.db ".backup copy.db"`. Copying only the `.db` file
of a running app can lose the latest answers.

### Load test

`ChallengeLoadTests` plays one challenge with 200 players at the same time (10 words each, 0.5–1.5 s
between words) against the real API and a real SQLite file. It takes about a minute and depends on the
machine, so a plain `dotnet test` and CI skip it. Run it on purpose:

```powershell
$env:DHW_LOAD_TESTS = "1"   # PowerShell; in bash: DHW_LOAD_TESTS=1 dotnet test ...
dotnet test -c Release --filter "FullyQualifiedName~ChallengeLoadTests" --logger "console;verbosity=detailed"
```

It prints a `RESULT` line (errors, median, p95, max response time) and fails if any answer failed.

### Admin page

The admin account is created at startup from two settings. Without both, there is no admin page.
Never put the password in `appsettings.json` — the repository is public.

Locally (stored outside the project folder):

```bash
dotnet user-secrets set "Admin:Email" "you@example.com" --project src/DeHetWoorden.Api
dotnet user-secrets set "Admin:Password" "a-long-unique-password-1" --project src/DeHetWoorden.Api
```

On a hosting platform: environment variables `Admin__Email` and `Admin__Password` (mark the password as secret).
The password needs at least 8 characters with a digit and a lower-case letter. Log in on the Account page
with these credentials. Because the account exists before anyone can register, nobody else can claim
the admin e-mail; if someone registered it earlier, the configured password replaces theirs.

### Rate limits

Public endpoints are limited per client IP (section `RateLimits` in `appsettings.json`): creating rooms,
joining rooms and the account endpoints, plus a maximum number of live games in memory. The defaults
leave room for a whole class behind one school IP. Behind a proxy the client IP is taken from
`X-Forwarded-For`; if the host does not send that header, all visitors share one limit, so raise the
values or set `RateLimits__Enabled=false`.

## Colour themes

Where the header has room — phones from 390 px wide and screens from 850 px — the theme has its own button
next to the language; on narrower screens (and from 700 to 849 px, where the menu links share the header
row) the themes are at the bottom of the language menu. The switch between the two is pure CSS, so turning
a phone or resizing a window just works. The theme is applied at once and remembered on
this device only (`localStorage` key `dhw.theme`, not synced to the account), so a phone can be dark while
the laptop is light. Nothing saved, or a value the app does not know, means *As on the device*.

| Theme | Code | What it is |
| --- | --- | --- |
| As on the device | `system` | light or dark, following the phone or computer setting (the default) |
| Light | `light` | the original colours, unchanged |
| Strong light | `strong` | light with the original weak spots fixed: darker het, error and warning text, white text on the green and red cards, grey text on switches, visible text field frames and chart bars, dark podium digits |
| Dark | `dark` | dark backgrounds, lighter de/het colours; status icons get a light circle |
| High contrast | `contrast` | black on white, black borders, a thicker focus ring |
| Sepia | `sepia` | warm paper colours |

The meaning of the colours is the same everywhere (de blue, het pink, right green, wrong red); the QR code
stays dark on white and the flags keep their real colours. Every theme except the plain light one meets
WCAG AA: `ColorContrastTests` checks the colour pairs of each theme, and the plain light theme keeps a
listed set of old gaps on purpose (the strong light theme is the fixed version).

How it works: every colour in `app.css` is a CSS variable. `:root` holds the light values, and each theme
has a block `:root[data-theme="…"]` that overrides some of them. A small script in `index.html` sets
`data-theme` on `<html>` before the stylesheet loads, so a dark page never flashes light; without the
attribute, `@media (prefers-color-scheme: dark)` applies the dark block.

To add a theme:

1. `app.css`: a block `:root[data-theme="code"] { --bg: …; … }` with the colours that differ from light
   (and `color-scheme: dark;` if it is a dark theme).
2. `index.html`: the browser bar colour in `window.dhwThemes` (`code: "#rrggbb"`).
3. `ThemeService.cs`: a line `new("code", "icon")` in `All`.
4. `Texts.cs`: the name `theme.code` in all nine languages.
5. Run the tests: they fail until the block, the bar colour and the names exist and the colours pass the
   contrast checks.

## Theory

The home page has a *Theory* section below *Play with others*:

- **What are de and het?** (`/theory/basics`) — the two genders, rules without exceptions (plural, diminutives),
  hints with links to the rule cards, compound words, words with two articles, Belgium and the Netherlands.
- **What the article changes** (`/theory/grammar`) — a de-word next to a het-word: deze/dit, die/dat, the adjective
  ending (een groot boek), welk/welke, ons/onze, hij/het. A table on a laptop, one card per row on a phone.
- **Dictionary** (`/theory/words`) — every word of the app from the live word list, filtered by article, topic or
  search (Dutch or translation), with the player's own progress per word.

The Dutch interface shows the lessons in simple Dutch without translations. Everything works offline.

Where the content lives (`src/DeHetWoorden.Client/Theory`):

- `TheoryLessons.cs` — the structure of the lessons as typed blocks (heading, paragraph, tip, list item with rule
  links, examples, comparison table, buttons) and all their Dutch, written once for every language. Markup without
  HTML: `**bold**`, `{de}` / `{het}` for an article (shown in its colour, checked by the tests).
- `TheoryTexts.<Language>.cs` — the text around the Dutch for one language, keyed by block id. A text refers to
  the Dutch of its block as `{0}`, `{1}`…, so every language can follow its own word order.
- Lesson titles, buttons and the dictionary's labels are ordinary interface texts in `Texts.cs`.

`TheoryContentTests` check that every language has every text and nothing more, that each text uses exactly the
Dutch of its block, that each language is in its own script, and that every article in the lessons matches the
word list (plurals never take het).

To add a lesson: add a `Lesson` to `TheoryLessons` (and to `All`), its texts to every `TheoryTexts` file, and its
title and subtitle (`theory.<slug>`, `theory.<slug>.sub`) to `Texts.cs`; the tile, the page and "previous / next"
follow. To add a language: a new `TheoryTexts.<Language>.cs`, an entry in `TheoryTexts.Languages` and `For`.

## Word list

`src/DeHetWoorden.Core/Data/words.csv`, semicolon-separated: `text;article;translation;example;topic;rule`.
It seeds the database on first run; after that the admin page manages the words.

## Ideas for later

- More words (A2–B1 frequency list) and translations into other languages
- A "listen" button in the dictionary and for the lesson examples; show 🔊 only on devices that have a Dutch voice
- Deployment to Azure App Service with a GitHub Actions workflow

User stories and acceptance criteria: [docs/user-stories.md](docs/user-stories.md).
