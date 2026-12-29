using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Utilities
{
    public class HospitalRoomSnapshot
    {
        public Room Room;
        public Building_Bed RepresentativeBed;
        public IntVec3 CenterCell;
        public int HospitalBedCount;
        public HospitalBedClass HighestBedClass;
        public HospitalWardType PrimaryWardType;
        public bool HasSurgeryBed;
        public RoomEvaluation Evaluation;
        public bool HasWarning;
        public ModularHospitalRoomType ModularRoomType = ModularHospitalRoomType.None;
        public float ModularQualityScore;
        public int ModularElementsCount;
        public SanctuaryRoomKind SanctuaryKind = SanctuaryRoomKind.None;
        public string SanctuaryIdeoName = "";
        public bool IsFuneralRoom;
    }

    public class HospitalRoomOverlay : ICellBoolGiver
    {
        public static bool ShowRoomQualityOverlay = false;

        private readonly Map map;
        private readonly CellBoolDrawer drawer;
        private readonly Dictionary<IntVec3, Color> cellColors = new Dictionary<IntVec3, Color>();
        private readonly Dictionary<Room, HospitalRoomSnapshot> roomSnapshots = new Dictionary<Room, HospitalRoomSnapshot>();
        private readonly List<HospitalRoomSnapshot> snapshotList = new List<HospitalRoomSnapshot>();
        private readonly List<Building_Bed> warningBeds = new List<Building_Bed>();
        private int lastRefreshTick = -9999;

        public static readonly Color ColorBasic = new Color(0.38f, 0.58f, 0.82f, 0.65f);
        public static readonly Color ColorComfortable = new Color(0.32f, 0.78f, 0.44f, 0.65f);
        public static readonly Color ColorLuxuryVip = new Color(0.95f, 0.78f, 0.22f, 0.72f);
        public static readonly Color ColorRoyalSuite = new Color(0.68f, 0.34f, 0.92f, 0.76f);
        public static readonly Color ColorWarning = new Color(0.95f, 0.34f, 0.22f, 0.78f);
        public static readonly Color ColorGarden = new Color(0.24f, 0.82f, 0.68f, 0.68f);
        public static readonly Color ColorSpa = new Color(0.76f, 0.52f, 0.94f, 0.68f);
        public static readonly Color ColorSauna = new Color(0.96f, 0.56f, 0.22f, 0.70f);
        public static readonly Color ColorSanctuary = new Color(0.36f, 0.68f, 0.96f, 0.68f);
        public static readonly Color ColorFuneral = new Color(0.56f, 0.46f, 0.68f, 0.70f);

        public Color Color => Color.white;

        public IReadOnlyList<HospitalRoomSnapshot> Rooms => snapshotList;
        public IReadOnlyList<Building_Bed> WarningBeds => warningBeds;

        public HospitalRoomOverlay(Map map)
        {
            this.map = map;
            this.drawer = new CellBoolDrawer(this, map.Size.x, map.Size.z, 3660, 0.38f);
        }

        public bool GetCellBool(int index)
        {
            IntVec3 c = map.cellIndices.IndexToCell(index);
            return cellColors.ContainsKey(c);
        }

        public Color GetCellExtraColor(int index)
        {
            IntVec3 c = map.cellIndices.IndexToCell(index);
            return cellColors.TryGetValue(c, out Color col) ? col : ColorBasic;
        }

        public void MarkDirty()
        {
            lastRefreshTick = -9999;
        }

        public void EnsureFresh(bool force = false)
        {
            int now = Find.TickManager.TicksGame;
            if (!force && now - lastRefreshTick < 120) return;
            lastRefreshTick = now;
            RebuildCache();
        }

        public bool TryGetSnapshotForRoom(Room room, out HospitalRoomSnapshot snapshot)
        {
            if (room == null)
            {
                snapshot = null;
                return false;
            }
            return roomSnapshots.TryGetValue(room, out snapshot);
        }

        private void RebuildCache()
        {
            cellColors.Clear();
            roomSnapshots.Clear();
            snapshotList.Clear();
            warningBeds.Clear();

            if (map == null || !HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                drawer.SetDirty();
                return;
            }

            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (bed == null || !bed.Spawned || !bed.Medical || bed.ForPrisoners || bed.IsBurning() || bed.IsForbidden(Faction.OfPlayer))
                {
                    continue;
                }
                if (!bed.def.building.bed_humanlike) continue;

                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital) continue;

                RoomEvaluation bedEval = RoomTierUtility.EvaluateBedRoom(bed, comp.BedClass);
                bool bedHasWarning = (comp.BedClass == HospitalBedClass.PrivateRoom
                        || comp.BedClass == HospitalBedClass.VipSuite
                        || comp.BedClass == HospitalBedClass.RoyalSuite)
                    && !bedEval.MeetsTarget;
                if (bedHasWarning)
                {
                    warningBeds.Add(bed);
                }

                Room room = bed.GetRoom();
                if (room == null || room.PsychologicallyOutdoors) continue;

                if (!roomSnapshots.TryGetValue(room, out HospitalRoomSnapshot snap))
                {
                    snap = new HospitalRoomSnapshot
                    {
                        Room = room,
                        RepresentativeBed = bed,
                        CenterCell = bed.Position,
                        HospitalBedCount = 1,
                        HighestBedClass = comp.BedClass,
                        PrimaryWardType = comp.WardType,
                        HasSurgeryBed = comp.Surgery,
                        Evaluation = bedEval,
                        HasWarning = bedHasWarning
                    };
                    roomSnapshots[room] = snap;
                    snapshotList.Add(snap);
                }
                else
                {
                    snap.HospitalBedCount++;
                    if (comp.Surgery) snap.HasSurgeryBed = true;
                    if (comp.WardType != HospitalWardType.General && snap.PrimaryWardType == HospitalWardType.General)
                    {
                        snap.PrimaryWardType = comp.WardType;
                    }
                    if ((int)comp.BedClass > (int)snap.HighestBedClass)
                    {
                        snap.HighestBedClass = comp.BedClass;
                        snap.RepresentativeBed = bed;
                        snap.Evaluation = bedEval;
                    }
                    if (bedHasWarning)
                    {
                        snap.HasWarning = true;
                    }
                }
            }

            // Also include Phase 4 Modular Rooms (Therapeutic Garden, Medical Spa, Sauna)
            List<ModularRoomSummary> modularRooms = HospitalAlignmentExclusives.ScanModularRooms(map);
            for (int m = 0; m < modularRooms.Count; m++)
            {
                ModularRoomSummary mr = modularRooms[m];
                if (mr.Room == null || roomSnapshots.ContainsKey(mr.Room)) continue;
                HospitalRoomSnapshot modSnap = new HospitalRoomSnapshot
                {
                    Room = mr.Room,
                    ModularRoomType = mr.Type,
                    ModularQualityScore = mr.QualityScore,
                    ModularElementsCount = mr.KeyElementsCount
                };
                roomSnapshots[mr.Room] = modSnap;
                snapshotList.Add(modSnap);
            }

            // Phase 5: Sanctuary / Chapel & Funeral Rooms
            List<SanctuaryRoomSummary> sanctuaryRooms = HospitalSanctuaryUtility.ScanSanctuaryRooms(map);
            for (int s = 0; s < sanctuaryRooms.Count; s++)
            {
                SanctuaryRoomSummary sr = sanctuaryRooms[s];
                if (sr.Room == null || roomSnapshots.ContainsKey(sr.Room)) continue;
                HospitalRoomSnapshot sSnap = new HospitalRoomSnapshot
                {
                    Room = sr.Room,
                    SanctuaryKind = sr.Kind,
                    SanctuaryIdeoName = sr.ShrineIdeo?.name ?? ""
                };
                roomSnapshots[sr.Room] = sSnap;
                snapshotList.Add(sSnap);
            }

            List<FuneralRoomSummary> funeralRooms = HospitalFuneralUtility.ScanFuneralRooms(map);
            for (int f = 0; f < funeralRooms.Count; f++)
            {
                FuneralRoomSummary fr = funeralRooms[f];
                if (fr.Room == null || roomSnapshots.ContainsKey(fr.Room)) continue;
                HospitalRoomSnapshot fSnap = new HospitalRoomSnapshot
                {
                    Room = fr.Room,
                    IsFuneralRoom = true
                };
                roomSnapshots[fr.Room] = fSnap;
                snapshotList.Add(fSnap);
            }

            for (int i = 0; i < snapshotList.Count; i++)
            {
                HospitalRoomSnapshot snap = snapshotList[i];
                Color col = GetSnapshotColor(snap);

                int sumX = 0;
                int sumZ = 0;
                int cellCount = 0;
                IntVec3 firstCell = IntVec3.Invalid;
                foreach (IntVec3 c in snap.Room.Cells)
                {
                    if (!firstCell.IsValid) firstCell = c;
                    cellColors[c] = col;
                    sumX += c.x;
                    sumZ += c.z;
                    cellCount++;
                }

                if (cellCount > 0)
                {
                    IntVec3 avg = new IntVec3(sumX / cellCount, 0, sumZ / cellCount);
                    snap.CenterCell = avg.InBounds(map) && avg.GetRoom(map) == snap.Room
                        ? avg
                        : (snap.RepresentativeBed != null ? snap.RepresentativeBed.Position : firstCell);
                }
            }

            drawer.SetDirty();
        }

        public static Color GetSnapshotColor(HospitalRoomSnapshot snap)
        {
            if (snap == null) return ColorBasic;
            if (snap.ModularRoomType != ModularHospitalRoomType.None)
            {
                switch (snap.ModularRoomType)
                {
                    case ModularHospitalRoomType.TherapeuticGarden: return ColorGarden;
                    case ModularHospitalRoomType.MedicalSpa: return ColorSpa;
                    case ModularHospitalRoomType.Sauna: return ColorSauna;
                }
            }
            if (snap.SanctuaryKind != SanctuaryRoomKind.None) return ColorSanctuary;
            if (snap.IsFuneralRoom) return ColorFuneral;
            if (snap.HasWarning) return ColorWarning;
            switch (snap.Evaluation.Tier)
            {
                case HospitalRoomTier.RoyalSuite: return ColorRoyalSuite;
                case HospitalRoomTier.LuxuryVip: return ColorLuxuryVip;
                case HospitalRoomTier.Comfortable: return ColorComfortable;
                default: return ColorBasic;
            }
        }

        public void UpdateDraw()
        {
            if (!ShowRoomQualityOverlay || !HospitalMod.Settings.EnableRoomTiersAndWards) return;
            EnsureFresh();
            drawer.MarkForDraw();
            drawer.CellBoolDrawerUpdate();
        }
    }
}
