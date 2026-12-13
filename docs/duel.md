# Lightning Arena · Duel rules

[Project overview](../README.md) / Proposed playtest defaults

The goal is to make every second of contact count. A player who loses the opponent during a dash should be able to recover immediately by finding them again.

## One round

1. Two players spawn at opposite ends of an existing open area with a solid piece of cover. Use the same hero for both if supported. Otherwise verify equivalent movement, hitboxes and health before comparing scores.
2. A short countdown gives both players time to orient. Neither can score until the start signal.
3. Hold primary fire to project a continuous, finite-range beam. Contact applies damage immediately. Losing contact stops damage. No reload, headshot bonus, lingering damage or automatic target lock.
4. Keep native dashes, slides, jumps and wall jumps. Disable abilities, melee damage, items, lane interference and progression. Begin with normal stamina recovery and no knockback so the first test isolates tracking.
5. An elimination earns one point. Reset both players to full health and stamina, clear active beams and swap ends. Repeat until one player reaches 20. A simultaneous elimination replays the round without a point.
6. Freeze scoring at match end. A rematch clears all scores and statistics. If a player disconnects mid-round, cancel that round and wait for two ready players.

## What to measure

| Statistic | Definition |
| --- | --- |
| Tracking accuracy | Time on target divided by time firing during live play. Count firing into cover as a miss. Show a dash if the player never fired. |
| Best streak | Longest continuous contact. A miss, release or round end breaks the streak. |
| Damage dealt | Health actually removed, excluding excess damage on elimination. |

For example, 3 seconds of contact during 8 seconds of firing gives **37.5%** accuracy. Combine time totals across rounds before calculating match accuracy.

## Tuning order

Choose range and damage after measuring the test space and uninterrupted contact time. Then try faster stamina recovery and mild knockback separately. Check whether players can still change direction and regain contact. Save team modes, bots and custom maps for later.
