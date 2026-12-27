using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital
{
    public static class PharmacyUtility
    {
        private static ThingDef calmingShotDef;
        private static ThingDef immunitySerumDef;
        private static HediffDef calmingSedationDef;
        private static HediffDef immunityBoostDef;

        public static bool IsEnabled => HospitalMod.Settings.EnableHospitalPharmacy;

        public static ThingDef CalmingShotDef =>
            calmingShotDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_CalmingShot");

        public static ThingDef ImmunitySerumDef =>
            immunitySerumDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_ImmunitySerum");

        public static HediffDef CalmingSedationDef =>
            calmingSedationDef ??= DefDatabase<HediffDef>.GetNamedSilentFail("Hospital_CalmingSedation");

        public static HediffDef ImmunityBoostDef =>
            immunityBoostDef ??= DefDatabase<HediffDef>.GetNamedSilentFail("Hospital_ImmunitySerumBoost");

        public static bool NeedsImmunitySerum(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.health?.hediffSet == null) return false;
            HediffDef boost = ImmunityBoostDef;
            if (boost != null && pawn.health.hediffSet.HasHediff(boost)) return false;

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null || !h.def.makesSickThought) continue;
                HediffComp_Immunizable imm = h.TryGetComp<HediffComp_Immunizable>();
                if (imm != null && imm.Immunity < 0.92f && h.Severity >= 0.25f)
                {
                    return true;
                }
            }
            return false;
        }

        public static Thing FindClosestItem(Pawn worker, ThingDef def)
        {
            if (worker?.Map == null || def == null) return null;
            return GenClosest.ClosestThingReachable(
                worker.Position,
                worker.Map,
                ThingRequest.ForDef(def),
                PathEndMode.ClosestTouch,
                TraverseParms.For(worker),
                validator: t => !t.IsForbidden(worker) && worker.CanReserve(t));
        }

        public static void ApplyImmunitySerum(Pawn doctor, Pawn target, Thing serum)
        {
            if (target == null || target.Dead || target.health == null) return;
            HediffDef boost = ImmunityBoostDef;
            if (boost != null)
            {
                Hediff existing = target.health.hediffSet.GetFirstHediffOfDef(boost);
                if (existing != null)
                {
                    existing.Severity = 1f;
                }
                else
                {
                    target.health.AddHediff(boost);
                }
            }

            if (target.IsPatient(out HospitalMapComponent hospital) && serum != null)
            {
                float markup = 1f + HospitalMod.Settings.SupplyMarkupPercent;
                float cost = Mathf.Clamp(serum.MarketValue * 1.25f, 30f, 160f) * markup;
                target.AddToBill(hospital, cost);
            }

            ConsumeOne(serum);

            if (target.Map != null)
            {
                MoteMaker.ThrowText(target.DrawPos, target.Map, "HospitalFloatImmunitySerum".Translate(), new Color(0.35f, 0.92f, 0.55f), 3.2f);
                HospitalVisualOverlay.TryEmitBubble(target, HospitalBubbleType.Happy);
            }
        }

        public static void ConsumeOne(Thing item)
        {
            if (item == null || item.Destroyed) return;
            if (item.stackCount > 1)
            {
                item.SplitOff(1).Destroy();
            }
            else
            {
                item.Destroy();
            }
        }
    }

    public class WorkGiver_AdministerImmunitySerum : WorkGiver_Scanner
    {
        private static JobDef serumJobDef;

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!PharmacyUtility.IsEnabled || (!HospitalMod.Settings.AutoAdministerImmunitySerum && !forced)) return true;
            if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return true;
            if (PharmacyUtility.ImmunitySerumDef == null) return true;
            return pawn.Map.listerThings.ThingsOfDef(PharmacyUtility.ImmunitySerumDef).Count == 0;
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null) yield break;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    if (p != null && !pair.Value.Dismissed && !p.Dead && p.Spawned && PharmacyUtility.NeedsImmunitySerum(p))
                    {
                        yield return p;
                    }
                }
            }

            List<Pawn> colonists = pawn.Map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn c = colonists[i];
                if (c != null && !c.Dead && c.InBed() && PharmacyUtility.NeedsImmunitySerum(c))
                {
                    yield return c;
                }
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn target) || target == pawn || target.Dead || !target.Spawned) return false;
            if (target.IsForbidden(pawn)) return false;
            if (!PharmacyUtility.NeedsImmunitySerum(target)) return false;
            if (!pawn.CanReserveAndReach(target, PathEndMode.Touch, Danger.Some, 1, -1, null, forced)) return false;
            return PharmacyUtility.FindClosestItem(pawn, PharmacyUtility.ImmunitySerumDef) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn target)) return null;
            Thing serum = PharmacyUtility.FindClosestItem(pawn, PharmacyUtility.ImmunitySerumDef);
            if (serum == null) return null;
            serumJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_AdministerImmunitySerum");
            if (serumJobDef == null) return null;

            Job job = JobMaker.MakeJob(serumJobDef, target, serum);
            job.count = 1;
            return job;
        }
    }

    public class JobDriver_AdministerImmunitySerum : JobDriver
    {
        private Pawn Patient => (Pawn)job.targetA.Thing;
        private Thing Serum => job.targetB.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Patient, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(Serum, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOnDestroyedOrNull(TargetIndex.B);
            this.FailOn(() => Patient.Dead);

            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(90).WithProgressBarToilDelay(TargetIndex.A);

            Toil apply = new Toil();
            apply.initAction = delegate
            {
                PharmacyUtility.ApplyImmunitySerum(pawn, Patient, Serum);
            };
            apply.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return apply;
        }
    }
}
