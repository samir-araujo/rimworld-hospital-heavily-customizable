using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Hospital
{
    public class Trigger_SentAway : Trigger
    {
        public override bool ActivateOn(Lord lord, TriggerSignal signal)
        {
            if (signal.type == TriggerSignalType.Tick && Find.TickManager.TicksAbs % 250 == 0)
            {
                if (lord?.ownedPawns == null || lord.ownedPawns.Count == 0) return false;
                for (int i = 0; i < lord.ownedPawns.Count; i++)
                {
                    if (SentAway(lord.ownedPawns[i])) return true;
                }
            }
            return false;
        }

        // fire the patient from the hospital when cured
        private static bool SentAway(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || !pawn.Spawned || pawn.Map == null || pawn.health == null)
            {
                return false; // has not arrived yet or already gone
            }
            
            // Check if patient has pending surgery billing or an active multi-day Rehab stay
            bool hasPendingSurgery = false;
            bool stillInRehab = false;
            if (pawn.IsPatient(out var hospital) && hospital.GetPatientData(pawn, out var patientData))
            {
                if (patientData.HasPendingSurgeryBill && pawn.health.surgeryBills.Count == 0)
                {
                    // Self-heal inconsistent state where pending flag remained set with no actual bill
                    patientData.HasPendingSurgeryBill = false;
                    patientData.MissingSurgeryIngredientsSinceTick = -1;
                }
                hasPendingSurgery = patientData.HasPendingSurgeryBill;
                stillInRehab = patientData.Type == PatientType.Rehab && GenDate.TicksGame < patientData.RehabStayEndTick;
            }

            bool canbedismissed = (!pawn.health.HasHediffsNeedingTend()
                                   && !HealthAIUtility.ShouldSeekMedicalRest(pawn)
                                   && pawn.health.surgeryBills.Count == 0
                                   && !hasPendingSurgery
                                   && !stillInRehab
                                   && pawn.health.healthState == PawnHealthState.Mobile);
            bool isActivePatient = pawn.IsPatient(out _, includeDismissed: true);
            if (!isActivePatient)
            {
                return true; // already dismissed (manual Dismiss, surgery timeout, etc.) - let them leave
            }

            // sometimes patients have to be reminded to stay in bed :)
            if (!canbedismissed && pawn.mindState != null
                && (pawn.mindState.duty == null || !pawn.mindState.duty.def.defName.Equals("Patient")))
            {
                pawn.mindState.duty = new PawnDuty(DefDatabase<DutyDef>.GetNamed("Patient"), pawn.Position, 100f);
            }
            
            if (PatientUtility.DangersOnMap(pawn.Map, out var reasons)) return false; //do not send cured patients into dangerous map

            return canbedismissed;
        }
    }
}