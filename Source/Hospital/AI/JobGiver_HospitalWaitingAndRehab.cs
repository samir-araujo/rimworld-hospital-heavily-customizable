using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Fallback ThinkNode for Hospital patients when JobGiver_PatientGoToBed returns null:
    /// 1. Keeps Psychiatric/Rehab patients resting in their assigned bed during multi-day stays.
    /// 2. Directs queued patients (e.g. Chaos Mode overbooking) to the HospitalWaitingSpot
    ///    and nearby chairs instead of wandering randomly around the map.
    /// </summary>
    public class JobGiver_HospitalWaitingAndRehab : ThinkNode_JobGiver
    {
        private static ThingDef waitingSpotDef;

        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Downed || !pawn.IsPatient(out HospitalMapComponent hospital))
            {
                return null;
            }

            if (hospital.GetPatientData(pawn, out PatientData data)
                && data.Type == PatientType.Rehab
                && GenDate.TicksGame < data.RehabStayEndTick)
            {
                Building_Bed rehabBed = RestUtility.FindBedFor(pawn, pawn, checkSocialProperness: false, guestStatus: pawn.GuestStatus);
                if (rehabBed != null && pawn.CanReserveAndReach(rehabBed, PathEndMode.OnCell, Danger.Some))
                {
                    Job layJob = JobMaker.MakeJob(JobDefOf.LayDown, rehabBed);
                    layJob.expiryInterval = 2500;
                    return layJob;
                }
            }

            waitingSpotDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
            if (waitingSpotDef == null) return null;

            List<Building> spots = pawn.Map.listerBuildings.AllBuildingsColonistOfDef(waitingSpotDef);
            if (spots == null || spots.Count == 0) return null;

            Building nearestSpot = null;
            int bestDistSq = int.MaxValue;
            for (int i = 0; i < spots.Count; i++)
            {
                Building s = spots[i];
                if (s == null || !s.Spawned) continue;
                int distSq = s.Position.DistanceToSquared(pawn.Position);
                if (distSq < bestDistSq && pawn.CanReach(s.Position, PathEndMode.OnCell, Danger.Some))
                {
                    bestDistSq = distSq;
                    nearestSpot = s;
                }
            }

            if (nearestSpot == null) return null;

            // Try to sit in a free chair near the waiting spot
            Thing bestChair = null;
            int chairDistSq = int.MaxValue;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(nearestSpot.Position, 7f, true))
            {
                if (!cell.InBounds(pawn.Map)) continue;
                Building edifice = cell.GetEdifice(pawn.Map);
                if (edifice == null || edifice.def?.building == null || !edifice.def.building.isSittable) continue;
                if (!pawn.CanReserveAndReach(edifice, PathEndMode.OnCell, Danger.Some)) continue;

                int d = edifice.Position.DistanceToSquared(nearestSpot.Position);
                if (d < chairDistSq)
                {
                    chairDistSq = d;
                    bestChair = edifice;
                }
            }

            if (bestChair != null)
            {
                if (pawn.Position == bestChair.Position)
                {
                    Job waitHere = JobMaker.MakeJob(JobDefOf.Wait, 450);
                    return waitHere;
                }
                Job goSit = JobMaker.MakeJob(JobDefOf.Goto, bestChair);
                goSit.expiryInterval = 600;
                return goSit;
            }

            // Otherwise stay near the waiting spot
            if (bestDistSq > 25)
            {
                IntVec3 targetCell = CellFinder.RandomClosewalkCellNear(nearestSpot.Position, pawn.Map, 3);
                if (targetCell.IsValid && pawn.CanReach(targetCell, PathEndMode.OnCell, Danger.Some))
                {
                    Job goWait = JobMaker.MakeJob(JobDefOf.Goto, targetCell);
                    goWait.expiryInterval = 600;
                    return goWait;
                }
            }

            return JobMaker.MakeJob(JobDefOf.Wait, 300);
        }
    }
}
