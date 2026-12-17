## 0.3.5

- If the mod is taken out in the middle of a game, it tidies up first. You stop flying, and your swarm ends (or you leave the one you're in) for everyone in it. Nothing changes in normal play. Tried in the game with a friend and works.

## 0.3.4

- The gear button at the end of the icon row can hide until you need it. Right-click the gear to arrange the icons and tick **Hide the gear until the mouse is near**: the gear fades out, and comes back when the mouse is near the icon row or the corner of the screen. Its place stays empty, so the icons never move. Tried in the game and works.

## 0.3.3

- With Bubble Shell (the new dev console mod): `swarm` shows what's going on, `swarm fly` / `swarm land`, `swarm lead` / `swarm end`, `swarm join <name>` / `swarm leave`, `swarm form heart` (any shape) and `swarm spread 1.4`. Not tried in the game yet.
- Teleporting while you fly (Bubble Shell's `tp`) carries on flying from the new spot instead of snapping back, and your swarm catches up. Not tried in the game yet.

## 0.3.2

- Fixed: leaving a session while your desk was flying (on your own or in a swarm) made your next sit-down, in any session, put you back where you had been flying.

## 0.3.1

- The icon row has a tray: click the gear button at its right end to open it. Icons you tuck away wait there and work just the same, and a green dot on the gear means a tucked-away mod is switched on.
- Right-click the gear (or click **Arrange icons** in the tray) to arrange the row: drag icons to reorder them, drag them into the tray and back, or click one to tuck it away or put it back. **Reset** puts every icon back. The arrangement is saved in `BepInEx/config/IconRow.json` and shared by every mod in this set. Update the other mods too, so all their icons can be arranged.

## 0.3.0

- Fly through buildings: a new switch in the window, on by default. Your desk flies through bridges, buildings, fences and everything else on the islands, so it doesn't get caught on them anymore, but it never goes down through the ground or water. Switch it off to land on roofs and bridges again.
- While you lead a swarm, your followers fly through buildings when you do. Followers need 0.3.0 for this; on 0.2.0 they fly as before.

## 0.2.0

- Five new flying shapes: Heart (a heart standing up over your head), Wheel (a Ferris wheel turning over your head), Twister (a spinning spiral winding up around you), Wave (a row beside you with a ripple running along it) and Stairs (steps climbing into the sky ahead of you).
- Landing shapes: Row, Class, Circle, Table and Grid. The desks come down and sit on the ground: side by side with you, in rows facing you, in a circle with you, across a table from each other, or in an even square grid like drones before a show. They hop up while you move off and land again when you stop.
- Everyone in a swarm needs 0.2.0 for the new shapes. A follower on 0.1.0 stays in the last shape it knew.

## 0.1.0

- First version.
