# Playtest checklist

[Project overview](../README.md) / [Duel rules](duel.md)

**One-player smoke test completed on 2026-12-13:** the cyan beam appeared and a wall trace reported `obstruction` after the collision filter fix. The two-player contact and cover cases below remain untested. Copy the record below for each session. Mark each case pass, fail, blocked or untested. Keep the evidence with the result.

## A · Contact prototype

- [ ] Both players join a private session. A held input produces one continuous contact stream without ordinary attack damage.
- [ ] Confirm a known wall hit before scoring. Simulate a failed wall check and verify that scoring pauses, uncertain samples stay out of accuracy and a successful recheck allows scoring to resume.
- [ ] Aim at open space, a stationary opponent and a wall. The reported result distinguishes all three.
- [ ] Repeat corner peeks from both sides. A visible opponent behind solid cover takes no damage once the path is blocked.
- [ ] Dash across the beam and behind cover ten times per player. Compare recordings from both clients with server timestamps. Record any visible mismatch and its duration.
- [ ] Release, disconnect and reset while firing. Each stops contact by the next server update after the event is processed.

Advance when all cases pass and both players can tell when contact starts and stops. Investigate unexplained disagreements before tuning damage.

## B · Playable duel

- [ ] Equal contact durations yield equal damage within one server update at two different client frame rates.
- [ ] Verify range cutoff, equal health, movement and disabled damage sources. Head and body contact deal equal damage.
- [ ] Verify a normal point, a simultaneous elimination and an interrupted round. Check spawn swaps and full resets.
- [ ] Play to 20. The score freezes, the winner is shown and a rematch starts at 0–0.
- [ ] Compare reported accuracy against recorded contact and firing totals. Check the zero-fire case.

## Session record

| Field | Entry |
| --- | --- |
| Date and tester aliases | |
| Game build, framework revision and plugin commit | |
| Host OS, map and location | |
| Client frame rates and ping | |
| Rules and tuning values | |
| Case and result | |
| Expected and observed behavior | |
| Log or recording with timestamps | |
| Next decision | |

Remove private server addresses, credentials and personal identifiers before sharing evidence.
