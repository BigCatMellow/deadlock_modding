# Lightning Arena progress — paused 2026-12-13

## Current state

This is a private Windows Deadworks prototype, not yet a playable duel. The user's Cursed Apple server ran Deadworks 0.6.8 on Deadlock build 27334807 with `dl_midtown`. The draft implementation is [PR #1](https://github.com/BigCatMellow/deadlock_modding/pull/1) on `prototype/beam-contact`. The project builds against pinned Deadworks API commit `6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f`.

The installed `BeamProbe.dll` is 17,920 bytes, SHA-256 `3FC657124B96BFF121B64B8BCFCD64EF60ACB79D9E6BFA4BA4A3FF83EF5F3114`. The Desktop copy, Deadworks plugin library copy, and Cursed Apple server copy matched when checked at pause. Its source is the stable revision restored in commit `ad4904d6ca828654a3cb348ec4496509dad732d6`; it was built successfully in [Actions run 49132546418](https://github.com/BigCatMellow/deadlock_modding/actions/runs/49132546418). The workflow publishes a DLL artifact and has no temporary base64 log step.

## Verified in a live session

- The server started, accepted a client, loaded BeamProbe, and hot reloaded DLL replacements.
- `/beamprobe` displayed a cyan line during held primary fire. The user reported it looked working after native primary input suppression was added. Input and visual timing have not been measured.
- The default Deadworks ray started inside a `post_processing_volume` on `dl_midtown`. Changing the trace to `CollisionGroup.CitadelBullet` cleared that volume. A later one-player wall sample logged `obstruction` instead of `invalid:start-in-solid`.
- `/practicebot` spawned an easy Inferno bot on the opposite team. The server logged `practice bot spawned entity=3017 team=3` in the first session and `entity=3387 team=3` after a restart. Game bot AI ran.
- `/beamprobe`, `/practicebot`, and `/removebot` registered as chat commands. Chat commands use a leading slash in all chat; the game console uses the `dw_` prefix.

## Open findings

- No sample has logged `target:bot`. The solo samples logged `open` or `obstruction`. A temporary diagnostic showed the bot moving rapidly away under the game's normal AI; when sampled, the bot was behind the player's beam (aim dot product was negative). This does **not** establish whether player hitbox tracing works when the bot is directly in the ray.
- The current bot uses native AI and may run into the normal map flow instead of staying near the player. Solo practice needs controlled movement or an isolated practice area.
- The cyan beam is diagnostic only. It applies no custom damage, health reset, scoring, accuracy statistic, or round flow. The bot may use its normal attacks.
- Two-client alignment, cover peeks, dash timing, disconnect cleanup, and player target identification have not been playtested.
- `/beamwall` is optional in the current plugin. It previously failed because the default trace hit a post processing volume; the command itself has not been retested since switching collision groups.

## How to resume

1. Start the private server and join as a hero. Use `/practicebot` to spawn one bot, `/beamprobe` to toggle the diagnostic, and `/removebot` to clear the bot. Plugin reloads clear the opt-in state and remove its managed bot.
2. Keep the bot visible and inside the 1259.84-unit beam range, then fire at it and inspect the server's `logs/console-*.log` for `target:bot`, `obstruction`, and `open`. Verify cover blocks contact. Do not add damage until contact is reliable.
3. For a moving practice opponent, revisit the experimental controlled-bot change in git commit `44ee01bd2f448c8db8ead2ee31f175813fb47a97`. It was **not installed or live tested** and was restored to the installed source before pausing. Review bot steering, firing, AI flag restoration, and cleanup before using it.
4. Once bot contact is verified, implement server-side beam damage against the bot with a measured tick interval, then health/respawn and a repeatable practice loop. Add scoring and statistics after the combat loop works.
5. Update the [playtest checklist](playtest.md) with outcomes. Keep the Windows build and the local server DLL on the same version when testing.

The local server logs and installation paths are outside this public repository. No credentials or private connection address are stored here.
