# Technical investigation

[Project overview](../README.md) / [Test checklist](playtest.md)

## Evidence and limits

| Source | What it establishes | What remains open |
| --- | --- | --- |
| [Deadworks](https://github.com/Deadworks-net/deadworks) | Community server framework with C# plugins. Upstream warns that APIs change and currently directs users to build from source. | Can we build and run a compatible private server on the intended host? |
| [Deadworks Trace API](https://docs.deadworks.net/api-reference/tracing/trace/) | Ray queries can report a hit position and fraction. Queries do nothing before physics is ready. | Can we reliably identify the opposing player and match the third-person crosshair? |
| [Modlock](https://github.com/paralin/modlock) | Alternative custom game framework with sandboxed game logic in multiple languages. | Does it expose the input, hit detection and effects needed for this duel? |
| [Aimtrack](https://hyperline.gg/mods/aimtrack) | Existing community mode with moving targets, custom rules and timed challenges. | It does not establish that a continuous beam works or that its assets are reusable. |

## First experiment

Try Deadworks first because it documents line traces. Pin the framework revision and game build in the test record. No host OS or client installation requirements have been confirmed for this project.

1. Start a private test session. Confirm two players can join and a minimal plugin can observe the start and end of a round.
2. Observe press, hold and release without custom damage. Verify ordinary attacks can be suppressed without disabling movement. Check that reconnecting clears held input.
3. Once physics is ready, record the aim point, first obstruction and target identity for each sample. Treat missing physics data as unavailable. A missing result must never award contact.
4. Check both sides of a corner. Deadlock's camera can see around cover while the hero is blocked. Use the crosshair to select the intended point, then check the path from the hero to that point. Solid cover wins.
5. Show a temporary endpoint to both players. Compare it with server records during strafes and dashes. Only add damage after contact is reliable. Base damage on elapsed contact time so display frame rate cannot change the result.

If effects fail, retain the contact logs and test a simpler visual indicator. If input or hit identification fails, record the missing API and evaluate that specific capability in Modlock before switching frameworks.
