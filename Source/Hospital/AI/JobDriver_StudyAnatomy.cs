using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Colonists with Medical skill below the soft cap (level 12) can train Medical skill
    /// at the Anatomy Study Desk during downtime.
    /// </summary>
    public class JobDriver_StudyAnatomy : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil study = ToilMaker.MakeToil("StudyAnatomy");
            study.tickAction = delegate
            {
                Pawn actor = study.actor;
                if (actor.skills == null)
                {
                    ReadyForNextToil();
                    return;
                }

                SkillRecord med = actor.skills.GetSkill(SkillDefOf.Medicine);
                if (med == null || med.Level >= HospitalAcademy.TrainingSoftCapLevel)
                {
                    ReadyForNextToil();
                    return;
                }

                actor.skills.Learn(SkillDefOf.Medicine, 0.22f);
                actor.GainComfortFromCellIfPossible(1, chairsOnly: true);
            };
            study.defaultCompleteMode = ToilCompleteMode.Delay;
            study.defaultDuration = 2500;
            study.WithEffect(EffecterDefOf.Research, TargetIndex.A);
            study.FailOnCannotTouch(TargetIndex.A, PathEndMode.InteractionCell);
            yield return study;
        }
    }

    public class WorkGiver_TrainMedicine : WorkGiver_Scanner
    {
        private static ThingDef deskDef;
        private static JobDef studyJobDef;

        public override ThingRequest PotentialWorkThingRequest
        {
            get
            {
                deskDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_AnatomyDesk");
                return deskDef != null ? ThingRequest.ForDef(deskDef) : ThingRequest.ForGroup(ThingRequestGroup.Nothing);
            }
        }

        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!HospitalAcademy.IsEnabled) return true;
            if (pawn == null || pawn.Faction != Faction.OfPlayer) return true;
            SkillRecord med = pawn.skills?.GetSkill(SkillDefOf.Medicine);
            if (med == null || med.TotallyDisabled || med.Level >= HospitalAcademy.TrainingSoftCapLevel) return true;
            return false;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!HospitalAcademy.IsEnabled || t == null || t.IsForbidden(pawn)) return false;
            return pawn.CanReserveAndReach(t, PathEndMode.InteractionCell, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            studyJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_StudyAnatomy");
            if (studyJobDef == null) return null;
            return JobMaker.MakeJob(studyJobDef, t);
        }
    }
}
