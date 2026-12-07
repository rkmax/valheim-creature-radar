# CreatureRadar

See the creatures around you on the minimap and the big map, and a short list of the closest ones on screen. Handy to find that Lox herd, a 2-star wolf or a serpent.

## How it works

- `F9` turns the radar on and off.
- Creatures get a yellow marker on the minimap and the big map, fish a blue one. The markers are temporary: they never go into your saved map, and your own pins stay as they are.
- The list on screen shows the 3 closest creatures. Fish only go on the maps.
- By default it tracks every creature except tamed and summoned ones. Bosses always show.
- It only sees creatures the game has loaded near you, so going past the default 200 m finds nothing more.

## Settings

`BepInEx/config/rkmax.CreatureRadar.cfg`:

- `Creatures`: only track these, comma separated (`Troll, Lox, Fenring, Serpent`). Empty tracks all.
- `MinStars` (0): only creatures with at least this many stars.
- `IncludeTamed`, `IncludeSummoned`, `IncludeFish`: add or drop those.
- `ListSize` (3): how many creatures the list shows, `0` hides it.
- `PinColor`, `FishColor`: marker colours.

## Install

Only you need it, nothing on the server. Needs [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).

Download `CreatureRadar-<version>.zip` from [Releases](../../releases), then:

- **r2modman / Thunderstore Mod Manager:** Settings > Import local mod, pick the zip.
- **Manual:** copy `plugins/CreatureRadar.dll` from the zip into `BepInEx/plugins` of your Valheim folder.

## Build

```sh
dotnet build src/CreatureRadar -c Release -p:Deploy=true   # close the game first
```

Valheim installed somewhere else: add `-p:ValheimDir=<path to Valheim>`. `scripts/package.sh` needs bash (Linux, macOS or WSL).

## More mods

Part of [NO fun mods](https://rkmax.github.io/valheim-no-fun-mods/), the index of my Valheim mods: each one removes something the game makes you suffer.

## Credits

Original mod: made from scratch, not based on or inspired by any other mod.
