using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum InsuranceTier
    {
        Basic = 0,
        Intermediate = 1,
        Executive = 2,
        Premium = 3
    }

    public class FactionInsurancePlan : IExposable
    {
        public Faction Faction;
        public InsuranceTier Tier;
        public int StartTick;
        public int NextRenewalTick;
        public int CoveredCured;
        public int CoveredDied;
        public float RatingSum;
        public int RatingCount;
        public float TotalDiscountsGiven;

        public float AverageRating => RatingCount > 0 ? RatingSum / RatingCount : 0.75f;
        public float DaysUntilRenewal => Mathf.Max(0f, (NextRenewalTick - Find.TickManager.TicksGame) / 60000f);

        public void ExposeData()
        {
            Scribe_References.Look(ref Faction, "faction");
            Scribe_Values.Look(ref Tier, "tier", InsuranceTier.Basic);
            Scribe_Values.Look(ref StartTick, "startTick", 0);
            Scribe_Values.Look(ref NextRenewalTick, "nextRenewalTick", 0);
            Scribe_Values.Look(ref CoveredCured, "coveredCured", 0);
            Scribe_Values.Look(ref CoveredDied, "coveredDied", 0);
            Scribe_Values.Look(ref RatingSum, "ratingSum", 0f);
            Scribe_Values.Look(ref RatingCount, "ratingCount", 0);
            Scribe_Values.Look(ref TotalDiscountsGiven, "totalDiscountsGiven", 0f);
        }
    }

    public class HospitalInsuranceManager : IExposable
    {
        public const int QuadrumTicks = 15 * 60000;
        public const int MaxActivePlans = 4;

        public List<FactionInsurancePlan> ActivePlans = new List<FactionInsurancePlan>();

        public static bool IsEnabled => HospitalMod.Settings.EnableHealthInsurance;

        public void ExposeData()
        {
            Scribe_Collections.Look(ref ActivePlans, "activePlans", LookMode.Deep);
            ActivePlans ??= new List<FactionInsurancePlan>();
        }

        public static string GetTierLabel(InsuranceTier tier)
        {
            switch (tier)
            {
                case InsuranceTier.Basic: return "HospitalInsurance_Basic".Translate();
                case InsuranceTier.Intermediate: return "HospitalInsurance_Intermediate".Translate();
                case InsuranceTier.Executive: return "HospitalInsurance_Executive".Translate();
                case InsuranceTier.Premium: return "HospitalInsurance_Premium".Translate();
                default: return tier.ToString();
            }
        }

        public static string GetTierIconPath(InsuranceTier tier)
        {
            switch (tier)
            {
                case InsuranceTier.Basic: return "UI/Hospital/Insurance_Basic";
                case InsuranceTier.Intermediate: return "UI/Hospital/Insurance_Intermediate";
                case InsuranceTier.Executive: return "UI/Hospital/Insurance_Executive";
                case InsuranceTier.Premium: return "UI/Hospital/Insurance_Premium";
                default: return "UI/Hospital/Insurance_Basic";
            }
        }

        public static int GetQuadrumFee(InsuranceTier tier)
        {
            Settings s = HospitalMod.Settings;
            switch (tier)
            {
                case InsuranceTier.Basic: return s.InsuranceBasicFee;
                case InsuranceTier.Intermediate: return s.InsuranceIntermediateFee;
                case InsuranceTier.Executive: return s.InsuranceExecutiveFee;
                case InsuranceTier.Premium: return s.InsurancePremiumFee;
                default: return s.InsuranceBasicFee;
            }
        }

        public static float GetCommonDiscount(InsuranceTier tier)
        {
            Settings s = HospitalMod.Settings;
            switch (tier)
            {
                case InsuranceTier.Basic: return s.InsuranceBasicCommonDiscount;
                case InsuranceTier.Intermediate: return s.InsuranceIntermediateCommonDiscount;
                case InsuranceTier.Executive: return s.InsuranceExecutiveCommonDiscount;
                case InsuranceTier.Premium: return s.InsurancePremiumCommonDiscount;
                default: return 0.25f;
            }
        }

        public static float GetSurgeryDiscount(InsuranceTier tier)
        {
            Settings s = HospitalMod.Settings;
            switch (tier)
            {
                case InsuranceTier.Basic: return s.InsuranceBasicSurgeryDiscount;
                case InsuranceTier.Intermediate: return s.InsuranceIntermediateSurgeryDiscount;
                case InsuranceTier.Executive: return s.InsuranceExecutiveSurgeryDiscount;
                case InsuranceTier.Premium: return s.InsurancePremiumSurgeryDiscount;
                default: return 0f;
            }
        }

        public static bool GuaranteesPrivateRoom(InsuranceTier tier) =>
            tier == InsuranceTier.Executive || tier == InsuranceTier.Premium;

        public static bool IncludesVipRoomService(InsuranceTier tier) =>
            tier == InsuranceTier.Premium;

        public FactionInsurancePlan GetPlanFor(Faction faction)
        {
            if (!IsEnabled || faction == null || ActivePlans == null) return null;
            for (int i = 0; i < ActivePlans.Count; i++)
            {
                if (ActivePlans[i] != null && ActivePlans[i].Faction == faction)
                {
                    return ActivePlans[i];
                }
            }
            return null;
        }

        public bool TryEnrollFaction(Faction faction, InsuranceTier tier, Map map, HospitalMapComponent hospital)
        {
            if (!IsEnabled || faction == null || map == null || hospital == null) return false;
            if (GetPlanFor(faction) != null) return false;
            if (ActivePlans.Count >= MaxActivePlans) return false;

            int now = Find.TickManager.TicksGame;
            FactionInsurancePlan plan = new FactionInsurancePlan
            {
                Faction = faction,
                Tier = tier,
                StartTick = now,
                NextRenewalTick = now + QuadrumTicks
            };
            ActivePlans.Add(plan);

            // Pay upfront Quadrum subscription
            DeliverSubscriptionPayment(map, hospital, plan, isRenewal: false);

            // Alignment impact: popular basic plans lean Altruistic; Executive/Premium lean Corporate
            if (hospital.Reputation != null)
            {
                if (tier == InsuranceTier.Basic && GetQuadrumFee(tier) <= 350)
                {
                    hospital.Reputation.AltruismScore += 5f;
                }
                else if (tier == InsuranceTier.Executive || tier == InsuranceTier.Premium)
                {
                    hospital.Reputation.CorporateScore += 8f;
                }
            }

            Messages.Message(
                "HospitalInsurance_Enrolled".Translate(faction.Name, GetTierLabel(tier), GetQuadrumFee(tier)),
                MessageTypeDefOf.PositiveEvent);
            return true;
        }

        public void CancelPlan(Faction faction)
        {
            if (faction == null || ActivePlans == null) return;
            for (int i = ActivePlans.Count - 1; i >= 0; i--)
            {
                if (ActivePlans[i]?.Faction == faction)
                {
                    ActivePlans.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Applies tiered insurance discount to a patient's bill while respecting the expensive
        /// surgery-supply copay safeguard so prosthetics/bionics/organs never cause ruinous losses.
        /// </summary>
        public float ApplyBillDiscount(Faction faction, float commonBill, float surgeryBill, out float discountAmount)
        {
            discountAmount = 0f;
            FactionInsurancePlan plan = GetPlanFor(faction);
            if (plan == null) return commonBill + surgeryBill;

            float commonDisc = Mathf.Clamp01(GetCommonDiscount(plan.Tier));
            float surgeryDisc = Mathf.Clamp01(GetSurgeryDiscount(plan.Tier));
            // Cap surgery discount so expensive prosthetics/implants remain protected by copay
            float maxAllowedSurgeryDisc = Mathf.Clamp01(1f - HospitalMod.Settings.InsuranceSurgerySuppliesCopay);
            float effectiveSurgeryDisc = Mathf.Min(surgeryDisc, maxAllowedSurgeryDisc);

            float savedCommon = Mathf.Max(0f, commonBill) * commonDisc;
            float savedSurgery = Mathf.Max(0f, surgeryBill) * effectiveSurgeryDisc;
            discountAmount = savedCommon + savedSurgery;
            plan.TotalDiscountsGiven += discountAmount;

            return Mathf.Max(0f, (commonBill - savedCommon) + (surgeryBill - savedSurgery));
        }

        public void RecordInsuredOutcome(Faction faction, bool cured, float rating)
        {
            FactionInsurancePlan plan = GetPlanFor(faction);
            if (plan == null) return;
            if (cured) plan.CoveredCured++;
            else plan.CoveredDied++;
            plan.RatingSum += Mathf.Clamp01(rating);
            plan.RatingCount++;
        }

        public void TickInsurance(Map map, HospitalMapComponent hospital)
        {
            if (!IsEnabled || map == null || hospital == null || ActivePlans == null) return;
            int now = Find.TickManager.TicksGame;

            for (int i = ActivePlans.Count - 1; i >= 0; i--)
            {
                FactionInsurancePlan plan = ActivePlans[i];
                if (plan == null || plan.Faction == null || plan.Faction.defeated || plan.Faction.HostileTo(Faction.OfPlayer))
                {
                    ActivePlans.RemoveAt(i);
                    continue;
                }

                if (now >= plan.NextRenewalTick)
                {
                    plan.NextRenewalTick = now + QuadrumTicks;
                    float avgRating = plan.AverageRating;

                    // Cancel if satisfaction collapsed or multiple insured patients died
                    if (avgRating < 0.42f || (plan.CoveredDied >= 2 && plan.CoveredDied >= plan.CoveredCured))
                    {
                        Find.LetterStack.ReceiveLetter(
                            "HospitalInsurance_CancelledTitle".Translate(plan.Faction.Name),
                            "HospitalInsurance_CancelledText".Translate(plan.Faction.Name, GetTierLabel(plan.Tier), avgRating.ToString("0%")),
                            LetterDefOf.NegativeEvent);
                        ActivePlans.RemoveAt(i);
                        continue;
                    }

                    // Upgrade tier if rating is stellar (>= 82% and at least 2 cured)
                    if (avgRating >= 0.82f && plan.CoveredCured >= 2 && plan.Tier < InsuranceTier.Premium)
                    {
                        plan.Tier = (InsuranceTier)((int)plan.Tier + 1);
                        Messages.Message(
                            "HospitalInsurance_Upgraded".Translate(plan.Faction.Name, GetTierLabel(plan.Tier)),
                            MessageTypeDefOf.PositiveEvent);
                    }

                    DeliverSubscriptionPayment(map, hospital, plan, isRenewal: true);
                    plan.CoveredCured = 0;
                    plan.CoveredDied = 0;
                    plan.RatingSum = 0f;
                    plan.RatingCount = 0;
                }
            }
        }

        private static void DeliverSubscriptionPayment(Map map, HospitalMapComponent hospital, FactionInsurancePlan plan, bool isRenewal)
        {
            int fee = GetQuadrumFee(plan.Tier);
            if (fee <= 0) return;

            int netDeposited = 0;
            int feePaid = 0;
            string bankName = null;
            bool deposited = HospitalMod.Settings.EnableVteBankIntegration
                && HospitalMod.Settings.VteDepositContractPayouts
                && VteBankUtility.TryDeposit(map, hospital, fee, plan.Faction, out netDeposited, out feePaid, out bankName);

            if (deposited)
            {
                if (isRenewal)
                {
                    Messages.Message(
                        "HospitalInsurance_RenewedBank".Translate(plan.Faction.Name, GetTierLabel(plan.Tier), ((float)netDeposited).ToStringMoney(), bankName),
                        MessageTypeDefOf.PositiveEvent);
                }
                return;
            }

            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
            silver.stackCount = Mathf.Min(fee, ThingDefOf.Silver.stackLimit);
            IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropCell, map, new List<Thing> { silver }, 110, false, false);

            if (isRenewal)
            {
                Messages.Message(
                    "HospitalInsurance_RenewedDrop".Translate(plan.Faction.Name, GetTierLabel(plan.Tier), fee),
                    new LookTargets(dropCell, map),
                    MessageTypeDefOf.PositiveEvent);
            }
        }
    }
}
