# De of Het? — Dutch article trainer

A web app for practising the articles of Dutch nouns (**de** or **het**) on a laptop or a phone.
Players earn points, unlock statuses and medals, and can compete in groups by opening a link
or scanning a QR code — no registration needed.

> Status: early development. The core logic (scoring, spaced repetition, statuses) is implemented
> and tested; the trainer UI is the next milestone.

## Features (planned)

- **Quick training** — 20 words per session, one tap per answer (DE / HET), keyboard ← / → on a laptop.
- **Feedback that teaches** — on a mistake: the correct article, translation, an example sentence
  and the rule behind it (e.g. *words ending in -je are always het*).
- **Spaced repetition** — a 5-box Leitner system shows the words you miss more often.
- **Points, statuses and medals** — streak multipliers, speed bonus, six statuses from
  *Nieuwkomer* to *De Grote Het-Held*, bronze/silver/gold medals.
- **Group challenges** — create a room, share the link or QR code, everyone plays the same words
  and appears on one leaderboard.
- **Live mode** — Kahoot-style: words on a shared screen, answers from phones, real-time
  leaderboard (SignalR).
- **Works offline** as an installable PWA for solo training.

## Tech stack

| Layer | Technology |
| --- | --- |
| Client | Blazor WebAssembly (PWA) |
| API | ASP.NET Core Web API, EF Core |
| Real-time | SignalR |
| Database | SQLite (dev) → SQL Server / Azure SQL |
| Tests | xUnit |
| CI | GitHub Actions |

## Project structure

```
src/
  DeHetWoorden.Core/     domain logic: words, Leitner progress, scoring, statuses
  DeHetWoorden.Client/   Blazor WebAssembly PWA (word list in wwwroot/data/words.csv)
  DeHetWoorden.Api/      Web API for rooms and leaderboards (from v2)
tests/
  DeHetWoorden.Tests/    xUnit tests for Core
docs/
  user-stories.md        user stories and release plan
```

## Scoring

| Event | Points |
| --- | --- |
| Correct answer | +10 |
| Answer under 2 seconds | up to +5 |
| Streak of 10+ / 25+ | ×1.5 / ×2 |
| Correct on a word you missed before | +5 |
| Wrong answer | 0 (resets the streak, never subtracts) |

## Getting started

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet test
dotnet run --project src/DeHetWoorden.Client
```

## Word list

`src/DeHetWoorden.Client/wwwroot/data/words.csv`, semicolon-separated:
`text;article;translation;example;topic;rule`.

## Roadmap

1. **MVP** — solo training, scoring, statuses, first medals, progress in the browser.
2. **v2** — group challenges via link/QR, topics and rule modes, offline PWA.
3. **v3** — live competitions with SignalR, optional accounts with sync, admin pages.

Details: [docs/user-stories.md](docs/user-stories.md).
