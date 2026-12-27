using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital.Utilities
{
    public static class BloodTransfusionUtility
    {
        public const float BloodLossReductionPerPack = 0.35f;
        public const float EnrichedBloodLossReductionPerPack = 0.60f;
        private static ThingDef hemogenPackDef;
        private static ThingDef fallbackBloodBagDef;
        private static ThingDef enrichedBloodBagDef;

        public static bool IsEnabled => HospitalMod.Settings.EnableBloodTransfusions;

        public static ThingDef GetEnrichedBloodBagDef()
        {
            return enrichedBloodBagDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_EnrichedBloodBag");
        }

        public static ThingDef GetFallbackBloodBagDef()
        {
            return fallbackBloodBagDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_BloodBag");
        }

        public static ThingDef GetPreferredBloodPackDef()
        {
            if (ModsConfig.BiotechActive)
            {
                hemogenPackDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("HemogenPack");
                if (hemogenPackDef != null)
                {
                    return hemogenPackDef;
                }
            }
            return GetFallbackBloodBagDef();
        }

        public static bool IsBloodPack(Thing t)
        {
            if (t == null || t.Destroyed) return false;
            ThingDef def = t.def;
            if (def == null) return false;
            if (def.defName == "HemogenPack" || def.defName == "Hospital_BloodBag" || def.defName == "Hospital_EnrichedBloodBag")
            {
                return true;
            }
            return false;
        }

        public static float GetBloodLossSeverity(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return 0f;
            Hediff bloodLoss = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
            return bloodLoss != null ? bloodLoss.Severity : 0f;
        }

        public static bool NeedsTransfusion(Pawn pawn, float minSeverity = 0.05f)
        {
            if (pawn == null || pawn.Dead || !pawn.RaceProps.IsFlesh || !pawn.health.CanBleed) return false;
            return GetBloodLossSeverity(pawn) >= minSeverity;
        }

        public static Thing FindClosestBloodPack(Pawn doctor)
        {
            if (doctor == null || doctor.Map == null) return null;

            // 1. Check doctor's own inventory first (crucial for combat field tending)
            if (doctor.inventory?.innerContainer != null)
            {
                for (int i = 0; i < doctor.inventory.innerContainer.Count; i++)
                {
                    Thing item = doctor.inventory.innerContainer[i];
                    if (IsBloodPack(item))
                    {
                        return item;
                    }
                }
            }

            // 2. Search map for enriched blood bag first (if Pharmacy enabled), then preferred pack, then fallback
            if (HospitalMod.Settings.EnableHospitalPharmacy)
            {
                ThingDef enriched = GetEnrichedBloodBagDef();
                if (enriched != null)
                {
                    Thing found = GenClosest.ClosestThingReachable(
                        doctor.Position,
                        doctor.Map,
                        ThingRequest.ForDef(enriched),
                        PathEndMode.ClosestTouch,
                        TraverseParms.For(doctor),
                        validator: t => !t.IsForbidden(doctor) && doctor.CanReserve(t));
                    if (found != null) return found;
                }
            }

            ThingDef primary = GetPreferredBloodPackDef();
            if (primary != null)
            {
                Thing found = GenClosest.ClosestThingReachable(
                    doctor.Position,
                    doctor.Map,
                    ThingRequest.ForDef(primary),
                    PathEndMode.ClosestTouch,
                    TraverseParms.For(doctor),
                    validator: t => !t.IsForbidden(doctor) && doctor.CanReserve(t));
                if (found != null) return found;
            }

            ThingDef fallback = GetFallbackBloodBagDef();
            if (fallback != null && fallback != primary)
            {
                Thing found = GenClosest.ClosestThingReachable(
                    doctor.Position,
                    doctor.Map,
                    ThingRequest.ForDef(fallback),
                    PathEndMode.ClosestTouch,
                    TraverseParms.For(doctor),
                    validator: t => !t.IsForbidden(doctor) && doctor.CanReserve(t));
                if (found != null) return found;
            }

            return null;
        }

        public static void ApplyTransfusion(Pawn doctor, Pawn target, Thing pack)
        {
            if (target == null || target.Dead || target.health?.hediffSet == null) return;

            bool isEnriched = pack != null && pack.def != null && pack.def.defName == "Hospital_EnrichedBloodBag";
            float reduction = isEnriched ? EnrichedBloodLossReductionPerPack : BloodLossReductionPerPack;

            Hediff bloodLoss = target.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
            if (bloodLoss != null)
            {
                bloodLoss.Severity = Mathf.Max(0f, bloodLoss.Severity - reduction);
                if (bloodLoss.Severity <= 0.001f)
                {
                    target.health.RemoveHediff(bloodLoss);
                }
                target.health.hediffSet.DirtyCache();
                target.health.CheckForStateChange(null, bloodLoss);
            }

            string packLabel = pack != null ? pack.def.LabelCap.ToString() : "Blood";

            // Bill hospital patients for the blood pack used
            if (target.IsPatient(out HospitalMapComponent hospital) && pack != null)
            {
                float markup = 1f + HospitalMod.Settings.SupplyMarkupPercent;
                float cost = Mathf.Clamp(pack.MarketValue * 1.4f, 15f, 120f) * markup;
                target.AddToBill(hospital, cost);
            }

            // Consume 1 pack
            if (pack != null && !pack.Destroyed)
            {
                if (pack.stackCount > 1)
                {
                    pack.SplitOff(1).Destroy();
                }
                else
                {
                    pack.Destroy();
                }
            }

            if (target.Map != null)
            {
                MoteMaker.ThrowText(
                    target.DrawPos,
                    target.Map,
                    "HospitalFloatTransfusion".Translate(),
                    new Color(1f, 0.35f, 0.35f),
                    3.5f);
            }

            string doctorName = doctor != null ? doctor.LabelShortCap : "HospitalSurgeonFallback".Translate().ToString();
            Messages.Message(
                "HospitalTransfusionDoneMessage".Translate(doctorName, target.NameFullColored, packLabel),
                target,
                MessageTypeDefOf.PositiveEvent,
                historical: false);
        }
    }
}
