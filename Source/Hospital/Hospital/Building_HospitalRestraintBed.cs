using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Psychiatric Restraint Bed (1x2). Supports Standard/Private/VIP classes via CompHospitalBed
    /// and can restrain detoxification patients, psychiatric outbursts, or colonists during mental breaks.
    /// </summary>
    [StaticConstructorOnStartup]
    public class Building_HospitalRestraintBed : Building_Bed
    {
        private static Graphic strapsOverlayGraphic;

        public float RestraintIntegrity = 1f;
        public Pawn RestrainedPawn;

        private static Graphic StrapsOverlayGraphic =>
            strapsOverlayGraphic ??= GraphicDatabase.Get<Graphic_Multi>(
                "Things/Building/Misc/RestraintStraps",
                ShaderDatabase.Cutout,
                new Vector2(1f, 2f),
                Color.white);

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            Graphic straps = StrapsOverlayGraphic;
            if (straps != null)
            {
                Vector3 overlayLoc = drawLoc;
                overlayLoc.y += 0.04f;
                straps.Draw(overlayLoc, Rotation, this);
            }
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (!respawningAfterLoad)
            {
                Medical = true;
                CompHospitalBed comp = this.TryGetComp<CompHospitalBed>();
                if (comp != null)
                {
                    comp.Hospital = true;
                    comp.WardType = HospitalWardType.PsychiatricRehab;
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref RestraintIntegrity, "restraintIntegrity", 1f);
            Scribe_References.Look(ref RestrainedPawn, "restrainedPawn");
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            if (!PsychiatricContainmentUtility.IsEnabled) return baseStr;

            string status;
            if (RestrainedPawn != null && !RestrainedPawn.Dead && RestrainedPawn.CurrentBed() == this)
            {
                bool sedated = PsychiatricContainmentUtility.IsSedated(RestrainedPawn);
                string stateText = sedated
                    ? "HospitalRestraintStateSedated".Translate().ToString()
                    : "HospitalRestraintStateAgitated".Translate().ToString();
                status = "HospitalRestraintBedInspectOccupied".Translate(
                    RestrainedPawn.LabelShortCap,
                    stateText,
                    Mathf.RoundToInt(RestraintIntegrity * 100f));
            }
            else
            {
                status = "HospitalRestraintBedInspectReady".Translate().ToString();
            }

            return string.IsNullOrEmpty(baseStr) ? status : baseStr + "\n" + status;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos())
            {
                yield return g;
            }

            if (RestrainedPawn != null && !RestrainedPawn.Dead)
            {
                yield return new Command_Action
                {
                    defaultLabel = "HospitalReleaseRestraintsLabel".Translate(),
                    defaultDesc = "HospitalReleaseRestraintsDesc".Translate(RestrainedPawn.LabelShortCap),
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/AsHospital"),
                    action = delegate
                    {
                        PsychiatricContainmentUtility.ReleaseFromRestraints(this, RestrainedPawn, escaped: false);
                    }
                };
            }
        }
    }

    public static class PsychiatricContainmentUtility
    {
        private static ThingDef restraintBedDef;
        private static HediffDef restrainedHediffDef;

        public static bool IsEnabled => HospitalMod.Settings.EnablePsychiatricContainment;

        public static ThingDef RestraintBedDef =>
            restraintBedDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_RestraintBed");

        public static HediffDef RestrainedHediffDef =>
            restrainedHediffDef ??= DefDatabase<HediffDef>.GetNamedSilentFail("Hospital_Restrained");

        public static bool HasAnyRestraintBed(Map map, bool includeClandestineRooms = false)
        {
            if (map == null || !IsEnabled) return false;
            ThingDef def = RestraintBedDef;
            if (def == null) return false;
            List<Building> list = map.listerBuildings.AllBuildingsColonistOfDef(def);
            if (list == null || list.Count == 0) return false;
            if (includeClandestineRooms) return true;

            for (int i = 0; i < list.Count; i++)
            {
                Building b = list[i];
                if (b == null || !b.Spawned) continue;
                if (!HospitalInspectorUtility.HasClandestineEvidenceInRoom(b.GetRoom()))
                {
                    return true;
                }
            }
            return false;
        }

        public static Building_HospitalRestraintBed FindFreeRestraintBed(Map map, Pawn target, Pawn carrier = null)
        {
            if (map == null || RestraintBedDef == null) return null;
            List<Building> list = map.listerBuildings.AllBuildingsColonistOfDef(RestraintBedDef);
            if (list == null || list.Count == 0) return null;

            bool designatedForConditioning = false;
            if (target != null && target.IsPatient(out HospitalMapComponent hosp) && hosp.GetPatientData(target, out PatientData pData) && pData != null)
            {
                designatedForConditioning = pData.DesignatedForConditioning;
            }

            Building_HospitalRestraintBed best = null;
            int bestDistSq = int.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is Building_HospitalRestraintBed bed) || !bed.Spawned || bed.IsBurning()) continue;
                bool inClandestineRoom = HospitalInspectorUtility.HasClandestineEvidenceInRoom(bed.GetRoom());
                // Never bring normal psychiatric/rehab patients or colonists into a Clandestine Conditioning room!
                if (inClandestineRoom && !designatedForConditioning) continue;
                if (designatedForConditioning && !inClandestineRoom) continue;

                if (bed.AnyOccupants || (bed.RestrainedPawn != null && !bed.RestrainedPawn.Dead && bed.RestrainedPawn != target)) continue;
                if (carrier != null && !carrier.CanReserveAndReach(bed, PathEndMode.Touch, Danger.Some)) continue;

                int dSq = target != null ? bed.Position.DistanceToSquared(target.Position) : 0;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = bed;
                }
            }
            return best;
        }

        public static bool HasAnyActiveOutburst(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null) return false;
            if (hospital.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    if (p != null && !p.Dead && p.Spawned && pair.Value != null && !pair.Value.Dismissed
                        && !IsRestrained(p) && (p.InMentalState || pair.Value.RestraintState == RestraintState.LooseOutburst))
                    {
                        return true;
                    }
                }
            }
            if (hospital.Companions != null)
            {
                foreach (var pair in hospital.Companions)
                {
                    Pawn c = pair.Key;
                    if (c != null && !c.Dead && c.Spawned && pair.Value != null && (c.InMentalState || pair.Value.InGriefOutburst))
                    {
                        return true;
                    }
                }
            }
            if (IsEnabled && HospitalMod.Settings.AllowRestrainColonists && HasAnyRestraintBed(map))
            {
                List<Pawn> cols = map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < cols.Count; i++)
                {
                    Pawn col = cols[i];
                    if (col != null && !col.Dead && col.InMentalState && !IsRestrained(col))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static void DispatchSecurityToOutbursts(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null) return;
            if (!IsEnabled && !CompanionUtility.IsEnabled && !HospitalStaffSchedule.IsEnabled) return;

            JobDef subdueJobDef = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_SubdueAndRestrain");
            if (subdueJobDef == null) return;

            // Collect active outbursts not yet being subdued
            List<Pawn> targets = null;
            if (hospital.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    if (p == null || p.Dead || !p.Spawned || pair.Value == null || pair.Value.Dismissed) continue;
                    if (IsRestrained(p)) continue;
                    if (p.InMentalState || pair.Value.RestraintState == RestraintState.LooseOutburst)
                    {
                        targets ??= new List<Pawn>();
                        targets.Add(p);
                    }
                }
            }
            if (hospital.Companions != null)
            {
                foreach (var pair in hospital.Companions)
                {
                    Pawn c = pair.Key;
                    if (c == null || c.Dead || !c.Spawned || pair.Value == null) continue;
                    if (c.InMentalState || pair.Value.InGriefOutburst)
                    {
                        targets ??= new List<Pawn>();
                        targets.Add(c);
                    }
                }
            }
            if (targets != null && targets.Count > 0)
            {
                List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
                for (int t = 0; t < targets.Count; t++)
                {
                    Pawn target = targets[t];
                    bool alreadyHandled = false;
                    for (int i = 0; i < colonists.Count; i++)
                    {
                        Pawn col = colonists[i];
                        if (col?.CurJobDef == subdueJobDef && col.CurJob?.targetA.Thing == target)
                        {
                            alreadyHandled = true;
                            break;
                        }
                    }
                    if (alreadyHandled) continue;

                    Pawn bestGuard = null;
                    int bestDistSq = int.MaxValue;
                    for (int i = 0; i < colonists.Count; i++)
                    {
                        Pawn col = colonists[i];
                        if (col == null || col.Dead || col.Downed || col.Drafted || col.InMentalState || !col.Awake()) continue;
                        if (col.CurJobDef == subdueJobDef) continue;
                        if (HospitalStaffSchedule.IsEnabled && hospital.StaffSchedule != null)
                        {
                            if (hospital.StaffSchedule.GetCurrentRole(col, map) != HospitalStaffRole.Security) continue;
                        }
                        else if (col.WorkTagIsDisabled(WorkTags.Violent))
                        {
                            continue;
                        }

                        if (!col.CanReserveAndReach(target, PathEndMode.Touch, Danger.Deadly)) continue;
                        int dSq = col.Position.DistanceToSquared(target.Position);
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            bestGuard = col;
                        }
                    }

                    if (bestGuard != null)
                    {
                        Building_HospitalRestraintBed bed = IsEnabled ? FindFreeRestraintBed(map, target, bestGuard) : null;
                        Job job = bed != null
                            ? JobMaker.MakeJob(subdueJobDef, target, bed)
                            : JobMaker.MakeJob(subdueJobDef, target);
                        job.count = 1;
                        bestGuard.jobs?.TryTakeOrderedJob(job, JobTag.MiscWork);
                    }
                }
            }

            // Also dispatch on-duty Security to defend patients/hospital from predators, manhunters, or hostile attackers!
            if (HospitalStaffSchedule.IsEnabled && hospital.StaffSchedule != null)
            {
                DispatchSecurityToHostileThreats(map, hospital);
            }
        }

        private static void DispatchSecurityToHostileThreats(Map map, HospitalMapComponent hospital)
        {
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            Pawn threat = null;

            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn p = allPawns[i];
                if (p == null || p.Dead || p.Downed || p.Faction == Faction.OfPlayer) continue;
                if (p.IsPatient(out _)) continue;

                bool isHostileThreat = false;
                if (p.RaceProps != null && p.RaceProps.Animal)
                {
                    // Manhunter animal or predator actively hunting / attacking a patient, companion, or colonist
                    if (p.InAggroMentalState)
                    {
                        isHostileThreat = true;
                    }
                    else if (p.CurJobDef == JobDefOf.PredatorHunt || p.CurJobDef == JobDefOf.AttackMelee)
                    {
                        Pawn victim = p.CurJob?.targetA.Thing as Pawn;
                        if (victim != null && (victim.Faction == Faction.OfPlayer || victim.IsPatient(out _) || (hospital.Companions != null && hospital.Companions.ContainsKey(victim))))
                        {
                            isHostileThreat = true;
                        }
                    }
                }
                else if (p.HostileTo(Faction.OfPlayer) && !p.IsPrisoner)
                {
                    isHostileThreat = true;
                }

                if (!isHostileThreat) continue;

                // Only engage threats near our patients or colonists (within 35 cells)
                bool nearHospital = false;
                if (hospital.Patients != null)
                {
                    foreach (var pair in hospital.Patients)
                    {
                        if (pair.Key != null && pair.Key.Spawned && !pair.Key.Dead
                            && pair.Key.Position.DistanceToSquared(p.Position) <= 1225)
                        {
                            nearHospital = true;
                            break;
                        }
                    }
                }
                if (!nearHospital)
                {
                    List<Pawn> cols = map.mapPawns.FreeColonistsSpawned;
                    for (int c = 0; c < cols.Count; c++)
                    {
                        if (cols[c] != null && !cols[c].Dead && cols[c].Position.DistanceToSquared(p.Position) <= 900)
                        {
                            nearHospital = true;
                            break;
                        }
                    }
                }

                if (nearHospital)
                {
                    threat = p;
                    break;
                }
            }

            if (threat == null) return;

            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn guard = colonists[i];
                if (guard == null || guard.Dead || guard.Downed || guard.Drafted || guard.InMentalState || !guard.Awake()) continue;
                if (guard.WorkTagIsDisabled(WorkTags.Violent)) continue;
                if (hospital.StaffSchedule.GetCurrentRole(guard, map) != HospitalStaffRole.Security) continue;
                if (guard.CurJobDef == JobDefOf.AttackMelee || guard.CurJobDef == JobDefOf.AttackStatic) continue;

                bool hasRanged = guard.equipment?.Primary != null && guard.equipment.Primary.def.IsRangedWeapon;
                Job attackJob = hasRanged
                    ? JobMaker.MakeJob(JobDefOf.AttackStatic, threat)
                    : JobMaker.MakeJob(JobDefOf.AttackMelee, threat);
                attackJob.expiryInterval = 600;
                attackJob.killIncappedTarget = threat.RaceProps != null && threat.RaceProps.Animal;
                guard.jobs?.TryTakeOrderedJob(attackJob, JobTag.MiscWork);
            }
        }

        public static bool IsSedated(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return false;
            HediffDef def = PharmacyUtility.CalmingSedationDef;
            return def != null && pawn.health.hediffSet.HasHediff(def);
        }

        public static bool IsSedationExpiring(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return true;
            HediffDef def = PharmacyUtility.CalmingSedationDef;
            if (def == null) return false;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            return h == null || h.Severity < 0.22f;
        }

        public static bool IsRestrained(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return false;
            HediffDef def = RestrainedHediffDef;
            return def != null && pawn.health.hediffSet.HasHediff(def);
        }

        public static void RestrainPawnInBed(Pawn target, Building_HospitalRestraintBed bed)
        {
            if (target == null || target.Dead || bed == null || !bed.Spawned) return;

            // End violent/destructive mental break non-lethally
            if (target.InMentalState && target.mindState?.mentalStateHandler != null)
            {
                target.MentalState.RecoverFromState();
            }

            target.Position = bed.Position;
            target.Notify_Teleported(endCurrentJob: true, resetTweenedPos: false);

            HediffDef rDef = RestrainedHediffDef;
            if (rDef != null && !target.health.hediffSet.HasHediff(rDef))
            {
                target.health.AddHediff(rDef);
            }

            bed.RestrainedPawn = target;
            bed.RestraintIntegrity = 1f;

            // Release any carrier/subdue reservation on the bed before the restrained pawn starts LayDown
            bed.Map?.reservationManager?.ReleaseAllForTarget(bed);

            Job lay = JobMaker.MakeJob(JobDefOf.LayDown, bed);
            lay.expiryInterval = 5000;
            target.jobs?.StartJob(lay, JobCondition.InterruptForced);

            HospitalMapComponent hospital = bed.Map?.GetComponent<HospitalMapComponent>();
            if (hospital != null && hospital.GetPatientData(target, out PatientData data) && data != null)
            {
                data.RestraintState = IsSedated(target) ? RestraintState.Sedated : RestraintState.RestrainedAgitated;
                data.RestraintIntegrity = 1f;
                data.Stage = PatientStage.Restrained;
            }

            if (bed.Map != null)
            {
                MoteMaker.ThrowText(bed.DrawPos, bed.Map, "HospitalFloatRestrained".Translate(), new Color(0.95f, 0.78f, 0.35f), 3.5f);
            }
        }

        public static void ReleasePawnIfRestrained(Pawn target)
        {
            if (target == null) return;
            Building_HospitalRestraintBed bed = target.CurrentBed() as Building_HospitalRestraintBed;
            if (bed == null && target.Map != null && RestraintBedDef != null)
            {
                List<Building> beds = target.Map.listerBuildings.AllBuildingsColonistOfDef(RestraintBedDef);
                if (beds != null)
                {
                    for (int i = 0; i < beds.Count; i++)
                    {
                        if (beds[i] is Building_HospitalRestraintBed rBed && rBed.RestrainedPawn == target)
                        {
                            bed = rBed;
                            break;
                        }
                    }
                }
            }
            if (bed != null || IsRestrained(target))
            {
                ReleaseFromRestraints(bed, target, escaped: false);
            }
        }

        public static void ReleaseFromRestraints(Building_HospitalRestraintBed bed, Pawn target, bool escaped)
        {
            if (bed != null)
            {
                bed.RestrainedPawn = null;
                bed.RestraintIntegrity = 1f;
            }
            if (target == null) return;

            HediffDef rDef = RestrainedHediffDef;
            if (rDef != null && target.health?.hediffSet != null)
            {
                Hediff h = target.health.hediffSet.GetFirstHediffOfDef(rDef);
                if (h != null) target.health.RemoveHediff(h);
            }

            HospitalMapComponent hospital = target.Map?.GetComponent<HospitalMapComponent>();
            if (hospital != null && hospital.GetPatientData(target, out PatientData data) && data != null)
            {
                if (escaped)
                {
                    data.RestraintState = RestraintState.LooseOutburst;
                    data.RestraintIntegrity = 0f;
                    data.LastOutburstTick = Find.TickManager.TicksGame;
                    TriggerPsychiatricOutburst(target, data, escapedFromRestraints: true);
                }
                else
                {
                    data.RestraintState = RestraintState.None;
                    data.RestraintIntegrity = 1f;
                }
            }
        }

        public static void TriggerPsychiatricOutburst(Pawn target, PatientData data, bool escapedFromRestraints)
        {
            if (target == null || target.Dead || target.Downed || !target.Spawned) return;
            if (data != null)
            {
                data.RestraintState = RestraintState.LooseOutburst;
                data.LastOutburstTick = Find.TickManager.TicksGame;
            }

            MentalStateDef state = DefDatabase<MentalStateDef>.GetNamedSilentFail("Tantrum") ?? MentalStateDefOf.Berserk;
            if (state != null && target.mindState?.mentalStateHandler != null && !target.InMentalState)
            {
                target.mindState.mentalStateHandler.TryStartMentalState(
                    state,
                    reason: "HospitalPsychiatricOutburstReason".Translate(),
                    forced: true);
            }

            string msgKey = escapedFromRestraints ? "HospitalRestraintEscapeMessage" : "HospitalPsychiatricOutburstMessage";
            Messages.Message(msgKey.Translate(target.NameFullColored), target, MessageTypeDefOf.ThreatSmall);
        }

        public static void ApplyCalmingShot(Pawn worker, Pawn target, Thing shot)
        {
            if (target == null || target.Dead || target.health == null) return;
            HediffDef sedDef = PharmacyUtility.CalmingSedationDef;
            if (sedDef != null)
            {
                float targetSeverity = Mathf.Clamp(HospitalMod.Settings.CalmingShotDurationHours / 12f, 0.33f, 3.0f);
                Hediff existing = target.health.hediffSet.GetFirstHediffOfDef(sedDef);
                if (existing != null)
                {
                    existing.Severity = targetSeverity;
                }
                else
                {
                    Hediff added = target.health.AddHediff(sedDef);
                    if (added != null) added.Severity = targetSeverity;
                }
            }

            if (target.InMentalState && target.MentalState != null)
            {
                target.MentalState.RecoverFromState();
            }

            if (target.IsPatient(out HospitalMapComponent hospital) && hospital.GetPatientData(target, out PatientData data) && data != null)
            {
                if (IsRestrained(target))
                {
                    data.RestraintState = RestraintState.Sedated;
                }
                else if (data.RestraintState == RestraintState.LooseOutburst)
                {
                    data.RestraintState = RestraintState.None;
                }

                if (shot != null)
                {
                    float markup = 1f + HospitalMod.Settings.SupplyMarkupPercent;
                    float cost = Mathf.Clamp(shot.MarketValue * 1.25f, 20f, 120f) * markup;
                    target.AddToBill(hospital, cost);
                }
            }

            PharmacyUtility.ConsumeOne(shot);

            if (target.Map != null)
            {
                MoteMaker.ThrowText(target.DrawPos, target.Map, "HospitalFloatCalmingShot".Translate(), new Color(0.35f, 0.88f, 0.94f), 3.2f);
                HospitalVisualOverlay.TryEmitBubble(target, HospitalBubbleType.Happy);
            }
        }

        public static void TightenRestraints(Pawn worker, Building_HospitalRestraintBed bed)
        {
            if (bed == null || !bed.Spawned) return;
            bed.RestraintIntegrity = 1f;
            if (bed.RestrainedPawn != null && bed.Map != null)
            {
                HospitalMapComponent hospital = bed.Map.GetComponent<HospitalMapComponent>();
                if (hospital != null && hospital.GetPatientData(bed.RestrainedPawn, out PatientData data) && data != null)
                {
                    data.RestraintIntegrity = 1f;
                }
                MoteMaker.ThrowText(bed.DrawPos, bed.Map, "HospitalFloatRestraintsChecked".Translate(), new Color(0.55f, 0.85f, 0.95f), 2.5f);
            }
        }

        public static void TickContainment(Map map, HospitalMapComponent hospital)
        {
            if (!IsEnabled || map == null) return;
            ThingDef def = RestraintBedDef;
            if (def == null) return;

            List<Building> beds = map.listerBuildings.AllBuildingsColonistOfDef(def);
            if (beds != null)
            {
                // Called every 500 ticks (~120 times/day = 5 times/in-game hour)
                float baseWearPerTick = 0.032f * HospitalMod.Settings.RestraintWearRateMultiplier;

                for (int i = 0; i < beds.Count; i++)
                {
                    if (!(beds[i] is Building_HospitalRestraintBed bed) || !bed.Spawned) continue;
                    Pawn occ = bed.RestrainedPawn;
                    if (occ == null) continue;

                    if (occ.Dead || occ.Destroyed || occ.CurrentBed() != bed || !IsRestrained(occ))
                    {
                        ReleaseFromRestraints(bed, occ, escaped: false);
                        continue;
                    }

                    bool sedated = IsSedated(occ);
                    if (!sedated)
                    {
                        bed.RestraintIntegrity = Mathf.Max(0f, bed.RestraintIntegrity - baseWearPerTick);
                    }

                    if (hospital != null && hospital.GetPatientData(occ, out PatientData data) && data != null)
                    {
                        data.RestraintState = sedated ? RestraintState.Sedated : RestraintState.RestrainedAgitated;
                        data.RestraintIntegrity = bed.RestraintIntegrity;
                        data.Stage = PatientStage.Restrained;
                    }

                    // Escalating escape chance when straps are worn and patient is not sedated
                    if (!sedated && bed.RestraintIntegrity < 0.35f)
                    {
                        float escapeChance = Mathf.Lerp(0.06f, 0.45f, (0.35f - bed.RestraintIntegrity) / 0.35f);
                        if (bed.RestraintIntegrity <= 0.01f || Rand.Chance(escapeChance))
                        {
                            ReleaseFromRestraints(bed, occ, escaped: true);
                        }
                    }
                }
            }

            // Check unrestrained Rehab patients who require restraint beds for withdrawal outbursts
            if (hospital?.Patients != null && HasAnyRestraintBed(map))
            {
                int now = Find.TickManager.TicksGame;
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    PatientData d = pair.Value;
                    if (p == null || d == null || d.Dismissed || p.Dead || p.Downed || !p.Spawned) continue;
                    if (d.Type != PatientType.Rehab || !d.NeedsRestraintBed) continue;

                    if (p.InBed() && p.CurrentBed() is Building_HospitalRestraintBed rBed && !IsRestrained(p) && rBed.RestrainedPawn == null)
                    {
                        // Auto-secure newly arrived detox patient who laid down in a restraint bed
                        RestrainPawnInBed(p, rBed);
                        continue;
                    }

                    if (!IsRestrained(p) && !IsSedated(p) && !p.InMentalState && now - d.LastOutburstTick > 10000)
                    {
                        if (Rand.Chance(0.04f))
                        {
                            TriggerPsychiatricOutburst(p, d, escapedFromRestraints: false);
                        }
                    }
                }
            }
        }
    }

    public class WorkGiver_AdministerCalmingShot : WorkGiver_Scanner
    {
        private static JobDef calmingJobDef;

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!PsychiatricContainmentUtility.IsEnabled) return true;
            if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return true;
            if (PharmacyUtility.CalmingShotDef == null) return true;
            return pawn.Map.listerThings.ThingsOfDef(PharmacyUtility.CalmingShotDef).Count == 0;
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null || PsychiatricContainmentUtility.RestraintBedDef == null) yield break;
            List<Building> beds = pawn.Map.listerBuildings.AllBuildingsColonistOfDef(PsychiatricContainmentUtility.RestraintBedDef);
            if (beds == null) yield break;

            for (int i = 0; i < beds.Count; i++)
            {
                if (beds[i] is Building_HospitalRestraintBed bed && bed.RestrainedPawn != null && !bed.RestrainedPawn.Dead)
                {
                    if (PsychiatricContainmentUtility.IsSedationExpiring(bed.RestrainedPawn))
                    {
                        yield return bed.RestrainedPawn;
                    }
                }
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn target) || target == pawn || target.Dead || !target.Spawned) return false;
            if (!PsychiatricContainmentUtility.IsRestrained(target) && !forced) return false;
            if (!PsychiatricContainmentUtility.IsSedationExpiring(target) && !forced) return false;
            if (!pawn.CanReserveAndReach(target, PathEndMode.Touch, Danger.Some, 1, -1, null, forced)) return false;
            return PharmacyUtility.FindClosestItem(pawn, PharmacyUtility.CalmingShotDef) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn target)) return null;
            Thing shot = PharmacyUtility.FindClosestItem(pawn, PharmacyUtility.CalmingShotDef);
            if (shot == null) return null;
            calmingJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_AdministerCalmingShot");
            if (calmingJobDef == null) return null;

            Job job = JobMaker.MakeJob(calmingJobDef, target, shot);
            job.count = 1;
            return job;
        }
    }

    public class JobDriver_AdministerCalmingShot : JobDriver
    {
        private Pawn Target => (Pawn)job.targetA.Thing;
        private Thing Shot => job.targetB.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Target, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(Shot, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOnDestroyedOrNull(TargetIndex.B);
            this.FailOn(() => Target.Dead);

            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(80).WithProgressBarToilDelay(TargetIndex.A);

            Toil apply = new Toil();
            apply.initAction = delegate
            {
                PsychiatricContainmentUtility.ApplyCalmingShot(pawn, Target, Shot);
            };
            apply.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return apply;
        }
    }

    public class WorkGiver_TightenRestraints : WorkGiver_Scanner
    {
        private static JobDef tightenJobDef;

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!PsychiatricContainmentUtility.IsEnabled) return true;
            if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return true;
            return !PsychiatricContainmentUtility.HasAnyRestraintBed(pawn.Map);
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null || PsychiatricContainmentUtility.RestraintBedDef == null) yield break;
            List<Building> beds = pawn.Map.listerBuildings.AllBuildingsColonistOfDef(PsychiatricContainmentUtility.RestraintBedDef);
            if (beds == null) yield break;

            for (int i = 0; i < beds.Count; i++)
            {
                if (beds[i] is Building_HospitalRestraintBed bed && bed.RestrainedPawn != null && !bed.RestrainedPawn.Dead)
                {
                    if (bed.RestraintIntegrity < 0.70f && !PsychiatricContainmentUtility.IsSedated(bed.RestrainedPawn))
                    {
                        yield return bed;
                    }
                }
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_HospitalRestraintBed bed) || !bed.Spawned || bed.RestrainedPawn == null || bed.RestrainedPawn.Dead) return false;
            if (bed.RestraintIntegrity >= 0.70f && !forced) return false;
            return pawn.CanReserveAndReach(bed, PathEndMode.Touch, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_HospitalRestraintBed bed)) return null;
            tightenJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_TightenRestraints");
            if (tightenJobDef == null) return null;
            return JobMaker.MakeJob(tightenJobDef, bed);
        }
    }

    public class JobDriver_TightenRestraints : JobDriver
    {
        private Building_HospitalRestraintBed Bed => (Building_HospitalRestraintBed)job.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Bed, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(() => Bed.RestrainedPawn == null || Bed.RestrainedPawn.Dead);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(110).WithProgressBarToilDelay(TargetIndex.A);

            Toil done = new Toil();
            done.initAction = delegate
            {
                PsychiatricContainmentUtility.TightenRestraints(pawn, Bed);
            };
            done.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return done;
        }
    }

    /// <summary>
    /// Security staff (or Wardens) non-lethally subdue patients in psychiatric outburst,
    /// grieving companions in outburst, or colonists having a mental break (when enabled)
    /// and escort them to a Restraint Bed (or calm companions down cleanly).
    /// </summary>
    public class WorkGiver_SubdueOutburst : WorkGiver_Scanner
    {
        private static JobDef subdueJobDef;

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!PsychiatricContainmentUtility.IsEnabled && !CompanionUtility.IsEnabled && !HospitalStaffSchedule.IsEnabled) return true;
            if (pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return true;

            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital != null && HospitalStaffSchedule.IsEnabled && !forced)
            {
                HospitalStaffRole role = hospital.StaffSchedule.GetCurrentRole(pawn, pawn.Map);
                if (role != HospitalStaffRole.None && role != HospitalStaffRole.Security)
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

            if ((PsychiatricContainmentUtility.IsEnabled || HospitalStaffSchedule.IsEnabled) && hospital?.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    PatientData d = pair.Value;
                    if (p == null || p.Dead || !p.Spawned || d == null || d.Dismissed) continue;
                    if (PsychiatricContainmentUtility.IsRestrained(p)) continue;
                    if (p.InMentalState || d.RestraintState == RestraintState.LooseOutburst)
                    {
                        yield return p;
                    }
                }
            }

            if ((CompanionUtility.IsEnabled || HospitalStaffSchedule.IsEnabled) && hospital?.Companions != null)
            {
                foreach (var pair in hospital.Companions)
                {
                    Pawn c = pair.Key;
                    if (c == null || c.Dead || !c.Spawned || pair.Value == null) continue;
                    if (c.InMentalState || pair.Value.InGriefOutburst)
                    {
                        yield return c;
                    }
                }
            }

            if (PsychiatricContainmentUtility.IsEnabled && HospitalMod.Settings.AllowRestrainColonists && PsychiatricContainmentUtility.HasAnyRestraintBed(pawn.Map))
            {
                List<Pawn> colonists = pawn.Map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn col = colonists[i];
                    if (col != null && col != pawn && !col.Dead && col.InMentalState && !PsychiatricContainmentUtility.IsRestrained(col))
                    {
                        yield return col;
                    }
                }
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn target) || target == pawn || target.Dead || !target.Spawned) return false;
            if (PsychiatricContainmentUtility.IsRestrained(target)) return false;
            return pawn.CanReserveAndReach(target, PathEndMode.Touch, Danger.Deadly, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn target)) return null;
            subdueJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_SubdueAndRestrain");
            if (subdueJobDef == null) return null;

            Building_HospitalRestraintBed bed = PsychiatricContainmentUtility.IsEnabled
                ? PsychiatricContainmentUtility.FindFreeRestraintBed(pawn.Map, target, pawn)
                : null;
            Job job = bed != null
                ? JobMaker.MakeJob(subdueJobDef, target, bed)
                : JobMaker.MakeJob(subdueJobDef, target);
            job.count = 1;
            return job;
        }
    }

    public class JobDriver_SubdueAndRestrain : JobDriver
    {
        private Pawn Target => (Pawn)job.targetA.Thing;
        private Building_HospitalRestraintBed RestraintBed => job.targetB.Thing as Building_HospitalRestraintBed;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            bool ok = pawn.Reserve(Target, job, 1, -1, null, errorOnFailed);
            if (ok && RestraintBed != null)
            {
                ok = pawn.Reserve(RestraintBed, job, 1, -1, null, errorOnFailed);
            }
            return ok;
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(() => Target.Dead);
            AddFinishAction(condition =>
            {
                if (condition != JobCondition.Succeeded && pawn?.carryTracker?.CarriedThing != null)
                {
                    pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
                }
            });

            Toil chaseToil = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return chaseToil;

            // Engage non-lethal physical takedown: if target is resisting / in aggressive mental break
            // and still standing, Security fights them hand-to-hand with blunt/stun strikes until downed or subdued!
            int strikesLanded = 0;
            Toil subdueFight = ToilMaker.MakeToil("HospitalSubdueFight");
            subdueFight.initAction = delegate
            {
                pawn.pather?.StopDead();
                strikesLanded = 0;
            };
            subdueFight.tickAction = delegate
            {
                Pawn target = Target;
                if (target == null || target.Dead)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                // Target is already downed or no longer in mental state -> proceed to restrain/calm
                if (target.Downed || !target.InMentalState)
                {
                    ReadyForNextToil();
                    return;
                }

                // Chase if target moved out of melee reach
                if (!pawn.Position.AdjacentTo8WayOrInside(target.Position))
                {
                    JumpToToil(chaseToil);
                    return;
                }

                pawn.rotationTracker?.FaceTarget(target);

                if (pawn.IsHashIntervalTick(32))
                {
                    strikesLanded++;
                    bool aggressive = target.InAggroMentalState;

                    if (aggressive || strikesLanded >= 2)
                    {
                        // Real hand-to-hand non-lethal takedown strike (blunt bruise + stun)
                        DamageInfo blunt = new DamageInfo(DamageDefOf.Blunt, Rand.Range(4f, 7f), 0f, -1f, pawn);
                        blunt.SetAllowDamagePropagation(false);
                        target.TakeDamage(blunt);

                        DamageInfo stun = new DamageInfo(DamageDefOf.Stun, 8f, 0f, -1f, pawn);
                        target.TakeDamage(stun);

                        // Animate melee lunge & combat feedback
                        pawn.Drawer?.Notify_MeleeAttackOn(target);
                        if (target.Downed || strikesLanded >= 4)
                        {
                            // Apply brief non-lethal knockdown shock if still standing after 4 clean takedown hits
                            if (!target.Downed && HediffDefOf.Anesthetic != null)
                            {
                                Hediff shock = HediffMaker.MakeHediff(HediffDefOf.Anesthetic, target);
                                shock.Severity = 0.45f;
                                target.health?.AddHediff(shock);
                            }
                            ReadyForNextToil();
                            return;
                        }
                    }
                    else
                    {
                        // First attempt on non-aggressive mental break: hold steady and try verbal/physical calm
                        target.pather?.StopDead();
                        if (Rand.Chance(0.45f))
                        {
                            ReadyForNextToil();
                            return;
                        }
                    }
                }
            };
            subdueFight.defaultCompleteMode = ToilCompleteMode.Never;
            yield return subdueFight;

            Toil subdue = new Toil();
            subdue.initAction = delegate
            {
                Pawn target = Target;
                if (target == null || target.Dead) return;

                // Definitively end the mental break (Reset clears states that RecoverFromState can miss)
                if (target.mindState?.mentalStateHandler != null && target.InMentalState)
                {
                    target.mindState.mentalStateHandler.Reset();
                }
                target.jobs?.StopAll(ifLayingKeepLaying: false);

                // Brief calming buffer so low-mood patients don't immediately re-break 1 second later
                if (PharmacyUtility.CalmingSedationDef != null && target.health?.hediffSet != null
                    && !target.health.hediffSet.HasHediff(PharmacyUtility.CalmingSedationDef))
                {
                    Hediff calm = HediffMaker.MakeHediff(PharmacyUtility.CalmingSedationDef, target);
                    calm.Severity = 0.35f;
                    target.health.AddHediff(calm);
                }

                HospitalMapComponent hospital = Map?.GetComponent<HospitalMapComponent>();
                if (hospital != null && hospital.Companions.TryGetValue(target, out CompanionData cData) && cData != null)
                {
                    cData.InGriefOutburst = false;
                    cData.ShouldLeave = true;
                    MoteMaker.ThrowText(target.DrawPos, Map, "HospitalFloatSubduedNonLethal".Translate(), new Color(0.55f, 0.85f, 1f), 3.5f);
                    EndJobWith(JobCondition.Succeeded);
                    return;
                }

                if (RestraintBed == null || !RestraintBed.Spawned)
                {
                    if (hospital != null && hospital.GetPatientData(target, out PatientData pData) && pData != null)
                    {
                        pData.RestraintState = RestraintState.None;
                    }
                    MoteMaker.ThrowText(target.DrawPos, Map, "HospitalFloatSubduedNonLethal".Translate(), new Color(0.55f, 0.85f, 1f), 3.5f);
                    EndJobWith(JobCondition.Succeeded);
                }
            };
            subdue.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return subdue;

            // If we have a restraint bed, carry target and secure them inside
            yield return Toils_Haul.StartCarryThing(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);

            Toil lockInBed = new Toil();
            lockInBed.initAction = delegate
            {
                Pawn target = Target;
                Building_HospitalRestraintBed bed = RestraintBed;
                if (pawn.carryTracker.CarriedThing == target)
                {
                    pawn.carryTracker.TryDropCarriedThing(bed.Position, ThingPlaceMode.Direct, out _);
                }
                if (target != null && !target.Dead && bed != null && bed.Spawned)
                {
                    PsychiatricContainmentUtility.RestrainPawnInBed(target, bed);
                }
            };
            lockInBed.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return lockInBed;
        }
    }
}
