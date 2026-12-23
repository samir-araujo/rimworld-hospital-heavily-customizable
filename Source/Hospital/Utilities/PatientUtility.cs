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
            score = Score(pawn, patientData);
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
            if (HospitalMod.Settings.ChaosModeEnabled)
            {
                total *= 1f + HospitalMod.Settings.ChaosPaymentBonus;
            }
            return Mathf.Max(0f, total);
        }

        public static int CalculateGoodwillToGain(Pawn pawn, PatientData patientData, HospitalMapComponent hospital = null, bool charityCare = false)
        {
            if (pawn.needs?.mood == null) return 0;
            float score = Score(pawn, patientData);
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

        public static void ApplyChaosDoctorFatigue(Pawn doctor, float baseDrain)
        {
            if (!HospitalMod.Settings.ChaosModeEnabled || doctor?.needs?.rest == null) return;
            float fatigueScale = HospitalMod.Settings.ChaosDoctorFatiguePercent;
            if (fatigueScale <= 0f) return;
            doctor.needs.rest.CurLevel = Mathf.Max(0f, doctor.needs.rest.CurLevel - (baseDrain * fatigueScale));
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

        private static float Score(Pawn pawn, PatientData patientData)
        {
            if (pawn.needs?.mood == null) return 0;
            return Math.Min((pawn.needs.mood.CurInstantLevel - patientData.InitialMood)*3.5f, 100.0f);
        }
        
        public static bool DangersOnMap(Map map, out TaggedString reasons)
        {

            reasons = null;
            if (map.GetComponent<HospitalMapComponent>().AcceptDanger) return false;
        
            var fallout = map.GameConditionManager.ConditionIsActive(GameConditionDefOf.ToxicFallout);
            var potentiallyDangerous = map.mapPawns.AllPawnsSpawned.Where(p => !p.Dead && !p.IsPrisoner && !p.Downed && !IsFogged(p) && !p.InContainerEnclosed).ToArray();
            var hostileFactions = potentiallyDangerous.Where(p => p.Faction != null).Select(p => p.Faction).Where(f => f.HostileTo(Faction.OfPlayer)).ToArray();
            var winter = map.GameConditionManager.ConditionIsActive(GameConditionDefOf.VolcanicWinter);
            var manhunters = potentiallyDangerous.Where(p => p.InAggroMentalState);        

            if (!fallout && !winter && !hostileFactions.Any() && !manhunters.Any()) return false; // All clear

            var reasonList = new List<string>(); // string, so we can check for Distinct later
            if (fallout) reasonList.Add("!!! " + GameConditionDefOf.ToxicFallout.LabelCap);
            if (winter) reasonList.Add("!!! " + GameConditionDefOf.VolcanicWinter.LabelCap);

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