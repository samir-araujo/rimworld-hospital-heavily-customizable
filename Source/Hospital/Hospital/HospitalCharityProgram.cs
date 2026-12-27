using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum CharityQuotaMode
    {
        Unlimited = 0,
        FixedCount = 1,
        PercentOfBeds = 2
    }

    public class HospitalCharityProgram : IExposable
    {
        public bool Enabled = false;
        public CharityQuotaMode QuotaMode = CharityQuotaMode.FixedCount;
        public int FixedQuotaCount = 2;
        public float BedPercentQuota = 0.25f;

        public bool AcceptWounds = true;
        public bool AcceptDiseases = true;
        public bool AcceptSurgeries = false;
        public bool AcceptRehab = true;

        public bool RestrictToStandardWard = true;

        public FoodPolicy CharityFoodPolicy;
        public bool UseCustomMedicalCare = false;
        public MedicalCareCategory CharityMedicalCare = MedicalCareCategory.HerbalOrWorse;

        public bool IsUnlimitedActive => Enabled && QuotaMode == CharityQuotaMode.Unlimited;

        public void ExposeData()
        {
            Scribe_Values.Look(ref Enabled, "enabled", false);
            Scribe_Values.Look(ref QuotaMode, "quotaMode", CharityQuotaMode.FixedCount);
            Scribe_Values.Look(ref FixedQuotaCount, "fixedQuotaCount", 2);
            Scribe_Values.Look(ref BedPercentQuota, "bedPercentQuota", 0.25f);

            Scribe_Values.Look(ref AcceptWounds, "acceptWounds", true);
            Scribe_Values.Look(ref AcceptDiseases, "acceptDiseases", true);
            Scribe_Values.Look(ref AcceptSurgeries, "acceptSurgeries", false);
            Scribe_Values.Look(ref AcceptRehab, "acceptRehab", true);

            Scribe_Values.Look(ref RestrictToStandardWard, "restrictToStandardWard", true);

            Scribe_References.Look(ref CharityFoodPolicy, "charityFoodPolicy");
            Scribe_Values.Look(ref UseCustomMedicalCare, "useCustomMedicalCare", false);
            Scribe_Values.Look(ref CharityMedicalCare, "charityMedicalCare", MedicalCareCategory.HerbalOrWorse);
        }

        public bool AcceptsPatientType(PatientType type)
        {
            switch (type)
            {
                case PatientType.Wounds: return AcceptWounds;
                case PatientType.Disease: return AcceptDiseases;
                case PatientType.Surgery: return AcceptSurgeries;
                case PatientType.Rehab: return AcceptRehab;
                default: return AcceptWounds;
            }
        }

        public int GetMaxConcurrentCharityPatients(HospitalMapComponent hospital)
        {
            if (!Enabled || hospital == null) return 0;
            switch (QuotaMode)
            {
                case CharityQuotaMode.Unlimited:
                    return int.MaxValue;
                case CharityQuotaMode.FixedCount:
                    return Mathf.Clamp(FixedQuotaCount, 0, 50);
                case CharityQuotaMode.PercentOfBeds:
                    int beds = hospital.BedCount();
                    if (beds <= 0) return 0;
                    return Mathf.Max(1, Mathf.RoundToInt(beds * Mathf.Clamp01(BedPercentQuota)));
                default:
                    return 0;
            }
        }

        public int GetActiveCharityCount(HospitalMapComponent hospital)
        {
            if (hospital?.Patients == null) return 0;
            int count = 0;
            foreach (var pair in hospital.Patients)
            {
                Pawn p = pair.Key;
                PatientData d = pair.Value;
                if (p != null && !p.Dead && !p.Destroyed && d != null && !d.Dismissed && d.IsCharityPatient)
                {
                    count++;
                }
            }
            return count;
        }

        public bool CanAcceptAsCharity(HospitalMapComponent hospital, PatientType type, bool isVip)
        {
            if (!HospitalMod.Settings.EnableReputationSystem || !Enabled || hospital == null) return false;
            if (isVip) return false;
            if (!AcceptsPatientType(type)) return false;

            if (RestrictToStandardWard && HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                if (!hospital.HasBedMatching(requiredClass: HospitalBedClass.StandardWard))
                {
                    return false;
                }
            }

            if (QuotaMode == CharityQuotaMode.Unlimited) return true;

            int maxSlots = GetMaxConcurrentCharityPatients(hospital);
            if (maxSlots <= 0) return false;
            return GetActiveCharityCount(hospital) < maxSlots;
        }

        public void ApplyCharityPolicies(Pawn pawn)
        {
            if (pawn == null) return;
            if (CharityFoodPolicy != null && pawn.foodRestriction != null)
            {
                pawn.foodRestriction.CurrentFoodPolicy = CharityFoodPolicy;
            }
            if (UseCustomMedicalCare && pawn.playerSettings != null)
            {
                pawn.playerSettings.medCare = CharityMedicalCare;
            }
        }

        public string GetCompactSummary(HospitalMapComponent hospital)
        {
            if (!Enabled) return "HospitalCharityOff".Translate();
            if (QuotaMode == CharityQuotaMode.Unlimited) return "HospitalCharityUnlimitedShort".Translate();
            int active = GetActiveCharityCount(hospital);
            int max = GetMaxConcurrentCharityPatients(hospital);
            return "HospitalCharityQuotaShort".Translate(active, max);
        }
    }
}
