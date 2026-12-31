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
        private static JobDef checkInJobDef;
        private static JobDef vendingJobDef;
        private static ThingDef vendingThingDef;

        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Downed || !pawn.IsPatient(out HospitalMapComponent hospital))
            {
                return null;
            }

            hospital.GetPatientData(pawn, out PatientData data);

            // Phase 2: Reception Check-In for newly arrived patients when a Reception Desk exists
            bool bleedingBypass = HospitalMod.Settings.EmergenciesBypassReception
                && (pawn.health?.hediffSet?.BleedRateTotal ?? 0f) > 0.35f;
            if (HospitalMod.Settings.EnableClinicalStagingAndReception
                && data != null
                && !data.CheckedInAtReception
                && !pawn.InBed()
                && !bleedingBypass)
            {
                Building_HospitalReceptionDesk desk = WorkGiver_ReceptionCheckIn.FindReceptionDesk(pawn.Map);
                if (desk != null && pawn.CanReach(desk.PatientStandCell, PathEndMode.OnCell, Danger.Some))
                {
                    checkInJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_PatientCheckIn");
                    if (checkInJobDef != null)
                    {
                        Job checkIn = JobMaker.MakeJob(checkInJobDef, desk);
                        checkIn.expiryInterval = 700;
                        return checkIn;
                    }
                }
                else
                {
                    // Clean fallback: no reachable reception desk -> skip check-in
                    data.CheckedInAtReception = true;
                }
            }

            bool isActiveRehab = data != null
                && data.Type == PatientType.Rehab
                && GenDate.TicksGame < data.RehabStayEndTick;
            bool hasPendingSurgery = data != null && data.HasPendingSurgeryBill;
            bool needsHospitalBed = isActiveRehab
                || hasPendingSurgery
                || pawn.health.surgeryBills.Count > 0
                || pawn.health.HasHediffsNeedingTend()
                || HealthAIUtility.ShouldSeekMedicalRest(pawn);

            // Never pull a patient out of a hospital bed to go sit in the waiting room.
            if (pawn.InBed())
            {
                Building_Bed currentBed = pawn.CurrentBed();
                CompHospitalBed currentComp = currentBed?.TryGetComp<CompHospitalBed>();
                if (needsHospitalBed && currentBed != null && currentBed.Medical && currentComp != null && currentComp.Hospital)
                {
                    Job keepLaying = JobMaker.MakeJob(JobDefOf.LayDown, currentBed);
                    keepLaying.expiryInterval = 2500;
                    return keepLaying;
                }
                return null;
            }

            // Always prefer an open hospital bed over the waiting room.
            // This also brings seated waiting-room patients back to bed as soon as one opens up.
            if (needsHospitalBed)
            {
                Building_Bed availableBed = RestUtility.FindBedFor(pawn, pawn, checkSocialProperness: false, guestStatus: pawn.GuestStatus);
                if (availableBed != null && availableBed.Medical && pawn.CanReserveAndReach(availableBed, PathEndMode.OnCell, Danger.Some))
                {
                    CompHospitalBed bedComp = availableBed.TryGetComp<CompHospitalBed>();
                    if (bedComp != null && bedComp.Hospital)
                    {
                        Job layJob = JobMaker.MakeJob(JobDefOf.LayDown, availableBed);
                        layJob.expiryInterval = 2500;
                        return layJob;
                    }
                }
            }

            // Phase 2: Non-VIP patients waiting in the lobby can buy snacks/drinks from a nearby Vending Machine
            if (data != null && !data.IsVip && pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.78f)
            {
                int now = Find.TickManager.TicksGame;
                if (now - data.LastVendingPurchaseTick > 8000)
                {
                    Building_HospitalVendingMachine vm = FindNearestUsableVendingMachine(pawn);
                    if (vm != null)
                    {
                        vendingJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_UseVendingMachine");
                        if (vendingJobDef != null)
                        {
                            return JobMaker.MakeJob(vendingJobDef, vm);
                        }
                    }
                }
            }

            // Phase 5: Ambulatory patients waiting or in Rehab can visit the Sanctuary / Chapel for spiritual peace
            if (HospitalSanctuaryUtility.IsEnabled && data != null)
            {
                int nowSanctuary = Find.TickManager.TicksGame;
                if (nowSanctuary - data.LastSanctuaryVisitTick > 15000 && Rand.Chance(0.28f))
                {
                    Job prayJob = HospitalSanctuaryUtility.TryMakePrayJob(pawn);
                    if (prayJob != null)
                    {
                        data.LastSanctuaryVisitTick = nowSanctuary;
                        return prayJob;
                    }
                }
            }

            // Medical Spa (Hot Tub / Ofuro) & Clinical Sauna relaxation for ambulatory waiting/recovering/VIP patients
            if (data != null && data.RestraintState == RestraintState.None && Rand.Chance(0.22f))
            {
                Job spaOrSauna = HospitalSpaUtility.TryMakeSpaOrSaunaJob(pawn);
                if (spaOrSauna != null) return spaOrSauna;
            }

            // Phase 2: Specialized Waiting Rooms (with profile/case filters and automatic overflow)
            Building nearestSpot = WaitingRoomUtility.FindBestWaitingSpotFor(pawn, data);
            if (nearestSpot == null) return null;

            // If already seated on a chair near the waiting spot, wait briefly and re-check for free beds
            Building currentEdifice = pawn.Position.GetEdifice(pawn.Map);
            if (currentEdifice != null
                && currentEdifice.def?.building != null
                && currentEdifice.def.building.isSittable
                && currentEdifice.Position.DistanceToSquared(nearestSpot.Position) <= 100)
            {
                Job waitSeated = JobMaker.MakeJob(JobDefOf.Wait, 200);
                waitSeated.checkOverrideOnExpire = true;
                return waitSeated;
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
                goSit.expiryInterval = 400;
                return goSit;
            }

            // Otherwise stay near the waiting spot
            if (nearestSpot.Position.DistanceToSquared(pawn.Position) > 25)
            {
                IntVec3 targetCell = CellFinder.RandomClosewalkCellNear(nearestSpot.Position, pawn.Map, 3);
                if (targetCell.IsValid && pawn.CanReach(targetCell, PathEndMode.OnCell, Danger.Some))
                {
                    Job goWait = JobMaker.MakeJob(JobDefOf.Goto, targetCell);
                    goWait.expiryInterval = 400;
                    return goWait;
                }
            }

            Job waitStanding = JobMaker.MakeJob(JobDefOf.Wait, 200);
            waitStanding.checkOverrideOnExpire = true;
            return waitStanding;
        }

        public static Building_HospitalVendingMachine FindUsableVendingMachine(Pawn pawn)
        {
            return FindNearestUsableVendingMachine(pawn);
        }

        private static Building_HospitalVendingMachine FindNearestUsableVendingMachine(Pawn pawn)
        {
            if (pawn?.Map == null) return null;
            vendingThingDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_VendingMachine");
            if (vendingThingDef == null) return null;

            List<Building> list = pawn.Map.listerBuildings.AllBuildingsColonistOfDef(vendingThingDef);
            if (list == null || list.Count == 0) return null;

            Building_HospitalVendingMachine best = null;
            int bestDistSq = int.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is Building_HospitalVendingMachine vm) || !vm.Spawned || vm.IsBurning() || !vm.CanDispense) continue;
                int dSq = vm.Position.DistanceToSquared(pawn.Position);
                if (dSq < bestDistSq && dSq <= 1600 && pawn.CanReserveAndReach(vm, PathEndMode.InteractionCell, Danger.Some))
                {
                    bestDistSq = dSq;
                    best = vm;
                }
            }
            return best;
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
