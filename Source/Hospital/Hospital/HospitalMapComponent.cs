using System;
using System.Collections.Generic;
using System.Linq;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public class HospitalMapComponent : MapComponent
    {
        public Dictionary<Pawn, PatientData> Patients;
        private List<Pawn> _colonistsKeysWorkingList;
        private List<PatientData> _colonistsValuesWorkingList;
        
        public bool openForBusiness = false;
        public List<bool> openingHours = new System.Collections.Generic.List<bool>
        {
            false,false,false,false,false,false,false,true, //8
            false,false,false,true, //12
            false,false,false,true,//16
            false,false,false,true,//20
            false,false,false,false
        };
        public List<RecipeDef> refusedOperations = new List<RecipeDef>();
        public List<HediffDef> refusedDiseases = new List<HediffDef>();
        public List<FactionDef> refusedFactions = new List<FactionDef>();
        public FoodPolicy PatientFoodPolicy;
        public FoodPolicy PrivateFoodPolicy;
        public FoodPolicy VipFoodPolicy;
        public bool MassCasualties;
        public bool AcceptSurgery;
        public bool AcceptDanger;
        public bool CharityMode;
        public HospitalCharter Charter = HospitalCharter.Standard;
        public Pawn CurrentAssassinationTarget;
        public int AssassinationAlertExpiryTick;
        public int LastAlliedReinforcementTick = -1;
        public int AlliedDefenseActiveUntilTick = 0;
        public List<Pawn> GarrisonGuards = new List<Pawn>();
        public Faction GarrisonFaction;
        public HospitalReputation Reputation;
        public HospitalSpecializations Specializations;
        public HospitalAcademy Academy;
        public HospitalContracts Contracts;
        
        public HospitalMapComponent(Map map) : base(map)
        {
            Patients = new Dictionary<Pawn, PatientData>();
            PatientFoodPolicy = Current.Game.foodRestrictionDatabase.DefaultFoodRestriction();
            Reputation = new HospitalReputation();
            Specializations = new HospitalSpecializations();
            Academy = new HospitalAcademy();
            Contracts = new HospitalContracts();
        }
        
        public override void ExposeData()
        {
            base.ExposeData();
            openingHours ??= new System.Collections.Generic.List<bool>
            {
                false,false,false,false,false,false,false,true, //8
                false,false,false,true, //12
                false,false,false,true,//16
                false,false,false,true,//20
                false,false,false,false
            };
            refusedOperations ??= new List<RecipeDef>();
            refusedDiseases ??= new List<HediffDef>();
            refusedFactions ??= new List<FactionDef>();

            Scribe_Collections.Look(ref openingHours, "openingHours");
            Scribe_Collections.Look(ref refusedOperations, "refusedOperations");
            Scribe_Collections.Look(ref refusedDiseases, "refusedDiseases");
            Scribe_Collections.Look(ref refusedFactions, "refusedFactions");
            refusedOperations ??= new List<RecipeDef>();
            refusedDiseases ??= new List<HediffDef>();
            refusedFactions ??= new List<FactionDef>();
            Scribe_Values.Look(ref openForBusiness, "openForBusiness", false);
            Patients ??= new Dictionary<Pawn, PatientData>();
            // logNullErrors: false - a reference to a destroyed pawn is always saved as null, so a
            // patient that was lost without being removed (see RemoveLostPatients) used to log
            // "Null key while loading dictionary" on load. The null entry itself is just skipped.
            Scribe_Collections.Look(ref Patients, "patients", LookMode.Reference, LookMode.Deep, ref _colonistsKeysWorkingList, ref _colonistsValuesWorkingList, logNullErrors: false);
            Scribe_References.Look(ref PatientFoodPolicy, "PatientFoodPolicy");
            PatientFoodPolicy ??= Current.Game.foodRestrictionDatabase.DefaultFoodRestriction();
            Scribe_References.Look(ref PrivateFoodPolicy, "PrivateFoodPolicy");
            Scribe_References.Look(ref VipFoodPolicy, "VipFoodPolicy");
            Scribe_Values.Look(ref MassCasualties, "massCasualties", false);
            Scribe_Values.Look(ref AcceptSurgery, "acceptSurgery", true);
            Scribe_Values.Look(ref AcceptDanger, "AcceptDanger", false);
            Scribe_Values.Look(ref CharityMode, "charityMode", false);
            Scribe_Values.Look(ref Charter, "charter", HospitalCharter.Standard);
            Scribe_References.Look(ref CurrentAssassinationTarget, "currentAssassinationTarget");
            Scribe_Values.Look(ref AssassinationAlertExpiryTick, "assassinationAlertExpiryTick", 0);
            Scribe_Values.Look(ref LastAlliedReinforcementTick, "lastAlliedReinforcementTick", -1);
            Scribe_Values.Look(ref AlliedDefenseActiveUntilTick, "alliedDefenseActiveUntilTick", 0);
            Scribe_Collections.Look(ref GarrisonGuards, "garrisonGuards", LookMode.Reference);
            GarrisonGuards ??= new List<Pawn>();
            Scribe_References.Look(ref GarrisonFaction, "garrisonFaction");
            Scribe_Deep.Look(ref Reputation, "reputation");
            Reputation ??= new HospitalReputation();
            Scribe_Deep.Look(ref Specializations, "specializations");
            Specializations ??= new HospitalSpecializations();
            Scribe_Deep.Look(ref Academy, "academy");
            Academy ??= new HospitalAcademy();
            Scribe_Deep.Look(ref Contracts, "contracts");
            Contracts ??= new HospitalContracts();
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            int ticks = Find.TickManager.TicksGame;
            if (ticks % 2000 == 0)
            {
                RemoveLostPatients();
                AlliedGarrisonUtility.TickGarrisonMaintenance(map, this);
                Contracts?.TickContracts(map, this);
            }
            if (ticks % 500 == 0 && AlliedDefenseUtility.IsEnabled && ticks <= AlliedDefenseActiveUntilTick)
            {
                AlliedDefenseUtility.AdmitWoundedAlliedDefenders(map, this);
            }
        }

        // Safety net for patients that left without passing one of our hooks (kidnapped, carried
        // off the map, destroyed by another mod, ...). They would keep a bed reserved forever.
        private void RemoveLostPatients()
        {
            if (Patients.RemoveAll(pair => pair.Key == null || pair.Key.Destroyed || pair.Key.MapHeld != map) > 0)
            {
                MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
            }
        }

        // Finds the hospital a pawn is registered at, also when the pawn is not spawned
        // (carried, in a container, already off the map) and so has no Map of its own.
        public static HospitalMapComponent FindHospitalOf(Pawn pawn)
        {
            if (pawn == null) return null;
            foreach (var m in Find.Maps)
            {
                var hospital = m.GetComponent<HospitalMapComponent>();
                if (hospital != null && hospital.Patients.ContainsKey(pawn)) return hospital;
            }
            return null;
        }

        public bool IsOpen()
        {
            if (!openForBusiness) return false;
            return openingHours[GenLocalDate.HourOfDay(map)];
        }

        public void PatientArrived(Pawn pawn, PatientData data)
        {
            Patients.Add(pawn, data);
            MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
        }
        
        public void PatientLeaves(Pawn pawn)
        {
            if (Patients.TryGetValue(pawn, out var patientData) && !patientData.Dismissed)
            {
                bool charityCare = HospitalMod.Settings.EnableReputationSystem && CharityMode;
                float silver = charityCare ? 0f : PatientUtility.CalculateSilverToReceive(pawn, patientData, this);
                pawn.GetPatientRating(out float rating, this);

                // Goodwill and the departure message are not conditional on the bill. A patient
                // can legitimately owe nothing - an implant install inflicts no wound, so nothing
                // adds to their bill - and those patients used to walk out with no payment, no
                // goodwill and no message at all, which reads as the mod doing nothing.
                if (pawn.Faction != null)
                {
                    int goodwill = PatientUtility.CalculateGoodwillToGain(pawn, patientData, this, charityCare);
                    Messages.Message(
                        "HospitalPatientLeaves".Translate(pawn.NameFullColored, silver.ToStringMoney(), goodwill,
                            pawn.Faction.name), MessageTypeDefOf.NeutralEvent);
                    pawn.Faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, false);
                }
                else
                {
                    Messages.Message("HospitalPatientLeavesNoFaction".Translate(pawn.NameFullColored, silver.ToStringMoney()),
                        MessageTypeDefOf.NeutralEvent);
                }

                int remainingSilver = Mathf.RoundToInt(silver);
                int stackLimit = Mathf.Max(1, ThingDefOf.Silver.stackLimit);
                Map dropMap = pawn.Map ?? map;
                IntVec3 dropPos = (pawn.Spawned && pawn.Map == dropMap)
                    ? pawn.Position
                    : DropCellFinder.TradeDropSpot(dropMap);
                while (remainingSilver > 0 && dropMap != null)
                {
                    int stack = Mathf.Min(remainingSilver, stackLimit);
                    var silverThing = ThingMaker.MakeThing(ThingDefOf.Silver);
                    silverThing.stackCount = stack;
                    GenPlace.TryPlaceThing(silverThing, dropPos, dropMap, ThingPlaceMode.Near);
                    remainingSilver -= stack;
                }

                Reputation?.RecordPatientCured(pawn, patientData, rating, silver, charityCare, Specializations);
                Contracts?.RecordOutcome(pawn.Faction, cured: true);
                PatientUtility.GivePatientGifts(pawn, this, charityCare);
                PatientUtility.GiveSpecializationDischargeBonuses(pawn, patientData, this, rating);

                RemoveFromPatientList(pawn);
            }
            else
            {
                //Log.Message($"{pawn.NameFullColored} leaves but is not a patient anymore?");   
            }
        }

        public void PatientDied(Pawn pawn)
        {
            if (Patients.TryGetValue(pawn, out var patientData))
            {
                if (pawn.Faction != null)
                {
                    int penalty = HospitalMod.Settings.DeathGoodwillPenalty;
                    if (HospitalMod.Settings.ChaosModeEnabled)
                    {
                        penalty = Mathf.RoundToInt(penalty * (1f + HospitalMod.Settings.ChaosGoodwillLossPenalty));
                    }
                    if (Specializations != null)
                    {
                        penalty = Mathf.RoundToInt(penalty * Specializations.GetPenaltyReductionMultiplier());
                    }
                    Messages.Message("HospitalPatientDied".Translate(pawn.NameFullColored, penalty, pawn.Faction.name),
                        MessageTypeDefOf.PawnDeath);
                    pawn.Faction.TryAffectGoodwillWith(Faction.OfPlayer, -penalty, false);
                }
                Reputation?.RecordPatientDied(pawn, Specializations);
                Contracts?.RecordOutcome(pawn.Faction, cured: false);
                Academy?.NotifyProcedureFailedOrDied(map);
                RemoveFromPatientList(pawn);
                PatientLeftTheMap(pawn);
            }
            // else - was not a patient?
        }
        
        public void SurgeryFailed(Pawn pawn)
        {
            if (Patients.TryGetValue(pawn, out var patientData))
            {
                if (pawn.Faction != null)
                {
                    int penalty = HospitalMod.Settings.SurgeryFailGoodwillPenalty;
                    if (HospitalMod.Settings.ChaosModeEnabled)
                    {
                        penalty = Mathf.RoundToInt(penalty * (1f + HospitalMod.Settings.ChaosGoodwillLossPenalty));
                    }
                    if (Specializations != null)
                    {
                        penalty = Mathf.RoundToInt(penalty * Specializations.GetPenaltyReductionMultiplier());
                    }
                    Messages.Message("HospitalSurgeryFailed".Translate(pawn.NameFullColored, penalty, pawn.Faction.name),
                        MessageTypeDefOf.PawnDeath);
                    pawn.Faction.TryAffectGoodwillWith(Faction.OfPlayer, -penalty, false);
                }
                patientData.Bill = 0f;
                patientData.SurgeryBill = 0f;
                Reputation?.RecordSurgeryFailed(pawn, Specializations);
                Academy?.NotifyProcedureFailedOrDied(map);
                RemoveFromPatientList(pawn);
                PatientLeftTheMap(pawn);
            }
            // else - was not a patient?
        }        
        
        public void DismissPatient(Pawn pawn)
        {
            if (Patients.TryGetValue(pawn, out var patientData) && !patientData.Dismissed)
            {
                // Clear pending surgery flag when manually dismissing
                // (handles case where user removed surgery bill but patient is stuck)
                patientData.HasPendingSurgeryBill = false;

                Reputation?.RecordPatientDismissed(pawn);
                if (HospitalCharterUtility.GetActiveCharter(this) == HospitalCharter.NeutralSanctuary)
                {
                    Reputation?.DebugAddXp(-15, "HospitalOathBrokenDismiss".Translate(pawn.LabelShortCap), map);
                    Messages.Message("HospitalOathWarningDismiss".Translate(pawn.NameFullColored), MessageTypeDefOf.NegativeEvent);
                }
                Messages.Message("HospitalPatientDismissed".Translate(pawn.NameFullColored), MessageTypeDefOf.NeutralEvent);
                RemoveFromPatientList(pawn);
            }
            // else - was not a patient?

        }

        private void RemoveFromPatientList(Pawn pawn)
        {
            if (Patients.TryGetValue(pawn, out var patientData))
            {
                patientData.Dismissed = true;
            }
            pawn.playerSettings.selfTend = true; // in case the patient gets hurt while walking home
            pawn.guest.SetGuestStatus(null); // might fix the "patients stay hanging around" issue
            MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
        }
        
        public void PatientLeftTheMap(Pawn pawn)
        {
            Patients.Remove(pawn);
        }

        // A patient the player captured and recruited is now a colonist. Purge any lingering
        // patient state so they behave like a normal colonist: drop the roster entry and clear
        // the forced "Patient" go-to-bed duty (otherwise they refuse to work and just wander).
        public void StopBeingPatient(Pawn pawn)
        {
            if (pawn == null) return;
            bool wasKnown = Patients.Remove(pawn);
            if (wasKnown && (pawn.IsPrisoner || pawn.IsSlave))
            {
                Reputation?.RecordPatientCaptured(pawn);
                if (HospitalCharterUtility.GetActiveCharter(this) == HospitalCharter.NeutralSanctuary)
                {
                    Reputation?.DebugAddXp(-35, "HospitalOathBrokenCapture".Translate(pawn.LabelShortCap), map);
                    Messages.Message("HospitalOathWarningCapture".Translate(pawn.NameFullColored), MessageTypeDefOf.NegativeEvent);
                }
            }
            if (pawn.mindState?.duty?.def != null && pawn.mindState.duty.def.defName == "Patient")
            {
                pawn.mindState.duty = null;
            }
            if (wasKnown) MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
        }

        public bool IsSurgeryRecipeAllowed(RecipeDef recipe)
        {
            return !refusedOperations.Exists(def => def.Equals(recipe));
        }

        public bool IsDiseaseAllowed(HediffDef disease)
        {
            return !refusedDiseases.Exists(def => def.Equals(disease));
        }

        public bool IsFactionAllowed(FactionDef faction)
        {
            return !refusedFactions.Exists(def => def.Equals(faction));
        }

        // Generic toggles used by the blacklist dialog (registered as Multiplayer sync methods).
        public void SetRefusedOperation(RecipeDef recipe, bool refused)
        {
            if (refused) { if (!refusedOperations.Contains(recipe)) refusedOperations.Add(recipe); }
            else refusedOperations.Remove(recipe);
        }

        public void SetRefusedDisease(HediffDef disease, bool refused)
        {
            if (refused) { if (!refusedDiseases.Contains(disease)) refusedDiseases.Add(disease); }
            else refusedDiseases.Remove(disease);
        }

        public void SetRefusedFaction(FactionDef faction, bool refused)
        {
            if (refused) { if (!refusedFactions.Contains(faction)) refusedFactions.Add(faction); }
            else refusedFactions.Remove(faction);
        }

        public void RefuseOperation(Pawn pawn, RecipeDef recipe)
        {
            if (!refusedOperations.Exists(def => def.Equals(recipe)))
            {
                refusedOperations.Add(recipe);
                Messages.Message("HospitalBlacklisted".Translate(recipe.LabelCap), MessageTypeDefOf.NeutralEvent);
            }

            DismissPatient(pawn);
        }
        
        public void UnRefuseOperation(RecipeDef recipe)
        {
            if (refusedOperations.Exists(def => def.Equals(recipe)))
            {
                refusedOperations.Remove(recipe);
            }
        }

        public void SetPatientFoodPolicy(FoodPolicy localRestriction)
        {
            PatientFoodPolicy = localRestriction;
        }

        public FoodPolicy GetFoodPolicyForClass(HospitalBedClass bedClass)
        {
            if (!HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                return PatientFoodPolicy;
            }
            switch (bedClass)
            {
                case HospitalBedClass.VipSuite:
                    return VipFoodPolicy ?? PrivateFoodPolicy ?? PatientFoodPolicy;
                case HospitalBedClass.PrivateRoom:
                    return PrivateFoodPolicy ?? PatientFoodPolicy;
                default:
                    return PatientFoodPolicy;
            }
        }

        public void ApplyBedRoomToPatient(Pawn pawn, Building_Bed bed)
        {
            if (pawn == null || bed == null || !HospitalMod.Settings.EnableRoomTiersAndWards) return;
            CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
            if (comp == null) return;

            if (Patients.TryGetValue(pawn, out PatientData data))
            {
                data.LastBedClass = comp.BedClass;
                data.LastRoomTier = RoomTierUtility.EvaluateBedRoom(bed).Tier;
            }

            FoodPolicy policy = GetFoodPolicyForClass(comp.BedClass);
            if (policy != null && pawn.foodRestriction != null)
            {
                pawn.foodRestriction.CurrentFoodPolicy = policy;
            }
        }

        public int GarrisonBedCount()
        {
            int count = 0;
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (bed.ForPrisoners || bed.forOwnerType == BedOwnerType.Slave || !bed.def.building.bed_humanlike || bed.IsBurning() || !bed.Spawned || bed.IsForbidden(Faction.OfPlayer))
                {
                    continue;
                }
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp != null && comp.Garrison)
                {
                    count++;
                }
            }
            return count;
        }

        public int ActiveGarrisonCount()
        {
            if (GarrisonGuards == null) return 0;
            int count = 0;
            for (int i = 0; i < GarrisonGuards.Count; i++)
            {
                Pawn g = GarrisonGuards[i];
                if (g != null && !g.Dead && !g.Destroyed && g.MapHeld == map)
                {
                    count++;
                }
            }
            return count;
        }

        public bool IsGarrisonGuard(Pawn pawn)
        {
            return pawn != null && GarrisonGuards != null && GarrisonGuards.Contains(pawn);
        }

        public IntVec3 FindGarrisonPatrolCenter()
        {
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp != null && comp.Garrison && bed.Spawned)
                {
                    return bed.Position;
                }
            }
            return DropCellFinder.TradeDropSpot(map);
        }

        public bool HasBedMatching(HospitalBedClass? requiredClass = null, HospitalWardType? requiredWard = null)
        {
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (!bed.Medical || bed.ForPrisoners || !bed.def.building.bed_humanlike || bed.IsBurning() || !bed.Spawned || bed.IsForbidden(Faction.OfPlayer))
                {
                    continue;
                }
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital) continue;
                if (requiredClass.HasValue && comp.BedClass != requiredClass.Value) continue;
                if (requiredWard.HasValue && comp.WardType != requiredWard.Value) continue;
                return true;
            }
            return false;
        }

        public bool IsFull()
        {
            // In normal mode, respects free hospital beds; in Chaos Mode, includes configured overbooking slots.
            return FreePatientSlots() <= 0;
        }

        public int ActivePatientCount()
        {
            int activePatients = 0;
            foreach (var pair in Patients)
            {
                if (!pair.Value.Dismissed)
                {
                    activePatients++;
                }
            }
            return activePatients;
        }

        public int MaxPatientCapacity()
        {
            int beds = BedCount();
            if (beds <= 0) return 0;
            if (!HospitalMod.Settings.ChaosModeEnabled) return beds;
            return beds + Mathf.RoundToInt(beds * HospitalMod.Settings.ChaosOverbookingPercent);
        }

        public int FreePatientSlots()
        {
            return MaxPatientCapacity() - ActivePatientCount();
        }

        public int FreeMedicalBeds()
        {
            return BedCount() - ActivePatientCount();
        }

        public int BedCount()
        {
            int count = 0;
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (!bed.Medical || bed.ForPrisoners || !bed.def.building.bed_humanlike || bed.IsBurning() || !bed.Spawned || bed.Map != map)
                {
                    continue;
                }
                if (bed.IsForbidden(Faction.OfPlayer))
                {
                    continue;
                }
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp == null || !comp.Hospital)
                {
                    continue;
                }

                // Skip beds currently occupied by non-patients (e.g. injured colonists) or dismissed patients
                bool occupiedByNonActivePatient = false;
                foreach (Pawn occupant in bed.CurOccupants)
                {
                    if (occupant != null && (!Patients.TryGetValue(occupant, out PatientData data) || data.Dismissed))
                    {
                        occupiedByNonActivePatient = true;
                        break;
                    }
                }
                if (occupiedByNonActivePatient)
                {
                    continue;
                }

                count++;
            }
            return count;
        }

        public IEnumerable<Pawn> ActivePatientsList()
        {
            return Patients.Where(pair => !pair.Value.Dismissed).Select(pair => pair.Key);
        }

        public bool GetPatientData(Pawn pawn, out PatientData patientData)
        {
            return Patients.TryGetValue(pawn, out patientData);
        }

        public void AddSurgeryBill(Pawn pawn, float amount)
        {
            if (pawn == null) return;
            if (!Patients.TryGetValue(pawn, out var patientData)) return;
            patientData.SurgeryBill = Mathf.Max(0f, patientData.SurgeryBill + amount);
        }
    }

 
}