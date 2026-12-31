using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Hospital
{
    public class CompanionData : IExposable
    {
        public Pawn Patient;
        public bool IsVip;
        public bool IsLovedOne;
        public string RelationLabel = "";
        public bool InGriefOutburst;
        public bool ShouldLeave;
        public int LeaveAfterTick = -1;
        public int LastVisitTick = -99999;
        public int LastStrollTick = -99999;
        public int LastVendingTick = -99999;

        public void ExposeData()
        {
            Scribe_References.Look(ref Patient, "patient");
            Scribe_Values.Look(ref IsVip, "isVip", false);
            Scribe_Values.Look(ref IsLovedOne, "isLovedOne", false);
            Scribe_Values.Look(ref RelationLabel, "relationLabel", "");
            Scribe_Values.Look(ref InGriefOutburst, "inGriefOutburst", false);
            Scribe_Values.Look(ref ShouldLeave, "shouldLeave", false);
            Scribe_Values.Look(ref LeaveAfterTick, "leaveAfterTick", -1);
            Scribe_Values.Look(ref LastVisitTick, "lastVisitTick", -99999);
            Scribe_Values.Look(ref LastStrollTick, "lastStrollTick", -99999);
            Scribe_Values.Look(ref LastVendingTick, "lastVendingTick", -99999);
        }
    }

    public class LordToil_Companion : LordToil
    {
        private static DutyDef companionDutyDef;
        private readonly IntVec3 chillSpot;

        public LordToil_Companion(IntVec3 spot)
        {
            chillSpot = spot;
        }

        public override void UpdateAllDuties()
        {
            companionDutyDef ??= DefDatabase<DutyDef>.GetNamedSilentFail("Hospital_Companion");
            DutyDef dutyDef = companionDutyDef ?? DutyDefOf.TravelOrLeave;
            for (int i = 0; i < lord.ownedPawns.Count; i++)
            {
                Pawn p = lord.ownedPawns[i];
                if (p?.mindState != null)
                {
                    p.mindState.duty = new PawnDuty(dutyDef, chillSpot);
                }
            }
        }
    }

    public class Trigger_CompanionShouldLeave : Trigger
    {
        public override bool ActivateOn(Lord lord, TriggerSignal signal)
        {
            if (signal.type != TriggerSignalType.Tick || lord?.Map == null) return false;
            if (Find.TickManager.TicksGame % 250 != 0) return false;

            HospitalMapComponent hospital = lord.Map.GetComponent<HospitalMapComponent>();
            if (hospital == null || lord.ownedPawns == null || lord.ownedPawns.Count == 0) return true;

            for (int i = 0; i < lord.ownedPawns.Count; i++)
            {
                Pawn comp = lord.ownedPawns[i];
                if (comp == null || comp.Dead) continue;
                if (!hospital.Companions.TryGetValue(comp, out CompanionData data) || data == null) return true;
                if (data.ShouldLeave) return true;
                if (data.LeaveAfterTick > 0 && Find.TickManager.TicksGame >= data.LeaveAfterTick) return true;

                Pawn patient = data.Patient;
                if (patient == null || patient.Destroyed || (!patient.Dead && !patient.IsPatient(out _)))
                {
                    if (!data.InGriefOutburst) return true;
                }
            }
            return false;
        }
    }

    public class LordJob_VisitColonyAsCompanion : LordJob
    {
        private IntVec3 chillSpot;

        public LordJob_VisitColonyAsCompanion()
        {
        }

        public LordJob_VisitColonyAsCompanion(IntVec3 chillSpot)
        {
            this.chillSpot = chillSpot;
        }

        public override StateGraph CreateGraph()
        {
            StateGraph graph = new StateGraph();
            LordToil_Companion stay = new LordToil_Companion(chillSpot);
            graph.AddToil(stay);

            LordToil_ExitMap exit = new LordToil_ExitMap(LocomotionUrgency.Walk, canDig: false, interruptCurrentJob: true);
            graph.AddToil(exit);

            Transition leaveTransition = new Transition(stay, exit);
            leaveTransition.AddTrigger(new Trigger_CompanionShouldLeave());
            leaveTransition.AddTrigger(new Trigger_BecamePlayerEnemy());
            leaveTransition.AddPreAction(new TransitionAction_EnsureHaveNearbyExitDestination());
            graph.AddTransition(leaveTransition);

            return graph;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref chillSpot, "chillSpot", IntVec3.Invalid);
        }
    }

    public static class CompanionUtility
    {
        public static bool IsEnabled => HospitalMod.Settings.EnableCompanions;

        public static bool IsVisitingHours(Map map)
        {
            if (map == null) return true;
            int hour = GenLocalDate.HourOfDay(map);
            int start = HospitalMod.Settings.VisitingHoursStart;
            int end = HospitalMod.Settings.VisitingHoursEnd;
            if (start == end) return true;
            if (start < end) return hour >= start && hour < end;
            return hour >= start || hour < end;
        }

        public static Pawn TrySpawnCompanionFor(Map map, HospitalMapComponent hospital, Pawn patient, PatientData patientData, bool forceSpawn = false)
        {
            if (map == null || hospital == null || patient == null || patientData == null) return null;
            if (!forceSpawn && !IsEnabled) return null;
            if (!forceSpawn && patientData.FromMassCasualty) return null;
            if (!forceSpawn && !Rand.Chance(HospitalMod.Settings.CompanionArrivalChance)) return null;

            Faction faction = patient.Faction;
            if (faction == null || faction == Faction.OfPlayer) return null;

            PawnKindDef kind = faction.RandomPawnKind() ?? PawnKindDefOf.SpaceRefugee;
            PawnGenerationRequest req = new PawnGenerationRequest(
                kind,
                faction,
                PawnGenerationContext.NonPlayer,
                map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false,
                mustBeCapableOfViolence: false,
                allowAddictions: false);

            Pawn companion = PawnGenerator.GeneratePawn(req);
            if (companion == null) return null;

            // Create a genuine direct RimWorld relation between patient and companion
            // (Never pass implied relations like Sibling/Kin to AddDirectRelation)
            PawnRelationDef relation = PickDirectRelation(patient, companion, out bool isLovedOne, out bool reverseDirection);
            if (relation != null && !relation.implied)
            {
                if (reverseDirection && companion.relations != null)
                {
                    companion.relations.AddDirectRelation(relation, patient);
                }
                else if (patient.relations != null)
                {
                    patient.relations.AddDirectRelation(relation, companion);
                }
            }

            IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(patient.Position, map, 3);
            if (!spawnCell.IsValid || !spawnCell.Standable(map))
            {
                spawnCell = patient.Position;
            }

            GenSpawn.Spawn(companion, spawnCell, map);
            if (companion.guest != null)
            {
                companion.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Guest);
            }

            CompanionData compData = new CompanionData
            {
                Patient = patient,
                IsVip = patientData.IsVip,
                IsLovedOne = isLovedOne,
                RelationLabel = relation != null ? relation.GetGenderSpecificLabelCap(companion) : "HospitalCompanionGenericLabel".Translate().ToString()
            };
            hospital.RegisterCompanion(companion, compData);

            IntVec3 chillSpot = patient.Position;
            Building spot = WaitingRoomUtility.FindBestWaitingSpotForCompanion(map);
            if (spot != null) chillSpot = spot.Position;

            List<Pawn> pawns = new List<Pawn> { companion };
            LordMaker.MakeNewLord(faction, new LordJob_VisitColonyAsCompanion(chillSpot), map, pawns);

            if (HospitalMod.Settings.EnableDebugLogging)
            {
                Log.Message($"[Hospital] Spawned companion '{companion.LabelShort}' ({compData.RelationLabel}, VIP={compData.IsVip}) for patient '{patient.LabelShort}'.");
            }
            return companion;
        }

        private static PawnRelationDef PickDirectRelation(Pawn patient, Pawn companion, out bool isLovedOne, out bool reverseDirection)
        {
            isLovedOne = true;
            reverseDirection = false;
            float roll = Rand.Value;
            if (roll < 0.35f && PawnRelationDefOf.Spouse != null && !PawnRelationDefOf.Spouse.implied)
            {
                return PawnRelationDefOf.Spouse;
            }
            if (roll < 0.60f && PawnRelationDefOf.Lover != null && !PawnRelationDefOf.Lover.implied)
            {
                return PawnRelationDefOf.Lover;
            }
            if (roll < 0.80f && PawnRelationDefOf.Fiance != null && !PawnRelationDefOf.Fiance.implied)
            {
                return PawnRelationDefOf.Fiance;
            }
            if (PawnRelationDefOf.Parent != null && !PawnRelationDefOf.Parent.implied)
            {
                // Ensure the older pawn is the parent
                float patientAge = patient?.ageTracker?.AgeBiologicalYearsFloat ?? 30f;
                float compAge = companion?.ageTracker?.AgeBiologicalYearsFloat ?? 30f;
                if (patientAge > compAge + 14f)
                {
                    reverseDirection = true; // companion's Parent is patient
                }
                return PawnRelationDefOf.Parent;
            }
            isLovedOne = false;
            return null;
        }

        public static void NotifyPatientDismissed(HospitalMapComponent hospital, Pawn patient)
        {
            if (hospital?.Companions == null || patient == null) return;
            foreach (var pair in hospital.Companions)
            {
                if (pair.Value != null && pair.Value.Patient == patient)
                {
                    pair.Value.ShouldLeave = true;
                }
            }
        }

        public static void NotifyPatientDied(Map map, HospitalMapComponent hospital, Pawn patient, PatientData patientData)
        {
            if (map == null || hospital?.Companions == null || patient == null) return;
            int now = Find.TickManager.TicksGame;

            foreach (var pair in hospital.Companions)
            {
                Pawn companion = pair.Key;
                CompanionData data = pair.Value;
                if (companion == null || data == null || data.Patient != patient || companion.Dead || !companion.Spawned) continue;

                // Evaluate grief outburst chance for loved ones modulated by alignment
                float outburstChance = 0f;
                if (HospitalMod.Settings.EnableCompanionGriefOutburst && data.IsLovedOne)
                {
                    outburstChance = 0.28f;
                    if (HospitalMod.Settings.EnableAlignmentSystem && hospital.Reputation != null)
                    {
                        HospitalAlignment primary = hospital.Reputation.Alignment;
                        if (primary == HospitalAlignment.Clandestine) outburstChance += 0.25f;
                        else if (primary == HospitalAlignment.Corporate) outburstChance += 0.14f;
                        else if (primary == HospitalAlignment.Altruistic) outburstChance -= 0.18f;
                    }
                    outburstChance = Mathf.Clamp(outburstChance, 0.05f, 0.75f);
                }

                if (outburstChance > 0f && Rand.Chance(outburstChance))
                {
                    TriggerGriefOutburst(map, companion, data, patient);
                }
                else
                {
                    // Grieve briefly then leave peacefully
                    data.LeaveAfterTick = now + 2500;
                    MoteMaker.ThrowText(companion.DrawPos, map, "HospitalCompanionGriefFloat".Translate(), new Color(0.85f, 0.55f, 0.55f), 4f);
                }
            }
        }

        public static void TriggerGriefOutburst(Map map, Pawn companion, CompanionData data, Pawn deceasedPatient)
        {
            if (map == null || companion == null || companion.Dead || companion.Downed || data == null) return;
            data.InGriefOutburst = true;
            data.LeaveAfterTick = Find.TickManager.TicksGame + 9000;

            MentalStateDef state = DefDatabase<MentalStateDef>.GetNamedSilentFail("Tantrum") ?? MentalStateDefOf.Berserk;
            if (state != null && companion.mindState?.mentalStateHandler != null)
            {
                companion.mindState.mentalStateHandler.TryStartMentalState(
                    state,
                    reason: "HospitalCompanionOutburstReason".Translate(deceasedPatient != null ? deceasedPatient.LabelShort : ""),
                    forced: true);
            }

            Messages.Message(
                "HospitalCompanionGriefOutburstMessage".Translate(companion.NameFullColored, deceasedPatient != null ? deceasedPatient.LabelShort : ""),
                companion,
                MessageTypeDefOf.ThreatSmall);
        }

        public static void TickCompanions(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital?.Companions == null || hospital.Companions.Count == 0) return;
            List<Pawn> toRemove = null;
            int now = Find.TickManager.TicksGame;

            foreach (var pair in hospital.Companions)
            {
                Pawn comp = pair.Key;
                CompanionData data = pair.Value;
                if (comp == null || comp.Dead || comp.Destroyed || (!comp.Spawned && comp.MapHeld != map))
                {
                    toRemove ??= new List<Pawn>();
                    toRemove.Add(comp);
                    continue;
                }

                // Clear grief outburst once mental state ends
                if (data != null && data.InGriefOutburst && !comp.InMentalState)
                {
                    data.InGriefOutburst = false;
                    data.ShouldLeave = true;
                }

                // VIP companions inside the VIP room receive automatic complimentary room snacks so they stay happy 24/7
                if (data != null && data.IsVip && comp.needs?.food != null && comp.needs.food.CurLevelPercentage < 0.45f)
                {
                    Room r = comp.GetRoom();
                    if (r != null && !r.PsychologicallyOutdoors)
                    {
                        comp.needs.food.CurLevelPercentage = Mathf.Min(1f, comp.needs.food.CurLevelPercentage + 0.45f);
                        HospitalVisualOverlay.TryEmitBubble(comp, HospitalBubbleType.Happy);
                    }
                }

                if (data != null && data.LeaveAfterTick > 0 && now >= data.LeaveAfterTick)
                {
                    data.ShouldLeave = true;
                }
            }

            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    hospital.Companions.Remove(toRemove[i]);
                }
            }
        }
    }

    public class JobGiver_HospitalCompanion : ThinkNode_JobGiver
    {
        private static JobDef visitJobDef;
        private static JobDef strollJobDef;
        private static JobDef vendingJobDef;
        private static ThingDef vendingThingDef;

        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn?.Map == null || pawn.Downed || pawn.InMentalState) return null;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital == null || !hospital.Companions.TryGetValue(pawn, out CompanionData data) || data == null)
            {
                return null;
            }

            int now = Find.TickManager.TicksGame;
            Pawn patient = data.Patient;

            // 0. Phase 5: If attending an active Hospital Funeral ceremony, follow the funeral vigil & reception!
            HospitalFuneralCeremony activeFuneral = hospital.Funerals?.ActiveCeremony;
            if (activeFuneral != null && activeFuneral.IsActive && activeFuneral.Attendees.Contains(pawn) && activeFuneral.Bier != null && activeFuneral.Bier.Spawned)
            {
                if (activeFuneral.Stage == FuneralCeremonyStage.PreparingBody
                    || activeFuneral.Stage == FuneralCeremonyStage.WaitingForAttendees
                    || activeFuneral.Stage == FuneralCeremonyStage.VigilInProgress
                    || activeFuneral.Stage == FuneralCeremonyStage.PostVigilDisposition)
                {
                    JobDef vigilJob = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_AttendFuneralVigil");
                    if (vigilJob != null)
                    {
                        IntVec3 seat = HospitalSanctuaryUtility.FindFreeSeatCellInRoom(activeFuneral.Bier.GetRoom(), pawn.Map, pawn);
                        if (!seat.IsValid) seat = CellFinder.RandomClosewalkCellNear(activeFuneral.Bier.Position, pawn.Map, 3);
                        return JobMaker.MakeJob(vigilJob, activeFuneral.Bier, seat);
                    }
                }
            }

            // 1. Hunger: buy snack/drink from Vending Machine (works for both standard and strolling VIP companions!)
            if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.72f && now - data.LastVendingTick > 6000)
            {
                Building_HospitalVendingMachine vm = FindNearestVendingMachine(pawn);
                if (vm != null)
                {
                    vendingJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_UseVendingMachine");
                    if (vendingJobDef != null)
                    {
                        data.LastVendingTick = now;
                        return JobMaker.MakeJob(vendingJobDef, vm);
                    }
                }
            }

            // 1b. Phase 5: Companions can visit the Hospital Sanctuary / Chapel to pray for their loved one
            if (HospitalSanctuaryUtility.IsEnabled && now - data.LastStrollTick > 10000 && Rand.Chance(0.18f))
            {
                Job pray = HospitalSanctuaryUtility.TryMakePrayJob(pawn);
                if (pray != null)
                {
                    data.LastStrollTick = now;
                    return pray;
                }
            }

            // 1c. Companions strolling the hospital can also soak in the Medical Spa (Hot Tub/Ofuro) or relax in the Sauna!
            if (now - data.LastStrollTick > 8000 && Rand.Chance(0.24f))
            {
                Job spaOrSauna = HospitalSpaUtility.TryMakeSpaOrSaunaJob(pawn);
                if (spaOrSauna != null)
                {
                    data.LastStrollTick = now;
                    return spaOrSauna;
                }
            }

            // 2. VIP Companion: stays in patient's VIP room 24/7 (with occasional hallway strolls)
            if (data.IsVip && patient != null && !patient.Dead && patient.Spawned)
            {
                if (now - data.LastStrollTick > 14000 && Rand.Chance(0.22f))
                {
                    Job stroll = TryMakeHallwayStrollJob(pawn, data, now);
                    if (stroll != null) return stroll;
                }

                if (patient.InBed() && pawn.CanReach(patient, PathEndMode.Touch, Danger.Some))
                {
                    visitJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_CompanionVisit");
                    if (visitJobDef != null)
                    {
                        return JobMaker.MakeJob(visitJobDef, patient);
                    }
                }
            }

            // 3. Standard Companion during Visiting Hours: visit patient in their room
            if (!data.IsVip
                && CompanionUtility.IsVisitingHours(pawn.Map)
                && patient != null && !patient.Dead && patient.Spawned && patient.InBed()
                && now - data.LastVisitTick > 4500
                && pawn.CanReach(patient, PathEndMode.Touch, Danger.Some))
            {
                visitJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_CompanionVisit");
                if (visitJobDef != null)
                {
                    data.LastVisitTick = now;
                    return JobMaker.MakeJob(visitJobDef, patient);
                }
            }

            // 4. Occasional hallway strolls to admire corridors, cleanliness & find vending machines
            if (now - data.LastStrollTick > 7500 && Rand.Chance(0.35f))
            {
                Job stroll = TryMakeHallwayStrollJob(pawn, data, now);
                if (stroll != null) return stroll;
            }

            // 5. Wait in Companion-friendly Waiting Room
            Building spot = WaitingRoomUtility.FindBestWaitingSpotForCompanion(pawn.Map);
            if (spot != null && spot.Position.DistanceToSquared(pawn.Position) > 36)
            {
                IntVec3 cell = CellFinder.RandomClosewalkCellNear(spot.Position, pawn.Map, 4);
                if (cell.IsValid && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some))
                {
                    Job goWait = JobMaker.MakeJob(JobDefOf.Goto, cell);
                    goWait.expiryInterval = 500;
                    return goWait;
                }
            }

            Job wait = JobMaker.MakeJob(JobDefOf.Wait, 300);
            wait.checkOverrideOnExpire = true;
            return wait;
        }

        private static Job TryMakeHallwayStrollJob(Pawn pawn, CompanionData data, int now)
        {
            Map map = pawn.Map;
            IntVec3 dest = IntVec3.Invalid;
            for (int tries = 0; tries < 10; tries++)
            {
                IntVec3 candidate = CellFinder.RandomClosewalkCellNear(pawn.Position, map, 18);
                if (!candidate.IsValid || !WheelchairUtility.IsIndoorHospitalFloor(candidate, map)) continue;
                if (pawn.CanReach(candidate, PathEndMode.OnCell, Danger.Some))
                {
                    dest = candidate;
                    break;
                }
            }
            if (!dest.IsValid) return null;

            strollJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_CompanionStroll");
            if (strollJobDef == null) return null;

            data.LastStrollTick = now;
            return JobMaker.MakeJob(strollJobDef, dest);
        }

        private static Building_HospitalVendingMachine FindNearestVendingMachine(Pawn pawn)
        {
            vendingThingDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_VendingMachine");
            if (vendingThingDef == null || pawn?.Map == null) return null;
            List<Building> list = pawn.Map.listerBuildings.AllBuildingsColonistOfDef(vendingThingDef);
            if (list == null || list.Count == 0) return null;

            Building_HospitalVendingMachine best = null;
            int bestDistSq = int.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is Building_HospitalVendingMachine vm) || !vm.Spawned || vm.IsBurning() || !vm.CanDispense) continue;
                int dSq = vm.Position.DistanceToSquared(pawn.Position);
                if (dSq < bestDistSq && dSq <= 2500 && pawn.CanReserveAndReach(vm, PathEndMode.InteractionCell, Danger.Some))
                {
                    bestDistSq = dSq;
                    best = vm;
                }
            }
            return best;
        }
    }

    public class JobDriver_CompanionVisit : JobDriver
    {
        private Pawn Patient => (Pawn)job.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(() => Patient.Dead || !Patient.Spawned);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil visit = Toils_General.Wait(600);
            visit.initAction = delegate
            {
                if (Patient != null && Patient.Spawned)
                {
                    HospitalVisualOverlay.TryEmitBubble(Patient, HospitalBubbleType.Happy);
                    HospitalVisualOverlay.TryEmitBubble(pawn, HospitalBubbleType.Happy);
                }
            };
            visit.defaultCompleteMode = ToilCompleteMode.Delay;
            yield return visit;
        }
    }

    public class JobDriver_CompanionStroll : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);

            Toil admire = new Toil();
            admire.initAction = delegate
            {
                if (pawn?.Map == null) return;
                float beauty = BeautyUtility.AverageBeautyPerceptible(pawn.Position, pawn.Map);
                Room r = pawn.GetRoom();
                float cleanliness = r != null ? r.GetStat(RoomStatDefOf.Cleanliness) : 0f;

                if (cleanliness < -0.5f || beauty < -1.5f)
                {
                    HospitalVisualOverlay.TryEmitBubble(pawn, HospitalBubbleType.Dirty);
                }
                else if (beauty >= 2.0f)
                {
                    HospitalVisualOverlay.TryEmitBubble(pawn, HospitalBubbleType.Beauty);
                }
            };
            admire.defaultCompleteMode = ToilCompleteMode.Delay;
            admire.defaultDuration = 180;
            yield return admire;
        }
    }
}
