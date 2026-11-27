# User stories

Roles: **Guest** (no account), **Participant** (joined a room with a nickname), **Host** (created a room),
**Registered user** (optional account), **Admin**.

Release: **MVP** → **v2** → **v3**.

## E1. Training

| ID | Story | Acceptance criteria | Release |
| --- | --- | --- | --- |
| US-01 | As a guest, I want to start training with one button, so I don't waste time on settings. | "Train" button on the home page; session = 20 words; no account needed. | MVP |
| US-02 | As a guest, I want to see the word and two buttons DE / HET, so I can answer fast. | Buttons ≥ 48 px on a phone; ← / → keys on a laptop. | MVP |
| US-03 | As a guest, when I'm wrong I want the correct article, translation, example and rule, so I remember it. | Shows e.g. "het huis" + translation + example; rule hint if the word has a rule tag; "Next" button. | MVP |
| US-04 | As a guest, I want a summary at the end of a session, so I see my result. | Score, accuracy %, best streak, points earned, list of mistakes. | MVP |
| US-05 | As a guest, I want to pick a topic (food, home, work…), so I learn the vocabulary I need. | Topic list with word counts; session uses only that topic. | v2 |
| US-06 | As a guest, I want to train one rule (-je, -heid, -ing…), so I understand the pattern. | Rule card with exceptions before the session; only words with that rule tag. | v2 |
| US-07 | As a guest, I want a "Beat the clock" mode, so I train speed. | 60 seconds, no pauses between words; personal best is saved. | v2 |
| US-08 | As a guest, I want to fill in an article or deze/die/dit/dat in a sentence, so I use it in context. | Sentence with a gap; 2–4 options. | v3 |
| US-09 | As a guest, I want to hear the word, so I learn it by ear. | Speaker icon; Web Speech API, nl-NL / nl-BE voice. | v3 |

## E2. Progress and spaced repetition

| ID | Story | Acceptance criteria | Release |
| --- | --- | --- | --- |
| US-10 | As a guest, I want missed words to appear more often, so I learn efficiently. | Leitner, 5 boxes; wrong → box 1; correct → +1 box; intervals 0 / 1 / 3 / 7 / 21 days. | MVP |
| US-11 | As a guest, I want my progress saved without an account, so I don't have to register. | Progress, points and medals in localStorage; survive closing the tab. | MVP |
| US-12 | As a guest, I want a statistics page, so I see my growth. | Learned words (box 5), 7-day accuracy, day streak, top 10 hardest words. | v2 |
| US-13 | As a guest, I want a "My mistakes" mode, so I fix my weak spots. | Session only from missed words; disabled when there are none. | v2 |

## E3. Points, statuses, medals

| ID | Story | Acceptance criteria | Release |
| --- | --- | --- | --- |
| US-14 | As a guest, I want points for answers, so I feel progress. | Points per the scoring table; "+15" pops up near the button; mistakes never subtract. | MVP |
| US-15 | As a guest, I want to see my streak and multiplier, so I try not to make mistakes. | Streak counter on screen; ×1.5 from 10, ×2 from 25; a mistake resets it. | MVP |
| US-16 | As a guest, I want a status for my total points, so I have a goal. | 6 statuses; progress bar to the next one; animation on level-up. | MVP |
| US-17 | As a guest, I want drawn medals for achievements, so I can collect them. | Awarded as soon as the condition is met; popup with the image; at least 4 medals in MVP. | MVP |
| US-18 | As a guest, I want a medal showcase, so I see what I have and what's missing. | Earned in colour, locked in grey with the condition; hidden medals shown as "?". | v2 |
| US-19 | As a guest, I want bronze / silver / gold tiers, so there's room to grow. | Three thresholds per medal; one SVG, colour set by a variable. | v2 |
| US-20 | As a guest, I want a daily bonus, so I practise regularly. | +20 for the first session of the day; bonuses for 3 / 7 / 30 days in a row. | v2 |

## E4. Challenge (via link, play any time)

| ID | Story | Acceptance criteria | Release |
| --- | --- | --- | --- |
| US-21 | As a host, I want to create a challenge without registering, so I can quickly invite friends or a class. | Choose topic, word count (10/20/30) and duration (1 h / 24 h / 7 days); everyone gets the same words. | v2 |
| US-22 | As a host, I want a link, a code and a QR code, so I can send or show the invitation. | Code like HET-4821; Copy and Share buttons (Web Share API); QR opens the same link. | v2 |
| US-23 | As a participant, I want to join via link or QR and only type a nickname, so I can play right away. | Nickname 2–16 chars; taken nickname → suggestion "Kostia 2"; profanity filter; ≤ 2 screens from scan to first word. | v2 |
| US-24 | As a participant, I want to see my place on the leaderboard, so I can compare myself with others. | Nickname, status icon, points, time; ties broken by speed; own row highlighted. | v2 |
| US-25 | As a participant, I want challenge points added to my total, so playing counts. | Anonymous ID from localStorage links the room to personal progress on this device; Kampioen medal for 1st place. | v2 |

## E5. Live competition (everyone at once)

| ID | Story | Acceptance criteria | Release |
| --- | --- | --- | --- |
| US-26 | As a host, I want a lobby with joined players and a Start button, so I start when everyone is ready. | Nicknames appear in real time (SignalR); player counter; up to 50 players per room. | v3 |
| US-27 | As a host, I want a shared screen for a projector, so everyone sees the word and results. | Big word, timer, number of answers; top 5 after each word; podium of 3 at the end. | v3 |
| US-28 | As a participant, I want only DE / HET and my result on my phone, so I can watch the shared screen. | Buttons active only while the timer runs; then correct/wrong and rank; reconnect without losing points. | v3 |
| US-29 | As a host, I want to remove a participant, so I can remove an offensive nickname. | Remove button in lobby and during the game; removed player can't rejoin from the same device. | v3 |

## E6. Account (optional)

| ID | Story | Acceptance criteria | Release |
| --- | --- | --- | --- |
| US-30 | As a guest, I want to create an account and keep what I earned, so I don't lose my progress. | E-mail registration (ASP.NET Core Identity); points, medals and boxes move from localStorage to the server. | v3 |
| US-31 | As a registered user, I want the same progress on laptop and phone, so I can practise anywhere. | Same points and medals after logging in on a second device; conflicts resolved by the latest answer per word. | v3 |

## E7. Administration

| ID | Story | Acceptance criteria | Release |
| --- | --- | --- | --- |
| US-32 | As an admin, I want to import the word list from CSV, so I don't type words by hand. | Columns: text, article, translation, example, topic, rule; duplicates skipped with a report. | MVP (seed file), v3 (page) |
| US-33 | As an admin, I want to edit words and rules, so I can fix mistakes. | CRUD pages behind the Admin role. | v3 |

## E8. Non-functional

| ID | Story | Acceptance criteria | Release |
| --- | --- | --- | --- |
| US-34 | As a phone user, I want a comfortable small-screen UI. | Works from 360 px width; no horizontal scrolling. | MVP |
| US-35 | As a phone user, I want to install the trainer and use it offline (on the train). | PWA manifest and icon; solo training works offline; competitions online only. | v2 |
| US-36 | As a host, I want fair results, so nobody cheats. | In competitions the server checks answers and measures time; the client never receives the answer in advance. | v2 |
