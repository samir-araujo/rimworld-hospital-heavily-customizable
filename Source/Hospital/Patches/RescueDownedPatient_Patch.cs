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
                if (patient.IsForbidden(pawn)) return;
                if (!pawn.CanReserveAndReach(patient, PathEndMode.OnCell, Danger.Some, 1, -1, null, forced)) return;

                Building_Bed bed = RestUtility.FindBedFor(patient, pawn, checkSocialProperness: false, guestStatus: patient.GuestStatus);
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
                if (__result != null) return;
                if (pawn == null || pawn.Faction != Faction.OfPlayer) return;
                if (!(t is Pawn patient) || !patient.Downed || patient.InBed() || patient.Dead || !patient.Spawned) return;
                if (patient.Faction == pawn.Faction) return;
                if (!patient.IsPatient(out _)) return;

                Building_Bed bed = RestUtility.FindBedFor(patient, pawn, checkSocialProperness: false, guestStatus: patient.GuestStatus);
                if (bed == null) return;

                Job job = JobMaker.MakeJob(JobDefOf.Rescue, patient, bed);
                job.count = 1;
                __result = job;
            }
        }
    }
}
