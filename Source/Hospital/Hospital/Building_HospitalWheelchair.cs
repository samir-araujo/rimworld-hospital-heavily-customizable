using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Parkable hospital wheelchair (1x1). Used by Nurses to rapidly transfer patients
    /// between wards or perform indoor rescues exclusively on floored hospital interiors.
    /// </summary>
    public class Building_HospitalWheelchair : Building
    {
        public IntVec3 ParkedCell = IntVec3.Invalid;
        public bool InUse;
        public Pawn ActivePusher;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (!ParkedCell.IsValid)
            {
                ParkedCell = Position;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ParkedCell, "parkedCell", IntVec3.Invalid);
            Scribe_Values.Look(ref InUse, "inUse", false);
            Scribe_References.Look(ref ActivePusher, "activePusher");
        }

        public override void DrawAt(UnityEngine.Vector3 drawLoc, bool flip = false)
        {
            if (InUse && ActivePusher != null && !ActivePusher.Dead && ActivePusher.Spawned && ActivePusher.Map == Map)
            {
                // Draw the wheelchair moving right underneath/ahead of the nurse pushing it
                UnityEngine.Vector3 pushPos = ActivePusher.DrawPos;
                Rot4 rot = ActivePusher.Rotation;
                UnityEngine.Vector3 offset = rot.FacingCell.ToVector3() * 0.35f;
                pushPos += offset;
                pushPos.y = AltitudeLayer.Pawn.AltitudeFor() - 0.02f;
                Graphic.Draw(pushPos, rot, this);
                return;
            }
            base.DrawAt(drawLoc, flip);
        }

        public override void Print(SectionLayer layer)
        {
            // When in use, skip static map-mesh print so the wheelchair visibly leaves its parking spot
            if (InUse && ActivePusher != null && !ActivePusher.Dead && ActivePusher.Spawned)
            {
                return;
            }
            base.Print(layer);
        }

        public void SetInUse(bool inUse, Pawn pusher)
        {
            InUse = inUse;
            ActivePusher = inUse ? pusher : null;
            if (Spawned && Map != null)
            {
                Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
            }
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            string status = InUse
                ? "HospitalWheelchairInUse".Translate().ToString()
                : "HospitalWheelchairReady".Translate().ToString();
            return string.IsNullOrEmpty(baseStr) ? status : baseStr + "\n" + status;
        }
    }

    public static class WheelchairUtility
    {
        private static ThingDef wheelchairDef;

        public static ThingDef WheelchairDef =>
            wheelchairDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_Wheelchair");

        public static bool IsEnabled => HospitalMod.Settings.EnableWheelchairs;

        /// <summary>
        /// Wheelchairs operate strictly on constructed/smoothed hospital floors —
        /// never on raw dirt, grass, sand, mud, or rough natural terrain.
        /// </summary>
        public static bool IsIndoorHospitalFloor(IntVec3 cell, Map map)
        {
            if (map == null || !cell.InBounds(map)) return false;

            TerrainDef terrain = cell.GetTerrain(map);
            if (terrain == null) return false;
            if (terrain.fertility > 0f) return false;
            if (terrain.passability == Traversability.Impassable) return false;

            // Accept constructed floors, smoothed stone, sterile tiles, carpets, concrete, paved tiles, etc.
            return terrain.layerable
                || terrain.defName.Contains("Smooth")
                || terrain.defName.Contains("Tile")
                || terrain.defName.Contains("Floor")
                || terrain.defName.Contains("Carpet")
                || terrain.defName.Contains("Concrete")
                || terrain.defName.Contains("Flagstone");
        }

        public static Building_HospitalWheelchair FindAvailableWheelchair(Pawn nurse, IntVec3 nearCell)
        {
            if (nurse?.Map == null || !IsEnabled) return null;
            ThingDef def = WheelchairDef;
            if (def == null) return null;

            List<Building> list = nurse.Map.listerBuildings.AllBuildingsColonistOfDef(def);
            if (list == null || list.Count == 0) return null;

            Building_HospitalWheelchair best = null;
            int bestDistSq = int.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is Building_HospitalWheelchair wc) || !wc.Spawned || wc.IsBurning() || wc.InUse) continue;
                if (wc.IsForbidden(nurse)) continue;
                if (!IsIndoorHospitalFloor(wc.Position, nurse.Map)) continue;
                if (!nurse.CanReserveAndReach(wc, PathEndMode.Touch, Danger.Some)) continue;

                int dSq = wc.Position.DistanceToSquared(nearCell);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = wc;
                }
            }
            return best;
        }
        public static Building_Bed FindHospitalBedForWheelchair(Pawn patient, Pawn nurse)
        {
            if (patient?.Map == null || nurse == null) return null;

            Building_Bed bed = RestUtility.FindBedFor(patient, nurse, checkSocialProperness: false, guestStatus: patient.GuestStatus);
            if (bed != null && bed.Medical && IsIndoorHospitalFloor(bed.Position, patient.Map)
                && nurse.CanReserveAndReach(bed, PathEndMode.Touch, Danger.Some, bed.SleepingSlotsCount, 0))
            {
                return bed;
            }

            HospitalMapComponent hospital = patient.Map.GetComponent<HospitalMapComponent>();
            PatientData data = null;
            hospital?.GetPatientData(patient, out data);
            bool isPsych = data != null && (data.Type == PatientType.Rehab || data.NeedsRestraintBed);

            foreach (Building_Bed candidate in patient.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (candidate == null || !candidate.Spawned || !candidate.Medical || candidate.ForPrisoners || candidate.IsBurning()) continue;
                if (!candidate.def.building.bed_humanlike || candidate.IsForbidden(nurse)) continue;
                if (candidate is Building_HospitalRestraintBed && !isPsych) continue;
                CompHospitalBed comp = candidate.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital) continue;
                if (!candidate.AnyUnoccupiedSleepingSlot) continue;
                if (!IsIndoorHospitalFloor(candidate.Position, patient.Map)) continue;
                if (nurse.CanReserveAndReach(candidate, PathEndMode.Touch, Danger.Some, candidate.SleepingSlotsCount, 0))
                {
                    return candidate;
                }
            }
            return null;
        }
    }

    /// <summary>
    /// Sends Nurses (or Doctors when staff schedule is off) to push eligible indoor patients
    /// (downed indoors, very slow moving, or waiting to move to an open bed) in a hospital wheelchair.
    /// </summary>
    public class WorkGiver_WheelchairTransfer : WorkGiver_Scanner
    {
        private static JobDef transferJobDef;

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!WheelchairUtility.IsEnabled) return true;
            if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return true;
            if (WheelchairUtility.WheelchairDef == null) return true;

            List<Building> chairs = pawn.Map.listerBuildings.AllBuildingsColonistOfDef(WheelchairUtility.WheelchairDef);
            if (chairs == null || chairs.Count == 0) return true;

            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital != null && HospitalStaffSchedule.IsEnabled && !forced)
            {
                HospitalStaffRole role = hospital.StaffSchedule.GetCurrentRole(pawn, pawn.Map);
                if (role != HospitalStaffRole.None && role != HospitalStaffRole.Nurse && role != HospitalStaffRole.Doctor)
                {
                    return true;
                }
            }
            return false;
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null) yield break;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients == null) yield break;

            int now = Find.TickManager.TicksGame;
            foreach (var pair in hospital.Patients)
            {
                Pawn patient = pair.Key;
                PatientData data = pair.Value;
                if (patient == null || data == null || data.Dismissed || patient.Dead || !patient.Spawned) continue;
                if (patient.InBed()) continue;
                if (now - data.LastWheelchairTransferTick < 1800) continue;
                if (data.RestraintState == RestraintState.LooseOutburst) continue;

                // Strictly indoor hospital floors only
                if (!WheelchairUtility.IsIndoorHospitalFloor(patient.Position, pawn.Map)) continue;

                bool slowOrDowned = patient.Downed
                    || (patient.health?.capacities?.GetLevel(PawnCapacityDefOf.Moving) ?? 1f) < 0.72f;
                if (!slowOrDowned) continue;

                yield return patient;
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient) || patient == pawn || patient.Dead || !patient.Spawned || patient.InBed()) return false;
            if (patient.IsForbidden(pawn)) return false;
            if (!WheelchairUtility.IsIndoorHospitalFloor(patient.Position, pawn.Map)) return false;
            if (!pawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Some, 1, -1, null, forced)) return false;

            Building_Bed bed = WheelchairUtility.FindHospitalBedForWheelchair(patient, pawn);
            if (bed == null) return false;

            return WheelchairUtility.FindAvailableWheelchair(pawn, patient.Position) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient)) return null;
            Building_Bed bed = WheelchairUtility.FindHospitalBedForWheelchair(patient, pawn);
            if (bed == null) return null;

            Building_HospitalWheelchair chair = WheelchairUtility.FindAvailableWheelchair(pawn, patient.Position);
            if (chair == null) return null;

            transferJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_WheelchairTransfer");
            if (transferJobDef == null) return null;

            Job job = JobMaker.MakeJob(transferJobDef, patient, bed, chair);
            job.count = 1;
            return job;
        }
    }

    public class JobDriver_WheelchairTransfer : JobDriver
    {
        private Pawn Patient => (Pawn)job.targetA.Thing;
        private Building_Bed DestBed => (Building_Bed)job.targetB.Thing;
        private Building_HospitalWheelchair Wheelchair => (Building_HospitalWheelchair)job.targetC.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Patient, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(DestBed, job, DestBed.SleepingSlotsCount, 0, null, errorOnFailed)
                && pawn.Reserve(Wheelchair, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOnDestroyedOrNull(TargetIndex.B);
            this.FailOnDestroyedOrNull(TargetIndex.C);
            this.FailOn(() => Patient.Dead || Patient.InBed());

            AddFinishAction(condition =>
            {
                if (Wheelchair != null && !Wheelchair.Destroyed)
                {
                    Wheelchair.SetInUse(false, null);
                }
            });

            // 1. Go fetch the wheelchair
            yield return Toils_Goto.GotoThing(TargetIndex.C, PathEndMode.Touch);

            Toil grabChair = new Toil();
            grabChair.initAction = delegate
            {
                if (Wheelchair != null) Wheelchair.SetInUse(true, pawn);
            };
            grabChair.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return grabChair;

            // 2. Push wheelchair to patient
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
                .FailOn(() => !WheelchairUtility.IsIndoorHospitalFloor(Patient.Position, Map));

            // 3. Seat patient into wheelchair & carry smoothly to bed
            yield return Toils_Haul.StartCarryThing(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);

            Toil placeInBed = new Toil();
            placeInBed.initAction = delegate
            {
                Pawn patient = Patient;
                Building_Bed bed = DestBed;
                if (pawn.carryTracker.CarriedThing == patient)
                {
                    pawn.carryTracker.TryDropCarriedThing(bed.Position, ThingPlaceMode.Direct, out _);
                }
                if (patient != null && !patient.Dead && bed != null && bed.Spawned)
                {
                    bed.Map?.reservationManager?.ReleaseAllForTarget(bed);
                    patient.Position = bed.Position;
                    patient.Notify_Teleported(endCurrentJob: true, resetTweenedPos: false);
                    Job lay = JobMaker.MakeJob(JobDefOf.LayDown, bed);
                    patient.jobs?.StartJob(lay, JobCondition.InterruptForced);

                    HospitalMapComponent hospital = Map?.GetComponent<HospitalMapComponent>();
                    if (hospital != null && hospital.GetPatientData(patient, out PatientData data) && data != null)
                    {
                        data.LastWheelchairTransferTick = Find.TickManager.TicksGame;
                    }

                    HospitalVisualOverlay.TryEmitBubble(patient, HospitalBubbleType.Happy);
                    MoteMaker.ThrowText(bed.DrawPos, Map, "HospitalWheelchairTransferredFloat".Translate(), UnityEngine.Color.cyan, 2.5f);
                }
            };
            placeInBed.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return placeInBed;

            // 4. Return wheelchair to parking spot
            yield return Toils_Goto.GotoThing(TargetIndex.C, PathEndMode.Touch);
            Toil parkChair = new Toil();
            parkChair.initAction = delegate
            {
                if (Wheelchair != null) Wheelchair.SetInUse(false, null);
            };
            parkChair.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return parkChair;
        }
    }
}
