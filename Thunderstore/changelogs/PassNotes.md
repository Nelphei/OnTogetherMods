## 0.2.1

- If the mod is taken out in the middle of a game, it stops listening for notes right away, not only when the game closes. And if Buddy Up is started again, Pass Notes still knows who your buddies are. Nothing changes in normal play. Works with 0.1.0 and 0.2.0. Taking it out and starting it again was tried in the game and works. The part about buddies was only checked outside it.

## 0.2.0

- Block a player: click **block** after their name in the People list, or at the top of your notes with them, then click again. Their notes stop reaching you, in this session and every later one, until you unblock them. They aren't told. The list is kept in `PassNotes.json`.
- Choose who can pass you notes, near the bottom of the People list: anyone here, Steam friends and [Buddy Up](https://github.com/Nelphei/OnTogetherMods#buddy-up) buddies, or nobody. Someone you've passed a note to can always answer it. Players with 0.2.0 see "(friends only)" or "(not taking notes)" by your name.
- The typing box has a thin pink edge, so you can tell it from the chat's.
- In mini mode with the UI hidden completely, you can pick whether a new note brings up the note button (**alert me**) or not (**do not disturb**), near the bottom of the People list.
- Works with 0.1.0: you can pass notes to a player who still has it, and block them.
- None of these have been tried in the game yet. Outside the game, the blocking and who-can-write rules were checked with pretend players.

## 0.1.0

- First version: private notes between you and one other player in your session who has the mod.
- Your notes show in a box made from the game's own chat box: lines like chat with the time in front (`3:45 PM Name: text`), a frame that comes out when you click its typing box, tabs and a handle to drag it by, and a side button that shrinks it to a small note button at the left edge of the screen. It starts shrunk.
- Or right-click the folded note icon to have them as a **Notes** tab inside the game's chat box, beside Global and Local. The same click gives them their own box back.
- Notes go straight to the other player through Steam's newer messaging, never through the game's chat, so the host and the other players' games don't get them.
- When a note arrives: a count on the note button, which stays in mini mode and when the eye button hides the game's UI, a count on the People tab, and a dot on the icon. "(not delivered)" after a note that got no answer.
- Notes are kept only while you're in the session and never written to a file. Players you've muted or ignored in the game's player list can't pass you notes.
- Passing notes was tried in the game and works. The chat-style box shows in the game, but dragging it, the Notes tab in the chat box and the note button in mini mode haven't been confirmed yet. Outside the game, the note format and the rules were checked with pretend players.
