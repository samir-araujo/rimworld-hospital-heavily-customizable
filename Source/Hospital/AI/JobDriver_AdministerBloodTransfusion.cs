using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Administers a blood pack (HemogenPack or Hospital_BloodBag) to stabilize BloodLoss
    /// anywhere: in bed, in the waiting room, in combat, or in the field.
    /// If TargetC is a valid bed (field rescue mode), immediately follows up by rescuing
    /// the stabilized patient into that bed.
    /// </summary>
    public class JobDriver_AdministerBloodTransfusion : JobDriver
    {
        private const TargetIndex PatientInd = TargetIndex.A;
        private const TargetIndex PackInd = TargetIndex.B;
        private const TargetIndex RescueBedInd = TargetIndex.C;

        private Pawn Patient => job.GetTarget(PatientInd).Pawn;
        private Thing BloodPack => job.GetTarget(PackInd).Thing;
        private Building_Bed RescueBed => job.GetTarget(RescueBedInd).Thing as Building_Bed;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (Patient == null || BloodPack == null) return false;
            if (!pawn.Reserve(Patient, job, 1, -1, null, errorOnFailed)) return false;

            bool inInventory = BloodPack.ParentHolder == pawn.inventory;
            if (!inInventory && !pawn.Reserve(BloodPack, job, 1, 1, null, errorOnFailed))
            {
                return false;
            }
            return true;
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(PatientInd);
            this.FailOn(() => Patient == null || Patient.Dead);

            bool inInventory = BloodPack != null && BloodPack.ParentHolder == pawn.inventory;
            if (!inInventory)
            {
                yield return Toils_Goto.GotoThing(PackInd, PathEndMode.ClosestTouch)
                    .FailOnDespawnedNullOrForbidden(PackInd);
                yield return Toils_Haul.StartCarryThing(PackInd, putRemainderInQueue: false, subtractNumTakenFromJobCount: false);
            }

            yield return Toils_Goto.GotoThing(PatientInd, PathEndMode.Touch);

            Toil transfuseWait = Toils_General.Wait(150, PatientInd)
                .WithProgressBarToilDelay(PatientInd)
                .FailOnCannotTouch(PatientInd, PathEndMode.Touch);
            yield return transfuseWait;

            Toil apply = ToilMaker.MakeToil("ApplyBloodTransfusion");
            apply.initAction = delegate
            {
                Thing packToUse = pawn.carryTracker?.CarriedThing;
                if (!BloodTransfusionUtility.IsBloodPack(packToUse))
                {
                    packToUse = BloodPack;
                }

                BloodTransfusionUtility.ApplyTransfusion(pawn, Patient, packToUse);

                // Field rescue follow-up: if a rescue bed was queued and patient is still downed, carry them to bed now
                Building_Bed bed = RescueBed;
                if (bed != null && !bed.Destroyed && Patient != null && !Patient.Dead && Patient.Downed && !Patient.InBed())
                {
                    Job rescueJob = JobMaker.MakeJob(JobDefOf.Rescue, Patient, bed);
                    rescueJob.count = 1;
                    pawn.jobs.jobQueue.EnqueueFirst(rescueJob);
                }
            };
            apply.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return apply;
        }
    }
}
