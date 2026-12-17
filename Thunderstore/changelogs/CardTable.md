## 0.2.2

- If the mod is taken out in the middle of a game, it stops listening for Go Fish messages right away, not only when the game closes. Nothing changes in normal play. Tried in the game with a friend and works.

## 0.2.1

- The gear button at the end of the icon row can hide until you need it. Right-click the gear to arrange the icons and tick **Hide the gear until the mouse is near**: the gear fades out, and comes back when the mouse is near the icon row or the corner of the screen. Its place stays empty, so the icons never move. Tried in the game and works.

## 0.2.0

- Go Fish: a second tab in the window's title row. Start a table for 2 to 6 players, with computer players in the empty seats, and anyone in your session with Card Table can join it, taking a computer player's seat. Each player only ever gets their own cards. Not tried in the game yet.
- The icon shows a dot when it's your Go Fish turn with the window closed.
- Go Fish has its own stats, beside Solitaire's.

## 0.1.1

- The icon row has a tray: click the gear button at its right end to open it. Icons you tuck away wait there and work just the same, and a green dot on the gear means a tucked-away mod is switched on.
- Right-click the gear (or click **Arrange icons** in the tray) to arrange the row: drag icons to reorder them, drag them into the tray and back, or click one to tuck it away or put it back. **Reset** puts every icon back. The arrangement is saved in `BepInEx/config/IconRow.json` and shared by every mod in this set. Update the other mods too, so all their icons can be arranged.

## 0.1.0

- First version: Solitaire (Klondike), with pixel-art cards.
- Coming next: multiplayer card games, starting with Go Fish with other players in your session, and more card games after that.
