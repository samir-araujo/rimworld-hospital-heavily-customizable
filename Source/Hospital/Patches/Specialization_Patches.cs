using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Patches
{
    public static class Specialization_Patches
    {
        /// <summary>
        /// Doctor & patient stat bonuses from Hospital Specializations:
        /// - Surgery L1: +20% surgery success chance, +25% surgery speed on patients
        /// - Trauma L1: +35% medical tending speed on patients
        /// - Trauma L3: +35% natural injury healing speed for admitted patients
        /// - Maternity/Recovery L2: -12% mental break threshold for admitted patients
        /// </summary>
        [HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValueUnfinalized))]
        public static class StatWorker_SpecializationBonuses
        {
            [HarmonyPostfix]
            public static void Postfix(StatDef ___stat, StatRequest req, ref float __result)
            {
                if (!HospitalSpecializations.IsActive) return;

                Pawn pawn = req.Thing as Pawn;
                if (pawn == null || pawn.Map == null)
                {
                    return;
                }

                // Patient-side stats (Trauma L3 healing speed, Maternity L2 mental break protection)
                if (___stat == StatDefOf.InjuryHealingFactor || ___stat == StatDefOf.MentalBreakThreshold)
                {
                    if (!pawn.IsPatient(out HospitalMapComponent patientHosp) || patientHosp.Specializations == null)
                    {
                        return;
                    }

                    if (___stat == StatDefOf.InjuryHealingFactor)
                    {
                        float healMult = patientHosp.Specializations.GetInjuryHealingMultiplier();
                        if (healMult > 1f)
                        {
                            __result *= healMult;
                        }
                    }
                    else if (___stat == StatDefOf.MentalBreakThreshold)
                    {
                        float reduction = patientHosp.Specializations.GetMentalBreakThresholdReduction();
                        if (reduction > 0f)
                        {
                            __result = Mathf.Max(0.05f, __result - reduction);
                        }
                    }
                    return;
                }

                // Doctor-side stats while treating a hospital patient
                if (___stat != StatDefOf.MedicalSurgerySuccessChance
                    && ___stat != StatDefOf.MedicalTendSpeed
                    && ___stat != StatDefOf.WorkSpeedGlobal)
                {
                    return;
                }

                if (pawn.Faction != Faction.OfPlayer)
                {
                    return;
                }

                Pawn target = pawn.CurJob?.targetA.Thing as Pawn;
                if (target == null || !target.IsPatient(out HospitalMapComponent hospital) || hospital.Specializations == null)
                {
                    return;
                }

                if (___stat == StatDefOf.MedicalSurgerySuccessChance)
                {
                    float bonus = hospital.Specializations.GetSurgerySuccessBonus();
                    if (bonus > 0f)
                    {
                        __result += bonus;
                    }
                }
                else if (___stat == StatDefOf.MedicalTendSpeed)
                {
                    float bonus = hospital.Specializations.GetTendSpeedBonus();
                    if (hospital.Academy != null && hospital.Academy.HasNearbyResident(pawn))
                    {
                        bonus += 0.12f;
                    }
                    if (bonus > 0f)
                    {
                        __result *= 1f + bonus;
                    }
                }
                else if (___stat == StatDefOf.WorkSpeedGlobal && pawn.CurJob?.bill is Bill_Medical)
                {
                    float bonus = hospital.Specializations.GetSurgerySpeedBonus();
                    if (bonus > 0f)
                    {
                        __result *= 1f + bonus;
                    }
                }
            }
        }

        /// <summary>
        /// Epidemiology L2 (+25% disease tend quality) when tending patients with active diseases.
        /// </summary>
        [HarmonyPatch(typeof(TendUtility), nameof(TendUtility.CalculateBaseTendQuality),
            new[] { typeof(Pawn), typeof(Pawn), typeof(float), typeof(float) })]
        public static class TendUtility_DiseaseQualityBonus
        {
            [HarmonyPostfix]
            public static void Postfix(Pawn doctor, Pawn patient, ref float __result)
            {
                if (!HospitalSpecializations.IsActive) return;
                if (doctor == null || patient == null || doctor.Faction != Faction.OfPlayer) return;
                if (!patient.IsPatient(out HospitalMapComponent hospital) || hospital.Specializations == null) return;

                float bonus = hospital.Specializations.GetDiseaseTendQualityBonus();
                if (bonus <= 0f) return;

                var hediffs = patient.health?.hediffSet?.hediffs;
                if (hediffs == null) return;

                bool hasTendableDisease = false;
                for (int i = 0; i < hediffs.Count; i++)
                {
                    Hediff h = hediffs[i];
                    if (!(h is Hediff_Injury) && h.TendableNow())
                    {
                        hasTendableDisease = true;
                        break;
                    }
                }

                if (hasTendableDisease)
                {
                    __result = Mathf.Clamp(__result + bonus, 0f, 1.3f);
                }
            }
        }

        /// <summary>
        /// Trauma L2 (-50% bleed rate for admitted hospital patients).
        /// </summary>
        [HarmonyPatch(typeof(HediffSet), nameof(HediffSet.BleedRateTotal), MethodType.Getter)]
        public static class HediffSet_PatientBleedRate
        {
            [HarmonyPostfix]
            public static void Postfix(HediffSet __instance, ref float __result)
            {
                if (__result <= 0f || !HospitalSpecializations.IsActive) return;
                Pawn pawn = __instance?.pawn;
                if (pawn == null || !pawn.IsPatient(out HospitalMapComponent hospital) || hospital.Specializations == null)
                {
                    return;
                }

                float mult = hospital.Specializations.GetPatientBleedRateMultiplier();
                if (mult < 1f)
                {
                    __result *= mult;
                }
            }
        }

        /// <summary>
        /// Epidemiology L3 (+35% immunity gain), Maternity/Recovery L1 (+30% immunity/recovery),
        /// and ICU/Quarantine ward (+20% immunity gain in clean rooms when Room Tiers & Wards is enabled).
        /// </summary>
        [HarmonyPatch(typeof(ImmunityRecord), nameof(ImmunityRecord.ImmunityChangePerTick))]
        public static class ImmunityRecord_PatientImmunityBonus
        {
            [HarmonyPostfix]
            public static void Postfix(Pawn pawn, bool sick, ref float __result)
            {
                if (!sick || __result <= 0f) return;
                bool specsActive = HospitalSpecializations.IsActive;
                bool wardsActive = HospitalMod.Settings.EnableRoomTiersAndWards;
                if (!specsActive && !wardsActive) return;

                if (pawn == null || !pawn.IsPatient(out HospitalMapComponent hospital))
                {
                    return;
                }

                float mult = 1f;
                if (specsActive && hospital.Specializations != null)
                {
                    mult *= hospital.Specializations.GetDiseaseImmunityGainMultiplier();
                    float recoveryBonus = hospital.Specializations.GetMaternityOrRecoveryBonus();
                    if (recoveryBonus > 0f)
                    {
                        mult *= 1f + recoveryBonus;
                    }
                }

                if (wardsActive)
                {
                    Building_Bed bed = pawn.CurrentBed();
                    CompHospitalBed comp = bed?.TryGetComp<CompHospitalBed>();
                    if (comp != null && comp.WardType == HospitalWardType.IcuQuarantine)
                    {
                        Room room = bed.GetRoom();
                        if (room != null && !room.PsychologicallyOutdoors && room.GetStat(RoomStatDefOf.Cleanliness) >= 0f)
                        {
                            mult *= 1.20f;
                        }
                    }
                }

                if (mult > 1f)
                {
                    __result *= mult;
                }
            }
        }
    }
}
