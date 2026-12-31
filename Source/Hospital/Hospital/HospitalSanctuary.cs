using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital
{
    public enum SanctuaryRoomKind
    {
        None = 0,
        EcumenicalChapel = 1,
        IdeologicalShrine = 2
    }

    public struct SanctuaryRoomSummary
    {
        public Room Room;
        public SanctuaryRoomKind Kind;
        public Thing AnchorThing;
        public Ideo ShrineIdeo;
        public int PewCount;
        public float Beauty;
    }

    public static class HospitalSanctuaryUtility
    {
        public static bool IsEnabled => HospitalMod.Settings.EnableSanctuaryWing;

        private static ThoughtDef peaceThoughtDef;
        private static ThoughtDef devotionThoughtDef;
        private static JobDef prayJobDef;

        public static List<SanctuaryRoomSummary> ScanSanctuaryRooms(Map map)
        {
            List<SanctuaryRoomSummary> results = new List<SanctuaryRoomSummary>();
            if (map == null || !IsEnabled) return results;

            HashSet<Room> seen = new HashSet<Room>();
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || !b.Spawned || b.IsBurning()) continue;

                SanctuaryRoomKind kind = SanctuaryRoomKind.None;
                Ideo shrineIdeo = null;

                if (b.def.defName == "Hospital_SanctuaryPulpit")
                {
                    kind = SanctuaryRoomKind.EcumenicalChapel;
                }
                else if (ModsConfig.IdeologyActive && IsIdeologyAltarOrReliquary(b, out Ideo ideo))
                {
                    kind = SanctuaryRoomKind.IdeologicalShrine;
                    shrineIdeo = ideo;
                }

                if (kind == SanctuaryRoomKind.None) continue;
                Room room = b.GetRoom();
                if (room == null || room.PsychologicallyOutdoors) continue;
                if (!seen.Add(room)) continue;

                int pews = 0;
                List<Thing> things = room.ContainedAndAdjacentThings;
                for (int j = 0; j < things.Count; j++)
                {
                    Thing t = things[j];
                    if (t != null && t.Spawned && t.GetRoom() == room
                        && (t.def.defName == "Hospital_ChapelPew" || t.def.defName.IndexOf("Pew", System.StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        pews++;
                    }
                }

                results.Add(new SanctuaryRoomSummary
                {
                    Room = room,
                    Kind = kind,
                    AnchorThing = b,
                    ShrineIdeo = shrineIdeo,
                    PewCount = pews,
                    Beauty = room.GetStat(RoomStatDefOf.Beauty)
                });
            }

            return results;
        }

        private static bool IsIdeologyAltarOrReliquary(Building b, out Ideo ideo)
        {
            ideo = null;
            if (!ModsConfig.IdeologyActive || b == null) return false;
            if (b.def.isAltar || b.def.defName == "Reliquary" || b.def.defName.IndexOf("Ideogram", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                ideo = b.StyleSourcePrecept?.ideo ?? Faction.OfPlayer?.ideos?.PrimaryIdeo;
                return true;
            }
            return false;
        }

        public static bool TryFindSanctuaryFor(Pawn pawn, Map map, out Thing anchor, out SanctuaryRoomKind kind)
        {
            anchor = null;
            kind = SanctuaryRoomKind.None;
            if (!IsEnabled || pawn == null || map == null) return false;

            List<SanctuaryRoomSummary> rooms = ScanSanctuaryRooms(map);
            if (rooms.Count == 0) return false;

            Ideo pawnIdeo = ModsConfig.IdeologyActive ? pawn.Ideo : null;
            SanctuaryRoomSummary? bestIdeology = null;
            SanctuaryRoomSummary? bestEcumenical = null;

            for (int i = 0; i < rooms.Count; i++)
            {
                SanctuaryRoomSummary s = rooms[i];
                if (s.AnchorThing == null || !pawn.CanReach(s.AnchorThing, PathEndMode.InteractionCell, Danger.None))
                    continue;

                if (s.Kind == SanctuaryRoomKind.IdeologicalShrine)
                {
                    // Only visit an ideological shrine if it matches the visitor's ideology
                    if (pawnIdeo != null && s.ShrineIdeo == pawnIdeo)
                    {
                        if (!bestIdeology.HasValue || s.Beauty > bestIdeology.Value.Beauty)
                        {
                            bestIdeology = s;
                        }
                    }
                }
                else if (s.Kind == SanctuaryRoomKind.EcumenicalChapel)
                {
                    if (!bestEcumenical.HasValue || s.Beauty > bestEcumenical.Value.Beauty)
                    {
                        bestEcumenical = s;
                    }
                }
            }

            SanctuaryRoomSummary? chosen = bestIdeology ?? bestEcumenical;
            if (!chosen.HasValue) return false;

            anchor = chosen.Value.AnchorThing;
            kind = chosen.Value.Kind;
            return true;
        }

        public static IntVec3 FindFreeSeatCellInRoom(Room room, Map map, Pawn seeker)
        {
            if (room == null || map == null || seeker == null) return IntVec3.Invalid;

            List<Thing> things = room.ContainedAndAdjacentThings;
            List<IntVec3> candidateCells = new List<IntVec3>();
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || !t.Spawned || t.GetRoom() != room) continue;
                bool isPewOrSeat = t.def.defName == "Hospital_ChapelPew"
                    || (t.def.building != null && t.def.building.isSittable);
                if (!isPewOrSeat) continue;

                foreach (IntVec3 cell in t.OccupiedRect())
                {
                    if (!cell.InBounds(map) || !cell.Standable(map)) continue;
                    if (!seeker.CanReach(cell, PathEndMode.OnCell, Danger.None)) continue;
                    if (IsSeatCellOccupied(cell, map, seeker)) continue;
                    candidateCells.Add(cell);
                }
            }

            return candidateCells.Count > 0 ? candidateCells.RandomElement() : IntVec3.Invalid;
        }

        private static bool IsSeatCellOccupied(IntVec3 cell, Map map, Pawn seeker)
        {
            List<Thing> list = map.thingGrid.ThingsListAtFast(cell);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is Pawn p && p != seeker && !p.Dead) return true;
            }
            if (map.reservationManager.IsReservedByAnyoneOf(cell, seeker.Faction)) return true;
            return false;
        }

        public static Job TryMakePrayJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || !IsEnabled) return null;
            if (!TryFindSanctuaryFor(pawn, pawn.Map, out Thing anchor, out _)) return null;
            prayJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_PrayAtSanctuary");
            if (prayJobDef == null) return null;

            // Prioritize sitting on a free Chapel Pew / bench inside the Sanctuary room
            Room room = anchor.GetRoom();
            IntVec3 seatCell = FindFreeSeatCellInRoom(room, pawn.Map, pawn);

            if (!seatCell.IsValid)
            {
                seatCell = anchor.def.hasInteractionCell
                    ? anchor.InteractionCell
                    : CellFinder.RandomClosewalkCellNear(anchor.Position, pawn.Map, 2);
                if (!seatCell.IsValid || !seatCell.Standable(pawn.Map))
                {
                    seatCell = CellFinder.RandomClosewalkCellNear(anchor.Position, pawn.Map, 2);
                }
            }

            return JobMaker.MakeJob(prayJobDef, anchor, seatCell);
        }

        public static void ApplySanctuaryPrayerOutcome(Pawn pawn, Thing anchor)
        {
            if (pawn == null || pawn.Dead) return;

            bool isDevotionMatch = false;
            if (ModsConfig.IdeologyActive && anchor is Building b && IsIdeologyAltarOrReliquary(b, out Ideo shrineIdeo))
            {
                if (shrineIdeo != null && pawn.Ideo == shrineIdeo)
                {
                    isDevotionMatch = true;
                }
            }

            peaceThoughtDef ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("Hospital_SanctuaryPeace");
            devotionThoughtDef ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("Hospital_SanctuaryDevotion");
            ThoughtDef thought = isDevotionMatch ? (devotionThoughtDef ?? peaceThoughtDef) : peaceThoughtDef;
            if (thought != null && pawn.needs?.mood?.thoughts?.memories != null)
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(thought);
            }

            HospitalMapComponent hospital = pawn.Map?.GetComponent<HospitalMapComponent>();
            if (hospital != null && hospital.GetPatientData(pawn, out PatientData data) && data != null)
            {
                data.LastSanctuaryVisitTick = Find.TickManager.TicksGame;
                // Soothes stress & psychiatric agitation during Rehab or long stays
                if (data.RestraintIntegrity < 1f)
                {
                    data.RestraintIntegrity = Mathf.Min(1f, data.RestraintIntegrity + 0.12f);
                }
                if (isDevotionMatch)
                {
                    data.ReceptionConfidenceBonus = Mathf.Min(0.25f, data.ReceptionConfidenceBonus + 0.05f);
                }
            }

            HospitalVisualOverlay.TryEmitBubble(pawn, HospitalBubbleType.Sanctuary, bypassCooldown: true);
        }
    }

    public class JobDriver_PrayAtSanctuary : JobDriver
    {
        private const int MinPrayerDurationTicks = 480;
        private const int MaxPrayerDurationTicks = 720;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Reserve the specific pew/seat cell so two visitors don't sit on top of each other
            if (TargetB.IsValid && TargetB.Cell.IsValid)
            {
                pawn.Reserve(TargetB, job, 1, -1, null, errorOnFailed: false);
            }
            return true;
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil pray = ToilMaker.MakeToil("HospitalPrayAtSanctuary");
            pray.initAction = delegate
            {
                pawn.pather?.StopDead();
                pawn.rotationTracker?.FaceTarget(TargetA);
            };
            pray.tickAction = delegate
            {
                pawn.pather?.StopDead();
                pawn.rotationTracker?.FaceTarget(TargetA);
                if (pawn.needs?.joy != null)
                {
                    pawn.needs.joy.GainJoy(0.00045f, JoyKindDefOf.Meditative);
                }
                if (pawn.IsHashIntervalTick(180))
                {
                    HospitalVisualOverlay.TryEmitBubble(pawn, HospitalBubbleType.Sanctuary);
                }
            };
            pray.handlingFacing = true;
            pray.defaultCompleteMode = ToilCompleteMode.Delay;
            pray.defaultDuration = Rand.RangeInclusive(MinPrayerDurationTicks, MaxPrayerDurationTicks);
            pray.AddFinishAction(delegate
            {
                if (pawn != null && !pawn.Dead && pawn.Spawned)
                {
                    HospitalSanctuaryUtility.ApplySanctuaryPrayerOutcome(pawn, TargetA.Thing);
                }
            });
            yield return pray;
        }
    }
}
