using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Hospital
{
    public enum InspectionPhase
    {
        None = 0,
        VisitingRooms = 1,
        InvestigatingRestricted = 2,
        Leaving = 3
    }

    public class HospitalInspectionSession : IExposable
    {
        public Pawn Inspector;
        public Pawn TourGuide;
        public Faction Faction;
        public InspectionPhase Phase = InspectionPhase.None;
        public int StartedTick;
        public int NextStepTick;
        public int RoomsInspected;
        public int NormalIssuesFound;
        public int ClandestineIssuesFound;
        public float CleanlinessSum;
        public float BeautySum;
        public float Suspicion; // 0..1
        public bool GuidedTourCompleted;
        public bool BribeAttempted;
        public bool BribeAccepted;
        public bool ClandestineDiscovered;
        public bool SuspicionAlertSent;
        public bool ReportPublished;
        public IntVec3 CurrentTargetCell = IntVec3.Invalid;
        public List<IntVec3> PlannedSpots = new List<IntVec3>();

        public bool IsActive => Inspector != null && !Inspector.Dead && !Inspector.Destroyed && Inspector.Spawned && Phase != InspectionPhase.None;
        public bool IsSuspicious => IsActive && Suspicion >= 0.65f;

        public void ExposeData()
        {
            Scribe_References.Look(ref Inspector, "inspector");
            Scribe_References.Look(ref TourGuide, "tourGuide");
            Scribe_References.Look(ref Faction, "faction");
            Scribe_Values.Look(ref Phase, "phase", InspectionPhase.None);
            Scribe_Values.Look(ref StartedTick, "startedTick", 0);
            Scribe_Values.Look(ref NextStepTick, "nextStepTick", 0);
            Scribe_Values.Look(ref RoomsInspected, "roomsInspected", 0);
            Scribe_Values.Look(ref NormalIssuesFound, "normalIssuesFound", 0);
            Scribe_Values.Look(ref ClandestineIssuesFound, "clandestineIssuesFound", 0);
            Scribe_Values.Look(ref CleanlinessSum, "cleanlinessSum", 0f);
            Scribe_Values.Look(ref BeautySum, "beautySum", 0f);
            Scribe_Values.Look(ref Suspicion, "suspicion", 0f);
            Scribe_Values.Look(ref GuidedTourCompleted, "guidedTourCompleted", false);
            Scribe_Values.Look(ref BribeAttempted, "bribeAttempted", false);
            Scribe_Values.Look(ref BribeAccepted, "bribeAccepted", false);
            Scribe_Values.Look(ref ClandestineDiscovered, "clandestineDiscovered", false);
            Scribe_Values.Look(ref SuspicionAlertSent, "suspicionAlertSent", false);
            Scribe_Values.Look(ref ReportPublished, "reportPublished", false);
            Scribe_Values.Look(ref CurrentTargetCell, "currentTargetCell", IntVec3.Invalid);
            Scribe_Collections.Look(ref PlannedSpots, "plannedSpots", LookMode.Value);
            PlannedSpots ??= new List<IntVec3>();
        }
    }

    public static class HospitalInspectorUtility
    {
        public const int DefaultBribeSilver = 400;

        /// <summary>
        /// Dynamic bribe cost scaled to the player's configured economy:
        /// Base = expected revenue from 2 full cycles of all hospital beds,
        /// +10% for each normal issue found, +30% for each clandestine issue found.
        /// </summary>
        public static int GetCurrentBribeCost(HospitalInspectionSession s, HospitalMapComponent hospital = null)
        {
            Settings cfg = HospitalMod.Settings;
            int beds = Mathf.Max(2, hospital != null ? hospital.BedCount() : 4);

            float careMult = Mathf.Max(0.25f, (cfg.StandardCareSilverMultiplier + cfg.SurgerySilverMultiplier) * 0.5f);
            float expectedPerPatient = (95f * careMult * Mathf.Max(0.25f, cfg.SilverMultiplier))
                + cfg.BaseConsultationFee
                + (cfg.BedCostPerDay * 1.5f);

            if (cfg.ChaosModeEnabled)
            {
                expectedPerPatient *= 1f + Mathf.Max(0f, cfg.ChaosPaymentBonus);
            }
            if (cfg.EnableReputationSystem && hospital?.Reputation != null)
            {
                expectedPerPatient *= 1f + ((int)hospital.Reputation.Tier * 0.03f);
            }

            float baseBribe = Mathf.Max(800f, expectedPerPatient * beds * 2f);

            int normalIssues = s?.NormalIssuesFound ?? 0;
            int clandestineIssues = s?.ClandestineIssuesFound ?? 0;
            if (s != null && s.ClandestineDiscovered && clandestineIssues == 0)
            {
                clandestineIssues = 1;
            }

            float multiplier = 1f + (normalIssues * 0.10f) + (clandestineIssues * 0.30f);
            int raw = Mathf.RoundToInt(baseBribe * multiplier);
            return Mathf.Max(800, Mathf.RoundToInt(raw / 25f) * 25);
        }

        public static bool IsEnabled => HospitalMod.Settings.EnablePhysicalInspector;

        public static bool IsInspector(Pawn pawn, out HospitalMapComponent hospital)
        {
            hospital = pawn?.Map?.GetComponent<HospitalMapComponent>();
            return hospital != null && hospital.ActiveInspection != null && hospital.ActiveInspection.IsActive && hospital.ActiveInspection.Inspector == pawn;
        }

        public static bool IsDoorRestricted(Building_Door door, HospitalMapComponent hospital)
        {
            if (door == null || hospital == null || hospital.RestrictedDoorIds == null) return false;
            return hospital.RestrictedDoorIds.Contains(door.thingIDNumber);
        }

        public static void ToggleDoorRestricted(Building_Door door, HospitalMapComponent hospital)
        {
            if (door == null || hospital == null) return;
            hospital.RestrictedDoorIds ??= new HashSet<int>();
            if (!hospital.RestrictedDoorIds.Add(door.thingIDNumber))
            {
                hospital.RestrictedDoorIds.Remove(door.thingIDNumber);
            }
        }

        public static bool IsRoomBehindRestrictedDoor(Room room, Map map, HospitalMapComponent hospital)
        {
            if (room == null || map == null || hospital == null || hospital.RestrictedDoorIds == null || hospital.RestrictedDoorIds.Count == 0)
                return false;

            List<Region> regions = room.Regions;
            for (int r = 0; r < regions.Count; r++)
            {
                List<RegionLink> links = regions[r].links;
                for (int l = 0; l < links.Count; l++)
                {
                    Region other = links[l].GetOtherRegion(regions[r]);
                    if (other == null || !other.IsDoorway) continue;
                    Building_Door door = other.door;
                    if (door != null && hospital.RestrictedDoorIds.Contains(door.thingIDNumber))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static bool HasClandestineEvidenceInRoom(Room room)
        {
            if (room == null) return false;
            List<Thing> things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || t.Destroyed) continue;
                if (t.def.defName == "Hospital_ConditioningTerminal") return true;
            }
            return false;
        }

        public static bool TrySpawnPhysicalInspector(Map map, HospitalMapComponent hospital, Faction faction = null)
        {
            if (map == null || hospital == null) return false;
            if (hospital.ActiveInspection != null && hospital.ActiveInspection.IsActive) return false;

            if (faction == null)
            {
                foreach (Faction f in Find.FactionManager.AllFactions)
                {
                    if (!f.IsPlayer && !f.defeated && !f.HostileTo(Faction.OfPlayer) && !f.Hidden && f.def.humanlikeFaction)
                    {
                        faction = f;
                        break;
                    }
                }
            }
            if (faction == null) return false;

            if (!RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 entryCell, map, CellFinder.EdgeRoadChance_Friendly))
            {
                entryCell = DropCellFinder.TradeDropSpot(map);
            }

            PawnKindDef kind = faction.RandomPawnKind() ?? PawnKindDefOf.SpaceRefugee;
            PawnGenerationRequest req = new PawnGenerationRequest(
                kind, faction, PawnGenerationContext.NonPlayer, map.Tile,
                forceGenerateNewPawn: true, allowDead: false, allowDowned: false,
                canGeneratePawnRelations: false, mustBeCapableOfViolence: false,
                allowFood: true, allowAddictions: false);

            Pawn inspector = PawnGenerator.GeneratePawn(req);
            if (inspector == null) return false;

            GenSpawn.Spawn(inspector, entryCell, map);
            if (inspector.guest != null)
            {
                inspector.guest.SetGuestStatus(null);
            }

            HospitalInspectionSession session = new HospitalInspectionSession
            {
                Inspector = inspector,
                Faction = faction,
                Phase = InspectionPhase.VisitingRooms,
                StartedTick = Find.TickManager.TicksGame,
                NextStepTick = Find.TickManager.TicksGame + 300,
                Suspicion = ComputeInitialSuspicion(map, hospital)
            };

            BuildInspectionRoute(map, hospital, session);
            hospital.ActiveInspection = session;

            // Immediately start walking toward the first hospital room (no DefendPoint lord pulling them back to map edge!)
            if (session.PlannedSpots.Count > 0)
            {
                session.CurrentTargetCell = session.PlannedSpots[0];
                session.PlannedSpots.RemoveAt(0);
                IssueWalkJob(inspector, session.CurrentTargetCell);
            }

            Find.LetterStack.ReceiveLetter(
                "HospitalPhysicalInspectorArrivedTitle".Translate(),
                "HospitalPhysicalInspectorArrivedText".Translate(inspector.NameShortColored, faction.Name),
                LetterDefOf.NeutralEvent,
                new LookTargets(inspector));

            return true;
        }

        private static float ComputeInitialSuspicion(Map map, HospitalMapComponent hospital)
        {
            float s = 0.05f;
            if (hospital.Reputation != null && hospital.Reputation.GetAlignmentLevel(HospitalAlignment.Clandestine) >= 1)
            {
                s += 0.15f;
            }
            if (hospital.Gazette != null && hospital.Gazette.HasActiveScandal)
            {
                s += 0.25f;
            }
            if (hospital.RestrictedDoorIds != null && hospital.RestrictedDoorIds.Count > 0)
            {
                s += Mathf.Min(0.20f, hospital.RestrictedDoorIds.Count * 0.06f);
            }
            return Mathf.Clamp01(s);
        }

        private static IntVec3 FindWalkableCellInRoom(Room room, Map map, IntVec3 fallback)
        {
            if (room != null)
            {
                foreach (IntVec3 c in room.Cells)
                {
                    if (c.InBounds(map) && c.Standable(map) && c.GetEdifice(map) == null)
                    {
                        return c;
                    }
                }
                foreach (IntVec3 c in room.Cells)
                {
                    if (c.InBounds(map) && c.Standable(map))
                    {
                        return c;
                    }
                }
            }
            return fallback;
        }

        private static void BuildInspectionRoute(Map map, HospitalMapComponent hospital, HospitalInspectionSession session)
        {
            session.PlannedSpots.Clear();
            HashSet<int> visitedRoomIds = new HashSet<int>();

            // 1. Reception Desk first if present
            Building desk = WorkGiver_ReceptionCheckIn.FindReceptionDesk(map);
            if (desk != null && desk.Spawned)
            {
                Room deskRoom = desk.GetRoom();
                if (deskRoom == null || !IsRoomBehindRestrictedDoor(deskRoom, map, hospital))
                {
                    if (deskRoom != null) visitedRoomIds.Add(deskRoom.ID);
                    IntVec3 spot = desk.InteractionCell.Standable(map) ? desk.InteractionCell : FindWalkableCellInRoom(deskRoom, map, desk.Position);
                    if (spot.IsValid) session.PlannedSpots.Add(spot);
                }
            }

            // 2. Hospital bed rooms (wards, ICU, private, VIP, rehab)
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (!bed.Medical || bed.ForPrisoners || !bed.Spawned) continue;
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital) continue;

                Room room = bed.GetRoom();
                if (room == null || room.PsychologicallyOutdoors) continue;
                if (IsRoomBehindRestrictedDoor(room, map, hospital)) continue;
                if (!visitedRoomIds.Add(room.ID)) continue;

                IntVec3 cell = FindWalkableCellInRoom(room, map, bed.Position);
                if (cell.IsValid) session.PlannedSpots.Add(cell);
                if (session.PlannedSpots.Count >= 8) break;
            }

            // 3. Other hospital facilities (Pharmacy, Waiting Spots, Modular Garden / Spa / Sauna)
            if (session.PlannedSpots.Count < 8)
            {
                List<Building> all = map.listerBuildings.allBuildingsColonist;
                for (int i = 0; i < all.Count; i++)
                {
                    Building b = all[i];
                    if (b == null || !b.Spawned) continue;
                    string dn = b.def.defName;
                    if (dn != "Hospital_PharmacyBench" && dn != "HospitalWaitingSpot" && dn != "Hospital_ZenFountain"
                        && dn != "Hospital_HotTub" && dn != "Hospital_OfuroBath" && dn != "Hospital_SaunaHeater"
                        && dn != "Hospital_DonationStation")
                    {
                        continue;
                    }
                    Room room = b.GetRoom();
                    if (room == null || room.PsychologicallyOutdoors) continue;
                    if (IsRoomBehindRestrictedDoor(room, map, hospital)) continue;
                    if (!visitedRoomIds.Add(room.ID)) continue;

                    IntVec3 cell = FindWalkableCellInRoom(room, map, b.Position);
                    if (cell.IsValid) session.PlannedSpots.Add(cell);
                    if (session.PlannedSpots.Count >= 8) break;
                }
            }
        }

        private static IntVec3 FindClandestineRoomCell(Map map, HospitalMapComponent hospital)
        {
            List<Building> all = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < all.Count; i++)
            {
                Building b = all[i];
                if (b != null && b.Spawned && b.def.defName == "Hospital_ConditioningTerminal")
                {
                    return b.InteractionCell.Standable(map) ? b.InteractionCell : b.Position;
                }
            }
            return IntVec3.Invalid;
        }

        public static void TickInspection(Map map, HospitalMapComponent hospital)
        {
            HospitalInspectionSession s = hospital?.ActiveInspection;
            if (s == null || s.Phase == InspectionPhase.None) return;

            if (s.Inspector == null || s.Inspector.Dead || s.Inspector.Destroyed || !s.Inspector.Spawned || s.Inspector.Map != map)
            {
                // Inspector exited the map: publish final report/gazette outcome ONCE now
                if (!s.ReportPublished && (s.Inspector == null || !s.Inspector.Dead))
                {
                    PublishFinalReport(map, hospital, s);
                }
                s.Phase = InspectionPhase.None;
                return;
            }

            int now = Find.TickManager.TicksGame;

            // Timeout safety (12 hours max visit)
            if (now - s.StartedTick > 30000 && s.Phase != InspectionPhase.Leaving)
            {
                BeginLeaving(s);
                return;
            }

            if (now < s.NextStepTick) return;

            if (s.Phase == InspectionPhase.VisitingRooms)
            {
                // Evaluate current room if arrived (within 4.5 tiles or same room)
                bool inTargetRoom = s.CurrentTargetCell.IsValid
                    && (s.Inspector.Position.DistanceTo(s.CurrentTargetCell) <= 4.5f
                        || (s.Inspector.GetRoom() != null && s.Inspector.GetRoom() == s.CurrentTargetCell.GetRoom(map)));
                if (inTargetRoom)
                {
                    EvaluateCurrentRoom(map, hospital, s);
                    s.CurrentTargetCell = IntVec3.Invalid;
                    s.NextStepTick = now + 350;

                    // Check if suspicion crossed threshold and there is a clandestine room to investigate
                    if (s.Suspicion >= 0.65f && !s.BribeAccepted)
                    {
                        IntVec3 covertCell = FindClandestineRoomCell(map, hospital);
                        if (covertCell.IsValid)
                        {
                            s.Phase = InspectionPhase.InvestigatingRestricted;
                            s.CurrentTargetCell = covertCell;
                            if (!s.SuspicionAlertSent)
                            {
                                s.SuspicionAlertSent = true;
                                Messages.Message(
                                    "HospitalInspectorSuspiciousAlert".Translate(s.Inspector.LabelShortCap),
                                    new LookTargets(s.Inspector),
                                    MessageTypeDefOf.ThreatSmall);
                            }
                            IssueWalkJob(s.Inspector, covertCell);
                            s.NextStepTick = now + 500;
                            return;
                        }
                    }
                    return;
                }

                // Move to next planned room
                if (!s.CurrentTargetCell.IsValid)
                {
                    if (s.PlannedSpots.Count > 0)
                    {
                        s.CurrentTargetCell = s.PlannedSpots[0];
                        s.PlannedSpots.RemoveAt(0);
                        IssueWalkJob(s.Inspector, s.CurrentTargetCell);
                        s.NextStepTick = now + 250;
                    }
                    else
                    {
                        BeginLeaving(s);
                    }
                }
                else
                {
                    // Re-issue walk if idle
                    if (s.Inspector.CurJobDef != JobDefOf.Goto)
                    {
                        IssueWalkJob(s.Inspector, s.CurrentTargetCell);
                    }
                    s.NextStepTick = now + 250;
                }
            }
            else if (s.Phase == InspectionPhase.InvestigatingRestricted)
            {
                if (s.BribeAccepted || s.Suspicion < 0.50f)
                {
                    // Distracted or bribed in time!
                    BeginLeaving(s);
                    return;
                }

                if (s.CurrentTargetCell.IsValid && s.Inspector.Position.DistanceTo(s.CurrentTargetCell) <= 4f)
                {
                    s.ClandestineDiscovered = true;
                    s.ClandestineIssuesFound++;
                    HospitalVisualOverlay.TryEmitBubble(s.Inspector, HospitalBubbleType.Dirty, bypassCooldown: true);
                    int hushCost = GetCurrentBribeCost(s, hospital);
                    Messages.Message(
                        "HospitalInspectorCaughtClandestineAlert".Translate(s.Inspector.LabelShortCap, hushCost),
                        new LookTargets(s.Inspector),
                        MessageTypeDefOf.ThreatSmall);
                    BeginLeaving(s);
                    return;
                }

                if (s.Inspector.CurJobDef != JobDefOf.Goto && s.CurrentTargetCell.IsValid)
                {
                    IssueWalkJob(s.Inspector, s.CurrentTargetCell);
                }
                s.NextStepTick = now + 250;
            }
            else if (s.Phase == InspectionPhase.Leaving)
            {
                if (s.Inspector.CurJobDef != JobDefOf.Goto)
                {
                    if (RCellFinder.TryFindBestExitSpot(s.Inspector, out IntVec3 exitSpot))
                    {
                        Job exitJob = JobMaker.MakeJob(JobDefOf.Goto, exitSpot);
                        exitJob.exitMapOnArrival = true;
                        s.Inspector.jobs?.TryTakeOrderedJob(exitJob, JobTag.Misc);
                    }
                }
                s.NextStepTick = now + 400;
            }
        }

        private static void IssueWalkJob(Pawn pawn, IntVec3 target)
        {
            if (pawn == null || !target.IsValid) return;
            if (!pawn.CanReach(target, PathEndMode.OnCell, Danger.Some))
            {
                if (!pawn.CanReach(target, PathEndMode.Touch, Danger.Some)) return;
            }
            Job job = JobMaker.MakeJob(JobDefOf.Goto, target);
            job.locomotionUrgency = LocomotionUrgency.Walk;
            pawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
        }

        private static void EvaluateCurrentRoom(Map map, HospitalMapComponent hospital, HospitalInspectionSession s)
        {
            Room room = s.Inspector.GetRoom();
            if (room == null) return;

            s.RoomsInspected++;
            float clean = room.GetStat(RoomStatDefOf.Cleanliness);
            float beauty = room.GetStat(RoomStatDefOf.Beauty);
            s.CleanlinessSum += clean;
            s.BeautySum += beauty;

            if (HasClandestineEvidenceInRoom(room))
            {
                s.ClandestineDiscovered = true;
                s.ClandestineIssuesFound++;
                s.Suspicion = 1f;
                HospitalVisualOverlay.TryEmitBubble(s.Inspector, HospitalBubbleType.Dirty, bypassCooldown: true);
                return;
            }

            // Track normal sanitary / comfort issues (+10% bribe cost each)
            if (clean < -0.35f) s.NormalIssuesFound++;
            if (beauty < -1.0f) s.NormalIssuesFound++;

            // Slight suspicion rise if walking near restricted doors
            if (hospital.RestrictedDoorIds != null && hospital.RestrictedDoorIds.Count > 0 && !s.GuidedTourCompleted)
            {
                s.Suspicion = Mathf.Clamp01(s.Suspicion + 0.14f);
            }

            if (clean < -0.35f)
            {
                HospitalVisualOverlay.TryEmitBubble(s.Inspector, HospitalBubbleType.Dirty, bypassCooldown: true);
            }
            else if (beauty >= 1.5f)
            {
                HospitalVisualOverlay.TryEmitBubble(s.Inspector, HospitalBubbleType.Beauty, bypassCooldown: true);
            }
            else
            {
                HospitalVisualOverlay.TryEmitBubble(s.Inspector, HospitalBubbleType.Happy, bypassCooldown: true);
            }
        }

        public static void BeginGuidedTour(Pawn staff, Map map, HospitalMapComponent hospital)
        {
            HospitalInspectionSession s = hospital?.ActiveInspection;
            if (s == null || !s.IsActive) return;

            s.TourGuide = staff;
            if (!s.GuidedTourCompleted)
            {
                s.GuidedTourCompleted = true;
                int social = staff?.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 5;
                float reduction = Mathf.Clamp(0.25f + social * 0.025f, 0.25f, 0.60f);
                s.Suspicion = Mathf.Clamp01(s.Suspicion - reduction);
                s.BeautySum += 1.5f;

                // Guide steers the inspector away from restricted/dirty rooms and builds a curated showcase route
                if (s.Phase == InspectionPhase.InvestigatingRestricted)
                {
                    s.Phase = InspectionPhase.VisitingRooms;
                    s.CurrentTargetCell = IntVec3.Invalid;
                }
                BuildCuratedGuidedTourRoute(map, hospital, s);

                HospitalVisualOverlay.TryEmitBubble(s.Inspector, HospitalBubbleType.Happy, bypassCooldown: true);
                Messages.Message(
                    "HospitalInspectorGuidedTourSuccess".Translate(staff.LabelShortCap, s.Inspector.LabelShortCap),
                    new LookTargets(s.Inspector),
                    MessageTypeDefOf.PositiveEvent);
            }
        }

        private static void BuildCuratedGuidedTourRoute(Map map, HospitalMapComponent hospital, HospitalInspectionSession session)
        {
            if (map == null || session == null) return;

            // Gather all safe public hospital rooms, score them by Cleanliness + Beauty, and pick the best ones!
            List<(Room room, IntVec3 cell, float score)> candidates = new List<(Room, IntVec3, float)>();
            HashSet<int> seen = new HashSet<int>();

            void TryAddRoom(Room room, IntVec3 fallback)
            {
                if (room == null || room.PsychologicallyOutdoors || !seen.Add(room.ID)) return;
                if (IsRoomBehindRestrictedDoor(room, map, hospital)) return;
                if (HasClandestineEvidenceInRoom(room)) return;

                float clean = room.GetStat(RoomStatDefOf.Cleanliness);
                float beauty = room.GetStat(RoomStatDefOf.Beauty);
                float score = clean * 2.5f + beauty;
                // Skip noticeably dirty rooms if better rooms exist
                IntVec3 cell = FindWalkableCellInRoom(room, map, fallback);
                if (cell.IsValid) candidates.Add((room, cell, score));
            }

            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (!bed.Medical || bed.ForPrisoners || !bed.Spawned) continue;
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp != null && comp.Hospital) TryAddRoom(bed.GetRoom(), bed.Position);
            }

            List<ModularRoomSummary> modular = HospitalAlignmentExclusives.ScanModularRooms(map);
            for (int i = 0; i < modular.Count; i++)
            {
                if (modular[i].Room != null) TryAddRoom(modular[i].Room, IntVec3.Invalid);
            }

            candidates.Sort((a, b) => b.score.CompareTo(a.score));

            session.PlannedSpots.Clear();
            int limit = Mathf.Min(5, candidates.Count);
            for (int i = 0; i < limit; i++)
            {
                // Avoid rooms with negative score unless there are fewer than 2 good rooms
                if (i >= 2 && candidates[i].score < 0f) break;
                session.PlannedSpots.Add(candidates[i].cell);
            }

            if (session.PlannedSpots.Count > 0)
            {
                session.CurrentTargetCell = session.PlannedSpots[0];
                session.PlannedSpots.RemoveAt(0);
                IssueWalkJob(session.Inspector, session.CurrentTargetCell);
            }
        }

        public static void ApplyGuidedTour(Pawn staff, HospitalMapComponent hospital)
        {
            BeginGuidedTour(staff, staff?.Map ?? hospital?.map, hospital);
        }

        public static void AttemptBribe(Pawn staff, Map map, HospitalMapComponent hospital)
        {
            HospitalInspectionSession s = hospital?.ActiveInspection;
            if (s == null || !s.IsActive || s.BribeAttempted) return;

            int bribeCost = GetCurrentBribeCost(s, hospital);
            if (HospitalAcademy.CountMapSilver(map) < bribeCost)
            {
                Messages.Message("HospitalInspectorBribeNotEnoughSilver".Translate(bribeCost), MessageTypeDefOf.RejectInput, false);
                return;
            }

            s.BribeAttempted = true;
            HospitalAcademy.ConsumeMapSilver(map, bribeCost);
            if (hospital.Reputation != null)
            {
                hospital.Reputation.ClandestineScore += s.ClandestineDiscovered ? 18f : 12f;
            }

            int social = staff?.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 5;
            float baseChance = s.ClandestineDiscovered ? 0.55f : 0.60f;
            float acceptChance = Mathf.Clamp(baseChance + (social * 0.03f) - (s.Suspicion * 0.15f), 0.20f, 0.92f);

            if (Rand.Chance(acceptChance))
            {
                // Hush money succeeded: completely clears the discovered clandestine issue!
                s.BribeAccepted = true;
                s.ClandestineDiscovered = false;
                s.Suspicion = 0f;
                HospitalVisualOverlay.TryEmitBubble(s.Inspector, HospitalBubbleType.Silver, bypassCooldown: true);
                Messages.Message(
                    "HospitalInspectorBribeAccepted".Translate(s.Inspector.LabelShortCap, bribeCost),
                    new LookTargets(s.Inspector),
                    MessageTypeDefOf.PositiveEvent);
                BeginLeaving(s);
            }
            else
            {
                s.ClandestineDiscovered = true;
                s.Suspicion = 1f;
                HospitalVisualOverlay.TryEmitBubble(s.Inspector, HospitalBubbleType.Dirty, bypassCooldown: true);
                Messages.Message(
                    "HospitalInspectorBribeRefused".Translate(s.Inspector.LabelShortCap),
                    new LookTargets(s.Inspector),
                    MessageTypeDefOf.NegativeEvent);
                BeginLeaving(s);
            }
        }

        private static void BeginLeaving(HospitalInspectionSession s)
        {
            if (s == null) return;
            s.Phase = InspectionPhase.Leaving;
            s.NextStepTick = Find.TickManager.TicksGame + 60;
        }

        private static void PublishFinalReport(Map map, HospitalMapComponent hospital, HospitalInspectionSession s)
        {
            if (s == null || s.ReportPublished) return;
            s.ReportPublished = true;

            int beds = hospital.BedCount();
            int meds = HospitalNicheEvents.CountColonyMedicine(map);
            float survival = hospital.Reputation?.SurvivalRate ?? 1f;
            float avgClean = s.RoomsInspected > 0 ? s.CleanlinessSum / s.RoomsInspected : 0f;
            float avgBeauty = s.RoomsInspected > 0 ? s.BeautySum / s.RoomsInspected : 0f;

            int score = 0;
            if (s.BribeAccepted)
            {
                score = 92;
            }
            else if (s.ClandestineDiscovered)
            {
                score = 15;
            }
            else
            {
                score = 25;
                if (survival >= 0.90f) score += 20;
                else if (survival >= 0.75f) score += 10;
                if (beds >= 4) score += 10;
                if (meds >= 15) score += 10;
                if (avgClean >= 0.15f) score += 15;
                else if (avgClean >= -0.25f) score += 8;
                if (avgBeauty >= 1.0f) score += 10;
                if (s.GuidedTourCompleted) score += 10;
                score = Mathf.Clamp(score, 0, 100);
            }

            int xpReward = s.ClandestineDiscovered ? -60 : (score >= 80 ? 85 : (score >= 55 ? 40 : 10));
            int silverGrant = s.ClandestineDiscovered ? 0 : (score >= 80 ? 650 : (score >= 55 ? 280 : 0));

            hospital.Reputation?.DebugAddXp(xpReward, "HospitalEvent_Inspection_Title".Translate(), map);
            hospital.Gazette?.RecordInspectionOutcome(score, s.ClandestineDiscovered, s.Faction?.Name ?? "");

            if (s.ClandestineDiscovered)
            {
                s.Faction?.TryAffectGoodwillWith(Faction.OfPlayer, -20, canSendMessage: false);
                Find.LetterStack.ReceiveLetter(
                    "HospitalInspectorScandalTitle".Translate(),
                    "HospitalInspectorScandalText".Translate(s.Inspector.LabelShortCap, s.Faction?.Name ?? "Inspector"),
                    LetterDefOf.NegativeEvent,
                    new LookTargets(s.Inspector));
                return;
            }

            string letterText = "HospitalPhysicalInspectorResultText".Translate(
                s.Faction?.Name ?? "Inspector",
                score,
                s.RoomsInspected,
                avgClean.ToString("0.00"),
                avgBeauty.ToString("0.0"),
                xpReward,
                silverGrant).ToString();

            if (silverGrant > 0)
            {
                int netDeposited = 0;
                int feePaid = 0;
                string bankName = null;
                bool deposited = HospitalMod.Settings.EnableVteBankIntegration
                    && HospitalMod.Settings.VteDepositInspectionGrants
                    && VteBankUtility.TryDeposit(map, hospital, silverGrant, s.Faction, out netDeposited, out feePaid, out bankName);

                if (deposited)
                {
                    string bankNote = feePaid > 0
                        ? "HospitalVteBankNoteFee".Translate(((float)netDeposited).ToStringMoney(), ((float)feePaid).ToStringMoney(), bankName).ToString()
                        : "HospitalVteBankNote".Translate(((float)netDeposited).ToStringMoney(), bankName).ToString();
                    letterText += "\n\n" + bankNote;
                }
                else
                {
                    Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                    silver.stackCount = Mathf.Min(silverGrant, ThingDefOf.Silver.stackLimit);
                    IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
                    DropPodUtility.DropThingsNear(dropCell, map, new List<Thing> { silver }, 110, false, false);
                }
            }

            Find.LetterStack.ReceiveLetter(
                "HospitalEvent_Inspection_Title".Translate(),
                letterText,
                score >= 55 ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent,
                new LookTargets(s.Inspector));
        }
    }
}
