using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Hospital
{
    internal class LordToilData_Patient : LordToilData
    {
        public float radius;


        public override void ExposeData()
        {
            Scribe_Values.Look(ref radius, "radius", 100f);
        }
    }

    internal class LordToil_Patient : LordToil
    {
        public LordToilData_Patient Data => (LordToilData_Patient) data;

        public LordToil_Patient()
        {
            data = new LordToilData_Patient();
        }

        public override void Init()
        {
            base.Init();
            Arrive();
        }

        private void Arrive()
        {
            //Log.Message("Init State_VisitPoint "+brain.ownedPawns.Count + " - "+brain.faction.name);
        }

        public override void Cleanup()
        {
            Leave();

            base.Cleanup();
        }

        private void Leave()
        {
            if (Map == null || lord?.ownedPawns == null) return;
            var hospital = Map.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            foreach (var pawn in lord.ownedPawns.ToArray())
            {
                if (pawn == null || pawn.Destroyed || pawn.Dead) continue;
                hospital.PatientLeaves(pawn);
            }
        }
        public override void UpdateAllDuties()
        {
            if (lord?.ownedPawns == null) return;
            DutyDef patientDuty = DefDatabase<DutyDef>.GetNamed("Patient");
            for (int i = 0; i < lord.ownedPawns.Count; i++)
            {
                Pawn pawn = lord.ownedPawns[i];
                if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.mindState == null) continue;
                IntVec3 focus = pawn.Spawned ? pawn.Position : (pawn.PositionHeld.IsValid ? pawn.PositionHeld : IntVec3.Invalid);
                pawn.mindState.duty = new PawnDuty(patientDuty, focus, Data.radius);
            }
        }

        public override void LordToilTick()
        {
            base.LordToilTick();
            if (lord?.ownedPawns == null) return;
            for (int i = 0; i < lord.ownedPawns.Count; i++)
            {
                Pawn pawn = lord.ownedPawns[i];
                if (pawn != null && !pawn.Destroyed && !pawn.Dead && pawn.Spawned && pawn.mindState != null && pawn.mindState.duty == null)
                {
                    DutyDef patientDuty = DefDatabase<DutyDef>.GetNamed("Patient");
                    pawn.mindState.duty = new PawnDuty(patientDuty, pawn.Position, Data.radius);
                }
            }
        }
    }
}
