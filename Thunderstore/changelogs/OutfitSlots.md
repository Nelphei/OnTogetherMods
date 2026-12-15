## 0.2.1

- The gear button at the end of the icon row can hide until you need it. Right-click the gear to arrange the icons and tick **Hide the gear until the mouse is near**: the gear fades out, and comes back when the mouse is near the icon row or the corner of the screen. Its place stays empty, so the icons never move. Tried in the game and works.

## 0.2.0

- 30 outfit slots instead of 9. Your outfits in slots 4-9 stay where they are.
- The outfit screen's style list shows 9 rows at a time. Turn the mouse wheel over it to move through the rest (a thin bar on its right edge shows where you are). It opens with the slot you're wearing in view. The quick-swap window's list scrolls too.
- New `Count` setting, if you'd like fewer slots: how many you have in all, from 4 to 30. It's under `[Slots]` in `BepInEx/config/nelphei.ontogether.outfitslots.cfg`, and the game needs a restart after you change it. The outfits in the slots above the number aren't lost: they stay in `OutfitSlots.json` and are back when you raise it again. A number lower than 30 hasn't been tried in the game yet.

## 0.1.4

- With Bubble Shell (the new dev console mod): `outfit` lists your outfits, `outfit 4` (or an outfit's name) puts one on, `outfit next` the next one, and `outfit copy 2 5` copies the outfit in slot 2 into slot 5. Not tried in the game yet.

## 0.1.3

- The icon row has a tray: click the gear button at its right end to open it. Icons you tuck away wait there and work just the same, and a green dot on the gear means a tucked-away mod is switched on.
- Right-click the gear (or click **Arrange icons** in the tray) to arrange the row: drag icons to reorder them, drag them into the tray and back, or click one to tuck it away or put it back. **Reset** puts every icon back. The arrangement is saved in `BepInEx/config/IconRow.json` and shared by every mod in this set. Update the other mods too, so all their icons can be arranged.

## 0.1.2

- In the Normal window mode (key 1), the icon and the quick-swap window also hide and show with the game's eye button in the top-right corner, as they already did in split screen and Desk mode.

## 0.1.1

- In the game's split-screen and Desk window modes (keys 2-4), the icon and the quick-swap window hide and show with the game's own UI when you click its eye button. Before, they always hid in Desk mode and stayed on in split screen. In the Normal window mode they always show.

## 0.1.0

- First version.
