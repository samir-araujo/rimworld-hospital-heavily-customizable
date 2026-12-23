using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Adds right-click options (both drafted in combat and undrafted) to administer a blood
    /// transfusion on the spot, or to stabilize in the field and immediately rescue to a bed.
    /// </summary>
    public class FloatMenuOptionProvider_BloodTransfusion : FloatMenuOptionProvider
    {
        private static JobDef transfusionJobDef;

        public override bool Drafted => true;
        public override bool Undrafted => true;
        public override bool Multiselect => false;

        public override bool AppliesInt(FloatMenuContext context)
        {
            return BloodTransfusionUtility.IsEnabled;
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
        {
            if (!BloodTransfusionUtility.IsEnabled) yield break;
            Pawn doctor = context.FirstSelectedPawn;
            if (doctor == null || clickedPawn == null || doctor == clickedPawn) yield break;
            if (doctor.Faction != Faction.OfPlayer || clickedPawn.Dead || !clickedPawn.Spawned) yield break;
            if (clickedPawn.HostileTo(Faction.OfPlayer) && !clickedPawn.IsPatient(out _) && !clickedPawn.IsPrisonerOfColony) yield break;
            if (doctor.WorkTagIsDisabled(WorkTags.Caring)) yield break;

            float bloodLoss = BloodTransfusionUtility.GetBloodLossSeverity(clickedPawn);
            float bleedRate = clickedPawn.health?.hediffSet?.BleedRateTotal ?? 0f;
            if ((bloodLoss < 0.01f && bleedRate <= 0f) || !clickedPawn.RaceProps.IsFlesh || !clickedPawn.health.CanBleed) yield break;

            Thing pack = BloodTransfusionUtility.FindClosestBloodPack(doctor);
            string pctText = bloodLoss.ToString("0%");

            if (pack == null)
            {
                yield return new FloatMenuOption(
                    "HospitalFloatMenuNoBloodPack".Translate(clickedPawn.LabelShortCap, pctText),
                    null);
                yield break;
            }

            transfusionJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_AdministerBloodTransfusion");
            if (transfusionJobDef == null) yield break;

            // Option 1: Stabilize on the spot (bedside, waiting room, or mid-combat)
            yield return FloatMenuUtility.DecoratePrioritizedTask(
                new FloatMenuOption(
                    "HospitalFloatMenuTransfuseNow".Translate(clickedPawn.LabelShortCap, pctText, pack.def.LabelCap),
                    delegate
                    {
                        Job job = JobMaker.MakeJob(transfusionJobDef, clickedPawn, pack);
                        job.count = 1;
                        doctor.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                    },
                    MenuOptionPriority.RescueOrCapture,
                    null,
                    clickedPawn),
                doctor,
                clickedPawn);

            // Option 2: Field transfusion + immediate rescue for downed pawns outside a bed
            if (clickedPawn.Downed && !clickedPawn.InBed())
            {
                Building_Bed bed = RestUtility.FindBedFor(clickedPawn, doctor, checkSocialProperness: false, guestStatus: clickedPawn.GuestStatus);
                if (bed != null && doctor.CanReserve(bed))
                {
                    yield return FloatMenuUtility.DecoratePrioritizedTask(
                        new FloatMenuOption(
                            "HospitalFloatMenuFieldTransfuseAndRescue".Translate(clickedPawn.LabelShortCap, pctText),
                            delegate
                            {
                                Job job = JobMaker.MakeJob(transfusionJobDef, clickedPawn, pack, bed);
                                job.count = 1;
                                doctor.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                            },
                            MenuOptionPriority.RescueOrCapture,
                            null,
                            clickedPawn),
                        doctor,
                        clickedPawn);
                }
            }
        }
    }
}
