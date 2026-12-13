# Technical investigation

[Project overview](../README.md) / [Test checklist](playtest.md)

See the [expanded beam comparison](reference/beam.md) for native Bebop behavior, the Deadworks CBeam API and Modlock trace results. The [reference index](reference/README.md) links the source catalogs.

## Evidence and limits

| Source | What it establishes | What remains open |
| --- | --- | --- |
| [Deadworks](https://github.com/Deadworks-net/deadworks) | Community server framework with C# plugins. APIs may change between revisions. | Can we build and run a compatible private server on the intended host? |
| [Deadworks Trace API](https://docs.deadworks.net/api-reference/tracing/trace/) | Ray queries can report a hit position and fraction. Queries do nothing before physics is ready. | Can we reliably identify the opposing player and match the third-person crosshair? |
| [Modlock](https://github.com/paralin/modlock) | Alternative custom game framework with sandboxed game logic in multiple languages. | Can its documented input, trace and particle calls keep aim aligned under real network conditions? |
| [Aimtrack](https://hyperline.gg/mods/aimtrack) | Existing community mode with moving targets, custom rules and timed challenges. | It does not establish that a continuous beam works or that its assets are reusable. |

## Deadworks source review

**Decision** • Proceed with a private, observation-only plugin first. The source exposes the pieces needed to test contact. It does not establish that the beam will line up on two clients.

Reviewed [Deadworks 6e2f74bf](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/README.md). All links below use that revision. No server or client was run.

| Question | Verified in source | First live check |
| --- | --- | --- |
| Can we read held input? | [ProcessUsercmdsEvent](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Events/ProcessUsercmdsEvent.cs) supplies a list of commands, player slot and pause state. The [base command](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/protos/usercmd.proto) defines button states and view angles. | Log press, hold and release through a dash. A batch of commands must not multiply elapsed contact time. |
| Where is the crosshair pointing? | The [camera position](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/protos/citadel_usercmd.proto) is optional. The camera angle field is deprecated. [EyePosition](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Entities/CCitadelPlayerPawn.cs#L60-L77) uses the pawn's position and view offset. | Compare camera and pawn origins against a fixed landmark at near and far distances. Check both shoulders near cover. Record missing fields separately. |
| What did the ray hit? | [TraceResult](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Trace/TraceResult.cs) retains the underlying [CGameTrace](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Trace/CGameTrace.cs#L29-L44). DidHit includes starting inside solid geometry. HitEntity can be null. | Count only a confirmed match to the current opposing pawn. Reject starts inside solid geometry and unresolved hits. Repeat after respawn. |
| Can we show a beam? | [CParticleSystem](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Entities/CParticleSystem.cs#L20-L101) supports attachment, entity control points and cleanup. | Test one existing effect with a moving endpoint. Verify both players see it stop on release and disconnect. Smooth replication remains unproven. |
| Can we manage duel state? | [Plugin callbacks](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/DeadworksPluginBase.cs) include simulation frames, damage, disconnect and unload. [CBaseEntity](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Entities/CBaseEntity.cs#L511-L528) exposes damage methods. | Verify cleanup on slot reuse and pause. Later, confirm one damage source and correct score attribution. |

### Prevent false misses

[Trace.Ray](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Trace/TraceSystem.cs#L72-L90) returns DidHit false and fraction 1 when physics is unavailable. Its [readiness check](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/managed/DeadworksManaged.Api/Trace/TraceSystem.cs#L7-L14) is private. A single empty result cannot establish a miss.

Before scoring, trace a fixed path through a known solid wall and verify the expected hit location. Repeat after map changes and periodically during testing. If the check fails, suspend scoring, flag the interval since the last good check as uncertain and exclude it from accuracy. Resume after a successful check. This detects outages only at sample times.

### Linux host candidate

The [Linux hosting instructions](https://github.com/Deadworks-net/deadworks/blob/6e2f74bffbaa8d570fbeaf2a868b85ece347bb6f/README.md#L82-L103) describe the Windows server under Wine with Docker Compose, approximately 40 GB of disk and a Steam account with Deadlock access for downloading game files. The README introduction says to build from source while the Docker section references a release. Verify the actual image and release before relying on that route. Keep credentials out of this repository.

## First experiment

Try Deadworks first because it documents line traces. Pin the framework revision and game build in the test record. The hosting path below still needs a live test.

1. Start a private test session. Confirm two players can join and a minimal plugin can observe the start and end of a round.
2. Observe press, hold and release without custom damage. Verify ordinary attacks can be suppressed without disabling movement. Check that reconnecting clears held input.
3. Once physics is ready, record the aim point, first obstruction and target identity for each sample. Treat missing physics data as unavailable. A missing result must never award contact.
4. Check both sides of a corner. Deadlock's camera can see around cover while the hero is blocked. Use the crosshair to select the intended point, then check the path from the hero to that point. Solid cover wins.
5. Show a temporary endpoint to both players. Compare it with server records during strafes and dashes. Only add damage after contact is reliable. Base damage on elapsed contact time so display frame rate cannot change the result.

If effects fail, retain the contact logs and test a simpler visual indicator. If input or hit identification fails, record the missing API and evaluate that specific capability in Modlock before switching frameworks.
