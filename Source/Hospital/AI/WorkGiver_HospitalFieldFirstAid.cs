using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Allows colony doctors and nurses to perform emergency first aid (TendPatient)
    /// directly on downed hospital patients lying on the floor when no hospital bed is free,
    /// preventing queued or collapsed patients from bleeding to death on the floor.
    /// </summary>
    public class WorkGiver_HospitalFieldFirstAid : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return true;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients == null || hospital.Patients.Count == 0) return true;

            foreach (var pair in hospital.Patients)
            {
                Pawn p = pair.Key;
                if (p != null && !pair.Value.Dismissed && !p.Dead && p.Spawned
                    && p.Downed && !p.InBed()
                    && (p.health?.HasHediffsNeedingTend() ?? false))
                {
                    return false;
                }
            }
            return true;
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null) yield break;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients == null) yield break;

            foreach (var pair in hospital.Patients)
            {
                Pawn p = pair.Key;
                if (p != null && !pair.Value.Dismissed && !p.Dead && p.Spawned
                    && p.Downed && !p.InBed()
                    && (p.health?.HasHediffsNeedingTend() ?? false))
                {
                    yield return p;
                }
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient) || patient == pawn || patient.Dead || !patient.Spawned) return false;
            if (!patient.Downed || patient.InBed()) return false;
            if (!patient.IsPatient(out _)) return false;
            if (!(patient.health?.HasHediffsNeedingTend() ?? false)) return false;
            if (patient.IsForbidden(pawn)) return false;
            return pawn.CanReserveAndReach(patient, PathEndMode.ClosestTouch, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient)) return null;
            Thing medicine = HealthAIUtility.FindBestMedicine(pawn, patient);
            if (medicine != null && medicine.SpawnedParentOrMe != null)
            {
                return JobMaker.MakeJob(JobDefOf.TendPatient, patient, medicine);
            }
            return JobMaker.MakeJob(JobDefOf.TendPatient, patient);
        }
    }
}
