using HarmonyLib;
using RimWorld;
using Verse;

namespace Hospital.Patches
{
    /// <summary>
    /// Hides optional module buildings and alignment-exclusive buildings in the Architect -> Hospital tab
    /// unless the corresponding module is enabled and the hospital has reached the required Alignment level
    /// (bypassed when Dev Mode God Mode is active).
    /// </summary>
    [HarmonyPatch(typeof(Designator_Build), nameof(Designator_Build.Visible), MethodType.Getter)]
    public static class Designator_Build_HospitalVisibility_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Designator_Build __instance, ref bool __result)
        {
            if (!__result || DebugSettings.godMode) return;
            BuildableDef def = __instance?.PlacingDef;
            if (def == null) return;

            string dn = def.defName;
            if (string.IsNullOrEmpty(dn) || !dn.StartsWith("Hospital_")) return;

            Settings s = HospitalMod.Settings;

            // Optional module gates
            switch (dn)
            {
                case "Hospital_AnatomyDesk":
                    if (!s.EnableMedicalAcademy) __result = false;
                    return;
                case "Hospital_ReceptionDesk":
                case "Hospital_VendingMachine":
                    if (!s.EnableClinicalStagingAndReception) __result = false;
                    return;
                case "Hospital_Wheelchair":
                    if (!s.EnableWheelchairs) __result = false;
                    return;
                case "Hospital_RestraintBed":
                    if (!s.EnablePsychiatricContainment) __result = false;
                    return;
                case "Hospital_PharmacyBench":
                    if (!s.EnableHospitalPharmacy) __result = false;
                    return;
                case "Hospital_RoyalCrest":
                    if (!HospitalRoyaltyUtility.IsEnabled) __result = false;
                    return;
                case "Hospital_SanctuaryPulpit":
                case "Hospital_ChapelPew":
                    if (!HospitalSanctuaryUtility.IsEnabled) __result = false;
                    return;
                case "Hospital_FuneralBier":
                    if (!HospitalFuneralUtility.IsFuneralsEnabled && !HospitalFuneralUtility.IsRentalsEnabled) __result = false;
                    return;
            }

            // Alignment-exclusive buildings
            int reqAltruistic = 0;
            int reqCorporate = 0;
            int reqClandestine = 0;

            switch (dn)
            {
                case "Hospital_ZenFountain":
                case "Hospital_HealingFlowerPlanter":
                case "Hospital_GardenBench":
                    reqAltruistic = 1;
                    break;
                case "Hospital_DonationStation":
                    reqAltruistic = 2;
                    break;
                case "Hospital_OfuroBath":
                case "Hospital_AromaCandles":
                case "Hospital_SaunaHeater":
                    reqCorporate = 1;
                    break;
                case "Hospital_HotTub":
                    reqCorporate = 2;
                    break;
                case "Hospital_ConditioningTerminal":
                    reqClandestine = 1;
                    break;
                default:
                    return;
            }

            if (!s.EnableAlignmentExclusives || !s.EnableReputationSystem || !s.EnableAlignmentSystem)
            {
                __result = false;
                return;
            }

            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            HospitalReputation rep = hospital?.Reputation;
            if (rep == null)
            {
                __result = false;
                return;
            }

            if (reqAltruistic > 0 && rep.GetAlignmentLevel(HospitalAlignment.Altruistic) < reqAltruistic)
            {
                __result = false;
            }
            else if (reqCorporate > 0 && rep.GetAlignmentLevel(HospitalAlignment.Corporate) < reqCorporate)
            {
                __result = false;
            }
            else if (reqClandestine > 0 && rep.GetAlignmentLevel(HospitalAlignment.Clandestine) < reqClandestine)
            {
                __result = false;
            }
        }
    }

    /// <summary>
    /// Hides alignment-exclusive Pharmacy recipes unless Alignment Exclusives are enabled
    /// and the hospital has reached Level 1+ in the matching alignment (bypassed in God Mode).
    /// </summary>
    [HarmonyPatch(typeof(RecipeDef), nameof(RecipeDef.AvailableNow), MethodType.Getter)]
    public static class RecipeDef_AlignmentVisibility_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(RecipeDef __instance, ref bool __result)
        {
            if (!__result || DebugSettings.godMode || __instance == null) return;

            HospitalAlignment required = HospitalAlignment.Balanced;
            switch (__instance.defName)
            {
                case "Hospital_MakeHumanitarianKit":
                    required = HospitalAlignment.Altruistic;
                    break;
                case "Hospital_MakeVipSpaElixir":
                    required = HospitalAlignment.Corporate;
                    break;
                case "Hospital_MakeExperimentalSerum":
                    required = HospitalAlignment.Clandestine;
                    break;
                default:
                    return;
            }

            Settings s = HospitalMod.Settings;
            if (!s.EnableAlignmentExclusives || !s.EnableReputationSystem || !s.EnableAlignmentSystem)
            {
                __result = false;
                return;
            }

            HospitalReputation rep = Find.CurrentMap?.GetComponent<HospitalMapComponent>()?.Reputation;
            if (rep == null || rep.GetAlignmentLevel(required) < 1)
            {
                __result = false;
            }
        }
    }
}
