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

    // Phase 2: 24h Staff Schedule, Clinical Staging, Reception & Waiting Room Events
    public bool EnableStaffSchedule = false;
    public bool EnableClinicalStagingAndReception = false;
    public float ReceptionCheckInDurationSeconds = 5f;
    public bool EmergenciesBypassReception = false;
    public bool EnableWaitingRoomContagion = true;
    public float WaitingRoomContagionChance = 0.15f;
    public bool EnableWaitingRoomVomit = true;
    public float WaitingRoomVomitBaseChance = 0.08f;

    // Phase 3: Wheelchairs, Companions, Psychiatric Containment & Hospital Pharmacy
    public bool EnableWheelchairs = false;
    public bool EnableCompanions = false;
    public float CompanionArrivalChance = 0.35f;
    public int VisitingHoursStart = 10;
    public int VisitingHoursEnd = 20;
    public bool EnableCompanionGriefOutburst = true;
    public bool EnablePsychiatricContainment = false;
    public float CalmingShotDurationHours = 12f;
    public float RestraintWearRateMultiplier = 1.0f;
    public bool AllowRestrainColonists = true;
    public bool EnableHospitalPharmacy = false;
    public bool AutoAdministerImmunitySerum = true;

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

        Scribe_Values.Look(ref EnableStaffSchedule, "enableStaffSchedule", false);
        Scribe_Values.Look(ref EnableClinicalStagingAndReception, "enableClinicalStagingAndReception", false);
        Scribe_Values.Look(ref ReceptionCheckInDurationSeconds, "receptionCheckInDurationSeconds", 5f);
        Scribe_Values.Look(ref EmergenciesBypassReception, "emergenciesBypassReception", false);
        Scribe_Values.Look(ref EnableWaitingRoomContagion, "enableWaitingRoomContagion", true);
        Scribe_Values.Look(ref WaitingRoomContagionChance, "waitingRoomContagionChance", 0.15f);
        Scribe_Values.Look(ref EnableWaitingRoomVomit, "enableWaitingRoomVomit", true);
        Scribe_Values.Look(ref WaitingRoomVomitBaseChance, "waitingRoomVomitBaseChance", 0.08f);

        Scribe_Values.Look(ref EnableWheelchairs, "enableWheelchairs", false);
        Scribe_Values.Look(ref EnableCompanions, "enableCompanions", false);
        Scribe_Values.Look(ref CompanionArrivalChance, "companionArrivalChance", 0.35f);
        Scribe_Values.Look(ref VisitingHoursStart, "visitingHoursStart", 10);
        Scribe_Values.Look(ref VisitingHoursEnd, "visitingHoursEnd", 20);
        Scribe_Values.Look(ref EnableCompanionGriefOutburst, "enableCompanionGriefOutburst", true);
        Scribe_Values.Look(ref EnablePsychiatricContainment, "enablePsychiatricContainment", false);
        Scribe_Values.Look(ref CalmingShotDurationHours, "calmingShotDurationHours", 12f);
        Scribe_Values.Look(ref RestraintWearRateMultiplier, "restraintWearRateMultiplier", 1.0f);
        Scribe_Values.Look(ref AllowRestrainColonists, "allowRestrainColonists", true);
        Scribe_Values.Look(ref EnableHospitalPharmacy, "enableHospitalPharmacy", false);
        Scribe_Values.Look(ref AutoAdministerImmunitySerum, "autoAdministerImmunitySerum", true);

        Scribe_Values.Look(ref GoodwillGainMultiplier, "goodwillGainMultiplier", 1f);
        Scribe_Values.Look(ref DeathGoodwillPenalty, "deathGoodwillPenalty", 10);
        Scribe_Values.Look(ref SurgeryFailGoodwillPenalty, "surgeryFailGoodwillPenalty", 1);
        Scribe_Values.Look(ref DiseaseSeverityMultiplier, "diseaseSeverityMultiplier", 1f);
        Scribe_Values.Look(ref WoundSeverityMultiplier, "woundSeverityMultiplier", 1f);
        base.ExposeData();
    }

    public void DoWindowContents(Rect inRect)
    {
        float contentHeight = 1600f
            + (ChaosModeEnabled ? 215f : 0f)
            + (EnableReputationSystem ? 115f : 0f)
            + (EnableReputationSystem && EnableAlignmentSystem ? 200f : 0f)
            + (EnableReputationSystem && EnableSpecializations ? 50f : 0f)
            + (EnablePanoramicVisuals ? 175f : 0f)
            + (EnableClinicalStagingAndReception ? 265f : 0f)
            + 120f
            + (EnableCompanions ? 190f : 0f)
            + (EnablePsychiatricContainment ? 150f : 0f)
            + (EnableHospitalPharmacy ? 45f : 0f)
            + 70f
            + (EnableBloodTransfusions ? 50f : 0f)
            + (EnableNicheEvents ? 50f : 0f)
            + (EnableAlliedDefense ? 50f : 0f)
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
                listingStandard.SliderLabeled(
                    "AlignmentCheapBillMax".Translate(),
                    ref AlignmentCheapBillMax,
                    null,
                    0f,
                    2000f,
                    "AlignmentCheapBillMaxTooltip".Translate(),
                    step: 10f);

                listingStandard.SliderLabeled(
                    "AlignmentExpensiveBillMin".Translate(),
                    ref AlignmentExpensiveBillMin,
                    null,
                    50f,
                    10000f,
                    "AlignmentExpensiveBillMinTooltip".Translate(),
                    step: 10f);

                listingStandard.SliderLabeled(
                    "AlignmentHighConsultationFeeMin".Translate(),
                    ref AlignmentHighConsultationFeeMin,
                    null,
                    20f,
                    5000f,
                    "AlignmentHighConsultationFeeMinTooltip".Translate(),
                    step: 10f);

                listingStandard.SliderLabeled(
                    "AlignmentHighBedCostMin".Translate(),
                    ref AlignmentHighBedCostMin,
                    null,
                    20f,
                    5000f,
                    "AlignmentHighBedCostMinTooltip".Translate(),
                    step: 10f);
            }

            listingStandard.CheckboxLabeled(
                "EnableSpecializations".Translate(),
                ref EnableSpecializations,
                "EnableSpecializationsTooltip".Translate());

            if (EnableSpecializations)
            {
                listingStandard.SliderLabeled(
                    "SpecializationRespecCooldownDays".Translate(),
                    ref SpecializationRespecCooldownDays,
                    null,
                    0f,
                    60f,
                    "SpecializationRespecCooldownDaysTooltip".Translate(),
                    step: 1f,
                    unit: "d");
            }

            listingStandard.SliderLabeled(
                "ReputationXpMultiplier".Translate(),
                ref ReputationXpMultiplier,
                null,
                0.25f,
                5f,
                "ReputationXpMultiplierTooltip".Translate(),
                step: 0.05f,
                isPercent: true);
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
                null,
                0.15f,
                0.80f,
                "AutoTransfusionBloodLossThresholdTooltip".Translate(),
                step: 0.05f,
                isPercent: true);
        }

        listingStandard.CheckboxLabeled(
            "EnableNicheEvents".Translate(),
            ref EnableNicheEvents,
            "EnableNicheEventsTooltip".Translate());

        if (EnableNicheEvents)
        {
            listingStandard.SliderLabeled(
                "NicheEventIntervalDays".Translate(),
                ref NicheEventIntervalDays,
                null,
                1f,
                15f,
                "NicheEventIntervalDaysTooltip".Translate(),
                step: 1f,
                unit: "d");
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
            listingStandard.SliderLabeled(
                "AlliedReinforcementCooldownDays".Translate(),
                ref AlliedReinforcementCooldownDays,
                null,
                1f,
                15f,
                "AlliedReinforcementCooldownDaysTooltip".Translate(),
                step: 1f,
                unit: "d");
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
                null,
                0f,
                30f,
                "EmotionBubbleCooldownSecondsTooltip".Translate(),
                step: 1f,
                unit: "s");

            listingStandard.CheckboxLabeled(
                "ShowRoomQualityAlerts".Translate(),
                ref ShowRoomQualityAlerts,
                "ShowRoomQualityAlertsTooltip".Translate());
        }

        listingStandard.CheckboxLabeled(
            "EnableStaffSchedule".Translate(),
            ref EnableStaffSchedule,
            "EnableStaffScheduleTooltip".Translate());

        listingStandard.CheckboxLabeled(
            "EnableClinicalStagingAndReception".Translate(),
            ref EnableClinicalStagingAndReception,
            "EnableClinicalStagingAndReceptionTooltip".Translate());

        if (EnableClinicalStagingAndReception)
        {
            listingStandard.SliderLabeled(
                "ReceptionCheckInDurationSeconds".Translate(),
                ref ReceptionCheckInDurationSeconds,
                null,
                1f,
                20f,
                "ReceptionCheckInDurationSecondsTooltip".Translate(),
                step: 1f,
                unit: "s");

            listingStandard.CheckboxLabeled(
                "EmergenciesBypassReception".Translate(),
                ref EmergenciesBypassReception,
                "EmergenciesBypassReceptionTooltip".Translate());

            listingStandard.CheckboxLabeled(
                "EnableWaitingRoomContagion".Translate(),
                ref EnableWaitingRoomContagion,
                "EnableWaitingRoomContagionTooltip".Translate());

            if (EnableWaitingRoomContagion)
            {
                listingStandard.SliderLabeled(
                    "WaitingRoomContagionChance".Translate(),
                    ref WaitingRoomContagionChance,
                    null,
                    0f,
                    0.50f,
                    "WaitingRoomContagionChanceTooltip".Translate(),
                    step: 0.05f,
                    isPercent: true);
            }

            listingStandard.CheckboxLabeled(
                "EnableWaitingRoomVomit".Translate(),
                ref EnableWaitingRoomVomit,
                "EnableWaitingRoomVomitTooltip".Translate());

            if (EnableWaitingRoomVomit)
            {
                listingStandard.SliderLabeled(
                    "WaitingRoomVomitBaseChance".Translate(),
                    ref WaitingRoomVomitBaseChance,
                    null,
                    0f,
                    0.30f,
                    "WaitingRoomVomitBaseChanceTooltip".Translate(),
                    step: 0.02f,
                    isPercent: true);
            }
        }

        listingStandard.CheckboxLabeled(
            "EnableWheelchairs".Translate(),
            ref EnableWheelchairs,
            "EnableWheelchairsTooltip".Translate());

        listingStandard.CheckboxLabeled(
            "EnableCompanions".Translate(),
            ref EnableCompanions,
            "EnableCompanionsTooltip".Translate());

        if (EnableCompanions)
        {
            listingStandard.SliderLabeled(
                "CompanionArrivalChance".Translate(),
                ref CompanionArrivalChance,
                null,
                0.05f,
                1.0f,
                "CompanionArrivalChanceTooltip".Translate(),
                step: 0.05f,
                isPercent: true);

            listingStandard.SliderLabeled(
                "VisitingHoursStart".Translate(),
                ref VisitingHoursStart,
                null,
                0f,
                23f,
                "VisitingHoursStartTooltip".Translate(),
                step: 1f,
                unit: "h");

            listingStandard.SliderLabeled(
                "VisitingHoursEnd".Translate(),
                ref VisitingHoursEnd,
                null,
                1f,
                24f,
                "VisitingHoursEndTooltip".Translate(),
                step: 1f,
                unit: "h");

            listingStandard.CheckboxLabeled(
                "EnableCompanionGriefOutburst".Translate(),
                ref EnableCompanionGriefOutburst,
                "EnableCompanionGriefOutburstTooltip".Translate());
        }

        listingStandard.CheckboxLabeled(
            "EnablePsychiatricContainment".Translate(),
            ref EnablePsychiatricContainment,
            "EnablePsychiatricContainmentTooltip".Translate());

        if (EnablePsychiatricContainment)
        {
            listingStandard.SliderLabeled(
                "CalmingShotDurationHours".Translate(),
                ref CalmingShotDurationHours,
                null,
                4f,
                36f,
                "CalmingShotDurationHoursTooltip".Translate(),
                step: 2f,
                unit: "h");

            listingStandard.SliderLabeled(
                "RestraintWearRateMultiplier".Translate(),
                ref RestraintWearRateMultiplier,
                null,
                0.25f,
                3.0f,
                "RestraintWearRateMultiplierTooltip".Translate(),
                step: 0.25f,
                isPercent: true);

            listingStandard.CheckboxLabeled(
                "AllowRestrainColonists".Translate(),
                ref AllowRestrainColonists,
                "AllowRestrainColonistsTooltip".Translate());
        }

        listingStandard.CheckboxLabeled(
            "EnableHospitalPharmacy".Translate(),
            ref EnableHospitalPharmacy,
            "EnableHospitalPharmacyTooltip".Translate());

        if (EnableHospitalPharmacy)
        {
            listingStandard.CheckboxLabeled(
                "AutoAdministerImmunitySerum".Translate(),
                ref AutoAdministerImmunitySerum,
                "AutoAdministerImmunitySerumTooltip".Translate());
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
            null,
            0.1f,
            20f,
            "PatientArrivalFrequencyMultiplierTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

        listingStandard.SliderLabeled(
            "AveragePatientsPerArrival".Translate(),
            ref AveragePatientsPerArrival,
            null,
            1f,
            10f,
            "AveragePatientsPerArrivalTooltip".Translate(),
            step: 0.5f);

        listingStandard.CheckboxLabeled(
            "ScaleFrequencyWithFreeBeds".Translate(),
            ref ScaleFrequencyWithFreeBeds,
            "ScaleFrequencyWithFreeBedsTooltip".Translate());

        listingStandard.CheckboxLabeled(
            "AllowHiddenNeutralFactions".Translate(),
            ref AllowHiddenNeutralFactions,
            "AllowHiddenNeutralFactionsTooltip".Translate());

        listingStandard.SliderLabeled(
            "MassCasualtyIntervalDays".Translate(),
            ref MassCasualtyIntervalDays,
            null,
            1f,
            30f,
            "MassCasualtyIntervalDaysTooltip".Translate(),
            step: 1f,
            unit: "d");

        listingStandard.CheckboxLabeled(
            "OnlyAcceptExecutableSurgeries".Translate(),
            ref OnlyAcceptExecutableSurgeries,
            "OnlyAcceptExecutableSurgeriesTooltip".Translate());

        listingStandard.SliderLabeled(
            "SurgeryMissingIngredientsMaxWaitHours".Translate(),
            ref SurgeryMissingIngredientsMaxWaitHours,
            null,
            0f,
            240f,
            "SurgeryMissingIngredientsMaxWaitHoursTooltip".Translate(),
            step: 6f,
            unit: "h");

        // --- Economy & Billing ---
        listingStandard.GapLine();
        Text.Font = GameFont.Medium;
        listingStandard.Label("EconomySettings".Translate());
        Text.Font = GameFont.Small;

        listingStandard.SliderLabeled(
            "SilverMultiplier".Translate(),
            ref SilverMultiplier,
            null,
            0f,
            50f,
            "SilverMultiplierTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

        listingStandard.SliderLabeled(
            "SurgerySilverMultiplier".Translate(),
            ref SurgerySilverMultiplier,
            null,
            0f,
            50f,
            "SurgerySilverMultiplierTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

        listingStandard.SliderLabeled(
            "StandardCareSilverMultiplier".Translate(),
            ref StandardCareSilverMultiplier,
            null,
            0f,
            50f,
            "StandardCareSilverMultiplierTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

        listingStandard.SliderLabeled(
            "SupplyMarkupPercent".Translate(),
            ref SupplyMarkupPercent,
            null,
            0f,
            10f,
            "SupplyMarkupPercentTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

        listingStandard.SliderLabeled(
            "BaseConsultationFee".Translate(),
            ref BaseConsultationFee,
            null,
            0f,
            10000f,
            "BaseConsultationFeeTooltip".Translate(),
            step: 10f);

        listingStandard.SliderLabeled(
            "BedCostPerDay".Translate(),
            ref BedCostPerDay,
            null,
            0f,
            10000f,
            "BedCostPerDayTooltip".Translate(),
            step: 10f);

        listingStandard.SliderLabeled(
            "PatientGiftChance".Translate(),
            ref PatientGiftChance,
            null,
            0f,
            5f,
            "PatientGiftChanceTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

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
                null,
                0f,
                10f,
                "ChaosOverbookingPercentTooltip".Translate(),
                step: 0.05f,
                isPercent: true);

            listingStandard.SliderLabeled(
                "ChaosPaymentBonus".Translate(),
                ref ChaosPaymentBonus,
                null,
                0f,
                5f,
                "ChaosPaymentBonusTooltip".Translate(),
                step: 0.05f,
                isPercent: true);

            listingStandard.SliderLabeled(
                "ChaosGoodwillGainBonus".Translate(),
                ref ChaosGoodwillGainBonus,
                null,
                0f,
                5f,
                "ChaosGoodwillGainBonusTooltip".Translate(),
                step: 0.05f,
                isPercent: true);

            listingStandard.SliderLabeled(
                "ChaosGoodwillLossPenalty".Translate(),
                ref ChaosGoodwillLossPenalty,
                null,
                0f,
                5f,
                "ChaosGoodwillLossPenaltyTooltip".Translate(),
                step: 0.05f,
                isPercent: true);

            listingStandard.SliderLabeled(
                "ChaosDoctorFatiguePercent".Translate(),
                ref ChaosDoctorFatiguePercent,
                null,
                0f,
                5f,
                "ChaosDoctorFatiguePercentTooltip".Translate(),
                step: 0.05f,
                isPercent: true);
        }

        // --- Difficulty ---
        listingStandard.GapLine();
        Text.Font = GameFont.Medium;
        listingStandard.Label("DifficultySettings".Translate());
        Text.Font = GameFont.Small;

        listingStandard.SliderLabeled(
            "GoodwillGainMultiplier".Translate(),
            ref GoodwillGainMultiplier,
            null,
            0f,
            3f,
            "GoodwillGainMultiplierTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

        listingStandard.SliderLabeled(
            "DeathGoodwillPenalty".Translate(),
            ref DeathGoodwillPenalty,
            null,
            0f,
            50f,
            "DeathGoodwillPenaltyTooltip".Translate(),
            step: 1f);

        listingStandard.SliderLabeled(
            "SurgeryFailGoodwillPenalty".Translate(),
            ref SurgeryFailGoodwillPenalty,
            null,
            0f,
            50f,
            "SurgeryFailGoodwillPenaltyTooltip".Translate(),
            step: 1f);

        listingStandard.SliderLabeled(
            "DiseaseSeverityMultiplier".Translate(),
            ref DiseaseSeverityMultiplier,
            null,
            0.25f,
            2f,
            "DiseaseSeverityMultiplierTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

        listingStandard.SliderLabeled(
            "WoundSeverityMultiplier".Translate(),
            ref WoundSeverityMultiplier,
            null,
            0.25f,
            2f,
            "WoundSeverityMultiplierTooltip".Translate(),
            step: 0.05f,
            isPercent: true);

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

        EnableStaffSchedule = false;
        EnableClinicalStagingAndReception = false;
        ReceptionCheckInDurationSeconds = 5f;
        EmergenciesBypassReception = false;
        EnableWaitingRoomContagion = true;
        WaitingRoomContagionChance = 0.15f;
        EnableWaitingRoomVomit = true;
        WaitingRoomVomitBaseChance = 0.08f;

        EnableWheelchairs = false;
        EnableCompanions = false;
        CompanionArrivalChance = 0.35f;
        VisitingHoursStart = 10;
        VisitingHoursEnd = 20;
        EnableCompanionGriefOutburst = true;
        EnablePsychiatricContainment = false;
        CalmingShotDurationHours = 12f;
        RestraintWearRateMultiplier = 1.0f;
        AllowRestrainColonists = true;
        EnableHospitalPharmacy = false;
        AutoAdministerImmunitySerum = true;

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
        EnableStaffSchedule = true;
        EnableClinicalStagingAndReception = true;
        EnableWheelchairs = true;
        EnableCompanions = true;
        EnablePsychiatricContainment = true;
        EnableHospitalPharmacy = true;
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
        EnableStaffSchedule = true;
        EnableClinicalStagingAndReception = true;
        EnableWheelchairs = true;
        EnableCompanions = true;
        EnablePsychiatricContainment = true;
        EnableHospitalPharmacy = true;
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
        EnableStaffSchedule = true;
        EnableClinicalStagingAndReception = true;
        EnableWheelchairs = true;
        EnableCompanions = true;
        EnablePsychiatricContainment = true;
        EnableHospitalPharmacy = true;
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
        EnableStaffSchedule = true;
        EnableClinicalStagingAndReception = true;
        EnableWheelchairs = true;
        EnableCompanions = true;
        EnablePsychiatricContainment = true;
        EnableHospitalPharmacy = true;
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
