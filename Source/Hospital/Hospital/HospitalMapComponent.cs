using System;
using System.Collections.Generic;
using System.Linq;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Hospital
{
    public class HospitalMapComponent : MapComponent
    {
        public Dictionary<Pawn, PatientData> Patients;
        public Dictionary<Pawn, CompanionData> Companions;
        private HashSet<int> _knownPatientThingIds = new HashSet<int>();
        private List<Pawn> _colonistsKeysWorkingList;
        private List<PatientData> _colonistsValuesWorkingList;
        private List<Pawn> _companionsKeysWorkingList;
        private List<CompanionData> _companionsValuesWorkingList;
        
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
        public HospitalCharityProgram CharityProgram;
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
        public HospitalRoomOverlay RoomOverlay;
        public HospitalStaffSchedule StaffSchedule;
        public float CachedHospitalBeauty;
        public float CachedCorridorBeauty;
        public Faction vteBankFaction;

        // Phase 4: Physical Inspector, Restricted Doors, Gazette, Tiered Insurance & Alignment Exclusives
        public HashSet<int> RestrictedDoorIds = new HashSet<int>();
        public HospitalInspectionSession ActiveInspection;
        public HospitalGazette Gazette;
        public HospitalInsuranceManager Insurance;
        public HospitalAlignmentExclusives AlignmentExclusives;

        // Phase 5: DLC Integrations (Royalty Suites, Sanctuary & Funerals)
        public HospitalFuneralManager Funerals;
        
        public HospitalMapComponent(Map map) : base(map)
        {
            Patients = new Dictionary<Pawn, PatientData>();
            Companions = new Dictionary<Pawn, CompanionData>();
            PatientFoodPolicy = Current.Game.foodRestrictionDatabase.DefaultFoodRestriction();
            Reputation = new HospitalReputation();
            Specializations = new HospitalSpecializations();
            Academy = new HospitalAcademy();
            Contracts = new HospitalContracts();
            CharityProgram = new HospitalCharityProgram();
            RoomOverlay = new HospitalRoomOverlay(map);
            StaffSchedule = new HospitalStaffSchedule();
            ActiveInspection = new HospitalInspectionSession();
            Gazette = new HospitalGazette();
            Insurance = new HospitalInsuranceManager();
            AlignmentExclusives = new HospitalAlignmentExclusives();
            Funerals = new HospitalFuneralManager();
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
            Companions ??= new Dictionary<Pawn, CompanionData>();
            Scribe_Collections.Look(ref Companions, "companions", LookMode.Reference, LookMode.Deep, ref _companionsKeysWorkingList, ref _companionsValuesWorkingList, logNullErrors: false);
            Companions ??= new Dictionary<Pawn, CompanionData>();
            Scribe_Collections.Look(ref _knownPatientThingIds, "knownPatientThingIds", LookMode.Value);
            _knownPatientThingIds ??= new HashSet<int>();
            Scribe_References.Look(ref PatientFoodPolicy, "PatientFoodPolicy");
            PatientFoodPolicy ??= Current.Game.foodRestrictionDatabase.DefaultFoodRestriction();
            Scribe_References.Look(ref PrivateFoodPolicy, "PrivateFoodPolicy");
            Scribe_References.Look(ref VipFoodPolicy, "VipFoodPolicy");
            Scribe_Values.Look(ref MassCasualties, "massCasualties", false);
            Scribe_Values.Look(ref AcceptSurgery, "acceptSurgery", true);
            Scribe_Values.Look(ref AcceptDanger, "AcceptDanger", false);
            Scribe_Values.Look(ref CharityMode, "charityMode", false);
            Scribe_Deep.Look(ref CharityProgram, "charityProgram");
            if (CharityProgram == null)
            {
                CharityProgram = new HospitalCharityProgram();
                if (CharityMode)
                {
                    CharityProgram.Enabled = true;
                    CharityProgram.QuotaMode = CharityQuotaMode.Unlimited;
                }
            }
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
            Scribe_Deep.Look(ref StaffSchedule, "staffSchedule");
            StaffSchedule ??= new HospitalStaffSchedule();
            Scribe_References.Look(ref vteBankFaction, "vteBankFaction");
            Scribe_Collections.Look(ref RestrictedDoorIds, "restrictedDoorIds", LookMode.Value);
            RestrictedDoorIds ??= new HashSet<int>();
            Scribe_Deep.Look(ref ActiveInspection, "activeInspection");
            ActiveInspection ??= new HospitalInspectionSession();
            Scribe_Deep.Look(ref Gazette, "gazette");
            Gazette ??= new HospitalGazette();
            Scribe_Deep.Look(ref Insurance, "insurance");
            Insurance ??= new HospitalInsuranceManager();
            Scribe_Deep.Look(ref AlignmentExclusives, "alignmentExclusives");
            AlignmentExclusives ??= new HospitalAlignmentExclusives();
            Scribe_Deep.Look(ref Funerals, "funerals");
            Funerals ??= new HospitalFuneralManager();
        }

        public void SetVteBankFaction(Faction faction)
        {
            vteBankFaction = faction;
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            _knownPatientThingIds ??= new HashSet<int>();
            if (Patients != null)
            {
                foreach (Pawn p in Patients.Keys)
                {
                    if (p != null) _knownPatientThingIds.Add(p.thingIDNumber);
                }
            }
            if (GarrisonGuards != null)
            {
                for (int i = 0; i < GarrisonGuards.Count; i++)
                {
                    if (GarrisonGuards[i] != null) _knownPatientThingIds.Add(GarrisonGuards[i].thingIDNumber);
                }
            }
            SanitizePatientsAndLords(onLoad: true);
            TickSurgeryWaitTimeouts(onLoad: true);
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            int ticks = Find.TickManager.TicksGame;
            if (ticks % 2000 == 0)
            {
                SanitizePatientsAndLords(onLoad: false);
                TickSurgeryWaitTimeouts(onLoad: false);
                AlliedGarrisonUtility.TickGarrisonMaintenance(map, this);
                Contracts?.TickContracts(map, this);
                Gazette?.TickGazette(map, this);
                Insurance?.TickInsurance(map, this);
                Funerals?.Tick(map, this);
                StaffSchedule?.CleanupInvalidPawns(map);
                HospitalBeautyUtility.SampleHospitalBeauty(map, this, out CachedHospitalBeauty, out CachedCorridorBeauty);
            }
            if (ticks % 120 == 0)
            {
                if (Funerals != null && Funerals.HasActiveCeremony)
                {
                    Funerals.TickActiveCeremony(map, this);
                }
                PsychiatricContainmentUtility.DispatchSecurityToOutbursts(map, this);
            }
            if (ticks % 500 == 0)
            {
                if (AlliedDefenseUtility.IsEnabled && ticks <= AlliedDefenseActiveUntilTick)
                {
                    AlliedDefenseUtility.AdmitWoundedAlliedDefenders(map, this);
                }
                TickPatientStages();
                WaitingRoomUtility.TickWaitingRoomEvents(map, this);
                HospitalBeautyUtility.SampleWalkingPatientCorridorBeauty(map, this);
                HospitalVisualOverlay.TickAmbientPatientBubbles(map, this);
                CompanionUtility.TickCompanions(map, this);
                PsychiatricContainmentUtility.TickContainment(map, this);
                HospitalInspectorUtility.TickInspection(map, this);
                AlignmentExclusives?.TickExclusives(map, this);
            }
        }

        public void RegisterCompanion(Pawn companion, CompanionData data)
        {
            if (companion == null || data == null) return;
            Companions ??= new Dictionary<Pawn, CompanionData>();
            Companions[companion] = data;
            _knownPatientThingIds ??= new HashSet<int>();
            _knownPatientThingIds.Add(companion.thingIDNumber);
        }

        private void TickPatientStages()
        {
            if (Patients == null || Patients.Count == 0) return;
            bool stagingEnabled = HospitalMod.Settings.EnableClinicalStagingAndReception;
            bool hasReceptionDesk = stagingEnabled && WorkGiver_ReceptionCheckIn.FindReceptionDesk(map) != null;

            foreach (var pair in Patients)
            {
                Pawn pawn = pair.Key;
                PatientData data = pair.Value;
                if (pawn == null || data == null || data.Dismissed || pawn.Dead || !pawn.Spawned || pawn.Map != map) continue;

                float bleed = pawn.health?.hediffSet?.BleedRateTotal ?? 0f;
                bool downedEmergency = pawn.Downed && !pawn.InBed();
                bool bleedingBypass = HospitalMod.Settings.EmergenciesBypassReception && bleed > 0.35f;

                if (!hasReceptionDesk || downedEmergency || bleedingBypass)
                {
                    data.CheckedInAtReception = true;
                }

                if (downedEmergency || (bleed > 0.35f && data.CheckedInAtReception))
                {
                    data.Stage = PatientStage.CriticalIcu;
                    continue;
                }

                if (!data.CheckedInAtReception)
                {
                    data.Stage = PatientStage.Arriving;
                    continue;
                }

                if (data.HasPendingSurgeryBill || (pawn.health?.surgeryBills?.Count ?? 0) > 0)
                {
                    data.Stage = PatientStage.Surgery;
                    continue;
                }

                bool needsTend = pawn.health?.HasHediffsNeedingTend() ?? false;
                if (data.Type == PatientType.Disease && needsTend)
                {
                    data.Stage = PatientStage.CriticalIcu;
                    continue;
                }

                if (!pawn.InBed())
                {
                    data.Stage = PatientStage.WaitingRoom;
                    continue;
                }

                if (data.Stage == PatientStage.CriticalIcu || data.Stage == PatientStage.Surgery || data.Stage == PatientStage.Arriving || data.Stage == PatientStage.WaitingRoom)
                {
                    PatientStage prevStage = data.Stage;
                    data.Stage = PatientStage.Recovery;

                    if (stagingEnabled && (prevStage == PatientStage.CriticalIcu || prevStage == PatientStage.Surgery))
                    {
                        string moteKey = prevStage == PatientStage.Surgery
                            ? "HospitalFloatStagePostOp"
                            : "HospitalFloatStageIcuToRecovery";
                        MoteMaker.ThrowText(pawn.DrawPos, map, moteKey.Translate(), new Color(0.32f, 0.88f, 0.54f), 3.6f);
                    }

                    if (stagingEnabled && HospitalMod.Settings.EnableRoomTiersAndWards && !pawn.Downed)
                    {
                        Building_Bed curBed = pawn.CurrentBed();
                        CompHospitalBed curComp = curBed?.TryGetComp<CompHospitalBed>();
                        if (curComp != null && (curComp.Surgery || curComp.WardType == HospitalWardType.IcuQuarantine))
                        {
                            Building_Bed recoveryBed = RestUtility.FindBedFor(pawn, pawn, checkSocialProperness: false, guestStatus: pawn.GuestStatus);
                            if (recoveryBed != null && recoveryBed != curBed)
                            {
                                CompHospitalBed recComp = recoveryBed.TryGetComp<CompHospitalBed>();
                                if (recComp != null && recComp.Hospital && !recComp.Surgery && recComp.WardType == HospitalWardType.General)
                                {
                                    pawn.jobs?.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
                                }
                            }
                        }
                    }
                }
            }
        }

        public override void MapComponentUpdate()
        {
            base.MapComponentUpdate();
            RoomOverlay?.UpdateDraw();
        }

        public override void MapComponentOnGUI()
        {
            base.MapComponentOnGUI();
            HospitalVisualOverlay.DrawOnGUI(map, this, RoomOverlay);
        }

        // Safety net for patients that left without passing one of our hooks (kidnapped, carried
        // off the map, Pass to world, destroyed by another mod, ...) and for orphaned/empty
        // LordJob_VisitColonyAsPatient instances left behind in map.lordManager.
        public void SanitizePatientsAndLords(bool onLoad)
        {
            int removedPatients = 0;
            if (Patients != null && Patients.Count > 0)
            {
                List<Pawn> toRemove = null;
                foreach (var pair in Patients)
                {
                    Pawn p = pair.Key;
                    if (p == null || p.Destroyed || p.Dead || p.MapHeld != map || p.Faction == Faction.OfPlayer)
                    {
                        toRemove ??= new List<Pawn>();
                        toRemove.Add(p);
                    }
                }
                if (toRemove != null)
                {
                    for (int i = 0; i < toRemove.Count; i++)
                    {
                        Pawn p = toRemove[i];
                        Patients.Remove(p);
                        if (p != null) _knownPatientThingIds.Remove(p.thingIDNumber);
                        removedPatients++;
                        ClearPatientStateSafely(p);
                    }
                }
            }

            int removedLords = CleanupOrphanedPatientLords();

            if (removedPatients > 0)
            {
                MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
            }
            if (HospitalMod.Settings.EnableDebugLogging && (removedPatients > 0 || removedLords > 0))
            {
                Log.Message($"[Hospital] SanitizePatientsAndLords(onLoad={onLoad}): removed {removedPatients} stale patient(s) and {removedLords} orphaned/empty patient lord(s).");
            }
        }

        private int CleanupOrphanedPatientLords()
        {
            if (map?.lordManager?.lords == null) return 0;
            int removedLords = 0;
            List<Lord> lords = map.lordManager.lords;
            for (int i = lords.Count - 1; i >= 0; i--)
            {
                Lord lord = lords[i];
                if (lord == null || lord.LordJob is not LordJob_VisitColonyAsPatient) continue;

                if (lord.ownedPawns != null && lord.ownedPawns.Count > 0)
                {
                    for (int j = lord.ownedPawns.Count - 1; j >= 0; j--)
                    {
                        Pawn p = lord.ownedPawns[j];
                        if (p == null)
                        {
                            lord.ownedPawns.RemoveAt(j);
                        }
                        else if (p.Destroyed || p.Dead || p.MapHeld != map || p.Faction == Faction.OfPlayer)
                        {
                            lord.RemovePawn(p);
                        }
                    }
                }

                bool hasPawns = lord.ownedPawns != null && lord.ownedPawns.Count > 0;
                bool hasBuildings = lord.ownedBuildings != null && lord.ownedBuildings.Count > 0;
                if (!hasPawns && !hasBuildings)
                {
                    map.lordManager.RemoveLord(lord);
                    removedLords++;
                }
            }
            return removedLords;
        }

        private void TickSurgeryWaitTimeouts(bool onLoad)
        {
            if (Patients == null || Patients.Count == 0) return;
            int maxWaitHours = HospitalMod.Settings.SurgeryMissingIngredientsMaxWaitHours;
            int now = Find.TickManager.TicksGame;
            List<KeyValuePair<Pawn, PatientData>> timedOut = null;

            foreach (var pair in Patients)
            {
                Pawn pawn = pair.Key;
                PatientData data = pair.Value;
                if (pawn == null || data == null || data.Dismissed || !data.HasPendingSurgeryBill) continue;
                if (pawn.Destroyed || pawn.Dead || !pawn.Spawned || pawn.Map != map) continue;

                if (pawn.health?.surgeryBills == null || pawn.health.surgeryBills.Count == 0)
                {
                    data.HasPendingSurgeryBill = false;
                    data.MissingSurgeryIngredientsSinceTick = -1;
                    continue;
                }

                if (maxWaitHours <= 0)
                {
                    data.MissingSurgeryIngredientsSinceTick = -1;
                    continue;
                }

                if (SurgeryUtility.IsMissingIngredientsForPendingSurgery(pawn, this))
                {
                    if (data.MissingSurgeryIngredientsSinceTick < 0)
                    {
                        // On save load, anchor to arrival tick so already-stuck patients from older saves can leave right away.
                        data.MissingSurgeryIngredientsSinceTick = onLoad ? data.ArrivedAtTick : now;
                    }
                    int maxWaitTicks = maxWaitHours * GenDate.TicksPerHour;
                    if (now - data.MissingSurgeryIngredientsSinceTick >= maxWaitTicks)
                    {
                        timedOut ??= new List<KeyValuePair<Pawn, PatientData>>();
                        timedOut.Add(pair);
                    }
                }
                else
                {
                    data.MissingSurgeryIngredientsSinceTick = -1;
                }
            }

            if (timedOut != null)
            {
                for (int i = 0; i < timedOut.Count; i++)
                {
                    GiveUpMissingIngredientsSurgery(timedOut[i].Key, timedOut[i].Value);
                }
            }
        }

        public void GiveUpMissingIngredientsSurgery(Pawn pawn, PatientData patientData)
        {
            if (pawn == null || patientData == null || patientData.Dismissed) return;

            string recipeLabel = patientData.CureRecipe?.LabelCap.ToString()
                ?? (!string.IsNullOrEmpty(patientData.Cure) ? patientData.Cure : "surgery");

            // Clear pending flag BEFORE deleting surgery bills so ClearPendingSurgeryOnBillRemoval
            // does not treat this timeout as a player-cancelled surgery.
            patientData.HasPendingSurgeryBill = false;
            patientData.MissingSurgeryIngredientsSinceTick = -1;
            patientData.Dismissed = true;

            if (pawn.health?.surgeryBills != null)
            {
                List<Bill> bills = pawn.health.surgeryBills.Bills;
                for (int i = bills.Count - 1; i >= 0; i--)
                {
                    if (bills[i] is Bill_Medical)
                    {
                        pawn.health.surgeryBills.Delete(bills[i]);
                    }
                }
            }

            RemoveFromPatientList(pawn);

            Messages.Message(
                "HospitalPatientSurgeryTimeout".Translate(pawn.NameFullColored, recipeLabel),
                pawn,
                MessageTypeDefOf.NeutralEvent);

            if (HospitalMod.Settings.EnableDebugLogging)
            {
                Log.Message($"[Hospital] Patient '{pawn.LabelShort}' gave up waiting for surgery '{recipeLabel}' due to missing ingredients.");
            }
        }

        public void HandlePawnLostAbruptly(Pawn pawn, PawnLostCondition condition, bool removeEmptyLordsNow = true)
        {
            if (pawn == null) return;

            PatientData data = null;
            bool wasInRoster = Patients != null && Patients.TryGetValue(pawn, out data);
            bool alreadyDismissed = wasInRoster && data != null && data.Dismissed;

            if (wasInRoster)
            {
                Patients.Remove(pawn);
            }

            ClearPatientStateSafely(pawn);
            if (removeEmptyLordsNow)
            {
                RemovePawnFromPatientLords(pawn);
            }

            if (wasInRoster)
            {
                if (!alreadyDismissed && condition == PawnLostCondition.ForcedByPlayerAction && !pawn.Dead && !pawn.Destroyed && pawn.MapHeld == map)
                {
                    Messages.Message("HospitalPatientDismissed".Translate(pawn.NameFullColored), MessageTypeDefOf.NeutralEvent);
                }
                MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
            }
        }

        private static void ClearPatientStateSafely(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed) return;
            if (!pawn.Dead)
            {
                if (pawn.playerSettings != null)
                {
                    pawn.playerSettings.selfTend = true;
                }
                if (pawn.guest != null && pawn.guest.HostFaction == Faction.OfPlayer && pawn.Faction != Faction.OfPlayer)
                {
                    pawn.guest.SetGuestStatus(null);
                }
            }
            if (pawn.mindState?.duty?.def != null && pawn.mindState.duty.def.defName == "Patient")
            {
                pawn.mindState.duty = null;
            }
        }

        public void RemovePawnFromPatientLords(Pawn pawn)
        {
            if (pawn == null || map?.lordManager?.lords == null) return;
            List<Lord> lords = map.lordManager.lords;
            for (int i = lords.Count - 1; i >= 0; i--)
            {
                Lord lord = lords[i];
                if (lord == null || lord.LordJob is not LordJob_VisitColonyAsPatient) continue;
                if (lord.ownedPawns != null && lord.ownedPawns.Contains(pawn))
                {
                    lord.RemovePawn(pawn);
                }
                bool hasPawns = lord.ownedPawns != null && lord.ownedPawns.Count > 0;
                bool hasBuildings = lord.ownedBuildings != null && lord.ownedBuildings.Count > 0;
                if (!hasPawns && !hasBuildings)
                {
                    map.lordManager.RemoveLord(lord);
                }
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

        public void MarkKnownHospitalPawn(Pawn pawn)
        {
            if (pawn == null) return;
            _knownPatientThingIds ??= new HashSet<int>();
            _knownPatientThingIds.Add(pawn.thingIDNumber);
        }

        private static bool IsInHospitalOrGarrisonBed(Pawn pawn)
        {
            Building_Bed bed = pawn?.CurrentBed();
            if (bed == null) return false;
            CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
            return comp != null && (comp.Hospital || comp.Garrison);
        }

        // Covers active patients, dismissed patients walking out, garrison guards, pawns tucked into
        // hospital/garrison beds, and recently dropped/failed-surgery patients still on the map so
        // vanilla rescue-join checks never recruit them.
        public static bool IsHospitalPatientOrRecent(Pawn pawn)
        {
            if (pawn == null) return false;
            if (FindHospitalOf(pawn) != null) return true;
            if (IsInHospitalOrGarrisonBed(pawn)) return true;
            if (pawn.GetLord()?.LordJob is LordJob_VisitColonyAsPatient) return true;
            if (Find.Maps == null) return false;
            int id = pawn.thingIDNumber;
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                var hospital = Find.Maps[i]?.GetComponent<HospitalMapComponent>();
                if (hospital == null) continue;
                if ((hospital._knownPatientThingIds != null && hospital._knownPatientThingIds.Contains(id))
                    || hospital.IsGarrisonGuard(pawn))
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsOpen()
        {
            if (!openForBusiness) return false;
            return openingHours[GenLocalDate.HourOfDay(map)];
        }

        public void PatientArrived(Pawn pawn, PatientData data)
        {
            Patients.Add(pawn, data);
            _knownPatientThingIds.Add(pawn.thingIDNumber);
            MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
        }
        
        public bool IsCharityCareFor(PatientData patientData)
        {
            if (!HospitalMod.Settings.EnableReputationSystem) return false;
            if (patientData != null && patientData.IsVip) return false;
            if (patientData != null && patientData.IsCharityPatient) return true;
            if (CharityProgram != null && CharityProgram.IsUnlimitedActive) return true;
            return CharityMode;
        }

        public void PatientLeaves(Pawn pawn)
        {
            if (Patients.TryGetValue(pawn, out var patientData) && !patientData.Dismissed)
            {
                bool charityCare = IsCharityCareFor(patientData);
                float silver = charityCare ? 0f : PatientUtility.CalculateSilverToReceive(pawn, patientData, this);
                if (!charityCare && silver > 0f && Insurance != null && HospitalInsuranceManager.IsEnabled && pawn.Faction != null)
                {
                    float commonPortion = Mathf.Max(0f, silver - patientData.SurgeryBill);
                    float surgeryPortion = Mathf.Min(silver, Mathf.Max(0f, patientData.SurgeryBill));
                    silver = Insurance.ApplyBillDiscount(pawn.Faction, commonPortion, surgeryPortion, out _);
                }
                if (!charityCare && AlignmentExclusives != null && HospitalAlignmentExclusives.IsEnabled)
                {
                    if (patientData.IsVip && AlignmentExclusives.CorporateConciergePolicy)
                    {
                        silver *= 1.15f;
                    }
                    if (AlignmentExclusives.ClandestineProlongStayPolicy)
                    {
                        silver *= 1.12f;
                        if (Reputation != null) Reputation.ClandestineScore += 1.5f;
                    }
                }
                pawn.GetPatientRating(out float rating, this);

                int remainingSilver = Mathf.RoundToInt(silver);
                Map dropMap = pawn.Map ?? map;
                bool handledByRoyalLetter = false;
                if (!charityCare && patientData.IsRoyal && HospitalRoyaltyUtility.IsEnabled && remainingSilver > 0)
                {
                    handledByRoyalLetter = HospitalRoyaltyUtility.TrySendRoyalRewardLetter(dropMap, this, pawn, patientData, silver, rating);
                }

                bool depositedToBank = false;
                int netDeposited = 0;
                int feePaid = 0;
                string bankName = null;

                if (!handledByRoyalLetter
                    && remainingSilver > 0
                    && HospitalMod.Settings.EnableVteBankIntegration
                    && HospitalMod.Settings.VteDepositPatientPayments)
                {
                    depositedToBank = VteBankUtility.TryDeposit(
                        dropMap, this, remainingSilver, pawn.Faction,
                        out netDeposited, out feePaid, out bankName);
                }

                // Goodwill and the departure message are not conditional on the bill. A patient
                // can legitimately owe nothing - an implant install inflicts no wound, so nothing
                // adds to their bill - and those patients used to walk out with no payment, no
                // goodwill and no message at all, which reads as the mod doing nothing.
                if (pawn.Faction != null)
                {
                    int goodwill = PatientUtility.CalculateGoodwillToGain(pawn, patientData, this, charityCare);
                    if (depositedToBank)
                    {
                        string msg = feePaid > 0
                            ? "HospitalPatientLeavesBankFee".Translate(pawn.NameFullColored, ((float)netDeposited).ToStringMoney(), ((float)feePaid).ToStringMoney(), bankName, goodwill, pawn.Faction.name)
                            : "HospitalPatientLeavesBank".Translate(pawn.NameFullColored, ((float)netDeposited).ToStringMoney(), bankName, goodwill, pawn.Faction.name);
                        Messages.Message(msg, MessageTypeDefOf.NeutralEvent);
                    }
                    else
                    {
                        Messages.Message(
                            "HospitalPatientLeaves".Translate(pawn.NameFullColored, silver.ToStringMoney(), goodwill,
                                pawn.Faction.name), MessageTypeDefOf.NeutralEvent);
                    }
                    pawn.Faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, false);
                }
                else
                {
                    if (depositedToBank)
                    {
                        string msg = feePaid > 0
                            ? "HospitalPatientLeavesNoFactionBankFee".Translate(pawn.NameFullColored, ((float)netDeposited).ToStringMoney(), ((float)feePaid).ToStringMoney(), bankName)
                            : "HospitalPatientLeavesNoFactionBank".Translate(pawn.NameFullColored, ((float)netDeposited).ToStringMoney(), bankName);
                        Messages.Message(msg, MessageTypeDefOf.NeutralEvent);
                    }
                    else
                    {
                        Messages.Message("HospitalPatientLeavesNoFaction".Translate(pawn.NameFullColored, silver.ToStringMoney()),
                            MessageTypeDefOf.NeutralEvent);
                    }
                }

                if (!handledByRoyalLetter && !depositedToBank)
                {
                    int stackLimit = Mathf.Max(1, ThingDefOf.Silver.stackLimit);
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
                }

                Reputation?.RecordPatientCured(pawn, patientData, rating, silver, charityCare, Specializations);
                HospitalVisualOverlay.TryEmitBubble(pawn, charityCare ? HospitalBubbleType.Charity : HospitalBubbleType.Silver, bypassCooldown: true);
                Contracts?.RecordOutcome(pawn.Faction, cured: true);
                Insurance?.RecordInsuredOutcome(pawn.Faction, cured: true, rating);
                Gazette?.RecordPatientOutcome(pawn, cured: true, hadSurgery: patientData.SurgeriesCompleted > 0 || patientData.SurgeryBill > 0f);
                PatientUtility.GivePatientGifts(pawn, this, charityCare);
                PatientUtility.GiveSpecializationDischargeBonuses(pawn, patientData, this, rating);
                CompanionUtility.NotifyPatientDismissed(this, pawn);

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
                Insurance?.RecordInsuredOutcome(pawn.Faction, cured: false, 0f);
                Gazette?.RecordPatientOutcome(pawn, cured: false, hadSurgery: patientData.SurgeriesCompleted > 0 || patientData.SurgeryBill > 0f);
                Academy?.NotifyProcedureFailedOrDied(map);
                CompanionUtility.NotifyPatientDied(map, this, pawn, patientData);
                HospitalFuneralUtility.TryOfferPatientFuneral(map, this, pawn, patientData);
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
                // Keep pawn tracked in Patients (marked Dismissed) until they actually exit the map
                // so they cannot trigger vanilla rescue-join while recovering from failed surgery.
                RemoveFromPatientList(pawn);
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
                CompanionUtility.NotifyPatientDismissed(this, pawn);
                RemoveFromPatientList(pawn);
            }
            // else - was not a patient?

        }

        private void RemoveFromPatientList(Pawn pawn)
        {
            if (pawn == null) return;
            PsychiatricContainmentUtility.ReleasePawnIfRestrained(pawn);
            if (Patients.TryGetValue(pawn, out var patientData))
            {
                patientData.Dismissed = true;
                patientData.MissingSurgeryIngredientsSinceTick = -1;
            }
            if (!pawn.Destroyed && !pawn.Dead)
            {
                if (pawn.playerSettings != null)
                {
                    pawn.playerSettings.selfTend = true; // in case the patient gets hurt while walking home
                }
                if (pawn.guest != null && pawn.guest.HostFaction == Faction.OfPlayer && pawn.Faction != Faction.OfPlayer)
                {
                    pawn.guest.SetGuestStatus(null); // might fix the "patients stay hanging around" issue
                }
            }
            MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
        }
        
        public void PatientLeftTheMap(Pawn pawn)
        {
            if (pawn == null) return;
            bool removed = Patients.Remove(pawn);
            if (pawn.Dead || pawn.Destroyed || pawn.MapHeld != map)
            {
                _knownPatientThingIds.Remove(pawn.thingIDNumber);
            }
            ClearPatientStateSafely(pawn);
            RemovePawnFromPatientLords(pawn);
            if (removed)
            {
                MainTabWindowUtility.NotifyAllPawnTables_PawnsChanged();
            }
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
            RemovePawnFromPatientLords(pawn);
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
                if (data.IsCharityPatient && CharityProgram != null && CharityProgram.CharityFoodPolicy != null)
                {
                    if (pawn.foodRestriction != null)
                    {
                        pawn.foodRestriction.CurrentFoodPolicy = CharityProgram.CharityFoodPolicy;
                    }
                    return;
                }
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

        private static ThingDef _waitingSpotCapacityDef;

        public int WaitingRoomSeatCount()
        {
            if (map == null) return 0;
            _waitingSpotCapacityDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
            if (_waitingSpotCapacityDef == null) return 0;

            List<Building> spots = map.listerBuildings.AllBuildingsColonistOfDef(_waitingSpotCapacityDef);
            if (spots == null || spots.Count == 0) return 0;

            HashSet<IntVec3> countedChairs = new HashSet<IntVec3>();
            for (int i = 0; i < spots.Count; i++)
            {
                Building spot = spots[i];
                if (spot == null || !spot.Spawned) continue;
                Room spotRoom = spot.GetRoom();

                foreach (IntVec3 cell in GenRadial.RadialCellsAround(spot.Position, 10f, true))
                {
                    if (!cell.InBounds(map) || countedChairs.Contains(cell)) continue;
                    Building edifice = cell.GetEdifice(map);
                    if (edifice == null || edifice.def?.building == null || !edifice.def.building.isSittable) continue;
                    if (spotRoom != null && !spotRoom.PsychologicallyOutdoors && edifice.GetRoom() != spotRoom) continue;
                    countedChairs.Add(cell);
                }
            }
            return countedChairs.Count;
        }

        public int MaxPatientCapacity()
        {
            int beds = BedCount();
            if (beds <= 0) return 0;

            int extra = 0;
            if (HospitalMod.Settings.ChaosModeEnabled)
            {
                extra += Mathf.RoundToInt(beds * HospitalMod.Settings.ChaosOverbookingPercent);
            }
            if (HospitalMod.Settings.EnableClinicalStagingAndReception && map != null)
            {
                int seats = WaitingRoomSeatCount();
                if (seats > 0)
                {
                    extra += seats;
                }
                else
                {
                    _waitingSpotCapacityDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
                    int spots = _waitingSpotCapacityDef != null
                        ? (map.listerBuildings.AllBuildingsColonistOfDef(_waitingSpotCapacityDef)?.Count ?? 0)
                        : 0;
                    if (spots > 0)
                    {
                        extra += spots * 2;
                    }
                }
            }
            return beds + extra;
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
                if (comp == null || !comp.Hospital || comp.EmergencyOnly)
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

        /// <summary>
        /// Counts beds marked as Emergency-Only overflow reserve (excluded from regular capacity).
        /// </summary>
        public int EmergencyBedCount()
        {
            int count = 0;
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (!bed.Medical || bed.ForPrisoners || !bed.def.building.bed_humanlike || bed.IsBurning() || !bed.Spawned || bed.Map != map)
                {
                    continue;
                }
                if (bed.IsForbidden(Faction.OfPlayer)) continue;
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp != null && comp.Hospital && comp.EmergencyOnly)
                {
                    count++;
                }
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