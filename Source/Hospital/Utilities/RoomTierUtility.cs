using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Utilities
{
    public enum HospitalRoomTier
    {
        Basic = 0,
        Comfortable = 1,
        LuxuryVip = 2,
        RoyalSuite = 3
    }

    public enum RoomQualityBottleneck
    {
        None = 0,
        Outdoors = 1,
        NotPrivate = 2,
        Cleanliness = 3,
        Space = 4,
        Beauty = 5,
        Wealth = 6,
        RoyalFlooring = 7,
        RoyalDecor = 8,
        RoyalSecurity = 9
    }

    public struct RoomEvaluation
    {
        public bool HasRoom;
        public bool IsPrivate;
        public int BedCount;
        public float Impressiveness;
        public float Cleanliness;
        public float Space;
        public float Beauty;
        public float Wealth;
        public float Comfort;
        public HospitalRoomTier Tier;

        public bool RequiresPrivate;
        public float RequiredImpressiveness;
        public float RequiredCleanliness;
        public bool HasRoyalFlooring;
        public bool HasRoyalDecor;
        public bool HasRoyalSecurity;
        public bool MeetsTarget;
        public RoomQualityBottleneck Bottleneck;
    }

    public static class RoomTierUtility
    {
        public const float ComfortableImpressiveness = 40f;
        public const float ComfortableCleanliness = -0.5f;
        public const float LuxuryVipImpressiveness = 65f;
        public const float LuxuryVipCleanliness = -0.2f;

        public static RoomEvaluation EvaluateBedRoom(Building_Bed bed)
        {
            CompHospitalBed comp = bed?.TryGetComp<CompHospitalBed>();
            HospitalBedClass targetClass = comp != null ? comp.BedClass : HospitalBedClass.StandardWard;
            return EvaluateBedRoom(bed, targetClass);
        }

        public static RoomEvaluation EvaluateBedRoom(Building_Bed bed, HospitalBedClass targetClass)
        {
            bool isRoyalTarget = targetClass == HospitalBedClass.RoyalSuite;
            RoomEvaluation eval = new RoomEvaluation
            {
                HasRoom = false,
                IsPrivate = false,
                BedCount = 0,
                Impressiveness = 0f,
                Cleanliness = 0f,
                Space = 0f,
                Beauty = 0f,
                Wealth = 0f,
                Comfort = 0f,
                Tier = HospitalRoomTier.Basic,
                RequiresPrivate = targetClass == HospitalBedClass.PrivateRoom || targetClass == HospitalBedClass.VipSuite || isRoyalTarget,
                RequiredImpressiveness = isRoyalTarget
                    ? HospitalRoyaltyUtility.RoyalSuiteImpressiveness
                    : (targetClass == HospitalBedClass.VipSuite
                        ? LuxuryVipImpressiveness
                        : (targetClass == HospitalBedClass.PrivateRoom ? ComfortableImpressiveness : 0f)),
                RequiredCleanliness = isRoyalTarget
                    ? HospitalRoyaltyUtility.RoyalSuiteCleanliness
                    : (targetClass == HospitalBedClass.VipSuite
                        ? LuxuryVipCleanliness
                        : (targetClass == HospitalBedClass.PrivateRoom ? ComfortableCleanliness : -999f)),
                MeetsTarget = targetClass == HospitalBedClass.StandardWard,
                Bottleneck = RoomQualityBottleneck.None
            };

            if (bed == null || !bed.Spawned || bed.Map == null)
            {
                return eval;
            }

            eval.Comfort = bed.GetStatValue(StatDefOf.Comfort);
            Room room = bed.GetRoom();
            if (room == null || room.PsychologicallyOutdoors)
            {
                eval.MeetsTarget = targetClass == HospitalBedClass.StandardWard;
                eval.Bottleneck = RoomQualityBottleneck.Outdoors;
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
            eval.Space = room.GetStat(RoomStatDefOf.Space);
            eval.Beauty = room.GetStat(RoomStatDefOf.Beauty);
            eval.Wealth = room.GetStat(RoomStatDefOf.Wealth);

            bool checkRoyal = HospitalRoyaltyUtility.IsEnabled || isRoyalTarget;
            if (checkRoyal)
            {
                eval.HasRoyalFlooring = HospitalRoyaltyUtility.RoomHasRoyalFlooring(room, bed.Map);
                eval.HasRoyalDecor = HospitalRoyaltyUtility.RoomHasRoyalDecor(room);
                eval.HasRoyalSecurity = HospitalRoyaltyUtility.HasSecurityCoverage(bed.Map);
            }

            if (checkRoyal && eval.IsPrivate
                && eval.Impressiveness >= HospitalRoyaltyUtility.RoyalSuiteImpressiveness
                && eval.Cleanliness >= HospitalRoyaltyUtility.RoyalSuiteCleanliness
                && eval.HasRoyalFlooring
                && eval.HasRoyalDecor)
            {
                eval.Tier = HospitalRoomTier.RoyalSuite;
            }
            else if (eval.IsPrivate && eval.Impressiveness >= LuxuryVipImpressiveness && eval.Cleanliness >= LuxuryVipCleanliness)
            {
                eval.Tier = HospitalRoomTier.LuxuryVip;
            }
            else if (eval.Impressiveness >= ComfortableImpressiveness && eval.Cleanliness >= ComfortableCleanliness)
            {
                eval.Tier = HospitalRoomTier.Comfortable;
            }
            else
            {
                eval.Tier = HospitalRoomTier.Basic;
            }

            bool privacyOk = !eval.RequiresPrivate || eval.IsPrivate;
            bool cleanOk = eval.Cleanliness >= eval.RequiredCleanliness;
            bool impOk = eval.Impressiveness >= eval.RequiredImpressiveness;
            bool royalExtrasOk = !isRoyalTarget || (eval.HasRoyalFlooring && eval.HasRoyalDecor && eval.HasRoyalSecurity);
            eval.MeetsTarget = privacyOk && cleanOk && impOk && royalExtrasOk;

            if (!eval.MeetsTarget)
            {
                if (isRoyalTarget && privacyOk && cleanOk && impOk)
                {
                    if (!eval.HasRoyalFlooring) eval.Bottleneck = RoomQualityBottleneck.RoyalFlooring;
                    else if (!eval.HasRoyalDecor) eval.Bottleneck = RoomQualityBottleneck.RoyalDecor;
                    else if (!eval.HasRoyalSecurity) eval.Bottleneck = RoomQualityBottleneck.RoyalSecurity;
                    else eval.Bottleneck = RoomQualityBottleneck.None;
                }
                else
                {
                    eval.Bottleneck = DiagnoseBottleneck(eval, privacyOk, cleanOk);
                }
            }
            else if (eval.Tier != HospitalRoomTier.LuxuryVip && eval.Tier != HospitalRoomTier.RoyalSuite)
            {
                // Even if meeting StandardWard, identify the next upgrade bottleneck for tips
                eval.Bottleneck = DiagnoseUpgradeBottleneck(eval);
            }

            return eval;
        }

        private static RoomQualityBottleneck DiagnoseBottleneck(RoomEvaluation eval, bool privacyOk, bool cleanOk)
        {
            if (!eval.HasRoom) return RoomQualityBottleneck.Outdoors;
            if (!privacyOk) return RoomQualityBottleneck.NotPrivate;
            if (!cleanOk) return RoomQualityBottleneck.Cleanliness;
            return DiagnoseImpressivenessBottleneck(eval);
        }

        private static RoomQualityBottleneck DiagnoseUpgradeBottleneck(RoomEvaluation eval)
        {
            if (!eval.HasRoom) return RoomQualityBottleneck.Outdoors;
            if (eval.Cleanliness < LuxuryVipCleanliness) return RoomQualityBottleneck.Cleanliness;
            if (eval.Impressiveness < LuxuryVipImpressiveness) return DiagnoseImpressivenessBottleneck(eval);
            if (!eval.IsPrivate) return RoomQualityBottleneck.NotPrivate;
            return RoomQualityBottleneck.None;
        }

        /// <summary>
        /// Compares normalized sub-stats (Space, Beauty, Wealth, Cleanliness) to identify the weakest contributor
        /// dragging down room Impressiveness.
        /// </summary>
        private static RoomQualityBottleneck DiagnoseImpressivenessBottleneck(RoomEvaluation eval)
        {
            // Normalize each stat against comfortable/luxury target baselines
            float spaceScore = eval.Space / 35f;          // ~35 = decent private suite space
            float beautyScore = (eval.Beauty + 2f) / 4f;  // ~2.0 = pleasing beauty
            float wealthScore = eval.Wealth / 2000f;      // ~2000 = good suite wealth
            float cleanScore = (eval.Cleanliness + 1f) / 1.2f;

            float min = spaceScore;
            RoomQualityBottleneck weakest = RoomQualityBottleneck.Space;

            if (beautyScore < min)
            {
                min = beautyScore;
                weakest = RoomQualityBottleneck.Beauty;
            }
            if (wealthScore < min)
            {
                min = wealthScore;
                weakest = RoomQualityBottleneck.Wealth;
            }
            if (cleanScore < min && eval.Cleanliness < 0f)
            {
                weakest = RoomQualityBottleneck.Cleanliness;
            }
            return weakest;
        }

        public static string GetBottleneckLabel(RoomQualityBottleneck bottleneck)
        {
            return $"HospitalRoomBottleneck_{bottleneck}".Translate();
        }

        public static string GetBottleneckTip(RoomQualityBottleneck bottleneck)
        {
            return $"HospitalRoomBottleneckTip_{bottleneck}".Translate();
        }

        public static string BuildChecklistSummary(RoomEvaluation eval, HospitalBedClass targetClass)
        {
            StringBuilder sb = new StringBuilder();
            bool isRoyalTarget = targetClass == HospitalBedClass.RoyalSuite;
            bool hasTarget = targetClass == HospitalBedClass.PrivateRoom || targetClass == HospitalBedClass.VipSuite || isRoyalTarget;

            string enclosedMark = eval.HasRoom ? "✓" : "✗";
            sb.Append(enclosedMark).Append(" ").Append("HospitalRoomCheckEnclosed".Translate());

            if (hasTarget)
            {
                string privMark = eval.IsPrivate ? "✓" : "✗";
                string impMark = eval.Impressiveness >= eval.RequiredImpressiveness ? "✓" : "✗";
                string cleanMark = eval.Cleanliness >= eval.RequiredCleanliness ? "✓" : "✗";

                sb.Append("  ").Append(privMark).Append(" ").Append("HospitalRoomCheckPrivate".Translate());
                sb.AppendLine();
                sb.Append(impMark).Append(" ")
                  .Append("HospitalRoomCheckImpressiveness".Translate(eval.Impressiveness.ToString("0"), eval.RequiredImpressiveness.ToString("0")));
                sb.Append("  ").Append(cleanMark).Append(" ")
                  .Append("HospitalRoomCheckCleanliness".Translate(eval.Cleanliness.ToString("0.0"), eval.RequiredCleanliness.ToString("0.0")));

                if (isRoyalTarget)
                {
                    sb.AppendLine();
                    sb.Append(eval.HasRoyalFlooring ? "✓ " : "✗ ").Append("HospitalRoomCheckRoyalFloor".Translate());
                    sb.Append("  ").Append(eval.HasRoyalDecor ? "✓ " : "✗ ").Append("HospitalRoomCheckRoyalDecor".Translate());
                    sb.Append("  ").Append(eval.HasRoyalSecurity ? "✓ " : "✗ ").Append("HospitalRoomCheckRoyalSecurity".Translate());
                }

                if (!eval.MeetsTarget && eval.Bottleneck != RoomQualityBottleneck.None)
                {
                    sb.AppendLine();
                    sb.Append(GetBottleneckTip(eval.Bottleneck));
                }
            }
            else if (eval.HasRoom)
            {
                sb.Append("  |  ")
                  .Append("HospitalRoomCheckImpressivenessSimple".Translate(eval.Impressiveness.ToString("0"), eval.Cleanliness.ToString("0.0")));
            }

            return sb.ToString();
        }

        public static float GetRoomSilverMultiplier(PatientData data)
        {
            if (!HospitalMod.Settings.EnableRoomTiersAndWards || data == null) return 1f;

            if (data.IsRoyal && HospitalRoyaltyUtility.IsEnabled)
            {
                bool hasSec = HospitalRoyaltyUtility.HasSecurityCoverage(Find.CurrentMap);
                return HospitalRoyaltyUtility.GetRoyalSilverMultiplier(data, hasSec);
            }

            if (data.IsVip)
            {
                if (data.LastRoomTier == HospitalRoomTier.RoyalSuite || data.LastRoomTier == HospitalRoomTier.LuxuryVip || data.LastBedClass == HospitalBedClass.VipSuite || data.LastBedClass == HospitalBedClass.RoyalSuite)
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
                case HospitalRoomTier.RoyalSuite: return 1.30f;
                case HospitalRoomTier.LuxuryVip: return 1.20f;
                case HospitalRoomTier.Comfortable: return 1.08f;
                default: return 1f;
            }
        }

        public static float GetRoomRatingDelta(PatientData data)
        {
            if (!HospitalMod.Settings.EnableRoomTiersAndWards || data == null) return 0f;

            if (data.IsRoyal && HospitalRoyaltyUtility.IsEnabled)
            {
                bool hasSec = HospitalRoyaltyUtility.HasSecurityCoverage(Find.CurrentMap);
                return HospitalRoyaltyUtility.GetRoyalRatingDelta(data, hasSec);
            }

            if (data.IsVip)
            {
                if (data.LastRoomTier == HospitalRoomTier.RoyalSuite || data.LastRoomTier == HospitalRoomTier.LuxuryVip)
                {
                    return 0.15f;
                }
                if (data.LastRoomTier == HospitalRoomTier.Comfortable || data.LastBedClass == HospitalBedClass.VipSuite || data.LastBedClass == HospitalBedClass.RoyalSuite)
                {
                    return 0.05f;
                }
                return -0.25f; // VIP unhappy in basic ward
            }

            switch (data.LastRoomTier)
            {
                case HospitalRoomTier.RoyalSuite: return 0.12f;
                case HospitalRoomTier.LuxuryVip: return 0.08f;
                case HospitalRoomTier.Comfortable: return 0.03f;
                default: return 0f;
            }
        }

        public static string GetRoomTierLabel(HospitalRoomTier tier)
        {
            switch (tier)
            {
                case HospitalRoomTier.RoyalSuite: return "HospitalRoomTier_RoyalSuite".Translate();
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
                case HospitalBedClass.RoyalSuite: return "HospitalBedClass_Royal".Translate();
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
