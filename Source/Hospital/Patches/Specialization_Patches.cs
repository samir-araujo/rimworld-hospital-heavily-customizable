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
        /// Surgery L1 (+10% surgery success chance) and Trauma L1 (+15% tending speed)
        /// when colony doctors are treating active hospital patients.
        /// </summary>
        [HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValueUnfinalized))]
        public static class StatWorker_SpecializationBonuses
        {
            [HarmonyPostfix]
            public static void Postfix(StatDef ___stat, StatRequest req, ref float __result)
            {
                if (!HospitalSpecializations.IsActive) return;
                if (___stat != StatDefOf.MedicalSurgerySuccessChance && ___stat != StatDefOf.MedicalTendSpeed)
                {
                    return;
                }

                Pawn doctor = req.Thing as Pawn;
                if (doctor == null || doctor.Faction != Faction.OfPlayer || doctor.Map == null)
                {
                    return;
                }

                Pawn target = doctor.CurJob?.targetA.Thing as Pawn;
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
                    if (bonus > 0f)
                    {
                        __result *= 1f + bonus;
                    }
                }
            }
        }

        /// <summary>
        /// Epidemiology L2 (+15% disease tend quality) when tending patients with active diseases.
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
        /// Trauma L2 (-30% bleed rate for admitted hospital patients).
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
        /// Epidemiology L3 (+15% immunity gain) and non-Biotech Maternity/Recovery L1 (+15% recovery/immunity).
        /// </summary>
        [HarmonyPatch(typeof(ImmunityRecord), nameof(ImmunityRecord.ImmunityChangePerTick))]
        public static class ImmunityRecord_PatientImmunityBonus
        {
            [HarmonyPostfix]
            public static void Postfix(Pawn pawn, bool sick, ref float __result)
            {
                if (!sick || __result <= 0f || !HospitalSpecializations.IsActive) return;
                if (pawn == null || !pawn.IsPatient(out HospitalMapComponent hospital) || hospital.Specializations == null)
                {
                    return;
                }

                float mult = hospital.Specializations.GetDiseaseImmunityGainMultiplier();
                if (!ModsConfig.BiotechActive)
                {
                    float recoveryBonus = hospital.Specializations.GetMaternityOrRecoveryBonus();
                    if (recoveryBonus > 0f)
                    {
                        mult *= 1f + recoveryBonus;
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
