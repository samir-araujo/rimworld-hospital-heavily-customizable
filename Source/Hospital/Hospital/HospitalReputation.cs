using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum HospitalTier
    {
        MedicalPost = 0,
        LocalClinic = 1,
        RegionalHospital = 2,
        TraumaCenter = 3,
        WorldMedicalSanctuary = 4
    }

    public enum HospitalAlignment
    {
        Balanced = 0,
        Altruistic = 1,
        Corporate = 2,
        Clandestine = 3
    }

    public class ReputationLogEntry : IExposable
    {
        public int Tick;
        public int DeltaXp;
        public string Reason;

        public ReputationLogEntry()
        {
        }

        public ReputationLogEntry(int tick, int deltaXp, string reason)
        {
            Tick = tick;
            DeltaXp = deltaXp;
            Reason = reason;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Tick, "tick", 0);
            Scribe_Values.Look(ref DeltaXp, "deltaXp", 0);
            Scribe_Values.Look(ref Reason, "reason", "");
        }
    }

    public class HospitalReputation : IExposable
    {
        public const int StarsPerTier = 5;
        private const int MaxLogEntries = 25;
        private const float AlignmentThreshold = 25f;

        // XP required per star in each tier:
        // Tier 0: 50 * 5 = 250 XP -> Tier 1
        // Tier 1: 100 * 5 = 500 XP -> Tier 2 (total 750)
        // Tier 2: 180 * 5 = 900 XP -> Tier 3 (total 1650)
        // Tier 3: 300 * 5 = 1500 XP -> Tier 4 (total 3150)
        // Tier 4: 500 * 5 = 2500 XP -> 5-star mastery (total 5650)
        private static readonly int[] XpPerStarByTier = { 50, 100, 180, 300, 500 };

        public float TotalXp;

        public float AltruismScore;
        public float CorporateScore;
        public float ClandestineScore;

        public int TotalPatientsCured;
        public int TotalPatientsDied;
        public int TotalSurgeriesSucceeded;
        public int TotalSurgeriesFailed;
        public int TotalPatientsDismissed;
        public int TotalCharityTreated;

        public float RatingSum;
        public int RatingCount;
        public float StayHoursSum;
        public int StayHoursCount;
        public float RoomScoreSum;
        public int RoomScoreCount;

        public List<ReputationLogEntry> RecentLogs = new List<ReputationLogEntry>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref TotalXp, "totalXp", 0f);
            Scribe_Values.Look(ref AltruismScore, "altruismScore", 0f);
            Scribe_Values.Look(ref CorporateScore, "corporateScore", 0f);
            Scribe_Values.Look(ref ClandestineScore, "clandestineScore", 0f);

            Scribe_Values.Look(ref TotalPatientsCured, "totalPatientsCured", 0);
            Scribe_Values.Look(ref TotalPatientsDied, "totalPatientsDied", 0);
            Scribe_Values.Look(ref TotalSurgeriesSucceeded, "totalSurgeriesSucceeded", 0);
            Scribe_Values.Look(ref TotalSurgeriesFailed, "totalSurgeriesFailed", 0);
            Scribe_Values.Look(ref TotalPatientsDismissed, "totalPatientsDismissed", 0);
            Scribe_Values.Look(ref TotalCharityTreated, "totalCharityTreated", 0);

            Scribe_Values.Look(ref RatingSum, "ratingSum", 0f);
            Scribe_Values.Look(ref RatingCount, "ratingCount", 0);
            Scribe_Values.Look(ref StayHoursSum, "stayHoursSum", 0f);
            Scribe_Values.Look(ref StayHoursCount, "stayHoursCount", 0);
            Scribe_Values.Look(ref RoomScoreSum, "roomScoreSum", 0f);
            Scribe_Values.Look(ref RoomScoreCount, "roomScoreCount", 0);

            Scribe_Collections.Look(ref RecentLogs, "recentLogs", LookMode.Deep);
            RecentLogs ??= new List<ReputationLogEntry>();
        }

        public HospitalTier Tier
        {
            get
            {
                ComputeProgress(out HospitalTier tier, out _, out _, out _);
                return tier;
            }
        }

        public int StarsInCurrentTier
        {
            get
            {
                ComputeProgress(out _, out int stars, out _, out _);
                return stars;
            }
        }

        public void ComputeProgress(out HospitalTier tier, out int stars, out float xpIntoStar, out int xpPerStar)
        {
            float remaining = Mathf.Max(0f, TotalXp);
            int maxTierIndex = XpPerStarByTier.Length - 1;

            for (int t = 0; t < maxTierIndex; t++)
            {
                int tierSpan = XpPerStarByTier[t] * StarsPerTier;
                if (remaining < tierSpan)
                {
                    tier = (HospitalTier)t;
                    xpPerStar = XpPerStarByTier[t];
                    stars = Mathf.Clamp(Mathf.FloorToInt(remaining / xpPerStar), 0, StarsPerTier - 1);
                    xpIntoStar = remaining - (stars * xpPerStar);
                    return;
                }
                remaining -= tierSpan;
            }

            tier = (HospitalTier)maxTierIndex;
            xpPerStar = XpPerStarByTier[maxTierIndex];
            int maxTierSpan = xpPerStar * StarsPerTier;
            if (remaining >= maxTierSpan)
            {
                stars = StarsPerTier;
                xpIntoStar = xpPerStar;
            }
            else
            {
                stars = Mathf.Clamp(Mathf.FloorToInt(remaining / xpPerStar), 0, StarsPerTier - 1);
                xpIntoStar = remaining - (stars * xpPerStar);
            }
        }

        public HospitalAlignment Alignment
        {
            get
            {
                if (!HospitalMod.Settings.EnableAlignmentSystem)
                {
                    return HospitalAlignment.Balanced;
                }

                float max = Mathf.Max(AltruismScore, Mathf.Max(CorporateScore, ClandestineScore));
                if (max < AlignmentThreshold)
                {
                    return HospitalAlignment.Balanced;
                }

                if (AltruismScore >= CorporateScore && AltruismScore >= ClandestineScore)
                {
                    return HospitalAlignment.Altruistic;
                }
                if (CorporateScore >= AltruismScore && CorporateScore >= ClandestineScore)
                {
                    return HospitalAlignment.Corporate;
                }
                return HospitalAlignment.Clandestine;
            }
        }

        public float SurvivalRate
        {
            get
            {
                int total = TotalPatientsCured + TotalPatientsDied;
                if (total <= 0) return 1f;
                return (float)TotalPatientsCured / total;
            }
        }

        public float AverageRating => RatingCount > 0 ? RatingSum / RatingCount : 0f;
        public float AverageStayHours => StayHoursCount > 0 ? StayHoursSum / StayHoursCount : 0f;
        public float AverageRoomImpressiveness => RoomScoreCount > 0 ? RoomScoreSum / RoomScoreCount : 0f;

        // --- Active gameplay modifiers ---

        public float GetSilverMultiplier()
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return 1f;

            // +5% per prestige tier above Medical Post (up to +20% at Tier 4)
            float mult = 1f + ((int)Tier * 0.05f);

            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                switch (Alignment)
                {
                    case HospitalAlignment.Corporate:
                        mult *= 1.20f;
                        break;
                }
            }
            return mult;
        }

        public float GetSurgerySilverMultiplier()
        {
            if (!HospitalMod.Settings.EnableReputationSystem || !HospitalMod.Settings.EnableAlignmentSystem)
            {
                return 1f;
            }

            switch (Alignment)
            {
                case HospitalAlignment.Corporate:
                    return 1.10f;
                case HospitalAlignment.Clandestine:
                    return 1.35f;
                default:
                    return 1f;
            }
        }

        public float GetGoodwillMultiplier()
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return 1f;

            float mult = 1f + ((int)Tier * 0.05f);

            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                switch (Alignment)
                {
                    case HospitalAlignment.Altruistic:
                        mult *= 1.25f;
                        break;
                    case HospitalAlignment.Corporate:
                        mult *= 0.85f;
                        break;
                    case HospitalAlignment.Clandestine:
                        mult *= 0.70f;
                        break;
                }
            }
            return mult;
        }

        public float GetBonusGiftChance(bool charityCare)
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return 0f;

            float bonus = (int)Tier * 0.05f;
            if (charityCare)
            {
                bonus += 0.35f;
            }

            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                switch (Alignment)
                {
                    case HospitalAlignment.Altruistic:
                        bonus += 0.20f;
                        break;
                    case HospitalAlignment.Clandestine:
                        bonus += 0.25f;
                        break;
                }
            }
            return bonus;
        }

        public float GetXpMultiplier()
        {
            float mult = HospitalMod.Settings.ReputationXpMultiplier;
            if (HospitalMod.Settings.EnableAlignmentSystem && Alignment == HospitalAlignment.Altruistic)
            {
                mult *= 1.15f;
            }
            return mult;
        }

        public float GetEffectiveStandardSilverMultiplier()
        {
            float chaosMult = HospitalMod.Settings.ChaosModeEnabled ? (1f + HospitalMod.Settings.ChaosPaymentBonus) : 1f;
            return HospitalMod.Settings.SilverMultiplier
                 * HospitalMod.Settings.StandardCareSilverMultiplier
                 * GetSilverMultiplier()
                 * chaosMult;
        }

        public float GetEffectiveSurgerySilverMultiplier(HospitalSpecializations specs = null)
        {
            float chaosMult = HospitalMod.Settings.ChaosModeEnabled ? (1f + HospitalMod.Settings.ChaosPaymentBonus) : 1f;
            float specMult = specs != null ? specs.GetSurgerySilverMultiplier() : 1f;
            return HospitalMod.Settings.SilverMultiplier
                 * HospitalMod.Settings.SurgerySilverMultiplier
                 * GetSurgerySilverMultiplier()
                 * GetSilverMultiplier()
                 * specMult
                 * chaosMult;
        }

        public float GetEffectiveGoodwillMultiplier(HospitalSpecializations specs = null)
        {
            float chaosMult = HospitalMod.Settings.ChaosModeEnabled ? (1f + HospitalMod.Settings.ChaosGoodwillGainBonus) : 1f;
            float specMult = specs != null ? (specs.GetGoodwillMultiplier() * specs.GetFamilyGoodwillMultiplier()) : 1f;
            return HospitalMod.Settings.GoodwillGainMultiplier * GetGoodwillMultiplier() * specMult * chaosMult;
        }

        public float GetEffectiveGiftChance(bool charityCare, HospitalSpecializations specs = null)
        {
            float specBonus = specs != null ? specs.GetFamilyGiftChanceBonus() : 0f;
            return HospitalMod.Settings.PatientGiftChance + GetBonusGiftChance(charityCare) + specBonus;
        }

        // --- Outcome recording ---

        public void RecordPatientCured(Pawn pawn, PatientData data, float rating, float silverPaid, bool charityCare, HospitalSpecializations specs = null)
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return;

            TotalPatientsCured++;
            bool wasSurgery = data.Type == PatientType.Surgery || data.SurgeryBill > 0f;
            if (wasSurgery)
            {
                TotalSurgeriesSucceeded++;
            }
            if (charityCare)
            {
                TotalCharityTreated++;
            }

            // GetPatientRating returns a 0..1 score; normalize to 0..100 for XP thresholds and display.
            float clampedRating = Mathf.Clamp01(rating) * 100f;
            RatingSum += clampedRating;
            RatingCount++;

            float stayHours = Mathf.Max(0f, (GenDate.TicksGame - data.ArrivedAtTick) / 2500f);
            StayHoursSum += stayHours;
            StayHoursCount++;

            float roomScore = SamplePatientRoomScore(pawn);
            if (roomScore >= 0f)
            {
                RoomScoreSum += roomScore;
                RoomScoreCount++;
            }

            // Base XP for curing a patient (scales with multiple surgeries & bionic/implant complexity without a hard cap)
            float xp = wasSurgery ? 16f : 10f;
            if (wasSurgery)
            {
                int extraSurgeries = Math.Max(0, data.SurgeriesCompleted - 1);
                if (extraSurgeries > 0)
                {
                    xp += extraSurgeries * 10f;
                }
                if (data.SurgeryBill > 250f)
                {
                    xp += (data.SurgeryBill - 250f) / 100f;
                }
            }
            if (data.Type == PatientType.Rehab)
            {
                xp += 6f;
            }
            if (data.IsVip)
            {
                xp += 5f;
            }

            if (clampedRating >= 80f) xp += 6f;
            else if (clampedRating >= 60f) xp += 3f;
            else if (clampedRating < 30f) xp -= 2f;

            if (roomScore >= 65f) xp += 3f;
            if (charityCare) xp += 8f;
            if (data.FromMassCasualty && specs != null)
            {
                xp *= specs.GetMassCasualtyBonusMultiplier();
            }
            if (specs != null)
            {
                xp *= specs.GetReputationXpMultiplier();
            }

            int deltaXp = Mathf.Max(1, Mathf.RoundToInt(xp * GetXpMultiplier()));
            string reasonKey = charityCare
                ? "HospitalRepLogCharity"
                : (wasSurgery ? "HospitalRepLogSurgeryCured" : "HospitalRepLogPatientCured");
            string reason = reasonKey.Translate(pawn.LabelShortCap);

            ApplyXpChange(deltaXp, reason, pawn.Map);

            // Alignment shifts
            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                if (charityCare)
                {
                    AltruismScore += 10f;
                }
                else if (pawn.Faction == null)
                {
                    AltruismScore += 5f;
                }
                else if (silverPaid <= 120f && HospitalMod.Settings.BaseConsultationFee == 0)
                {
                    AltruismScore += 2.5f;
                }

                if (!charityCare && (silverPaid >= 500f || HospitalMod.Settings.BaseConsultationFee >= 200 || HospitalMod.Settings.BedCostPerDay >= 100))
                {
                    CorporateScore += wasSurgery ? 7f : 4.5f;
                }
                else if (!charityCare && wasSurgery && silverPaid >= 250f)
                {
                    CorporateScore += 3f;
                }
            }
        }

        public void RecordPatientDied(Pawn pawn, HospitalSpecializations specs = null)
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return;

            TotalPatientsDied++;
            float penaltyMult = specs != null ? specs.GetPenaltyReductionMultiplier() : 1f;
            int penalty = -Mathf.RoundToInt(30f * HospitalMod.Settings.ReputationXpMultiplier * penaltyMult);
            ApplyXpChange(penalty, "HospitalRepLogPatientDied".Translate(pawn.LabelShortCap), pawn.MapHeld);

            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                ClandestineScore += 12f;
                AltruismScore = Mathf.Max(0f, AltruismScore - 4f);
            }
        }

        public void RecordSurgeryFailed(Pawn pawn, HospitalSpecializations specs = null)
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return;

            TotalSurgeriesFailed++;
            float penaltyMult = specs != null ? specs.GetPenaltyReductionMultiplier() : 1f;
            int penalty = -Mathf.RoundToInt(15f * HospitalMod.Settings.ReputationXpMultiplier * penaltyMult);
            ApplyXpChange(penalty, "HospitalRepLogSurgeryFailed".Translate(pawn.LabelShortCap), pawn.MapHeld);

            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                ClandestineScore += 6f;
            }
        }

        public void RecordPatientDismissed(Pawn pawn)
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return;

            TotalPatientsDismissed++;
            int penalty = -Mathf.RoundToInt(3f * HospitalMod.Settings.ReputationXpMultiplier);
            ApplyXpChange(penalty, "HospitalRepLogPatientDismissed".Translate(pawn.LabelShortCap), pawn.MapHeld);
        }

        public void RecordPatientCaptured(Pawn pawn)
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return;

            int penalty = -Mathf.RoundToInt(20f * HospitalMod.Settings.ReputationXpMultiplier);
            ApplyXpChange(penalty, "HospitalRepLogPatientCaptured".Translate(pawn.LabelShortCap), pawn.MapHeld);

            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                ClandestineScore += 15f;
                AltruismScore = Mathf.Max(0f, AltruismScore - 8f);
            }
        }

        public void DebugAddXp(int deltaXp, string reason, Map map)
        {
            ApplyXpChange(deltaXp, reason, map);
        }

        private void ApplyXpChange(int deltaXp, string reason, Map map)
        {
            ComputeProgress(out HospitalTier oldTier, out int oldStars, out _, out _);

            TotalXp = Mathf.Max(0f, TotalXp + deltaXp);
            RecentLogs.Insert(0, new ReputationLogEntry(GenDate.TicksGame, deltaXp, reason));
            if (RecentLogs.Count > MaxLogEntries)
            {
                RecentLogs.RemoveRange(MaxLogEntries, RecentLogs.Count - MaxLogEntries);
            }

            ComputeProgress(out HospitalTier newTier, out int newStars, out _, out _);

            if (newTier > oldTier)
            {
                string tierLabel = GetTierLabel(newTier);
                Find.LetterStack.ReceiveLetter(
                    "HospitalTierPromotedLabel".Translate(tierLabel),
                    "HospitalTierPromotedText".Translate(tierLabel),
                    LetterDefOf.PositiveEvent);
            }
            else if (newTier == oldTier && newStars > oldStars)
            {
                string tierLabel = GetTierLabel(newTier);
                Messages.Message(
                    "HospitalStarGained".Translate(newStars, StarsPerTier, tierLabel),
                    MessageTypeDefOf.PositiveEvent);
            }

            if (HospitalMod.Settings.EnableDebugLogging)
            {
                Log.Message($"[Hospital] Reputation {(deltaXp >= 0 ? "+" : "")}{deltaXp} XP ({reason}). Total={TotalXp:0}, Tier={newTier}, Stars={newStars}/{StarsPerTier}, Alignment={Alignment}.");
            }
        }

        private static float SamplePatientRoomScore(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null) return -1f;
            Room room = pawn.GetRoom();
            if (room == null || room.PsychologicallyOutdoors) return -1f;
            return room.GetStat(RoomStatDefOf.Impressiveness);
        }

        public static string GetTierLabel(HospitalTier tier)
        {
            return $"HospitalTier_{tier}".Translate();
        }

        public static string GetAlignmentLabel(HospitalAlignment alignment)
        {
            return $"HospitalAlignment_{alignment}".Translate();
        }

        public static string GetAlignmentDesc(HospitalAlignment alignment)
        {
            return $"HospitalAlignmentDesc_{alignment}".Translate();
        }
    }
}
