## 0.2.1

- When one of the other mods in this set is started again in the middle of a game, its commands in the console go to the new copy, and so do the checks `tp` makes with Buddy Up and Desk Swarm. Nothing changes in normal play. Tried in the game and works.

## 0.2.0

- Debug tools. They only look: nothing is sent or changed, and only you see them.
- `errors` lists what went wrong since the game started, with a guess at which mod it came from. `errors copy` puts them on the clipboard for a bug report.
- `netgraph` shows ping, connection quality and traffic in a small graph. `netlog` lists the game's network calls as they happen (names and sizes, never what's in them), and `netlog top` shows the biggest.
- `xray areas`, `range`, `water`, `colliders` and `ghosts` draw what the game hides: trigger areas, how far local chat reaches, where swimming starts, solid shapes, and where the network last put each player.
- `wireframe` draws the world as wires.
- `test` goes through a checklist from `tests.txt` and notes what passed and what didn't.
- Tried in the game and works, apart from `xray areas`, `xray range`, `errors copy` and `netlog`'s word filters (`only` and `hide`), which haven't been tried yet.

## 0.1.1

- The gear button at the end of the icon row can hide until you need it. Right-click the gear to arrange the icons and tick **Hide the gear until the mouse is near**: the gear fades out, and comes back when the mouse is near the icon row or the corner of the screen. Its place stays empty, so the icons never move. Tried in the game and works.

## 0.1.0

- First version: a dev console that drops down from the top of the screen (the ` key or the bubble icon), with soft teal pixel text and bubbles.
- Commands to teleport (`tp`), sit (`sit`, `stand`), emote, chat (`say`) and look things up (`players`, `session`, `net`, `mods`, `fps`, `where`, `version`).
- Toys: `fortune`, `roll`, `flip`, `8ball`, `duck`, `sudo`, `hack` and `train`, plus `bighead` and `tiny`, which only you see.
- Your own commands with `alias`, keys that run commands with `bind`, and `autoexec.cfg` for commands to run every time you enter the world (`reload` reads them again after editing).
- `motd` shows the welcome message again with a new tip, plus your own message from `motd.txt`.
- `open` does what clicking any mod's icon does (and `open <mod> right` its right-click). Outfit Slots, Teleport Spots, Buddy Up, Emote Sync, Desk Swarm, Session Manager, Chat Range, Desk Snap, Photo Mode and Song Player add their own commands in their newest versions (`outfit`, `spot`, `buddy`, `sync`, `swarm`, `kick`, `range`, `snap`, `photo`, `song`...).
- Not tried in the game yet.
