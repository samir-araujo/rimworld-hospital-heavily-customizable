using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital;

public class Settings : ModSettings
{
    public bool ShowMessageAtArrival;
    public bool PreventIncapacitatedArrivals = true;
    public bool PreventPatientsFromJoining = true;

    // Patient arrival tuning - defaults reproduce the original hardcoded behaviour.
    public float PatientArrivalFrequencyMultiplier = 1f;
    public float AveragePatientsPerArrival = 1f;
    public bool ScaleFrequencyWithFreeBeds = true;
    public bool AllowHiddenNeutralFactions = false;
    public int MassCasualtyIntervalDays = 7;
    public bool OnlyAcceptExecutableSurgeries = true;
    public int SurgeryMissingIngredientsMaxWaitHours = 48;
    public bool EnableDebugLogging = false;

    // Economy & billing tuning
    public float SilverMultiplier = 1f;
    public float SurgerySilverMultiplier = 1f;
    public float StandardCareSilverMultiplier = 1f;
    public float SupplyMarkupPercent = 0f;
    public int BaseConsultationFee = 0;
    public int BedCostPerDay = 0;
    public float PatientGiftChance = 0f;

    // Vanilla Trading Expanded (Bank) compatibility
    public bool EnableVteBankIntegration = false;
    public bool VteDepositPatientPayments = true;
    public bool VteDepositContractPayouts = true;
    public bool VteDepositInspectionGrants = true;
    public bool VteDepositAcademyTuition = true;
    public bool VtePayAcademyWorkshops = true;
    public bool VteApplyBankFees = true;
    public bool VteRequireTradingTerminal = false;

    // Chaos Mode
    public bool ChaosModeEnabled = false;
    public float ChaosOverbookingPercent = 0.5f;
    public float ChaosPaymentBonus = 0.5f;
    public float ChaosGoodwillGainBonus = 0.5f;
    public float ChaosGoodwillLossPenalty = 0.5f;
    public float ChaosDoctorFatiguePercent = 0.5f;

    // Modular Overhaul Systems (opt-in so classic Simple Mode remains untouched by default)
    public bool EnableReputationSystem = false;
    public bool EnableAlignmentSystem = false;
    public bool EnableSpecializations = false;
    public bool EnableRoomTiersAndWards = false;
    public bool EnableBloodTransfusions = false;
    public float AutoTransfusionBloodLossThreshold = 0.35f;
    public bool EnableNicheEvents = false;
    public int NicheEventIntervalDays = 4;
    public bool EnableHospitalCharters = false;
    public bool EnableAlliedDefense = false;
    public int AlliedReinforcementCooldownDays = 3;
    public bool EnableMedicalAcademy = false;
    public bool EnableFactionContracts = false;
    public int SpecializationRespecCooldownDays = 15;
    public float ReputationXpMultiplier = 1f;

    // Configurable Alignment Price Thresholds (cheap vs. expensive)
    public int AlignmentCheapBillMax = 120;
    public int AlignmentExpensiveBillMin = 500;
    public int AlignmentHighConsultationFeeMin = 200;
    public int AlignmentHighBedCostMin = 100;

    // Panoramic Visual Layer (Badges, Emotion Bubbles & Room Quality Alerts)
    public bool EnablePanoramicVisuals = false;
    public bool ShowPatientBadges = true;
    public bool ShowStaffBadges = true;
    public bool ShowEmotionBubbles = true;
    public float EmotionBubbleCooldownSeconds = 8f;
    public bool ShowRoomQualityAlerts = true;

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
        Scribe_Values.Look(ref PreventPatientsFromJoining, "preventPatientsFromJoining", true);
        Scribe_Values.Look(ref PatientArrivalFrequencyMultiplier, "patientArrivalFrequencyMultiplier", 1f);
        Scribe_Values.Look(ref AveragePatientsPerArrival, "averagePatientsPerArrival", 1f);
        Scribe_Values.Look(ref ScaleFrequencyWithFreeBeds, "scaleFrequencyWithFreeBeds", true);
        Scribe_Values.Look(ref AllowHiddenNeutralFactions, "allowHiddenNeutralFactions", false);
        Scribe_Values.Look(ref MassCasualtyIntervalDays, "massCasualtyIntervalDays", 7);
        Scribe_Values.Look(ref OnlyAcceptExecutableSurgeries, "onlyAcceptExecutableSurgeries", true);
        Scribe_Values.Look(ref SurgeryMissingIngredientsMaxWaitHours, "surgeryMissingIngredientsMaxWaitHours", 48);
        Scribe_Values.Look(ref EnableDebugLogging, "enableDebugLogging", false);

        Scribe_Values.Look(ref SilverMultiplier, "silverMultiplier", 1f);
        Scribe_Values.Look(ref SurgerySilverMultiplier, "surgerySilverMultiplier", 1f);
        Scribe_Values.Look(ref StandardCareSilverMultiplier, "standardCareSilverMultiplier", 1f);
        Scribe_Values.Look(ref SupplyMarkupPercent, "supplyMarkupPercent", 0f);
        Scribe_Values.Look(ref BaseConsultationFee, "baseConsultationFee", 0);
        Scribe_Values.Look(ref BedCostPerDay, "bedCostPerDay", 0);
        Scribe_Values.Look(ref PatientGiftChance, "patientGiftChance", 0f);

        Scribe_Values.Look(ref EnableVteBankIntegration, "enableVteBankIntegration", false);
        Scribe_Values.Look(ref VteDepositPatientPayments, "vteDepositPatientPayments", true);
        Scribe_Values.Look(ref VteDepositContractPayouts, "vteDepositContractPayouts", true);
        Scribe_Values.Look(ref VteDepositInspectionGrants, "vteDepositInspectionGrants", true);
        Scribe_Values.Look(ref VteDepositAcademyTuition, "vteDepositAcademyTuition", true);
        Scribe_Values.Look(ref VtePayAcademyWorkshops, "vtePayAcademyWorkshops", true);
        Scribe_Values.Look(ref VteApplyBankFees, "vteApplyBankFees", true);
        Scribe_Values.Look(ref VteRequireTradingTerminal, "vteRequireTradingTerminal", false);

        Scribe_Values.Look(ref ChaosModeEnabled, "chaosModeEnabled", false);
        Scribe_Values.Look(ref ChaosOverbookingPercent, "chaosOverbookingPercent", 0.5f);
        Scribe_Values.Look(ref ChaosPaymentBonus, "chaosPaymentBonus", 0.5f);
        Scribe_Values.Look(ref ChaosGoodwillGainBonus, "chaosGoodwillGainBonus", 0.5f);
        Scribe_Values.Look(ref ChaosGoodwillLossPenalty, "chaosGoodwillLossPenalty", 0.5f);
        Scribe_Values.Look(ref ChaosDoctorFatiguePercent, "chaosDoctorFatiguePercent", 0.5f);

        Scribe_Values.Look(ref EnableReputationSystem, "enableReputationSystem", false);
        Scribe_Values.Look(ref EnableAlignmentSystem, "enableAlignmentSystem", false);
        Scribe_Values.Look(ref EnableSpecializations, "enableSpecializations", false);
        Scribe_Values.Look(ref EnableRoomTiersAndWards, "enableRoomTiersAndWards", false);
        Scribe_Values.Look(ref EnableBloodTransfusions, "enableBloodTransfusions", false);
        Scribe_Values.Look(ref AutoTransfusionBloodLossThreshold, "autoTransfusionBloodLossThreshold", 0.35f);
        Scribe_Values.Look(ref EnableNicheEvents, "enableNicheEvents", false);
        Scribe_Values.Look(ref NicheEventIntervalDays, "nicheEventIntervalDays", 4);
        Scribe_Values.Look(ref EnableHospitalCharters, "enableHospitalCharters", false);
        Scribe_Values.Look(ref EnableAlliedDefense, "enableAlliedDefense", false);
        Scribe_Values.Look(ref AlliedReinforcementCooldownDays, "alliedReinforcementCooldownDays", 3);
        Scribe_Values.Look(ref EnableMedicalAcademy, "enableMedicalAcademy", false);
        Scribe_Values.Look(ref EnableFactionContracts, "enableFactionContracts", false);
        Scribe_Values.Look(ref SpecializationRespecCooldownDays, "specializationRespecCooldownDays", 15);
        Scribe_Values.Look(ref ReputationXpMultiplier, "reputationXpMultiplier", 1f);

        Scribe_Values.Look(ref AlignmentCheapBillMax, "alignmentCheapBillMax", 120);
        Scribe_Values.Look(ref AlignmentExpensiveBillMin, "alignmentExpensiveBillMin", 500);
        Scribe_Values.Look(ref AlignmentHighConsultationFeeMin, "alignmentHighConsultationFeeMin", 200);
        Scribe_Values.Look(ref AlignmentHighBedCostMin, "alignmentHighBedCostMin", 100);

        Scribe_Values.Look(ref EnablePanoramicVisuals, "enablePanoramicVisuals", false);
        Scribe_Values.Look(ref ShowPatientBadges, "showPatientBadges", true);
        Scribe_Values.Look(ref ShowStaffBadges, "showStaffBadges", true);
        Scribe_Values.Look(ref ShowEmotionBubbles, "showEmotionBubbles", true);
        Scribe_Values.Look(ref EmotionBubbleCooldownSeconds, "emotionBubbleCooldownSeconds", 8f);
        Scribe_Values.Look(ref ShowRoomQualityAlerts, "showRoomQualityAlerts", true);

        Scribe_Values.Look(ref GoodwillGainMultiplier, "goodwillGainMultiplier", 1f);
        Scribe_Values.Look(ref DeathGoodwillPenalty, "deathGoodwillPenalty", 10);
        Scribe_Values.Look(ref SurgeryFailGoodwillPenalty, "surgeryFailGoodwillPenalty", 1);
        Scribe_Values.Look(ref DiseaseSeverityMultiplier, "diseaseSeverityMultiplier", 1f);
        Scribe_Values.Look(ref WoundSeverityMultiplier, "woundSeverityMultiplier", 1f);
        base.ExposeData();
    }

    public void DoWindowContents(Rect inRect)
    {
        float contentHeight = 1530f
            + (ChaosModeEnabled ? 200f : 0f)
            + (EnableReputationSystem ? 110f : 0f)
            + (EnableReputationSystem && EnableAlignmentSystem ? 185f : 0f)
            + (EnableReputationSystem && EnableSpecializations ? 45f : 0f)
            + (EnablePanoramicVisuals ? 170f : 0f)
            + (EnableBloodTransfusions ? 45f : 0f)
            + (EnableNicheEvents ? 45f : 0f)
            + (EnableAlliedDefense ? 45f : 0f)
            + (VteBankUtility.IsAvailable ? (EnableVteBankIntegration ? 265f : 70f) : 0f);
        Rect viewRect = new Rect(0f, 0f, inRect.width - 16f, contentHeight);
        Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);

        Listing_Standard listingStandard = new Listing_Standard();
        listingStandard.Begin(viewRect);

        // --- Quick Presets ---
        Text.Font = GameFont.Medium;
        listingStandard.Label("HospitalPresetsTitle".Translate());
        Text.Font = GameFont.Small;

        listingStandard.Label("HospitalPresetsSimpleHeader".Translate());
        DrawPresetRow(listingStandard, new (string labelKey, string tooltipKey, System.Action apply)[]
        {
            ("Preset_VanillaClassic", "Preset_VanillaClassicTooltip", ApplyPreset_VanillaClassic),
            ("Preset_SteadyProfitable", "Preset_SteadyProfitableTooltip", ApplyPreset_SteadyProfitable),
            ("Preset_RelaxedClinic", "Preset_RelaxedClinicTooltip", ApplyPreset_RelaxedClinic),
            ("Preset_BusyER", "Preset_BusyERTooltip", ApplyPreset_BusyER)
        });

        listingStandard.Gap(4f);
        listingStandard.Label("HospitalPresetsOverhaulHeader".Translate());
        DrawPresetRow(listingStandard, new (string labelKey, string tooltipKey, System.Action apply)[]
        {
            ("Preset_CozyHaven", "Preset_CozyHavenTooltip", ApplyPreset_CozyHaven),
            ("Preset_WarHospital", "Preset_WarHospitalTooltip", ApplyPreset_WarHospital),
            ("Preset_UndergroundClinic", "Preset_UndergroundClinicTooltip", ApplyPreset_UndergroundClinic),
            ("Preset_TotalChaos", "Preset_TotalChaosTooltip", ApplyPreset_TotalChaos)
        });

        // --- Overhaul Modules ---
        listingStandard.GapLine();
        Text.Font = GameFont.Medium;
        listingStandard.Label("OverhaulModulesSettings".Translate());
        Text.Font = GameFont.Small;

        listingStandard.CheckboxLabeled(
            "EnableReputationSystem".Translate(),
            ref EnableReputationSystem,
            "EnableReputationSystemTooltip".Translate());

        if (EnableReputationSystem)
        {
            listingStandard.CheckboxLabeled(
                "EnableAlignmentSystem".Translate(),
                ref EnableAlignmentSystem,
                "EnableAlignmentSystemTooltip".Translate());

            if (EnableAlignmentSystem)
            {
                float cheapMax = AlignmentCheapBillMax;
                listingStandard.SliderLabeled(
                    "AlignmentCheapBillMax".Translate(),
                    ref cheapMax,
                    cheapMax.ToString("0"),
                    0f,
                    2000f,
                    "AlignmentCheapBillMaxTooltip".Translate());
                AlignmentCheapBillMax = Mathf.Clamp(Mathf.RoundToInt(cheapMax / 10f) * 10, 0, 2000);

                float expMin = AlignmentExpensiveBillMin;
                listingStandard.SliderLabeled(
                    "AlignmentExpensiveBillMin".Translate(),
                    ref expMin,
                    expMin.ToString("0"),
                    50f,
                    10000f,
                    "AlignmentExpensiveBillMinTooltip".Translate());
                AlignmentExpensiveBillMin = Mathf.Clamp(Mathf.RoundToInt(expMin / 10f) * 10, 50, 10000);

                float highConsult = AlignmentHighConsultationFeeMin;
                listingStandard.SliderLabeled(
                    "AlignmentHighConsultationFeeMin".Translate(),
                    ref highConsult,
                    highConsult.ToString("0"),
                    20f,
                    5000f,
                    "AlignmentHighConsultationFeeMinTooltip".Translate());
                AlignmentHighConsultationFeeMin = Mathf.Clamp(Mathf.RoundToInt(highConsult / 10f) * 10, 20, 5000);

                float highBed = AlignmentHighBedCostMin;
                listingStandard.SliderLabeled(
                    "AlignmentHighBedCostMin".Translate(),
                    ref highBed,
                    highBed.ToString("0"),
                    20f,
                    5000f,
                    "AlignmentHighBedCostMinTooltip".Translate());
                AlignmentHighBedCostMin = Mathf.Clamp(Mathf.RoundToInt(highBed / 10f) * 10, 20, 5000);
            }

            listingStandard.CheckboxLabeled(
                "EnableSpecializations".Translate(),
                ref EnableSpecializations,
                "EnableSpecializationsTooltip".Translate());

            if (EnableSpecializations)
            {
                float respecDays = SpecializationRespecCooldownDays;
                string respecLabel = SpecializationRespecCooldownDays <= 0
                    ? "HospitalSpecRespecFree".Translate().ToString()
                    : "HospitalSpecRespecDays".Translate(SpecializationRespecCooldownDays).ToString();
                listingStandard.SliderLabeled(
                    "SpecializationRespecCooldownDays".Translate(),
                    ref respecDays,
                    respecLabel,
                    0f,
                    60f,
                    "SpecializationRespecCooldownDaysTooltip".Translate());
                SpecializationRespecCooldownDays = Mathf.Clamp(Mathf.RoundToInt(respecDays), 0, 60);
            }

            listingStandard.SliderLabeled(
                "ReputationXpMultiplier".Translate(),
                ref ReputationXpMultiplier,
                ReputationXpMultiplier.ToString("0%"),
                0.25f,
                5f,
                "ReputationXpMultiplierTooltip".Translate());
            ReputationXpMultiplier = Mathf.Round(ReputationXpMultiplier * 20f) / 20f;
        }

        listingStandard.CheckboxLabeled(
            "EnableRoomTiersAndWards".Translate(),
            ref EnableRoomTiersAndWards,
            "EnableRoomTiersAndWardsTooltip".Translate());

        listingStandard.CheckboxLabeled(
            "EnableBloodTransfusions".Translate(),
            ref EnableBloodTransfusions,
            "EnableBloodTransfusionsTooltip".Translate());

        if (EnableBloodTransfusions)
        {
            listingStandard.SliderLabeled(
                "AutoTransfusionBloodLossThreshold".Translate(),
                ref AutoTransfusionBloodLossThreshold,
                AutoTransfusionBloodLossThreshold.ToString("0%"),
                0.15f,
                0.80f,
                "AutoTransfusionBloodLossThresholdTooltip".Translate());
            AutoTransfusionBloodLossThreshold = Mathf.Round(AutoTransfusionBloodLossThreshold * 20f) / 20f;
        }

        listingStandard.CheckboxLabeled(
            "EnableNicheEvents".Translate(),
            ref EnableNicheEvents,
            "EnableNicheEventsTooltip".Translate());

        if (EnableNicheEvents)
        {
            float nicheDays = NicheEventIntervalDays;
            listingStandard.SliderLabeled(
                "NicheEventIntervalDays".Translate(),
                ref nicheDays,
                nicheDays.ToString("0"),
                1f,
                15f,
                "NicheEventIntervalDaysTooltip".Translate());
            NicheEventIntervalDays = Mathf.Clamp(Mathf.RoundToInt(nicheDays), 1, 15);
        }

        listingStandard.CheckboxLabeled(
            "EnableHospitalCharters".Translate(),
            ref EnableHospitalCharters,
            "EnableHospitalChartersTooltip".Translate());

        listingStandard.CheckboxLabeled(
            "EnableAlliedDefense".Translate(),
            ref EnableAlliedDefense,
            "EnableAlliedDefenseTooltip".Translate());

        if (EnableAlliedDefense)
        {
            float reinfDays = AlliedReinforcementCooldownDays;
            listingStandard.SliderLabeled(
                "AlliedReinforcementCooldownDays".Translate(),
                ref reinfDays,
                reinfDays.ToString("0"),
                1f,
                15f,
                "AlliedReinforcementCooldownDaysTooltip".Translate());
            AlliedReinforcementCooldownDays = Mathf.Clamp(Mathf.RoundToInt(reinfDays), 1, 15);
        }

        listingStandard.CheckboxLabeled(
            "EnableMedicalAcademy".Translate(),
            ref EnableMedicalAcademy,
            "EnableMedicalAcademyTooltip".Translate());

        listingStandard.CheckboxLabeled(
            "EnableFactionContracts".Translate(),
            ref EnableFactionContracts,
            "EnableFactionContractsTooltip".Translate());

        listingStandard.CheckboxLabeled(
            "EnablePanoramicVisuals".Translate(),
            ref EnablePanoramicVisuals,
            "EnablePanoramicVisualsTooltip".Translate());

        if (EnablePanoramicVisuals)
        {
            listingStandard.CheckboxLabeled(
                "ShowPatientBadges".Translate(),
                ref ShowPatientBadges,
                "ShowPatientBadgesTooltip".Translate());

            listingStandard.CheckboxLabeled(
                "ShowStaffBadges".Translate(),
                ref ShowStaffBadges,
                "ShowStaffBadgesTooltip".Translate());

            listingStandard.CheckboxLabeled(
                "ShowEmotionBubbles".Translate(),
                ref ShowEmotionBubbles,
                "ShowEmotionBubblesTooltip".Translate());

            listingStandard.SliderLabeled(
                "EmotionBubbleCooldownSeconds".Translate(),
                ref EmotionBubbleCooldownSeconds,
                "HospitalSecondsValue".Translate(EmotionBubbleCooldownSeconds.ToString("0")),
                0f,
                30f,
                "EmotionBubbleCooldownSecondsTooltip".Translate());
            EmotionBubbleCooldownSeconds = Mathf.Round(EmotionBubbleCooldownSeconds);

            listingStandard.CheckboxLabeled(
                "ShowRoomQualityAlerts".Translate(),
                ref ShowRoomQualityAlerts,
                "ShowRoomQualityAlertsTooltip".Translate());
        }

        listingStandard.GapLine();
        listingStandard.CheckboxLabeled("ShowMessageAtArrival".Translate(), ref ShowMessageAtArrival, "ShowMessageAtArrivalTooltip".Translate());
        listingStandard.CheckboxLabeled("PreventIncapacitatedArrivals".Translate(), ref PreventIncapacitatedArrivals, "PreventIncapacitatedArrivalsTooltip".Translate());
        listingStandard.CheckboxLabeled("PreventPatientsFromJoining".Translate(), ref PreventPatientsFromJoining, "PreventPatientsFromJoiningTooltip".Translate());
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

        listingStandard.CheckboxLabeled(
            "OnlyAcceptExecutableSurgeries".Translate(),
            ref OnlyAcceptExecutableSurgeries,
            "OnlyAcceptExecutableSurgeriesTooltip".Translate());

        float maxSurgeryWaitHours = SurgeryMissingIngredientsMaxWaitHours;
        string maxSurgeryWaitLabel = SurgeryMissingIngredientsMaxWaitHours <= 0
            ? "HospitalSurgeryWaitDisabled".Translate().ToString()
            : "HospitalSurgeryWaitHoursValue".Translate(SurgeryMissingIngredientsMaxWaitHours, (SurgeryMissingIngredientsMaxWaitHours / 24f).ToString("0.0")).ToString();
        listingStandard.SliderLabeled(
            "SurgeryMissingIngredientsMaxWaitHours".Translate(),
            ref maxSurgeryWaitHours,
            maxSurgeryWaitLabel,
            0f,
            240f,
            "SurgeryMissingIngredientsMaxWaitHoursTooltip".Translate());
        SurgeryMissingIngredientsMaxWaitHours = Mathf.Clamp(Mathf.RoundToInt(maxSurgeryWaitHours / 6f) * 6, 0, 240);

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

        if (VteBankUtility.IsAvailable)
        {
            listingStandard.GapLine();
            Text.Font = GameFont.Medium;
            listingStandard.Label("VteBankSettings".Translate());
            Text.Font = GameFont.Small;

            listingStandard.CheckboxLabeled(
                "EnableVteBankIntegration".Translate(),
                ref EnableVteBankIntegration,
                "EnableVteBankIntegrationTooltip".Translate());

            if (EnableVteBankIntegration)
            {
                listingStandard.CheckboxLabeled(
                    "VteDepositPatientPayments".Translate(),
                    ref VteDepositPatientPayments,
                    "VteDepositPatientPaymentsTooltip".Translate());

                listingStandard.CheckboxLabeled(
                    "VteDepositContractPayouts".Translate(),
                    ref VteDepositContractPayouts,
                    "VteDepositContractPayoutsTooltip".Translate());

                listingStandard.CheckboxLabeled(
                    "VteDepositInspectionGrants".Translate(),
                    ref VteDepositInspectionGrants,
                    "VteDepositInspectionGrantsTooltip".Translate());

                listingStandard.CheckboxLabeled(
                    "VteDepositAcademyTuition".Translate(),
                    ref VteDepositAcademyTuition,
                    "VteDepositAcademyTuitionTooltip".Translate());

                listingStandard.CheckboxLabeled(
                    "VtePayAcademyWorkshops".Translate(),
                    ref VtePayAcademyWorkshops,
                    "VtePayAcademyWorkshopsTooltip".Translate());

                listingStandard.CheckboxLabeled(
                    "VteApplyBankFees".Translate(),
                    ref VteApplyBankFees,
                    "VteApplyBankFeesTooltip".Translate());

                listingStandard.CheckboxLabeled(
                    "VteRequireTradingTerminal".Translate(),
                    ref VteRequireTradingTerminal,
                    "VteRequireTradingTerminalTooltip".Translate());
            }
        }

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
        PreventPatientsFromJoining = true;
        PatientArrivalFrequencyMultiplier = 1f;
        AveragePatientsPerArrival = 1f;
        ScaleFrequencyWithFreeBeds = true;
        AllowHiddenNeutralFactions = false;
        MassCasualtyIntervalDays = 7;
        OnlyAcceptExecutableSurgeries = true;
        SurgeryMissingIngredientsMaxWaitHours = 48;
        EnableDebugLogging = false;

        SilverMultiplier = 1f;
        SurgerySilverMultiplier = 1f;
        StandardCareSilverMultiplier = 1f;
        SupplyMarkupPercent = 0f;
        BaseConsultationFee = 0;
        BedCostPerDay = 0;
        PatientGiftChance = 0f;

        EnableVteBankIntegration = false;
        VteDepositPatientPayments = true;
        VteDepositContractPayouts = true;
        VteDepositInspectionGrants = true;
        VteDepositAcademyTuition = true;
        VtePayAcademyWorkshops = true;
        VteApplyBankFees = true;
        VteRequireTradingTerminal = false;

        ChaosModeEnabled = false;
        ChaosOverbookingPercent = 0.5f;
        ChaosPaymentBonus = 0.5f;
        ChaosGoodwillGainBonus = 0.5f;
        ChaosGoodwillLossPenalty = 0.5f;
        ChaosDoctorFatiguePercent = 0.5f;

        EnableReputationSystem = false;
        EnableAlignmentSystem = false;
        EnableSpecializations = false;
        EnableRoomTiersAndWards = false;
        EnableBloodTransfusions = false;
        AutoTransfusionBloodLossThreshold = 0.35f;
        EnableNicheEvents = false;
        NicheEventIntervalDays = 4;
        EnableHospitalCharters = false;
        EnableAlliedDefense = false;
        AlliedReinforcementCooldownDays = 3;
        EnableMedicalAcademy = false;
        EnableFactionContracts = false;
        SpecializationRespecCooldownDays = 15;
        ReputationXpMultiplier = 1f;

        AlignmentCheapBillMax = 120;
        AlignmentExpensiveBillMin = 500;
        AlignmentHighConsultationFeeMin = 200;
        AlignmentHighBedCostMin = 100;

        EnablePanoramicVisuals = false;
        ShowPatientBadges = true;
        ShowStaffBadges = true;
        ShowEmotionBubbles = true;
        EmotionBubbleCooldownSeconds = 8f;
        ShowRoomQualityAlerts = true;

        GoodwillGainMultiplier = 1f;
        DeathGoodwillPenalty = 10;
        SurgeryFailGoodwillPenalty = 1;
        DiseaseSeverityMultiplier = 1f;
        WoundSeverityMultiplier = 1f;
    }

    private static void DrawPresetRow(Listing_Standard listing, (string labelKey, string tooltipKey, System.Action apply)[] buttons)
    {
        Rect row = listing.GetRect(30f);
        float gap = 6f;
        float btnWidth = (row.width - gap * (buttons.Length - 1)) / buttons.Length;
        for (int i = 0; i < buttons.Length; i++)
        {
            Rect btnRect = new Rect(row.x + i * (btnWidth + gap), row.y, btnWidth, row.height);
            string label = buttons[i].labelKey.Translate();
            TooltipHandler.TipRegion(btnRect, buttons[i].tooltipKey.Translate());
            if (Widgets.ButtonText(btnRect, label))
            {
                buttons[i].apply();
                Messages.Message("HospitalPresetApplied".Translate(label), MessageTypeDefOf.NeutralEvent, false);
            }
        }
    }

    // --- Simple Mode Presets ---

    private void ApplyPreset_VanillaClassic()
    {
        ResetToDefaults();
    }

    private void ApplyPreset_SteadyProfitable()
    {
        ResetToDefaults();
        PatientArrivalFrequencyMultiplier = 2.5f;
        AveragePatientsPerArrival = 2.0f;
        ScaleFrequencyWithFreeBeds = false;
        SilverMultiplier = 1.5f;
        StandardCareSilverMultiplier = 3.5f;
        SurgerySilverMultiplier = 2.5f;
        BaseConsultationFee = 400;
        BedCostPerDay = 200;
        PatientGiftChance = 0.25f;
    }

    private void ApplyPreset_RelaxedClinic()
    {
        ResetToDefaults();
        PatientArrivalFrequencyMultiplier = 1.2f;
        AveragePatientsPerArrival = 1.0f;
        SilverMultiplier = 2.0f;
        BaseConsultationFee = 250;
        PatientGiftChance = 0.30f;
        DeathGoodwillPenalty = 5;
        SurgeryFailGoodwillPenalty = 1;
        DiseaseSeverityMultiplier = 0.85f;
        WoundSeverityMultiplier = 0.85f;
    }

    private void ApplyPreset_BusyER()
    {
        ResetToDefaults();
        PatientArrivalFrequencyMultiplier = 4.0f;
        AveragePatientsPerArrival = 3.0f;
        ScaleFrequencyWithFreeBeds = false;
        MassCasualtyIntervalDays = 5;
        SilverMultiplier = 1.5f;
        BaseConsultationFee = 150;
    }

    // --- Full Overhaul Presets ---

    private void ApplyPreset_CozyHaven()
    {
        ResetToDefaults();
        EnableReputationSystem = true;
        EnableAlignmentSystem = true;
        EnableSpecializations = true;
        EnableRoomTiersAndWards = true;
        EnableBloodTransfusions = true;
        EnableNicheEvents = true;
        EnableHospitalCharters = true;
        EnableAlliedDefense = true;
        EnableMedicalAcademy = true;
        EnableFactionContracts = true;
        EnablePanoramicVisuals = true;
        ReputationXpMultiplier = 1.25f;
        PatientArrivalFrequencyMultiplier = 1.8f;
        AveragePatientsPerArrival = 1.5f;
        ScaleFrequencyWithFreeBeds = false;
        SilverMultiplier = 2.0f;
        BaseConsultationFee = 200;
        PatientGiftChance = 0.35f;
        DeathGoodwillPenalty = 5;
        DiseaseSeverityMultiplier = 0.9f;
        WoundSeverityMultiplier = 0.9f;
    }

    private void ApplyPreset_WarHospital()
    {
        ResetToDefaults();
        EnableReputationSystem = true;
        EnableAlignmentSystem = true;
        EnableSpecializations = true;
        EnableRoomTiersAndWards = true;
        EnableBloodTransfusions = true;
        EnableNicheEvents = true;
        EnableHospitalCharters = true;
        EnableAlliedDefense = true;
        EnableMedicalAcademy = true;
        EnableFactionContracts = true;
        EnablePanoramicVisuals = true;
        ReputationXpMultiplier = 1.25f;
        PreventIncapacitatedArrivals = false;
        PatientArrivalFrequencyMultiplier = 3.0f;
        AveragePatientsPerArrival = 2.5f;
        ScaleFrequencyWithFreeBeds = false;
        MassCasualtyIntervalDays = 4;
        SilverMultiplier = 1.5f;
        ChaosModeEnabled = true;
        ChaosOverbookingPercent = 0.75f;
        ChaosPaymentBonus = 0.75f;
        ChaosGoodwillGainBonus = 0.5f;
        ChaosGoodwillLossPenalty = 0.5f;
        ChaosDoctorFatiguePercent = 0.5f;
    }

    private void ApplyPreset_UndergroundClinic()
    {
        ResetToDefaults();
        EnableReputationSystem = true;
        EnableAlignmentSystem = true;
        EnableSpecializations = true;
        EnableRoomTiersAndWards = true;
        EnableBloodTransfusions = true;
        EnableNicheEvents = true;
        EnableHospitalCharters = true;
        EnableAlliedDefense = true;
        EnableMedicalAcademy = true;
        EnableFactionContracts = true;
        EnablePanoramicVisuals = true;
        AllowHiddenNeutralFactions = true;
        PatientArrivalFrequencyMultiplier = 2.0f;
        AveragePatientsPerArrival = 1.5f;
        ScaleFrequencyWithFreeBeds = false;
        SurgerySilverMultiplier = 4.0f;
        SupplyMarkupPercent = 1.5f;
        BaseConsultationFee = 300;
        PatientGiftChance = 0.40f;
        GoodwillGainMultiplier = 0.5f;
    }

    private void ApplyPreset_TotalChaos()
    {
        ResetToDefaults();
        EnableReputationSystem = true;
        EnableAlignmentSystem = true;
        EnableSpecializations = true;
        EnableRoomTiersAndWards = true;
        EnableBloodTransfusions = true;
        EnableNicheEvents = true;
        EnableHospitalCharters = true;
        EnableAlliedDefense = true;
        EnableMedicalAcademy = true;
        EnableFactionContracts = true;
        EnablePanoramicVisuals = true;
        ReputationXpMultiplier = 1.5f;
        PreventIncapacitatedArrivals = false;
        PatientArrivalFrequencyMultiplier = 5.0f;
        AveragePatientsPerArrival = 3.5f;
        ScaleFrequencyWithFreeBeds = false;
        MassCasualtyIntervalDays = 3;
        SilverMultiplier = 2.0f;
        ChaosModeEnabled = true;
        ChaosOverbookingPercent = 1.5f;
        ChaosPaymentBonus = 1.0f;
        ChaosGoodwillGainBonus = 0.75f;
        ChaosGoodwillLossPenalty = 1.0f;
        ChaosDoctorFatiguePercent = 0.75f;
        DiseaseSeverityMultiplier = 1.35f;
        WoundSeverityMultiplier = 1.35f;
    }
}
