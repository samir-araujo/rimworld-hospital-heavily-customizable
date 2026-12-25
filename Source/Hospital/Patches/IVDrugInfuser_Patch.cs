using System.Reflection;
using HarmonyLib;
using Hospital.Utilities;
using Verse;

namespace Hospital.Patches;

/*
 * Compatibility with IV Drug Infuser (akaster.ivdruginfuser).
 * IV Drug Infuser administers drugs, medicine tend boosts, serums, and hemogen packs directly
 * through IVDrugInfuser.Helper.Infused(Thing, Pawn), bypassing vanilla TendUtility.DoTend,
 * JobDriver_FoodFeedPatient, and Bill_Medical completion hooks.
 * Soft patch: the type is looked up by name, so nothing happens without IV Drug Infuser.
 */
[HarmonyPatch]
public static class IVDrugInfuser_Billing_Patch
{
    private static MethodBase target;

    public static bool Prepare()
    {
        if (target != null) return true;
        var type = AccessTools.TypeByName("IVDrugInfuser.Helper");
        if (type == null) return false;
        target = AccessTools.Method(type, "Infused", new[] { typeof(Thing), typeof(Pawn) });
        if (target == null)
        {
            Log.Message("[Hospital] IV Drug Infuser found, but its Helper.Infused API changed; IV Drug Infuser billing compatibility is off.");
            return false;
        }
        return true;
    }

    public static MethodBase TargetMethod() => target;

    [HarmonyPrefix]
    public static void Prefix(Thing thing, Pawn infusedPawn)
    {
        if (thing == null || thing.Destroyed || infusedPawn == null) return;
        if (!infusedPawn.IsPatient(out HospitalMapComponent hospital)) return;

        float marketValue = thing.MarketValue;
        if (marketValue <= 0f && thing.def != null)
        {
            marketValue = thing.def.BaseMarketValue;
        }
        if (marketValue <= 0f) return;

        float markup = 1f + HospitalMod.Settings.SupplyMarkupPercent;
        float cost = marketValue * 1.2f * markup;
        infusedPawn.AddToBill(hospital, cost);

        if (HospitalMod.Settings.EnableDebugLogging)
        {
            Log.Message($"[Hospital] Billed {infusedPawn.LabelShortCap} {cost:F1} silver for IV Drug Infuser item {thing.LabelCap} (market {marketValue:F1}, markup {markup:F2}x).");
        }
    }
}
