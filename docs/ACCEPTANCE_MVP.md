# MVP1 acceptance: walk to Lira and talk, live (G7.6)

**Signed off by the owner, 2026-12-14.** "Everything else is great! [...] mvp1 worked!"

| Item | Value |
|---|---|
| Game | `main` at `ac08e31` (same game code and scene as `last-green/unity`, `c19d9d4`) |
| Engine tag | `engine-v0.1.0` (`7d8940f1`), started with `scripts\engine-up.ps1` |
| LLM | Ollama `qwen2.5:7b` |
| Scene | `Assets/Scenes/Thornfield.unity`, played in the Editor |

## What worked

- The owner played the scene live, talked to Lira over several messages, and accepted it. The owner did not give an exact turn count.
- Lira shows as a full character, not a grey placeholder.
- Before the owner played, one greeting sent straight to the engine got a live reply in 5.0 s.

## Defects (accepted for MVP1)

- The mouth movement looks weird while Lira speaks (`TICKETS.md` 28).
- Sending a new message erases the earlier conversation; it cannot be scrolled (`TICKETS.md` 29).

## Expected at this stage, not defects

- The world is grey placeholder walls and floors; the real sets come with M6.
- The player is a grey capsule (`TICKETS.md` 12).
- Lira's emotions are mild (`TICKETS.md` 26).
