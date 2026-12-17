## 0.3.8

- If the mod is taken out in the middle of a game, the others in your group are told that your sync is off. Nothing changes in normal play. Tried in the game with a friend and works.

## 0.3.7

- The gear button at the end of the icon row can hide until you need it. Right-click the gear to arrange the icons and tick **Hide the gear until the mouse is near**: the gear fades out, and comes back when the mouse is near the icon row or the corner of the screen. Its place stays empty, so the icons never move. Tried in the game and works.

## 0.3.6

- With Bubble Shell (the new dev console mod): `sync` says whether emote sync is on and who's in sync, and `sync on` / `sync off` switch it. Bubble Shell's `emote` and `sit` start in sync too. Not tried in the game yet.

## 0.3.5

- The icon row has a tray: click the gear button at its right end to open it. Icons you tuck away wait there and work just the same, and a green dot on the gear means a tucked-away mod is switched on.
- Right-click the gear (or click **Arrange icons** in the tray) to arrange the row: drag icons to reorder them, drag them into the tray and back, or click one to tuck it away or put it back. **Reset** puts every icon back. The arrangement is saved in `BepInEx/config/IconRow.json` and shared by every mod in this set. Update the other mods too, so all their icons can be arranged.

## 0.3.4

- Fixed players twitching in one of the innertube poses while sync was on. The game restarts that pose every quarter second, and keeping loops in step kept jumping it in between. Sync now leaves a pose alone until it has played for a moment.
- Works with 0.2.0 to 0.3.3.

## 0.3.3

- In the Normal window mode (key 1), the icon, the group window and the messages at the top also hide and show with the game's eye button in the top-right corner, as they already did in split screen and Desk mode.
- Works with 0.2.0 to 0.3.2.

## 0.3.2

- In the game's split-screen and Desk window modes (keys 2-4), the icon, the group window and the messages at the top hide and show with the game's own UI when you click its eye button. Before, they always hid in Desk mode and stayed on in split screen. In the Normal window mode they always show. Sync keeps working while they're hidden.
- Works with 0.2.0 to 0.3.1.

## 0.3.1

- The icon, the group window and the messages at the top hide in the game's Desk window mode (key 4, the small see-through window), and come back when you switch to another window mode. Sync keeps working meanwhile.
- The icon hides while Photo Mode is on.
- Works with 0.2.0, 0.2.1 and 0.3.0.

## 0.3.0

- An icon in the icon row at the bottom-right of the screen: two cheering friends, with a green dot while sync is on. Click it to turn sync on or off, and right-click it to show or hide the group window.
- 0.2.0, 0.2.1 and 0.3.0 work together, so not everyone has to update at once.

## 0.2.1

- Messages, the "Joining..." prompt and the group window show players' in-game names the way their name tags do, colours included. (They used to show Steam names.)

## 0.2.0

- If you're busy when someone picks a focus activity (typing, a window open, mid-emote, in the air), you join as soon as you're free, for up to 30 seconds.
- A **Join now** button leaves the chat box, closes the window or stops the emote, and joins straight away.
- Standing up tells the group, so nobody joins an activity that's already over.
- With Focus Anywhere installed, you can join on any ground.

## 0.1.0

- First version: emotes start together for the group, and you join each other's focus activities.
