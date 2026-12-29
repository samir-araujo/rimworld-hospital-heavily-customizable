using UnityEngine;
using Verse;

namespace Hospital.Utilities
{
    [StaticConstructorOnStartup]
    public static class HospitalTextures
    {
        public static readonly Texture2D ToggleVisuals = ContentFinder<Texture2D>.Get("UI/Hospital/ToggleVisuals", false);
        public static readonly Texture2D ToggleRoomOverlay = ContentFinder<Texture2D>.Get("UI/Hospital/ToggleRoomOverlay", false);
        public static readonly Texture2D AlertRoomWarning = ContentFinder<Texture2D>.Get("UI/Hospital/Alert_RoomWarning", false);

        // Vending Machine Status Icons
        public static readonly Texture2D VendingEmpty = ContentFinder<Texture2D>.Get("UI/Hospital/Vending_Empty", false);
        public static readonly Texture2D VendingCashFull = ContentFinder<Texture2D>.Get("UI/Hospital/Vending_CashFull", false);
        public static readonly Texture2D VendingEmptyAndCashFull = ContentFinder<Texture2D>.Get("UI/Hospital/Vending_EmptyAndCashFull", false);

        // Patient Badges
        public static readonly Texture2D PatientWounds = ContentFinder<Texture2D>.Get("UI/Hospital/Badges/Patient_Wounds", false);
        public static readonly Texture2D PatientDisease = ContentFinder<Texture2D>.Get("UI/Hospital/Badges/Patient_Disease", false);
        public static readonly Texture2D PatientSurgery = ContentFinder<Texture2D>.Get("UI/Hospital/Badges/Patient_Surgery", false);
        public static readonly Texture2D PatientRehab = ContentFinder<Texture2D>.Get("UI/Hospital/Badges/Patient_Rehab", false);
        public static readonly Texture2D PatientVip = ContentFinder<Texture2D>.Get("UI/Hospital/Badges/Patient_Vip", false);
        public static readonly Texture2D PatientRoyal = ContentFinder<Texture2D>.Get("UI/Hospital/Badges/Patient_Royal", false);
        public static readonly Texture2D PatientCharity = ContentFinder<Texture2D>.Get("UI/Hospital/Badges/Patient_Charity", false);
        public static readonly Texture2D StageRing = ContentFinder<Texture2D>.Get("UI/Hospital/Badges/StageRing", false);

        // Staff Role Badges
        public static readonly Texture2D StaffDoctor = ContentFinder<Texture2D>.Get("UI/Hospital/Staff/Staff_Doctor", false);
        public static readonly Texture2D StaffNurse = ContentFinder<Texture2D>.Get("UI/Hospital/Staff/Staff_Nurse", false);
        public static readonly Texture2D StaffReceptionist = ContentFinder<Texture2D>.Get("UI/Hospital/Staff/Staff_Receptionist", false);
        public static readonly Texture2D StaffJanitor = ContentFinder<Texture2D>.Get("UI/Hospital/Staff/Staff_Janitor", false);
        public static readonly Texture2D StaffSecurity = ContentFinder<Texture2D>.Get("UI/Hospital/Staff/Staff_Security", false);
        public static readonly Texture2D StaffInspector = ContentFinder<Texture2D>.Get("UI/Hospital/Staff/Staff_Inspector", false);
        public static readonly Texture2D InspectorSuspicious = ContentFinder<Texture2D>.Get("UI/Hospital/Staff/Inspector_Suspicious", false);

        // Phase 4: Gazette, Restricted Access & Tiered Insurance Badges
        public static readonly Texture2D GazetteIcon = ContentFinder<Texture2D>.Get("UI/Hospital/GazetteIcon", false);
        public static readonly Texture2D RestrictedAccess = ContentFinder<Texture2D>.Get("UI/Hospital/RestrictedAccess", false);
        public static readonly Texture2D InsuranceBasic = ContentFinder<Texture2D>.Get("UI/Hospital/Insurance_Basic", false);
        public static readonly Texture2D InsuranceIntermediate = ContentFinder<Texture2D>.Get("UI/Hospital/Insurance_Intermediate", false);
        public static readonly Texture2D InsuranceExecutive = ContentFinder<Texture2D>.Get("UI/Hospital/Insurance_Executive", false);
        public static readonly Texture2D InsurancePremium = ContentFinder<Texture2D>.Get("UI/Hospital/Insurance_Premium", false);

        public static Texture2D GetInsuranceBadge(InsuranceTier tier)
        {
            switch (tier)
            {
                case InsuranceTier.Basic: return InsuranceBasic;
                case InsuranceTier.Intermediate: return InsuranceIntermediate;
                case InsuranceTier.Executive: return InsuranceExecutive;
                case InsuranceTier.Premium: return InsurancePremium;
                default: return InsuranceBasic;
            }
        }

        // Emotion / Satisfaction Bubbles
        public static readonly Texture2D BubbleHappy = ContentFinder<Texture2D>.Get("UI/Hospital/Bubbles/Bubble_Happy", false);
        public static readonly Texture2D BubbleWaiting = ContentFinder<Texture2D>.Get("UI/Hospital/Bubbles/Bubble_Waiting", false);
        public static readonly Texture2D BubbleBeauty = ContentFinder<Texture2D>.Get("UI/Hospital/Bubbles/Bubble_Beauty", false);
        public static readonly Texture2D BubbleDirty = ContentFinder<Texture2D>.Get("UI/Hospital/Bubbles/Bubble_Dirty", false);
        public static readonly Texture2D BubbleSilver = ContentFinder<Texture2D>.Get("UI/Hospital/Bubbles/Bubble_Silver", false);
        public static readonly Texture2D BubbleCharity = ContentFinder<Texture2D>.Get("UI/Hospital/Bubbles/Bubble_Charity", false);
        public static readonly Texture2D BubbleSanctuary = ContentFinder<Texture2D>.Get("UI/Hospital/Bubbles/Bubble_Sanctuary", false);
        public static readonly Texture2D BubbleFuneral = ContentFinder<Texture2D>.Get("UI/Hospital/Bubbles/Bubble_Funeral", false);

        public static Texture2D GetPatientBadge(PatientData data)
        {
            if (data == null) return PatientWounds;
            if (data.IsRoyal) return PatientRoyal ?? PatientVip;
            if (data.IsVip) return PatientVip;
            switch (data.Type)
            {
                case PatientType.Disease: return PatientDisease;
                case PatientType.Surgery: return PatientSurgery;
                case PatientType.Rehab: return PatientRehab;
                default: return PatientWounds;
            }
        }

        public static Texture2D GetBubbleTexture(HospitalBubbleType type)
        {
            switch (type)
            {
                case HospitalBubbleType.Happy: return BubbleHappy;
                case HospitalBubbleType.Waiting: return BubbleWaiting;
                case HospitalBubbleType.Beauty: return BubbleBeauty;
                case HospitalBubbleType.Dirty: return BubbleDirty;
                case HospitalBubbleType.Silver: return BubbleSilver;
                case HospitalBubbleType.Charity: return BubbleCharity;
                case HospitalBubbleType.Sanctuary: return BubbleSanctuary ?? BubbleHappy;
                case HospitalBubbleType.Funeral: return BubbleFuneral ?? BubbleHappy;
                default: return BubbleHappy;
            }
        }
    }
}
