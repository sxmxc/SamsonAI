# How SamsonAI handles an order

These findings come from local 0.4.9f5 Mono method bodies and FishNet RPC implementations, IL2CPP wrapper signatures, serialized UI objects and both S1API.Forked 3.3.0 builds. They describe static evidence. See [playtests](testing.md) for behavior that needs the running game.

## From a customer text to an actionable offer

1. On the server, `Customer.OnMinPass()` can call `TryGenerateContract(Dealer)`. The ordinary player branch passes a null dealer, picks one listed product, includes its quality and quantity, and rounds the **total** float payment to a multiple of five. Region and occupancy guide the initial meeting point. Native ForceDealOffer can generate the same ordinary shape. Dealer orders go to OfferContractToDealer. In-person RequestProduct and instant deals have separate flows.
2. `Customer.OfferContract(ContractInfo)` records OfferedContractInfo and OfferedContractTime, sends the NPC request through NotifyPlayerOfContract, shows the accept, counter and reject responses, then replicates the offer with SetOfferedContract. MSGConversation.ShowResponses creates the buttons and invokes onResponsesShown. Customer.SetUpResponseCallbacks associates native response labels with handlers.
3. [Patches](../Patches.cs) pair the generated object with the offer postfix. There is no pending contract GUID. [Deals](../Assistant/Deals.cs) consumes one generation per NPC ID, checks the exact offer and conversation, native offer minute, unchanged original location, product, quantity, total, window shape and response labels. S1Interop lowers reference comparisons on game objects to native identity. The extra generation check excludes arbitrary calls to OfferContract with fabricated data. A mod invoking the same native generator can still look ordinary.
4. The load baseline is empty by construction. Customer.Load restores the pending object and response callbacks directly. No generation or OfferContract event is replayed. The assistant starts listening for work only after load completion and while enabled. Scene changes clear pending work. Enabling never enumerates the inbox.
5. An already visible conversation or opening that conversation via MSGConversation.SetOpen(true) gives the player control. The vanilla callbacks open DealWindowSelector or CounterofferInterface. Rejection clears the offer. Assignment, replacement, changed terms and ExpireOffer invalidate work. Customer.UpdateOfferExpiry checks the server minute against the recorded minute plus 600, expiring strictly after that point. Each request runs a bounded main-thread coroutine, yielding out of the original callback and waiting for native readiness for at most 12 scaled seconds. No background thread, customer scan or retry loop issues game actions.

## Negotiation

`CounterOfferClicked()` passes the first product, quantity and total to the phone. `CounterofferInterface.Send()` reads PriceSelector.SelectedAmount. AmountSelector.SetAmount clamps to its instance range then rounds to the nearest whole dollar with ties to even. The inspected selector serialized 0 and 1,000,000. The unused 1 and 9,999 price constants on the interface do not drive Send. Quantity is limited by the actual MaxQuantity (999 in this prefab).

[Rules](../Assistant/Rules.cs) applies the configured 0–100% once to the original total. It checks the live limits and keeps the original price if the increment disappears after rounding or clamping. Invalid prices or unsupported counter quantities require review. No budget or random state changes.

- The two protected methods SendCounteroffer and PlayContractAcceptedReaction stay protected during Mono compilation. Harmony resolves each exact signature once. A missing method prevents automation from starting.
- `Customer.SendCounteroffer(ProductDefinition, int, float)` sends the real localized player text, clears local options and calls ProcessCounterOfferServerSide through a non-owner server RPC. The RPC body resolves the product and evaluates the offer once. `EvaluateCounteroffer(ProductDefinition, int, float)` uses spending, enjoyment, relative per-unit value, quantity, relationship, addiction and native randomness. Its postfix observes the boolean only for the matching outstanding submission.
- A yes awards native XP, updates the pending terms, marks IsCounterOffer and shows schedule and cancel responses with a one-second delay. The UI builds these responses before making them visible. The assistant checks the response container's own active flag even when the phone is hidden. It rechecks time, location and capacity before scheduling.
- A no queues the native rejection after 0.8 seconds, clears responses and drops the host offer. SamsonAI checks the null pending object after a negative evaluation before reporting the actual counter and original total. It never resurrects the offer. Pausing after submission allows the result to arrive and leaves any accepted request for manual scheduling.

## Time, capacity and travel

The assistant calls the existing `DealWindowSelector.IsWindowValid(EDealWindow)`. Its ordinary rule uses DailyMinSum and the end from DealWindowInfo. It adds one day only when the clock has passed the end and requires **more than 120 minutes** remaining. At the exact end the window is invalid. After that instant it can become eligible for the next day. The game clock increments ElapsedDays at midnight.

| EDealWindow | Native start–end | Last two hours unavailable |
| --- | --- | --- |
| Morning | 06:00–12:00 | From 10:00 through 12:00 |
| Afternoon | 12:00–18:00 | From 16:00 through 18:00 |
| Night | 18:00–24:00 | From 22:00 until midnight |
| LateNight | 00:00–06:00 | From 04:00 through 06:00 |

Use the preferred window if valid. Otherwise Manual review leaves the request alone. Next available starts at DealWindowInfo.GetWindow(CurrentTime) and cycles through four windows as the selector does. No separate customer decision exists. QuestManager uses the end time and advances the expiry day if CurrentTime exceeds it. The optional cap matches active expiring Contract.Contracts with no dealer, the same start and end, and the same absolute expiry minute. Pending counters reserve that minute. The final check runs on the game thread immediately before synchronous creation. A full window does not spill into another one.

[Locations](../Assistant/Locations.cs) follows On My Terms. S1API.Map.DeliveryLocation.GetAll and GetByGuid expose localized names and registered GUIDs. Sort by name then GUID and number duplicates. Check the live registry, active component, CustomerStandPoint and TeleportPoint. Exclude OverrideCustomerDealLocation. Missing saved locations remain invalid until changed. Customer.UpdateDealAttendance estimates travel from distance and walking speed. CustomerAttendDealBehaviour uses the contract's stand point and native recovery point. No acceptance test requires a matching region or an empty point. The game handles routing, overlap and recovery.

## Assignment, multiplayer and On My Terms

Ordinary offers are shared, server-generated customer state. The player selector calls `Customer.PlayerAcceptedContract(EDealWindow)`. That callback sends the localized acceptance text, clears the responses, sets times and sends the confirmation reaction. Its SendContractAccepted RPC carries the window and tracking flag only. The server handler calls `Customer.ContractAccepted(EDealWindow, bool, Dealer)`.

SamsonAI runs only on the local server with an initialized client. It prepares the native player response or Arg.DealWindow, applies the GUID for the localized reaction and calls that same authoritative method with tracking and a null dealer. The GUID stays in place through observer serialization. The temporary offer field is restored in finally. Response clearing is deferred until the returned assignment is verified so a failed creation can leave options usable.

`QuestManager.ContractAccepted(Customer, ContractInfo, bool, string, Dealer)` generates the expiry and calls CreateContract_Local. Contract.InitializeContract registers the quest and calls Customer.AssignContract, which sets CurrentContract and invokes onContractAssigned. Creation sets up markers, tracking, expiry and Begin. CreateContract_Networked transmits the contract data including the GUID. ReceiveContractAccepted clears the offer. S1API's OnContractAssigned supplies payment, combined quantity and two times, which cannot identify an offer or location. SamsonAI checks the returned active quest, owner, CurrentContract, dealer, product, quantity, payment, location and both window times.

On My Terms opens on AcceptContractClicked, consumes its selection at PlayerAcceptedContract and temporarily changes the GUID at QuestManager.ContractAccepted. Calling the host handler directly avoids resetting its selector for an unrelated customer. Its shared quest hook checks for an existing matching manual submission. Neither mod needs explicit Harmony ordering. No inter-mod state is accessed. Joining clients cannot use automation. A remote player's open UI is local to their machine and the vanilla RPCs lack offer IDs. Simultaneous manual actions from peers or competing automation remain a race. No custom network messages are added.

## Phone and persistence

S1API automatically discovers the public parameterless [SamsonApp](../UI/SamsonApp.cs). The installed AppsCanvas measured 1201 × 655. S1API rotates and swaps the axes for Vertical. The app anchors its content within 655 × 1201, borrows the native time label font and uses ButtonUtils and a scroll EventTrigger. Exit handles subpages before delegating to the native home behavior. The update hook checks visibility before animating the two cached original layers. OnPhoneClosed resets navigation. View removal clears listeners and scene teardown releases runtime textures and sprites.

`NotificationsManager.SendNotification(string, string, Sprite, float, bool)` uses the game's HUD, with a six-entry pool, oldest eviction and native sound suppression while already playing. SamsonAI requests six seconds with sound. Normal incoming texts use the Messages icon and can mark a closed conversation unread. Native deal confirmation is delayed by half a second with notification disabled. SamsonAI never forces read state, suppresses ordinary notifications or opens Messages.

S1API discovers SamsonSave directly. Its assistant field is saved under `Modded/Saveables/SamsonSave/assistant.json` with the game. Scene reset replaces defaults even if the registry reuses the instance. Missing data starts paused. Only preferences persist.

## Build and portability

Keep the compiler-enabled template and local tool manifest. DualRuntime maps to the Mono authoring build and a second MSBuild invocation for IL2CPP. The project defaults to DualRuntime and exposes just netstandard2.1 at design time. Setup prepares obj/authoring. Separate loader roots and Managed directories are supported. The reference check compares game metadata where available and validates MelonLoader's GameAssembly hash for a split installation.

VERSION generates the Melon constant and drives assembly metadata. Deterministic path mapping, disabled Source Link and no production PDB or revision suffix keep the tracked binaries comparable. S1Interop consumes the lowered source list. Original PNGs remain embedded resources. CI uses PowerShell's Roslyn and an isolated Mono.Cecil restore to check the DLLs without installing the compiler.

With S1Interop 0.1.0, 184 event repairs were planned even in the baseline. [Issue #5](https://github.com/ifBars/S1Interop/issues/5) describes wrapper-specific initializers causing S1IC040. The pinned tool still emits them. The project removes only *_EventRepairs.g.g.cs after lowering. The final IL uses managed GameLifecycle subscriptions, S1API button helpers and UnityEvent.AddListener for scroll. Customer observations are Harmony postfixes. The artifact check rejects native event accessor calls, repair types and suspicious identity literals, and requires the ordinary runtime validation call. Review the exclusion when changing the compiler or adding native subscriptions.
