# SamsonAI

![SamsonAI — Your deals. On autopilot. A glowing phone beside the basketball court at night.](media/banners/samsonai-nexus-late-night.png)

*Artificial intelligence. Questionable employment.*

SamsonAI answers customer texts in Schedule I. Pick a meeting spot, set your hours and decide how much extra to ask for. Samson can book the deal while your phone is closed.

**Samson doesn’t check your inventory.** You can end up promising stock you don’t have. You still have to pack the order and make the delivery.

## Install

This alpha targets **Schedule I 0.4.9f5**. Back up your save first.

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) (0.7.5) and [S1API.Forked 3.3.0](https://github.com/ifBars/S1API/releases/tag/v3.3.0). Extract the whole S1API archive beside `Schedule I.exe`. IL2CPP needs `S1Interop.Runtime.dll` from `UserLibs`.
2. If you’re updating, remove the old SamsonAI DLL from `Mods`.
3. Download **one** ZIP for your Steam branch and extract it beside `Schedule I.exe`.

| Steam branch | Download |
| --- | --- |
| Default (IL2CPP) | [SamsonAI-1.0.0-alpha.1-Il2cpp.zip](packages/SamsonAI-1.0.0-alpha.1-Il2cpp.zip) |
| Alternate (Mono) | [SamsonAI-1.0.0-alpha.1-Mono.zip](packages/SamsonAI-1.0.0-alpha.1-Mono.zip) |

To uninstall, close the game and remove the SamsonAI DLL from `Mods`. Deals you’ve already booked stay on your schedule.

## Your first deal

Open **SamsonAI** on the in-game phone. Each save starts paused. With the defaults, Samson accepts the customer’s price, keeps their meeting spot and tries to book **Night**.

To book up to three deliveries at the basketball court after midnight, use these settings.

| Setting | Choose |
| --- | --- |
| Meeting location | Basketball court |
| Preferred time | Late Night (midnight to 6 AM) |
| Maximum deals per window | 3, on the Preferred time screen |
| If unavailable | Manual review, so you can answer if Samson can’t book Late Night |

If you’re flexible about timing, **Next available** checks the current window first, then moves forward. Once you hit your limit for a window, Samson leaves further requests for that slot in Messages.

Tap **Enable assistant** when you’re ready. Samson only answers new requests. You can watch in Messages or tap a reply to take over.

## Counteroffers

**Preferred markup** applies to the whole order. At 40%, Samson counters a $385 offer with $539. If the customer agrees, Samson answers the follow-up asking when to meet. **If they decline, you lose the offer.** Pausing won’t recall a counter that’s already gone out.

Leave markup at 0% to skip bargaining.

## Notifications

By default, Samson tells you when a deal is booked, a customer declines or you need to step in. The customer’s texts stay in Messages. Turn on **Notifications → Customer alerts** if you also want their pop-ups.

## Compatibility

Samson works in single-player and for the co-op host. Other players can still reply to the same customer, so let your crew know who’s answering. You can use [On My Terms](https://github.com/sxmxc/OnMyTerms) for manual deals. Turn off other mods that automatically answer offers.

Samson leaves dealer orders, requests with a fixed location and special requests alone. Automation stays off during the tutorial.

[Troubleshooting](docs/testing.md#reading-the-log) · [Build from source](docs/implementation-notes.md#building-on-windows) · [Packaging and releases](docs/implementation-notes.md#packaging-and-releases) · [Changelog](CHANGELOG.md)
