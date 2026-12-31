using HarmonyLib;
using ScheduleOne.Economy;
using ScheduleOne.Messaging;
using ScheduleOne.Product;
using ScheduleOne.Quests;

namespace SamsonAI;

internal static class Patches
{
    // These two virtual methods remain protected on the Mono authoring surface.
    internal static System.Reflection.MethodInfo Counter = null!, Reaction = null!;

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        Counter = AccessTools.Method(typeof(Customer), "SendCounteroffer",
            new[] { typeof(ProductDefinition), typeof(int), typeof(float) }) ?? throw new MissingMethodException("SendCounteroffer");
        Reaction = AccessTools.Method(typeof(Customer), "PlayContractAcceptedReaction", Type.EmptyTypes)
            ?? throw new MissingMethodException("PlayContractAcceptedReaction");
        void Hook(Type type, string name, string callback, bool before, params Type[] args)
        {
            var target = AccessTools.Method(type, name, args) ?? throw new MissingMethodException(type.FullName, name);
            var patch = new HarmonyMethod(typeof(Patches), callback);
            if (before) harmony.Patch(target, prefix: patch);
            else harmony.Patch(target, postfix: patch);
        }
        Hook(typeof(MSGConversation), "ResponseChosen", nameof(Chosen), true, typeof(Response), typeof(bool));
        Hook(typeof(MSGConversation), "RenderMessage", nameof(Rendered), false, typeof(Message));
        // FishNet runs this observer body locally after writing the outbound RPC.
        // Resolve by signature so the generated suffix isn't part of the contract.
        var delivery = AccessTools.GetDeclaredMethods(typeof(MessagingManager)).SingleOrDefault(method =>
            method.Name.StartsWith("RpcLogic___SendMessage_Client_", StringComparison.Ordinal) &&
            method.GetParameters().Select(p => p.ParameterType).SequenceEqual(
                new[] { typeof(Message), typeof(float), typeof(bool), typeof(string) }));
        if (delivery != null) harmony.Patch(delivery, prefix: new HarmonyMethod(typeof(Patches), nameof(Delivering)));
        Hook(typeof(MSGConversation), "SendMessage", nameof(Sending), true,
            typeof(Message), typeof(float), typeof(bool), typeof(bool));
        // The registered reader installs a fresh ContractInfo even on the host.
        var reader = AccessTools.GetDeclaredMethods(typeof(Customer)).Single(method =>
            method.Name.StartsWith("RpcReader___Observers_SetOfferedContract_", StringComparison.Ordinal) &&
            method.GetParameters().Select(p => p.ParameterType).SequenceEqual(
                new[] { typeof(FishNet.Serializing.PooledReader), typeof(FishNet.Transporting.Channel) }));
        harmony.Patch(reader, prefix: new HarmonyMethod(typeof(Patches), nameof(ReceivingOffer)),
            postfix: new HarmonyMethod(typeof(Patches), nameof(ReceivedOffer)));
        Hook(typeof(Customer), "ExpireOffer", nameof(Expired), false);
        Hook(typeof(Customer), "TryGenerateContract", nameof(Generated), false, typeof(Dealer));
        Hook(typeof(Customer), "NotifyPlayerOfContract", nameof(Offered), true,
            typeof(ContractInfo), typeof(ResolvableText), typeof(bool), typeof(bool), typeof(bool));
    }

    private static void ReceivingOffer(Customer __instance, out ContractInfo? __state)
    {
        __state = Deals.Processing ? __instance.OfferedContractInfo : null;
    }

    private static void ReceivedOffer(Customer __instance, ContractInfo? __state)
    {
        if (__state is not null) Core.Guard("Matching host offer", () => Deals.Received(__instance, __state));
    }

    private static void Generated(Customer __instance, Dealer __0, ContractInfo __result)
    {
        if (__0 == null && __result != null)
            Core.Guard("Checking generated request", () => Deals.Generated(__instance, __result));
    }

    private static void Offered(Customer __instance, ContractInfo __0, bool __2, bool __3, bool __4)
    {
        if (__2 && __3 && __4) Core.Guard("Checking incoming request", () => Deals.Offered(__instance, __0));
    }

    private static void Delivering(Message __0, ref bool __2, string __3)
    {
        if (!Deals.Processing) return;
        try
        {
            if (Deals.Delivered(__3, __0, __2)) __2 = false;
        }
        catch (Exception error) { Core.Warn("Keeping normal customer alerts", error); }
    }

    // Also cover direct local delivery or an inlined observer. Never mute an
    // outbound RPC. Skip notifications already silenced by the observer.
    private static void Sending(MSGConversation __instance, Message __0, ref bool __2, bool __3)
    {
        if (__3 || !__2 || !Deals.Processing) return;
        try
        {
            if (Deals.Delivered(__instance.ConversationId, __0, __2)) __2 = false;
        }
        catch (Exception error) { Core.Warn("Keeping normal customer alerts", error); }
    }

    private static void Chosen(MSGConversation __instance)
    {
        if (Deals.Processing) Core.Guard("Yielding to player", () => Deals.Manual(__instance));
    }

    private static void Rendered(MSGConversation __instance, Message __0)
    {
        if (Deals.Processing) Core.Guard("Checking customer reply", () => Deals.Reply(__instance, __0));
    }

    private static void Expired(Customer __instance) =>
        Core.Guard("Expiring request", () => Deals.Expire(__instance));
}
