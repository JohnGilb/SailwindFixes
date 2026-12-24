# ZorkFixes

A [BepInEx](https://github.com/BepInEx/BepInEx) mod with small fixes for [Sailwind](https://store.steampowered.com/app/1764530/Sailwind/):

- **Failed saves:** one broken item can make the game stop saving until it is restarted, without telling you. This repairs such items before saving, keeps saving working if a save still fails, and shows a report you can copy.
- **Cargo highlights:** other items no longer light up while you are carrying cargo.
- **Rough seas in port:** the game can lose track of how far you are from land while loading (seen with Terra Incognita), which gives every port open-ocean waves and wind. This notices and restarts the measurement.
- **Flooding while you sleep:** the game cuts the waves to a quarter the instant you fall asleep, which can drop your ship and fill the bilge at once. This eases them down as you fall asleep and back up as you wake.
- **Ships thrown into the air after a pause:** while the game is paused, your ship's physics body slowly drifts away from the ship you see, and on resuming she can jump to it. This stops most of the drift and always puts her back where she was.

AI Tools were used in the development of this mod.

## Settings

Each fix can be turned off, for example if a game update fixes the bug itself. The settings are in `BepInEx/config/com.johngilb.zorkfixes.cfg`, under `[Fixes]`. All are on by default:

| Setting | Fix |
| --- | --- |
| `FailedSaves` | Failed saves |
| `CargoHighlights` | Cargo highlights |
| `RoughSeasInPort` | Rough seas in port |
| `SleepFlooding` | Flooding while you sleep |
| `PauseLaunch` | Ships thrown into the air after a pause |

Edit the file while the game is closed, or use a settings mod such as Configuration Manager to change them while playing.

## Installation

Unzip `ZorkFixes.zip` into `Sailwind/BepInEx/plugins/`.

## License

[MIT](LICENSE)
