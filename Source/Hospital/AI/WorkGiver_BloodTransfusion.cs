using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Automatically sends doctors to administer blood transfusions to hospital patients
    /// (in bed or waiting in queue) and downed/resting colonists when BloodLoss exceeds
    /// the configured threshold.
    /// </summary>
    public class WorkGiver_BloodTransfusion : WorkGiver_Scanner
    {
        private static JobDef transfusionJobDef;

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!BloodTransfusionUtility.IsEnabled) return true;
            if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return true;
            return false;
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null) yield break;

            float threshold = HospitalMod.Settings.AutoTransfusionBloodLossThreshold;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    if (p != null && !pair.Value.Dismissed && !p.Dead && p.Spawned
                        && BloodTransfusionUtility.NeedsTransfusion(p, threshold))
                    {
                        yield return p;
                    }
                }
            }

            List<Pawn> colonists = pawn.Map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn c = colonists[i];
                if (c != null && !c.Dead && (c.InBed() || c.Downed)
                    && BloodTransfusionUtility.NeedsTransfusion(c, threshold))
                {
                    yield return c;
                }
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!BloodTransfusionUtility.IsEnabled) return false;
            if (!(t is Pawn patient) || patient == pawn || patient.Dead || !patient.Spawned) return false;
            if (patient.IsForbidden(pawn)) return false;

            float minSeverity = forced ? 0.05f : HospitalMod.Settings.AutoTransfusionBloodLossThreshold;
            if (!BloodTransfusionUtility.NeedsTransfusion(patient, minSeverity)) return false;
            if (!pawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Some, 1, -1, null, forced)) return false;

            return BloodTransfusionUtility.FindClosestBloodPack(pawn) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient)) return null;
            Thing pack = BloodTransfusionUtility.FindClosestBloodPack(pawn);
            if (pack == null) return null;

            transfusionJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_AdministerBloodTransfusion");
            if (transfusionJobDef == null) return null;

            Job job = JobMaker.MakeJob(transfusionJobDef, patient, pack);
            job.count = 1;
            return job;
        }
    }
}
