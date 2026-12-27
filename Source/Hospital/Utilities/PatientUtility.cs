using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Utilities
{
    public static class PatientUtility
    {
        public static bool IsPatient(this Pawn pawn,out HospitalMapComponent hospital, bool includeDismissed = false)
        {
            hospital = null;
            if (pawn?.Map == null) return false;
            hospital = pawn.Map.GetComponent<HospitalMapComponent>(); // TODO cache this?
            if (hospital == null) return false;
            return hospital.GetPatientData(pawn, out var patientData) && (!patientData.Dismissed || !includeDismissed);
        }
        public static void AddToBill(this Pawn pawn, HospitalMapComponent hospital, float silver)
        {
            if (pawn == null) return;
            if (!hospital.GetPatientData(pawn, out var patientData)) return;
            patientData.Bill = Mathf.Max(0f, patientData.Bill + silver);
        }
        
        public static bool GetPatientRating(this Pawn pawn, out float score, HospitalMapComponent hospital)
        {
            // idea: Rating new screen. Stars. Last 10 reviews. Store thoughts gained during stay. New thought about staff friendliness. Goodwill gained for 4 and 5 star. Loss for less than 3.
            score = 0.0f;
            if (pawn == null) return false;
            if (!hospital.GetPatientData(pawn, out var patientData)) return false;
            score = Score(pawn, patientData, hospital);
            return true;
        }
        
        public static bool GetPatientTimeInHospital(this Pawn pawn, out int ticks, HospitalMapComponent hospital)
        {
            ticks = 0;
            if (pawn == null) return false;
            if (!hospital.GetPatientData(pawn, out var patientData)) return false;
            ticks = GenDate.TicksGame - patientData.ArrivedAtTick;
            return true;
        }
        
        // The pawn currently receiving its arrival wounds/disease. It is not registered as a patient
        // yet at that point, so patches on other mods' damage reactions check this instead.
        public static Pawn PawnBeingInjured { get; private set; }

        public static void DamagePawn(Pawn pawn, PatientData patientData, HospitalMapComponent hospital)
        {
            PawnBeingInjured = pawn;
            try
            {
                bool failed = false;
                switch (patientData.Type)
                {
                    case PatientType.Disease:
                        failed = DiseaseUtility.AddRandomDisease(pawn, patientData, hospital);
                        break;
                    case PatientType.Wounds:
                        WoundsUtility.AddRandomWounds(pawn, patientData);
                        break;
                    case PatientType.Surgery:
                        failed = SurgeryUtility.AddRandomSurgeryBill(pawn, patientData, hospital);
                        break;
                    case PatientType.Rehab:
                        SetupRehabPatient(patientData);
                        break;
                }
                if (failed)
                {
                    patientData.Type = PatientType.Wounds;
                    WoundsUtility.AddRandomWounds(pawn, patientData);
                }
            }
            finally
            {
                PawnBeingInjured = null;
            }
        }
        public static void DamagePawn(Pawn pawn, PatientData patientData, HospitalMapComponent hospital, IncidentWorker_MassCasualtyEvent.MCEType type)
        {
            PawnBeingInjured = pawn;
            try
            {
                switch (type)
                {
                    case IncidentWorker_MassCasualtyEvent.MCEType.Pandemic:
                        DiseaseUtility.AddPlague(pawn, patientData);
                        break;
                    case IncidentWorker_MassCasualtyEvent.MCEType.Raid:
                        WoundsUtility.AddGunshotWounds(pawn, patientData);
                        break;
                    case IncidentWorker_MassCasualtyEvent.MCEType.Crash:
                        WoundsUtility.AddBruisesWounds(pawn, patientData);
                        break;
                    case IncidentWorker_MassCasualtyEvent.MCEType.Fire:
                        WoundsUtility.AddBurnWounds(pawn, patientData);
                        break;
                }
            }
            finally
            {
                PawnBeingInjured = null;
            }
        }
        
        public static float CalculateSilverToReceive(Pawn pawn, PatientData patientData, HospitalMapComponent hospital = null)
        {
            if (hospital != null && HospitalMod.Settings.EnableReputationSystem && hospital.CharityMode)
            {
                return 0f;
            }

            float daysSpent = Mathf.Max(0f, (GenDate.TicksGame - patientData.ArrivedAtTick) / 60000f);
            float baseFees = HospitalMod.Settings.BaseConsultationFee + (daysSpent * HospitalMod.Settings.BedCostPerDay);
            if (patientData.Type == PatientType.Rehab)
            {
                baseFees += Mathf.Max(1f, daysSpent) * 300f;
            }
            float surgeryRepMult = hospital?.Reputation != null ? hospital.Reputation.GetSurgerySilverMultiplier() : 1f;
            float surgerySpecMult = hospital?.Specializations != null ? hospital.Specializations.GetSurgerySilverMultiplier() : 1f;
            float careTotal = (patientData.Bill * HospitalMod.Settings.StandardCareSilverMultiplier)
                            + (patientData.SurgeryBill * HospitalMod.Settings.SurgerySilverMultiplier * surgeryRepMult * surgerySpecMult);
            float total = (baseFees + careTotal) * HospitalMod.Settings.SilverMultiplier;
            if (hospital?.Reputation != null)
            {
                total *= hospital.Reputation.GetSilverMultiplier();
            }
            if (patientData.FromMassCasualty && hospital?.Specializations != null)
            {
                total *= hospital.Specializations.GetMassCasualtyBonusMultiplier();
            }
            total *= RoomTierUtility.GetRoomSilverMultiplier(patientData);
            if (HospitalMod.Settings.ChaosModeEnabled)
            {
                total *= 1f + HospitalMod.Settings.ChaosPaymentBonus;
            }
            return Mathf.Max(0f, total);
        }

        public static int CalculateGoodwillToGain(Pawn pawn, PatientData patientData, HospitalMapComponent hospital = null, bool charityCare = false)
        {
            if (pawn.needs?.mood == null) return 0;
            float score = Score(pawn, patientData, hospital);
            int baseGoodwill;
            if (score > 0.9f) baseGoodwill = 5;
            else if (score > 0.8f) baseGoodwill = 4;
            else if (score > 0.7f) baseGoodwill = 3;
            else if (score > 0.6f) baseGoodwill = 2;
            else if (pawn.needs.mood.curLevelInt > pawn.mindState.mentalBreaker.BreakThresholdMinor) baseGoodwill = 1; // ok stay
            else if (pawn.needs.mood.curLevelInt < pawn.mindState.mentalBreaker.BreakThresholdMajor)
            {
                float lossMult = HospitalMod.Settings.ChaosModeEnabled ? (1f + HospitalMod.Settings.ChaosGoodwillLossPenalty) : 1f;
                return -Mathf.Max(1, Mathf.RoundToInt(1f * lossMult)); // very unhappy stay
            }
            else baseGoodwill = 0;

            if (charityCare)
            {
                baseGoodwill += 3;
            }
            // Diplomacy L2: truce patients from hostile factions award +5 bonus goodwill when cured
            if (pawn.Faction != null && pawn.Faction.HostileTo(Faction.OfPlayer)
                && hospital?.Specializations != null && hospital.Specializations.AllowsTrucePatients())
            {
                baseGoodwill += 5;
            }
            if (baseGoodwill <= 0) return 0;

            float gainMult = HospitalMod.Settings.GoodwillGainMultiplier;
            if (hospital?.Reputation != null)
            {
                gainMult *= hospital.Reputation.GetGoodwillMultiplier();
            }
            if (hospital?.Specializations != null)
            {
                gainMult *= hospital.Specializations.GetGoodwillMultiplier();
                gainMult *= hospital.Specializations.GetFamilyGoodwillMultiplier();
            }
            if (HospitalMod.Settings.ChaosModeEnabled)
            {
                gainMult *= 1f + HospitalMod.Settings.ChaosGoodwillGainBonus;
            }
            return Mathf.RoundToInt(baseGoodwill * gainMult);
        }

        public static void ApplyChaosDoctorFatigue(Pawn doctor, float baseDrain, HospitalMapComponent hospital = null)
        {
            if (!HospitalMod.Settings.ChaosModeEnabled || doctor?.needs?.rest == null) return;
            float fatigueScale = HospitalMod.Settings.ChaosDoctorFatiguePercent;
            if (fatigueScale <= 0f) return;
            float specMult = hospital?.Specializations != null ? hospital.Specializations.GetChaosDoctorFatigueMultiplier() : 1f;
            doctor.needs.rest.CurLevel = Mathf.Max(0f, doctor.needs.rest.CurLevel - (baseDrain * fatigueScale * specMult));
        }

        private static readonly (string defName, int minCount, int maxCount)[] GiftPool =
        {
            ("MedicineHerbal", 3, 8),
            ("MedicineIndustrial", 2, 5),
            ("MedicineUltratech", 1, 2),
            ("Chocolate", 5, 15),
            ("Beer", 3, 8),
            ("Ambrosia", 2, 5),
            ("Pemmican", 15, 35),
            ("MealLavish", 1, 3),
            ("Gold", 5, 15),
            ("Jade", 8, 20),
            ("ComponentIndustrial", 1, 3),
            ("ComponentSpacer", 1, 1),
            ("Neutroamine", 4, 10),
            ("Plasteel", 8, 20),
            ("Cloth", 15, 35),
            ("DevilstrandCloth", 8, 18),
            ("Hyperweave", 4, 10)
        };

        public static void GivePatientGifts(Pawn pawn, HospitalMapComponent hospital = null, bool charityCare = false)
        {
            if (pawn == null || pawn.Map == null) return;
            float chance = HospitalMod.Settings.PatientGiftChance;
            if (hospital?.Reputation != null)
            {
                chance += hospital.Reputation.GetBonusGiftChance(charityCare);
            }
            if (hospital?.Specializations != null)
            {
                chance += hospital.Specializations.GetFamilyGiftChanceBonus();
            }
            if (chance <= 0f) return;

            int guaranteed = Mathf.FloorToInt(chance);
            float remainder = chance - guaranteed;
            int giftCount = guaranteed + (remainder > 0f && Rand.Chance(remainder) ? 1 : 0);
            if (giftCount <= 0) return;

            List<string> giftedLabels = new List<string>(giftCount);
            for (int i = 0; i < giftCount; i++)
            {
                var entry = GiftPool[Rand.Range(0, GiftPool.Length)];
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(entry.defName);
                if (def == null) continue;

                Thing gift = ThingMaker.MakeThing(def);
                int count = Rand.RangeInclusive(entry.minCount, entry.maxCount);
                gift.stackCount = Mathf.Min(count, def.stackLimit);
                GenPlace.TryPlaceThing(gift, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                giftedLabels.Add(gift.LabelCap);
            }

            if (giftedLabels.Count > 0)
            {
                Messages.Message(
                    "HospitalPatientGift".Translate(pawn.NameFullColored, string.Join(", ", giftedLabels)),
                    pawn,
                    MessageTypeDefOf.PositiveEvent);
            }
        }

        public static void GiveSpecializationDischargeBonuses(Pawn pawn, PatientData patientData, HospitalMapComponent hospital, float rating)
        {
            if (pawn == null || pawn.Map == null || patientData == null || hospital?.Specializations == null) return;
            if (!HospitalSpecializations.IsActive) return;

            HospitalSpecializations specs = hospital.Specializations;

            // 1. Surgery L3: chance to leave a bonus surgical/tech tip after a surgery
            bool wasSurgery = patientData.Type == PatientType.Surgery || patientData.SurgeryBill > 0f;
            if (wasSurgery && Rand.Chance(specs.GetSurgeryBonusTipChance()))
            {
                string[] tipPool = { "ComponentIndustrial", "MedicineUltratech", "ComponentSpacer", "Plasteel" };
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(tipPool[Rand.Range(0, tipPool.Length)]);
                if (def != null)
                {
                    Thing tip = ThingMaker.MakeThing(def);
                    tip.stackCount = def.defName == "Plasteel" ? Rand.RangeInclusive(10, 20) : Rand.RangeInclusive(1, 2);
                    GenPlace.TryPlaceThing(tip, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, "HospitalFloatSurgeryTip".Translate(tip.LabelCap), new Color(1f, 0.85f, 0.3f), 4f);
                    Messages.Message("HospitalSpecSurgeryTipMessage".Translate(pawn.NameFullColored, tip.LabelCap), pawn, MessageTypeDefOf.PositiveEvent);
                }
            }

            // 2. Epidemiology L3: chance to donate pharmacy supplies after being cured of a disease
            if (patientData.Type == PatientType.Disease && Rand.Chance(specs.GetDiseaseSupplyDonationChance()))
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(Rand.Bool ? "Neutroamine" : "MedicineIndustrial");
                if (def != null)
                {
                    Thing supply = ThingMaker.MakeThing(def);
                    supply.stackCount = Rand.RangeInclusive(2, 5);
                    GenPlace.TryPlaceThing(supply, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, "HospitalFloatSupplyDonation".Translate(supply.LabelCap), new Color(0.45f, 0.92f, 0.78f), 4f);
                    Messages.Message("HospitalSpecEpidemiologySupplyMessage".Translate(pawn.NameFullColored, supply.LabelCap), pawn, MessageTypeDefOf.PositiveEvent);
                }
            }

            // 3. Diplomacy L3: chance for friendly faction to send an emergency medical supply drop pod on high rating
            if (rating >= 0.7f && pawn.Faction != null && !pawn.Faction.HostileTo(Faction.OfPlayer)
                && Rand.Chance(specs.GetAlliedSupplyDropChance()))
            {
                List<Thing> dropThings = new List<Thing>(2);
                Thing med = ThingMaker.MakeThing(ThingDefOf.MedicineIndustrial);
                med.stackCount = Rand.RangeInclusive(3, 6);
                dropThings.Add(med);

                ThingDef neutroDef = DefDatabase<ThingDef>.GetNamedSilentFail("Neutroamine");
                if (neutroDef != null)
                {
                    Thing neutro = ThingMaker.MakeThing(neutroDef);
                    neutro.stackCount = Rand.RangeInclusive(4, 8);
                    dropThings.Add(neutro);
                }

                IntVec3 dropCell = DropCellFinder.TradeDropSpot(pawn.Map);
                DropPodUtility.DropThingsNear(dropCell, pawn.Map, dropThings, 110, canInstaDropDuringInit: false, leaveSlag: false);
                Messages.Message(
                    "HospitalSpecDiplomacyDropMessage".Translate(pawn.Faction.Name),
                    new LookTargets(dropCell, pawn.Map),
                    MessageTypeDefOf.PositiveEvent);
            }
        }

        public static void SetupRehabPatient(PatientData patientData)
        {
            if (patientData == null) return;
            patientData.Type = PatientType.Rehab;
            patientData.Diagnosis = "HospitalRehabDiagnosis".Translate();
            patientData.Cure = "HospitalRehabCure".Translate();
            // 1.5 to 3 days inpatient recovery stay
            patientData.RehabStayEndTick = GenDate.TicksGame + Rand.RangeInclusive(90000, 180000);
        }

        private static float Score(Pawn pawn, PatientData patientData, HospitalMapComponent hospital = null)
        {
            if (pawn.needs?.mood == null) return 0;
            float baseScore = Math.Min((pawn.needs.mood.CurInstantLevel - patientData.InitialMood) * 3.5f, 100.0f);
            if (hospital?.Specializations != null)
            {
                baseScore += hospital.Specializations.GetPatientRatingBonus();
            }
            baseScore += RoomTierUtility.GetRoomRatingDelta(patientData);
            if (patientData != null)
            {
                baseScore += patientData.ReceptionConfidenceBonus;
                float beautySample = patientData.ObservedCorridorBeautySamples > 0
                    ? patientData.AverageObservedCorridorBeauty
                    : (hospital != null ? hospital.CachedCorridorBeauty : 0f);
                baseScore += Mathf.Clamp(beautySample * 0.025f, -0.08f, 0.08f);
            }
            return baseScore;
        }
        
        public static bool DangersOnMap(Map map, out TaggedString reasons)
        {

            reasons = null;
            if (map.GetComponent<HospitalMapComponent>().AcceptDanger) return false;
        
            var fallout = map.GameConditionManager.ConditionIsActive(GameConditionDefOf.ToxicFallout);
            var potentiallyDangerous = map.mapPawns.AllPawnsSpawned.Where(p => !p.Dead && !p.IsPrisoner && !p.Downed && !IsFogged(p) && !p.InContainerEnclosed).ToArray();
            var hostileFactions = potentiallyDangerous.Where(p => p.Faction != null).Select(p => p.Faction).Where(f => f.HostileTo(Faction.OfPlayer)).ToArray();
            var manhunters = potentiallyDangerous.Where(p => p.InAggroMentalState);        

            if (!fallout && !hostileFactions.Any() && !manhunters.Any()) return false; // All clear

            var reasonList = new List<string>(); // string, so we can check for Distinct later
            if (fallout) reasonList.Add("!!! " + GameConditionDefOf.ToxicFallout.LabelCap);

            foreach (var f in hostileFactions)
            {
                reasonList.Add("!!! " + f.def.pawnsPlural.CapitalizeFirst());
            }

            var manhunterNames = manhunters.GroupBy(p => p.MentalStateDef);
            foreach (var manhunter in manhunterNames)
            {
                if (manhunter.Count() > 1)
                    reasonList.Add($"!!! {manhunter.First().GetKindLabelPlural()} ({manhunter.First().MentalStateDef.label})");
                else if (manhunter.Count() == 1)
                    reasonList.Add($"!!! {manhunter.First().LabelShort} ({manhunter.First().MentalStateDef.label})");
            }

            reasons = reasonList.Distinct().Aggregate((a, b) => a + " " + b);
            return true;
        }   
        
        public static bool IsFogged(Pawn pawn)
        {
            return pawn.MapHeld.fogGrid.IsFogged(pawn.PositionHeld);
        }


    }
}