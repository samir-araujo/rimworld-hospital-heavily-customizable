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

public class PatientData : IExposable
{
    public PatientData(int arrivedAtTick, float initialMarketValue, float initialMood, PatientType type)
    {
        this.ArrivedAtTick = arrivedAtTick;
        this.InitialMarketValue = initialMarketValue;
        Type = type;
        InitialMood = initialMood;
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
        Scribe_Defs.Look(ref CureRecipe, "CureRecipe");
    }
}