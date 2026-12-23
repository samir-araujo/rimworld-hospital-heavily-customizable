using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using Verse;

namespace Hospital.Utilities
{
    public static class HospitalDebugActions
    {
        private const string Category = "Hospital";

        [DebugAction(Category, "Spawn patient now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnPatientNow()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail("PatientArrives");
            if (def == null)
            {
                Messages.Message("PatientArrives IncidentDef not found.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            if (!def.Worker.TryExecute(parms))
            {
                Messages.Message("PatientArrives did not fire (check Hospital Policies: open, free beds, no danger).", MessageTypeDefOf.RejectInput, false);
            }
        }

        [DebugAction(Category, "Spawn mass casualty now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnMassCasualtyNow()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail("MassCasualtyEvent");
            if (def == null)
            {
                Messages.Message("MassCasualtyEvent IncidentDef not found.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            if (!def.Worker.TryExecute(parms))
            {
                Messages.Message("MassCasualtyEvent did not fire (check Hospital Policies: open, MCE enabled, free beds).", MessageTypeDefOf.RejectInput, false);
            }
        }

        [DebugAction(Category, "Add +100 Reputation XP", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddReputationXp100()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.DebugAddXp(100, "Debug (+100 XP)", Find.CurrentMap);
        }

        [DebugAction(Category, "Add -50 Reputation XP", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void RemoveReputationXp50()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.DebugAddXp(-50, "Debug (-50 XP)", Find.CurrentMap);
        }

        [DebugAction(Category, "Add +30 Altruistic", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddAltruistic()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.AltruismScore += 30f;
            Messages.Message($"[Hospital Debug] Altruistic = {hospital.Reputation.AltruismScore:0} (Active: {hospital.Reputation.Alignment})", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Add +30 Corporate", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddCorporate()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.CorporateScore += 30f;
            Messages.Message($"[Hospital Debug] Corporate = {hospital.Reputation.CorporateScore:0} (Active: {hospital.Reputation.Alignment})", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Add +30 Clandestine", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddClandestine()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.ClandestineScore += 30f;
            Messages.Message($"[Hospital Debug] Clandestine = {hospital.Reputation.ClandestineScore:0} (Active: {hospital.Reputation.Alignment})", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Reset Reputation & Alignment", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ResetReputation()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            hospital.Reputation = new HospitalReputation();
            Messages.Message("[Hospital Debug] Reputation and Alignment reset.", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Add +1 Specialization Point", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddSpecializationPoint()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Specializations == null) return;
            hospital.Specializations.BonusDebugPoints++;
            int avail = hospital.Specializations.GetAvailablePoints(hospital.Reputation);
            Messages.Message($"[Hospital Debug] +1 Specialization Point (Available: {avail}).", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Reset Specializations (free)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ResetSpecializationsFree()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Specializations == null) return;
            hospital.Specializations.TryRespec(ignoreCooldown: true);
        }

        [DebugAction(Category, "Cure & discharge patient", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void CurePatientNow(Pawn pawn)
        {
            if (pawn == null || !pawn.IsPatient(out HospitalMapComponent hospital))
            {
                Messages.Message("[Hospital Debug] Selected pawn is not an active patient.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<Hediff> hediffs = new List<Hediff>(pawn.health.hediffSet.hediffs);
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h.def.isBad || h is Hediff_Injury || h.TendableNow())
                {
                    pawn.health.RemoveHediff(h);
                }
            }

            if (hospital.GetPatientData(pawn, out PatientData data))
            {
                data.HasPendingSurgeryBill = false;
                if (data.Bill <= 0f && data.SurgeryBill <= 0f)
                {
                    data.Bill = 120f;
                }
            }

            hospital.PatientLeaves(pawn);
        }
    }
}
