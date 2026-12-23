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

            // If already seated on a chair near the waiting spot, stay seated there comfortably
            Building currentEdifice = pawn.Position.GetEdifice(pawn.Map);
            if (currentEdifice != null
                && currentEdifice.def?.building != null
                && currentEdifice.def.building.isSittable
                && currentEdifice.Position.DistanceToSquared(nearestSpot.Position) <= 100)
            {
                return JobMaker.MakeJob(JobDefOf.Wait, 450);
            }

            // Try to find an UNOCCUPIED & UNTARGETED chair near the waiting spot
            Thing bestChair = null;
            int chairDistSq = int.MaxValue;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(nearestSpot.Position, 10f, true))
            {
                if (!cell.InBounds(pawn.Map)) continue;
                Building edifice = cell.GetEdifice(pawn.Map);
                if (edifice == null || edifice.def?.building == null || !edifice.def.building.isSittable) continue;
                if (IsChairOccupiedOrTargeted(pawn, edifice)) continue;
                if (!pawn.CanReach(edifice, PathEndMode.OnCell, Danger.Some)) continue;

                int d = edifice.Position.DistanceToSquared(nearestSpot.Position);
                if (d < chairDistSq)
                {
                    chairDistSq = d;
                    bestChair = edifice;
                }
            }

            if (bestChair != null)
            {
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

        private static bool IsChairOccupiedOrTargeted(Pawn seeker, Building chair)
        {
            Map map = seeker.Map;
            IntVec3 cell = chair.Position;

            // Check if another pawn is already standing/sitting on this chair
            List<Thing> thingsAtCell = map.thingGrid.ThingsListAtFast(cell);
            for (int i = 0; i < thingsAtCell.Count; i++)
            {
                if (thingsAtCell[i] is Pawn other && other != seeker && !other.Dead)
                {
                    return true;
                }
            }

            // Check if another pawn is already walking to this exact chair
            if (map.reservationManager.IsReserved(chair))
            {
                return true;
            }

            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn other = pair.Key;
                    if (other == null || other == seeker || other.Dead || !other.Spawned) continue;
                    Job curJob = other.CurJob;
                    if (curJob != null && curJob.targetA.Cell == cell)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
