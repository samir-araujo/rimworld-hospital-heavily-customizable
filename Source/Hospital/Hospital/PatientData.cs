using Hospital.Utilities;
using Verse;

namespace Hospital;

public enum PatientType
{
    Test = 0,
    Wounds = 1,
    Disease = 2,
    Surgery = 3,
    Rehab = 4
}

public enum PatientStage
{
    Arriving = 0,
    WaitingRoom = 1,
    CriticalIcu = 2,
    Surgery = 3,
    Recovery = 4,
    ReadyForDischarge = 5,
    Restrained = 6
}

public enum RestraintState
{
    None = 0,
    LooseOutburst = 1,
    RestrainedAgitated = 2,
    Sedated = 3
}

public class PatientData : IExposable
{
    public PatientData(int arrivedAtTick, float initialMarketValue, float initialMood, PatientType type)
    {
        this.ArrivedAtTick = arrivedAtTick;
        this.InitialMarketValue = initialMarketValue;
        Type = type;
        InitialMood = initialMood;
        Stage = PatientStage.Arriving;
    }

    public PatientData()
    {
    }

    public int ArrivedAtTick;
    public float InitialMarketValue;
    public float InitialMood;
    public PatientType Type;
    public float Bill;
    public float SurgeryBill;
    public int SurgeriesCompleted;
    public string Cure;
    public string Diagnosis;
    public RecipeDef CureRecipe;
    public bool Dismissed;
    public bool HasPendingSurgeryBill;
    public int MissingSurgeryIngredientsSinceTick = -1;
    public bool FromMassCasualty;
    public bool IsVip;
    public bool IsCharityPatient;
    public int RehabStayEndTick;
    public HospitalBedClass LastBedClass = HospitalBedClass.StandardWard;
    public HospitalRoomTier LastRoomTier = HospitalRoomTier.Basic;

    // Phase 2: Clinical Staging, Reception, Vending, VIP Room Service & Corridor Beauty
    public PatientStage Stage = PatientStage.Arriving;
    public bool CheckedInAtReception;
    public int ReceptionWaitStartTick = -1;
    public float ReceptionConfidenceBonus;
    public int LastVendingPurchaseTick = -99999;
    public int LastVipRoomServiceTick = -99999;
    public float ObservedCorridorBeautySum;
    public int ObservedCorridorBeautySamples;

    // Phase 3: Wheelchairs, Psychiatric Containment & Restraints
    public RestraintState RestraintState = RestraintState.None;
    public float RestraintIntegrity = 1f;
    public bool NeedsRestraintBed;
    public int LastWheelchairTransferTick = -99999;
    public int LastOutburstTick = -99999;

    // Phase 4: Clandestine Conditioning & Emergency Bed Overflow
    public float ConditioningProgress; // 0..1
    public bool IsConditioned;
    public bool DesignatedForConditioning;
    public bool AllowEmergencyBed;

    // Phase 5: DLC Integrations (Royalty Suites, Sanctuary & Funerals)
    public bool IsRoyal;
    public string RoyalTitleDefName = "";
    public int RoyalSeniority;
    public Pawn PrimaryDoctor;
    public int LastSanctuaryVisitTick = -99999;

    public float AverageObservedCorridorBeauty =>
        ObservedCorridorBeautySamples > 0 ? ObservedCorridorBeautySum / ObservedCorridorBeautySamples : 0f;

    public void ExposeData()
    {
        Scribe_Values.Look(ref ArrivedAtTick, "ArrivedAtTick");
        Scribe_Values.Look(ref InitialMarketValue, "InitialMarketValue");
        Scribe_Values.Look(ref InitialMood, "InitialMood");
        Scribe_Values.Look(ref Type, "Type", PatientType.Wounds);
        Scribe_Values.Look(ref Bill, "Bill");
        Scribe_Values.Look(ref SurgeryBill, "SurgeryBill", 0f);
        Scribe_Values.Look(ref SurgeriesCompleted, "SurgeriesCompleted", 0);
        Scribe_Values.Look(ref Cure, "Cure");
        Scribe_Values.Look(ref Diagnosis, "Diagnosis");
        Scribe_Values.Look(ref Dismissed, "Dismissed");
        Scribe_Values.Look(ref HasPendingSurgeryBill, "HasPendingSurgeryBill");
        Scribe_Values.Look(ref MissingSurgeryIngredientsSinceTick, "MissingSurgeryIngredientsSinceTick", -1);
        Scribe_Values.Look(ref FromMassCasualty, "FromMassCasualty", false);
        Scribe_Values.Look(ref IsVip, "IsVip", false);
        Scribe_Values.Look(ref IsCharityPatient, "IsCharityPatient", false);
        Scribe_Values.Look(ref RehabStayEndTick, "RehabStayEndTick", 0);
        Scribe_Values.Look(ref LastBedClass, "LastBedClass", HospitalBedClass.StandardWard);
        Scribe_Values.Look(ref LastRoomTier, "LastRoomTier", HospitalRoomTier.Basic);
        Scribe_Values.Look(ref Stage, "Stage", PatientStage.Recovery);
        Scribe_Values.Look(ref CheckedInAtReception, "CheckedInAtReception", true);
        Scribe_Values.Look(ref ReceptionWaitStartTick, "ReceptionWaitStartTick", -1);
        Scribe_Values.Look(ref ReceptionConfidenceBonus, "ReceptionConfidenceBonus", 0f);
        Scribe_Values.Look(ref LastVendingPurchaseTick, "LastVendingPurchaseTick", -99999);
        Scribe_Values.Look(ref LastVipRoomServiceTick, "LastVipRoomServiceTick", -99999);
        Scribe_Values.Look(ref ObservedCorridorBeautySum, "ObservedCorridorBeautySum", 0f);
        Scribe_Values.Look(ref ObservedCorridorBeautySamples, "ObservedCorridorBeautySamples", 0);
        Scribe_Values.Look(ref RestraintState, "RestraintState", RestraintState.None);
        Scribe_Values.Look(ref RestraintIntegrity, "RestraintIntegrity", 1f);
        Scribe_Values.Look(ref NeedsRestraintBed, "NeedsRestraintBed", false);
        Scribe_Values.Look(ref LastWheelchairTransferTick, "LastWheelchairTransferTick", -99999);
        Scribe_Values.Look(ref LastOutburstTick, "LastOutburstTick", -99999);
        Scribe_Values.Look(ref ConditioningProgress, "ConditioningProgress", 0f);
        Scribe_Values.Look(ref IsConditioned, "IsConditioned", false);
        Scribe_Values.Look(ref DesignatedForConditioning, "DesignatedForConditioning", false);
        Scribe_Values.Look(ref AllowEmergencyBed, "AllowEmergencyBed", false);
        Scribe_Values.Look(ref IsRoyal, "IsRoyal", false);
        Scribe_Values.Look(ref RoyalTitleDefName, "RoyalTitleDefName", "");
        Scribe_Values.Look(ref RoyalSeniority, "RoyalSeniority", 0);
        Scribe_References.Look(ref PrimaryDoctor, "PrimaryDoctor");
        Scribe_Values.Look(ref LastSanctuaryVisitTick, "LastSanctuaryVisitTick", -99999);
        Scribe_Defs.Look(ref CureRecipe, "CureRecipe");
    }
}