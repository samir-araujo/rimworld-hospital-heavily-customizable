using System;
using HarmonyLib;
using Hospital.Utilities;
using LudeonTK;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Hospital.Patches;

public class PatientOutcome_Patches
{
    /// <summary>
    /// Temporarily set while the player's own "Accept" click on ChoiceLetter_RescueJoinOffer
    /// is applying Pawn.SetFaction(Faction.OfPlayer), so our global guard lets it through.
    /// </summary>
    internal static Pawn AllowingApprovedJoinFor;

    internal static bool ShouldInterceptAutoJoin(Pawn pawn, Faction newFaction)
    {
        if (newFaction != Faction.OfPlayer || !HospitalMod.Settings.PreventPatientsFromJoining)
        {
            return false;
        }
        if (Current.ProgramState != ProgramState.Playing)
        {
            return false;
        }
        if (pawn == null || pawn.Dead || pawn.Destroyed || pawn.Faction == Faction.OfPlayer)
        {
            return false;
        }
        if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
        {
            return false;
        }
        if (AllowingApprovedJoinFor == pawn)
        {
            return false;
        }
        // Intentional colony recruitment of prisoners/slaves must always work normally
        if (pawn.IsPrisoner || pawn.IsSlave)
        {
            return false;
        }
        // Newborn colonists
        if (pawn.ageTracker != null && pawn.ageTracker.AgeBiologicalTicks < 600)
        {
            return false;
        }
        // Allow explicit Dev Mode / Debug Console actions
        if (IsDevModeAction())
        {
            return false;
        }
        // Allow vanilla interactive choice letters where the player already clicked Accept
        if (IsFromVanillaAcceptChoiceLetter())
        {
            return false;
        }
        return true;
    }

    private static bool IsDevModeAction()
    {
        if (!Prefs.DevMode) return false;
        if (DebugTools.curTool != null) return true;
        if (Find.WindowStack != null && Find.WindowStack.IsOpen<Dialog_Debug>()) return true;
        return false;
    }

    private static bool IsFromVanillaAcceptChoiceLetter()
    {
        string trace = Environment.StackTrace;
        if (string.IsNullOrEmpty(trace)) return false;
        return trace.IndexOf("ChoiceLetter_AcceptJoiner", StringComparison.Ordinal) >= 0
            || trace.IndexOf("ChoiceLetter_AcceptCreepJoiner", StringComparison.Ordinal) >= 0;
    }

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
     * from a failed surgery you should not receive money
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
     * Global guard: whenever PreventPatientsFromJoining (ask-before-joining) is enabled,
     * intercept any non-dev, non-prisoner humanlike attempt to join Faction.OfPlayer and
     * present an Accept/Decline choice letter instead of silently adding them to the colony.
     * When a join IS approved (or a prisoner is recruited), clean up any lingering patient state.
     */
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.SetFaction))]
    public static class SetFaction_ClearPatientState
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn __instance, Faction newFaction, Pawn recruiter)
        {
            if (ShouldInterceptAutoJoin(__instance, newFaction))
            {
                if (__instance.mindState != null)
                {
                    __instance.mindState.willJoinColonyIfRescuedInt = false;
                }
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] Intercepted Pawn.SetFaction(OfPlayer) for '{__instance.LabelShort}' — sending Accept/Decline choice letter.");
                }
                ChoiceLetter_RescueJoinOffer.SendOffer(__instance, recruiter);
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

    [HarmonyPatch(typeof(Thing), nameof(Thing.SetFactionDirect))]
    public static class SetFactionDirect_BlockPatientJoin
    {
        [HarmonyPrefix]
        public static bool Prefix(Thing __instance, Faction newFaction)
        {
            if (__instance is Pawn pawn && ShouldInterceptAutoJoin(pawn, newFaction))
            {
                if (pawn.mindState != null)
                {
                    pawn.mindState.willJoinColonyIfRescuedInt = false;
                }
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] Intercepted Thing.SetFactionDirect(OfPlayer) for '{pawn.LabelShort}' — sending Accept/Decline choice letter.");
                }
                ChoiceLetter_RescueJoinOffer.SendOffer(pawn, null);
                return false;
            }
            return true;
        }
    }

    /*
     * Intercept RimWorld's vanilla rescue-join flow before it changes faction or sends the
     * unconditional "Rescued pawn joined" letter, replacing it with an Accept/Decline choice letter.
     */
    [HarmonyPatch(typeof(Pawn_MindState), nameof(Pawn_MindState.JoinColonyBecauseRescuedBy))]
    public static class JoinColonyBecauseRescuedBy_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn_MindState __instance, Pawn by)
        {
            if (!HospitalMod.Settings.PreventPatientsFromJoining) return true;
            Pawn pawn = __instance?.pawn;
            if (pawn == null || pawn.Faction == Faction.OfPlayer || pawn.IsPrisoner || pawn.IsSlave) return true;

            __instance.willJoinColonyIfRescuedInt = false;
            if (HospitalMod.Settings.EnableDebugLogging)
            {
                Log.Message($"[Hospital] Intercepted JoinColonyBecauseRescuedBy for '{pawn.LabelShort}' (rescuer='{by?.LabelShort ?? "none"}') — sending Accept/Decline choice letter.");
            }
            ChoiceLetter_RescueJoinOffer.SendOffer(pawn, by);
            return false;
        }
    }

    [HarmonyPatch(typeof(RestUtility), nameof(RestUtility.TuckIntoBed))]
    public static class TuckIntoBed_TrackHospitalRescue
    {
        [HarmonyPrefix]
        public static void Prefix(Building_Bed bed, Pawn takee)
        {
            if (takee == null || takee.Faction == Faction.OfPlayer || takee.IsPrisoner || takee.IsSlave) return;
            CompHospitalBed comp = bed?.TryGetComp<CompHospitalBed>();
            if (comp != null && (comp.Hospital || comp.Garrison))
            {
                (bed.Map ?? takee.MapHeld)?.GetComponent<HospitalMapComponent>()?.MarkKnownHospitalPawn(takee);
            }
        }
    }
}
