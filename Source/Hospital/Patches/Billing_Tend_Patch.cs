using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Patches;

public class Billing_Tend_Patch
{
    /// <summary>
    /// Bill patients for tending medicine
    /// </summary>
    [HarmonyPatch(typeof(TendUtility), nameof(TendUtility.DoTend))]
    public class BillPatientsForMedicine
    {
        [HarmonyPrefix]
        public static void Prefix(Pawn doctor, Pawn patient, Medicine medicine)
        {
            HospitalMapComponent hospitalMapComponent = null;
            if (patient.health.HasHediffsNeedingTend() && doctor != null && doctor.Faction == Faction.OfPlayer &&
                doctor != patient
                && patient.IsPatient(out hospitalMapComponent))
            {
                if (medicine != null)
                {
                    float markup = 1f + HospitalMod.Settings.SupplyMarkupPercent;
                    patient.AddToBill(hospitalMapComponent, Mathf.Clamp(medicine.MarketValue * 1.2f, 0f, 70f) * markup);

                    // Epidemiology & Pharmacy L2: chance to conserve medicine during patient tending
                    float freeMedChance = hospitalMapComponent.Specializations != null
                        ? hospitalMapComponent.Specializations.GetTendFreeMedicineChance()
                        : 0f;
                    if (freeMedChance > 0f && Rand.Chance(freeMedChance) && doctor.Map != null)
                    {
                        Thing conserved = ThingMaker.MakeThing(medicine.def);
                        conserved.stackCount = 1;
                        GenPlace.TryPlaceThing(conserved, doctor.Position, doctor.Map, ThingPlaceMode.Near);
                        MoteMaker.ThrowText(doctor.DrawPos, doctor.Map, "HospitalFloatMedSaved".Translate(), new Color(0.45f, 0.95f, 0.45f), 3.2f);
                    }
                }

                // Epidemiology & Pharmacy L1: generate medical research progress while tending patients
                float researchGain = hospitalMapComponent.Specializations != null
                    ? hospitalMapComponent.Specializations.GetMedicalResearchPerTend()
                    : 0f;
                if (researchGain > 0f && Find.ResearchManager.GetProject() != null)
                {
                    Find.ResearchManager.ResearchPerformed(researchGain, doctor);
                    if (doctor.Map != null)
                    {
                        MoteMaker.ThrowText(
                            doctor.DrawPos + new Vector3(0f, 0f, 0.35f),
                            doctor.Map,
                            "HospitalFloatResearch".Translate(Mathf.RoundToInt(researchGain)),
                            new Color(0.45f, 0.82f, 1f),
                            3.2f);
                    }
                }

                PatientUtility.ApplyChaosDoctorFatigue(doctor, 0.06f, hospitalMapComponent);
            }
        }
    }
}