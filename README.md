# ZorkFixes

A [BepInEx](https://github.com/BepInEx/BepInEx) mod with small fixes for [Sailwind](https://store.steampowered.com/app/1764530/Sailwind/):

- **Failed saves:** one broken item can make the game stop saving until it is restarted, without telling you. This repairs such items before saving, keeps saving working if a save still fails, and shows a report you can copy.
- **Cargo highlights:** other items no longer light up while you are carrying cargo.
- **Rough seas in port:** the game can lose track of how far you are from land while loading (seen with Terra Incognita), which gives every port open-ocean waves and wind. This notices and restarts the measurement.
- **Flooding while you sleep:** the game cuts the waves to a quarter the instant you fall asleep, which can drop your ship and fill the bilge at once. This eases them down as you fall asleep and back up as you wake.
- **Stuck after pausing:** if something pushed you while the game was paused, you could no longer walk until you restarted, and your food and water bars could then stay empty. This keeps you walking, and repairs the bars in a save made while stuck.
- **Items you can't click:** with mods that add islands, a chip log for sale in a far shop could break the game's physics, so that items stopped highlighting and couldn't be clicked, on and off with the waves. This keeps the chip log in one piece.
- **Waking up for no reason:** some ships added by mods can run aground on the water in their own bilge, which makes scraping sounds and wakes you over and over in open water. This makes the game ignore the ship's own parts when it checks for the ground.

AI Tools were used in the development of this mod.

## Settings

Each fix can be turned off, for example if a game update fixes the bug itself. The settings are in `BepInEx/config/com.johngilb.zorkfixes.cfg`, under `[Fixes]`. All are on by default:

| Setting | Fix |
| --- | --- |
| `FailedSaves` | Failed saves |
| `CargoHighlights` | Cargo highlights |
| `RoughSeasInPort` | Rough seas in port |
| `SleepFlooding` | Flooding while you sleep |
| `StuckAfterPause` | Stuck after pausing |
| `ShopChipLogs` | Items you can't click |
| `FalseGrounding` | Waking up for no reason |

Edit the file while the game is closed, or use a settings mod such as Configuration Manager to change them while playing.

## Installation

Unzip `ZorkFixes.zip` into `Sailwind/BepInEx/plugins/`.

## License

[MIT](LICENSE)
