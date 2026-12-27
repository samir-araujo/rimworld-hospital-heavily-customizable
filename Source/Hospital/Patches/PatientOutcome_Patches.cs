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

    /// <summary>
    /// Tracks a pawn whose automatic SetFaction(OfPlayer) was just intercepted in the current frame,
    /// so any immediate bogus "joined the colony!" message/letter sent by the caller right after
    /// SetFaction returns is cleanly suppressed.
    /// </summary>
    private static Pawn lastInterceptedJoinPawn;
    private static int lastInterceptedJoinFrame = -1;

    internal static void MarkInterceptedJoinThisFrame(Pawn pawn)
    {
        lastInterceptedJoinPawn = pawn;
        lastInterceptedJoinFrame = UnityEngine.Time.frameCount;
    }

    internal static bool IsSuppressedJoinNotification(LookTargets lookTargets)
    {
        if (lastInterceptedJoinPawn == null || UnityEngine.Time.frameCount != lastInterceptedJoinFrame)
        {
            return false;
        }
        if (lookTargets == null || !lookTargets.IsValid()) return false;
        var targets = lookTargets.targets;
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].Thing == lastInterceptedJoinPawn)
            {
                return true;
            }
        }
        return false;
    }

    internal static bool ShouldInterceptAutoJoin(Pawn pawn, Faction newFaction)
    {
        if (!HospitalMod.Settings.PreventPatientsFromJoining || Current.ProgramState != ProgramState.Playing)
        {
            return false;
        }
        Faction playerFaction = Faction.OfPlayerSilentFail;
        if (playerFaction == null || newFaction != playerFaction)
        {
            return false;
        }
        if (pawn == null || pawn.Destroyed || pawn.MapHeld == null || pawn.Faction == playerFaction)
        {
            return false;
        }
        // Guard pawn.health before checking pawn.Dead: during PawnGenerator.TryGenerateNewPawnInternal,
        // SetFactionDirect runs before PawnComponentsUtility.CreateInitialComponents initializes pawn.health.
        if (pawn.health == null || pawn.Dead)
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
        // Allow character-editing mods (Character Editor, Prepare Carefully, etc.) when their UI or map targeter is active
        if (IsCharacterEditorWindowOpen())
        {
            return false;
        }
        if (Find.Targeter != null && Find.Targeter.IsTargeting)
        {
            string srcType = Find.Targeter.targetingSource?.GetType().FullName;
            if (!string.IsNullOrEmpty(srcType)
                && (srcType.IndexOf("CharacterEditor", StringComparison.OrdinalIgnoreCase) >= 0
                    || srcType.IndexOf("PrepareCarefully", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return false;
            }
        }
        // Allow vanilla interactive choice letters, pawn generation, loading, and character-editor actions
        if (IsAllowedCallerStack())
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

    private static bool IsCharacterEditorWindowOpen()
    {
        WindowStack stack = Find.WindowStack;
        if (stack == null) return false;
        var windows = stack.Windows;
        for (int i = 0; i < windows.Count; i++)
        {
            string typeName = windows[i]?.GetType().FullName;
            if (string.IsNullOrEmpty(typeName)) continue;
            if (typeName.IndexOf("CharacterEditor", StringComparison.OrdinalIgnoreCase) >= 0
                || typeName.IndexOf("PrepareCarefully", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsAllowedCallerStack()
    {
        string trace = Environment.StackTrace;
        if (string.IsNullOrEmpty(trace)) return false;
        return trace.IndexOf("ChoiceLetter_AcceptJoiner", StringComparison.Ordinal) >= 0
            || trace.IndexOf("ChoiceLetter_AcceptCreepJoiner", StringComparison.Ordinal) >= 0
            || trace.IndexOf("PawnGenerator", StringComparison.Ordinal) >= 0
            || trace.IndexOf("CharacterEditor", StringComparison.OrdinalIgnoreCase) >= 0
            || trace.IndexOf("PrepareCarefully", StringComparison.OrdinalIgnoreCase) >= 0
            || trace.IndexOf("Scribe", StringComparison.Ordinal) >= 0
            || trace.IndexOf("DebugActions", StringComparison.Ordinal) >= 0
            || trace.IndexOf("DebugTools", StringComparison.Ordinal) >= 0;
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
                MarkInterceptedJoinThisFrame(__instance);
                ChoiceLetter_RescueJoinOffer.SendOffer(__instance, recruiter);
                return false;
            }
            return true;
        }

        [HarmonyPostfix]
        public static void Postfix(Pawn __instance, Faction newFaction)
        {
            if (Current.ProgramState != ProgramState.Playing) return;
            Faction playerFaction = Faction.OfPlayerSilentFail;
            if (playerFaction == null || newFaction != playerFaction) return;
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
                MarkInterceptedJoinThisFrame(pawn);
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

    /*
     * In RimWorld 1.7, Pawn_HealthTracker.MakeUndowned directly checks mindState.WillJoinColonyIfRescued,
     * calls SetFaction(OfPlayer), and immediately shows the vanilla "joined colony" message/letter even if
     * SetFaction was cancelled. Clearing willJoinColonyIfRescuedInt BEFORE MakeUndowned runs prevents the
     * bogus "joined" message from ever appearing alongside our Accept/Decline choice letter.
     */
    [HarmonyPatch(typeof(Pawn_HealthTracker), "MakeUndowned")]
    public static class MakeUndowned_InterceptRescueJoin_Patch
    {
        [HarmonyPrefix]
        public static void Prefix(Pawn_HealthTracker __instance)
        {
            if (!HospitalMod.Settings.PreventPatientsFromJoining || Current.ProgramState != ProgramState.Playing) return;
            Pawn pawn = __instance?.pawn;
            if (pawn == null || pawn.Dead || pawn.Destroyed || pawn.IsPrisoner || pawn.IsSlave) return;
            Faction playerFaction = Faction.OfPlayerSilentFail;
            if (playerFaction == null || pawn.Faction == playerFaction) return;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) return;

            if (pawn.mindState != null && pawn.mindState.WillJoinColonyIfRescued)
            {
                pawn.mindState.willJoinColonyIfRescuedInt = false;
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] Intercepted MakeUndowned rescue-join for '{pawn.LabelShort}' — sending Accept/Decline choice letter without vanilla join message.");
                }
                MarkInterceptedJoinThisFrame(pawn);
                ChoiceLetter_RescueJoinOffer.SendOffer(pawn, null);
            }
        }
    }

    /*
     * Suppress bogus vanilla/mod "joined the colony!" messages or letters emitted in the exact same
     * frame immediately after we intercepted a pawn's SetFaction(OfPlayer), while always letting
     * our own ChoiceLetter_RescueJoinOffer through.
     */
    [HarmonyPatch(typeof(Messages), nameof(Messages.Message), new[] { typeof(string), typeof(LookTargets), typeof(MessageTypeDef), typeof(bool) })]
    public static class Messages_SuppressBogusJoinMessage_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix(LookTargets lookTargets)
        {
            return !IsSuppressedJoinNotification(lookTargets);
        }
    }

    [HarmonyPatch(typeof(LetterStack), nameof(LetterStack.ReceiveLetter), new[] { typeof(Letter), typeof(string), typeof(int), typeof(bool) })]
    public static class LetterStack_SuppressBogusJoinLetter_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix(Letter let)
        {
            if (let == null || let is ChoiceLetter_RescueJoinOffer) return true;
            return !IsSuppressedJoinNotification(let.lookTargets);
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
