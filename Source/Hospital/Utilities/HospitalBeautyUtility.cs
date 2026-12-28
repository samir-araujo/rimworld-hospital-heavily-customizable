using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Utilities
{
    public struct VipAttractivenessBreakdown
    {
        public bool HasVipSuite;
        public float BaseChance;
        public float PrestigeBonus;
        public float SuiteLuxuryBonus;
        public float BeautyBonus;
        public float SecurityBonus;
        public float TotalChance;
        public float HospitalBeautyAverage;
        public float CorridorBeautyAverage;
    }

    /// <summary>
    /// Lightweight sampler for Hospital Room & Corridor Beauty and transparent VIP Attractiveness.
    /// Enforces the Zero-Obligation VIP Rule: 0% normal VIP arrival chance without a VIP Suite bed.
    /// </summary>
    public static class HospitalBeautyUtility
    {
        public static void SampleHospitalBeauty(Map map, HospitalMapComponent hospital,
            out float roomBeautyAvg, out float corridorBeautyAvg)
        {
            roomBeautyAvg = 0f;
            corridorBeautyAvg = 0f;
            if (map == null || hospital == null) return;

            float roomSum = 0f;
            int roomCount = 0;
            float corridorSum = 0f;
            int corridorCount = 0;

            HashSet<Room> visitedRooms = new HashSet<Room>();
            HashSet<Room> visitedCorridors = new HashSet<Room>();

            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (bed == null || !bed.Spawned || !bed.Medical || bed.ForPrisoners) continue;
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital) continue;

                Room room = bed.GetRoom();
                if (room == null || room.PsychologicallyOutdoors) continue;
                if (visitedRooms.Add(room))
                {
                    roomSum += room.GetStat(RoomStatDefOf.Beauty);
                    roomCount++;
                }

                // Sample adjacent corridor rooms connected through doors
                foreach (IntVec3 borderCell in room.BorderCells)
                {
                    if (!borderCell.InBounds(map)) continue;
                    Building edifice = borderCell.GetEdifice(map);
                    if (!(edifice is Building_Door)) continue;

                    for (int d = 0; d < 4; d++)
                    {
                        IntVec3 adj = borderCell + GenAdj.CardinalDirections[d];
                        if (!adj.InBounds(map)) continue;
                        Room adjRoom = adj.GetRoom(map);
                        if (adjRoom == null || adjRoom == room || adjRoom.PsychologicallyOutdoors) continue;
                        if (visitedRooms.Contains(adjRoom)) continue;
                        if (visitedCorridors.Add(adjRoom))
                        {
                            corridorSum += adjRoom.GetStat(RoomStatDefOf.Beauty);
                            corridorCount++;
                        }
                    }
                }
            }

            if (roomCount > 0) roomBeautyAvg = roomSum / roomCount;
            if (corridorCount > 0) corridorBeautyAvg = corridorSum / corridorCount;
            else corridorBeautyAvg = roomBeautyAvg;
        }

        public static void SampleWalkingPatientCorridorBeauty(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital?.Patients == null || hospital.Patients.Count == 0) return;
            foreach (var pair in hospital.Patients)
            {
                Pawn p = pair.Key;
                PatientData d = pair.Value;
                if (p == null || d == null || d.Dismissed || p.Dead || !p.Spawned || p.InBed()) continue;
                Room r = p.GetRoom();
                if (r == null || r.PsychologicallyOutdoors) continue;
                float beauty = r.GetStat(RoomStatDefOf.Beauty);
                d.ObservedCorridorBeautySum += beauty;
                d.ObservedCorridorBeautySamples++;
            }
        }

        public static VipAttractivenessBreakdown ComputeVipAttractiveness(Map map, HospitalMapComponent hospital)
        {
            VipAttractivenessBreakdown result = new VipAttractivenessBreakdown();
            if (map == null || hospital == null || !HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                return result;
            }

            result.HospitalBeautyAverage = hospital.CachedHospitalBeauty;
            result.CorridorBeautyAverage = hospital.CachedCorridorBeauty;

            bool hasVipBed = false;
            float bestSuiteImpressiveness = 0f;
            bool hasLuxurySuite = false;

            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (bed == null || !bed.Spawned || !bed.Medical || bed.ForPrisoners || bed.IsBurning()) continue;
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital || comp.BedClass != HospitalBedClass.VipSuite) continue;

                hasVipBed = true;
                RoomEvaluation eval = RoomTierUtility.EvaluateBedRoom(bed, HospitalBedClass.VipSuite);
                if (eval.HasRoom && eval.Impressiveness > bestSuiteImpressiveness)
                {
                    bestSuiteImpressiveness = eval.Impressiveness;
                }
                if (eval.Tier == HospitalRoomTier.LuxuryVip)
                {
                    hasLuxurySuite = true;
                }
            }

            // Strict Zero-Obligation VIP Rule: 0% VIP arrival chance without a VIP Suite
            result.HasVipSuite = hasVipBed;
            if (!hasVipBed)
            {
                result.TotalChance = 0f;
                return result;
            }

            result.BaseChance = 0.12f;

            // Prestige contribution (12 tiers -> up to +33%)
            if (HospitalMod.Settings.EnableReputationSystem && hospital.Reputation != null)
            {
                result.PrestigeBonus = Mathf.Min(0.33f, (int)hospital.Reputation.Tier * 0.03f);
            }

            // Best VIP Suite luxury contribution (up to +20%)
            if (hasLuxurySuite)
            {
                result.SuiteLuxuryBonus = Mathf.Clamp(0.10f + (bestSuiteImpressiveness - 65f) * 0.0012f, 0.10f, 0.20f);
            }
            else if (bestSuiteImpressiveness >= 40f)
            {
                result.SuiteLuxuryBonus = 0.05f;
            }

            // Hospital & corridor beauty contribution (-5% to +15%)
            float combinedBeauty = (hospital.CachedHospitalBeauty * 0.6f) + (hospital.CachedCorridorBeauty * 0.4f);
            result.BeautyBonus = Mathf.Clamp(combinedBeauty * 0.035f, -0.05f, 0.15f);

            // Active Security staff / Garrison bonus (+5%)
            bool hasSecurity = (hospital.StaffSchedule != null && hospital.StaffSchedule.HasAnyStaffOnRole(HospitalStaffRole.Security, map))
                || (AlliedDefenseUtility.IsEnabled && hospital.ActiveGarrisonCount() > 0);
            result.SecurityBonus = hasSecurity ? 0.05f : 0f;

            float gazetteBonus = hospital.Gazette != null ? hospital.Gazette.VipAttractivenessModifier : 0f;

            result.TotalChance = Mathf.Clamp(
                result.BaseChance + result.PrestigeBonus + result.SuiteLuxuryBonus + result.BeautyBonus + result.SecurityBonus + gazetteBonus,
                0.05f,
                0.85f);
            return result;
        }
    }
}
