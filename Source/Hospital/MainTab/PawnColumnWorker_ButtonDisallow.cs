using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.MainTab {
    public class PawnColumnWorker_ButtonDisallow : PawnColumnWorker
    {
        private float lastTimeCached;
        private HospitalMapComponent hospital;
        
        public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
        {
            if (Time.unscaledTime > lastTimeCached + 2 || Find.CurrentMap != hospital.map)
            {
                lastTimeCached = Time.unscaledTime;
                hospital = Find.CurrentMap.GetComponent<HospitalMapComponent>();
            }
            
            PatientData patientData;
            if (hospital.GetPatientData(pawn, out patientData))
            {
                if (patientData.CureRecipe != null)
                {
                    if (Widgets.ButtonText(rect, "Disallow".Translate()))
                    {
                        CameraJumper.TryJumpAndSelect(pawn);
                        hospital.RefuseOperation(pawn, patientData.CureRecipe);
                    }
                }
            }
        }

        public override void DoHeader(Rect rect, PawnTable table)
        {
            if (Widgets.ButtonText(rect, "HospitalMapSettings".Translate(), true, false))
            {
                Find.WindowStack.Add(new Dialog_MapSettings(Find.CurrentMap));
            }
        }
        
        public override int GetMinWidth(PawnTable table)
        {
            Text.Font = GameFont.Small;
            int labelWidth = Mathf.CeilToInt(Text.CalcSize("HospitalMapSettings".Translate()).x) + 24;
            return Mathf.Max(base.GetMinWidth(table), Mathf.Max(150, labelWidth));
        }

        public override int GetMaxWidth(PawnTable table)
        {
            return Mathf.Min(base.GetMaxWidth(table), this.GetMinWidth(table));
        }
    }
}