using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Hospital.Patches;

public class PatientOutcome_Patches
{
    /// <summary>
    /// Handle a patient that died
    /// </summary>
    [HarmonyPatch(typeof(Pawn), "Kill")]
    public static class Kill
    {
        [HarmonyPrefix]
        public static void Prefix(Pawn __instance)
        {
            // not IsPatient: a patient dying while being carried has no Map and would be missed
            HospitalMapComponent.FindHospitalOf(__instance)?.PatientDied(__instance);
        }
    }
    
    /*
     * from a  failed surgery you should not receive money
     */
    [HarmonyPatch(typeof(SurgeryOutcome_Failure), "TryGainBotchedSurgeryThought")]
    public static class TryGainBotchedSurgeryThought
    {
        [HarmonyPrefix]
        public static void Prefix(Pawn patient, Pawn surgeon)
        {
            if (patient.IsPatient(out var hospital)) hospital.SurgeryFailed(patient);
        }
    }
    
    /*
     * no extra goodwill when running a hospital - the goodwill already has been given
     */
    
    [HarmonyPatch(typeof(Faction), "Notify_MemberExitedMap")]
    public static class Notify_MemberExitedMap
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn member, bool freed)
        {
            // a patient carried off the map by a faction mate is not spawned, so don't rely on Map
            HospitalMapComponent hospital = HospitalMapComponent.FindHospitalOf(member);
            if (hospital != null)
            {
                hospital.PatientLeftTheMap(member);
                return false;
            }
            return true;
        }
    }

    /*
     * Dev Mode "Pass to world" or external mod despawn+PassToWorld bypasses normal discharge and
     * Faction.Notify_MemberExitedMap. Clean up the patient roster, hostFaction, and any patient Lord
     * immediately so no NullReferenceException or orphaned Lord occurs.
     */
    [HarmonyPatch(typeof(WorldPawns), nameof(WorldPawns.PassToWorld))]
    public static class PassToWorld_CleanupPatient
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn)
        {
            if (pawn == null) return;
            HospitalMapComponent hospital = HospitalMapComponent.FindHospitalOf(pawn);
            if (hospital != null)
            {
                hospital.HandlePawnLostAbruptly(pawn, PawnLostCondition.Vanished);
                return;
            }
            // Even if already removed from Patients, make sure no patient Lord on any map still owns this pawn
            if (Find.Maps != null)
            {
                for (int i = 0; i < Find.Maps.Count; i++)
                {
                    Find.Maps[i]?.GetComponent<HospitalMapComponent>()?.RemovePawnFromPatientLords(pawn);
                }
            }
        }
    }

    /*
     * A captured patient that gets recruited joins the player faction. Clear any lingering
     * patient state, otherwise the new colonist keeps the "Patient" go-to-bed duty and just
     * wanders / refuses to work. Arrest keeps the pawn's original faction, so this only fires
     * on the recruit -> player-faction transition.
     */
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.SetFaction))]
    public static class SetFaction_ClearPatientState
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn __instance, Faction newFaction)
        {
            if (newFaction == Faction.OfPlayer
                && HospitalMod.Settings.PreventPatientsFromJoining
                && __instance != null
                && !__instance.IsPrisoner
                && !__instance.IsSlave
                && HospitalMapComponent.IsHospitalPatientOrRecent(__instance))
            {
                if (__instance.mindState != null)
                {
                    __instance.mindState.WillJoinColonyIfRescued = false;
                }
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] Blocked patient '{__instance.LabelShort}' from joining player colony (PreventPatientsFromJoining=true).");
                }
                return false;
            }
            return true;
        }

        [HarmonyPostfix]
        public static void Postfix(Pawn __instance, Faction newFaction)
        {
            if (newFaction != Faction.OfPlayer) return;
            __instance?.MapHeld?.GetComponent<HospitalMapComponent>()?.StopBeingPatient(__instance);
        }
    }

    /*
     * Prevent rescued hospital patients from randomly joining the player's colony via
     * RimWorld's vanilla "rescued pawn joins colony" mechanic. Uses IsHospitalPatientOrRecent so
     * active patients, freshly discharged patients, failed-surgery patients, and patients whose
     * Lord ended early are all covered while still on the map.
     */
    [HarmonyPatch(typeof(Pawn_MindState), nameof(Pawn_MindState.AnythingPreventsJoiningColonyIfRescued), MethodType.Getter)]
    public static class AnythingPreventsJoiningColonyIfRescued_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_MindState __instance, ref bool __result)
        {
            if (__result || !HospitalMod.Settings.PreventPatientsFromJoining) return;
            if (__instance?.pawn != null && HospitalMapComponent.IsHospitalPatientOrRecent(__instance.pawn))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn_MindState), nameof(Pawn_MindState.WillJoinColonyIfRescued), MethodType.Getter)]
    public static class WillJoinColonyIfRescued_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_MindState __instance, ref bool __result)
        {
            if (!__result || !HospitalMod.Settings.PreventPatientsFromJoining) return;
            if (__instance?.pawn != null && HospitalMapComponent.IsHospitalPatientOrRecent(__instance.pawn))
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn_MindState), nameof(Pawn_MindState.WillJoinColonyIfRescued), MethodType.Setter)]
    public static class WillJoinColonyIfRescued_Setter_Patch
    {
        [HarmonyPrefix]
        public static void Prefix(Pawn_MindState __instance, ref bool value)
        {
            if (!value || !HospitalMod.Settings.PreventPatientsFromJoining) return;
            if (__instance?.pawn != null && HospitalMapComponent.IsHospitalPatientOrRecent(__instance.pawn))
            {
                value = false;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.Notify_RescuedBy))]
    public static class Notify_RescuedBy_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_RelationsTracker __instance)
        {
            if (!HospitalMod.Settings.PreventPatientsFromJoining) return;
            Pawn pawn = __instance?.pawn;
            if (pawn != null && pawn.mindState != null && HospitalMapComponent.IsHospitalPatientOrRecent(pawn))
            {
                pawn.mindState.willJoinColonyIfRescuedInt = false;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn_MindState), nameof(Pawn_MindState.JoinColonyBecauseRescuedBy))]
    public static class JoinColonyBecauseRescuedBy_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn_MindState __instance)
        {
            if (!HospitalMod.Settings.PreventPatientsFromJoining) return true;
            if (__instance?.pawn != null && HospitalMapComponent.IsHospitalPatientOrRecent(__instance.pawn))
            {
                __instance.willJoinColonyIfRescuedInt = false;
                return false;
            }
            return true;
        }
    }
}