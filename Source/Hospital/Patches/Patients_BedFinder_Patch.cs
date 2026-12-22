using System;
using System.Linq;
using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using Verse;

namespace Hospital.Patches;

public class Patients_BedFinder_Patch
{
    /// <summary>
    /// Assigned the best medial beds to surgery patients
    /// </summary>
    [HarmonyPatch(typeof(RestUtility), nameof(RestUtility.FindBedFor),  typeof(Pawn),typeof(Pawn),typeof(bool),typeof(bool),typeof(GuestStatus?))]

    public class FindBedPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref Building_Bed __result, Pawn sleeper, Pawn traveler)
        {
            if (sleeper == null || sleeper.Map == null || !sleeper.IsPatient(out _) || sleeper.InBed())
            {
                return;
            }

            bool wantsSurgery = sleeper.health.surgeryBills.Count > 0;
            Building_Bed fallbackBed = null;

            foreach (Building_Bed bed in sleeper.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (!bed.Medical)
                {
                    continue;
                }

                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital)
                {
                    continue;
                }

                if (!RestUtility.IsValidBedFor(bed, sleeper, traveler, checkSocialProperness: false))
                {
                    continue;
                }

                if (comp.Surgery == wantsSurgery)
                {
                    __result = bed;
                    return;
                }

                fallbackBed ??= bed;
            }

            if (fallbackBed != null)
            {
                __result = fallbackBed;
            }
        }
    }
}