# How SamsonAI books a deal

In Schedule I 0.4.9f5, the reply buttons can appear before the host has finished receiving the offer. This happens even in single-player.

[**Patches.cs**](../Patches.cs) connects the game callbacks to [**Deals.cs**](../Assistant/Deals.cs). The decisions you can test without Unity live in [**Rules.cs**](../Assistant/Rules.cs).

## Why the host waits for its own offer

An early build could send a counter, get a rejection and then receive an expiry text from the same customer ten game hours later. The save still contained the original offer. Here’s how that can happen.

1. `Customer.OfferContract` stores a `ContractInfo` and calls `NotifyPlayerOfContract`. Messages can already show the three reply buttons.
2. `SetOfferedContract` sends the offer to observers, including the host. FishNet’s reader creates a **new** `ContractInfo` and installs it on the customer.
3. If the customer rejects a counter between those two writes, the game clears the first object. The second write can put the original offer back.

SamsonAI tracks the request early enough to mute the incoming banner, but waits for step 2 before sending anything. The Harmony prefix on the observer reader captures the previous object. The postfix checks it against the pending request and compares the copy’s customer, conversation, offer minute, location, price, product, quality, quantity and window settings. Only this callback can replace the tracked object.

There’s no unique ID for a pending offer. `Deals.Generated` records the object returned by `TryGenerateContract` for each NPC. `Deals.Offered` claims it once and requires an ordinary single-product request with all three replies available. Loading a save skips generation, so old threads never enter the queue.

## When to answer

Each request gets up to 12 seconds of scaled Unity time on the game thread. Selecting a reply fires `MSGConversation.ResponseChosen` and removes the request before the player’s callback runs. Opening the conversation is safe. A changed offer, an assigned dealer or an expired request stops the assistant.

`Preferences.Quote` applies the markup once to the total, clamps it to the price selector’s maximum and rounds half dollars to even. If the price doesn’t increase, SamsonAI accepts at the original price. Otherwise `Customer.SendCounteroffer` sends the player’s text and lets the game decide.

| Customer response | What SamsonAI waits for |
| --- | --- |
| Accepts the price | The same offer has the quoted total and `IsCounterOffer` set. Only Schedule Deal and Never mind remain. The customer has asked when to meet. |
| Declines | The customer sent `Customer/deal_counteroffer_reject` and the host cleared the offer. Either can happen first. A missing offer alone could mean cancellation. |

The game creates the scheduling buttons a second before it shows the question. Opening Messages can reveal them early. In an open thread, `RenderMessage` must show `Customer/deal_counteroffer_accepted`. In a closed thread, the delayed appearance of the buttons also counts. Pausing after submission leaves an accepted counter for the player to schedule.

## Choosing the time and place

`DealWindowSelector.IsWindowValid` requires more than two hours left. For example, Morning runs from 06:00 to 12:00. At 10:00 it’s too late for today. At exactly noon it’s still unavailable. After noon the game can offer tomorrow morning.

If the preferred time is invalid, **Next available** searches from the current window forward. **Manual review** stops there. Capacity is a separate check. `Deals.Full` counts active player contracts for the same window and expiry date, plus pending counters that reserved that slot. A full window ends the search. SamsonAI checks again after a counter succeeds.

The save stores a location GUID so duplicate names and translations don’t change the destination. [Locations.cs](../Assistant/Locations.cs) checks the registry, active component, stand point and teleport point. If a saved location disappears, the player must choose another one or switch back to **Customer’s Choice**.

## Creating the quest

`Deals.Assign` sets the meeting point and window on the offer, sends the localized reply and plays the acceptance reaction. It calls `Customer.ContractAccepted` directly on the host. The game copies the location into the quest and sends it to clients. A `finally` block restores the original location on the offer.

The success banner waits for an active quest belonging to that customer, with no dealer and the expected product, quantity, payment, location and hours. A mismatch sends the player to check the quest. Retrying could create a second booking.

Bypassing the player’s time selector leaves [On My Terms](https://github.com/sxmxc/OnMyTerms) free to handle the manual location picker. Joining players can still reply to a shared request. The host can’t see a remote player opening the picker, so simultaneous replies can race.

## The phone and its notifications

S1API creates [SamsonApp](../UI/SamsonApp.cs) in portrait mode. The app only animates while visible. [SamsonSave](../Assistant/SamsonSave.cs) writes preferences to `Modded/Saveables/SamsonSave/assistant.json` in each save. Changing scenes clears SamsonAI’s pending work. The game saves the message history.

With **Customer alerts** off, the host changes `notify` on local delivery after FishNet writes the outgoing message. The hooks cover the `SendMessage_Client` observer and direct `MSGConversation.SendMessage` calls with `network=false`. They match the customer, conversation, offer stage and dialogue key. The message stays in history. If the player needs to finish a pending deal, SamsonAI marks the closed thread unread.

[Alerts.cs](../Assistant/Alerts.cs) checks the three SamsonAI switches independently and calls `NotificationsManager.SendNotification` with the app icon and a six-second duration. See [Reading the log](testing.md#reading-the-log) to distinguish a missed reply from a missing banner.

## Building on Windows

Install .NET SDK 10, PowerShell 7 and `just`. Copy [example.build.props](../example.build.props) to `local.build.props` and edit the paths before running setup.

| Property | Local path |
| --- | --- |
| `LocalIl2CppDeploymentPath` | Game folder with MelonLoader’s `net6` and generated `Il2CppAssemblies` directories |
| `LocalMonoDeploymentPath` | Game folder with MelonLoader’s `net35` directory. Both properties can point to the same install if it has both loader directories. |
| `MonoAssembliesPath` | The matching Mono build’s `Schedule I_Data/Managed` directory. Keep these references separate from the generated IL2CPP assemblies. |

Leave `AutomateLocalDeployment` off. Keep the local props and game files out of Git.

```powershell
just setup
just build
```

Setup restores the pinned compiler and prepares editor references. Open `SamsonAI.sln` to work on the shared C# source. `just build` runs `dotnet build ./SamsonAI.csproj -c DualRuntime`. Use `just clean` to clear generated files.

**S1Interop 0.1.0.** The compiler generates event initializers tied to a particular set of IL2CPP wrappers. Other machines can fail with `S1IC040` ([issue #5](https://github.com/ifBars/S1Interop/issues/5)). [SamsonAI.csproj](../SamsonAI.csproj) excludes only `*_EventRepairs.g.g.cs` after lowering. Runtime validation stays enabled. Recheck the generated source and test on a second install when changing the compiler or adding native event subscriptions.

## Packaging and releases

1. Check `just version`. Use `just bump alpha` to advance the current alpha, `just bump minor alpha` to start a new minor series, or `just bump stable` to promote a preview. The [version script](../scripts/version.ps1) also supports major, patch and beta.
2. Add one dated entry to [CHANGELOG.md](../CHANGELOG.md) and update the [download links](../README.md#install).
3. Run `just package`, then `just verify`. Commit both DLLs in `packages/mods` and the two matching ZIPs in `packages`. Remove superseded ZIPs.
4. When ready to publish, run `just release` from a clean branch. It verifies the committed files, creates an annotated `v<VERSION>` tag and pushes the branch and tag together to `origin`. The [release workflow](../.github/workflows/release.yml) checks the draft and publishes both archives. Alpha and beta tags produce prereleases.
