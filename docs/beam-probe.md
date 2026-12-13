# Beam contact prototype (Windows)

This is an observation-only Deadworks plugin. It reads primary-fire input, traces a line from the hero's eye position each server tick, and shows a cyan CBeam to the trace endpoint. It logs open space, obstruction, or the other opted-in player. For players who opt in with `/beamprobe`, it suppresses the native primary attack while using that held input for the diagnostic beam. It does not apply custom damage or score a duel. Other attacks and abilities still use their normal game behavior.

## Deadworks launcher route

If you have the Deadworks Windows launcher, complete **Hosting** setup first. Choose a hosting folder on the same drive as the Steam Deadlock install to let the launcher hardlink game files. Create a private LAN development server and start it. The first setup also obtains the Deadworks server and its .NET runtime.

Download the `beam-probe-plugin` artifact from the [successful build run](https://github.com/BigCatMellow/deadlock_modding/actions/runs/49080267209), extract `BeamProbe.dll`, and use the server's **Plugins → Add plugins** control to import it. The launcher enables imported plugins on that server. Check the server console for a load error before running the two-player check below.

## Build from source

1. Install the .NET 10 SDK and a private Deadworks server. Follow the [Deadworks Windows instructions](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/README.md).
2. Check out Deadworks at `6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f`. Put it in a sibling directory named `deadworks`, or set `DeadworksRoot` to its absolute path.
3. From this repository, run:

```powershell
dotnet build .\src\BeamProbe\BeamProbe.csproj -c Release -p:DeadworksRoot=C:\path\to\deadworks
```

4. Copy `src\BeamProbe\bin\Release\net10.0\BeamProbe.dll` to the private server's managed `plugins` directory and restart the server. Do not load it into an ordinary client install.

The project pins its API assumptions to that Deadworks revision. Rebuild against the exact revision of the server actually running before testing. The GitHub workflow compiles this project against the pinned source and publishes the DLL as a build artifact, so a local SDK is optional for the first test.

## Live status

On 2026-12-13, the Windows server loaded the plugin and a one-player test showed the cyan beam. The default trace was trapped inside a `post_processing_volume` on `dl_midtown`; switching to the Deadlock bullet collision group made the same wall test report `obstruction`. The wall case is verified in the server log. Player hits, cover peeks and two-client beam alignment still need a two-player test.

## Solo bot check

While spawned as a hero, type `/practicebot` in all chat to add one easy Inferno bot on the opposite team near you. The plugin enables bot AI. Type `/beamprobe` to turn on the diagnostic beam, then aim at the bot. The server log should report `target:bot` on contact and `obstruction` when cover blocks the ray. Type `/removebot` to remove the bot. Only one practice bot is managed by the plugin at a time.

The bot uses the game's normal AI and attacks. The diagnostic beam still deals no custom damage, so this is a targeting and movement test, not a finished duel.

## Two-player check

1. Start a private session on an existing map. Optionally, aim at a fixed wall within beam range and enter `/beamwall` to check wall tracing. Keep players out of the saved wall path. If calibration fails on the map, you can still run the beam test.
2. Each player enters `/beamprobe` to opt in. Hold and release primary fire. Check that a cyan line appears and disappears. Enter `/beamprobe` again to opt out before plugin reload.
3. Record both screens and the server log while aiming into open space, at a wall, at the other player, and while dashing behind cover. Compare the visual endpoint and the logged result for each server tick. The log uses player slots only.
4. Stop the probe before changing maps or reloading the plugin. Recalibrate after a map change if using the optional wall check.

A successful compile only proves API compatibility. The two-client check is required to verify input timing, hit identification, replication, and cleanup. The wall probe is a readiness signal at its sampled path; it does not prove every trace is correct. See [the playtest checklist](playtest.md) for the broader acceptance criteria.
