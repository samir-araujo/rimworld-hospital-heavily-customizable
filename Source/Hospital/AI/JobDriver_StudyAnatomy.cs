using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Colonists with Medical skill below the soft cap (level 12) who can actually gain Medical XP
    /// can train Medical skill at the Anatomy Study Desk during downtime.
    /// </summary>
    public class JobDriver_StudyAnatomy : JobDriver
    {
        private const int MaxConsecutiveZeroXpTicks = 10;
        private int consecutiveZeroXpTicks;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => !WorkGiver_TrainMedicine.CanLearnAtAnatomyDesk(pawn, out _));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil study = ToilMaker.MakeToil("StudyAnatomy");
            study.initAction = delegate
            {
                consecutiveZeroXpTicks = 0;
            };
            study.tickAction = delegate
            {
                Pawn actor = study.actor;
                if (!WorkGiver_TrainMedicine.CanLearnAtAnatomyDesk(actor, out _))
                {
                    ReadyForNextToil();
                    return;
                }

                SkillRecord med = actor.skills.GetSkill(SkillDefOf.Medicine);
                float xpBefore = med.XpTotalEarned;
                int levelBefore = med.levelInt;

                actor.skills.Learn(SkillDefOf.Medicine, 0.22f);

                // Runtime safeguard: if an external mod/patch blocks SkillRecord.Learn without zeroing LearnRateFactor,
                // stop wasting this pawn's time and temporarily exclude them from the desk.
                if (med.levelInt <= levelBefore && med.XpTotalEarned <= xpBefore)
                {
                    consecutiveZeroXpTicks++;
                    if (consecutiveZeroXpTicks >= MaxConsecutiveZeroXpTicks)
                    {
                        WorkGiver_TrainMedicine.MarkPawnCannotGainXp(actor);
                        EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                }
                else
                {
                    consecutiveZeroXpTicks = 0;
                }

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
        private const int NoXpBlockDurationTicks = 60000;
        private static readonly Dictionary<int, int> NoXpBlockedUntilTick = new Dictionary<int, int>();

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

        public static void MarkPawnCannotGainXp(Pawn pawn)
        {
            if (pawn == null) return;
            int now = Find.TickManager?.TicksGame ?? 0;
            NoXpBlockedUntilTick[pawn.thingIDNumber] = now + NoXpBlockDurationTicks;

            if (HospitalMod.Settings?.EnableDebugLogging == true)
            {
                Log.Message($"[Hospital] Blocking {pawn.LabelShortCap} from Anatomy Study Desk for 1 day: gained 0 Medical XP while studying.");
            }
        }

        public static bool CanLearnAtAnatomyDesk(Pawn pawn, out string failReasonKey)
        {
            failReasonKey = null;
            if (pawn == null || pawn.Dead || pawn.Faction != Faction.OfPlayer)
            {
                failReasonKey = "HospitalAnatomyCannotLearn";
                return false;
            }

            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike || pawn.RaceProps.IsMechanoid || pawn.IsColonyMech)
            {
                failReasonKey = "HospitalAnatomyCannotLearn";
                return false;
            }

            if (pawn.skills == null)
            {
                failReasonKey = "HospitalAnatomyCannotLearn";
                return false;
            }

            SkillRecord med = pawn.skills.GetSkill(SkillDefOf.Medicine);
            if (med == null || med.TotallyDisabled || med.PermanentlyDisabled)
            {
                failReasonKey = "HospitalAnatomyCannotLearn";
                return false;
            }

            if (med.Level >= HospitalAcademy.TrainingSoftCapLevel || med.levelInt >= 20)
            {
                failReasonKey = "HospitalAnatomyMaxLevel";
                return false;
            }

            if (pawn.GetStatValue(StatDefOf.GlobalLearningFactor) <= 0f || med.LearnRateFactor(direct: false) <= 0f)
            {
                failReasonKey = "HospitalAnatomyCannotLearn";
                return false;
            }

            if (NoXpBlockedUntilTick.TryGetValue(pawn.thingIDNumber, out int untilTick))
            {
                int now = Find.TickManager?.TicksGame ?? 0;
                if (now < untilTick && untilTick - now <= NoXpBlockDurationTicks)
                {
                    failReasonKey = "HospitalAnatomyCannotLearn";
                    return false;
                }
                NoXpBlockedUntilTick.Remove(pawn.thingIDNumber);
            }

            return true;
        }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!HospitalAcademy.IsEnabled) return true;
            if (pawn == null || pawn.Faction != Faction.OfPlayer) return true;
            if (!forced && !CanLearnAtAnatomyDesk(pawn, out _)) return true;
            return false;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!HospitalAcademy.IsEnabled || t == null || t.IsForbidden(pawn)) return false;
            if (!CanLearnAtAnatomyDesk(pawn, out string failReasonKey))
            {
                if (forced && !failReasonKey.NullOrEmpty())
                {
                    JobFailReason.Is(failReasonKey.Translate());
                }
                return false;
            }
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
