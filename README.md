# ZorkFixes

A [BepInEx](https://github.com/BepInEx/BepInEx) mod with small fixes for [Sailwind](https://store.steampowered.com/app/1764530/Sailwind/):

- **Failed saves:** one broken item can make the game stop saving until it is restarted, without telling you. This repairs such items before saving, keeps saving working if a save still fails, and shows a report you can copy.
- **Cargo highlights:** other items no longer light up while you are carrying cargo.
- **Ship stops while you sleep:** at low frame rates the game could put a sleeping player off the ship, which stopped it dead until they woke. Now you stay aboard while in bed.

AI Tools were used in the development of this mod.

## Installation

Unzip `ZorkFixes.zip` into `Sailwind/BepInEx/plugins/`.

## License

[MIT](LICENSE)
