# What carries over to a live server

Sources reviewed 17 December 2026.

[COPE for Windows](https://cope.run/) describes its launcher as “For demo playback only”. It starts CS2 with `-insecure`, loads a local panel and removes it when playback ends. A Workshop download is not a way to install or launch that executable. Keep clients on their normal settings.

[COPE Arena](https://steamcommunity.com/sharedfiles/filedetails/?id=3856625984) is a separate Workshop map. Its description defines shot speed as “% of your gun's max speed when the bullet is fired”. It describes a live graph, key overlap, bot exercises, duel summaries and four speed bands. HOUNGOUNGAGNE is credited for the video on COPE's website.

## Evidence from the demo implementation

Reviewed kauffinger/cs-demo-ui at [402acd3](https://github.com/kauffinger/cs-demo-ui/tree/402acd3e758743def7d067f136c56549593ae984).

- [Shot detector](https://github.com/kauffinger/cs-demo-ui/blob/402acd3e758743def7d067f136c56549593ae984/plugin/cs2-server-plugin/hud_shots.cpp) tracks demo ticks, pawn, weapon, clip and last-shot time. The server can instead listen for weapon_fire. Event delivery and sampled pawn state may differ from the firing instant.
- [Game shot evaluation](https://github.com/kauffinger/cs-demo-ui/blob/402acd3e758743def7d067f136c56549593ae984/plugin/cs2-server-plugin/hud_game_shot.cpp) accounts for mode, movement and airborne inaccuracy, and recovery including landing. [Live shot sources](https://github.com/kauffinger/cs-demo-ui/blob/402acd3e758743def7d067f136c56549593ae984/plugin/cs2-server-plugin/hud_live_shot.cpp) distinguish live, file and extra data. A server velocity sample cannot reproduce every verdict.
- [COPE validation](https://cope.run/validation/) reports 217,102 ticks across 15 demos for the cited builds. Those results belong to COPE alone. Its findings on shot alignment, switches, scoping and crouching inform this project's test cases.

## AimFun decisions

Use [CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp) alongside AimFun's existing K4 installation. The live graph uses a custom_hud_layout entity with per-player classes and dialog variables. The server samples at tick rate and updates every two ticks. Panorama scrolls a strip containing two copies of 48 reusable segments at 320 pixels per second assuming 64 ticks/s. Heights are rounded to 2% increments and clipped to 100%. Verdicts use unrounded speed. Validate animation continuity, packet cost and timing on real clients. See [CS2UIKit](https://github.com/nvmxre/cs2-ui-kit) and [MultiAddonManager](https://github.com/Source2ZE/MultiAddonManager).

Compute 100 × sqrt(vx² + vy²) / weapon mode max speed. Use the ground flag to override the bands. At 64 ticks/s each sample spans about 15.6 ms. Treat timing as approximate. A later slowdown can be unrelated to the shot. Verify alternate weapon names because the event filter skips mismatches. Scope changes around firing can also change the sampled limit.

For validation, capture HUD video alongside the demo. Match each isolated shot by round, shooter, weapon and shot order. Compare speed percentage, ground state, band and time to threshold. Log tick differences separately from recovery disagreements. Use offline playback only if comfortable with the launcher's warnings. Never require players to run COPE to join.
