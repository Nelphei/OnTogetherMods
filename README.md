# On-Together Mods

Small [BepInEx 5](https://github.com/BepInEx/BepInEx) mods for On-Together, the cozy co-working game by GigaPuff. They're client-side, and none of them touch tickets, the shop, achievements or other players' saves. Most are cosmetic; Session Manager gives a session's host tools to run it.

This is an unofficial fan project, not made or supported by GigaPuff.

> **Early days.** Mods marked **pre-release** haven't been tried in the game yet in their current version. Most of the others have only been tried on their own, not in a full lobby with other players, so expect rough edges. See [What's been tested](#whats-been-tested).

## Installing

### Windows: all the mods at once

This installs [r2modman](https://github.com/ebkr/r2modmanPlus) (a mod manager) and every mod from [Thunderstore](https://thunderstore.io/c/on-together/), plus [Live Swap](#live-swap) from its release here (Thunderstore doesn't allow it), set up in an r2modman profile called **SoapieScripts**. Open PowerShell (press the Windows key, type `powershell`, press Enter), paste this line and press Enter:

```
irm https://raw.githubusercontent.com/Nelphei/OnTogetherMods/master/Installer/Install.ps1 | iex
```

Or download [Install.cmd](Installer/Install.cmd) and double-click it. When it's done, r2modman opens: pick On-Together, then the SoapieScripts profile, then **Start modded**.

Run it again any time to update the mods. Other mods in the profile, your mod settings and mods you've switched off in r2modman stay as they are. Thunderstore can be a version or two behind the releases below.

### Mac: all the mods at once

This installs [r2modmac](https://github.com/Zard-Studios/r2modmac) (a Mac mod manager) if you don't have it, and saves `SoapieScripts.r2z` in your Downloads folder: a profile file listing every mod from [Thunderstore](https://thunderstore.io/c/on-together/). [Live Swap](#live-swap) isn't in it, since r2modmac only imports mods that are on Thunderstore. Open Terminal (press Cmd + Space, type `terminal`, press Enter), paste this line and press Enter:

```
curl -fsSL https://raw.githubusercontent.com/Nelphei/OnTogetherMods/master/Installer/install-mac.sh | bash
```

r2modmac needs Apple's command line developer tools to start a modded game. If your Mac doesn't have them, a box from Apple pops up while the line runs: click **Install**, then **Agree**. It's a big download, and the line waits for it.

When it's done, r2modmac opens. In r2modmac:

1. Pick On-Together.
2. Click **Import Profile**, then **Select .r2z or .zip file**, and pick `SoapieScripts.r2z` from Downloads.
3. Choose **MacOS** and click **Import**. r2modmac downloads the mods itself.
4. Click **Apply to Game**, then **Launch Modded**.

To update the mods later, use the profile's **Updates** tab in r2modmac. To get mods that came out since, run the line again and drag the new `SoapieScripts.r2z` onto the open profile. If you copied mods into r2modmac's `BepInEx/plugins` folder by hand before, delete those folders so they don't load twice.

### Windows: any mod, without a mod manager

If you'd rather not use a mod manager, [Add-Mod.cmd](Installer/Add-Mod.cmd) puts mods straight into the game folder from their [Thunderstore](https://thunderstore.io/c/on-together/) links. It works for any On-Together mod there, not just these, and brings BepInEx and the mods a mod needs along with it. Download it, double-click it and paste a link. Or run it from a command prompt:

```
Add-Mod https://thunderstore.io/c/on-together/p/SoapieScripts/Photo_Mode/
```

Before it installs anything, it looks inside each mod's code, without running it, and lists what the mod can reach: the internet, other programs, Windows itself and so on. If something is worth knowing about, it asks first. That look gives you questions to ask, not proof that a mod is safe, and plenty of honest mods get a mark.

| Command | What it does |
|---|---|
| `Add-Mod <link> <link>` | Installs those mods, or updates them if they're already there |
| `Add-Mod <link> -LookOnly` | Looks inside a mod and installs nothing |
| `Add-Mod -List` | Shows the mods in the game |
| `Add-Mod -Update` | Gets the newest version of every Thunderstore mod in the game |
| `Add-Mod -UpdateAll` | The same, plus the mods you put in by hand or unzipped from a download, each updated in the folder it's in |
| `Add-Mod -Remove SoapieScripts-Photo_Mode` | Takes a mod out (its settings are kept) |

[Live Swap](#live-swap) isn't on Thunderstore, so `Add-Mod SoapieScripts-Live_Swap` (or the link of its release here) gets it from GitHub, and `-Update` and `-UpdateAll` update it from there.

To update every mod in the game at once, download [Update-Mods.cmd](Installer/Update-Mods.cmd) and double-click it (it runs `Add-Mod -UpdateAll`). Mods that Thunderstore doesn't have stay as they are.

Mods installed this way load when you start the game from Steam as usual. They're separate from an r2modman profile, which only loads through r2modman's **Start modded**, so pick one way or the other. Close the game before updating or removing a mod.

### Windows or Mac, one mod at a time

Download a mod's zip from the [Releases](https://github.com/Nelphei/OnTogetherMods/releases) page. There's one release per mod, always its newest version, and the ones that haven't been tried in the game yet are marked **Pre-release**. Each mod is a single DLL, and the same download works on Windows and Mac. To update a mod, unzip the new version over the old one. On Windows, [Update-Mods.cmd](Installer/Update-Mods.cmd) updates every mod in the game at once from Thunderstore.

#### Windows

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (the `win_x64` zip) into the game folder, next to `On-Together.exe`, and start the game once so it sets itself up.
2. Unzip the mod into the game folder. It puts the DLL in `BepInEx\plugins\<mod>\`.
3. Start the game. Each mod writes a line to the BepInEx console when it loads.

#### Mac

The Mac version of the game runs on Apple Silicon, where plain BepInEx can't load mods yet. [r2modmac](https://github.com/Zard-Studios/r2modmac) sets BepInEx up so it works.

1. Add On-Together in r2modmac and launch the game through it once, so BepInEx is installed.
2. Unzip the mod and copy its folder (for example `PhotoMode`) into the `BepInEx/plugins` folder of your r2modmac profile, next to your other mods.
3. Launch the game through r2modmac.

The mods haven't been tested on a Mac yet. Mac keyboards use the F keys for brightness and volume, so hold **Fn** with the mod keys (for example Fn + F9).

## The mods

| Mod | Version | Open with | What it does | Who needs it |
|---|---|---|---|---|
| [Photo Mode](#photo-mode) | 0.4.6, pre-release | F9 | Free camera, hidden UI and PNG photos | Only you |
| [Emote Sync](#emote-sync) | 0.3.8, pre-release | F7 | Emotes and focus activities start together | Everyone in the group |
| [Teleport Spots](#teleport-spots) | 0.2.6, pre-release | F5 | Save spots and teleport back to them | Only you |
| [Song Player](#song-player) | 0.2.7 | Sit at an instrument | Plays MIDI songs on the instrument | Only you (others hear it without the mod) |
| [Trace Overlay](#trace-overlay) | 0.2.6 | Start drawing on a board | A see-through picture to trace on chalkboards and whiteboards | Only you (only you see it) |
| [Focus Anywhere](#focus-anywhere) | 0.6.3, pre-release | The game's focus key | Focus on any ground or in the air, with every activity in the game, pick which of its objects show, and add objects from other activities | Only you (others see your activity without the mod) |
| [Desk Snap](#desk-snap) | 0.2.7, pre-release | Sit at your desk (F3 turns it on/off) | Your desk lines up beside a friend's, with a small gap | Only you (others see the row without the mod) |
| [Chat Range](#chat-range) | 0.2.6, pre-release | Open chat on its Local tab | Lists who's close enough to see your local chat messages | Only you |
| [Name Designer](#name-designer) | 0.3.2, pre-release | F4, or opens by itself at Create Session | Colour each letter of your name (and the colon after it and what you say in chat) or a session name, with a preview and 5 presets each | Only you (everyone sees the colours without the mod) |
| [Card Designer](#card-designer) | 0.1.4 | Click the ID card icon, or **Design card** on the game's ID card | Style the lines of your ID card like in a word processor (bold, colours, highlights, sizes, emoji and symbols), with a preview of the card other players see | Only you (everyone sees your card without the mod) |
| [Outfit Slots](#outfit-slots) | 0.2.1 | F2, or the outfit screen's style list | 27 more outfit slots (30 in all, or fewer with a setting), and a window to swap outfits with one click | Only you (everyone sees your outfit without the mod) |
| [Quick Hide](#quick-hide) | 0.1.2 | F10, in split screen and mini mode | Hides the whole game at once (world, characters and UI) and brings it back | Only you |
| [Network Crash Fix](#network-crash-fix) | 0.1.1, pre-release | Nothing to open, it's always on | Stops a crash in the game's networking code (seen on a Mac) | Only you |
| [Desk Swarm](#desk-swarm) | 0.3.5, pre-release | F11 | Fly your desk around, and fly in formation with friends like a drone swarm | Only you to fly (others see it without the mod); everyone in a swarm needs it |
| [Session Manager](#session-manager) | 0.1.4 | Click the crown icon while you host | Run your session: rename it, change how many can join (past 16), lock it, kick and ban players, and answer join requests | Only the host (players who join don't need it) |
| [Doom Together](#doom-together) | 0.1.2, pre-release | Click the demon icon | Play DOOM in a window over the game (Freedoom comes with it), while your character plays a handheld console | Only you (others see you playing without the mod) |
| [Card Table](#card-table) | 0.2.2 | Click the cards icon | Card games in a window, with pixel-art cards: Solitaire, and Go Fish at tables with other players and computer players | Only you for Solitaire; everyone at a Go Fish table |
| [Buddy Up](#buddy-up) | 0.2.3 | Click the buddies icon | Pair up with a friend, then ride on their head, walk together and sit down side by side | You and your buddy (everyone sees it without the mod) |
| [Bubble Shell](#bubble-shell) | 0.2.1, pre-release | The ` key | A dev console that drops down from the top: type commands to teleport, sit, emote, look things up, play with silly looks, see what the game hides and more | Only you |
| [Soap Box](#soap-box) | 0.1.2, pre-release | Click the handheld icon | A tiny games console in a window: play little games (carts) on a pastel handheld, and make your own in its code editor | Only you (others see you playing a handheld without the mod) |
| [Kitty Tarot](#kitty-tarot) | 0.3.1 | Click the moon cat icon | Tarot readings in a window with a deck of pastel cat cards: shuffle, wash and cut the deck, deal or pick your cards and turn them over | Only you |
| [Room Hop](#room-hop) | 0.1.3 | Click the bunny icon | See the session list and your friends' sessions without leaving yours, hop straight to another one, follow a friend who hops, and keep favourite hosts | Only you |
| [Pass Notes](#pass-notes) | 0.2.1, pre-release | Click the folded note icon | Private notes between you and one other player, sent straight to them through Steam and not through the game's chat | You and the player you write to |
| [Live Swap](#live-swap) | 0.1.0, pre-release, GitHub only | Opens by itself when an update arrives, or click the two arrows icon | Install updates to these mods while you play: the new version takes over without restarting the game or leaving your session | Only you |

Every key can be changed in the mod's settings file (see [Settings](#settings)). The game itself uses no F keys. You don't need to remember them: every mod except Network Crash Fix also has an icon in the bottom-right corner of the screen (see [The icon row](#the-icon-row)).

### The icon row

Each mod you've installed puts a small pixel-art icon in a row in the bottom-right corner: a camera for Photo Mode, two cheering friends for Emote Sync, a map pin for Teleport Spots, a palette for Name Designer, an ID card and pencil for Card Designer, a shirt for Outfit Slots, a desk for Desk Snap, someone sitting on a cloud for Focus Anywhere, music notes for Song Player, a picture for Trace Overlay, a speech bubble for Chat Range, a crossed-out eye for Quick Hide, a desk with rotors for Desk Swarm, a crown for Session Manager, a horned demon for Doom Together, two playing cards for Card Table, someone riding on a friend's head for Buddy Up, a shimmering soap bubble with a `>_` prompt for Bubble Shell, a pink handheld with bubbles rising off it for Soap Box, a purple cat face with a crescent moon for Kitty Tarot, a white bunny mid-hop for Room Hop, a folded note sealed with a heart for Pass Notes and a green arrow and a blue one passing each other for Live Swap. Network Crash Fix has no icon, since it's always on.

- **Click** an icon to do what the mod's key does: open its window, start Photo Mode, or switch the mod on or off.
- **Hover** over one to see its name, its key, and whether it's on.
- **Right-click** Emote Sync's icon to show or hide its window (F6) while sync is on, Outfit Slots' icon to put on your next outfit, Desk Swarm's icon to take off or stop flying, Buddy Up's icon to get off a head or stop walking together, or Focus Anywhere's icon to choose which objects show (or add others) while you focus.
- A **green dot** means the mod is switched on. A **greyed-out** icon means it's off.

Song Player, Trace Overlay, Chat Range and Focus Anywhere have no key, so their icon is how you switch them off and on. Your choice is remembered between games.

**The tray.** The gear button at the right end of the row opens the tray, where the icons you've tucked away wait. They work there just like in the row, and clicking one closes the tray again. A green dot on the tray button means a tucked-away mod is switched on.

**Arranging the row.** Right-click the tray button, or click **Arrange icons** in the tray. Then drag icons left or right to reorder them, drag them up into the tray to tuck them away or back down into the row, or click one to send it to the other place. **Done** finishes, and **Reset** puts every icon back in the row in its usual place. Tick **Hide the gear until the mouse is near** to keep the gear button out of sight: it fades in when the mouse comes near the row or the screen's corner, and its place stays empty so the icons never move. The arrangement is saved in `BepInEx\config\IconRow.json`, and it's the same for every mod. A mod you install later starts in the row, about where it would usually be. An icon from a mod version older than the tray stays in its usual place in the row until that mod is updated.

The row only shows in a world, and hides while a game menu or panel is open (pause menu, inventory, shop, player list, focus menu, emote wheel) and while Photo Mode is on. When it reaches under the mods' windows, they sit just above it. `ShowIcon` in each mod's settings file hides that mod's icon completely (it isn't in the tray either).

The game has an eye button that hides its UI (top-right in the Normal window mode, and in split-screen and Desk mode too). Every mod's icons, windows and messages hide and show with it. The mods keep working meanwhile, and their keys still work.

### What's been tested

| Mod | Tried in the game |
|---|---|
| Photo Mode 0.4.6 | **Pre-release.** 0.2.1 worked, including in a lobby with other players, and so do 0.4.0's icon, 0.4.1 hiding the icon row while Photo Mode is on, and hiding with the game's eye button in every window mode. 0.2.2 keeps other mods' messages and windows on screen while Photo Mode hides the game's UI, and 0.3.0 lets you type in chat. Neither has been tried yet, and neither has 0.4.5's `photo` command for Bubble Shell |
| Emote Sync 0.3.8 | **Pre-release.** 0.1.0 worked with a friend, and so do 0.3.0's icon, hiding with the game's eye button in every window mode, and 0.3.4's fix for players twitching in an innertube pose. 0.2.0's joining once you're free and the **Join now** button, 0.2.1's styled names and 0.3.6's `sync` command for Bubble Shell haven't been tried yet |
| Teleport Spots 0.2.6 | **Pre-release.** Teleporting works on your own screen, and so do 0.2.0's icon and hiding with the game's eye button in every window mode. 0.1.1's fix for keeping spots after a restart, 0.1.2's fix for where other players see you land and 0.2.5's `spot` command for Bubble Shell haven't been tried yet |
| Song Player 0.2.7 | Works on its own, including the icon and hiding with the game's eye button in every window mode. Not yet checked with other players listening, and 0.2.5's `song` command for Bubble Shell hasn't been tried yet |
| Trace Overlay 0.2.6 | Works, including the icon and hiding with the game's eye button in every window mode |
| Focus Anywhere 0.6.3 | **Pre-release.** 0.1.0 worked on its own, and so do 0.3.0's icon, hiding with the game's eye button in every window mode, 0.4.0's hiding the desk and objects, and 0.5.0's objects window. 0.2.0's focusing in the air and 0.6.0's **Add item...** list haven't been tried yet. Known issue: the Zzz don't show while sleeping at a hidden desk |
| Desk Snap 0.2.7 | **Pre-release.** Snapping works on your own screen, and so do styled names in its message, 0.2.0's icon and hiding with the game's eye button in every window mode. 0.1.4 puts you at exactly your friend's height and allows rows in the air, 0.1.3 fixes other players seeing you in the wrong spot, and 0.1.2 moves the message text into code shared with Emote Sync. None of these has been tried yet, and neither has 0.2.5's `snap` command for Bubble Shell |
| Chat Range 0.2.6 | **Pre-release.** 0.2.0's icon works, and so does hiding with the game's eye button in every window mode. The list itself and 0.2.5's `range` command for Bubble Shell haven't been tried in the game yet |
| Name Designer 0.3.2 | **Pre-release.** Colouring your name works, and so do 0.2.0's colon colour, 0.3.0's chat text colour, the icon and hiding with the game's eye button in every window mode. The Session tab, presets, 0.2.3's designing in Session Manager's name box and 0.2.4's opening beside Card Designer haven't been tried in the game yet |
| Card Designer 0.1.4 | Works, including 0.1.1's Symbols tab fix |
| Outfit Slots 0.2.1 | Works, including staying in your slot after a restart, hiding with the game's eye button in every window mode, and 0.2.0's 30 slots: the outfit screen's list (the scrolling and the numbers 10-30), wearing a slot above 9 and the quick-swap window's scrolling. Not yet checked with other players watching. Setting `Count` lower than 30 and 0.1.4's `outfit` command for Bubble Shell haven't been tried yet |
| Quick Hide 0.1.2 | Works, in split screen and mini mode |
| Network Crash Fix 0.1.1 | **Pre-release.** Not tried in the game yet |
| Desk Swarm 0.3.5 | **Pre-release.** 0.2.0 works, including its new flying and landing shapes, and so do 0.3.0's flying through buildings on your own and 0.3.2's fix for leaving a session while flying. Followers flying through buildings with you, 0.3.3's `swarm` command for Bubble Shell and flying on after a teleport haven't been tried yet |
| Session Manager 0.1.4 | Works, including renaming (0.1.2 fixed the new name not showing in the player list). Sessions bigger than 16 players and 0.1.3's host commands for Bubble Shell haven't been tried yet |
| Doom Together 0.1.2 | **Pre-release.** DOOM plays in the game, your character sits down with the handheld console, and the volume slider works. Moving the window, the controls card, saves and the rest haven't all been tried yet |
| Card Table 0.2.2 | Works: Solitaire, and Go Fish at tables with other players and with computer players. Solitaire's "You won!" box hasn't been seen yet, since nobody has won a game in it so far. Outside the game, the Solitaire rules were checked over thousands of random games, and Go Fish's rules, computer players and tables over thousands of random games and a simulated session of four players |
| Buddy Up 0.2.3 | Works, including 0.2.0's fixes. 0.2.1's `buddy`, `ride` and `walk` commands for Bubble Shell haven't been tried yet |
| Bubble Shell 0.2.1 | **Pre-release.** Works, including its look (the slide, the pixel font, the colours and the bubbles), many of its commands and 0.2.0's debug tools (`errors`, `test`, `netgraph`, `netlog`, `xray` and `wireframe`). `xray areas`, `xray range`, `errors copy` and `netlog`'s word filters haven't been tried yet, and neither have most of the commands other mods add. Outside the game, the commands' typing, aliases, binds, Tab completion, history, the animated commands, `errors` and `test` were checked |
| Soap Box 0.1.2 | **Pre-release.** The window, the handheld, Bubble Pop and the code editor work. The copy saved when you change Bubble Pop, renaming carts, opening the carts folder (done a new way in 0.1.1), jumping to an error's line and typing `{ } [ ]` with AltGr haven't all been tried yet. Outside the game, the editor's typing, selecting, undo and cart files were checked, and so were the guards that stop a runaway cart |
| Kitty Tarot 0.3.1 | Works. Outside the game, shuffling, washing, cutting, dealing, picking and saving were checked over thousands of random rounds (every card always there exactly once), and every card was drawn to a picture to check the art |
| Room Hop 0.1.3 | Works. The `rooms`, `hop`, `back` and `follow` commands for Bubble Shell haven't been tried yet |
| Pass Notes 0.2.1 | **Pre-release.** Passing notes was tried in the game and works. The chat-style notes box shows in the game, but dragging it, the Notes tab in the chat box and the note button in mini mode haven't been confirmed yet, and 0.2.0's blocking, **Who can pass you notes**, pink edge on the typing box and **do not disturb** haven't been tried yet. Outside the game, the note format and the rules were checked with pretend players in a pretend session: finding who has the mod, notes arriving once and in order, "Not delivered", muted players, blocking, the three **Who can pass you notes** choices, people leaving and coming back, floods and junk packets |
| Live Swap 0.1.0 | **Pre-release.** Swapping works in the game: all 21 mods it can swap were swapped in one go, Desk Swarm while flying, Focus Anywhere with the desk hidden, and Buddy Up, Emote Sync, Desk Swarm and Card Table while using them with a friend. Updating a mod through r2modman while the game runs hasn't been tried yet (r2modman's way of replacing files was checked outside the game), and neither has a Mac. Outside the game, each mod was loaded, swapped three times and checked for leftovers in the game's own runtime |

The icon row's tray and arranging the row work, in every mod's newest version, and so does hiding the gear until the mouse is near (one mod that has it is enough for the whole row).

None of the mods have been tried on a Mac yet.

### Photo Mode

> **Pre-release:** 0.3.0 lets you type in chat while Photo Mode is on. 0.2.2 keeps other mods' messages and windows (like Emote Sync's) on screen while Photo Mode hides the game's UI, and they still stay out of your photos. 0.4.5 adds the `photo` command for [Bubble Shell](#bubble-shell). None of these has been tried in the game yet.

Press **F9** (or click the camera icon) in a lobby to detach the camera and hide the game's UI, then **P** to save a photo.

- Hold right mouse to look, **WASD** to move, **Q / E** to go down / up, scroll to zoom
- **Shift** for faster, **Ctrl** for slower
- **H** shows or hides name tags and chat bubbles, **T** shows the chat box, **R** puts the camera back where it started
- With the chat box showing, press **Enter** or click it to type (the photo keys pause while you type), and **Esc** to stop typing
- **F1** hides the controls panel, **F9** or **Esc** exits. The mod icons hide while Photo Mode is on

Photos are saved to `Pictures\On-Together`. You can save them bigger than your screen with `ResolutionMultiplier` (2 on a 1080p screen gives 4K). Photo Mode only works in the game's Normal window mode, not Landscape, Portrait or Desk. If you've hidden the game's UI with its eye button, the controls panel and messages stay hidden in Photo Mode too.

With [Bubble Shell](#bubble-shell), `photo` starts or ends Photo Mode and `photo shot` takes a photo. The free camera stays put while you type in its console.

### Emote Sync

> **Pre-release:** 0.2.0's new joining (once you're free, and the **Join now** button), 0.2.1's styled names and 0.3.6's `sync` command for [Bubble Shell](#bubble-shell) haven't been tried in the game yet.

Everyone who wants to sync presses **F7** or clicks the mod's icon. After that, when anyone in the group picks an emote, it starts for the whole group on the same network tick, so you all wave or dance at the same moment. Focus activities are shared too: when one of you starts one, the others join it, and the looping animations stay in step. If you're busy when someone picks one (typing, a window open, mid-emote, in the air), you join as soon as you're free, for up to 30 seconds. Nothing is closed or stopped for you, but a **Join now** button at the top of the screen closes the window, leaves the chat box or stops the emote and joins straight away. Players sitting at a seat spot (bench, classroom desk...) stay where they are. With [Focus Anywhere](#focus-anywhere) installed, you can join on any ground.

**F6** (or right-clicking the mod's icon) shows or hides the window listing who's in your group. Its messages and window show players' in-game names the way their name tags do, colours and all. Every player in the group needs the mod (0.2.0 and every later version work together). Players without it don't see anything different.

With [Bubble Shell](#bubble-shell), `sync` says whether sync is on and who's in sync, and `sync on` / `sync off` switch it. Bubble Shell's `emote` and `sit` start in sync too.

### Teleport Spots

> **Pre-release:** 0.1.2 fixes other players seeing you land too far away when you teleport (if you aren't the lobby host). 0.1.1 fixes spots being lost when the game closes. 0.2.5 adds the `spot` command for [Bubble Shell](#bubble-shell). None of these has been tried in the game yet.

Press **F5** or click the map pin icon to open the window. Click **Save this spot** to remember where you're standing (and which way the camera faces), then click a spot's name later to jump back there. Spots can be renamed or deleted, and they're kept in `BepInEx\config\TeleportSpots.json` if you want to back them up.

With [Bubble Shell](#bubble-shell), `spot` lists your spots, `spot home` teleports you there, `spot save home` saves where you're standing (or moves a spot you have), and `spot delete` / `spot rename` change the list.

### Song Player

Put `.mid` files in `Music\On-Together`, then sit at an instrument. The song window opens by itself. Click a song to play it.

- **Part** switches between the full song, just the melody, or one instrument from the file
- The drum kit plays the file's drum track
- Each instrument only has 13 keys, so the mod picks the octave that fits the song best and moves any other notes into range. The octave change is the same as clicking the game's octave arrows, so other players see it too.
- Big chords are trimmed to 6 notes at once (`MaxNotesAtOnce`)

Everyone nearby hears the song, with or without the mod. Click **Stop**, or stand up (Space or Esc), to stop. Switching the mod off with its icon also stops the song and closes the window until you switch it back on.

With [Bubble Shell](#bubble-shell), `song` lists your songs, `song <name>` plays one at the instrument you're sitting at, and `song stop` stops it.

### Trace Overlay

Put `.png` or `.jpg` files in `Pictures\On-Together\Trace`, then start drawing on a chalkboard or whiteboard. The window opens by itself. Click an image to lay it over the board, set how see-through it is, and trace over it with chalk. Only you can see the picture. Switch the mod off with its icon and the window and picture stay away until you switch it back on.

### Focus Anywhere

> **Pre-release:** 0.2.0 lets you focus in the air and 0.6.0 adds the **Add item...** list. Neither has been tried in the game yet.

Press the game's usual focus key wherever you are: on grass, on rocks, at the music hill, next to a seat someone else is using, or in the air. In the air you stop where you are and focus floating there. Closing the menu without picking, or standing up, lets you fall again. The focus menu also lists every activity in the game, not just the ones for where you're standing:

- The water activities work on land, and the land ones work in water. On land, floater activities bring out your floater.
- A new **Play** category has the play tower activities.
- Activities from seat spots, like the tree hanger, the waterfall pit and the bean bag, work anywhere.

Seat spots that are free (benches, desks, the swan...) still open their own menu and sit you down on the seat. Seat poses done on open ground sit on thin air, and other players see that too. Summer DLC activities stay hidden unless you own the DLC, and the basketball court stays off limits. Focus time counts the same as normal focus.

Right-click the mod's icon to open a small window where you pick which of an activity's objects show while you focus: sleep at a desk with no desk, type with no laptop, or keep the book in your hands but lose the floater. A ticked box means shown.

- **Show all**, **Hands only** and **Hide all** set everything in one click.
- One box for each group: the desk, placed objects (laptop, tablet, easel, ironing board, treadmill...), what's in your hands (book, phone, pens and brushes, iron, game controller...), headphones, the floater and water bed, and the sleep Zzz. Hiding the desk sends your pet to your head. Hiding the floater or water bed means you sit lower, at swimming height, and don't spin, because every player's game only lifts and spins you while the floatie shows.
- **Right now** lists the objects of the activity you're doing, so one of them can go against its group, like keeping the ironing board while other placed objects are hidden. **reset** puts it back with its group. The choice counts in every activity that uses that object (the laptop, the headphones and the pencil come up in several).
- **Add item...** (while you focus) lists every other activity's objects by where they sit: left hand, right hand, head, set down, and the rest (jump rope, Zzz). Tick one to add it to the activity you're doing, like a book while you lie down with the laptop (untick the laptop to swap them) or a latte with anything. An added object sits where its own activity puts it, in the same hand or the same spot in front of you, so some fit the pose better than others. It's remembered for that activity, shows whatever the boxes above say, and other players see it. Untick it to take it off. The easel can't be added, because it only paints in its own activity.
- **Only on your screen** has two of the game's own settings: whether floaties spin (everyone's, as you see them) and whether the camera turns by itself while you focus.

Changes work straight away, also while you're focusing. Other players see what you hide or add, even without the mod, and your choices are remembered between games. Right-click the icon again to close the window.

**Known issue:** sleeping at your desk with the desk hidden, the Zzz don't show, even with their box ticked. Show the desk to get them back.

Click the mod's icon to switch it all off, for example to use BlueSage QoL's Focus Anywhere instead. The focus menu goes back to the game's own activities as soon as you're not focusing, and every object shows again. `AllActivities`, `AnyGround` and `MidAir` in the settings file turn each part off. `MidAir` needs `AnyGround`. The `[Objects]` settings are what the window changes. While it's switched off, added objects don't show.

### Desk Snap

> **Pre-release:** snapping beside a friend works on your own screen, and so do names with colours or other styling in the message at the top. 0.1.4 puts you at exactly your friend's height (before, starting from somewhere higher left you floating) and lets you snap in the air. 0.1.3 fixes other players seeing you in the wrong spot, with your desk turning twice, when you aren't the lobby host. 0.1.2 moves the message text into code shared with Emote Sync. 0.2.5 adds the `snap` command for [Bubble Shell](#bubble-shell). None of these has been tried in the game yet.

Sit down at your desk within 3 m of someone who's already at theirs, and you move into line beside them, facing the same way, at the same height, with a small gap between the desks. You go to whichever side you were closer to, and if someone's already there, to the end of the row. The mod measures each desk, so desks of every shape and size line up.

Rows stay level even where the ground drops away, and they work in the air too: with [Focus Anywhere](#focus-anywhere), focus at your desk in mid-air next to a friend who's floating at theirs.

It also works when [Emote Sync](#emote-sync) starts your activity because a friend picked it.

**F3** or the desk icon turns snapping on or off (it starts on, and the game remembers your choice). If you're sitting at your desk when you press it, it snaps you right away, or moves you back to where you sat down. It won't put you inside the ground or a wall, or next to a classroom desk. `Gap` and `Range` in the settings file change the space between desks and how close you need to sit.

With [Bubble Shell](#bubble-shell), `snap` lines your desk up now, and `snap on` / `snap off` switch snapping, like the key.

### Chat Range

> **Pre-release:** the icon and hiding it with the game's eye button work, but the list itself and 0.2.5's `range` command for [Bubble Shell](#bubble-shell) haven't been tried in the game yet.

Local chat messages (and their chat bubbles) only reach players within 5 m of you, counting height too. While the chat box is open on its **Local** tab, a small box just above it lists everyone in that range, with their names styled the way their name tags are. It says so when nobody's close enough. If the chat box is dragged to the top of the screen, the list sits beside it instead.

The list hides when chat is minimised and when the game's UI is hidden (including with its eye button). In [Photo Mode](#photo-mode) it shows only while the chat box does, and it stays out of your photos. Someone who has muted you is still listed, but won't see your messages. The speech bubble icon switches the list off and on. `ShowOnGlobalTab` in the settings file shows the list on the Global tab too, and `MaxNames` sets how many names it lists before counting the rest.

With [Bubble Shell](#bubble-shell), `range` prints who's within local chat range, and how far away, in its console.

### Name Designer

> **Pre-release:** colouring your name works, and so do 0.2.0's colon colour, 0.3.0's chat text colour, the icon, and hiding the window with the game's eye button. The Session tab, presets, 0.2.3's designing in Session Manager's name box and 0.2.4's opening beside Card Designer haven't been tried in the game yet.

Give every letter of your name its own colour. Press **F4** or click the palette icon to open the window. It has two tabs:

- **Name** designs your player name. Click **Apply name** and everyone sees it, on your name tag, in chat and in the player list. On the main menu it's saved for the next time you join. With [Card Designer](#card-designer) installed, its **Design name** button opens this tab beside its window.
- **Session** designs the name of a session you create. On the main menu the window opens by itself beside the Create Session box, and whatever you design goes straight into that box, so just click Create. While you host a session with [Session Manager](#session-manager) installed, its **Design** button opens this tab beside its window, and the name goes into its name box instead: click **Rename** there to use it.

Type the name, then click letters to pick them (drag across or Shift-click for a run, Ctrl-click to add one, or pick none to colour the whole name) and choose a colour from the square and strip, a swatch, or a hex code. **Gradient** blends from the first picked letter's colour to the last one's, and **Rainbow** spreads a rainbow across them. The preview above the window shows the name in the game's own lettering.

On the Name tab, two more tiles come after your letters, for the rest of your chat line ("Name: hi"):

- The **:** tile is the colon after your name. Click it and pick a colour to colour the colon. Pick the tile and click **No colour** to take its colour away again.
- The **hi** tile is what you say in chat. Click it and pick a colour, and every message you send shows in that colour in the chat box (speech bubbles keep their own colour). Pick the tile and click **Game default** to go back to the game's normal text colour. While your chat text has a colour, a colon without a colour of its own takes that colour too.

Both are part of your name, so click **Apply name** to use them, and they're saved in presets. The game's "has joined the server!" and "joined your pomodoro session." messages, and the "(Host)" label in the player list, come right after your name, so they take the colon's colour too.

Each tab has 5 presets: **Save** puts the current design in a slot, and clicking a slot loads it. They're kept in `BepInEx\config\NameDesigner.json`.

The colours are the same colour tags players can type into their names by hand, so other players see them without the mod. Other styling in a name, like sizes or bold, can't be edited here and is left out when you load it. `OpenWithCreateSession` in the settings file stops the window opening by itself on the main menu.

### Card Designer

Style the lines of your ID card (the card other players see when they click you) the way you would in a word processor. Click the ID card icon, or the **Design card** button on the game's own ID card page (on the main menu or in a world), to open the window.

- **The typing box** holds one line of your card and shows the styling as you type, in the card's own lettering and colours. **Enter** starts a new line.
- **The toolbar** styles the selected text, or the whole line when nothing is selected: **B**, **I**, **U** and **S** (bold, italic, underline and strikethrough, also Ctrl+B, Ctrl+I and Ctrl+U), **Colour** (a colour square, swatches, a hex code, **Gradient** and **Rainbow**), **Highlight**, **Size**, **Align** (left, centre or right) and **Clear** to take the styling off. **Undo** and **Redo** (Ctrl+Z, Ctrl+Y) step back and forth through each line's changes. **Code** shows the tags themselves, to type them by hand.
- **Emoji** puts one of the game's 15 emoji, or one of 176 symbols (hearts, stars, music notes, weather, arrows, shapes and bits for making faces), at the caret. These are the ones that show in the game: emoji typed from the keyboard don't.
- **What others see**, on the right, is your card as other players get it, with the same box sizes and lettering, so you can tell what fits. Click a line there to edit it.
- **Apply card** saves the card and sends it to everyone. On the main menu it's saved for the next time you join. **Reset** goes back to your card as it is now.
- 5 **presets** save whole card designs: **Save** puts the card in a slot, and clicking a slot loads it. They're kept in `BepInEx\config\CardDesigner.json`.

**What fits.** Each line holds 1000 characters, tags included: the counter under the typing box shows how many you've used (each change of colour uses about 17, and each emoji 27). The short lines show one line of normal-size text and end in "..." when it's too long; at 70% size or smaller, two lines fit. The quote shows 3 lines at any size, and the game cuts off the rest when you open your ID card page, so the preview shows only 3.

The card's first line is your player name. With [Name Designer](#name-designer) installed, its **Design name** button opens Name Designer beside the window. The styling uses the same rich text tags the game's own ID card takes, so other players see it without the mod. In the settings file, `WindowKey` sets a key to open the window (there's none by default, since other mods use every F key), and `ShowCardButton` hides the button on the game's ID card page.

### Outfit Slots

Adds slots 4 to 30 to the game's 3 outfit slots. They're in the outfit screen's style list below slots 1-3 and work the same way: pick one, change your look, and name it in the name box. The list shows 9 rows at a time, and turning the mouse wheel over it moves through the rest. Whatever you wear is saved in the slot you're on, and you're still wearing it after a restart. A slot you haven't used yet starts as a copy of what you're wearing.

Press **F2** or click the shirt icon to open a window listing all your slots, and click one to put it on without opening the outfit screen. Right-click the icon to put on your next outfit.

**Fewer slots:** in `BepInEx\config\nelphei.ontogether.outfitslots.cfg`, set `Count` (under `[Slots]`) to how many slots you want in all, from 4 to 30, then restart the game. It's 30 until you change it. With 9 or fewer, the outfit screen's list shows them all at once, and with 12 or fewer the quick-swap window's list doesn't need to scroll. The outfits in the slots above the number aren't lost: they stay in the file below and are back when you raise it again.

Slots 4 and up are kept in `BepInEx\config\OutfitSlots.json`. The game's own save only ever holds slots 1-3, so if you remove the mod, you're back in whichever of slots 1-3 you wore last. Other players see your outfit without the mod. `CloseAfterSwap` in the settings file closes the window once you pick an outfit.

**BlueSage QoL** has its own style slots 4-9, which change the same part of the game, so Outfit Slots stays off while they're on. To switch them off, set `EnableExtendedAvatarStyles = false` in `BepInEx\config\com.bluesage.ontogether.qoltweaks.beta.cfg` (or use BlueSage's menu) and restart the game. The first time Outfit Slots runs, it copies BlueSage's slots 4-9 (outfits and names) into its own, and leaves BlueSage's file as it was.

With [Bubble Shell](#bubble-shell), `outfit` lists your outfits, `outfit 4` (or an outfit's name) puts one on, `outfit next` the next one, and `outfit copy 2 5` copies the outfit in slot 2 into slot 5.

### Quick Hide

For the game's split-screen and mini window modes (keys 2-4), where the game sits over your desktop. Press **F10** or click the crossed-out eye icon and the whole game disappears at once: the world, every character, the game's UI and the mods' windows. Clicks go straight through to whatever is behind it, and if you were using the game, the keyboard goes back to the app you were in before. Press **F10** again to bring it all back. The key works even while you're in another app, and clicking On-Together in the taskbar (or picking it with Alt+Tab) brings the game back too.

The game keeps running while it's hidden: you stay in the session, other players still see your character, and sounds and voices keep playing. Switching window modes or leaving the world shows the game again. In the Normal window mode (key 1) Quick Hide does nothing, and its icon is greyed out.

If you change `HideKey` in the settings file, pick a key you don't type with, since it works in every app. On a Mac, the key only works while the game is focused.

### Network Crash Fix

> **Pre-release:** not tried in the game yet.

Fixes a crash in the game's networking code, seen on a Mac, where the game closed by itself several times a day while playing in a session. When the game reads another player's movement, it reads a few bytes past the end of the data. Usually those bytes are just other memory and nothing happens, but when they belong to nothing, the whole game crashes. Network Crash Fix reads the end of each packet one byte at a time instead. The game gets exactly the same values as before, so nothing else changes.

There's nothing to open and no icon: it's always on, from the moment the game starts. To turn it off, remove the mod. Each time the game starts, it checks its reading against the game's own and writes the result to the BepInEx log. If they don't match (say, after a game update), it stays off and leaves the game alone.

When the game crashes like this, it leaves a crash file behind. On the Mac where the crash was found, those files were named `mono_crash.95b4e0c32.<number>.json`.

### Desk Swarm

> **Pre-release:** 0.3.0's flying through buildings works on your own, but followers flying through them with you hasn't been tried with other players yet. 0.3.3's `swarm` command for [Bubble Shell](#bubble-shell), and flying on after a teleport, haven't been tried yet either.

Your desk becomes a drone. Press **F11** or click the icon (a desk with rotors) to open the window.

**Flying your desk.** Sit at your desk (any focus activity on open ground works too, but not benches or other seat spots), then click **Take off** in the window, or right-click the icon. Fly with your movement keys (WASD), **Space** to go up and **Shift** to go down, and hold right mouse to look around as usual. The desk turns to face where it's going and tips a little as it flies. It flies through buildings, bridges, fences and trees, but never down through the ground or water. To land on a roof or a bridge, untick **Fly through buildings** in the window: then anything solid stops your desk flying down into it. While you fly, Space doesn't stand you up: click **Stop flying** first, then Space stands you up wherever you are (in the air, you fall). You don't need anyone else to fly.

**Swarms.** Click **Start a swarm** and other players with Desk Swarm see it in their window and can click **Join**. Each follower's desk flies to its own spot around you and stays there wherever you walk or fly, bobbing slightly like a drone. As the leader you pick the shape. Flying shapes:

- **Ring**: desks circle around you overhead
- **V**: a V trailing behind you, like geese
- **Line**: a row beside you, like Desk Snap's
- **Tower**: stacked on top of you
- **Trail**: one behind another, following your path
- **Heart**: a heart standing up over your head
- **Wheel**: a Ferris wheel turning slowly over your head, the desks staying level
- **Twister**: a spinning spiral winding up around you, each desk higher and further out
- **Wave**: a row beside you with a ripple running along it from left to right
- **Stairs**: steps climbing into the sky ahead of you

Landing shapes bring the desks down to sit on the ground. While you walk or fly off they hop up and follow, and they land again when you stop:

- **Row**: side by side with you, facing the same way
- **Class**: rows in front of you, facing you like a class facing the teacher
- **Circle**: a circle with you in it, everyone facing the middle
- **Table**: two rows facing each other across a long table, with you in the middle of one
- **Grid**: an even square grid like drones laid out before a show, everyone facing the same way, with you in the middle of the front row

**Spread** spaces the desks out or packs them closer. Your **Fly through buildings** switch goes for your followers too (theirs is greyed out while they follow), and landing shapes still land on the floor you're standing on, like a deck or a bridge. Followers need to sit at their desk to fly to their spot (joining doesn't sit you down), and standing up drops them out of the formation until they sit again. **Leave** or **End swarm** stops it, and the desks stay where they are.

Everyone sees the flying, mod or not, because each player's game only ever moves their own character. Everyone in a swarm, leader included, needs the mod (0.2.0 or later for the shapes added in it, and 0.3.0 for followers to fly through buildings). Focus time counts the same as normal while you fly. When you stand up away from where you sat down, the mod tells the game you've left the areas there (so pressing F later doesn't open a bench menu from across the map).

`FlyKey` in the settings file sets a key for taking off (there's none by default), `UpKey` and `DownKey` change Space and Shift, `FlySpeed` and `ClimbSpeed` set how fast you fly, `Tilt` stops the tipping, `ThroughBuildings` is the window's **Fly through buildings** switch, and `StartFormation` picks the shape a new swarm starts with.

With [Bubble Shell](#bubble-shell), `swarm` shows what's going on, `swarm fly` / `swarm land`, `swarm lead` / `swarm end`, `swarm join <name>` / `swarm leave`, `swarm form heart` (any shape) and `swarm spread 1.4`. Its `tp` works while you fly too: you carry on flying from the new spot, and your swarm catches up.

### Session Manager

Tools for running a session you host. Click the crown icon to open the window. It's greyed out unless you're the host, and players who join your session don't need the mod. The window has four tabs:

- **Session** changes the session while it's running: its name, how many players it takes (Shift-click the arrows to jump by 10), **Public** (in everyone's session list) or **Private** (only friends and invites see it), **Ask to join**, and the game's tags (Focus, Mature, Chill, Break, Modded). Changes reach new players straight away, and everyone already in the session stays. A new name shows in the player list of everyone who has Session Manager (you included); players without it see it once they rejoin, since the game only reads the name when you arrive. **Locked** lets no one new in until you untick it. **Invite friends** opens Steam's invite window. **Save setup** remembers the name, size, listing, joining and tags, and **Use saved** puts them all back in a later session.
- **Players** lists who's here and for how long, and who has left this session. **Kick** sends a player back to the main menu, and they can join again. **Ban** keeps them out for 1 hour, 1 day, 1 week or forever (pick at the top): the game turns them away and turns down their requests to join. You can also ban someone who has already left, which the game can't do. Both buttons ask "Sure?" first.
- **Requests** lists everyone asking to join (with **Ask to join** on), with **Accept** and **Reject** for each, and **Accept all**. The game's own popup still shows them one at a time too. **Let Steam friends in** accepts your friends straight away, and **Away** turns everyone down while you're busy. A locked session turns requests down too.
- **Bans** lists everyone you've banned, with how long each ban has left and **Unban**. Click a name to see when they were banned, copy their Steam ID, open their profile, or write a note to yourself. Timed bans end by themselves, even while you're on the main menu.

The game has no "you were kicked" screen, so a kicked player sees the game's "banned" screen, though they can join again straight away. A player whose game doesn't leave when told to (a modded game can ignore it) is disconnected a few seconds later.

**Bigger sessions.** The game's Create Session panel stops at 16 players. With Session Manager its arrows go up to 128 (Shift-click jumps by 10), and so does the Session tab. Sessions bigger than 16 haven't been tried: the game, its voice chat or its text chat may struggle with that many players. If BlueSage's (or officerballs') **PlayerLimitLift** is installed, Session Manager leaves the Create Session panel to it, and its Session tab goes as high as PlayerLimitLift does.

**With [Name Designer](#name-designer)** installed, the Session tab has a **Design** button next to the name. It opens Name Designer beside the window, and the name you design goes straight into the name box. Click **Rename** to use it.

Session Manager uses the game's own ban list, so bans made in the game's player list (or with BlueSage QoL) show up here too, and the other way round. Ban lengths and notes, and your saved setup, are kept in `BepInEx\config\SessionManager.json`. In the settings file, `MaxPlayers` sets the biggest session (16 to 249), `SizeStep` the Shift-click jump, `LetFriendsIn` is the Requests tab's switch, `WindowKey` sets a key to open the window (there's none by default, since other mods use every F key), and `Icon` swaps the crown for one of two other pictures: `Friends` (a crown over three friends) or `Clipboard` (a guest list).

With [Bubble Shell](#bubble-shell), while you host: `kick <name>`, `ban <name> 1h` (or `1d`, `1w`, `forever`), `unban <name>`, `bans`, `lock`, `unlock`, `rename <name>` and `cap <players>`.

### Doom Together

> **Pre-release:** DOOM plays in the game, your character sits down with the handheld console, and the volume slider works. Moving the window, the controls card, saves and the rest haven't all been tried yet.

Play DOOM in a window over the game. Click the demon icon to open it. It comes with **Freedoom**, a free game made to play like DOOM: Freedoom 1 has four episodes like The Ultimate DOOM, and Freedoom 2 has 32 levels like DOOM II. You can add your own copy of DOOM too.

- **Playing.** Opening the window gives DOOM the keyboard: **WASD** or the arrow keys to move and turn, **Ctrl** to shoot, **Space** to open doors and press switches, **Alt** + arrows to sidestep, **1-7** for weapons, **Tab** for the map and **Esc** for DOOM's menu (new game, save, load, options, quit). DOOM always runs; hold **Shift** to walk. It's keyboard only, like the original: the mouse doesn't aim. The F keys are left to the other mods, since DOOM's menu does everything they would.
- **Back to the game.** Click anywhere outside the window and the keyboard goes back to the game, and DOOM freezes (sound and music too) until you click the window again. Opening chat or a game menu does the same.
- **Your character.** If you're standing when you open DOOM, your character sits down and plays the handheld console, so other players see you gaming. If you're already sitting (at your desk, on a bench, flying with Desk Swarm...), nothing changes. Closing DOOM doesn't stand you up: press Space as usual once you're back in the game. With [Desk Swarm](#desk-swarm), flying your own desk waits while DOOM has the keyboard, and following someone's swarm carries on while you play.
- **The window.** The title row shows the game you're playing (click it to pick another), a speaker for DOOM's volume (click it for a slider: drag it or scroll over it, and the speaker shows a cross at 0), **?** for a card listing DOOM's keys (it also shows by itself the first time you open DOOM; DOOM waits while it's up, and any key or a click closes it), the size (**S**, **M** or **L**) and **X** to close. Drag the title row to move the window anywhere on screen; it stays there next time. Double-click the title row to put it back with the other mods' windows. Closing keeps your game where it is: open the window again to carry on. Quitting from DOOM's menu ends it.
- **Your own DOOM.** Put `DOOM.WAD`, `DOOM2.WAD`, `TNT.WAD`, `PLUTONIA.WAD` or the shareware `DOOM1.WAD` in `Documents\On-Together\Doom` (the game list's **Open WAD folder** button opens it). They're in the folder you installed DOOM to, for example Steam's DOOM + DOOM II. Picking another game starts it over, so save first. Add-on maps (PWADs) aren't supported yet.
- **Saves and options.** Saved games are kept for each game separately in `BepInEx\config\DoomTogether\saves`, and DOOM's own options (its volumes, and key bindings in `managed-doom.cfg`) in `BepInEx\config\DoomTogether`.

In the settings file, `Volume` is the speaker slider's setting (on top of DOOM's own volume options), `Music` turns the music off, `SitDown` stops your character sitting down, `PauseWithoutKeys` keeps DOOM running when it doesn't have the keyboard, `Size` and `Smooth` change the picture, `WindowX` and `WindowY` are where you dragged the window (-1 keeps it with the other windows), `ControlsSeen` set back to false shows the controls card by itself again, `WadFolder` moves the folder for your own WADs, and `WindowKey` sets a key to open the window (there's none by default, since other mods use every F key).

**Credits and licences.** DOOM runs on [Managed Doom](https://github.com/sinshu/managed-doom) by Nobuaki Tanaka, a C# version of id Software's DOOM source code, under the GNU GPL version 2, so Doom Together is GPL version 2 as well, and its source is in this repo. The music plays through [MeltySynth](https://github.com/sinshu/meltysynth) (MIT licence) with the TimGM6mb sound bank (GPL). [Freedoom](https://freedoom.github.io/) is made by the Freedoom project (BSD licence). The licence texts are in the mod's folder, beside its DLL. DOOM is a trademark of id Software. This mod isn't made or supported by id Software or Bethesda.

### Card Table

Card games in a window over the game, with the mod's own pixel-art cards to match the icon row. Click the cards icon to open it, and pick a game from the tabs in its title row: Solitaire, or Go Fish with other players.

- **Solitaire.** The classic kind (Klondike). Build the four piles at the top right up from Ace to King, one suit each. In the seven piles below, stack cards downwards in alternating colours (red on black, black on red); you can move a run of cards together, and only a King (or a run starting with one) goes on an empty pile.
- **Playing.** Drag a card, with the cards on it, onto a pile, or just click it to send it where it fits (up top first, if it can go there). Click the deck at the top left to turn cards over, and click its empty spot to turn the pile back over. **Draw 1** / **Draw 3** picks how many cards the deck turns over, straight away. **Undo** takes back as many moves as you like. **Auto-finish** shows up once no card is face down and it can finish the game for you.
- **Your game keeps.** Close the window, or the game, and your game is waiting next time, clock included (it only runs while the window is open). **Stats** shows games played and won, your winning streak, best time and fewest moves. A game counts as played from its first move, and starting a new one before you've won ends your streak, so **New game** asks for a second click.
- **Go Fish.** Collect books: all four cards of a rank. On your turn, click a card in your hand to pick its rank, then click a player to ask them for it. They hand over every card of that rank, and you go again; if they have none, they say "Go fish!" and you draw from the pond (and go again if it's the rank you asked for). Once all 13 books are down, the most books wins.
- **Tables.** Pick how many players (2 to 6) and click **Start a table**: computer players fill the empty seats, and they remember what's been asked, though not perfectly. Everyone in your session with Card Table sees your table in their Go Fish tab and can **Join**, taking a computer player's seat and its cards, even mid-game. Anyone who leaves is replaced by a computer player, and with other people at the table, a player who doesn't move for 45 seconds gets a computer move. Each player only ever gets their own cards. Closing the window keeps your seat (the icon shows a dot when it's your turn), **Leave table** gives it up, and the table ends when the player who started it leaves it, the session or the world. Go Fish has its own stats.
- **The window.** **?** shows how to play (it also shows by itself the first time), **M** / **L** changes the size, and **X** closes. The cards grow in whole pixel steps, so they stay sharp. Drag the title row to move the window anywhere on screen; double-click the title row to put it back with the other mods' windows. It's mouse only: the keyboard stays the game's, and your character carries on doing whatever it was doing.

Only you need the mod for Solitaire; everyone at a Go Fish table needs it. The Solitaire game in progress and both games' stats are kept in `BepInEx\config\CardTable.json` (Go Fish games aren't saved). In the settings file, `Game` is the tab you last picked, `Players` is how many seats a Go Fish table you start has, `DrawThree` is the Draw button's setting, `Animations` turns off the cards sliding and the dealing animation, `Size` is the M / L button, `WindowX` and `WindowY` are where you dragged the window (-1 keeps it with the other windows), `HelpSeen` (one for each game) set back to false shows the how-to-play card by itself again, and `WindowKey` sets a key to open the window (there's none by default, since other mods use every F key).

### Buddy Up

Pair up with a friend, then ride around on their head, walk together and sit down side by side. Click the buddies icon to open the window.

- **Buddying up.** The window lists everyone in your session who has Buddy Up. Click **Buddy up** next to a name and they get a **Yes** / **No** in their window (it opens by itself). Once they say yes you're buddies, until one of you clicks **x** or leaves the session. You can have more than one buddy.
- **Riding.** Click **Ride** next to a buddy and you climb onto their head, even while you're walking with them. If you're standing, you sit down up there (in a meditation pose; the focus menu still lets you pick another activity while you ride). If you're already sitting, you keep doing what you're doing, desk and all. You go wherever they go: walking, jumping, swimming and sitting down. Press **Space** (the game's stand-up key), click **Get off** or right-click the icon to hop off beside them, back the way you were: on your feet, or still doing your activity if you were sitting when you climbed on. Riders can ride riders, so you can build a totem pole. **-** and **+** change how high you sit, for big hats. Your buddy sees who's on their head and can **Shake off** everyone.
- **Walking together.** Click **Walk** and your character walks with your buddy by itself, **Beside** them or in a line **Behind** them, going round corners the way they did. It keeps pace with them while they walk, instead of trailing behind. Click **Walk** while you're on their head and you hop off and walk. Your own keys always win: walk off, and when you let go you head back to them. If you get stuck you jump, and if you're still stuck or fall far behind, you hop over to them. **Stop** (or right-clicking the icon) ends it.
- **One leader.** Each group has one leader at the front, and everyone else rides or walks with them. Walk with someone who's walking with someone else and you walk with the one at the front. If your buddy climbs onto your head or starts walking with you while you were riding or walking with them, you stop yours: the newest one wins.
- **Sitting together.** While you walk with a buddy and they sit down, you walk up beside them and sit down in the same activity, facing the same way, with your desk beside theirs. If they switch activity, you switch too, and when they stand up, so do you and you walk on together, unless you've picked your own activity meanwhile. Untick **Sit down together** to stop this.

Everyone sees you riding and walking, mod or not, because each player's game only moves their own character. Players without the mod may see you sitting a little behind your buddy's head while they walk; players with it see you right on top. You and your buddy both need the mod. Focus time counts the same as normal while you ride.

With [Desk Snap](#desk-snap), sitting down together lines your desk up the Desk Snap way. With [Focus Anywhere](#focus-anywhere), you can sit down together on any ground. With [Emote Sync](#emote-sync) on, its focus join counts as sitting down together, and you're moved beside your buddy. Flying your desk with [Desk Swarm](#desk-swarm) gets you off a head first, and while your buddy flies their desk, you walk along below instead of sitting down beside it.

In the settings file, `RideHeight` is the riding height, `RideActivity` and `RideChoice` pick what you sit down to do when you climb on, `Walk` and `WalkGap` set where and how far from your buddy you walk, `SitTogether` is the window's switch, `CatchUp` and `CatchUpDistance` control hopping over to your buddy, and `WindowKey` sets a key to open the window (there's none by default, since other mods use every F key).

With [Bubble Shell](#bubble-shell), `buddy` shows your buddies, `buddy <name>` asks someone (or says yes), `buddy no <name>` / `buddy bye <name>`, `ride <buddy>`, `walk <buddy>`, `buddy stop` and `buddy shake`.

### Bubble Shell

> **Pre-release:** it works, 0.2.0's debug tools included, but `xray areas`, `xray range`, `errors copy` and `netlog`'s word filters (`only` and `hide`) haven't been tried in the game yet, and neither have most of the commands other mods add.

A dev console, like the ones in old PC games: press the **`** key (left of 1 on US keyboards) or click the bubble icon, and a dark panel drops down from the top of the screen with soft teal pixel text and little bubbles drifting up behind it. Type a command and press **Enter**. Press **`** or **Esc** to close it.

- **Typing.** **Tab** finishes command names (and players, kinds of activity, files), **↑** / **↓** bring back what you typed before, **PageUp** / **PageDown** or the mouse wheel scroll back, **Ctrl+V** pastes, **Ctrl+L** clears the screen and **Ctrl+C** stops a running command. Put several commands on one line with `;`, and "quotes" keep words together. While the console has the keyboard, the game ignores your keys; click the world to give them back (the console stays open), and click the console to type again.
- **You.** `where` says where you are; `tp x y z` takes you to a spot (`~` means where you are now, so `tp ~ ~3 ~` hops you up 3), and `tp <name>` takes you beside a player. Standing, you land on the ground; sitting at your desk (or any activity on open ground) you go as you are, desk and all, at their height, so you can teleport around while flying with [Desk Swarm](#desk-swarm). Not at a seat spot like a bench. `emote 3` plays an emote (numbered around the emote wheel from the top). `sit read` sits you down reading, like the focus menu (`sit list` shows the kinds, `sit list read` what's in one, `sit read 2` picks one); `stand` stands you up. `say hello!` says it in chat.
- **Info.** `players` lists everyone in the session (how far away, who's sitting, who hosts), `session` tells you about the session, `net` shows your ping to the host, `mods` lists every mod you have loaded, `fps` turns on a frames-a-second counter, and `version` says what you're running.
- **Debug tools.** For when something's odd, or you're just curious. They only look: nothing is sent or changed, and only you see them.
  - `errors` lists what went wrong since the game started, with a guess at which mod it came from. `errors 3` shows all of number 3, and `errors copy 3` puts it on the clipboard for a bug report.
  - `netgraph` puts a small graph in the top-left corner: ping, connection quality, and the data coming in and going out over the last 30 seconds.
  - `netlog` lists the game's network calls as they come and go: name, who sent it and how big, never what's in them. `netlog top` counts for 5 seconds and shows the biggest, and `netlog only <word>` / `netlog hide <word>` filter it.
  - `xray` draws what the game hides: `xray areas` (seat spots, shops, instruments, boards), `xray range` (how far your local chat reaches), `xray water` (where swimming starts), `xray colliders` (the solid shapes near you) and `xray ghosts` (where the network last put everyone, beside where you see them). `xray off` ends it.
  - `wireframe` draws the whole world as wires.
  - `test` goes through a checklist of things to try: `test pass`, `test fail <what happened>` or `test skip` marks one and shows the next. Write your own in `tests.txt` in `BepInEx\config\BubbleShell` (a line starting with `#` is a heading, one starting with `-` is something to try). The results go in `test-results.json` beside it.
- **Laughs.** `fortune`, `roll 2d6`, `flip`, `8ball <question>`, `duck <your bug>` (rubber duck debugging), `sudo`, `hack` and `train`.
- **Looks only you see.** `bighead` gives everyone big heads, and `tiny` makes you small. Only on your screen: nobody else sees a thing.
- **Your own commands.** `alias hi "emote 1; say hello!"` makes a new command, and `bind g "emote 3"` runs commands when you press a key in the game (not while typing in chat). They're kept in `BepInEx\config\BubbleShell\config.cfg`. Commands in `autoexec.cfg` in the same folder run every time you enter the world, `reload` reads both files again after you've edited them, and `exec <file>` runs any `.cfg` file there. `help` lists every command and `help <command>` explains one.
- **The welcome.** `motd` shows the welcome message again (after `clear`), with a new tip each time. Write your own message in `motd.txt` in the same folder and it shows under the welcome.
- **Other mods.** `open` lists every mod with an icon in the row, and `open doomtogether` does what clicking its icon does (`open outfitslots right` does its right-click, so you put on your next outfit). Opening a window hands the keyboard back to the game. Several mods also add their own commands, listed under each mod's name in `help` (they need that mod's newest version):
  - [Outfit Slots](#outfit-slots): `outfit` lists your outfits, `outfit 4` puts one on, `outfit next`, `outfit copy 2 5`.
  - [Teleport Spots](#teleport-spots): `spot` lists your spots, `spot home` takes you there, `spot save home`, `spot delete home`, `spot rename home house`.
  - [Buddy Up](#buddy-up): `buddy` shows your buddies, `buddy <name>` asks someone (or says yes), `buddy no`, `buddy bye`, `ride <buddy>`, `walk <buddy>`, `buddy stop`, `buddy shake`.
  - [Emote Sync](#emote-sync): `sync`, `sync on`, `sync off`. While it's on, `emote` and `sit` start in sync with your group too.
  - [Desk Swarm](#desk-swarm): `swarm`, `swarm fly`, `swarm land`, `swarm lead`, `swarm end`, `swarm join <name>`, `swarm leave`, `swarm form heart`, `swarm spread 1.4`.
  - [Session Manager](#session-manager), while you host: `kick <name>`, `ban <name> 1h` (or `1d`, `1w`, `forever`), `unban <name>`, `bans`, `lock`, `unlock`, `rename <name>`, `cap 20`.
  - [Chat Range](#chat-range): `range` lists who's close enough to see your local chat.
  - [Desk Snap](#desk-snap): `snap` lines your desk up now; `snap on`, `snap off`.
  - [Photo Mode](#photo-mode): `photo` starts or ends it, `photo shot` takes a photo.
  - [Song Player](#song-player): `song` lists your songs, `song <name>` plays one at your instrument, `song stop`.
  - [Room Hop](#room-hop): `rooms` lists the open sessions (`rooms friends`, `rooms cozy`), `hop 3` or `hop <name>` hops to one after `hop yes`, `back`, `follow`.

Only you need the mod. In the settings file, `ConsoleKey` is the key that opens it, `Height` is how far down it drops, `Opacity` how dark it is, `TextScale` how big the pixels of the text are (0 picks one for your screen), `PixelFont` switches to the game's own font, and `Bubbles` turns the bubbles off.

**Credits.** The text uses [Monogram](https://datagoblin.itch.io/monogram), a free pixel font by datagoblin (CC0). It's in the mod's folder with its credits.

### Soap Box

> **Pre-release:** the window, Bubble Pop and the code editor work in the game; the copy saved when you change Bubble Pop, renaming carts and jumping to an error's line haven't all been tried yet.

A tiny games console in a window: play little games ("carts") on a 192 x 128 screen with 16 colours, inside a pastel handheld, and make your own in its code editor. Click the handheld icon to open it.

- **Playing.** Opening the window gives Soap Box the keyboard: the arrow keys or **WASD** move, **Z** or **Space** is the A button, **X** the B button, and **Esc** or **Enter** opens the menu (continue, restart, edit code, carts, close). The mouse works on the screen too, and you can click the handheld's buttons, which light up as they're pressed. Click outside the window and the keyboard goes back to the game, and the cart pauses until you click its screen again.
- **Your character.** If you're standing when you open Soap Box, your character sits down and plays the handheld console, so other players see you gaming. If you're already sitting, nothing changes, and closing Soap Box never stands you up.
- **Bubble Pop** comes with it. The kid on the island blows bubbles: aim with the arrows or the mouse and pop them with **Z** or a click before they float away. Pink bubbles are worth more, gold ones even more, and quick pops build a combo.
- **Making games.** Click the cart's name in the title row (or **carts** in the menu) and pick **+ new cart**. It starts with a little demo and opens the code editor. Carts are written in [Lua](https://www.lua.org/manual/5.2/), a small and friendly language. **Ctrl+R** (or **run**) plays your code from the start, and **Esc** goes back to the game. The pencil in the title row opens the editor for the cart that's running. **?** in the editor lists every Soap Box function and the 16 colours. Your cart's own functions: `_init()` runs once, `_update()` 60 times a second and `_draw()` after it.
- **The editor.** **Shift** with the arrow keys, or a mouse drag, selects (double-click selects a word). **Ctrl+C**, **X** and **V** copy, cut and paste (with nothing selected they take the whole line), **Ctrl+Z** and **Y** undo and redo, **Tab** and **Shift+Tab** indent, and **Enter** keeps the indentation (one step more after `then`, `do` or `function`). When a cart stops with an error, its screen says what went wrong, and **X** there takes you to the line, marked in red.
- **Your carts.** They save by themselves, in `Documents\On-Together\Soap Box`, as `.soap` files (plain text, so they're easy to back up or pass around). The cart list opens them, renames the one you're editing and opens the folder. Carts that come with Soap Box never change: the first change you make to one saves a copy in your carts, and you carry on with that.
- **Safe to play.** Carts can only draw on their screen and read the controls: they can't touch your files, the internet or the game. Soap Box's copy of the Lua interpreter doesn't even contain the code for running programs or touching files (0.1.1 took it out). A cart stuck in a loop that never ends is stopped with a message instead of freezing the game.
- **The window.** The title row has the cart's name (click it for the cart list), the pencil, a round button that changes the handheld's colour (pink, aqua, lilac or cream), **?** for the controls, the size (**S**, **M** or **L**) and **X** to close. Drag the title row to move the window anywhere on screen; double-click it to put it back with the other mods' windows.

Drawing sprites, making maps and making sounds come in the next versions: the editor's tabs for them are already there, and `sfx()` and `music()` stay silent until then.

Only you need the mod. In the settings file, `Shell` is the handheld's colour, `Size` the window's size, `SitDown` stops your character sitting down, `PauseWithoutKeys` keeps a cart running while Soap Box doesn't have the keyboard, `CartFolder` moves the folder for your carts, `LastCart` is the cart that opens next, `WindowX` and `WindowY` are where you dragged the window (-1 keeps it with the other windows), `ControlsSeen` set back to false shows the controls card by itself again, and `WindowKey` sets a key to open the window (there's none by default, since other mods use every F key).

**Credits.** Carts run on [MoonSharp](https://github.com/moonsharp-devs/moonsharp), a Lua interpreter by Marco Mastropaolo (BSD licence; the licence text is in the mod's folder). The text uses [Monogram](https://datagoblin.itch.io/monogram), a free pixel font by datagoblin (CC0).

### Kitty Tarot

Tarot readings in a window, with a deck of 78 pastel cat cards: the 22 major cards, and wands, cups, swords and pentacles, each suit in its own colour. Click the moon cat icon to open it. It doesn't tell you what the cards mean: you read them yourself, from the card, its spot in the spread and which way up it lies.

Every card has its own pixel-art picture. The major cards are little cat scenes, close to the classic Rider-Waite pictures so you'll know them: a calico kitten stepping off a cliff for The Fool, a reaper kitty on a white pony for Death, a sleepy full moon with two cats singing up at it for The Moon. The suits' things are heart-tipped wands, teacups, little swords and star coins. On the aces a cat's paw reaches out of a cloud with the suit's thing; the court cards are kittens in feathered caps (Pages), cats riding a white pony (Knights) and crowned cats on their thrones (Queens and Kings); the number cards are little scenes too, each with the right number of the suit's things in it: two cats sharing teacups under a winged heart, a kitten in a pink blanket ferried across with six swords, a gardener cat leaning on its hoe by a bush of star coins. The sad cards stay gentle: their cats are mopey, sleepy or flopped out, never hurt.

- **Your deck.** It starts brand new and in order, like a real one, so shuffle it first. **Shuffle** riffles it once: shuffle as often as feels right (clicking the deck does too). **Wash** spreads the cards out face down and swirls them round, which turns some of them upside down. **Cut** splits the deck into three piles: click them to stack them back up, in any order. Like real cards, a card stays the way up it lies until a wash turns it.
- **Laying out cards.** The spread is three cards: past, present and future. **Deal** lays the top three cards on it, face down. **Pick** fans the whole deck out instead, so you choose your three cards yourself: click a card to pick it (its number shows which spot it goes to), and click it again to put it back.
- **Reading.** Click a card to turn it over, or **Turn all over** for the rest. A card lying upside down is reversed: it shows upside down, with "reversed" under it. Click a turned card again to see it big, with its name and its spot. **New reading** puts the cards back under the deck.
- **Options.** Turn reversed cards off (every card shows the right way up), or read with the major cards only (the suits wait to one side until you want them back; this changes from your next reading).
- **The window.** **?** shows how it works (it also shows by itself the first time), **M** / **L** changes the size, and **X** closes. The cards are pixel art and grow in whole pixel steps, so they stay sharp. Drag the title row to move the window anywhere on screen; double-click it to put it back with the other mods' windows. It's mouse only: the keyboard stays the game's, and your character carries on doing whatever it was doing.

Planned for the next versions: more spreads (a card of the day, a five-card cross, the horseshoe, the Celtic Cross and a year ahead), a journal of your readings and sharing a reading in chat.

Only you need the mod. Your deck and the reading on the table are kept in `BepInEx\config\KittyTarot.json`, so they're waiting next time. In the settings file, `ReversedCards` and `MajorCardsOnly` are the Options, `Animations` turns off the cards gliding, shuffling and turning over, `Size` is the M / L button, `WindowX` and `WindowY` are where you dragged the window (-1 keeps it with the other windows), `HelpSeen` set back to false shows the how-it-works card by itself again, and `WindowKey` sets a key to open the window (there's none by default, since other mods use every F key).

**Credits.** The text on the cards uses [Monogram](https://datagoblin.itch.io/monogram), a free pixel font by datagoblin (CC0).

### Room Hop

The session list, inside the world: see which sessions are open and which ones your friends are in, and hop straight to one, without going back to the main menu. Click the bunny icon to open it (right-click opens it on the Friends tab).

- **Sessions** lists the same public sessions as the main menu's list: each one's name (in its colours), how many players are in it, its tags, a microphone if voice chat is on, and bars for how near it is. **Search names** narrows the list as you type. **Tags** shows only sessions with the tags you pick, **Voice** cycles all / on / off, **Hide full** and **Hide ask** leave those sessions out, and the sort button switches between nearest first (like the game's list), most players and A to Z. The list looks again every 30 seconds while the window is open, or when you click **Refresh**. The mouse wheel turns its pages.
- **Join** and **Ask** look the session up again first (it may have filled up or closed), then ask you before you go: "Hop to ...? You'll leave ...". If you're the session's host, it warns you in red that leaving ends your session for everyone else in it. Hopping uses the game's own way of moving you to another session (the one it uses when you accept a Steam invite during a session), behind its connecting screen.
- **Ask** is for sessions whose host lets each player in. Your request goes to their host, and you keep playing while you wait: the answer shows in the window (or at the top of the screen if you closed it), and if they say yes, you hop. **Cancel** takes the request back.
- **Join code** at the bottom takes a session code (the long number the game's copy-code button gives you) and hops there the same way.
- **Friends** lists the sessions your Steam friends are in, like the main menu's Friends list, with the friends' Steam names under each session (and "(host)" after the one hosting it). It includes sessions that aren't in the public list. Friends who show as Offline or Invisible on Steam can't be seen.
- **Follow notes:** when someone you were with hops to another session, a small note says where they went, with a **Follow** button. It stays for 20 seconds, and Room Hop's icon gets a dot meanwhile. Follow opens the same "Hop to ...?" box as any other hop. You get a note for a Steam friend who was in your session (however they moved), and for anyone in your session who has Room Hop and hops to a session in the public list. The two ticks on the Friends tab switch this off: one for getting the notes, one for telling others where you hop.
- **Favourite hosts:** click the star beside any session to save its host. They're kept by Steam account, so the **Saved** tab shows whatever session they have open now, with Join or Ask. With a host's bell on, you get a note when they open a session ("Mika opened Mika's place"), even with the window closed. A host who isn't your Steam friend is only found while their session is in the public list. Clicking a star again takes the host off (the bottom row offers **Undo**).
- **Tell me:** a full session's button says **Tell me**. Click it and you get a note when there's room ("There's room in fishing club"), with Join or Ask. The sessions you're waiting for are on the Saved tab, with **Stop**. The waiting list is forgotten when you close the game.
- **Recent sessions:** the Saved tab lists the sessions you've been in over the last week, newest first, with how long ago you left, whether they're still open, and Join or Ask. Your own sessions aren't listed, since they close when you leave.

With [Bubble Shell](#bubble-shell), `rooms` lists the open sessions (`rooms friends` the ones your Steam friends are in, `rooms cozy` the ones with "cozy" in their name), `hop 3` (or part of a session's name, or a session code) looks that session up and opens the "Hop to ...?" box, `hop yes` / `hop no` answer it, `back` hops back to the session you were in before, and `follow` takes up the newest note (`follow mika` the one about Mika). A host with other players in their session has to type `hop yes` twice.

Only you need the mod (players without it can't tell the others where they hop, unless they're your Steam friend). Favourite hosts and recent sessions are saved in `BepInEx\config\RoomHop.json`. In the settings file, `Sort`, `Voice`, `HideFull` and `HideAsk` are the list's buttons (remembered as you change them), `RefreshSeconds` sets how often the lists look again, `FollowNotes` and `TellOthers` are the Friends tab's ticks, `NoteSeconds` sets how long a note stays, `WatchSeconds` sets how often it looks for favourite hosts with the window closed, and `WindowKey` sets a key to open the window (there's none by default, since other mods use every F key).

### Pass Notes

> **Pre-release:** passing notes was tried in the game and works. The chat-style notes box described here shows in the game, but dragging it, the Notes tab in the chat box and the note button in mini mode haven't been confirmed yet, and blocking, **Who can pass you notes**, the typing box's pink edge and the mini mode **do not disturb** choice haven't been tried in the game yet. Outside the game, the note format and the rules (blocking and the setting included) were checked with pretend players in a pretend session.

Private notes between you and one other player in your session. A note goes straight from your game to theirs through Steam. It never goes through the game's chat, so the session's host and the other players' games never get it, and it doesn't show in chat logs. Your notes show in a box made from the game's own chat box, so it looks and works the same way.

- **The notes box:** your notes are lines over the world, like chat. Click its typing box and the frame comes out, with its tabs, and fades again 3 seconds after the mouse leaves. The typing box has a thin pink edge, so you can tell at a glance it isn't the chat's. Drag it by its tabs, its edge or the small handle beside the typing box, and it stays where you put it. The button on its side shrinks it to a small pink note button at the left edge of the screen, just under where the chat's own small button goes, and clicking that brings it back. It starts shrunk. The folded note icon shows and hides it too.
- **Or a tab in the chat box:** right-click the folded note icon, or click the last line of the People list, and your notes move into the game's chat box as a third tab, **Notes**, beside Global and Local. The same click gives them their own box back.
- **Who you can write to:** the **People** tab lists the players in your session who have Pass Notes (in the chat box, click the Notes tab a second time). Both of you need the mod. Click a name to see your notes with them. The other tab carries their name.
- **Writing:** click the typing box, write, and press Enter. You can carry on writing straight away. Esc, Enter on an empty box or a click somewhere else gives the keys back, and while you're typing the game ignores the keys, so you don't walk off. With the Notes tab picked in the chat box, Enter starts a note the way it starts a chat message. The box grows as a long note wraps, up to five lines, and scrolls after that. A note can be 1000 letters long and is one piece of text (line breaks in pasted text become spaces), and you can pass 6 notes in 5 seconds.
- **Reading:** each note is a line with the time in front, like `3:45 PM Name: text`, and names have the colours chat gives them. One of your own notes is paler until the other game says it arrived. If no answer comes within 15 seconds, it gets "(not delivered)" after it. The mouse wheel scrolls back while the frame is out.
- **When a note arrives** and you aren't looking at that conversation, the note button gets a count and a little bounce, the People tab and that player's line show how many are unread, and the icon gets a dot. The note button stays when the eye button hides the game's UI and in mini mode, the way the chat's own button does, so you don't miss a note there. In mini mode with the UI hidden completely, the chat's button only shows while the mouse is on the game, but the note button comes up by itself when a note arrives. If you'd rather it didn't, click **In mini mode with the UI hidden completely: alert me** near the bottom of the People list to make it **do not disturb**: the note button then stays away like the chat's, and its count waits on it for when you look. Opening the notes takes you to the newest unread one.
- **Nothing is saved:** notes are kept only while you're in the session. Leaving it forgets all of them, and they're never written to a file or to the log. The one thing kept is your list of blocked players.
- **Blocking:** every name in the People list has a small **block** after it, and so does the line at the top of your notes with someone. Click it, then click again within a few seconds. Their notes stop reaching you and you can't write to them, in this session and every later one, until you unblock them. They aren't told: their notes just end up "(not delivered)". To unblock someone, click **Unblock** under your notes with them, or open **Players you've blocked** at the bottom of the People list and click their name. The list is kept in `BepInEx\config\PassNotes.json`.
- **Who can pass you notes:** the line near the bottom of the People list. Click it to go from **anyone here** to **Steam friends and buddies** (your Steam friends and your [Buddy Up](#buddy-up) buddies) to **nobody**, and back. Whichever you pick, someone you've passed a note to can answer it. Other players' games know your choice, so instead of writing notes that won't arrive, they see "(friends only)" or "(not taking notes)" by your name.
- **Players you've muted or ignored** in the game's player list can't pass you notes either: theirs are dropped, and their game shows "(not delivered)". Notes from anyone outside your session never get through.
- **Plain text:** notes show exactly as written. Colour and size tags show as typed, and the game's bad word filter isn't used on notes. Photo Mode leaves your notes out of photos.

How private is it? The notes travel on Steam's newer messaging system. Valve relays it through its own network, so the two of you don't learn each other's IP address, and describes it as strongly encrypted. The player you write to can still screenshot or copy what you wrote, so think of it as private from the rest of the session, not as a secret.

You and the player you write to both need the mod. In the settings file, `NotesFrom` is who can pass you notes (`Anyone`, `FriendsAndBuddies` or `Nobody`, the same choice as in the People list), `Layout` picks where the notes show: `Separate` (their own box), `Stacked` (the Notes tab in the chat box) or `Window` (the plain mod window from before, which also takes over by itself if a game update changes the chat box). `BoxX` and `BoxY` are where you dragged the box (-1 puts it back beside the chat box), `AlertWhenHidden` keeps the note button in view in mini mode with the UI hidden completely while a note is unread (off is **do not disturb**, the same choice as in the People list), `ShowNotice` is the Window layout's "Note from ..." message, and `WindowKey` sets a key to show and hide the notes (there's none by default, since other mods use every F key).

### Live Swap

> **Pre-release:** swapping works in the game, also while flying your desk and while using Buddy Up, Emote Sync, Desk Swarm and Card Table with a friend. Updating a mod through r2modman while the game runs hasn't been tried yet: r2modman's way of replacing files was only checked outside the game. Not tried on a Mac.

Install updates to the other mods in this set while you play. Normally a mod's new version only starts when you restart the game, which means leaving your session. With Live Swap it takes over on the spot.

**Only here on GitHub:** Thunderstore doesn't allow mods like this one, so it isn't there. The [Windows installer](https://github.com/Nelphei/OnTogetherMods#windows-all-the-mods-at-once) puts it in the SoapieScripts r2modman profile with the other mods (run it again to update Live Swap itself, since r2modman can't), and [Add-Mod](https://github.com/Nelphei/OnTogetherMods#windows-any-mod-without-a-mod-manager) puts it in the game folder: `Add-Mod SoapieScripts-Live_Swap`. Or download it from its [release](https://github.com/Nelphei/OnTogetherMods/releases?q=LiveSwap): `LiveSwap-<version>.zip` unzips into the game folder like the other mods, and in r2modman, `SoapieScripts-Live_Swap-<version>.zip` goes in with **Settings**, **Import local mod**.

- **Update the usual way:** update the mods in your mod manager while the game runs, or unzip a new version over the old one. Live Swap never downloads anything: it only notices when one of these mods' files in the plugins folder changes. A file that's still being copied is left until it's finished, and a broken one is refused, with the old version still running.
- **Swap in:** a small window opens at the top of the screen, with a row for each mod that has a new version and a **Swap in** button. Click it and the old version is taken out and the new one starts. **Swap all in** does all of them, one after the other. If that mod's window was open, it opens again.
- **What a swap ends:** the old version tidies up as if you'd left the session, and each row says what that ends: flying your desk, being buddies, your Go Fish table, emote sync, a song that's playing, a DOOM game (save first). Your settings and what the mods keep in their files stay, and you can start again straight away.
- **Which mods:** every mod in this set except Outfit Slots (it has to be there when the game loads your outfits) and Network Crash Fix (it changes how every network packet is read). Their new versions start with the next restart, and the window lists them under **New after a restart**. Other people's mods aren't swapped, and a mod you install for the first time also starts with the next restart.
- **Older versions:** a mod's version from before it learned to tidy up after itself can't be swapped out, so the window says to restart for it. The newest version of every mod can be swapped.

Only you need the mod. In the settings file, `OpenOnNewBuild` off keeps the window closed when an update arrives (the icon gets a green dot instead).

## Settings

After the first launch, each mod has a settings file in `BepInEx\config`, named `nelphei.ontogether.<mod>.cfg` (for example `nelphei.ontogether.photomode.cfg`). Open it in a text editor to change keys, folders and other options. Each setting has a comment explaining it. Restart the game after editing.

## Building

You'll need:

- The [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- On-Together installed with BepInEx 5. The build reads the game's and BepInEx's DLLs straight from the game folder, so they aren't in this repo.

Then, from the repo folder:

```
dotnet build
```

Each mod's DLL ends up in its own `bin\` folder. The build expects the game in the default Steam folder. If yours is somewhere else, pass the path:

```
dotnet build -p:GameDir="D:\SteamLibrary\steamapps\common\On-Together\On-Together"
```

To copy the mods straight into the game's `BepInEx\plugins` folder, run:

```
dotnet build -p:DeployToGame=true
```

The game can stay open: it holds on to the mods it loaded, so the old files are moved aside into `BepInEx\cache\replaced` first. With [Live Swap](#live-swap), click **Swap in** to start the new build at once; otherwise it starts with the game's next start.

Add a project name to build or deploy just one mod, like `dotnet build PhotoMode -p:DeployToGame=true`.

## Making your own mod

- `HelloTogether/` is a minimal starter mod: a plugin that logs a message and one Harmony patch. Copy the folder, change the GUID and names in `Plugin.cs`, delete the `NoDeploy` line in the `.csproj` (it keeps the template out of the game), and add it with `dotnet sln add`.
- `Shared/` holds code used by more than one mod. `PanelStack.cs` stacks each mod's window along the bottom, right edges lined up 15% in from the right (clear of the chat box) so they don't overlap, `ClickBlocker.cs` stops clicks on a mod window from reaching the game, and `IconBar.cs` draws each mod's icon in the row at the bottom-right.
- [CLAUDE.md](CLAUDE.md) has notes on how the game works inside (camera, input, animations, focus, networking, instruments, drawing) that were learned while building these mods.
- To read the game's code, decompile it with [ILSpy](https://github.com/icsharpcode/ILSpy). The decompiled code is GigaPuff's, so keep it out of anything you publish. This repo ignores a local `reference/` folder for it.
