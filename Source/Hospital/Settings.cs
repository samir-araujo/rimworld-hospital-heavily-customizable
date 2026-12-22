using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Hospital;

public class Settings : ModSettings
{
    public bool ShowMessageAtArrival;
    public bool PreventIncapacitatedArrivals = true;
    public float SilverMultiplier = 1f;

    // Patient arrival tuning - defaults reproduce the original hardcoded behaviour.
    public float PatientArrivalFrequencyMultiplier = 1f;
    public float AveragePatientsPerArrival = 1f;
    public bool ScaleFrequencyWithFreeBeds = true;
    public bool AllowHiddenNeutralFactions = false;
    public int MassCasualtyIntervalDays = 7;
    public bool EnableDebugLogging = false;

    // Difficulty tuning - all defaults reproduce the original hardcoded behaviour.
    public float GoodwillGainMultiplier = 1f;
    public int DeathGoodwillPenalty = 10;
    public int SurgeryFailGoodwillPenalty = 1;
    public float DiseaseSeverityMultiplier = 1f;
    public float WoundSeverityMultiplier = 1f;

    private Vector2 scrollPosition = Vector2.zero;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref SilverMultiplier, "silverMultiplier", 1f);
        Scribe_Values.Look(ref ShowMessageAtArrival, "showMessageAtArrival", false);
        Scribe_Values.Look(ref PreventIncapacitatedArrivals, "preventIncapacitatedArrivals", true);
        Scribe_Values.Look(ref PatientArrivalFrequencyMultiplier, "patientArrivalFrequencyMultiplier", 1f);
        Scribe_Values.Look(ref AveragePatientsPerArrival, "averagePatientsPerArrival", 1f);
        Scribe_Values.Look(ref ScaleFrequencyWithFreeBeds, "scaleFrequencyWithFreeBeds", true);
        Scribe_Values.Look(ref AllowHiddenNeutralFactions, "allowHiddenNeutralFactions", false);
        Scribe_Values.Look(ref MassCasualtyIntervalDays, "massCasualtyIntervalDays", 7);
        Scribe_Values.Look(ref EnableDebugLogging, "enableDebugLogging", false);
        Scribe_Values.Look(ref GoodwillGainMultiplier, "goodwillGainMultiplier", 1f);
        Scribe_Values.Look(ref DeathGoodwillPenalty, "deathGoodwillPenalty", 10);
        Scribe_Values.Look(ref SurgeryFailGoodwillPenalty, "surgeryFailGoodwillPenalty", 1);
        Scribe_Values.Look(ref DiseaseSeverityMultiplier, "diseaseSeverityMultiplier", 1f);
        Scribe_Values.Look(ref WoundSeverityMultiplier, "woundSeverityMultiplier", 1f);
        base.ExposeData();
    }

    public void DoWindowContents(Rect inRect)
    {
        Rect viewRect = new Rect(0f, 0f, inRect.width - 16f, 680f);
        Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);

        Listing_Standard listingStandard = new Listing_Standard();
        listingStandard.Begin(viewRect);

        listingStandard.CheckboxLabeled("ShowMessageAtArrival".Translate(), ref ShowMessageAtArrival, "ShowMessageAtArrivalTooltip".Translate());
        listingStandard.CheckboxLabeled("PreventIncapacitatedArrivals".Translate(), ref PreventIncapacitatedArrivals, "PreventIncapacitatedArrivalsTooltip".Translate());
        listingStandard.CheckboxLabeled("EnableDebugLogging".Translate(), ref EnableDebugLogging, "EnableDebugLoggingTooltip".Translate());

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

        listingStandard.GapLine();
        Text.Font = GameFont.Medium;
        listingStandard.Label("DifficultySettings".Translate());
        Text.Font = GameFont.Small;

        listingStandard.SliderLabeled("SilverMultiplier".Translate(), ref SilverMultiplier, SilverMultiplier.ToString("0%"), 0f, 10f,
            "SilverMultiplierTooltip".Translate());
        SilverMultiplier = Mathf.Round(SilverMultiplier * 20f) / 20f;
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
        GoodwillGainMultiplier = 1f;
        DeathGoodwillPenalty = 10;
        SurgeryFailGoodwillPenalty = 1;
        DiseaseSeverityMultiplier = 1f;
        WoundSeverityMultiplier = 1f;
    }
}
