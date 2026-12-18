# Strafe Coach

Strafe Coach shows CS2 players how fast they were moving when they fired. It runs on community servers with CounterStrikeSharp and a Panorama HUD. Independent project, unaffiliated with COPE, its creators or Valve.

## Try it on AimFun

**[Join NVM.DK AimFun via Steam](https://ptxdk.github.io/cs2-strafe-coach/)** · [Download the Strafe Coach HUD on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3857899665)

No manual plugin installation is needed. Open the join page, select **Join NVM.DK AimFun via Steam**, and accept any in-game Workshop download prompts. The server requests the HUD and the current map automatically.

Alternatively, paste this command into the CS2 developer console.

```text
connect 51.195.47.61:31015
```

You can also paste this Steam URL into your browser address bar.

`steam://connect/51.195.47.61:31015`

Type `!cope live` in chat to see your movement graph. By default, highlights appear after each round.

**Server operators** can [download Alpha 10](https://github.com/PtxDK/cs2-strafe-coach/releases/tag/v0.1.0-alpha.10) and follow the [installation steps](#server-setup).

## Chat controls

Players receive private chat instructions on join. The selection lasts until disconnect, map change or plugin reload.

| Command | During play | Round end |
|---|---|---|
| `!cope recap` (default) | Hidden | Show qualifying highlights |
| `!cope live` | Scroll with a firearm or knife | Pause for highlights, otherwise hold the visible trace |
| `!cope off` | Hidden | Hidden |
| `!cope` | Toggle off or restore your last mode | |
| `!cope help` | Print commands and current mode | Unchanged |

AimFun also accepts `!coach` with the same options. Other servers can opt in below.

Each review selects up to two shots separated by at least 1.5 seconds. Grounded shots at 26–42% qualify, as do shots within 0.75 seconds of dealing or receiving enemy damage. Shots meeting both criteria rank first. Missed exchanges without damage only qualify by speed. Each snapshot contains up to 48 samples, with the earliest speed extended to fill short clips. Highlights share the round restart delay plus all but the last second of freeze time. With AimFun's 3 s delay and 3 s freeze, one card lasts 5 s or two last 2.5 s each. Live scrolling resumes and recap-only mode hides at the one-second mark. A freeze of one second or less adds no time. No qualifying shots means no recap card.

The Review class accepts samples, shots and damage independently of round events. For Deathmatch, call Finish at death and Reset at respawn and adapt the enemy check for free-for-all. Only the round-based adapter is deployed.

## Match results

The bottom graph disappears at match end. Up to six distinct personal highlights fill three rows, alternating left and right by rank. Each shows the selected shot, a 34% guide and its movement history. Grounded shots at 30-34% rank first, with enemy exchanges favored within that group. Only the best two candidates from each round enter the ranking. Turning the coach off, disconnecting or changing maps clears saved highlights.

## Reading the graph
Time flows right to left. The horizontal green 34% guide stays fixed. Your speed trace rises above it while you run and falls below as you brake. Both the trace and speed readout sample at 32 Hz on a 64-tick server. Follow the cyan trace down to the green 30–34% band and fire while still moving. White dots indicate grounded shots at or below 34%, red dots indicate faster or airborne shots. The last shot and estimated time to slow down appear above the graph. Use `!cope` to hide or restore the display. Data stays in memory.

| Display | Meaning |
|---|---|
| STILL | Below 3% |
| MOVING | 3% to below 30% |
| EDGE | 30% through 34% |
| FAST | Above 34% |
| AIR | Ground flag absent |

Classification uses unrounded values. A fast shot can show estimated milliseconds until the first observed grounded sample at or below 34% within half a second. A new shot replaces the pending one. This measures movement only. Recoil, landing recovery, spread and hit probability are outside its scope.

## Server setup

1. Install Metamod, [CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp) compatible with API 1.0.374 and [MultiAddonManager](https://github.com/Source2ZE/MultiAddonManager). AimFun uses MultiAddonManager 1.7.5.
2. With the server stopped, extract the release ZIP into `game/csgo/`. Verify the DLL is at `addons/counterstrikesharp/plugins/StrafeCoach/StrafeCoach.dll`. Keep only one version installed.
3. Add `3857899665` to `mm_client_extra_addons` in `cfg/multiaddonmanager/multiaddonmanager.cfg`. Preserve existing IDs in the comma-separated list. For an empty list use `mm_client_extra_addons "3857899665"`.
4. Start the server and check `css_plugins list` and `mm_client_extra_addons`. Reconnect to load the HUD. If Steam reports a locked Workshop file after an update, exit CS2 before retrying.

To roll back, stop the server, remove just the StrafeCoach folder and that Workshop ID, then restart.

### Upgrading and enabling the optional alias

When upgrading from Alpha 9, stop the server and move the old `StrafeCoachBest` folder outside the plugins directory before installing the new ZIP.

CounterStrikeSharp creates `game/csgo/addons/counterstrikesharp/configs/plugins/StrafeCoach/StrafeCoach.json` on first load. Set `"EnableCoachAlias": true` there and restart the server to accept `!coach` alongside `!cope`. The default is `false`, which leaves `!coach` free for competitive coaching plugins. Both names share one player setting.

### Build from source

Use the .NET 10 SDK. Copy the resulting DLL from `bin/Release/net10.0/` to the same plugin folder.

```sh
dotnet build -c Release
dotnet run --project tests -c Release
```

The published Workshop item already contains the HUD. To modify it, regenerate the sources with `python hud.py`, compile the XML and CSS using CS2 Workshop Tools under `panorama/layout/custom_game` and `panorama/styles/custom_game` respectively, and package the compiled resources in your own Workshop addon. Substitute its ID in step 3.

## Alpha testing

Alpha 10 is loaded on AimFun. The anonymous Workshop download matched the uploaded file and all 77 local checks passed. Live movement and round recaps were observed in earlier builds. The six map-end cards still need visual confirmation. Other checks for server operators follow.

- Join a normal AimFun map from two stock clients. Confirm only the expected Workshop content is requested. Confirm recap is hidden during play, switch to live and check round-end highlights. Hide it on one client. Check privacy, readability, toggle and K4/menu interference.
- Record a demo. Check an AK at rest, running, braking, jumping and landing. Test scoped and unscoped AWP, M4A1-S, USP-S, bursts, sprays and switching. Check each single shot registers once. Verify the knife shows movement without counting swings. Grenades must not count.
- Compare at least 20 isolated shots against demo playback using the method in [research notes](RESEARCH.md). Record disagreements and investigate missing events or systematic offsets.
- Test death, respawn, slot reuse, map transition and unload. Check server frame time and logs under representative load with coaching enabled and disabled.
- Record the server and API versions with any reported issue.

## Credit

Inspired by [COPE Arena](https://steamcommunity.com/sharedfiles/filedetails/?id=3856625984) and [COPE](https://cope.run/) by [kauffinger](https://github.com/kauffinger), featured by HOUNGOUNGAGNE. The COPE site credits AkiVer's CS Demo Manager plugin. See [sources and design](RESEARCH.md). No upstream code, artwork or map assets bundled.
