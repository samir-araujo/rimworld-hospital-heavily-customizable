using System.Collections.Generic;
using HarmonyLib;
using Hospital.MainTab;
using RimWorld;
using Verse;

namespace Hospital.Patches
{
    /// <summary>
    /// Adds "Contact Black-Market Orbital Slave Ship" option to the Comms Console
    /// for Clandestine hospitals (or when any patient is conditioned).
    /// </summary>
    [HarmonyPatch(typeof(Building_CommsConsole), nameof(Building_CommsConsole.GetFloatMenuOptions))]
    public static class CommsConsole_SlaveShip_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Building_CommsConsole __instance, Pawn myPawn, ref IEnumerable<FloatMenuOption> __result)
        {
            if (__instance == null || !__instance.Spawned || myPawn == null) return;
            if (!HospitalAlignmentExclusives.IsEnabled) return;
            HospitalMapComponent hospital = __instance.Map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            bool isClandestine = hospital.Reputation != null && hospital.Reputation.GetAlignmentLevel(HospitalAlignment.Clandestine) >= 1;
            bool hasConditioned = false;
            if (hospital.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    if (pair.Value != null && !pair.Value.Dismissed && (pair.Value.IsConditioned || pair.Value.ConditioningProgress >= 0.5f))
                    {
                        hasConditioned = true;
                        break;
                    }
                }
            }

            if (!isClandestine && !hasConditioned) return;

            __result = AppendSlaveShipOption(__result, __instance, hospital);
        }

        private static IEnumerable<FloatMenuOption> AppendSlaveShipOption(IEnumerable<FloatMenuOption> original, Building_CommsConsole console, HospitalMapComponent hospital)
        {
            foreach (FloatMenuOption opt in original)
            {
                yield return opt;
            }

            if (!console.CanUseCommsNow)
            {
                yield return new FloatMenuOption("HospitalSlaveShipCommsOffline".Translate(), null);
                yield break;
            }

            yield return new FloatMenuOption(
                "HospitalSlaveShipCommsOption".Translate(),
                () => Find.WindowStack.Add(new Dialog_OrbitalSlaveShip(console.Map, hospital)));
        }
    }
}
