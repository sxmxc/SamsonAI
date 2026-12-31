# Testing SamsonAI

## Reading the log

Enable **Debug Logs** in Mod Manager, or close the game and set `DebugLogs = true` under `[SamsonAI]` in `UserData/MelonPreferences.cfg`. Start the game, load your save and search `MelonLoader/Latest.log` for `[SamsonAI]`.

Look for `Debug logging enabled. Deal hooks installed = True`. Then wait for a **new** customer text. Turning logging on won’t print earlier negotiations.

| Log entry | What to check |
| --- | --- |
| `Save ready` | Check for `Host = True`. The enabled flag reflects the moment the save loaded. Check the phone for the current setting. |
| `Incoming` | Look for `Host received offer` with the same customer ID and `state = Ready`. A timeout in `Synchronizing` means Samson never got a matching copy. |
| `Countering` | Find the next `Delivery for` line. The dialogue key tells you whether the customer accepted or declined. `mute = True` refers to the customer’s pop-up. |
| `Schedule Deal ready` | Check for `Assigning`, then `Assigned`. Only the second confirms the quest details. |
| `Confirmed rejection` | The customer declined and the offer cleared. Check **Rejected counters** if you didn’t get a banner. |
| `Notification disabled` | The corresponding switch is off in **SamsonAI → Notifications**. |
| `Sent … notification` | The game’s notification call returned. Check `HUD active` and note which screen you had open. The log can’t tell whether you saw the banner. |

For a bug report, include the log lines for one customer from `Incoming` through `Finished` if available. Include your Steam branch, mod version, whether you were hosting, and any other mods that answer customer texts.

## In-game checks

Use a copy of a save with an unlocked customer and a product listed for sale. Start in single-player with other auto-accept mods disabled. Leave **Customer alerts** off and the three SamsonAI alerts on. Check the text thread and the quest list as well as the banner.

### Original price

Leave one offer unanswered before enabling SamsonAI. Set markup to 0%, enable the assistant and close the phone. The old offer should stay untouched. The next eligible request should produce one booking at the original total with no counter. Compare the location and hours in the banner and confirmation text. Check the map marker.

### Accepted counter

Set markup to 40%. On a $1,230 offer, expect one $1,722 counter. The game decides whether to accept, so use fresh offers until you see both outcomes.

When the customer asks when to meet, expect a time reply followed by one confirmation and one quest at the new price. Repeat with Messages open. Watching the conversation should work the same way as leaving the phone closed. On a separate offer, tap **Schedule Deal** yourself or pause while waiting for the question. You should keep control of the time.

### Rejection followed by an expiry text

Kyle and Geraldine each offered $385 and declined $539. Later, Kyle sent “Don’t worry about it.” The saved thread showed `deal_request_expired` after `deal_counteroffer_reject`. Geraldine’s original $385 offer was still active after her rejection.

To check for a recurrence, use any fresh counter that the customer declines.

1. Confirm `Host received offer` comes before `Countering` for that customer.
2. Expect one SamsonAI banner with both prices, no customer pop-up and no quest. Open Messages. The rejection should be there with no reply buttons.
3. Save, reload and advance **past ten game hours from the original request**. The rejected offer should stay closed. If another text arrives, check whether it starts a new order or expires the old one.

## Timing and compatibility

| Try this | Expected result |
| --- | --- |
| Pick Morning at 09:59, 10:00, 12:00 and 12:01 on separate offers. | Today’s window works at 09:59. At 10:00 and noon, the fallback applies. At 12:01, Morning can mean tomorrow. Check the quest date. |
| Limit a window to one deal. Let a second order arrive while the first counter is pending. | The pending counter reserves the slot. The second order stays in Messages. Dealer jobs and tomorrow’s bookings don’t count against today. |
| Send two customers to the same point. Then try a save with a missing point. | Both customers route to the selected spot. A missing point requires review. Check a completed delivery for normal payment and a missed one for normal consequences. |
| Toggle each alert separately. Try a rejection, three bookings in a row and a full window. | Each result respects its switch. Customer alerts affect only the customer pop-ups for handled orders. Unrelated texts still arrive normally. |
| Change settings, save, restart and switch empires. Open and close each phone page. | Each empire keeps its own settings. Check long names, duplicate locations, scrolling, Back and whether one tap ever fires twice. |
| Run with On My Terms. Choose a manual location while Samson handles another customer. | Each quest keeps its own meeting point. Samson leaves the manual picker alone. |
| Host a co-op game, then reconnect a joining player. | Only the host can enable automation. Both players see the same quest. Check client notifications and record any double replies if both players act at once. |

Repeat on the alternate Mono branch and on another IL2CPP install with independently generated wrappers. Check startup for `S1IC040` and `Deal integration disabled`.

## Automated checks

Run `just ci` from the repository root to check the committed packages without a game installation. It checks syntax, [deal rules](../scripts/assistant-tests.csx), saved preferences, DLL metadata, embedded resources and ZIP contents. Release tests simulate Git and GitHub locally.

With [local game references](implementation-notes.md#building-on-windows), `just verify` also compares the packages against a fresh build. If you’re checking for stale packages, run it **before** `just package`, which replaces them.
