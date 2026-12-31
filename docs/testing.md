# SamsonAI verification

## Local checks

Run `just setup`, `just build`, `just package`, then `just verify`. Run `just ci` against existing artifacts without the game. The tests compile the production rules in memory, deserialize a settings fixture, inspect metadata and resources, corrupt disposable copies of packages and simulate Git and GitHub commands. No release command is needed.

The initial local run checked the 0.4.9f5 assemblies, generated IL2CPP sources, serialized phone layout and price selector, design-time MSBuild, both DLLs, ZIPs and tag workflow structure. Pure logic tests cannot establish Harmony dispatch, rendering, network timing or save integration.

## Manual checks still open

Use backed-up saves with ordinary customers, products listed and orders enabled. Start with IL2CPP, repeat on Mono and record game, loader, S1API and mod versions. Enable SamsonAI DebugLogs when diagnosing an unexpected result.

### Phone and saves

- [ ] Find one legible SamsonAI icon. Open and close repeatedly. Switch apps and use Home, Escape and Back from each subpage. Check that camera, pointer and selection return to normal.
- [ ] Inspect portrait alignment, orb layering and smooth movement in paused, active and processing states. Look for clipped labels, obscured controls and duplicate listeners. Check outcome accents and text. Confirm hidden views stop animating.
- [ ] Test the location picker with long and duplicate names. Wheel, Previous, Next, first and last pages, selection highlight, Customer's Choice and Back all work.
- [ ] Set future preferences even when currently unavailable. Check the markup example, bounds, cap and all alert toggles. Only the enable control should start automation.
- [ ] Save and reload. Restart the game. Switch to a new empire through the menu and back. Confirm independent settings and no old messages being negotiated. In a disposable copy test missing data, a removed GUID, invalid markup and unknown window.

### Orders and timing

- [ ] Paused play preserves normal messages. Enable with outstanding offers. Confirm only new eligible requests are touched. Check tutorial, forced location, dealer, supplier, special request and scripted paths.
- [ ] At 0% observe the original total and no counter. At 15% compare the submitted total with a manual counter. Observe both acceptance and rejection. Check native XP, replies, cleared options, no retries and no restored rejection.
- [ ] Repeat the accepted 40% counter regression with the phone closed and while viewing Messages. A $1,230 request should get one $1,722 counter. After the customer asks when, expect a time reply, one confirmation and one quest at $1,722. Repeat while pausing or clicking Schedule Deal yourself and verify manual control.
- [ ] Receive orders while walking, driving, working and using another app. Confirm SamsonAI never opens the phone or changes the selected conversation.
- [ ] Try closely spaced offers, identical products, repeated offers by one NPC, replacement and expiry. Watch the conversation without choosing a response, then on separate requests manually accept, counter or reject before automation. Pause during a delayed reply. Check for duplicate messages and quests.
- [ ] Exercise each window around the two-hour cutoff, at the exact end and just after. Cross midnight, sleep and accelerate time. Recheck after a delayed counter. Verify the actual expiry day, Next available and Manual review.
- [ ] Set a limit of one. Check active and in-flight player deals, dealer exclusions, different days and a slot freed by completion. A full slot should leave the new request pending without a counter.
- [ ] Check Customer's Choice, a selected point shared by several customers, and a missing point. Compare localized confirmation, quest, compass, map marker, NPC route and stand point.
- [ ] Match customer, product, quantity, total and window to the assigned contract. Complete a delivery and verify payment and relationship progression. Miss another to verify normal consequences.

### Notifications and compatibility

- [ ] Compare scheduled, declined and review alerts with actual outcomes. Check the fallback window, icon, sound and long names. Confirm three consecutive scheduled alerts contain only deal details. Load a previous save and check that the four alert switches retain their values. Toggle each category independently.
- [ ] With Customer alerts off, check for one SamsonAI success banner and no customer pop-ups for the request or question. Confirm the thread remains visible. Check rejection, manual review with attention alerts off, incoming non-deal texts and unchanged client notifications. Turn Customer alerts on and verify normal game pop-ups.
- [ ] With the phone closed, a 40% markup, Customer alerts off and Rejected counters on, observe a native decline. Expect one SamsonAI banner with both amounts ($1,722 counter on $1,230, for example), no customer banner and no contract. Opening Messages should show the rejection without a second banner. Repeat with each toggle independently changed. With DebugLogs enabled, compare the delivery and confirmed rejection entries.
- [ ] Enable DebugLogs at startup and during play. Check for the activation line. For a fresh $385 request, check that host receipt precedes the $539 counter at 40%. After a rejection, expect one confirmed decline and one notification call. Save and reload, then advance past 600 game minutes. Verify the rejected offer stays cleared and no expiry text follows. Repeat with an accepted counter and with zero markup. Check a manual choice during host delivery is respected.
- [ ] Test rapid notifications with the phone closed and another app visible. Check ordinary message alerts, read state and a single assistant alert per outcome.
- [ ] Run alone, then alongside On My Terms. Manually choose a different location while another customer's deal is automated. Verify each GUID and no leftover selector state. Check vanilla and On My Terms alone as controls.
- [ ] Run single-player, then host with a joining client. Confirm host-only controls, shared quest details, no duplicate negotiation and no broadcast of preferences. Test reconnects, disconnect during a reply and simultaneous manual handling of one offer.
- [ ] Load on a second IL2CPP machine with independently generated wrappers. Inspect MelonLoader/Latest.log for S1IC040 and failed hooks. Repeat on Mono.
- [ ] On a future authorized release, check the hosted workflow, exact tag, release notes, prerelease flag and both ZIPs. Local simulation does not validate hosted publication.
