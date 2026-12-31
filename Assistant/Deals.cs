using System.Collections;
using FishNet;
using MelonLoader;
using ScheduleOne;
using ScheduleOne.DevUtilities;
using ScheduleOne.Economy;
using ScheduleOne.GameTime;
using ScheduleOne.Messaging;
using ScheduleOne.Product;
using ScheduleOne.Quests;
using ScheduleOne.UI.Phone.Messages;
using UnityEngine;

namespace SamsonAI;

internal sealed class Deals
{
    private static readonly Dictionary<string, ContractInfo> generated = new();
    private static readonly Dictionary<string, Deals> pending = new();

    private readonly Customer owner;
    private ContractInfo offer;
    private readonly MSGConversation chat;
    private readonly string id, name, originalLocation, product;
    private readonly int quantity, received;
    private readonly ScheduleOne.ItemFramework.EQuality quality;
    private readonly float original;
    private readonly Progress progress = new();
    private int reservedEnd = -1;
    private bool quiet;

    internal static bool Host => Core.Loaded && InstanceFinder.IsServer;
    internal static bool Processing => pending.Count > 0;
    private static Preferences Prefs => SamsonSave.Current;
    private static TimeManager Clock => NetworkSingleton<TimeManager>.Instance;
    private static bool Enabled => Core.Installed && SamsonApp.Available && Host && Prefs.Enabled && !GameManager.IS_TUTORIAL;

    private Deals(Customer customer, ContractInfo info)
    {
        owner = customer;
        offer = info;
        chat = customer.NPC.MSGConversation;
        id = customer.NPC.ID;
        name = customer.NPC.ShortDisplayName;
        received = customer.OfferedContractTime.GetMinSum();
        originalLocation = info.DeliveryLocationGUID;
        original = info.Payment;
        product = info.Products.entries[0].ProductID;
        quantity = info.Products.entries[0].Quantity;
        quality = info.Products.entries[0].Quality;
    }

    internal static void Reset()
    {
        generated.Clear();
        pending.Clear();
    }

    internal static void Pause()
    {
        generated.Clear();
        foreach (var deal in pending.Values) deal.progress.Pause();
    }

    internal static void Generated(Customer customer, ContractInfo info)
    {
        if (!Enabled || customer.NPC == null || customer.OfferedContractInfo != null ||
            customer.AssignedDealer != null || customer.CurrentContract != null ||
            customer.GetComponent<OverrideCustomerDealLocation>() != null) return;
        generated[customer.NPC.ID] = info;
    }

    internal static void Offered(Customer customer, ContractInfo info)
    {
        if (!Enabled || customer.NPC == null) return;
        string key = customer.NPC.ID;
        if (!Progress.Claim(generated, key, info, (a, b) => a == b)) return;

        if (customer.OfferedContractInfo != info || !Ordinary(info) ||
            customer.NPC.MSGConversation == null || !customer.NPC.RelationData.Unlocked) return;
        var deal = new Deals(customer, info);
        Core.Trace($"Incoming {key} at {deal.received}, {deal.quantity} x {deal.product}, ${deal.original}");
        pending[key] = deal;
        MelonCoroutines.Start(deal.Run());
    }

    private static bool Ordinary(ContractInfo info) =>
        !info.IsCounterOffer && info.Expires && info.ExpiresAfter == 1 && info.PickupScheduleIndex == 0 &&
        info.Products.entries.Count == 1 && info.DeliveryWindow != null && info.DeliveryWindow.IsEnabled &&
        info.DeliveryWindow.WindowStartTime == 0 && info.DeliveryWindow.WindowEndTime == 0;

    // Only the game's offer reader can transfer ownership to a new object.
    // Never adopt an arbitrary replacement observed while polling the customer.
    internal static void Received(Customer customer, ContractInfo previous)
    {
        if (!Host || customer.NPC == null || !pending.TryGetValue(customer.NPC.ID, out var deal) ||
            deal.owner != customer || deal.progress.State != Progress.Stage.Synchronizing) return;
        var copy = customer.OfferedContractInfo;
        bool matches = deal.offer == previous && copy != null && copy != previous && Ordinary(copy) &&
            customer.OfferedContractTime.GetMinSum() == deal.received && customer.NPC.MSGConversation == deal.chat &&
            copy.Payment == deal.original && copy.DeliveryLocationGUID == deal.originalLocation &&
            copy.Products.entries[0].ProductID == deal.product && copy.Products.entries[0].Quantity == deal.quantity &&
            copy.Products.entries[0].Quality == deal.quality;
        if (deal.progress.Synchronize(matches)) deal.offer = copy!;
        Core.Trace($"Host received offer for {deal.id}, state = {deal.progress.State}");
    }

    internal static void Manual(MSGConversation chat)
    {
        foreach (var deal in pending.Values)
        {
            if (deal.chat != chat) continue;
            Core.Trace($"Manual reply selected for {deal.id}");
            pending.Remove(deal.id);
            return;
        }
    }

    internal static void Expire(Customer customer)
    {
        if (customer.NPC == null) return;
        Core.Trace($"Offer expired for {customer.NPC.ID}, pending = {pending.ContainsKey(customer.NPC.ID)}");
        generated.Remove(customer.NPC.ID);
        pending.Remove(customer.NPC.ID);
    }

    private static string DialogueKey(Message message)
    {
        if (message.Sender != Message.ESenderType.Other) return "";
        var arg = message._resolvableText?._template;
        return arg is not null && arg.Type == EResolverType.NPCDialogue ? arg.GetString(0) : "";
    }

    internal static bool Delivered(string conversationId, Message message, bool notify)
    {
        if (!Host || string.IsNullOrEmpty(conversationId) || message.Sender != Message.ESenderType.Other) return false;
        foreach (var deal in pending.Values)
        {
            if (deal.chat.ConversationId != conversationId || deal.owner == null || !deal.owner.IsClientInitialized ||
                deal.owner.NPC == null || deal.owner.NPC.MSGConversation != deal.chat ||
                deal.owner.CurrentContract != null || deal.owner.AssignedDealer != null) continue;
            var active = deal.owner.OfferedContractInfo;
            string key = DialogueKey(message);
            bool mute = deal.progress.Delivered(key, Prefs, active == deal.offer, active == null);
            Core.Trace($"Delivery for {deal.id}: {key}, state = {deal.progress.State}, mute = {mute}");
            if (!notify || !mute || !Enabled) return false;
            // notify=false also skips the inbox entry. Keep the thread available,
            // without raising an unread prompt for a deal we're already handling.
            if (!deal.chat.EntryVisible) deal.chat.SetEntryVisibility(true);
            deal.quiet = true;
            return true;
        }
        return false;
    }

    internal static void Reply(MSGConversation conversation, Message message)
    {
        if (!Host || message.Sender != Message.ESenderType.Other) return;
        foreach (var deal in pending.Values)
        {
            if (deal.chat != conversation || deal.progress.State != Progress.Stage.Waiting) continue;
            deal.progress.Reply(DialogueKey(message));
            return;
        }
    }

    private bool Current => pending.TryGetValue(id, out var active) && ReferenceEquals(active, this);

    private IEnumerator Run()
    {
        // Yield out of the original callback. Counteroffers cross a server RPC
        // and the native response container becomes visible after the reply.
        float deadline = Time.time + 12f;
        while (Current)
        {
            yield return null;
            if (!Current) break;
            try
            {
                if (Step()) break;
                if (Time.time > deadline)
                {
                    Core.Trace($"Timed out on {id} in {progress.State}, replies = {chat.currentResponses.Count}");
                    Attention("Check Messages for the reply.");
                    break;
                }
            }
            catch (Exception error)
            {
                Core.Warn("Stopped an uncertain request", error);
                Attention("Check Messages and your deals.");
                break;
            }
        }
        if (Current)
        {
            Core.Trace($"Finished {id} in {progress.State}");
            pending.Remove(id);
            if (quiet) Core.Guard("Restoring pending message", MarkPending);
        }
    }

    private void MarkPending()
    {
        if (Host && owner != null && owner.OfferedContractInfo == offer && owner.CurrentContract == null &&
            !chat.IsOpen && chat.Read) chat.SetRead(false);
    }

    private bool Step()
    {
        if (!Host || owner == null || owner.NPC == null || owner.NPC.MSGConversation != chat ||
            owner.CurrentContract != null || !owner.IsClientInitialized) return true;
        if (progress.State == Progress.Stage.Rejected)
        {
            if (owner.OfferedContractInfo == offer) return false;
            if (progress.ConfirmRejection(owner.OfferedContractInfo == null))
            {
                Core.Trace($"Confirmed rejection from {id} at ${progress.Price}, alert = {Prefs.Rejected}");
                Alerts.Show(Outcome.Rejected, NotificationText.Rejected(name, progress.Price, original));
            }
            return true;
        }
        // A cleared offer alone could be a cancellation. Wait for the actual reply.
        if (progress.State == Progress.Stage.Waiting && owner.OfferedContractInfo == null) return false;
        if (owner.OfferedContractInfo != offer || owner.OfferedContractTime.GetMinSum() != received ||
            Clock.GetTotalMinSum() > received + Customer.OFFER_EXPIRY_TIME_MINS ||
            owner.AssignedDealer != null || owner.GetComponent<OverrideCustomerDealLocation>() != null ||
            offer.DeliveryLocationGUID != originalLocation || offer.Products.entries.Count != 1 ||
            offer.Products.entries[0].ProductID != product || offer.Products.entries[0].Quantity != quantity ||
            offer.Products.entries[0].Quality != quality || progress.State == Progress.Stage.Closed) return true;

        bool negotiated = progress.State == Progress.Stage.Waiting;
        if (!negotiated && (!Enabled || progress.Paused)) return true;
        if (progress.State == Progress.Stage.Synchronizing) return false;
        if (!chat.AreResponsesActive) return false;
        var accept = chat.GetResponse("ACCEPT_CONTRACT");
        bool hasPair = accept != null && chat.GetResponse("REJECT_CONTRACT") != null;
        bool hasCounter = chat.GetResponse("COUNTEROFFER") != null;
        bool shown = chat.responseContainer != null && chat.responseContainer.gameObject.activeSelf;
        if (negotiated)
        {
            // ShowResponses installs the two options before rendering the question.
            // SetOpen can reveal them early, so only use visibility as a fallback
            // for a closed conversation. Reading a message is not a manual choice.
            if (!progress.ScheduleReady(offer.Payment, offer.IsCounterOffer,
                hasPair && !hasCounter && chat.currentResponses.Count == 2, !chat.IsOpen && shown)) return false;
            Core.Trace($"Schedule Deal ready for {id} at ${offer.Payment}");
            if (!Enabled || progress.Paused) return Attention("Counter accepted. Schedule manually.");
        }
        else
        {
            if (offer.IsCounterOffer || offer.Payment != original) return true;
            if (!shown) return false;
            if (!hasPair || !hasCounter || chat.currentResponses.Count != 3)
                return Attention("Check the available replies.");
        }
        var app = PlayerSingleton<MessagesApp>.Instance;
        var item = Registry.GetItem<ProductDefinition>(product);
        if (item == null || item.ID != product || quantity <= 0 || !(original > 0) || float.IsInfinity(original))
            return Attention("Check product and payment.");

        string? destination = Prefs.Destination(originalLocation, key => Locations.Resolve(key) != null);
        if (destination is null)
            return Attention("Meeting point unavailable.");
        int index = Prefs.ChooseWindow((int)DealWindowInfo.GetWindow(Clock.CurrentTime),
            value => app.DealWindowSelector.IsWindowValid((EDealWindow)value));
        if (index < 0) return Attention("Preferred time unavailable.");
        var window = (EDealWindow)index;
        var hours = DealWindowInfo.GetWindowInfo(window);
        int end = (Clock.ElapsedDays + (Clock.CurrentTime > hours.EndTime ? 1 : 0)) * 1440 +
            TimeManager.GetMinSumFrom24HourTime(hours.EndTime);
        if (end <= Clock.GetTotalMinSum()) return Attention("Window has ended.");
        if (Prefs.Limit > 0 && Full(end, hours)) return Attention("Time window is full.");

        if (!negotiated && Prefs.Markup > 0)
        {
            var counter = app.CounterofferInterface;
            var field = counter.PriceSelector;
            float price = Preferences.Quote(original, Prefs.Markup, field.MinValue, field.MaxValue);
            if (price <= 0 || quantity > counter.MaxQuantity) return Attention("Outside counteroffer limits.");
            if (price > original)
            {
                if (!progress.Submit(price)) return true;
                reservedEnd = end;
                Core.Trace($"Countering {id} at ${price}");
                Patches.Counter.Invoke(owner, new object[] { item, quantity, price });
                return false;
            }
        }
        if (progress.Commit(Enabled, Current && owner.OfferedContractInfo == offer, progress.Paused,
            Clock.GetTotalMinSum() > received + Customer.OFFER_EXPIRY_TIME_MINS))
            Assign(destination, window, hours, accept!);
        return true;
    }

    private bool Full(int end, DealWindowInfo hours)
    {
        int count = 0, reserved = 0;
        foreach (var other in pending.Values)
            if (other != this && other.reservedEnd == end && !other.progress.Paused) reserved++;
        var contracts = Contract.Contracts;
        for (int i = 0; i < contracts.Count; i++)
        {
            var c = contracts[i];
            if (c != null && c.Dealer == null && c.State == EQuestState.Active && c.Expires &&
                c.Expiry.GetMinSum() == end && c.DeliveryWindow.WindowStartTime == hours.StartTime &&
                c.DeliveryWindow.WindowEndTime == hours.EndTime) count++;
        }
        return Prefs.Full(count, reserved);
    }

    private void Assign(string destination, EDealWindow window, DealWindowInfo hours, Response accept)
    {
        // Mirror the localized player response and reaction, then call the
        // authoritative handler directly. No selector, global UI state or second RPC.
        var text = offer.IsCounterOffer ? new ResolvableText(Arg.DealWindow.Create(window)) : accept.ResolvableText;
        var message = new Message(text, Message.ESenderType.Player);
        Core.Trace($"Assigning {id}, {window}, {destination}");
        Contract result;
        try
        {
            offer.DeliveryLocationGUID = destination;
            offer.DeliveryWindow.WindowStartTime = hours.StartTime;
            offer.DeliveryWindow.WindowEndTime = hours.EndTime;
            chat.SendMessage(message);
            Patches.Reaction.Invoke(owner, null);
            result = owner.ContractAccepted(window, true, null);
        }
        finally
        {
            offer.DeliveryLocationGUID = originalLocation;
            if (owner.OfferedContractInfo == offer && owner.CurrentContract == null)
            {
                offer.DeliveryWindow.WindowStartTime = 0;
                offer.DeliveryWindow.WindowEndTime = 0;
            }
        }
        if (result == null || owner.CurrentContract != result || result.Customer != owner.NetworkObject ||
            result.Dealer != null || result.State != EQuestState.Active)
        {
            Attention("Check your active deals.");
            return;
        }
        chat.ClearResponses(true);
        var assigned = result.DeliveryWindow;
        if (result.DeliveryLocation == null || !string.Equals(result.DeliveryLocation.GUID.ToString(), destination, StringComparison.OrdinalIgnoreCase) ||
            assigned.WindowStartTime != hours.StartTime || assigned.WindowEndTime != hours.EndTime ||
            result.ProductList.entries.Count != 1 || result.ProductList.entries[0].ProductID != product ||
            result.ProductList.entries[0].Quantity != quantity || result.Payment != offer.Payment)
        {
            Attention("Deal changed. Check your quest.");
            return;
        }
        string location = S1API.Map.DeliveryLocation.GetByGuid(result.DeliveryLocation.GUID.ToString())?.Name ?? result.DeliveryLocation.Name;
        string when = Clock.GetDealWindowName(window);
        Core.Trace($"Assigned {id} for ${result.Payment} at {location}, {when}");
        Alerts.Show(Outcome.Scheduled, Alerts.Text.Scheduled(name, result.Payment, location, when, Prefs.Personality));
    }

    private bool Attention(string reason)
    {
        Alerts.Show(Outcome.Attention, $"{name} · Review needed\n{reason}");
        return true;
    }
}
