# ZorkFixes

A [BepInEx](https://github.com/BepInEx/BepInEx) mod with small fixes for [Sailwind](https://store.steampowered.com/app/1764530/Sailwind/):

- **Failed saves:** one broken item can make the game stop saving until it is restarted, without telling you. This repairs such items before saving, keeps saving working if a save still fails, and shows a report you can copy.
- **Cargo highlights:** other items no longer light up while you are carrying cargo.
- **Rough seas in port:** the game can lose track of how far you are from land while loading (seen with Terra Incognita), which gives every port open-ocean waves and wind. This notices and restarts the measurement.

AI Tools were used in the development of this mod.

## Installation

Unzip `ZorkFixes.zip` into `Sailwind/BepInEx/plugins/`.

## License

[MIT](LICENSE)
