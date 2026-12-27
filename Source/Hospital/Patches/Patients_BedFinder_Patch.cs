using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital.Patches;

public class Patients_BedFinder_Patch
{
    /// <summary>
    /// Assigns the best medical bed to hospital patients based on Surgery, VIP status,
    /// Room Tiers, ICU/Quarantine, and Psychiatric/Rehab wards (zero LINQ / zero allocations).
    /// </summary>
    [HarmonyPatch(typeof(RestUtility), nameof(RestUtility.FindBedFor), typeof(Pawn), typeof(Pawn), typeof(bool), typeof(bool), typeof(GuestStatus?))]
    public class FindBedPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref Building_Bed __result, Pawn sleeper, Pawn traveler)
        {
            if (sleeper == null || sleeper.Map == null || sleeper.InBed())
            {
                return;
            }

            // Dedicated Allied Garrison Beds: guards sleep exclusively in Garrison beds,
            // and colonists/patients never claim Garrison beds.
            if (AlliedDefenseUtility.IsEnabled)
            {
                HospitalMapComponent mapHospital = sleeper.Map.GetComponent<HospitalMapComponent>();
                if (mapHospital != null && mapHospital.IsGarrisonGuard(sleeper))
                {
                    Building_Bed garrisonBed = null;
                    foreach (Building_Bed bed in sleeper.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
                    {
                        CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                        if (comp == null || !comp.Garrison) continue;
                        if (RestUtility.IsValidBedFor(bed, sleeper, traveler, checkSocialProperness: false))
                        {
                            garrisonBed = bed;
                            break;
                        }
                    }
                    __result = garrisonBed;
                    return;
                }

                if (__result != null)
                {
                    CompHospitalBed resComp = __result.TryGetComp<CompHospitalBed>();
                    if (resComp != null && resComp.Garrison)
                    {
                        __result = null;
                    }
                }
            }

            if (!sleeper.IsPatient(out HospitalMapComponent hospital))
            {
                // Non-patient colonists should not auto-pick psychiatric restraint beds unless restrained
                if (__result is Building_HospitalRestraintBed && !PsychiatricContainmentUtility.IsRestrained(sleeper))
                {
                    __result = null;
                }
                return;
            }

            hospital.GetPatientData(sleeper, out PatientData data);

            // Phase 2: Never assign a bed before Reception Check-In when a Reception Desk is active.
            // Downed patients are always rescued directly to beds; walking bleeding emergencies only bypass if enabled.
            bool bleedingBypass = HospitalMod.Settings.EmergenciesBypassReception
                && (sleeper.health?.hediffSet?.BleedRateTotal ?? 0f) > 0.35f;
            if (HospitalMod.Settings.EnableClinicalStagingAndReception
                && data != null
                && !data.CheckedInAtReception
                && !sleeper.Downed
                && !bleedingBypass
                && WorkGiver_ReceptionCheckIn.FindReceptionDesk(sleeper.Map) != null)
            {
                __result = null;
                return;
            }

            bool wantsSurgery = sleeper.health.surgeryBills.Count > 0;
            bool roomTiersEnabled = HospitalMod.Settings.EnableRoomTiersAndWards;
            bool requiresRestraintBed = data != null
                && data.NeedsRestraintBed
                && PsychiatricContainmentUtility.HasAnyRestraintBed(sleeper.Map);
            bool isPsychiatricPatient = data != null
                && (data.Type == PatientType.Rehab || data.NeedsRestraintBed || data.RestraintState != RestraintState.None);

            if (!roomTiersEnabled)
            {
                Building_Bed fallbackBed = null;
                foreach (Building_Bed bed in sleeper.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
                {
                    if (!bed.Medical) continue;
                    if (bed is Building_HospitalRestraintBed && !isPsychiatricPatient) continue;
                    if (requiresRestraintBed && !(bed is Building_HospitalRestraintBed)) continue;
                    CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                    if (comp == null || !comp.Hospital) continue;
                    if (!RestUtility.IsValidBedFor(bed, sleeper, traveler, checkSocialProperness: false)) continue;

                    if (isPsychiatricPatient && bed is Building_HospitalRestraintBed)
                    {
                        __result = bed;
                        return;
                    }
                    if (comp.Surgery == wantsSurgery)
                    {
                        __result = bed;
                        return;
                    }
                    fallbackBed ??= bed;
                }

                __result = fallbackBed;
                return;
            }

            // Scored bed matching when Room Tiers & Wards are enabled
            bool isVip = data != null && data.IsVip;
            bool isCharity = data != null && data.IsCharityPatient;
            bool charityStandardOnly = isCharity && hospital.CharityProgram != null && hospital.CharityProgram.RestrictToStandardWard;
            bool isRehab = data != null && data.Type == PatientType.Rehab;
            bool isRecoveryStage = HospitalMod.Settings.EnableClinicalStagingAndReception
                && data != null && data.Stage == PatientStage.Recovery;
            bool wantsIcu = !isRecoveryStage
                && data != null
                && (data.Type == PatientType.Disease || (sleeper.health?.hediffSet?.BleedRateTotal ?? 0f) > 0.35f);

            Building_Bed bestBed = null;
            float bestScore = float.MinValue;

            foreach (Building_Bed bed in sleeper.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (!bed.Medical) continue;
                if (bed is Building_HospitalRestraintBed && !isPsychiatricPatient) continue;
                if (requiresRestraintBed && !(bed is Building_HospitalRestraintBed)) continue;
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital) continue;
                if (!RestUtility.IsValidBedFor(bed, sleeper, traveler, checkSocialProperness: false)) continue;

                float score = 0f;

                // Surgery matching
                if (wantsSurgery)
                {
                    score += comp.Surgery ? 90f : -20f;
                }
                else if (comp.Surgery)
                {
                    score -= 15f;
                }

                // Ward matching
                if (isRehab)
                {
                    score += comp.WardType == HospitalWardType.PsychiatricRehab ? 95f : -30f;
                }
                else if (comp.WardType == HospitalWardType.PsychiatricRehab)
                {
                    score -= 50f; // Reserve rehab beds for rehab patients when possible
                }

                if (wantsIcu)
                {
                    score += comp.WardType == HospitalWardType.IcuQuarantine ? 85f : 0f;
                }
                else if (comp.WardType == HospitalWardType.IcuQuarantine)
                {
                    score -= 25f;
                }

                // Bed class & room privacy matching
                if (isVip)
                {
                    if (comp.BedClass == HospitalBedClass.VipSuite) score += 120f;
                    else if (comp.BedClass == HospitalBedClass.PrivateRoom) score += 50f;
                    else score -= 40f;

                    RoomEvaluation eval = RoomTierUtility.EvaluateBedRoom(bed);
                    if (eval.IsPrivate) score += 35f;
                    if (eval.Tier == HospitalRoomTier.LuxuryVip) score += 45f;
                    else if (eval.Tier == HospitalRoomTier.Comfortable) score += 15f;
                }
                else
                {
                    if (charityStandardOnly)
                    {
                        if (comp.BedClass == HospitalBedClass.StandardWard) score += 60f;
                        else score -= 180f; // Keep charity patients in standard ward when configured
                    }
                    else
                    {
                        if (comp.BedClass == HospitalBedClass.VipSuite) score -= 85f; // Keep VIP suites free for VIPs
                        else if (comp.BedClass == HospitalBedClass.PrivateRoom) score -= 10f;
                        else score += 10f;
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestBed = bed;
                }
            }

            if (bestBed != null)
            {
                __result = bestBed;
                hospital.ApplyBedRoomToPatient(sleeper, bestBed);
            }
            else
            {
                // Never allow hospital patients to claim non-hospital colonist beds when all hospital beds are full
                __result = null;
            }
        }
    }

    /// <summary>
    /// Allows active hospital patients (including hostile-faction truce/war-hospital patients and downed
    /// patients after social/faction fights) to legally use medical hospital beds, preventing vanilla
    /// RestUtility.IsValidBedFor from rejecting them during rescue or bed claiming.
    /// </summary>
    [HarmonyPatch(typeof(RestUtility), nameof(RestUtility.IsValidBedFor))]
    public static class HospitalPatient_IsValidBedFor_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Thing bedThing, Pawn sleeper, Pawn traveler, ref bool __result)
        {
            if (__result) return;
            if (sleeper == null || !(bedThing is Building_Bed bed)) return;
            if (!bed.Spawned || !bed.Medical || bed.ForPrisoners || bed.forOwnerType == BedOwnerType.Slave) return;
            if (bed.IsBurning() || !bed.def.building.bed_humanlike) return;
            if (traveler != null && bed.IsForbidden(traveler)) return;
            if (!sleeper.IsPatient(out _)) return;

            CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
            if (comp == null || !comp.Hospital) return;

            // Bed must have an unoccupied slot (or already be claimed by this sleeper)
            if (bed.CurOccupants != null)
            {
                int occupiedByOthers = 0;
                foreach (Pawn occ in bed.CurOccupants)
                {
                    if (occ != null && occ != sleeper) occupiedByOthers++;
                }
                if (occupiedByOthers >= bed.SleepingSlotsCount) return;
            }

            if (traveler != null && !traveler.CanReserve(bed, bed.SleepingSlotsCount, 0)) return;

            __result = true;
        }
    }

    /// <summary>
    /// Psychiatric/Rehab patients have no wounds, diseases, or surgery bills, so vanilla
    /// HealthAIUtility.ShouldSeekMedicalRest returns false. Because RestUtility.IsValidBedFor
    /// rejects medical beds when ShouldSeekMedicalRest is false (and Toils_LayDown wakes them up),
    /// Rehab patients could never claim Psychiatric/Rehab beds and sat in the waiting room instead.
    /// </summary>
    [HarmonyPatch(typeof(HealthAIUtility), nameof(HealthAIUtility.ShouldSeekMedicalRest))]
    public static class RehabShouldSeekMedicalRest_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (__result || pawn == null || pawn.Dead || pawn.Map == null) return;
            if (pawn.IsPatient(out HospitalMapComponent hospital)
                && hospital.GetPatientData(pawn, out PatientData data)
                && data.Type == PatientType.Rehab
                && GenDate.TicksGame < data.RehabStayEndTick)
            {
                __result = true;
            }
        }
    }
}
