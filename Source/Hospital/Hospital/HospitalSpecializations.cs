using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum HospitalSpecialization
    {
        SurgeryAesthetics = 0,
        TraumaEmergency = 1,
        EpidemiologyPharmacy = 2,
        MaternityFertility = 3,
        DiplomacySanctuary = 4
    }

    public class HospitalSpecializations : IExposable
    {
        public const int TrackCount = 5;
        public const int MaxLevelPerTrack = 3;

        private int surgeryLevel;
        private int traumaLevel;
        private int epidemiologyLevel;
        private int maternityLevel;
        private int diplomacyLevel;

        public int LastRespecTick = -1;
        public int BonusDebugPoints;

        public static bool IsActive =>
            HospitalMod.Settings.EnableReputationSystem && HospitalMod.Settings.EnableSpecializations;

        public void ExposeData()
        {
            Scribe_Values.Look(ref surgeryLevel, "surgeryLevel", 0);
            Scribe_Values.Look(ref traumaLevel, "traumaLevel", 0);
            Scribe_Values.Look(ref epidemiologyLevel, "epidemiologyLevel", 0);
            Scribe_Values.Look(ref maternityLevel, "maternityLevel", 0);
            Scribe_Values.Look(ref diplomacyLevel, "diplomacyLevel", 0);
            Scribe_Values.Look(ref LastRespecTick, "lastRespecTick", -1);
            Scribe_Values.Look(ref BonusDebugPoints, "bonusDebugPoints", 0);
        }

        public int GetRawLevel(HospitalSpecialization spec)
        {
            switch (spec)
            {
                case HospitalSpecialization.SurgeryAesthetics: return surgeryLevel;
                case HospitalSpecialization.TraumaEmergency: return traumaLevel;
                case HospitalSpecialization.EpidemiologyPharmacy: return epidemiologyLevel;
                case HospitalSpecialization.MaternityFertility: return maternityLevel;
                case HospitalSpecialization.DiplomacySanctuary: return diplomacyLevel;
                default: return 0;
            }
        }

        public int GetLevel(HospitalSpecialization spec)
        {
            if (!IsActive) return 0;
            return Mathf.Clamp(GetRawLevel(spec), 0, MaxLevelPerTrack);
        }

        private void SetRawLevel(HospitalSpecialization spec, int level)
        {
            int clamped = Mathf.Clamp(level, 0, MaxLevelPerTrack);
            switch (spec)
            {
                case HospitalSpecialization.SurgeryAesthetics: surgeryLevel = clamped; break;
                case HospitalSpecialization.TraumaEmergency: traumaLevel = clamped; break;
                case HospitalSpecialization.EpidemiologyPharmacy: epidemiologyLevel = clamped; break;
                case HospitalSpecialization.MaternityFertility: maternityLevel = clamped; break;
                case HospitalSpecialization.DiplomacySanctuary: diplomacyLevel = clamped; break;
            }
        }

        public int GetTotalPoints(HospitalReputation rep)
        {
            if (!IsActive || rep == null) return 0;
            rep.ComputeProgress(out HospitalTier tier, out int stars, out _, out _);
            int tierPoints = (int)tier;
            int masteryBonus = (tier == HospitalTier.WorldMedicalSanctuary && stars >= HospitalReputation.StarsPerTier) ? 1 : 0;
            return Math.Max(0, tierPoints + masteryBonus + BonusDebugPoints);
        }

        public int GetSpentPoints()
        {
            return surgeryLevel + traumaLevel + epidemiologyLevel + maternityLevel + diplomacyLevel;
        }

        public int GetAvailablePoints(HospitalReputation rep)
        {
            return Math.Max(0, GetTotalPoints(rep) - GetSpentPoints());
        }

        public bool CanUpgrade(HospitalSpecialization spec, HospitalReputation rep)
        {
            if (!IsActive || rep == null) return false;
            return GetRawLevel(spec) < MaxLevelPerTrack && GetAvailablePoints(rep) > 0;
        }

        public bool TryUpgrade(HospitalSpecialization spec, HospitalReputation rep, Map map = null)
        {
            if (!CanUpgrade(spec, rep)) return false;
            int newLevel = GetRawLevel(spec) + 1;
            SetRawLevel(spec, newLevel);
            Messages.Message(
                "HospitalSpecUnlockedMessage".Translate(GetTrackLabel(spec), newLevel),
                MessageTypeDefOf.PositiveEvent,
                historical: false);
            return true;
        }

        public float GetRespecCooldownDaysRemaining()
        {
            int cooldownDays = HospitalMod.Settings.SpecializationRespecCooldownDays;
            if (cooldownDays <= 0 || LastRespecTick < 0) return 0f;
            int elapsedTicks = Find.TickManager.TicksGame - LastRespecTick;
            float remainingTicks = (cooldownDays * 60000f) - elapsedTicks;
            return remainingTicks > 0f ? remainingTicks / 60000f : 0f;
        }

        public bool CanRespec()
        {
            if (!IsActive) return false;
            if (GetSpentPoints() <= 0) return false;
            return GetRespecCooldownDaysRemaining() <= 0f;
        }

        public bool TryRespec(bool ignoreCooldown = false)
        {
            if (!ignoreCooldown && !CanRespec()) return false;
            surgeryLevel = 0;
            traumaLevel = 0;
            epidemiologyLevel = 0;
            maternityLevel = 0;
            diplomacyLevel = 0;

            if (!ignoreCooldown && HospitalMod.Settings.SpecializationRespecCooldownDays > 0)
            {
                LastRespecTick = Find.TickManager.TicksGame;
            }
            else if (ignoreCooldown)
            {
                LastRespecTick = -1;
            }

            Messages.Message("HospitalSpecRespecDone".Translate(), MessageTypeDefOf.NeutralEvent, historical: false);
            return true;
        }

        // --- Active gameplay modifiers (zero allocations, safe when disabled) ---

        // 1. Surgery, Aesthetics & Bionics
        public float GetSurgerySuccessBonus()
        {
            return GetLevel(HospitalSpecialization.SurgeryAesthetics) >= 1 ? 0.20f : 0f;
        }

        public float GetSurgerySpeedBonus()
        {
            return GetLevel(HospitalSpecialization.SurgeryAesthetics) >= 1 ? 0.25f : 0f;
        }

        public float GetSurgeryFreeMedicineChance()
        {
            return GetLevel(HospitalSpecialization.SurgeryAesthetics) >= 2 ? 0.50f : 0f;
        }

        public float GetSurgerySilverMultiplier()
        {
            return GetLevel(HospitalSpecialization.SurgeryAesthetics) >= 3 ? 1.40f : 1f;
        }

        public float GetSurgeryBonusTipChance()
        {
            return GetLevel(HospitalSpecialization.SurgeryAesthetics) >= 3 ? 0.35f : 0f;
        }

        // 2. Trauma & Emergency
        public float GetTendSpeedBonus()
        {
            return GetLevel(HospitalSpecialization.TraumaEmergency) >= 1 ? 0.35f : 0f;
        }

        public float GetChaosDoctorFatigueMultiplier()
        {
            return GetLevel(HospitalSpecialization.TraumaEmergency) >= 1 ? 0.60f : 1f;
        }

        public float GetPatientBleedRateMultiplier()
        {
            return GetLevel(HospitalSpecialization.TraumaEmergency) >= 2 ? 0.50f : 1f;
        }

        public float GetMassCasualtyBonusMultiplier()
        {
            return GetLevel(HospitalSpecialization.TraumaEmergency) >= 3 ? 1.50f : 1f;
        }

        public float GetInjuryHealingMultiplier()
        {
            return GetLevel(HospitalSpecialization.TraumaEmergency) >= 3 ? 1.35f : 1f;
        }

        // 3. Epidemiology & Pharmacy
        public float GetMedicalResearchPerTend()
        {
            return GetLevel(HospitalSpecialization.EpidemiologyPharmacy) >= 1 ? 45f : 0f;
        }

        public float GetDiseaseTendQualityBonus()
        {
            return GetLevel(HospitalSpecialization.EpidemiologyPharmacy) >= 2 ? 0.25f : 0f;
        }

        public float GetTendFreeMedicineChance()
        {
            return GetLevel(HospitalSpecialization.EpidemiologyPharmacy) >= 2 ? 0.35f : 0f;
        }

        public float GetDiseaseImmunityGainMultiplier()
        {
            return GetLevel(HospitalSpecialization.EpidemiologyPharmacy) >= 3 ? 1.35f : 1f;
        }

        public float GetDiseaseSupplyDonationChance()
        {
            return GetLevel(HospitalSpecialization.EpidemiologyPharmacy) >= 3 ? 0.35f : 0f;
        }

        // 4. Maternity & Fertility (Biotech-aware with graceful non-Biotech fallback)
        public float GetMaternityOrRecoveryBonus()
        {
            return GetLevel(HospitalSpecialization.MaternityFertility) >= 1 ? 0.30f : 0f;
        }

        public float GetPatientRatingBonus()
        {
            return GetLevel(HospitalSpecialization.MaternityFertility) >= 1 ? 0.10f : 0f;
        }

        public bool AllowsMaternityPatients()
        {
            return GetLevel(HospitalSpecialization.MaternityFertility) >= 2;
        }

        public float GetMentalBreakThresholdReduction()
        {
            return GetLevel(HospitalSpecialization.MaternityFertility) >= 2 ? 0.12f : 0f;
        }

        public float GetFamilyGiftChanceBonus()
        {
            return GetLevel(HospitalSpecialization.MaternityFertility) >= 3 ? 0.45f : 0f;
        }

        public float GetFamilyGoodwillMultiplier()
        {
            return GetLevel(HospitalSpecialization.MaternityFertility) >= 3 ? 1.30f : 1f;
        }

        // 5. Diplomacy & Sanctuary
        public float GetGoodwillMultiplier()
        {
            return GetLevel(HospitalSpecialization.DiplomacySanctuary) >= 1 ? 1.35f : 1f;
        }

        public float GetReputationXpMultiplier()
        {
            return GetLevel(HospitalSpecialization.DiplomacySanctuary) >= 1 ? 1.15f : 1f;
        }

        public bool AllowsTrucePatients()
        {
            return GetLevel(HospitalSpecialization.DiplomacySanctuary) >= 2;
        }

        public float GetPenaltyReductionMultiplier()
        {
            return GetLevel(HospitalSpecialization.DiplomacySanctuary) >= 3 ? 0.40f : 1f;
        }

        public float GetAlliedSupplyDropChance()
        {
            return GetLevel(HospitalSpecialization.DiplomacySanctuary) >= 3 ? 0.25f : 0f;
        }

        // --- Labels & Localization ---

        public static string GetTrackLabel(HospitalSpecialization spec)
        {
            switch (spec)
            {
                case HospitalSpecialization.SurgeryAesthetics: return "HospitalSpec_Surgery_Name".Translate();
                case HospitalSpecialization.TraumaEmergency: return "HospitalSpec_Trauma_Name".Translate();
                case HospitalSpecialization.EpidemiologyPharmacy: return "HospitalSpec_Epidemiology_Name".Translate();
                case HospitalSpecialization.MaternityFertility:
                    return ModsConfig.BiotechActive
                        ? "HospitalSpec_Maternity_Name".Translate()
                        : "HospitalSpec_MaternityFallback_Name".Translate();
                case HospitalSpecialization.DiplomacySanctuary: return "HospitalSpec_Diplomacy_Name".Translate();
                default: return spec.ToString();
            }
        }

        public static string GetTrackSummary(HospitalSpecialization spec)
        {
            switch (spec)
            {
                case HospitalSpecialization.SurgeryAesthetics: return "HospitalSpec_Surgery_Desc".Translate();
                case HospitalSpecialization.TraumaEmergency: return "HospitalSpec_Trauma_Desc".Translate();
                case HospitalSpecialization.EpidemiologyPharmacy: return "HospitalSpec_Epidemiology_Desc".Translate();
                case HospitalSpecialization.MaternityFertility:
                    return ModsConfig.BiotechActive
                        ? "HospitalSpec_Maternity_Desc".Translate()
                        : "HospitalSpec_MaternityFallback_Desc".Translate();
                case HospitalSpecialization.DiplomacySanctuary: return "HospitalSpec_Diplomacy_Desc".Translate();
                default: return string.Empty;
            }
        }

        public static string GetLevelDescription(HospitalSpecialization spec, int level)
        {
            switch (spec)
            {
                case HospitalSpecialization.SurgeryAesthetics:
                    return $"HospitalSpec_Surgery_L{level}".Translate();
                case HospitalSpecialization.TraumaEmergency:
                    return $"HospitalSpec_Trauma_L{level}".Translate();
                case HospitalSpecialization.EpidemiologyPharmacy:
                    return $"HospitalSpec_Epidemiology_L{level}".Translate();
                case HospitalSpecialization.MaternityFertility:
                    return ModsConfig.BiotechActive
                        ? $"HospitalSpec_Maternity_L{level}".Translate()
                        : $"HospitalSpec_MaternityFallback_L{level}".Translate();
                case HospitalSpecialization.DiplomacySanctuary:
                    return $"HospitalSpec_Diplomacy_L{level}".Translate();
                default:
                    return string.Empty;
            }
        }
    }
}
