# SamsonAI

*Artificial intelligence. Questionable employment.*

SamsonAI handles new customer texts in Schedule I. Choose where and when to meet, set a markup, then let the assistant handle the paperwork while you play. It runs locally, even with your phone closed.

**SamsonAI can book deals you don't have stock for.** You still produce, package, travel and deliver. Missed deals have the usual consequences.

## Install

This alpha targets Schedule I 0.4.9f5. Back up your save before testing.

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) (0.7.5 reference).
2. Extract the full [S1API.Forked 3.3.0 release](https://github.com/ifBars/S1API/releases/tag/v3.3.0) beside Schedule I.exe. Keep its Plugins and UserLibs, including S1Interop.Runtime.dll for IL2CPP.
3. Extract **one** SamsonAI archive beside Schedule I.exe. The DLL goes in Mods.

| Steam branch | Archive |
| --- | --- |
| Default · IL2CPP | [SamsonAI-1.0.0-alpha.1-Il2cpp.zip](packages/SamsonAI-1.0.0-alpha.1-Il2cpp.zip) |
| Alternate · Mono | [SamsonAI-1.0.0-alpha.1-Mono.zip](packages/SamsonAI-1.0.0-alpha.1-Mono.zip) |

To update, remove the previous SamsonAI DLL before installing the new one. To uninstall, remove that DLL with the game closed. Existing deals remain native quests. Other mods may still need S1API.

## Set up your assistant

Open **SamsonAI** on your phone. Each save starts paused. Changes take effect immediately and persist with the game save.

- **Meeting location** defaults to Customer's Choice. Pick a registered point to send multiple customers there. Use the wheel or page buttons to browse. A missing point leaves the request for manual review.
- **Preferred time** defaults to Night. The game decides whether your choice is available, including next-day windows. Next available starts with the current window and cycles forward. Manual review leaves the request in Messages. The optional limit counts outstanding player deals for that window and day. A full window leaves the offer pending.
- **Preferred markup** ranges from 0 to 100% in five-point steps. At zero, accept the original total. At 15%, a $240 offer becomes a single $276 counteroffer for the same goods. The game can decline and **remove the offer**. SamsonAI never retries a rejection.
- **Notifications** lets you switch scheduled deals, rejections and attention alerts independently. Scheduled alerts show the customer, payment, location and time. By default, only SamsonAI alerts you about the orders it handles. Their texts stay in Messages. Turn on **Customer alerts** to hear from both. Other conversations keep their usual notifications.

Tap **Enable assistant** when ready. Old messages stay yours. You can watch a negotiation in Messages. Selecting a reply hands the request back to you. Pausing stops further actions, but a counter already sent can still be rejected or need manual scheduling.

## Compatibility

Designed for single-player and the multiplayer host. Joining clients schedule manually. In co-op, avoid answering the same shared request at the same time. [On My Terms](https://github.com/sxmxc/OnMyTerms) is optional for manual deals. Disable competing auto-accept mods. Tutorial, forced-location, dealer and special product requests are outside the automation path.

This build has undergone static inspection and local automated checks. Live gameplay, phone layout, co-op and other machines still need [playtesting](docs/testing.md).

## Development

Use .NET SDK 10, PowerShell 7, just and a local MelonLoader setup. VS Code with C# Dev Kit can open SamsonAI.sln. Copy example.build.props to ignored local.build.props. Set the loader roots and point MonoAssembliesPath at matching independent Managed references. Both roots can use one IL2CPP installation with net35 and net6 present. Keep deployment disabled.

| Command | Purpose |
| --- | --- |
| `just` / `just setup` | List tasks / restore the pinned local compiler and prepare editor references |
| `just build` / `just clean` | Build both runtimes / clean generated build files |
| `just version` / `just bump minor alpha` | Read VERSION / start the next minor alpha |
| `just package` | Rebuild, stage both DLLs and write the two distribution ZIPs |
| `just verify` | Compare existing packages to a fresh build and run tests |
| `just ci` | Validate existing artifacts and run tests without the game or S1Interop compiler |
| `just release` | Verify a clean committed version, tag HEAD and atomically push branch and tag to origin |

The production command is `dotnet build .\SamsonAI.csproj -c DualRuntime`. For diagnostics, set `DebugLogs = true` under `[SamsonAI]` in `UserData/MelonPreferences.cfg` with the game closed, or enable it in Mod Manager. Look for `Debug logging enabled` in `MelonLoader/Latest.log`. A new deal should log the incoming request, host receipt, decision and notification. Older threads are never replayed. See [implementation notes](docs/implementation-notes.md).

Use `just bump` with major, minor or patch, optionally followed by alpha or beta. Use alpha or beta alone to advance a preview, or stable to promote it. Add a dated [changelog](CHANGELOG.md) entry, refresh and verify packages, then include the two DLLs and matching ZIPs in the release commit. Only run the release command when authorized. The [tag workflow](.github/workflows/release.yml) validates the committed distributions and publishes a checked draft. Alpha and beta are prereleases.
