using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using Verse;

namespace Hospital
{
    /// <summary>
    /// Voluntary blood donation medical operation: draws 1 HemogenPack (Biotech) or
    /// Hospital_BloodBag (fallback) from a healthy donor and applies temporary BloodLoss.
    /// </summary>
    public class Recipe_DonateBlood : Recipe_Surgery
    {
        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (!BloodTransfusionUtility.IsEnabled) return false;
            if (!(thing is Pawn pawn) || pawn.Dead || !pawn.RaceProps.IsFlesh || !pawn.health.CanBleed) return false;
            if (BloodTransfusionUtility.GetBloodLossSeverity(pawn) >= 0.45f) return false;
            return base.AvailableOnNow(thing, part);
        }

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            if (pawn == null || pawn.Dead || pawn.Map == null) return;

            ThingDef packDef = BloodTransfusionUtility.GetPreferredBloodPackDef();
            if (packDef == null) return;

            Hediff bloodLoss = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
            if (bloodLoss != null)
            {
                bloodLoss.Severity += 0.35f;
            }
            else
            {
                bloodLoss = HediffMaker.MakeHediff(HediffDefOf.BloodLoss, pawn);
                bloodLoss.Severity = 0.35f;
                pawn.health.AddHediff(bloodLoss);
            }

            Thing pack = ThingMaker.MakeThing(packDef);
            pack.stackCount = 1;
            GenPlace.TryPlaceThing(pack, pawn.Position, pawn.Map, ThingPlaceMode.Near);

            Messages.Message(
                "HospitalBloodDonatedMessage".Translate(pawn.NameFullColored, pack.LabelCap),
                pawn,
                MessageTypeDefOf.PositiveEvent,
                historical: false);
        }
    }
}
