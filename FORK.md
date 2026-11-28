# Casualties: Together 5.5.5fix4 (unofficial fork build)

An unofficial build of [creaturefeaturelarry/casualties-together](https://github.com/creaturefeaturelarry/casualties-together),
based on upstream `main` after v5.5.5 (`a2cc958`). It is not an official release.

**Everyone in a lobby needs this same `CasualtiesMP.dll`.** The lobby browser only shows lobbies with the
exact same version tag (`5.5.5fix4`), so official 5.5.5 and other fix builds can't see each other.

## What's in it

**New in fix4**
- Forest boss (Elder Thornback): clients never got the defeat reward (TOPOFTHEFOODCHAIN achievement, defeat
  music, mood and caffeine). The game checks the boss's health when it is removed, and the host removed it in
  the same frame it died, before clients got its dead health. The host now tells clients where the boss died,
  and every player within range gets the reward.
- The host also missed the reward when the killing blow left the boss between 0 and 0.5 health (it still dies).
- The achievement check no longer depends on which player's action the mod handled last.

**From fix3**
- MP3 player: when a client played a song, the host could play a different one. The song list comes from the
  host's `custommusic` folder. With the QoL Unknown mod installed, the host's list was reordered (custom songs
  moved to the top) after it had already been sent to clients, so every pick was off by the number of custom
  songs. The host now sends the list after that reorder.
  - Clients don't need the song files, only the host does.
  - A host with its game volume at 0 still streams silence; that hasn't changed.

**From fix2**, on top of upstream `main`:

**Host performance**
- New setting: Settings > Multiplayer > Host Performance > Host Sim Radius (9x9 default, 5x5 recommended, 3x3).
  Only the host's value matters, and it is saved as soon as you change it. At 3x3, enemies more than about one
  chunk from every player are not synced, so a client shooting them from far away only hits on their own screen.
- `FindTheBug=false` now really turns off the 5.5.5 debug probes. Default is off.
- ItemTick / HeldSeat / BodyCache hooks were applied twice; now once.

**Network**
- Clients sent their movement packet every rendered frame; now 10-28 per second as intended.
- Item condition is sent in steps instead of every frame; duplicate health updates are merged; settled
  corpses/ragdolls update once per second; unused spider timers are no longer sent.

**Combat**
- A client's gunshot on an enemy (guards, turrets, ceiling turrets, cryo drone, spiders, crystal enemies,
  bloodsuckers, animals, traders) is reported to the host, which applies the damage once, so kills show for everyone.
- Cryo drone: client bullets no longer pass through it (upstream issue #88).
- Guards shot dead by players count as killed by a player (escape ending flag), like in single player.

**Medical**
- Fixed a prosthetic that is almost broken (health between 0 and 0.39) breaking over and over on clients:
  repeated break sound, stump bleeding that bandages can't stop, the item in that hand dropping. It also
  survived rejoining. Cause: limb health was rounded down when sent to clients.

**Bundled upstream PRs** (credited to their authors)
- [#68](https://github.com/creaturefeaturelarry/casualties-together/pull/68) by LunaroakF: multiplayer worldgen,
  vine, and host melee damage multiplier sync (applied as one commit; its branch has unrelated history).
- [#89](https://github.com/creaturefeaturelarry/casualties-together/pull/89) by Plazehorta: zh-TW translation update.

## Install

1. Close the game.
2. Back up `BepInEx\plugins\Together\CasualtiesMP.dll`, then replace it with the one from the release.
   Leave the other files in `plugins\Together` as they are.
3. Check: `BepInEx\LogOutput.log` says `Plugin CasualtiesMP version 5.5.5fix4 is loaded!`.

To uninstall, put the official DLL back. The mod's auto-updater will also replace this build once an official
release newer than 5.5.5 comes out.

## Tested

Host + client on one PC (two copies, `--mp-nosteam`, 127.0.0.1):
- Startup: same Harmony patches as official 5.5.5 minus the removed duplicates; no new errors.
- Sandbox: client shots destroyed a ceiling turret and a turret on the host; guard hits were forwarded.
- Prosthetic: 108 client-side breaks in 50 s before the fix, 0 after; at 0 health it still breaks once on both screens.
- MP3 player (with QoL Unknown and one custom song on the host): before the fix the client picked the custom
  song and the host played a built-in track; after it, the host played the picked song and the client played
  the stream for the whole song, including while the host was out of hearing range.
- Forest boss (debug build with logging, headless host + client in the sandbox, boss killed from the console):
  before the fix the client's copy was removed at full health and never reached the achievement check;
  after it, host and client both reached it and passed, also for a kill that left 0.3 health. The Steam
  pop-up itself can't show in the test copy, and a kill by a client's bullet wasn't tested.

Not tested yet: Host Sim Radius FPS gains, long-range client shots, the movement rate change in a real session,
bundled PR #68 in play, the MP3 fix over Steam. The laser drone result was inconclusive.

## Build

Needs the game's own DLLs (point `GameDir` at your install in a local `CasualtiesTogether.Local.props`) and
`libs/dlls/CUCoreLib/CUCoreLib.dll`. Then:

```
dotnet build ScavPrototypeMP/CasualtiesTogether.csproj -c ReleaseFullgame -p:FullModVersion=5.5.5fix4
```

Without `-p:FullModVersion` a public-source build is labelled `5.5.5fork<id>`.
