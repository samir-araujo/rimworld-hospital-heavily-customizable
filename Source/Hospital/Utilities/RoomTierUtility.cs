using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Utilities
{
    public enum HospitalRoomTier
    {
        Basic = 0,
        Comfortable = 1,
        LuxuryVip = 2
    }

    public struct RoomEvaluation
    {
        public bool HasRoom;
        public bool IsPrivate;
        public int BedCount;
        public float Impressiveness;
        public float Cleanliness;
        public float Comfort;
        public HospitalRoomTier Tier;
    }

    public static class RoomTierUtility
    {
        public static RoomEvaluation EvaluateBedRoom(Building_Bed bed)
        {
            RoomEvaluation eval = new RoomEvaluation
            {
                HasRoom = false,
                IsPrivate = false,
                BedCount = 0,
                Impressiveness = 0f,
                Cleanliness = 0f,
                Comfort = 0f,
                Tier = HospitalRoomTier.Basic
            };

            if (bed == null || !bed.Spawned || bed.Map == null)
            {
                return eval;
            }

            eval.Comfort = bed.GetStatValue(StatDefOf.Comfort);
            Room room = bed.GetRoom();
            if (room == null || room.PsychologicallyOutdoors)
            {
                return eval;
            }

            eval.HasRoom = true;
            int humanBeds = 0;
            foreach (Building_Bed other in room.ContainedBeds)
            {
                if (other != null && other.def?.building != null && other.def.building.bed_humanlike)
                {
                    humanBeds++;
                }
            }

            eval.BedCount = humanBeds;
            eval.IsPrivate = humanBeds <= 1;
            eval.Impressiveness = room.GetStat(RoomStatDefOf.Impressiveness);
            eval.Cleanliness = room.GetStat(RoomStatDefOf.Cleanliness);

            if (eval.IsPrivate && eval.Impressiveness >= 65f && eval.Cleanliness >= -0.2f)
            {
                eval.Tier = HospitalRoomTier.LuxuryVip;
            }
            else if (eval.Impressiveness >= 40f && eval.Cleanliness >= -0.5f)
            {
                eval.Tier = HospitalRoomTier.Comfortable;
            }
            else
            {
                eval.Tier = HospitalRoomTier.Basic;
            }

            return eval;
        }

        public static float GetRoomSilverMultiplier(PatientData data)
        {
            if (!HospitalMod.Settings.EnableRoomTiersAndWards || data == null) return 1f;

            if (data.IsVip)
            {
                if (data.LastRoomTier == HospitalRoomTier.LuxuryVip || data.LastBedClass == HospitalBedClass.VipSuite)
                {
                    return 1.75f;
                }
                if (data.LastRoomTier == HospitalRoomTier.Comfortable || data.LastBedClass == HospitalBedClass.PrivateRoom)
                {
                    return 1.15f;
                }
                return 0.75f; // VIP placed in a basic shared ward
            }

            switch (data.LastRoomTier)
            {
                case HospitalRoomTier.LuxuryVip: return 1.20f;
                case HospitalRoomTier.Comfortable: return 1.08f;
                default: return 1f;
            }
        }

        public static float GetRoomRatingDelta(PatientData data)
        {
            if (!HospitalMod.Settings.EnableRoomTiersAndWards || data == null) return 0f;

            if (data.IsVip)
            {
                if (data.LastRoomTier == HospitalRoomTier.LuxuryVip)
                {
                    return 0.15f;
                }
                if (data.LastRoomTier == HospitalRoomTier.Comfortable || data.LastBedClass == HospitalBedClass.VipSuite)
                {
                    return 0.05f;
                }
                return -0.25f; // VIP unhappy in basic ward
            }

            switch (data.LastRoomTier)
            {
                case HospitalRoomTier.LuxuryVip: return 0.08f;
                case HospitalRoomTier.Comfortable: return 0.03f;
                default: return 0f;
            }
        }

        public static string GetRoomTierLabel(HospitalRoomTier tier)
        {
            switch (tier)
            {
                case HospitalRoomTier.LuxuryVip: return "HospitalRoomTier_LuxuryVip".Translate();
                case HospitalRoomTier.Comfortable: return "HospitalRoomTier_Comfortable".Translate();
                default: return "HospitalRoomTier_Basic".Translate();
            }
        }

        public static string GetBedClassLabel(HospitalBedClass bedClass)
        {
            switch (bedClass)
            {
                case HospitalBedClass.PrivateRoom: return "HospitalBedClass_Private".Translate();
                case HospitalBedClass.VipSuite: return "HospitalBedClass_Vip".Translate();
                default: return "HospitalBedClass_Standard".Translate();
            }
        }

        public static string GetWardTypeLabel(HospitalWardType ward)
        {
            switch (ward)
            {
                case HospitalWardType.IcuQuarantine: return "HospitalWard_Icu".Translate();
                case HospitalWardType.PsychiatricRehab: return "HospitalWard_Rehab".Translate();
                default: return "HospitalWard_General".Translate();
            }
        }
    }
}
