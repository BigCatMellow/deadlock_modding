# Deadlock modding reference

[Project](../../README.md) · [Beam comparison](beam.md) · [Server and playtest guide](server.md) · [Source review](../feasibility.md)

**First useful test** — Compare Bebop's native primary fire with a movable Deadworks line in the same spot. Use a wall, a moving player and a corner. Capture both screens. This separates how aiming feels from how the beam looks.

## Find a reference

Open a CSV on GitHub and search for a name. For example, follow `hero_bebop` → `citadel_weapon_bebop_set` → `m_szWeaponBeamParticle` → `bebop_weapon_beam.vpcf_c`. The first two tables below join on the ability identifier. Internal names can differ from player-facing names.

| Question | Index | How to use it |
| --- | --- | --- |
| What does a hero equip? | [Hero slots](catalog/hero-slots.csv) | Search for primary, melee, signature, dash, jump and slide slots. These include development records. |
| How do primary attacks differ? | [Primary data](catalog/primary.csv) | Compare handler, cadence, range, spread and movement fields. Empty means no literal found. Values are raw game data, before runtime modifiers. |
| Which sounds and particles go together? | [Effect bindings](catalog/effect-bindings.csv) | Search by ability or field. Includes matching named resources and sound events. |
| Which callbacks might help? | [Game events](catalog/events.csv) | Follow the line to inspect the payload. Check whether the server receives the event. |
| What can a plugin call? | [Deadworks methods](catalog/deadworks-methods.csv) | Search for SetEndpoints, GetHeroPawn, Stop or FromCenter. |
| Where is that demonstrated? | [Example methods](catalog/plugin-methods.csv) | Look up OnTakeDamage, OnProcessUsercmds or OnUnload. Open the surrounding file. |
| What does Modlock expose? | [RPC definitions](catalog/modlock-rpc.csv) | Distinguish callbacks from host requests using the service column. |
| Where are the full sources? | [Source files](catalog/source-files.csv) | Selected source, examples, tests, guides, data schemas, API routes and notices at fixed revisions. |

### Package search

[Particles](catalog/particles.csv) · [Sounds](catalog/sounds.csv) · [Panorama UI](catalog/panorama.csv) · [Materials](catalog/materials.csv) · [Models](catalog/models.csv)

These are keyword matches against the [package manifest](https://github.com/SteamDatabase/GameTracking-Deadlock/blob/f01138fa6ce761352d3e3cc76661d6b9731602ad/game/citadel/pak01_dir.txt). Expect unrelated results. A filename establishes presence in this snapshot only. Sound event names and audio paths are different identifiers. Use the [event definitions](https://github.com/SteamDatabase/GameTracking-Deadlock/tree/f01138fa6ce761352d3e3cc76661d6b9731602ad/game/citadel/pak01_dir/soundevents) to connect them.

Line columns count from one in [heroes.vdata](https://github.com/SteamDatabase/GameTracking-Deadlock/blob/f01138fa6ce761352d3e3cc76661d6b9731602ad/game/citadel/pak01_dir/scripts/heroes.vdata), [abilities.vdata](https://github.com/SteamDatabase/GameTracking-Deadlock/blob/f01138fa6ce761352d3e3cc76661d6b9731602ad/game/citadel/pak01_dir/scripts/abilities.vdata) or the manifest. Large files may need a local editor.

## Other useful sources

- [Deadlock Open Assets](https://github.com/BigCatMellow/deadlock-open-assets) and [Deadlock Data](https://github.com/BigCatMellow/deadlock-data) are handy starting points for artists and UI work. Check the game snapshot before relying on a mapping.
- [Source 2 Viewer](https://github.com/ValveResourceFormat/ValveResourceFormat/blob/6043291e86287bf0d55e7023e3f4634ff959f740/docs/games/deadlock.md) describes local packages. See [map export](https://github.com/ValveResourceFormat/ValveResourceFormat/blob/6043291e86287bf0d55e7023e3f4634ff959f740/docs/guides/exporting-maps.md) and [format support](https://github.com/ValveResourceFormat/ValveResourceFormat/blob/6043291e86287bf0d55e7023e3f4634ff959f740/docs/guides/format-support.md) before expecting editable source files.
- [Deadlock API](https://github.com/Deadlock-API/deadlock-api/tree/f2ea65b929ae1e929cb2334477e587ac1221d8eb) offers public statistics and analytics references. Keep duel scoring local. Private server matches may never appear there.
- [Aimtrack](https://hyperline.gg/mods/aimtrack) provides a comparison for movement drills. Observe how it handles resets, bot patterns and switching settings between runs.

## Refresh and reuse

[The generator](../../tools/catalog.py) records five exact revisions. Place Git checkouts in sibling directories named dw, modlock, GameTracking-Deadlock, ValveResourceFormat and deadlock-api under one source directory. Their histories must contain the pinned objects. From this project root with Python 3.10+ and Git, run the following command with the actual source directory.

```sh
python3 tools/catalog.py /path/to/sources
```

The script reads Git objects directly. It uses line patterns and can miss multiline declarations, inherited fields or changed indentation. A row is a research lead. On refresh, inspect changed records, recheck the Bebop chain and update the linked evidence. Review removed CSV categories manually because the script does not delete older files.

This collection contains identifiers, links and observations. Deadworks and Modlock have MIT notices at the indexed revisions. Keep applicable notices if adapting code and check third-party terms separately. Game assets remain subject to their own rights. No asset redistribution permission is assumed.
