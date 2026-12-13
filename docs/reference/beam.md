# Beam comparison

[Reference index](README.md) · [Duel rules](../duel.md)

## Start with the existing game behavior

Bebop's [primary slot](https://github.com/SteamDatabase/GameTracking-Deadlock/blob/f01138fa6ce761352d3e3cc76661d6b9731602ad/game/citadel/pak01_dir/scripts/heroes.vdata#L15742) selects `citadel_weapon_bebop_set`. Its [definition](https://github.com/SteamDatabase/GameTracking-Deadlock/blob/f01138fa6ce761352d3e3cc76661d6b9731602ad/game/citadel/pak01_dir/scripts/abilities.vdata#L33261-L33631) uses `EBulletHandler_Beam` at line 33546. This is the only explicit occurrence of that handler in this abilities file. Other mechanics may inherit behavior or implement it elsewhere.

| Evidence | Consequence for the duel |
| --- | --- |
| Primary data lists cycle time 0.084, clip size 66, range 1259.84 and shooting movement multiplier 0.75. | Measure actual movement, cadence, cutoff and reload behavior. These raw values alone cannot establish continuous contact, speed units or unlimited fire. |
| Lines 33624–33629 bind windup, start, loop, stop and the primary particle. | Record the delay from a tap to the first visible frame and the first damage event. Check sustained fire and rapid reacquisition separately. |
| Signature 4 uses a different definition at line 35658. Lines 35945–35950 include separate local, general and hit effects. | Compare both client views. A local effect can look right while the opponent sees an offset. |

### Candidate resources

| Purpose | Identifier |
| --- | --- |
| Primary beam | `particles/weapon_fx/bebop/bebop_weapon_beam.vpcf` |
| Primary audio sequence | `Bebop.Weapon.WindUp` → `Bebop.Weapon.Start` → `Bebop.Weapon.Laser.Loop` → `Bebop.Weapon.End` |
| Signature beam | `particles/abilities/bebop/bebop_laser_beam.vpcf` |
| Signature local view | `particles/abilities/bebop/bebop_laser_beam_player.vpcf` |
| Signature contact | `particles/abilities/bebop/bebop_laser_beam_damage.vpcf` |

[Sound definitions](https://github.com/SteamDatabase/GameTracking-Deadlock/blob/f01138fa6ce761352d3e3cc76661d6b9731602ad/game/citadel/pak01_dir/soundevents/hero/bebop.vsndevts) provide a second check on event names. Compiled package entries have a trailing _c. Prefer the VData identifier when looking up the resource expected by an API.

## Compare three routes

1. **Native primary.** Record two unmodified players first. If mirrors are unavailable, swap roles. Evaluate whether native fire preserves the movement and immediate response in the rules. Runtime adjustment of those fields remains unverified.
2. **Deadworks line.** [CBeam](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Entities/CBeam.cs#L6-L82) provides Create and SetEndpoints. [NpcDemoPlugin](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/examples/plugins/NpcDemoPlugin/NpcDemoPlugin.cs#L705) demonstrates creation. Reuse one line per firing player. Remove it on release, death, disconnect, round reset and unload. Check visibility in sunlight and shadow. This is a visual diagnostic with no inherent contact scoring.
3. **Particle polish.** Once the line agrees with contact, try a stock effect. Register resources during OnPrecacheResources. Identify control points in the actual effect before attaching anything. Check for a frozen end, duplicate beams, lighting glare and visual tails after release. If the effect obscures the target, keep the simpler line.

### Audio and responsiveness

Use the [sound wrappers](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Sounds/Sounds.cs) to distinguish local feedback from positional audio. Keep the returned GUID for [stopping the loop](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Sounds/SoundEvent.cs#L158-L175). Test one loop per hold and silence after interruption. Avoid replaying a start sound on every frame.

## Modlock is a credible alternative

[Input messages](https://github.com/paralin/modlock/blob/3944cbe98b0928451fc50390d442b73f8d5d1ab0/src/wasm/input.proto) distinguish transitions from held buttons. [Host calls](https://github.com/paralin/modlock/blob/3944cbe98b0928451fc50390d442b73f8d5d1ab0/src/wasm/wasm.proto) include WatchInput, Buttons, BlockPlayerInput, Trace, CreateParticle, Damage, Respawn and RestoreStamina. Test whether observing primary input still works while native actions are blocked.

[TraceResult](https://github.com/paralin/modlock/blob/3944cbe98b0928451fc50390d442b73f8d5d1ab0/src/wasm/combat/combat.proto) explicitly distinguishes hit, miss and unavailable. This is useful for accuracy accounting. Verify that the host supplies a reliable aim origin and direction before migrating. Study the [Arena example](https://github.com/paralin/modlock/tree/3944cbe98b0928451fc50390d442b73f8d5d1ab0/examples/arena) for ready states, practice bots and a separate match module.

**Decision rule** • Test the native baseline and Deadworks line first. Compare Modlock on the same map if input suppression, reliable contact or deployment is the obstacle. No route has passed a live comparison.
