using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;
#if RW15
// 1.6 renamed ActiveDropPodInfo to ActiveTransporterInfo. Same shape, same members.
using ActiveTransporterInfo = RimWorld.ActiveDropPodInfo;
#endif

namespace Hospital
{
    // modified IncidentWorker_VisitorGroup
    public class IncidentWorker_PatientArrives : IncidentWorker
    {
        public override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = (Map)parms.target;
            return IncidentHelper.CanSpawnPatient(map);
        }
        
        public override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (!IncidentHelper.CanSpawnPatient(map))
            {
                return false;
            }
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            bool allowHidden = HospitalMod.Settings.AllowHiddenNeutralFactions;
            HospitalCharter charter = HospitalCharterUtility.GetActiveCharter(hospital);
            bool allowTruce = (hospital.Specializations != null && hospital.Specializations.AllowsTrucePatients())
                || charter == HospitalCharter.NeutralSanctuary
                || charter == HospitalCharter.WarHospital;
            List<Faction> potentialPatientFactions = Find.FactionManager.AllFactions
                .Where(f => !f.IsPlayer
                    && !f.defeated
                    && (!f.Hidden || allowHidden)
                    && (f.AllyOrNeutralTo(Faction.OfPlayer) || (allowTruce && !f.def.permanentEnemy))
                    && f.def.humanlikeFaction
                    && !f.def.defName.ToUpper().Contains("VREA")
                    && hospital.IsFactionAllowed(f.def))
                .ToList();
            if (potentialPatientFactions.Count == 0)
            {
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] PatientArrives aborted: 0 eligible neutral/allied humanlike factions (allowHidden={allowHidden}).");
                }
                return false;
            }

            HashSet<Faction> activeFactions = new HashSet<Faction>();
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
            {
                if (p.Dead || p.IsPrisoner || p.Downed || p.InContainerEnclosed || PatientUtility.IsFogged(p))
                {
                    continue;
                }
                if (p.InAggroMentalState && !hospital.AcceptDanger)
                {
                    if (HospitalMod.Settings.EnableDebugLogging)
                    {
                        Log.Message($"[Hospital] PatientArrives aborted: pawn '{p.LabelShort}' is in aggro mental state ({p.MentalStateDef?.defName}) and AcceptDanger=false.");
                    }
                    return false; // not a good idea to visit now :)
                }
                if (p.Faction != null)
                {
                    activeFactions.Add(p.Faction);
                }
            }

            // remove all factions that could get hostile with a pawn on the map - or if the player currently has hostile pawns visiting
            // (skipped when AcceptDanger is enabled or under War Hospital charter, which treats rival combatants simultaneously)
            if (!hospital.AcceptDanger && charter != HospitalCharter.WarHospital)
            {
                potentialPatientFactions.RemoveAll(faction =>
                    activeFactions.Any(f => f.HostileTo(Faction.OfPlayer) || f.HostileTo(faction)));
            }

            if (potentialPatientFactions.Count == 0)
            {
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message("[Hospital] PatientArrives aborted: all eligible factions filtered out because a hostile faction is currently on the map (AcceptDanger=false).");
                }
                return false;
            }

            int freeSlots = hospital.FreePatientSlots();
            if (freeSlots <= 0)
            {
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] PatientArrives aborted: 0 free patient slots (beds={hospital.BedCount()}, maxCapacity={hospital.MaxPatientCapacity()}).");
                }
                return false;
            }

            int patientsToSpawn = CalculatePatientCount(freeSlots);
            List<Pawn> spawnedPawns = new List<Pawn>(patientsToSpawn);
            List<PatientData> spawnedData = new List<PatientData>(patientsToSpawn);

            for (int i = 0; i < patientsToSpawn; i++)
            {
                Pawn pawn = TryGenerateValidPatient(potentialPatientFactions, out Faction chosenFaction);
                if (pawn == null)
                {
                    if (HospitalMod.Settings.EnableDebugLogging)
                    {
                        Log.Message("[Hospital] PatientArrives: failed to generate a bleeding non-VREA pawn after max attempts.");
                    }
                    continue;
                }

                parms.faction = chosenFaction;
                PatientData patient = SpawnPatient(map, pawn, hospital);
                var lordPawns = new List<Pawn> { pawn };
                LordMaker.MakeNewLord(chosenFaction, CreateLordJob(parms, lordPawns), map, lordPawns);
                spawnedPawns.Add(pawn);
                spawnedData.Add(patient);
            }

            if (spawnedPawns.Count == 0)
            {
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message("[Hospital] PatientArrives aborted: 0 valid pawns could be generated.");
                }
                return false;
            }

            if (HospitalMod.Settings.EnableDebugLogging)
            {
                Log.Message($"[Hospital] PatientArrives spawned {spawnedPawns.Count} patient(s) (target={patientsToSpawn}, freeSlots={freeSlots}).");
            }

            if (spawnedPawns.Count == 1)
            {
                Pawn pawn = spawnedPawns[0];
                PatientData d0 = spawnedData[0];
                string diagnosis = d0.Diagnosis;
                TaggedString text = def.letterText.Formatted(pawn.Named("PAWN"), diagnosis).AdjustedFor(pawn);
                TaggedString title = d0.IsRoyal
                    ? "HospitalRoyalArrivedTitle".Translate(HospitalRoyaltyUtility.GetRoyalTitleLabel(pawn, d0), pawn.LabelShortCap)
                    : (d0.IsVip
                        ? "HospitalVipArrivedTitle".Translate(pawn.LabelShortCap)
                        : def.letterLabel.Formatted(pawn.Named("PAWN")).AdjustedFor(pawn));
                if (d0.IsRoyal)
                {
                    bool needsFullRoyal = HospitalRoyaltyUtility.RequiresFullRoyalSuite(d0);
                    text += "\n\n" + (needsFullRoyal
                        ? "HospitalRoyalHighTitleArrivalNote".Translate(HospitalRoyaltyUtility.GetRoyalTitleLabel(pawn, d0))
                        : "HospitalRoyalLowTitleArrivalNote".Translate(HospitalRoyaltyUtility.GetRoyalTitleLabel(pawn, d0)));
                }
                else if (d0.IsVip)
                {
                    text += "\n\n" + "HospitalVipArrivalNote".Translate();
                }
                if (pawn.Faction != null && pawn.Faction.HostileTo(Faction.OfPlayer))
                {
                    text += "\n\n" + "HospitalTrucePatientArrivalNote".Translate(pawn.Faction.Name);
                }
                if (HospitalMod.Settings.ShowMessageAtArrival)
                {
                    Messages.Message(title + ": " + text, pawn, MessageTypeDefOf.PositiveEvent);
                }
                else
                {
                    SendStandardLetter(title, text, LetterDefOf.PositiveEvent, parms, pawn);
                }
            }
            else
            {
                StringBuilder details = new StringBuilder();
                for (int i = 0; i < spawnedPawns.Count; i++)
                {
                    if (i > 0) details.AppendLine();
                    details.Append("- ").Append(spawnedPawns[i].NameFullColored).Append(": ").Append(spawnedData[i].Diagnosis);
                }
                TaggedString title = "MultiplePatientsArrivedLabel".Translate(spawnedPawns.Count);
                TaggedString text = "MultiplePatientsArrivedText".Translate(spawnedPawns.Count, details.ToString());
                if (HospitalMod.Settings.ShowMessageAtArrival)
                {
                    Messages.Message(title, new LookTargets(spawnedPawns), MessageTypeDefOf.PositiveEvent);
                }
                else
                {
                    SendStandardLetter(title, text, LetterDefOf.PositiveEvent, parms, spawnedPawns);
                }
            }

            return true;
        }

        private static int CalculatePatientCount(int freeBeds)
        {
            float avg = HospitalMod.Settings.AveragePatientsPerArrival;
            if (avg <= 1f || freeBeds <= 1)
            {
                return 1;
            }

            int maxAllowed = Math.Min(freeBeds, Mathf.CeilToInt(avg * 2f));
            int sampled = Mathf.RoundToInt(Rand.Gaussian(avg, avg * 0.35f));
            return Mathf.Clamp(sampled, 1, maxAllowed);
        }

        private static Pawn TryGenerateValidPatient(List<Faction> factions, out Faction chosenFaction)
        {
            const int maxAttempts = 20;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                chosenFaction = factions.RandomElement();
                Pawn pawn = IncidentHelper.GeneratePawn(chosenFaction);
                if (!pawn.kindDef.defName.Contains("VREA") && pawn.health.CanBleed)
                {
                    return pawn;
                }
                // if for some reason we got an android or any other weird creature, retry
            }
            chosenFaction = null;
            return null;
        }

        protected virtual PatientData SpawnPatient(Map map, Pawn pawn)
        {
            return SpawnPatient(map, pawn, map.GetComponent<HospitalMapComponent>());
        }

        protected virtual PatientData SpawnPatient(Map map, Pawn pawn, HospitalMapComponent hospital)
        {
            IncidentHelper.SetUpNewPatient(pawn);
            PatientType type = (PatientType)Rand.Range(1, hospital.AcceptSurgery ? 4 : 3);
            bool hasPsychWard = (HospitalMod.Settings.EnableRoomTiersAndWards
                    && hospital.HasBedMatching(requiredWard: HospitalWardType.PsychiatricRehab))
                || PsychiatricContainmentUtility.HasAnyRestraintBed(map);
            if (hasPsychWard && Rand.Chance(0.18f))
            {
                type = PatientType.Rehab;
            }
            PatientData data = new PatientData(GenDate.TicksGame, pawn.MarketValue, pawn.needs.mood.curLevelInt, type);
            if (type == PatientType.Rehab && PsychiatricContainmentUtility.HasAnyRestraintBed(map))
            {
                data.NeedsRestraintBed = true;
            }
            if (HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                bool assignedRoyal = HospitalRoyaltyUtility.TryAssignRoyalPatient(pawn, data, map, hospital);
                if (!assignedRoyal)
                {
                    VipAttractivenessBreakdown vip = HospitalBeautyUtility.ComputeVipAttractiveness(map, hospital);
                    if (vip.HasVipSuite && vip.TotalChance > 0f && Rand.Chance(vip.TotalChance))
                    {
                        data.IsVip = true;
                    }
                }
            }
            if (hospital.CharityProgram != null && hospital.CharityProgram.CanAcceptAsCharity(hospital, type, data.IsVip))
            {
                data.IsCharityPatient = true;
            }
            IntVec3 loc = IncidentHelper.ResolveArrivalLandingCell(map, hospital);

            // Spawn the pawn on the map first so it has a valid Map while we apply damage/disease.
            // Damaging an unspawned pawn (pawn.Map == null) collides with hediff comps and other
            // mods' patches that dereference pawn.Map (sound makers, FleckMaker, CompPostPostAdd, ...).
            GenSpawn.Spawn(pawn, loc, map);
            PatientUtility.DamagePawn(pawn, data, hospital);

            // Now scoop the (already damaged) pawn back into a drop pod for the arrival animation.
            if (pawn.Spawned) pawn.DeSpawn();
            var activeDropPodInfo = new ActiveTransporterInfo();
            activeDropPodInfo.innerContainer.TryAdd(pawn, 1);
            activeDropPodInfo.openDelay = 60;
            activeDropPodInfo.leaveSlag = false;
            activeDropPodInfo.despawnPodBeforeSpawningThing = true;
            activeDropPodInfo.spawnWipeMode = WipeMode.Vanish;
            DropPodUtility.MakeDropPodAt(loc, map, activeDropPodInfo);

            hospital.PatientArrived(pawn, data);
            // this hack is needed to cancel the current patient goes to bed job and start a new one
            pawn.jobs.StopAll();
            pawn.jobs.JobTrackerTick();
            pawn.foodRestriction = new Pawn_FoodRestrictionTracker(pawn)
            {
                CurrentFoodPolicy = hospital.PatientFoodPolicy
            };
            if (data.IsCharityPatient && hospital.CharityProgram != null)
            {
                hospital.CharityProgram.ApplyCharityPolicies(pawn);
            }
            if (CompanionUtility.IsEnabled)
            {
                CompanionUtility.TrySpawnCompanionFor(map, hospital, pawn, data);
            }
            return data;
        }
        
        protected virtual LordJob_VisitColonyAsPatient CreateLordJob(IncidentParms parms, List<Pawn> pawns)
        {
            //RCellFinder.TryFindRandomSpotJustOutsideColony(pawns[0], out var result);
            return new LordJob_VisitColonyAsPatient(parms.faction);
        }
    }
}