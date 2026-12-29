using System;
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

    // Patient arrival tuning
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

    // Modular Overhaul Systems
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

    // Configurable Alignment Price Thresholds
    public int AlignmentCheapBillMax = 120;
    public int AlignmentExpensiveBillMin = 500;
    public int AlignmentHighConsultationFeeMin = 200;
    public int AlignmentHighBedCostMin = 100;

    // Panoramic Visual Layer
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

    // Phase 4: Physical Inspector, Medical Gazette, Tiered Insurance & Alignment Exclusives
    public bool EnablePhysicalInspector = false;
    public bool EnableMedicalGazette = false;
    public int GazetteIntervalDays = 15;
    public bool EnableHealthInsurance = false;
    public int InsuranceBasicFee = 300;
    public int InsuranceIntermediateFee = 650;
    public int InsuranceExecutiveFee = 1200;
    public int InsurancePremiumFee = 2000;
    public float InsuranceBasicCommonDiscount = 0.25f;
    public float InsuranceIntermediateCommonDiscount = 0.40f;
    public float InsuranceExecutiveCommonDiscount = 0.60f;
    public float InsurancePremiumCommonDiscount = 0.80f;
    public float InsuranceBasicSurgeryDiscount = 0f;
    public float InsuranceIntermediateSurgeryDiscount = 0.15f;
    public float InsuranceExecutiveSurgeryDiscount = 0.35f;
    public float InsurancePremiumSurgeryDiscount = 0.60f;
    public float InsuranceSurgerySuppliesCopay = 0.80f;
    public bool EnableAlignmentExclusives = false;

    // Phase 5: DLC Integrations (Royalty Suites, Sanctuary Wing & Hospital Funerals)
    public bool EnableRoyaltySuites = false;
    public bool RoyalOfferFavorChoiceLetter = true;
    public bool EnableSanctuaryWing = false;
    public bool EnableHospitalFunerals = false;
    public int HospitalFuneralFee = 180;
    public int DefaultFuneralBodyDisposition = 0; // 0 = ReturnToFaction, 1 = Cremate, 2 = KeepForBurial
    public bool EnableFuneralRentals = false;
    public int FuneralRentalIntervalDays = 10;

    // Difficulty tuning
    public float GoodwillGainMultiplier = 1f;
    public int DeathGoodwillPenalty = 10;
    public int SurgeryFailGoodwillPenalty = 1;
    public float DiseaseSeverityMultiplier = 1f;
    public float WoundSeverityMultiplier = 1f;

    private enum SettingsCategory
    {
        PresetsGeneral = 0,
        ArrivalsDifficulty = 1,
        EconomyBank = 2,
        ReputationAlignment = 3,
        ClinicalOperations = 4,
        CompanionsRehabPharmacy = 5,
        InspectorGazetteInsurance = 6,
        EventsChaosVisuals = 7,
        DlcIntegrations = 8
    }

    private SettingsCategory selectedCategory = SettingsCategory.PresetsGeneral;
    private Vector2 scrollPosition = Vector2.zero;
    private float lastContentHeight = 600f;

    private static readonly Color CardBgActive = new Color(0.16f, 0.20f, 0.23f, 0.92f);
    private static readonly Color CardBgInactive = new Color(0.13f, 0.14f, 0.16f, 0.82f);
    private static readonly Color AccentActive = new Color(0.35f, 0.78f, 0.48f, 1f);
    private static readonly Color AccentInactive = new Color(0.42f, 0.44f, 0.48f, 0.8f);
    private static readonly Color SidebarSelectedBg = new Color(0.22f, 0.34f, 0.44f, 0.95f);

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

        // Phase 4
        Scribe_Values.Look(ref EnablePhysicalInspector, "enablePhysicalInspector", false);
        Scribe_Values.Look(ref EnableMedicalGazette, "enableMedicalGazette", false);
        Scribe_Values.Look(ref GazetteIntervalDays, "gazetteIntervalDays", 15);
        Scribe_Values.Look(ref EnableHealthInsurance, "enableHealthInsurance", false);
        Scribe_Values.Look(ref InsuranceBasicFee, "insuranceBasicFee", 300);
        Scribe_Values.Look(ref InsuranceIntermediateFee, "insuranceIntermediateFee", 650);
        Scribe_Values.Look(ref InsuranceExecutiveFee, "insuranceExecutiveFee", 1200);
        Scribe_Values.Look(ref InsurancePremiumFee, "insurancePremiumFee", 2000);
        Scribe_Values.Look(ref InsuranceBasicCommonDiscount, "insuranceBasicCommonDiscount", 0.25f);
        Scribe_Values.Look(ref InsuranceIntermediateCommonDiscount, "insuranceIntermediateCommonDiscount", 0.40f);
        Scribe_Values.Look(ref InsuranceExecutiveCommonDiscount, "insuranceExecutiveCommonDiscount", 0.60f);
        Scribe_Values.Look(ref InsurancePremiumCommonDiscount, "insurancePremiumCommonDiscount", 0.80f);
        Scribe_Values.Look(ref InsuranceBasicSurgeryDiscount, "insuranceBasicSurgeryDiscount", 0f);
        Scribe_Values.Look(ref InsuranceIntermediateSurgeryDiscount, "insuranceIntermediateSurgeryDiscount", 0.15f);
        Scribe_Values.Look(ref InsuranceExecutiveSurgeryDiscount, "insuranceExecutiveSurgeryDiscount", 0.35f);
        Scribe_Values.Look(ref InsurancePremiumSurgeryDiscount, "insurancePremiumSurgeryDiscount", 0.60f);
        Scribe_Values.Look(ref InsuranceSurgerySuppliesCopay, "insuranceSurgerySuppliesCopay", 0.80f);
        Scribe_Values.Look(ref EnableAlignmentExclusives, "enableAlignmentExclusives", false);

        Scribe_Values.Look(ref EnableRoyaltySuites, "enableRoyaltySuites", false);
        Scribe_Values.Look(ref RoyalOfferFavorChoiceLetter, "royalOfferFavorChoiceLetter", true);
        Scribe_Values.Look(ref EnableSanctuaryWing, "enableSanctuaryWing", false);
        Scribe_Values.Look(ref EnableHospitalFunerals, "enableHospitalFunerals", false);
        Scribe_Values.Look(ref HospitalFuneralFee, "hospitalFuneralFee", 180);
        Scribe_Values.Look(ref DefaultFuneralBodyDisposition, "defaultFuneralBodyDisposition", 0);
        Scribe_Values.Look(ref EnableFuneralRentals, "enableFuneralRentals", false);
        Scribe_Values.Look(ref FuneralRentalIntervalDays, "funeralRentalIntervalDays", 10);

        Scribe_Values.Look(ref GoodwillGainMultiplier, "goodwillGainMultiplier", 1f);
        Scribe_Values.Look(ref DeathGoodwillPenalty, "deathGoodwillPenalty", 10);
        Scribe_Values.Look(ref SurgeryFailGoodwillPenalty, "surgeryFailGoodwillPenalty", 1);
        Scribe_Values.Look(ref DiseaseSeverityMultiplier, "diseaseSeverityMultiplier", 1f);
        Scribe_Values.Look(ref WoundSeverityMultiplier, "woundSeverityMultiplier", 1f);
        base.ExposeData();
    }

    public void DoWindowContents(Rect inRect)
    {
        float sidebarW = 248f;
        Rect sidebarRect = new Rect(inRect.x, inRect.y, sidebarW, inRect.height);
        Rect contentOuter = new Rect(sidebarRect.xMax + 12f, inRect.y, inRect.width - sidebarW - 12f, inRect.height);

        DrawSidebar(sidebarRect);

        Widgets.DrawMenuSection(contentOuter);
        Rect contentInner = contentOuter.ContractedBy(10f);
        Rect viewRect = new Rect(0f, 0f, contentInner.width - 18f, Mathf.Max(contentInner.height, lastContentHeight + 24f));

        Widgets.BeginScrollView(contentInner, ref scrollPosition, viewRect);
        Listing_Standard ls = new Listing_Standard();
        ls.Begin(viewRect);

        switch (selectedCategory)
        {
            case SettingsCategory.PresetsGeneral:
                DrawCategory_PresetsGeneral(ls);
                break;
            case SettingsCategory.ArrivalsDifficulty:
                DrawCategory_ArrivalsDifficulty(ls);
                break;
            case SettingsCategory.EconomyBank:
                DrawCategory_EconomyBank(ls);
                break;
            case SettingsCategory.ReputationAlignment:
                DrawCategory_ReputationAlignment(ls);
                break;
            case SettingsCategory.ClinicalOperations:
                DrawCategory_ClinicalOperations(ls);
                break;
            case SettingsCategory.CompanionsRehabPharmacy:
                DrawCategory_CompanionsRehabPharmacy(ls);
                break;
            case SettingsCategory.InspectorGazetteInsurance:
                DrawCategory_InspectorGazetteInsurance(ls);
                break;
            case SettingsCategory.EventsChaosVisuals:
                DrawCategory_EventsChaosVisuals(ls);
                break;
            case SettingsCategory.DlcIntegrations:
                DrawCategory_DlcIntegrations(ls);
                break;
        }

        lastContentHeight = ls.CurHeight;
        ls.End();
        Widgets.EndScrollView();
    }

    private void DrawSidebar(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(6f);

        var items = new (SettingsCategory cat, string key, int activeCount, int totalCount)[]
        {
            (SettingsCategory.PresetsGeneral, "HospitalSettingsCat_PresetsGeneral", -1, -1),
            (SettingsCategory.ArrivalsDifficulty, "HospitalSettingsCat_ArrivalsDifficulty", -1, -1),
            (SettingsCategory.EconomyBank, "HospitalSettingsCat_EconomyBank", EnableVteBankIntegration ? 1 : 0, VteBankUtility.IsAvailable ? 1 : 0),
            (SettingsCategory.ReputationAlignment, "HospitalSettingsCat_ReputationAlignment",
                (EnableReputationSystem ? 1 : 0) + (EnableAlignmentSystem ? 1 : 0) + (EnableSpecializations ? 1 : 0) + (EnableAlignmentExclusives ? 1 : 0), 4),
            (SettingsCategory.ClinicalOperations, "HospitalSettingsCat_ClinicalOperations",
                (EnableRoomTiersAndWards ? 1 : 0) + (EnableStaffSchedule ? 1 : 0) + (EnableClinicalStagingAndReception ? 1 : 0) + (EnableBloodTransfusions ? 1 : 0) + (EnableWheelchairs ? 1 : 0), 5),
            (SettingsCategory.CompanionsRehabPharmacy, "HospitalSettingsCat_CompanionsRehabPharmacy",
                (EnableCompanions ? 1 : 0) + (EnablePsychiatricContainment ? 1 : 0) + (EnableHospitalPharmacy ? 1 : 0), 3),
            (SettingsCategory.InspectorGazetteInsurance, "HospitalSettingsCat_InspectorGazetteInsurance",
                (EnablePhysicalInspector ? 1 : 0) + (EnableMedicalGazette ? 1 : 0) + (EnableHealthInsurance ? 1 : 0), 3),
            (SettingsCategory.EventsChaosVisuals, "HospitalSettingsCat_EventsChaosVisuals",
                (EnableNicheEvents ? 1 : 0) + (EnableHospitalCharters ? 1 : 0) + (EnableAlliedDefense ? 1 : 0) + (EnableMedicalAcademy ? 1 : 0) + (EnableFactionContracts ? 1 : 0) + (ChaosModeEnabled ? 1 : 0) + (EnablePanoramicVisuals ? 1 : 0), 7),
            (SettingsCategory.DlcIntegrations, "HospitalSettingsCat_DlcIntegrations",
                (EnableRoyaltySuites ? 1 : 0) + (EnableSanctuaryWing ? 1 : 0) + (EnableHospitalFunerals ? 1 : 0) + (EnableFuneralRentals ? 1 : 0), 4)
        };

        float y = inner.y;
        for (int i = 0; i < items.Length; i++)
        {
            Rect row = new Rect(inner.x, y, inner.width, 40f);
            bool selected = selectedCategory == items[i].cat;
            if (selected)
            {
                Widgets.DrawBoxSolid(row, SidebarSelectedBg);
                Widgets.DrawBoxSolid(new Rect(row.x, row.y, 4f, row.height), AccentActive);
            }
            else if (Mouse.IsOver(row))
            {
                Widgets.DrawLightHighlight(row);
            }

            if (Widgets.ButtonInvisible(row))
            {
                selectedCategory = items[i].cat;
                scrollPosition = Vector2.zero;
            }

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = selected ? Color.white : new Color(0.86f, 0.88f, 0.90f);
            float badgeW = items[i].totalCount > 0 ? 38f : 0f;
            Widgets.Label(new Rect(row.x + 10f, row.y, row.width - 14f - badgeW, row.height), items[i].key.Translate());

            if (items[i].totalCount > 0)
            {
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = items[i].activeCount > 0 ? AccentActive : Color.gray;
                Widgets.Label(new Rect(row.xMax - 42f, row.y, 36f, row.height), $"{items[i].activeCount}/{items[i].totalCount}");
            }

            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            y += 43f;
        }

        // Reset button anchored at bottom of sidebar
        Rect resetBtn = new Rect(inner.x, inner.yMax - 32f, inner.width, 30f);
        if (Widgets.ButtonText(resetBtn, "ResetToDefaults".Translate()))
        {
            ResetToDefaults();
            Messages.Message("HospitalPresetApplied".Translate("ResetToDefaults".Translate()), MessageTypeDefOf.NeutralEvent, false);
        }
    }

    private static void DrawSectionHeader(Listing_Standard ls, string titleKey)
    {
        Text.Font = GameFont.Medium;
        ls.Label(titleKey.Translate());
        Text.Font = GameFont.Small;
        ls.GapLine(6f);
    }

    /// <summary>
    /// Draws a cleanly delimited module card with a colored left accent bar, bold toggle header,
    /// and clearly indented child options when the module is active.
    /// </summary>
    private static void DrawModuleCard(Listing_Standard ls, string labelKey, string tooltipKey, ref bool enabled, Action<Listing_Standard> drawChildren = null)
    {
        Rect headerRect = ls.GetRect(32f);
        Widgets.DrawBoxSolid(headerRect, enabled ? CardBgActive : CardBgInactive);
        Widgets.DrawBoxSolid(new Rect(headerRect.x, headerRect.y, 4f, headerRect.height), enabled ? AccentActive : AccentInactive);

        Rect cbRect = new Rect(headerRect.x + 10f, headerRect.y + 4f, headerRect.width - 18f, 24f);
        Widgets.CheckboxLabeled(cbRect, labelKey.Translate(), ref enabled);
        if (!string.IsNullOrEmpty(tooltipKey))
        {
            TooltipHandler.TipRegion(headerRect, tooltipKey.Translate());
        }

        if (enabled && drawChildren != null)
        {
            ls.Gap(10f);
            float childStartY = ls.CurHeight;
            ls.Indent(26f);
            ls.ColumnWidth -= 26f;
            drawChildren(ls);
            ls.ColumnWidth += 26f;
            ls.Outdent(26f);
            float childEndY = ls.CurHeight;
            Widgets.DrawBoxSolid(new Rect(10f, childStartY - 4f, 3f, Mathf.Max(6f, childEndY - childStartY + 4f)), AccentActive);
            ls.Gap(6f);
        }

        ls.Gap(10f);
    }

    private static void DrawSubGroupBox(Listing_Standard ls, string headerText, Action<Listing_Standard> drawBody)
    {
        Rect hdr = ls.GetRect(28f);
        Widgets.DrawBoxSolid(hdr, CardBgActive);
        Widgets.DrawBoxSolid(new Rect(hdr.x, hdr.y, 3f, hdr.height), new Color(0.45f, 0.72f, 0.92f));
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(hdr.x + 10f, hdr.y, hdr.width - 14f, hdr.height), headerText);
        Text.Anchor = TextAnchor.UpperLeft;
        ls.Gap(8f);
        ls.Indent(20f);
        ls.ColumnWidth -= 20f;
        drawBody(ls);
        ls.ColumnWidth += 20f;
        ls.Outdent(20f);
        ls.Gap(12f);
    }

    private void DrawCategory_PresetsGeneral(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalPresetsTitle");

        ls.Label("HospitalPresetsSimpleHeader".Translate());
        DrawPresetRow(ls, new (string, string, Action)[]
        {
            ("Preset_VanillaClassic", "Preset_VanillaClassicTooltip", ApplyPreset_VanillaClassic),
            ("Preset_SteadyProfitable", "Preset_SteadyProfitableTooltip", ApplyPreset_SteadyProfitable),
            ("Preset_RelaxedClinic", "Preset_RelaxedClinicTooltip", ApplyPreset_RelaxedClinic),
            ("Preset_BusyER", "Preset_BusyERTooltip", ApplyPreset_BusyER)
        });

        ls.Gap(6f);
        ls.Label("HospitalPresetsOverhaulHeader".Translate());
        DrawPresetRow(ls, new (string, string, Action)[]
        {
            ("Preset_CozyHaven", "Preset_CozyHavenTooltip", ApplyPreset_CozyHaven),
            ("Preset_WarHospital", "Preset_WarHospitalTooltip", ApplyPreset_WarHospital),
            ("Preset_UndergroundClinic", "Preset_UndergroundClinicTooltip", ApplyPreset_UndergroundClinic),
            ("Preset_TotalChaos", "Preset_TotalChaosTooltip", ApplyPreset_TotalChaos)
        });

        ls.Gap(14f);
        DrawSubGroupBox(ls, "HospitalSettingsGeneralMiscHeader".Translate(), body =>
        {
            body.CheckboxLabeled("ShowMessageAtArrival".Translate(), ref ShowMessageAtArrival, "ShowMessageAtArrivalTooltip".Translate());
            body.CheckboxLabeled("PreventIncapacitatedArrivals".Translate(), ref PreventIncapacitatedArrivals, "PreventIncapacitatedArrivalsTooltip".Translate());
            body.CheckboxLabeled("PreventPatientsFromJoining".Translate(), ref PreventPatientsFromJoining, "PreventPatientsFromJoiningTooltip".Translate());
            body.CheckboxLabeled("EnableDebugLogging".Translate(), ref EnableDebugLogging, "EnableDebugLoggingTooltip".Translate());
        });
    }

    private void DrawCategory_ArrivalsDifficulty(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalSettingsCat_ArrivalsDifficulty");

        DrawSubGroupBox(ls, "PatientArrivalSection".Translate(), body =>
        {
            body.SliderLabeled("PatientArrivalFrequency".Translate(), ref PatientArrivalFrequencyMultiplier, "0.0x", 0.1f, 10f, "PatientArrivalFrequencyTooltip".Translate(), 0.1f, unit: "x");
            body.SliderLabeled("AveragePatientsPerArrival".Translate(), ref AveragePatientsPerArrival, "0.0", 1f, 8f, "AveragePatientsPerArrivalTooltip".Translate(), 0.5f);
            body.CheckboxLabeled("ScaleFrequencyWithFreeBeds".Translate(), ref ScaleFrequencyWithFreeBeds, "ScaleFrequencyWithFreeBedsTooltip".Translate());
            body.CheckboxLabeled("AllowHiddenNeutralFactions".Translate(), ref AllowHiddenNeutralFactions, "AllowHiddenNeutralFactionsTooltip".Translate());
            body.SliderLabeled("MassCasualtyIntervalDays".Translate(), ref MassCasualtyIntervalDays, "0", 1f, 30f, "MassCasualtyIntervalDaysTooltip".Translate(), 1f);
            body.CheckboxLabeled("OnlyAcceptExecutableSurgeries".Translate(), ref OnlyAcceptExecutableSurgeries, "OnlyAcceptExecutableSurgeriesTooltip".Translate());
            body.SliderLabeled("SurgeryMissingIngredientsMaxWaitHours".Translate(), ref SurgeryMissingIngredientsMaxWaitHours, "0", 0f, 168f, "SurgeryMissingIngredientsMaxWaitHoursTooltip".Translate(), 6f);
        });

        DrawSubGroupBox(ls, "DifficultySection".Translate(), body =>
        {
            body.SliderLabeled("GoodwillGainMultiplier".Translate(), ref GoodwillGainMultiplier, "0%", 0f, 5f, "GoodwillGainMultiplierTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("DeathGoodwillPenalty".Translate(), ref DeathGoodwillPenalty, "0", 0f, 50f, "DeathGoodwillPenaltyTooltip".Translate(), 1f);
            body.SliderLabeled("SurgeryFailGoodwillPenalty".Translate(), ref SurgeryFailGoodwillPenalty, "0", 0f, 30f, "SurgeryFailGoodwillPenaltyTooltip".Translate(), 1f);
            body.SliderLabeled("DiseaseSeverityMultiplier".Translate(), ref DiseaseSeverityMultiplier, "0%", 0.25f, 3f, "DiseaseSeverityMultiplierTooltip".Translate(), 0.05f, isPercent: true);
            body.SliderLabeled("WoundSeverityMultiplier".Translate(), ref WoundSeverityMultiplier, "0%", 0.25f, 3f, "WoundSeverityMultiplierTooltip".Translate(), 0.05f, isPercent: true);
        });
    }

    private void DrawCategory_EconomyBank(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalSettingsCat_EconomyBank");

        DrawSubGroupBox(ls, "EconomySection".Translate(), body =>
        {
            body.SliderLabeled("SilverMultiplier".Translate(), ref SilverMultiplier, "0%", 0f, 5f, "SilverMultiplierTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("StandardCareSilverMultiplier".Translate(), ref StandardCareSilverMultiplier, "0%", 0f, 10f, "StandardCareSilverMultiplierTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("SurgerySilverMultiplier".Translate(), ref SurgerySilverMultiplier, "0%", 0f, 10f, "SurgerySilverMultiplierTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("SupplyMarkupPercent".Translate(), ref SupplyMarkupPercent, "0%", 0f, 3f, "SupplyMarkupPercentTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("BaseConsultationFee".Translate(), ref BaseConsultationFee, "0", 0f, 1000f, "BaseConsultationFeeTooltip".Translate(), 25f);
            body.SliderLabeled("BedCostPerDay".Translate(), ref BedCostPerDay, "0", 0f, 500f, "BedCostPerDayTooltip".Translate(), 10f);
            body.SliderLabeled("PatientGiftChance".Translate(), ref PatientGiftChance, "0%", 0f, 1f, "PatientGiftChanceTooltip".Translate(), 0.05f, isPercent: true);
        });

        if (VteBankUtility.IsAvailable)
        {
            DrawModuleCard(ls, "EnableVteBankIntegration", "EnableVteBankIntegrationTooltip", ref EnableVteBankIntegration, body =>
            {
                body.CheckboxLabeled("VteDepositPatientPayments".Translate(), ref VteDepositPatientPayments);
                body.CheckboxLabeled("VteDepositContractPayouts".Translate(), ref VteDepositContractPayouts);
                body.CheckboxLabeled("VteDepositInspectionGrants".Translate(), ref VteDepositInspectionGrants);
                body.CheckboxLabeled("VteDepositAcademyTuition".Translate(), ref VteDepositAcademyTuition);
                body.CheckboxLabeled("VtePayAcademyWorkshops".Translate(), ref VtePayAcademyWorkshops);
                body.CheckboxLabeled("VteApplyBankFees".Translate(), ref VteApplyBankFees);
                body.CheckboxLabeled("VteRequireTradingTerminal".Translate(), ref VteRequireTradingTerminal);
            });
        }
    }

    private void DrawCategory_ReputationAlignment(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalSettingsCat_ReputationAlignment");

        DrawModuleCard(ls, "EnableReputationSystem", "EnableReputationSystemTooltip", ref EnableReputationSystem, body =>
        {
            body.SliderLabeled("ReputationXpMultiplier".Translate(), ref ReputationXpMultiplier, "0%", 0.25f, 3f, "ReputationXpMultiplierTooltip".Translate(), 0.05f, isPercent: true);
        });

        DrawModuleCard(ls, "EnableAlignmentSystem", "EnableAlignmentSystemTooltip", ref EnableAlignmentSystem, body =>
        {
            body.SliderLabeled("AlignmentCheapBillMax".Translate(), ref AlignmentCheapBillMax, "0", 20f, 400f, "AlignmentCheapBillMaxTooltip".Translate(), 10f);
            body.SliderLabeled("AlignmentExpensiveBillMin".Translate(), ref AlignmentExpensiveBillMin, "0", 200f, 2000f, "AlignmentExpensiveBillMinTooltip".Translate(), 25f);
            body.SliderLabeled("AlignmentHighConsultationFeeMin".Translate(), ref AlignmentHighConsultationFeeMin, "0", 50f, 800f, "AlignmentHighConsultationFeeMinTooltip".Translate(), 25f);
            body.SliderLabeled("AlignmentHighBedCostMin".Translate(), ref AlignmentHighBedCostMin, "0", 20f, 400f, "AlignmentHighBedCostMinTooltip".Translate(), 10f);
        });

        DrawModuleCard(ls, "EnableSpecializations", "EnableSpecializationsTooltip", ref EnableSpecializations, body =>
        {
            body.SliderLabeled("SpecializationRespecCooldownDays".Translate(), ref SpecializationRespecCooldownDays, "0", 1f, 60f, "SpecializationRespecCooldownDaysTooltip".Translate(), 1f);
        });

        DrawModuleCard(ls, "EnableAlignmentExclusives", "EnableAlignmentExclusivesTooltip", ref EnableAlignmentExclusives);
    }

    private void DrawCategory_ClinicalOperations(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalSettingsCat_ClinicalOperations");

        DrawModuleCard(ls, "EnableRoomTiersAndWards", "EnableRoomTiersAndWardsTooltip", ref EnableRoomTiersAndWards);
        DrawModuleCard(ls, "EnableStaffSchedule", "EnableStaffScheduleTooltip", ref EnableStaffSchedule);

        DrawModuleCard(ls, "EnableClinicalStagingAndReception", "EnableClinicalStagingAndReceptionTooltip", ref EnableClinicalStagingAndReception, body =>
        {
            body.SliderLabeled("ReceptionCheckInDurationSeconds".Translate(), ref ReceptionCheckInDurationSeconds, "0.0s", 1f, 20f, "ReceptionCheckInDurationSecondsTooltip".Translate(), 0.5f, unit: "s");
            body.CheckboxLabeled("EmergenciesBypassReception".Translate(), ref EmergenciesBypassReception, "EmergenciesBypassReceptionTooltip".Translate());
            body.CheckboxLabeled("EnableWaitingRoomContagion".Translate(), ref EnableWaitingRoomContagion, "EnableWaitingRoomContagionTooltip".Translate());
            if (EnableWaitingRoomContagion)
            {
                body.SliderLabeled("WaitingRoomContagionChance".Translate(), ref WaitingRoomContagionChance, "0%", 0f, 0.60f, "WaitingRoomContagionChanceTooltip".Translate(), 0.01f, isPercent: true);
            }
            body.CheckboxLabeled("EnableWaitingRoomVomit".Translate(), ref EnableWaitingRoomVomit, "EnableWaitingRoomVomitTooltip".Translate());
            if (EnableWaitingRoomVomit)
            {
                body.SliderLabeled("WaitingRoomVomitBaseChance".Translate(), ref WaitingRoomVomitBaseChance, "0%", 0f, 0.35f, "WaitingRoomVomitBaseChanceTooltip".Translate(), 0.01f, isPercent: true);
            }
        });

        DrawModuleCard(ls, "EnableBloodTransfusions", "EnableBloodTransfusionsTooltip", ref EnableBloodTransfusions, body =>
        {
            body.SliderLabeled("AutoTransfusionBloodLossThreshold".Translate(), ref AutoTransfusionBloodLossThreshold, "0%", 0.10f, 0.80f, "AutoTransfusionBloodLossThresholdTooltip".Translate(), 0.05f, isPercent: true);
        });

        DrawModuleCard(ls, "EnableWheelchairs", "EnableWheelchairsTooltip", ref EnableWheelchairs);
    }

    private void DrawCategory_CompanionsRehabPharmacy(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalSettingsCat_CompanionsRehabPharmacy");

        DrawModuleCard(ls, "EnableCompanions", "EnableCompanionsTooltip", ref EnableCompanions, body =>
        {
            body.SliderLabeled("CompanionArrivalChance".Translate(), ref CompanionArrivalChance, "0%", 0f, 1f, "CompanionArrivalChanceTooltip".Translate(), 0.05f, isPercent: true);
            body.SliderLabeled("VisitingHoursStart".Translate(), ref VisitingHoursStart, "0", 0f, 23f, "VisitingHoursStartTooltip".Translate(), 1f);
            body.SliderLabeled("VisitingHoursEnd".Translate(), ref VisitingHoursEnd, "0", 0f, 23f, "VisitingHoursEndTooltip".Translate(), 1f);
            body.CheckboxLabeled("EnableCompanionGriefOutburst".Translate(), ref EnableCompanionGriefOutburst, "EnableCompanionGriefOutburstTooltip".Translate());
        });

        DrawModuleCard(ls, "EnablePsychiatricContainment", "EnablePsychiatricContainmentTooltip", ref EnablePsychiatricContainment, body =>
        {
            body.SliderLabeled("CalmingShotDurationHours".Translate(), ref CalmingShotDurationHours, "0.0h", 2f, 48f, "CalmingShotDurationHoursTooltip".Translate(), 1f, unit: "h");
            body.SliderLabeled("RestraintWearRateMultiplier".Translate(), ref RestraintWearRateMultiplier, "0%", 0.25f, 3f, "RestraintWearRateMultiplierTooltip".Translate(), 0.05f, isPercent: true);
            body.CheckboxLabeled("AllowRestrainColonists".Translate(), ref AllowRestrainColonists, "AllowRestrainColonistsTooltip".Translate());
        });

        DrawModuleCard(ls, "EnableHospitalPharmacy", "EnableHospitalPharmacyTooltip", ref EnableHospitalPharmacy, body =>
        {
            body.CheckboxLabeled("AutoAdministerImmunitySerum".Translate(), ref AutoAdministerImmunitySerum, "AutoAdministerImmunitySerumTooltip".Translate());
        });
    }

    private void DrawCategory_InspectorGazetteInsurance(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalSettingsCat_InspectorGazetteInsurance");

        DrawModuleCard(ls, "EnablePhysicalInspector", "EnablePhysicalInspectorTooltip", ref EnablePhysicalInspector);

        DrawModuleCard(ls, "EnableMedicalGazette", "EnableMedicalGazetteTooltip", ref EnableMedicalGazette, body =>
        {
            body.SliderLabeled("GazetteIntervalDays".Translate(), ref GazetteIntervalDays, "0", 5f, 30f, "GazetteIntervalDaysTooltip".Translate(), 1f);
        });

        DrawModuleCard(ls, "EnableHealthInsurance", "EnableHealthInsuranceTooltip", ref EnableHealthInsurance, body =>
        {
            body.SliderLabeled("InsuranceBasicFee".Translate(), ref InsuranceBasicFee, "0", 50f, 1500f, null, 25f);
            body.SliderLabeled("InsuranceIntermediateFee".Translate(), ref InsuranceIntermediateFee, "0", 100f, 2500f, null, 25f);
            body.SliderLabeled("InsuranceExecutiveFee".Translate(), ref InsuranceExecutiveFee, "0", 200f, 4000f, null, 50f);
            body.SliderLabeled("InsurancePremiumFee".Translate(), ref InsurancePremiumFee, "0", 400f, 6000f, null, 50f);
            body.Gap(4f);
            body.SliderLabeled("InsuranceBasicCommonDiscount".Translate(), ref InsuranceBasicCommonDiscount, "0%", 0f, 0.90f, null, 0.05f, isPercent: true);
            body.SliderLabeled("InsuranceIntermediateCommonDiscount".Translate(), ref InsuranceIntermediateCommonDiscount, "0%", 0f, 0.90f, null, 0.05f, isPercent: true);
            body.SliderLabeled("InsuranceExecutiveCommonDiscount".Translate(), ref InsuranceExecutiveCommonDiscount, "0%", 0f, 0.90f, null, 0.05f, isPercent: true);
            body.SliderLabeled("InsurancePremiumCommonDiscount".Translate(), ref InsurancePremiumCommonDiscount, "0%", 0f, 0.95f, null, 0.05f, isPercent: true);
            body.Gap(4f);
            body.SliderLabeled("InsuranceSurgerySuppliesCopay".Translate(), ref InsuranceSurgerySuppliesCopay, "0%", 0.20f, 1.0f, "InsuranceSurgerySuppliesCopayTooltip".Translate(), 0.05f, isPercent: true);
        });
    }

    private void DrawCategory_EventsChaosVisuals(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalSettingsCat_EventsChaosVisuals");

        DrawModuleCard(ls, "EnableNicheEvents", "EnableNicheEventsTooltip", ref EnableNicheEvents, body =>
        {
            body.SliderLabeled("NicheEventIntervalDays".Translate(), ref NicheEventIntervalDays, "0", 1f, 20f, "NicheEventIntervalDaysTooltip".Translate(), 1f);
        });

        DrawModuleCard(ls, "EnableHospitalCharters", "EnableHospitalChartersTooltip", ref EnableHospitalCharters);

        DrawModuleCard(ls, "EnableAlliedDefense", "EnableAlliedDefenseTooltip", ref EnableAlliedDefense, body =>
        {
            body.SliderLabeled("AlliedReinforcementCooldownDays".Translate(), ref AlliedReinforcementCooldownDays, "0", 1f, 15f, "AlliedReinforcementCooldownDaysTooltip".Translate(), 1f);
        });

        DrawModuleCard(ls, "EnableMedicalAcademy", "EnableMedicalAcademyTooltip", ref EnableMedicalAcademy);
        DrawModuleCard(ls, "EnableFactionContracts", "EnableFactionContractsTooltip", ref EnableFactionContracts);

        DrawModuleCard(ls, "ChaosModeEnabled", "ChaosModeEnabledTooltip", ref ChaosModeEnabled, body =>
        {
            body.SliderLabeled("ChaosOverbookingPercent".Translate(), ref ChaosOverbookingPercent, "0%", 0f, 2f, "ChaosOverbookingPercentTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("ChaosPaymentBonus".Translate(), ref ChaosPaymentBonus, "0%", 0f, 2f, "ChaosPaymentBonusTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("ChaosGoodwillGainBonus".Translate(), ref ChaosGoodwillGainBonus, "0%", 0f, 2f, "ChaosGoodwillGainBonusTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("ChaosGoodwillLossPenalty".Translate(), ref ChaosGoodwillLossPenalty, "0%", 0f, 2f, "ChaosGoodwillLossPenaltyTooltip".Translate(), 0.1f, isPercent: true);
            body.SliderLabeled("ChaosDoctorFatiguePercent".Translate(), ref ChaosDoctorFatiguePercent, "0%", 0f, 1.5f, "ChaosDoctorFatiguePercentTooltip".Translate(), 0.1f, isPercent: true);
        });

        DrawModuleCard(ls, "EnablePanoramicVisuals", "EnablePanoramicVisualsTooltip", ref EnablePanoramicVisuals, body =>
        {
            body.CheckboxLabeled("ShowPatientBadges".Translate(), ref ShowPatientBadges, "ShowPatientBadgesTooltip".Translate());
            body.CheckboxLabeled("ShowStaffBadges".Translate(), ref ShowStaffBadges, "ShowStaffBadgesTooltip".Translate());
            body.CheckboxLabeled("ShowEmotionBubbles".Translate(), ref ShowEmotionBubbles, "ShowEmotionBubblesTooltip".Translate());
            if (ShowEmotionBubbles)
            {
                body.SliderLabeled("EmotionBubbleCooldownSeconds".Translate(), ref EmotionBubbleCooldownSeconds, "0s", 0f, 30f, "EmotionBubbleCooldownSecondsTooltip".Translate(), 1f, unit: "s");
            }
            body.CheckboxLabeled("ShowRoomQualityAlerts".Translate(), ref ShowRoomQualityAlerts, "ShowRoomQualityAlertsTooltip".Translate());
        });
    }

    public void ResetToDefaults()
    {
        ShowMessageAtArrival = false;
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

        EnablePhysicalInspector = false;
        EnableMedicalGazette = false;
        GazetteIntervalDays = 15;
        EnableHealthInsurance = false;
        InsuranceBasicFee = 300;
        InsuranceIntermediateFee = 650;
        InsuranceExecutiveFee = 1200;
        InsurancePremiumFee = 2000;
        InsuranceBasicCommonDiscount = 0.25f;
        InsuranceIntermediateCommonDiscount = 0.40f;
        InsuranceExecutiveCommonDiscount = 0.60f;
        InsurancePremiumCommonDiscount = 0.80f;
        InsuranceBasicSurgeryDiscount = 0f;
        InsuranceIntermediateSurgeryDiscount = 0.15f;
        InsuranceExecutiveSurgeryDiscount = 0.35f;
        InsurancePremiumSurgeryDiscount = 0.60f;
        InsuranceSurgerySuppliesCopay = 0.80f;
        EnableAlignmentExclusives = false;

        EnableRoyaltySuites = false;
        RoyalOfferFavorChoiceLetter = true;
        EnableSanctuaryWing = false;
        EnableHospitalFunerals = false;
        HospitalFuneralFee = 180;
        DefaultFuneralBodyDisposition = 0;
        EnableFuneralRentals = false;
        FuneralRentalIntervalDays = 10;

        GoodwillGainMultiplier = 1f;
        DeathGoodwillPenalty = 10;
        SurgeryFailGoodwillPenalty = 1;
        DiseaseSeverityMultiplier = 1f;
        WoundSeverityMultiplier = 1f;
    }

    private void EnableAllOverhaulModules()
    {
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
        EnablePhysicalInspector = true;
        EnableMedicalGazette = true;
        EnableHealthInsurance = true;
        EnableAlignmentExclusives = true;
        EnableRoyaltySuites = ModsConfig.RoyaltyActive;
        EnableSanctuaryWing = true;
        EnableHospitalFunerals = true;
        EnableFuneralRentals = true;
    }

    private void DrawCategory_DlcIntegrations(Listing_Standard ls)
    {
        DrawSectionHeader(ls, "HospitalSettingsCat_DlcIntegrations");

        string royaltyStatus = ModsConfig.RoyaltyActive ? "HospitalDlcStatusActive".Translate().ToString() : "HospitalDlcStatusMissing".Translate().ToString();
        string ideologyStatus = ModsConfig.IdeologyActive ? "HospitalDlcStatusActive".Translate().ToString() : "HospitalDlcStatusMissing".Translate().ToString();
        GUI.color = new Color(0.80f, 0.86f, 0.94f);
        ls.Label("HospitalDlcDetectedBanner".Translate(royaltyStatus, ideologyStatus));
        GUI.color = Color.white;
        ls.Gap(6f);

        DrawModuleCard(ls, "EnableRoyaltySuites", "EnableRoyaltySuitesTooltip", ref EnableRoyaltySuites, child =>
        {
            if (!ModsConfig.RoyaltyActive)
            {
                GUI.color = new Color(0.95f, 0.70f, 0.35f);
                child.Label("HospitalRoyaltyMissingNotice".Translate());
                GUI.color = Color.white;
            }
            if (!EnableRoomTiersAndWards)
            {
                GUI.color = new Color(0.95f, 0.70f, 0.35f);
                child.Label("HospitalRoyaltyNeedsRoomTiersNotice".Translate());
                GUI.color = Color.white;
            }
            child.CheckboxLabeled("RoyalOfferFavorChoiceLetter".Translate(), ref RoyalOfferFavorChoiceLetter, "RoyalOfferFavorChoiceLetterTooltip".Translate());
        });

        DrawModuleCard(ls, "EnableSanctuaryWing", "EnableSanctuaryWingTooltip", ref EnableSanctuaryWing, child =>
        {
            GUI.color = new Color(0.78f, 0.88f, 0.96f);
            child.Label(ModsConfig.IdeologyActive
                ? "HospitalSanctuaryIdeologyActiveNote".Translate()
                : "HospitalSanctuaryBaseGameNote".Translate());
            GUI.color = Color.white;
        });

        DrawModuleCard(ls, "EnableHospitalFunerals", "EnableHospitalFuneralsTooltip", ref EnableHospitalFunerals, child =>
        {
            child.SliderLabeled(
                "HospitalFuneralFee".Translate(HospitalFuneralFee),
                ref HospitalFuneralFee, "{0}", 0f, 1000f,
                "HospitalFuneralFeeTooltip".Translate(), 10f);

            FuneralBodyDisposition curDisp = (FuneralBodyDisposition)Mathf.Clamp(DefaultFuneralBodyDisposition, 0, 2);
            string dispLabel = $"HospitalFuneralDisposition_{curDisp}".Translate();
            if (child.ButtonTextLabeled("HospitalFuneralDefaultDisposition".Translate(), dispLabel))
            {
                DefaultFuneralBodyDisposition = (DefaultFuneralBodyDisposition + 1) % 3;
            }
        });

        DrawModuleCard(ls, "EnableFuneralRentals", "EnableFuneralRentalsTooltip", ref EnableFuneralRentals, child =>
        {
            child.SliderLabeled(
                "FuneralRentalIntervalDays".Translate(FuneralRentalIntervalDays),
                ref FuneralRentalIntervalDays, "{0}", 3f, 30f,
                "FuneralRentalIntervalDaysTooltip".Translate(), 1f);
        });
    }

    private static void DrawPresetRow(Listing_Standard listing, (string labelKey, string tooltipKey, Action apply)[] buttons)
    {
        const int cols = 2;
        const float gap = 8f;
        int rows = Mathf.CeilToInt(buttons.Length / (float)cols);
        for (int r = 0; r < rows; r++)
        {
            Rect row = listing.GetRect(32f);
            float btnWidth = (row.width - gap * (cols - 1)) / cols;
            for (int c = 0; c < cols; c++)
            {
                int i = r * cols + c;
                if (i >= buttons.Length) break;
                Rect btnRect = new Rect(row.x + c * (btnWidth + gap), row.y, btnWidth, row.height);
                string label = buttons[i].labelKey.Translate();
                TooltipHandler.TipRegion(btnRect, buttons[i].tooltipKey.Translate());
                if (Widgets.ButtonText(btnRect, label))
                {
                    buttons[i].apply();
                    Messages.Message("HospitalPresetApplied".Translate(label), MessageTypeDefOf.NeutralEvent, false);
                }
            }
            if (r < rows - 1) listing.Gap(4f);
        }
    }

    private void ApplyPreset_VanillaClassic() => ResetToDefaults();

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

    private void ApplyPreset_CozyHaven()
    {
        ResetToDefaults();
        EnableAllOverhaulModules();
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
        EnableAllOverhaulModules();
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
        EnableAllOverhaulModules();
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
        EnableAllOverhaulModules();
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
