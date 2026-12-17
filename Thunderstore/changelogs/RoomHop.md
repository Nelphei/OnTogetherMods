## 0.1.3

- If the mod is taken out in the middle of a game, it stops listening for sessions right away, and a request to join that's still waiting for an answer is cancelled. Nothing changes in normal play. Taking it out was tried in the game and works, but not with a request waiting.

## 0.1.2

- The gear button at the end of the icon row can hide until you need it. Right-click the gear to arrange the icons and tick **Hide the gear until the mouse is near**: the gear fades out, and comes back when the mouse is near the icon row or the corner of the screen. Its place stays empty, so the icons never move. Tried in the game and works.

## 0.1.1

- Friends tab: a session's name could be missing (or cut short) when it had symbols, letters from other alphabets, emoji or bigger text in it. The row is lower there than on the other tabs, and the name was hidden for being too tall for it.

## 0.1.0

- First version: the session list in a window inside the world (search, tags, voice, hide full, hide ask, sort), hopping to another session with Join or Ask after a check and a "Hop to ...?" box (with a warning when you're the host), and joining by session code.
- A Friends tab with the sessions your Steam friends are in, and notes with a Follow button when someone you were with hops to another session.
- A Saved tab: favourite hosts (click the star beside a session; a bell tells you when they open one), "Tell me" on full sessions for a note when there's room, and the sessions you've been in lately.
- Commands for Bubble Shell's console: `rooms` (also `rooms friends` and `rooms <text>`), `hop <number, name or session code>` with `hop yes` / `hop no`, `back` and `follow`.
- The window and the session list work. Hopping, the Friends tab, the notes, the Saved tab and the commands aren't confirmed in the game yet.
