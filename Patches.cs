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
        void After(Type type, string name, string callback, params Type[] args)
        {
            var target = AccessTools.Method(type, name, args) ?? throw new MissingMethodException(type.FullName, name);
            harmony.Patch(target, postfix: new HarmonyMethod(typeof(Patches), callback));
        }
        After(typeof(MSGConversation), "SetOpen", nameof(Opened), typeof(bool));
        After(typeof(Customer), "ExpireOffer", nameof(Expired));
        After(typeof(Customer), "EvaluateCounteroffer", nameof(Evaluated), typeof(ProductDefinition), typeof(int), typeof(float));
        After(typeof(Customer), "TryGenerateContract", nameof(Generated), typeof(Dealer));
        After(typeof(Customer), "OfferContract", nameof(Offered), typeof(ContractInfo));
    }

    private static void Generated(Customer __instance, Dealer __0, ContractInfo __result)
    {
        if (__0 == null && __result != null)
            Core.Guard("Checking generated request", () => Deals.Generated(__instance, __result));
    }

    private static void Offered(Customer __instance, ContractInfo __0) =>
        Core.Guard("Checking incoming request", () => Deals.Offered(__instance, __0));

    private static void Opened(MSGConversation __instance, bool __0)
    {
        if (__0) Core.Guard("Yielding to player", () => Deals.Manual(__instance));
    }

    private static void Expired(Customer __instance) =>
        Core.Guard("Expiring request", () => Deals.Expire(__instance));

    private static void Evaluated(Customer __instance, ProductDefinition __0, int __1, float __2, bool __result) =>
        Core.Guard("Checking counteroffer", () => Deals.Answer(__instance, __0, __1, __2, __result));
}
