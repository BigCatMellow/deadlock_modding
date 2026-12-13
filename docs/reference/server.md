# Private server and playtest guide

[Reference](README.md) · [Acceptance checklist](../playtest.md)

## Choose the host

| Environment | Evidence and prerequisites | First checkpoint |
| --- | --- | --- |
| Linux Mint test host | [Docker setup](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/README.md#L82-L107) runs the Windows build under Wine. Allow about 40 GB plus update and log space. The download account needs game access. | Confirm the image is available and a client can join without custom content. Record idle and two-player CPU, memory and frame times. |
| Windows development | [Build notes](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/README.md) and [plugin project](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/examples/plugins/DeathmatchPlugin/DeathmatchPlugin.csproj) distinguish the native host from a managed plugin. The API targets .NET 10. | Load a minimal plugin first. Verify the deployment destination before using an example build target that copies output automatically. |

### Keep the first session private

Review the [Compose file](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/docker/compose.yaml) and [settings](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/docker/.env.example). The sample publishes UDP 27015 and leaves the server password empty. Restrict access to the intended test network, set a session password and leave remote administration unpublished. The template supports an interactive Steam login. Keep the environment file, Steam volume, tokens and raw logs outside Git.

The example defaults to dl_midtown, automatic updates and latest. Record the actual game build, image digest and plugin revision before each run. The steam volume holds the installation and login token. The data volume contains per-server state. Plugins, configs, maps and logs have distinct mounts. Preserve working configuration before changes. If a plugin fails, stop the session, remove only the test plugin from the mount and restart the clean baseline. Check client compatibility after a game update before blaming a plugin.

## Build the smallest useful arena

1. Pick a flat street with a wall at the far end, one hard corner and room for a lateral dash. Record the map, spawn coordinates, facing, wall probe and a screenshot from each side.
2. Use [Zone](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Utils/Zone.cs) for a rectangular test boundary. CreateBox can outline it during setup. Dispose of the zone and its separate outline on unload.
3. Swap sides and compare time to cover, elevation, visibility and movement space. Cancel a trial if lane activity or outside damage changes the result. Test isolation before starting a scored match.
4. Try ramps, air movement, wall jumps and camera collision after flat-ground agreement. A custom map adds separate client delivery, spawn, collision, lighting and version checks. The server map mount alone proves none of those.

## Plugin examples worth reading

- [Deathmatch](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/examples/plugins/DeathmatchPlugin/DeathmatchPlugin.cs#L382-L441) demonstrates team assignment, hero selection, selective damage filtering and currency changes. Its level, gold and team rules would distort the duel. Check whether duplicate heroes work before relying on mirrors.
- [Input flags](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Enums/InputButton.cs) separate Attack from Attack2, movement and ability buttons. Verify press, hold, release, pause and reconnect before suppressing default actions. Keep native movement available.
- [Simulation clock](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/GlobalVars.cs) exposes validity, tick count and simulation time. Use one interval per valid simulated tick. Do not count multiple commands in a batch as separate full ticks.
- [UI](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/UI/UI.cs) distinguishes a loaded addon from a ready script. Start with plain round messages. Test both clients with and without the optional UI before depending on it. Keep per-frame diagnostics off the HUD.

## What to record

| Record | Minimum fields |
| --- | --- |
| Session | Build IDs, map, rules, anonymous player aliases, ping, capture frame rate |
| Contact sample | Round, tick, elapsed simulation time, firing, trace validity, obstruction, target alias, endpoint |
| Transition | Server time, player, previous state, new state, cause |
| Result | Valid firing time, contact time, excluded time, longest streak, confirmed damage, winner |

Run an empty-space sweep, a wall sweep, stationary contact and ten corner crossings per player. Repeat with both players firing. Align recordings at the countdown. Count frames from release to disappearance and divide by capture rate to estimate visible delay. Report the median and worst case separately for each viewpoint. Record capture rate and network conditions alongside timing.

For example, five seconds held with one second of unavailable physics and two confirmed seconds on target gives 2 / 4 = 50% accuracy and one excluded second. Report the exclusion. A gap breaks the confirmed streak. If all samples are unavailable, omit the percentage. Keep pending intervals out of finalized scoring until validated.

On every death, disconnect, restart and plugin reload, check for leftover beams, sound loops, input blocks, timers, player state and score changes. Rejoin in the same slot to expose stale state. Keep a clean session as the comparison when reviewing an update.
