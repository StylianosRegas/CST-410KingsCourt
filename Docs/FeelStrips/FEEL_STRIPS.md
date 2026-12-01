# Feel strips: CST-410 Period 23

Durations are a **first draft** set against the 0.1 / 0.2 / 0.4 / 0.6 s anchors. The team has not yet tuned them in Play mode.
Frames come from an automated Play-mode run at `Time.timeScale = 0.1`, rendered from the scene camera, 70% through each phase.
Fields marked `___` need the team or the other team.

## Header post 1: The moment the King confirms the card to enact
- **Moves:** the chosen card lifts, then travels to the ENACTED slot and settles from a slight overshoot.
- **Sound:** one low thud at the start of Impact.
- **Stays still:** the rejected card (it only fades), the table and the camera.
- **Total:** 0.70 s. Once per round (twice with Double Decree), so each phase stays at or under 0.25 s.
- **Other team's felt word:** ___

| Frame post title | Image |
|---|---|
| 1 · BEFORE · 0.10 s | 1_choice_1_BEFORE.png |
| 2 · ANTICIPATION · 0.25 s | 1_choice_2_ANTICIPATION.png |
| 3 · IMPACT · 0.20 s | 1_choice_3_IMPACT.png |
| 4 · SETTLE · 0.15 s | 1_choice_4_SETTLE.png |

## Header post 2: The moment the executed player's loyalty card flips face up
- **Moves:** only the card, one flip. The faction line appears after the card is already readable.
- **Sound:** one snap at the start of Impact (the flip).
- **Stays still:** the card during the 0.60 s pause while the room darkens, and the player's name.
- **Total:** 1.37 s.
- **Other team's felt word:** ___

| Frame post title | Image |
|---|---|
| 1 · BEFORE · 0.20 s | 2_reveal_1_BEFORE.png |
| 2 · ANTICIPATION · 0.60 s | 2_reveal_2_ANTICIPATION.png |
| 3 · IMPACT · 0.12 s | 2_reveal_3_IMPACT.png |
| 4 · SETTLE · 0.45 s | 2_reveal_4_SETTLE.png |

Bag test: key `2` plays one thing at a time with the pause; key `4` shows everything at once. Which one the team watched: ___

## Header post 3: The moment the Jester's execution ends the game
- **Moves:** the winner banner slams in from oversize.
- **Sound:** one chord hit at the start of Impact, after silence.
- **Stays still:** everything during the fade to black.
- **Why they won, on screen:** "Sam was the Jester. The Jester wins by getting executed."
- **Total:** 1.90 s. Once per game.
- **Other team's felt word:** ___

| Frame post title | Image |
|---|---|
| 1 · BEFORE · 0.20 s | 3_win_1_BEFORE.png |
| 2 · ANTICIPATION · 0.60 s | 3_win_2_ANTICIPATION.png |
| 3 · IMPACT · 0.20 s | 3_win_3_IMPACT.png |
| 4 · SETTLE · 0.90 s | 3_win_4_SETTLE.png |

## Five plays per moment, changing one value (team)
| Moment | Play | Value changed | One word |
|---|---|---|---|
| Choice | 1 (as shipped) | none | ___ |
| Choice | 2 to 5 | ___ | ___ |
| Reveal | 1 (as shipped) | none | ___ |
| Reveal | 2 to 5 | ___ | ___ |
| Win | 1 (as shipped) | none | ___ |
| Win | 2 to 5 | ___ | ___ |

## Backlog post (proposed, team to confirm)
**Reveal feel: executed player's loyalty card.**
Acceptance: Before 0.20 s; Anticipation 0.60 s with the card still while the screen darkens; Impact 0.12 s flip with one sound; Settle 0.45 s with the faction line appearing after the card.
Moved below the cut line to make room: ___
Who is finishing what: ___

## How to run
Open `Assets/Scenes/Feel_Lab.unity`, press Play. Keys: `1` choice, `2` reveal, `4` reveal all at once, `3` win, `T` slow motion.
Select a moment object under FeelCanvas to change its four durations. Values changed in Play mode are lost on exit: use Copy Component, exit, then Paste Component Values.

## Credit
Scene, scripts and the three placeholder sounds (synthesised in code) were made with Claude (AI code assistance). Cards use the project's existing CardView prefab.
