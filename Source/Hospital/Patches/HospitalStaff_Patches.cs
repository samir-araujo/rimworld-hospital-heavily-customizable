using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital.Patches
{
    /// <summary>
    /// Enforces 24h Hospital Staff Shift Roles:
    /// - Strict Duty Mode: colonist on an active hospital role shift focuses exclusively on
    ///   tasks relevant to that role (never wandering off to mine/sow across the map).
    /// - Flexible Duty Mode: colonist prioritizes hospital tasks and falls back to normal colony work.
    /// Zero allocations / zero LINQ on the hot path.
    /// </summary>
    [HarmonyPatch(typeof(JobGiver_Work), nameof(JobGiver_Work.PawnCanUseWorkGiver))]
    public static class HospitalStaff_WorkFilter_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, WorkGiver giver, ref bool __result)
        {
            if (!__result || pawn == null || giver?.def == null) return;
            if (!HospitalStaffSchedule.IsEnabled) return;
            if (!pawn.IsColonist || pawn.Map == null || pawn.Drafted) return;

            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            HospitalStaffSchedule schedule = hospital?.StaffSchedule;
            if (schedule == null) return;

            HospitalStaffRole role = schedule.GetCurrentRole(pawn, pawn.Map);
            if (role == HospitalStaffRole.None) return;

            // Only restrict non-hospital colony work when Strict Duty Mode is active for this pawn.
            if (!schedule.IsStrictModeFor(pawn)) return;

            // Always allow emergency firefighting & self-care / patient bed rest
            WorkTypeDef wt = giver.def.workType;
            if (wt == null) return;
            string wtName = wt.defName;
            if (wtName == "Firefighter" || wtName == "Patient" || wtName == "PatientBedRest" || wtName == "BasicWorker")
            {
                return;
            }

            if (!IsWorkGiverAllowedForStrictRole(role, giver.def, wtName))
            {
                __result = false;
            }
        }

        private static bool IsWorkGiverAllowedForStrictRole(HospitalStaffRole role, WorkGiverDef giverDef, string wtName)
        {
            string defName = giverDef.defName;
            switch (role)
            {
                case HospitalStaffRole.Doctor:
                    return wtName == "Doctor"
                        || defName.StartsWith("Hospital_AutoBloodTransfusion")
                        || defName.StartsWith("Hospital_TrainMedicine");

                case HospitalStaffRole.Nurse:
                    return wtName == "Doctor"
                        || defName == "Hospital_VipRoomService"
                        || defName == "FeedPatient"
                        || defName == "TendOther";

                case HospitalStaffRole.Receptionist:
                    return defName == "Hospital_ReceptionCheckIn"
                        || defName == "Hospital_RestockVending"
                        || defName == "Hospital_CollectVendingCash"
                        || defName == "Hospital_VipRoomService"
                        || defName == "Hospital_StaffReceptionPost"
                        || defName == "Hospital_CarryCorpseToBier"
                        || defName == "Hospital_CremateAndDeliverUrn";

                case HospitalStaffRole.Janitor:
                    return wtName == "Cleaning"
                        || defName == "FixBrokenDownBuilding"
                        || defName == "Repair";

                case HospitalStaffRole.Security:
                    return wtName == "Warden"
                        || defName == "Hospital_SecurityPatrol";

                default:
                    return true;
            }
        }
    }

    /// <summary>
    /// Prevents on-duty Hospital Security staff from fleeing threats (patient outbursts,
    /// manhunting/predator animals hunting patients, or raiders) while healthy and capable of violence,
    /// so Security steps in to protect the hospital instead of running away.
    /// </summary>
    [HarmonyPatch(typeof(SelfDefenseUtility), nameof(SelfDefenseUtility.ShouldStartFleeing))]
    public static class HospitalSecurity_NoFleeOutburst_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn pawn, ref bool __result)
        {
            if (pawn == null || !pawn.IsColonist || pawn.Map == null || pawn.Drafted) return true;
            if (!HospitalStaffSchedule.IsEnabled) return true;
            if (pawn.WorkTagIsDisabled(WorkTags.Violent)) return true;

            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.StaffSchedule == null) return true;
            if (hospital.StaffSchedule.GetCurrentRole(pawn, pawn.Map) != HospitalStaffRole.Security) return true;

            // On-duty Security holds their ground to protect patients and staff
            if (pawn.health == null || pawn.health.summaryHealth.SummaryHealthPercent >= 0.35f)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
}
