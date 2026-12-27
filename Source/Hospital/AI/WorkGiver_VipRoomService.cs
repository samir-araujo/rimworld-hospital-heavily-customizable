using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// VIP Room Service: Receptionists (or Nurses when no Receptionist is scheduled) deliver
    /// fine/lavish meals directly to VIP patients resting in Private Rooms or VIP Suites.
    /// </summary>
    public class WorkGiver_VipRoomService : WorkGiver_Scanner
    {
        private static JobDef serviceJobDef;
        private const int ServiceCooldownTicks = 25000; // ~10 in-game hours

        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!HospitalMod.Settings.EnableRoomTiersAndWards) return true;
            if (pawn?.Map == null) return true;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients == null || hospital.Patients.Count == 0) return true;
            if (hospital.StaffSchedule != null && !forced
                && !hospital.StaffSchedule.ShouldPawnPerformRoleJob(pawn, pawn.Map, HospitalStaffRole.Receptionist, HospitalStaffRole.Nurse))
            {
                return true;
            }
            return false;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient) || patient == pawn || patient.Dead || !patient.InBed()) return false;
            if (!patient.IsPatient(out HospitalMapComponent hospital)) return false;
            if (!hospital.GetPatientData(patient, out PatientData data) || data == null || data.Dismissed || !data.IsVip) return false;
            if (data.LastBedClass == HospitalBedClass.StandardWard) return false;

            int now = Find.TickManager.TicksGame;
            bool hungry = patient.needs?.food != null && patient.needs.food.CurLevelPercentage < 0.72f;
            if (!forced && !hungry && now - data.LastVipRoomServiceTick < ServiceCooldownTicks) return false;
            if (!forced && now - data.LastVipRoomServiceTick < 6000) return false;

            if (!pawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Some, 1, -1, null, forced)) return false;
            return FindVipMeal(pawn) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Thing meal = FindVipMeal(pawn);
            if (meal == null) return null;
            serviceJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_VipRoomService");
            if (serviceJobDef == null) return null;
            Job job = JobMaker.MakeJob(serviceJobDef, t, meal);
            job.count = 1;
            return job;
        }

        private static Thing FindVipMeal(Pawn pawn)
        {
            return GenClosest.ClosestThingReachable(
                pawn.Position,
                pawn.Map,
                ThingRequest.ForGroup(ThingRequestGroup.FoodSourceNotPlantOrTree),
                PathEndMode.ClosestTouch,
                TraverseParms.For(pawn),
                9999f,
                t => t.def.IsIngestible
                    && t.def.ingestible != null
                    && t.def.ingestible.preferability >= FoodPreferability.MealFine
                    && !t.IsForbidden(pawn)
                    && pawn.CanReserve(t));
        }
    }

    public class JobDriver_VipRoomService : JobDriver
    {
        private Pawn Patient => TargetThingA as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(TargetB, job, 1, 1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.B)
                .FailOnSomeonePhysicallyInteracting(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B, putRemainderInQueue: false, subtractNumTakenFromJobCount: false)
                .FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil serve = Toils_General.Wait(110);
            serve.WithProgressBarToilDelay(TargetIndex.A);
            serve.AddFinishAction(delegate
            {
                if (Patient == null || Patient.Dead || Map == null) return;
                Thing carried = pawn.carryTracker?.CarriedThing;
                float mealValue = carried != null ? carried.MarketValue : 20f;
                if (carried != null)
                {
                    if (carried.stackCount > 1) carried.SplitOff(1).Destroy();
                    else carried.Destroy();
                }

                if (Patient.needs?.food != null)
                {
                    Patient.needs.food.CurLevel = Patient.needs.food.MaxLevel;
                }

                HospitalMapComponent hospital = Map.GetComponent<HospitalMapComponent>();
                if (hospital != null && hospital.GetPatientData(Patient, out PatientData data) && data != null)
                {
                    data.LastVipRoomServiceTick = Find.TickManager.TicksGame;
                    data.ReceptionConfidenceBonus = Mathf.Min(0.16f, data.ReceptionConfidenceBonus + 0.04f);
                    float markup = 1f + HospitalMod.Settings.SupplyMarkupPercent;
                    Patient.AddToBill(hospital, Mathf.Clamp(mealValue * 1.6f, 15f, 95f) * markup);
                }

                HospitalVisualOverlay.TryEmitBubble(Patient, HospitalBubbleType.Beauty, bypassCooldown: true);
            });
            yield return serve;
        }
    }

    /// <summary>
    /// Security Patrol: Colonists scheduled on the Security shift patrol hospital wards,
    /// reception, and VIP suites so Security staff stay active inside the hospital.
    /// </summary>
    public class WorkGiver_HospitalSecurityPatrol : WorkGiver_Scanner
    {
        private static JobDef patrolJobDef;

        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!HospitalStaffSchedule.IsEnabled || pawn?.Map == null) return true;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.StaffSchedule == null) return true;
            return hospital.StaffSchedule.GetCurrentRole(pawn, pawn.Map) != HospitalStaffRole.Security;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (t == null || !t.Spawned || t.IsForbidden(pawn)) return false;
            bool isHospitalAnchor = t is Building_HospitalReceptionDesk
                || (t is Building_Bed bed && bed.Medical && bed.TryGetComp<CompHospitalBed>()?.Hospital == true);
            if (!isHospitalAnchor) return false;
            return pawn.CanReach(t, PathEndMode.Touch, Danger.Some);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            patrolJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_SecurityPatrol");
            if (patrolJobDef == null) return null;
            IntVec3 cell = CellFinder.RandomClosewalkCellNear(t.Position, pawn.Map, 3);
            if (!cell.IsValid) cell = t.Position;
            return JobMaker.MakeJob(patrolJobDef, cell);
        }
    }

    public class JobDriver_HospitalSecurityPatrol : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            yield return Toils_General.Wait(300);
        }
    }
}
