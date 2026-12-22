using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Hospital;

public class Settings : ModSettings
{
    public bool ShowMessageAtArrival;
    public bool PreventIncapacitatedArrivals = true;

    // Patient arrival tuning - defaults reproduce the original hardcoded behaviour.
    public float PatientArrivalFrequencyMultiplier = 1f;
    public float AveragePatientsPerArrival = 1f;
    public bool ScaleFrequencyWithFreeBeds = true;
    public bool AllowHiddenNeutralFactions = false;
    public int MassCasualtyIntervalDays = 7;
    public bool EnableDebugLogging = false;

    // Economy & billing tuning
    public float SilverMultiplier = 1f;
    public float SurgerySilverMultiplier = 1f;
    public float StandardCareSilverMultiplier = 1f;
    public float SupplyMarkupPercent = 0f;
    public int BaseConsultationFee = 0;
    public int BedCostPerDay = 0;
    public float PatientGiftChance = 0f;

    // Chaos Mode
    public bool ChaosModeEnabled = false;
    public float ChaosOverbookingPercent = 0.5f;
    public float ChaosPaymentBonus = 0.5f;
    public float ChaosGoodwillGainBonus = 0.5f;
    public float ChaosGoodwillLossPenalty = 0.5f;
    public float ChaosDoctorFatiguePercent = 0.5f;

    // Difficulty tuning - all defaults reproduce the original hardcoded behaviour.
    public float GoodwillGainMultiplier = 1f;
    public int DeathGoodwillPenalty = 10;
    public int SurgeryFailGoodwillPenalty = 1;
    public float DiseaseSeverityMultiplier = 1f;
    public float WoundSeverityMultiplier = 1f;

    private Vector2 scrollPosition = Vector2.zero;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref ShowMessageAtArrival, "showMessageAtArrival", false);
        Scribe_Values.Look(ref PreventIncapacitatedArrivals, "preventIncapacitatedArrivals", true);
        Scribe_Values.Look(ref PatientArrivalFrequencyMultiplier, "patientArrivalFrequencyMultiplier", 1f);
        Scribe_Values.Look(ref AveragePatientsPerArrival, "averagePatientsPerArrival", 1f);
        Scribe_Values.Look(ref ScaleFrequencyWithFreeBeds, "scaleFrequencyWithFreeBeds", true);
        Scribe_Values.Look(ref AllowHiddenNeutralFactions, "allowHiddenNeutralFactions", false);
        Scribe_Values.Look(ref MassCasualtyIntervalDays, "massCasualtyIntervalDays", 7);
        Scribe_Values.Look(ref EnableDebugLogging, "enableDebugLogging", false);

        Scribe_Values.Look(ref SilverMultiplier, "silverMultiplier", 1f);
        Scribe_Values.Look(ref SurgerySilverMultiplier, "surgerySilverMultiplier", 1f);
        Scribe_Values.Look(ref StandardCareSilverMultiplier, "standardCareSilverMultiplier", 1f);
        Scribe_Values.Look(ref SupplyMarkupPercent, "supplyMarkupPercent", 0f);
        Scribe_Values.Look(ref BaseConsultationFee, "baseConsultationFee", 0);
        Scribe_Values.Look(ref BedCostPerDay, "bedCostPerDay", 0);
        Scribe_Values.Look(ref PatientGiftChance, "patientGiftChance", 0f);

        Scribe_Values.Look(ref ChaosModeEnabled, "chaosModeEnabled", false);
        Scribe_Values.Look(ref ChaosOverbookingPercent, "chaosOverbookingPercent", 0.5f);
        Scribe_Values.Look(ref ChaosPaymentBonus, "chaosPaymentBonus", 0.5f);
        Scribe_Values.Look(ref ChaosGoodwillGainBonus, "chaosGoodwillGainBonus", 0.5f);
        Scribe_Values.Look(ref ChaosGoodwillLossPenalty, "chaosGoodwillLossPenalty", 0.5f);
        Scribe_Values.Look(ref ChaosDoctorFatiguePercent, "chaosDoctorFatiguePercent", 0.5f);

        Scribe_Values.Look(ref GoodwillGainMultiplier, "goodwillGainMultiplier", 1f);
        Scribe_Values.Look(ref DeathGoodwillPenalty, "deathGoodwillPenalty", 10);
        Scribe_Values.Look(ref SurgeryFailGoodwillPenalty, "surgeryFailGoodwillPenalty", 1);
        Scribe_Values.Look(ref DiseaseSeverityMultiplier, "diseaseSeverityMultiplier", 1f);
        Scribe_Values.Look(ref WoundSeverityMultiplier, "woundSeverityMultiplier", 1f);
        base.ExposeData();
    }

    public void DoWindowContents(Rect inRect)
    {
        float contentHeight = ChaosModeEnabled ? 1120f : 920f;
        Rect viewRect = new Rect(0f, 0f, inRect.width - 16f, contentHeight);
        Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);

        Listing_Standard listingStandard = new Listing_Standard();
        listingStandard.Begin(viewRect);

        listingStandard.CheckboxLabeled("ShowMessageAtArrival".Translate(), ref ShowMessageAtArrival, "ShowMessageAtArrivalTooltip".Translate());
        listingStandard.CheckboxLabeled("PreventIncapacitatedArrivals".Translate(), ref PreventIncapacitatedArrivals, "PreventIncapacitatedArrivalsTooltip".Translate());
        listingStandard.CheckboxLabeled("EnableDebugLogging".Translate(), ref EnableDebugLogging, "EnableDebugLoggingTooltip".Translate());

        // --- Patient Arrivals ---
        listingStandard.GapLine();
        Text.Font = GameFont.Medium;
        listingStandard.Label("PatientArrivalSettings".Translate());
        Text.Font = GameFont.Small;

        listingStandard.SliderLabeled(
            "PatientArrivalFrequencyMultiplier".Translate(),
            ref PatientArrivalFrequencyMultiplier,
            PatientArrivalFrequencyMultiplier.ToString("0%"),
            0.1f,
            20f,
            "PatientArrivalFrequencyMultiplierTooltip".Translate());
        PatientArrivalFrequencyMultiplier = Mathf.Round(PatientArrivalFrequencyMultiplier * 20f) / 20f;

        listingStandard.SliderLabeled(
            "AveragePatientsPerArrival".Translate(),
            ref AveragePatientsPerArrival,
            AveragePatientsPerArrival.ToString("0.0"),
            1f,
            10f,
            "AveragePatientsPerArrivalTooltip".Translate());
        AveragePatientsPerArrival = Mathf.Round(AveragePatientsPerArrival * 2f) / 2f;

        listingStandard.CheckboxLabeled(
            "ScaleFrequencyWithFreeBeds".Translate(),
            ref ScaleFrequencyWithFreeBeds,
            "ScaleFrequencyWithFreeBedsTooltip".Translate());

        listingStandard.CheckboxLabeled(
            "AllowHiddenNeutralFactions".Translate(),
            ref AllowHiddenNeutralFactions,
            "AllowHiddenNeutralFactionsTooltip".Translate());

        float mceDays = MassCasualtyIntervalDays;
        listingStandard.SliderLabeled(
            "MassCasualtyIntervalDays".Translate(),
            ref mceDays,
            mceDays.ToString("0"),
            1f,
            30f,
            "MassCasualtyIntervalDaysTooltip".Translate());
        MassCasualtyIntervalDays = Mathf.Clamp(Mathf.RoundToInt(mceDays), 1, 30);

        // --- Economy & Billing ---
        listingStandard.GapLine();
        Text.Font = GameFont.Medium;
        listingStandard.Label("EconomySettings".Translate());
        Text.Font = GameFont.Small;

        listingStandard.SliderLabeled(
            "SilverMultiplier".Translate(),
            ref SilverMultiplier,
            SilverMultiplier.ToString("0%"),
            0f,
            50f,
            "SilverMultiplierTooltip".Translate());
        SilverMultiplier = Mathf.Round(SilverMultiplier * 20f) / 20f;

        listingStandard.SliderLabeled(
            "SurgerySilverMultiplier".Translate(),
            ref SurgerySilverMultiplier,
            SurgerySilverMultiplier.ToString("0%"),
            0f,
            50f,
            "SurgerySilverMultiplierTooltip".Translate());
        SurgerySilverMultiplier = Mathf.Round(SurgerySilverMultiplier * 20f) / 20f;

        listingStandard.SliderLabeled(
            "StandardCareSilverMultiplier".Translate(),
            ref StandardCareSilverMultiplier,
            StandardCareSilverMultiplier.ToString("0%"),
            0f,
            50f,
            "StandardCareSilverMultiplierTooltip".Translate());
        StandardCareSilverMultiplier = Mathf.Round(StandardCareSilverMultiplier * 20f) / 20f;

        listingStandard.SliderLabeled(
            "SupplyMarkupPercent".Translate(),
            ref SupplyMarkupPercent,
            SupplyMarkupPercent.ToString("0%"),
            0f,
            10f,
            "SupplyMarkupPercentTooltip".Translate());
        SupplyMarkupPercent = Mathf.Round(SupplyMarkupPercent * 20f) / 20f;

        float consultationFee = BaseConsultationFee;
        listingStandard.SliderLabeled(
            "BaseConsultationFee".Translate(),
            ref consultationFee,
            consultationFee.ToString("0"),
            0f,
            10000f,
            "BaseConsultationFeeTooltip".Translate());
        BaseConsultationFee = Mathf.Clamp(Mathf.RoundToInt(consultationFee / 10f) * 10, 0, 10000);

        float bedCost = BedCostPerDay;
        listingStandard.SliderLabeled(
            "BedCostPerDay".Translate(),
            ref bedCost,
            bedCost.ToString("0"),
            0f,
            10000f,
            "BedCostPerDayTooltip".Translate());
        BedCostPerDay = Mathf.Clamp(Mathf.RoundToInt(bedCost / 10f) * 10, 0, 10000);

        listingStandard.SliderLabeled(
            "PatientGiftChance".Translate(),
            ref PatientGiftChance,
            PatientGiftChance.ToString("0%"),
            0f,
            5f,
            "PatientGiftChanceTooltip".Translate());
        PatientGiftChance = Mathf.Round(PatientGiftChance * 20f) / 20f;

        // --- Chaos Mode ---
        listingStandard.GapLine();
        Text.Font = GameFont.Medium;
        listingStandard.Label("ChaosModeSettings".Translate());
        Text.Font = GameFont.Small;

        listingStandard.CheckboxLabeled(
            "ChaosModeEnabled".Translate(),
            ref ChaosModeEnabled,
            "ChaosModeEnabledTooltip".Translate());

        if (ChaosModeEnabled)
        {
            listingStandard.SliderLabeled(
                "ChaosOverbookingPercent".Translate(),
                ref ChaosOverbookingPercent,
                ChaosOverbookingPercent.ToString("0%"),
                0f,
                10f,
                "ChaosOverbookingPercentTooltip".Translate());
            ChaosOverbookingPercent = Mathf.Round(ChaosOverbookingPercent * 20f) / 20f;

            listingStandard.SliderLabeled(
                "ChaosPaymentBonus".Translate(),
                ref ChaosPaymentBonus,
                ChaosPaymentBonus.ToString("0%"),
                0f,
                5f,
                "ChaosPaymentBonusTooltip".Translate());
            ChaosPaymentBonus = Mathf.Round(ChaosPaymentBonus * 20f) / 20f;

            listingStandard.SliderLabeled(
                "ChaosGoodwillGainBonus".Translate(),
                ref ChaosGoodwillGainBonus,
                ChaosGoodwillGainBonus.ToString("0%"),
                0f,
                5f,
                "ChaosGoodwillGainBonusTooltip".Translate());
            ChaosGoodwillGainBonus = Mathf.Round(ChaosGoodwillGainBonus * 20f) / 20f;

            listingStandard.SliderLabeled(
                "ChaosGoodwillLossPenalty".Translate(),
                ref ChaosGoodwillLossPenalty,
                ChaosGoodwillLossPenalty.ToString("0%"),
                0f,
                5f,
                "ChaosGoodwillLossPenaltyTooltip".Translate());
            ChaosGoodwillLossPenalty = Mathf.Round(ChaosGoodwillLossPenalty * 20f) / 20f;

            listingStandard.SliderLabeled(
                "ChaosDoctorFatiguePercent".Translate(),
                ref ChaosDoctorFatiguePercent,
                ChaosDoctorFatiguePercent.ToString("0%"),
                0f,
                5f,
                "ChaosDoctorFatiguePercentTooltip".Translate());
            ChaosDoctorFatiguePercent = Mathf.Round(ChaosDoctorFatiguePercent * 20f) / 20f;
        }

        // --- Difficulty ---
        listingStandard.GapLine();
        Text.Font = GameFont.Medium;
        listingStandard.Label("DifficultySettings".Translate());
        Text.Font = GameFont.Small;

        listingStandard.SliderLabeled("GoodwillGainMultiplier".Translate(), ref GoodwillGainMultiplier, GoodwillGainMultiplier.ToString("0%"), 0f, 3f,
            "GoodwillGainMultiplierTooltip".Translate());

        float deathPenalty = DeathGoodwillPenalty;
        listingStandard.SliderLabeled("DeathGoodwillPenalty".Translate(), ref deathPenalty, deathPenalty.ToString("0"), 0f, 50f,
            "DeathGoodwillPenaltyTooltip".Translate());
        DeathGoodwillPenalty = Mathf.RoundToInt(deathPenalty);

        float surgeryFailPenalty = SurgeryFailGoodwillPenalty;
        listingStandard.SliderLabeled("SurgeryFailGoodwillPenalty".Translate(), ref surgeryFailPenalty, surgeryFailPenalty.ToString("0"), 0f, 50f,
            "SurgeryFailGoodwillPenaltyTooltip".Translate());
        SurgeryFailGoodwillPenalty = Mathf.RoundToInt(surgeryFailPenalty);

        listingStandard.SliderLabeled("DiseaseSeverityMultiplier".Translate(), ref DiseaseSeverityMultiplier, DiseaseSeverityMultiplier.ToString("0%"), 0.25f, 2f,
            "DiseaseSeverityMultiplierTooltip".Translate());
        listingStandard.SliderLabeled("WoundSeverityMultiplier".Translate(), ref WoundSeverityMultiplier, WoundSeverityMultiplier.ToString("0%"), 0.25f, 2f,
            "WoundSeverityMultiplierTooltip".Translate());

        listingStandard.Gap();
        if (listingStandard.ButtonText("ResetToDefaults".Translate(), widthPct: 0.35f))
        {
            ResetToDefaults();
        }

        listingStandard.End();
        Widgets.EndScrollView();
    }

    private void ResetToDefaults()
    {
        PreventIncapacitatedArrivals = true;
        PatientArrivalFrequencyMultiplier = 1f;
        AveragePatientsPerArrival = 1f;
        ScaleFrequencyWithFreeBeds = true;
        AllowHiddenNeutralFactions = false;
        MassCasualtyIntervalDays = 7;
        EnableDebugLogging = false;

        SilverMultiplier = 1f;
        SurgerySilverMultiplier = 1f;
        StandardCareSilverMultiplier = 1f;
        SupplyMarkupPercent = 0f;
        BaseConsultationFee = 0;
        BedCostPerDay = 0;
        PatientGiftChance = 0f;

        ChaosModeEnabled = false;
        ChaosOverbookingPercent = 0.5f;
        ChaosPaymentBonus = 0.5f;
        ChaosGoodwillGainBonus = 0.5f;
        ChaosGoodwillLossPenalty = 0.5f;
        ChaosDoctorFatiguePercent = 0.5f;

        GoodwillGainMultiplier = 1f;
        DeathGoodwillPenalty = 10;
        SurgeryFailGoodwillPenalty = 1;
        DiseaseSeverityMultiplier = 1f;
        WoundSeverityMultiplier = 1f;
    }
}
