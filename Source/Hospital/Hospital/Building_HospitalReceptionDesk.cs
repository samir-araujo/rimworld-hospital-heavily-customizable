using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital
{
    public class Building_HospitalReceptionDesk : Building
    {
        public int TotalCheckIns;
        public bool AllowAutoCheckIn = false;

        public IntVec3 PatientStandCell
        {
            get
            {
                // Front side of the desk (matches Rotation.FacingCell: South when Rot4.South, where the red cross is)
                IntVec3 offset = Rotation.FacingCell;
                IntVec3 candidate = Position + offset;
                if (Map != null && candidate.InBounds(Map) && candidate.Standable(Map))
                {
                    return candidate;
                }
                return InteractionCell.IsValid ? InteractionCell : Position;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref TotalCheckIns, "totalCheckIns", 0);
            Scribe_Values.Look(ref AllowAutoCheckIn, "allowAutoCheckIn", false);
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            string modeStr = AllowAutoCheckIn
                ? "HospitalReceptionAutoOn".Translate()
                : "HospitalReceptionAutoOff".Translate();
            string extra = "HospitalReceptionInspect".Translate(TotalCheckIns) + "\n" + modeStr;
            return string.IsNullOrEmpty(baseStr) ? extra : baseStr + "\n" + extra;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;

            yield return new Command_Toggle
            {
                defaultLabel = "HospitalReceptionAutoToggle".Translate(),
                defaultDesc = "HospitalReceptionAutoToggleDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/AsHospital"),
                isActive = () => AllowAutoCheckIn,
                toggleAction = () => AllowAutoCheckIn = !AllowAutoCheckIn
            };
        }
    }

    /// <summary>
    /// High-priority ThinkNode placed BEFORE JobGiver_PatientGoToBed in Duties_Hospital.xml:
    /// guarantees that every arriving non-critical patient walks up to the front of the Reception Desk
    /// and waits for the Receptionist to check them in BEFORE heading to a bed or waiting room.
    /// </summary>
    public class JobGiver_HospitalReceptionCheckIn : ThinkNode_JobGiver
    {
        private static JobDef checkInJobDef;

        public override Job TryGiveJob(Pawn pawn)
        {
            if (!HospitalMod.Settings.EnableClinicalStagingAndReception) return null;
            if (pawn == null || pawn.Map == null || pawn.Downed || pawn.InBed()) return null;
            if (!pawn.IsPatient(out HospitalMapComponent hospital)) return null;
            if (!hospital.GetPatientData(pawn, out PatientData data) || data == null || data.Dismissed) return null;
            if (data.CheckedInAtReception) return null;

            // Optional: critical bleeding emergencies bypass reception only when enabled in settings
            if (HospitalMod.Settings.EmergenciesBypassReception && (pawn.health?.hediffSet?.BleedRateTotal ?? 0f) > 0.35f)
            {
                data.CheckedInAtReception = true;
                data.Stage = PatientStage.CriticalIcu;
                return null;
            }

            Building_HospitalReceptionDesk desk = WorkGiver_ReceptionCheckIn.FindReceptionDesk(pawn.Map);
            if (desk == null || !pawn.CanReach(desk.PatientStandCell, PathEndMode.OnCell, Danger.Some))
            {
                // Clean zero-obligation fallback when no reception desk is built/reachable
                data.CheckedInAtReception = true;
                return null;
            }

            checkInJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_PatientCheckIn");
            if (checkInJobDef == null) return null;

            Job job = JobMaker.MakeJob(checkInJobDef, desk);
            job.expiryInterval = 2500;
            return job;
        }
    }

    /// <summary>
    /// Patient job: walks to the Reception Desk, waits briefly for a Receptionist to check them in,
    /// or auto-checks-in cleanly after a short timeout so patients never get stuck.
    /// </summary>
    public class JobDriver_PatientCheckIn : JobDriver
    {
        private const int AutoCheckInTicks = 600;
        private Building_HospitalReceptionDesk Desk => TargetThingA as Building_HospitalReceptionDesk;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoCell(Desk != null ? Desk.PatientStandCell : TargetA.Cell, PathEndMode.OnCell);

            Toil waitCheckIn = ToilMaker.MakeToil("WaitForReceptionCheckIn");
            waitCheckIn.initAction = delegate
            {
                HospitalMapComponent hospital = Map?.GetComponent<HospitalMapComponent>();
                if (hospital != null && hospital.GetPatientData(pawn, out PatientData data) && data != null)
                {
                    if (data.ReceptionWaitStartTick < 0)
                    {
                        data.ReceptionWaitStartTick = Find.TickManager.TicksGame;
                    }
                }
            };
            waitCheckIn.tickAction = delegate
            {
                if (Desk != null)
                {
                    pawn.rotationTracker.FaceCell(Desk.Position);
                }
                HospitalMapComponent hospital = Map?.GetComponent<HospitalMapComponent>();
                if (hospital == null || !hospital.GetPatientData(pawn, out PatientData data) || data == null)
                {
                    ReadyForNextToil();
                    return;
                }
                if (data.CheckedInAtReception)
                {
                    ReadyForNextToil();
                    return;
                }
                // Emergency abort only if EmergenciesBypassReception is enabled
                if (HospitalMod.Settings.EmergenciesBypassReception && (pawn.health?.hediffSet?.BleedRateTotal ?? 0f) > 0.35f)
                {
                    data.CheckedInAtReception = true;
                    data.Stage = PatientStage.CriticalIcu;
                    ReadyForNextToil();
                    return;
                }
                int waited = Find.TickManager.TicksGame - data.ReceptionWaitStartTick;
                if (Desk != null && Desk.AllowAutoCheckIn && waited >= AutoCheckInTicks)
                {
                    // Optional fallback self check-in when enabled on the Reception Desk
                    data.CheckedInAtReception = true;
                    data.Stage = data.HasPendingSurgeryBill ? PatientStage.Surgery : PatientStage.WaitingRoom;
                    ReadyForNextToil();
                }
            };
            waitCheckIn.defaultCompleteMode = ToilCompleteMode.Never;
            yield return waitCheckIn;
        }
    }

    /// <summary>
    /// Staff WorkGiver: Receptionists (or any capable colonist if no Receptionist is scheduled)
    /// check in patients waiting at a Reception Desk.
    /// </summary>
    public class WorkGiver_ReceptionCheckIn : WorkGiver_Scanner
    {
        private static JobDef checkInJobDef;

        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!HospitalMod.Settings.EnableClinicalStagingAndReception) return true;
            if (pawn?.Map == null) return true;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital == null || hospital.Patients == null || hospital.Patients.Count == 0) return true;
            if (hospital.StaffSchedule != null && !forced
                && !hospital.StaffSchedule.ShouldPawnPerformRoleJob(pawn, pawn.Map, HospitalStaffRole.Receptionist))
            {
                return true;
            }
            return FindReceptionDesk(pawn.Map) == null;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient) || patient == pawn || patient.Dead || patient.Downed) return false;
            if (!patient.IsPatient(out HospitalMapComponent hospital)) return false;
            if (!hospital.GetPatientData(patient, out PatientData data) || data == null || data.Dismissed) return false;
            if (data.CheckedInAtReception) return false;

            Building_HospitalReceptionDesk desk = FindReceptionDesk(pawn.Map);
            if (desk == null || desk.IsForbidden(pawn)) return false;
            // Require the patient to actually be standing in front of the Reception Desk
            if (patient.Position.DistanceToSquared(desk.PatientStandCell) > 4) return false;
            if (!pawn.CanReserveAndReach(desk, PathEndMode.InteractionCell, Danger.Some)) return false;
            if (!pawn.CanReserve(patient, 1, -1, null, forced)) return false;
            return true;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Building_HospitalReceptionDesk desk = FindReceptionDesk(pawn.Map);
            if (desk == null) return null;
            checkInJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_ReceptionCheckIn");
            if (checkInJobDef == null) return null;
            return JobMaker.MakeJob(checkInJobDef, desk, t);
        }

        public static Building_HospitalReceptionDesk FindReceptionDesk(Map map)
        {
            if (map == null) return null;
            List<Building> all = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] is Building_HospitalReceptionDesk desk && desk.Spawned && !desk.IsBurning())
                {
                    return desk;
                }
            }
            return null;
        }
    }

    public class JobDriver_ReceptionCheckIn : JobDriver
    {
        private Building_HospitalReceptionDesk Desk => TargetThingA as Building_HospitalReceptionDesk;
        private Pawn Patient => TargetThingB as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(TargetB, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnDespawnedOrNull(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            int checkInTicks = Mathf.RoundToInt(Mathf.Clamp(HospitalMod.Settings.ReceptionCheckInDurationSeconds, 1f, 20f) * 60f);
            Toil process = Toils_General.Wait(checkInTicks);
            process.WithProgressBarToilDelay(TargetIndex.A);
            process.tickAction = delegate
            {
                if (Patient != null && Patient.Spawned)
                {
                    pawn.rotationTracker.FaceTarget(Patient);
                }
            };
            process.AddFinishAction(delegate
            {
                if (Patient == null || Patient.Dead || Map == null) return;
                HospitalMapComponent hospital = Map.GetComponent<HospitalMapComponent>();
                if (hospital != null && hospital.GetPatientData(Patient, out PatientData data) && data != null && !data.CheckedInAtReception)
                {
                    int social = pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 4;
                    float bonus = Mathf.Clamp(0.03f + social * 0.004f, 0.03f, 0.10f);
                    data.CheckedInAtReception = true;
                    data.ReceptionConfidenceBonus = bonus;
                    data.Stage = data.HasPendingSurgeryBill ? PatientStage.Surgery : PatientStage.WaitingRoom;
                    if (Desk != null) Desk.TotalCheckIns++;
                    pawn.skills?.Learn(SkillDefOf.Social, 45f);
                    HospitalVisualOverlay.TryEmitBubble(Patient, HospitalBubbleType.Happy, bypassCooldown: true);
                    MoteMaker.ThrowText(Patient.DrawPos, Map, "HospitalFloatCheckedIn".Translate(), new Color(0.35f, 0.90f, 0.96f), 3.2f);
                }
            });
            yield return process;
        }
    }

    /// <summary>
    /// Low-priority standby WorkGiver: keeps scheduled Receptionists stationed at the
    /// Hospital Reception Desk (behind the counter) during their shift when no higher-priority
    /// check-in, vending, or VIP room service task is pending.
    /// </summary>
    public class WorkGiver_StaffReceptionPost : WorkGiver_Scanner
    {
        private static ThingDef receptionDef;
        private static JobDef postJobDef;

        public override ThingRequest PotentialWorkThingRequest
        {
            get
            {
                receptionDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_ReceptionDesk");
                return receptionDef != null ? ThingRequest.ForDef(receptionDef) : ThingRequest.ForGroup(ThingRequestGroup.Nothing);
            }
        }

        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!HospitalStaffSchedule.IsEnabled || pawn?.Map == null) return true;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.StaffSchedule == null) return true;
            return hospital.StaffSchedule.GetCurrentRole(pawn, pawn.Map) != HospitalStaffRole.Receptionist;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_HospitalReceptionDesk desk) || !desk.Spawned || desk.IsBurning() || desk.IsForbidden(pawn)) return false;
            return pawn.CanReserveAndReach(desk, PathEndMode.InteractionCell, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            postJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_StaffReceptionPost");
            if (postJobDef == null) return null;
            return JobMaker.MakeJob(postJobDef, t);
        }
    }

    public class JobDriver_StaffReceptionPost : JobDriver
    {
        private Building_HospitalReceptionDesk Desk => TargetThingA as Building_HospitalReceptionDesk;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil standby = Toils_General.Wait(300);
            standby.tickAction = delegate
            {
                if (Desk != null)
                {
                    pawn.rotationTracker.FaceCell(Desk.PatientStandCell);
                }
                // Periodically yield if a patient arrived at the desk or shift ended
                if (pawn.IsHashIntervalTick(60) && Map != null)
                {
                    HospitalMapComponent hospital = Map.GetComponent<HospitalMapComponent>();
                    if (hospital?.StaffSchedule != null && hospital.StaffSchedule.GetCurrentRole(pawn, Map) != HospitalStaffRole.Receptionist)
                    {
                        ReadyForNextToil();
                        return;
                    }
                    if (Desk != null && hospital?.Patients != null)
                    {
                        foreach (var pair in hospital.Patients)
                        {
                            Pawn p = pair.Key;
                            PatientData d = pair.Value;
                            if (p != null && d != null && !d.Dismissed && !d.CheckedInAtReception && p.Spawned && p.Position.DistanceToSquared(Desk.PatientStandCell) <= 4)
                            {
                                ReadyForNextToil();
                                return;
                            }
                        }
                    }
                }
            };
            yield return standby;
        }
    }
}
