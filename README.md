# Tidy Up QoL Mod

A small [BepInEx](https://github.com/BepInEx/BepInEx) plugin for **The Cozy Board Game Shop: Tidy Up** (Steam).

🇧🇷 [Leia em português](README.pt-BR.md)

## What it does

| Feature | Default | Config key |
|---|---|---|
| **No power cooldown** – every power is ready again instantly (the effect duration is unchanged) | on | `General / Enabled` |
| **XP per box** – each box put on a shelf gives 10 XP instead of 1 | `10` | `XP / XpPerBox` |
| **Magnet Hands range** – multiplies the pull range of the auto-pickup power | `x5` | `Magnet / RangeMultiplier` |

Notes:
- XP is recalculated by the game from the boxes already on the shelves (`boxes x XP per box + completed sections x XP per section`). With a new value, an existing save can jump several levels the first time you move a box.
- The magnet still needs a clear line of sight to the box, so boxes behind walls or shelves are not pulled, however large the range is.

## Requirements

- Windows, the Steam version of the game (Unity, Mono backend).
- [BepInEx 5.4.23.3 **x64**](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3) (`BepInEx_win_x64_5.4.23.3.zip`). BepInEx is not included in this repository.

## Install

1. Find the game folder: Steam → right click the game → *Manage* → *Browse local files*.
2. Extract **BepInEx_win_x64_5.4.23.3.zip** into that folder, so `winhttp.dll` sits next to `The Cozy Board Game Shop - Tidy Up.exe`.
3. Download `TidyUpQoL-<version>.zip` from the [Releases](../../releases) page and extract it into the same folder. This puts `NoPowerCooldown.dll` in `BepInEx/plugins/`.
4. Start the game from Steam. No launch option is needed.

## Check that it works

Open `BepInEx/LogOutput.log`. You should see lines like:

```
Loading [No Power Cooldown + XP per box + Magnet range 1.2.1]
Cooldown patches: 2/2.
Magnet range patch: 1/1.
XP patches: 3/3.
XP per box set to 10
Magnet pull radius ... -> ... (x5)      <- appears when the magnet power pulls boxes
```

If a line says `not found`, the game was probably updated and changed the code the mod hooks into. The plugin only logs an error in that case and does not crash the game.

## Configure

Start the game once, close it, then edit `BepInEx/config/zee.cozyboardgameshop.nopowercooldown.cfg`:

```ini
[General]
Enabled = true          # false = normal cooldowns

[Magnet]
RangeMultiplier = 5     # 1 = original range

[XP]
XpPerBox = 10           # 0 = the game's original value
```

Settings are read when the game starts, so restart the game after editing.

## Uninstall

Delete `BepInEx/plugins/NoPowerCooldown.dll` to remove only this mod. To remove everything, also delete `BepInEx/`, `winhttp.dll` and `doorstop_config.ini` from the game folder (or use *Verify integrity of game files* in Steam).

## Build from source

The plugin is a single file, `src/NoPowerCooldown.cs`. It uses only reflection and Harmony, so it does not reference the game's own code. Example with Mono's `mcs`, referencing BepInEx's `BepInEx.dll` and `0Harmony.dll` and the game's `Managed` folder (`UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `netstandard.dll`):

```bash
mcs -target:library -out:NoPowerCooldown.dll -nostdlib \
  -r:"<Game>/..._Data/Managed/netstandard.dll" -r:/usr/lib/mono/4.5/mscorlib.dll \
  -r:BepInEx/core/BepInEx.dll -r:BepInEx/core/0Harmony.dll \
  -r:"<Game>/..._Data/Managed/UnityEngine.dll" \
  -r:"<Game>/..._Data/Managed/UnityEngine.CoreModule.dll" \
  src/NoPowerCooldown.cs
```

## How it works

| Power / feature | Hooked method |
|---|---|
| Cooldown | `SkillSystem.CooldownRemaining` and `CooldownFraction` return `0` |
| Magnet range | `SkillSystem.PullCopies(item, radius)` has its radius multiplied |
| XP per box | `SkillVariables.xpPerBox` is written before `SkillSystem.OnShelvesChanged` recomputes XP |

## Disclaimer

Unofficial fan-made mod, not affiliated with the game's developer or publisher. It contains no game files or assets. Use at your own risk and back up your save first. Mods can break after game updates.

## License

[MIT](LICENSE)
