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

        [DebugAction(Category, "Spawn VIP patient now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnVipPatientNow()
        {
            SpawnSpecialPatientDebug(isVip: true, isRehab: false);
        }

        [DebugAction(Category, "Spawn Rehab patient now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnRehabPatientNow()
        {
            SpawnSpecialPatientDebug(isVip: false, isRehab: true);
        }

        private static void SpawnSpecialPatientDebug(bool isVip, bool isRehab)
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            Faction faction = null;
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (!f.IsPlayer && !f.defeated && !f.Hidden && f.AllyOrNeutralTo(Faction.OfPlayer) && f.def.humanlikeFaction)
                {
                    faction = f;
                    break;
                }
            }
            if (faction == null)
            {
                Messages.Message("[Hospital Debug] No eligible neutral/allied faction found.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn pawn = IncidentHelper.GeneratePawn(faction);
            IncidentHelper.SetUpNewPatient(pawn);
            PatientType type = isRehab ? PatientType.Rehab : PatientType.Wounds;
            PatientData data = new PatientData(GenDate.TicksGame, pawn.MarketValue, pawn.needs.mood.curLevelInt, type)
            {
                IsVip = isVip
            };

            IntVec3 loc = DropCellFinder.TryFindSafeLandingSpotCloseToColony(map, IntVec2.Two);
            GenSpawn.Spawn(pawn, loc, map);
            PatientUtility.DamagePawn(pawn, data, hospital);
            hospital.PatientArrived(pawn, data);
            pawn.foodRestriction = new Pawn_FoodRestrictionTracker(pawn)
            {
                CurrentFoodPolicy = hospital.PatientFoodPolicy
            };
            Verse.AI.Group.LordMaker.MakeNewLord(faction, new LordJob_VisitColonyAsPatient(faction), map, new List<Pawn> { pawn });

            string kind = isVip ? "VIP" : "Rehab";
            Messages.Message($"[Hospital Debug] Spawned {kind} patient: {pawn.LabelShortCap}.", pawn, MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Cure & discharge patient", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void CurePatientNow(Pawn pawn)
        {
            if (pawn == null || !pawn.IsPatient(out HospitalMapComponent hospital))
            {
                Messages.Message("[Hospital Debug] Selected pawn is not an active patient.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            CureAndDischargeSinglePatient(pawn, hospital);
        }

        [DebugAction(Category, "Cure & discharge ALL patients", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void CureAllPatientsNow()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            List<Pawn> activePatients = new List<Pawn>();
            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && !pair.Key.Dead && !pair.Key.Destroyed && !pair.Value.Dismissed)
                {
                    activePatients.Add(pair.Key);
                }
            }

            if (activePatients.Count == 0)
            {
                Messages.Message("[Hospital Debug] No active patients to cure.", MessageTypeDefOf.NeutralEvent, false);
                return;
            }

            for (int i = 0; i < activePatients.Count; i++)
            {
                CureAndDischargeSinglePatient(activePatients[i], hospital);
            }

            Messages.Message($"[Hospital Debug] Cured and discharged {activePatients.Count} patient(s).", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Full heal pawn (restore limbs & conditions)", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void FullHealAnyPawn(Pawn pawn)
        {
            if (pawn == null || pawn.Dead)
            {
                Messages.Message("[Hospital Debug] Select a living pawn to heal.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            FullHealPawnInternal(pawn);
            Messages.Message($"[Hospital Debug] Fully healed {pawn.LabelShortCap} (limbs & conditions restored).", MessageTypeDefOf.PositiveEvent, false);
        }

        private static void CureAndDischargeSinglePatient(Pawn pawn, HospitalMapComponent hospital)
        {
            FullHealPawnInternal(pawn);

            if (hospital.GetPatientData(pawn, out PatientData data))
            {
                data.HasPendingSurgeryBill = false;
                data.RehabStayEndTick = 0;
                if (data.Bill <= 0f && data.SurgeryBill <= 0f)
                {
                    data.Bill = 120f;
                }
            }

            hospital.PatientLeaves(pawn);
        }

        private static void FullHealPawnInternal(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return;

            // Remove missing parts first (restoring limbs/organs), then all injuries, diseases, addictions, and negative conditions.
            // Keeps beneficial implants/bionics intact.
            List<Hediff> hediffs = new List<Hediff>(pawn.health.hediffSet.hediffs);
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null) continue;
                bool shouldRemove = h is Hediff_MissingPart
                    || h is Hediff_Injury
                    || h is Hediff_Addiction
                    || h.def.isBad
                    || h.TendableNow()
                    || h.def == HediffDefOf.BloodLoss
                    || h.def == HediffDefOf.Anesthetic
                    || h.def == HediffDefOf.Malnutrition
                    || h.def == HediffDefOf.Hypothermia
                    || h.def == HediffDefOf.Heatstroke
                    || h.def == HediffDefOf.ToxicBuildup;

                if (shouldRemove)
                {
                    pawn.health.RemoveHediff(h);
                }
            }

            pawn.health.hediffSet.DirtyCache();
            pawn.health.capacities.Clear();
            pawn.health.CheckForStateChange(null, null);
        }
    }
}
