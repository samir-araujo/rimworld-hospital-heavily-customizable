using System.Collections.Generic;
using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital.Patches
{
    /// <summary>
    /// Vanilla WorkGiver_RescueDowned only rescues downed pawns of the player's own faction.
    /// This patch allows colony doctors to automatically rescue downed active hospital patients
    /// (e.g., incapacitated arrivals, patients who collapsed in the waiting room, or distant rescues)
    /// and carry them to an available hospital bed.
    /// </summary>
    public static class RescueDownedPatient_Patch
    {
        [HarmonyPatch(typeof(WorkGiver_RescueDowned), nameof(WorkGiver_RescueDowned.ShouldSkip))]
        public static class ShouldSkip_Patch
        {
            [HarmonyPostfix]
            public static void Postfix(Pawn pawn, ref bool __result)
            {
                if (!__result) return;
                if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return;
                HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
                if (hospital?.Patients == null || hospital.Patients.Count == 0) return;

                foreach (var pair in hospital.Patients)
                {
                    Pawn patient = pair.Key;
                    if (patient != null && !pair.Value.Dismissed && !patient.Dead && patient.Spawned && patient.Downed && !patient.InBed())
                    {
                        __result = false;
                        return;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(WorkGiver_RescueDowned), nameof(WorkGiver_RescueDowned.PotentialWorkThingsGlobal))]
        public static class PotentialWorkThingsGlobal_Patch
        {
            [HarmonyPostfix]
            public static void Postfix(Pawn pawn, ref IEnumerable<Thing> __result)
            {
                if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return;
                HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
                if (hospital == null || hospital.Patients == null || hospital.Patients.Count == 0) return;

                List<Thing> extras = null;
                foreach (var pair in hospital.Patients)
                {
                    Pawn patient = pair.Key;
                    if (patient == null || pair.Value.Dismissed || patient.Dead || !patient.Spawned) continue;
                    if (!patient.Downed || patient.InBed()) continue;

                    extras ??= new List<Thing>(4);
                    extras.Add(patient);
                }

                if (extras == null) return;

                List<Thing> combined = new List<Thing>();
                if (__result != null)
                {
                    foreach (Thing t in __result)
                    {
                        combined.Add(t);
                    }
                }
                for (int i = 0; i < extras.Count; i++)
                {
                    if (!combined.Contains(extras[i]))
                    {
                        combined.Add(extras[i]);
                    }
                }
                __result = combined;
            }
        }

        [HarmonyPatch(typeof(WorkGiver_RescueDowned), nameof(WorkGiver_RescueDowned.HasJobOnThing))]
        public static class HasJobOnThing_Patch
        {
            [HarmonyPostfix]
            public static void Postfix(Pawn pawn, Thing t, bool forced, ref bool __result)
            {
                if (__result) return;
                if (pawn == null || pawn.Faction != Faction.OfPlayer) return;
                if (!(t is Pawn patient) || !patient.Downed || patient.InBed() || patient.Dead || !patient.Spawned) return;
                if (patient.Faction == pawn.Faction) return; // Already handled by vanilla
                if (!patient.IsPatient(out _)) return;
                if (WheelchairUtility.IsEnabled
                    && WheelchairUtility.IsIndoorHospitalFloor(patient.Position, pawn.Map)
                    && WheelchairUtility.FindAvailableWheelchair(pawn, patient.Position) != null)
                {
                    return; // Let WorkGiver_WheelchairTransfer handle indoor floored hospital rescues
                }
                if (patient.IsForbidden(pawn)) return;
                if (!pawn.CanReserveAndReach(patient, PathEndMode.OnCell, Danger.Some, 1, -1, null, forced)) return;

                Building_Bed bed = FindHospitalBedForRescue(patient, pawn, forced);
                if (bed != null && pawn.CanReserve(bed, 1, -1, null, forced))
                {
                    __result = true;
                }
            }
        }

        [HarmonyPatch(typeof(WorkGiver_RescueDowned), nameof(WorkGiver_RescueDowned.JobOnThing))]
        public static class JobOnThing_Patch
        {
            [HarmonyPostfix]
            public static void Postfix(Pawn pawn, Thing t, bool forced, ref Job __result)
            {
                // Guard against vanilla WorkGiver_RescueDowned creating a Rescue job with a null bed
                // (which causes NullReferenceException inside JobDriver_TakeToBed.TryMakePreToilReservations)
                if (__result != null && __result.targetB.HasThing && __result.targetB.Thing is Building_Bed)
                {
                    return;
                }

                if (pawn == null || pawn.Faction != Faction.OfPlayer)
                {
                    if (__result != null && !(__result.targetB.Thing is Building_Bed)) __result = null;
                    return;
                }
                if (!(t is Pawn patient) || !patient.Downed || patient.InBed() || patient.Dead || !patient.Spawned)
                {
                    if (__result != null && !(__result.targetB.Thing is Building_Bed)) __result = null;
                    return;
                }

                if (!patient.IsPatient(out _))
                {
                    if (__result != null && !(__result.targetB.Thing is Building_Bed)) __result = null;
                    return;
                }

                Building_Bed bed = FindHospitalBedForRescue(patient, pawn, forced);
                if (bed == null)
                {
                    __result = null;
                    return;
                }

                Job job = JobMaker.MakeJob(JobDefOf.Rescue, patient, bed);
                job.count = 1;
                __result = job;
            }
        }

        private static Building_Bed FindHospitalBedForRescue(Pawn patient, Pawn rescuer, bool forced)
        {
            Building_Bed bed = RestUtility.FindBedFor(patient, rescuer, checkSocialProperness: false, guestStatus: patient.GuestStatus);
            if (bed != null && rescuer.CanReserve(bed, 1, -1, null, forced))
            {
                return bed;
            }

            if (patient?.Map == null) return null;
            foreach (Building_Bed candidate in patient.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (candidate == null || !candidate.Spawned || !candidate.Medical || candidate.ForPrisoners || candidate.IsBurning()) continue;
                if (!candidate.def.building.bed_humanlike || candidate.IsForbidden(rescuer)) continue;
                CompHospitalBed comp = candidate.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital) continue;
                if (!candidate.AnyUnoccupiedSleepingSlot) continue;
                if (rescuer.CanReserveAndReach(candidate, PathEndMode.OnCell, Danger.Some, 1, -1, null, forced))
                {
                    return candidate;
                }
            }
            return null;
        }
    }
}
