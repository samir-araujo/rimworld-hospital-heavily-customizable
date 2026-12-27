using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum HospitalStaffRole
    {
        None = 0,
        Doctor = 1,
        Nurse = 2,
        Receptionist = 3,
        Janitor = 4,
        Security = 5
    }

    public enum StaffDutyMode
    {
        InheritGlobal = 0,
        Flexible = 1,
        Strict = 2
    }

    public class PawnStaffSchedule : IExposable
    {
        public List<HospitalStaffRole> Hours = new List<HospitalStaffRole>(24);
        public StaffDutyMode DutyMode = StaffDutyMode.InheritGlobal;

        public PawnStaffSchedule()
        {
            Ensure24Hours();
        }

        public void Ensure24Hours()
        {
            Hours ??= new List<HospitalStaffRole>(24);
            while (Hours.Count < 24) Hours.Add(HospitalStaffRole.None);
            if (Hours.Count > 24) Hours.RemoveRange(24, Hours.Count - 24);
        }

        public bool HasAnyAssignedHour()
        {
            Ensure24Hours();
            for (int i = 0; i < 24; i++)
            {
                if (Hours[i] != HospitalStaffRole.None) return true;
            }
            return false;
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref Hours, "hours", LookMode.Value);
            Scribe_Values.Look(ref DutyMode, "dutyMode", StaffDutyMode.InheritGlobal);
            Ensure24Hours();
        }
    }

    public class HospitalStaffSchedule : IExposable
    {
        public Dictionary<Pawn, PawnStaffSchedule> Schedules = new Dictionary<Pawn, PawnStaffSchedule>();
        public bool GlobalStrictDutyMode = false;

        private List<Pawn> _keysWorking;
        private List<PawnStaffSchedule> _valuesWorking;

        public static bool IsEnabled => HospitalMod.Settings.EnableStaffSchedule;

        public void ExposeData()
        {
            Schedules ??= new Dictionary<Pawn, PawnStaffSchedule>();
            Scribe_Values.Look(ref GlobalStrictDutyMode, "globalStrictDutyMode", false);
            Scribe_Collections.Look(ref Schedules, "schedules", LookMode.Reference, LookMode.Deep,
                ref _keysWorking, ref _valuesWorking, logNullErrors: false);
            Schedules ??= new Dictionary<Pawn, PawnStaffSchedule>();
        }

        public PawnStaffSchedule GetOrCreate(Pawn pawn)
        {
            if (pawn == null) return null;
            if (!Schedules.TryGetValue(pawn, out PawnStaffSchedule sched) || sched == null)
            {
                sched = new PawnStaffSchedule();
                Schedules[pawn] = sched;
            }
            sched.Ensure24Hours();
            return sched;
        }

        public HospitalStaffRole GetRoleAtHour(Pawn pawn, int hour)
        {
            if (pawn == null || hour < 0 || hour >= 24) return HospitalStaffRole.None;
            if (Schedules == null || !Schedules.TryGetValue(pawn, out PawnStaffSchedule sched) || sched == null)
            {
                return HospitalStaffRole.None;
            }
            sched.Ensure24Hours();
            return sched.Hours[hour];
        }

        public HospitalStaffRole GetCurrentRole(Pawn pawn, Map map)
        {
            if (!IsEnabled || pawn == null || map == null) return HospitalStaffRole.None;
            int hour = GenLocalDate.HourOfDay(map);
            return GetRoleAtHour(pawn, hour);
        }

        public void SetRoleAtHour(Pawn pawn, int hour, HospitalStaffRole role)
        {
            if (pawn == null || hour < 0 || hour >= 24) return;
            PawnStaffSchedule sched = GetOrCreate(pawn);
            sched.Hours[hour] = role;
        }

        public void FillRange(Pawn pawn, int startHour, int endHourExclusive, HospitalStaffRole role)
        {
            if (pawn == null) return;
            PawnStaffSchedule sched = GetOrCreate(pawn);
            for (int h = 0; h < 24; h++)
            {
                bool inRange = startHour < endHourExclusive
                    ? (h >= startHour && h < endHourExclusive)
                    : (h >= startHour || h < endHourExclusive);
                if (inRange)
                {
                    sched.Hours[h] = role;
                }
            }
        }

        public void ClearPawn(Pawn pawn)
        {
            if (pawn == null) return;
            if (Schedules.TryGetValue(pawn, out PawnStaffSchedule sched) && sched != null)
            {
                sched.Ensure24Hours();
                for (int i = 0; i < 24; i++) sched.Hours[i] = HospitalStaffRole.None;
            }
        }

        public StaffDutyMode GetDutyModeSetting(Pawn pawn)
        {
            if (pawn == null || Schedules == null || !Schedules.TryGetValue(pawn, out PawnStaffSchedule sched) || sched == null)
            {
                return StaffDutyMode.InheritGlobal;
            }
            return sched.DutyMode;
        }

        public void SetDutyModeSetting(Pawn pawn, StaffDutyMode mode)
        {
            if (pawn == null) return;
            PawnStaffSchedule sched = GetOrCreate(pawn);
            sched.DutyMode = mode;
        }

        public bool IsStrictModeFor(Pawn pawn)
        {
            if (!IsEnabled || pawn == null) return false;
            StaffDutyMode mode = GetDutyModeSetting(pawn);
            if (mode == StaffDutyMode.Strict) return true;
            if (mode == StaffDutyMode.Flexible) return false;
            return GlobalStrictDutyMode;
        }

        public int CountActiveStaffOnRole(HospitalStaffRole role, Map map)
        {
            if (!IsEnabled || map == null || role == HospitalStaffRole.None) return 0;
            int hour = GenLocalDate.HourOfDay(map);
            int count = 0;
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn c = colonists[i];
                if (c == null || c.Dead || c.Downed) continue;
                if (GetRoleAtHour(c, hour) == role) count++;
            }
            return count;
        }

        public bool HasAnyStaffOnRole(HospitalStaffRole role, Map map)
        {
            return CountActiveStaffOnRole(role, map) > 0;
        }

        /// <summary>
        /// Zero-obligation helper: returns true if the pawn is allowed to perform a role's hospital job.
        /// If at least one colonist is currently scheduled on that role, prioritizes scheduled staff;
        /// if nobody is scheduled on that role, falls back to allowing any capable colonist.
        /// </summary>
        public bool ShouldPawnPerformRoleJob(Pawn pawn, Map map, HospitalStaffRole requiredRole, HospitalStaffRole secondaryRole = HospitalStaffRole.None)
        {
            if (pawn == null || map == null) return false;
            if (!IsEnabled) return true;

            HospitalStaffRole myRole = GetCurrentRole(pawn, map);
            if (myRole == requiredRole || (secondaryRole != HospitalStaffRole.None && myRole == secondaryRole))
            {
                return true;
            }

            // If I'm on a strict shift for ANOTHER role, don't steal this role's job
            if (myRole != HospitalStaffRole.None && IsStrictModeFor(pawn))
            {
                return false;
            }

            // If someone is actively scheduled for this role, let them handle it first
            if (HasAnyStaffOnRole(requiredRole, map))
            {
                return false;
            }

            return true;
        }

        public void CleanupInvalidPawns(Map map)
        {
            if (Schedules == null || Schedules.Count == 0) return;
            List<Pawn> toRemove = null;
            foreach (var pair in Schedules)
            {
                Pawn p = pair.Key;
                if (p == null || p.Destroyed || p.Dead || p.Faction != Faction.OfPlayer)
                {
                    toRemove ??= new List<Pawn>();
                    toRemove.Add(p);
                }
            }
            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    Schedules.Remove(toRemove[i]);
                }
            }
        }

        public static string GetRoleLabel(HospitalStaffRole role)
        {
            return $"HospitalStaffRole_{role}".Translate();
        }

        public static string GetRoleShortLabel(HospitalStaffRole role)
        {
            return $"HospitalStaffRoleShort_{role}".Translate();
        }

        public static string GetRoleTooltip(HospitalStaffRole role)
        {
            return $"HospitalStaffRoleDesc_{role}".Translate();
        }

        public static Color GetRoleColor(HospitalStaffRole role)
        {
            switch (role)
            {
                case HospitalStaffRole.Doctor: return new Color(0.24f, 0.72f, 0.72f);
                case HospitalStaffRole.Nurse: return new Color(0.36f, 0.78f, 0.48f);
                case HospitalStaffRole.Receptionist: return new Color(0.88f, 0.72f, 0.28f);
                case HospitalStaffRole.Janitor: return new Color(0.42f, 0.60f, 0.86f);
                case HospitalStaffRole.Security: return new Color(0.82f, 0.36f, 0.36f);
                default: return new Color(0.22f, 0.24f, 0.27f);
            }
        }
    }
}
