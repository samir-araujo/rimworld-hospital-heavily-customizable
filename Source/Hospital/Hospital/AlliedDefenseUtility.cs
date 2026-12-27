using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Hospital
{
    public static class AlliedDefenseUtility
    {
        public static bool IsEnabled => HospitalMod.Settings.EnableAlliedDefense;

        public static Faction FindBestRespondingAlly(HospitalMapComponent hospital, bool allowHighGoodwillNeutral = false)
        {
            Faction best = null;
            int bestGoodwill = int.MinValue;
            bool allowHidden = HospitalMod.Settings.AllowHiddenNeutralFactions;

            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (f.IsPlayer || f.defeated || !f.def.humanlikeFaction) continue;
                if (f.Hidden && !allowHidden) continue;
                if (f.HostileTo(Faction.OfPlayer)) continue;
                if (f.def.defName.ToUpper().Contains("VREA")) continue;

                bool isAlly = f.RelationKindWith(Faction.OfPlayer) == FactionRelationKind.Ally;
                bool isFriendlyEnough = allowHighGoodwillNeutral && f.PlayerGoodwill >= 45;
                if (!isAlly && !isFriendlyEnough) continue;

                if (f.PlayerGoodwill > bestGoodwill)
                {
                    bestGoodwill = f.PlayerGoodwill;
                    best = f;
                }
            }

            return best;
        }

        public static bool TryDispatchEmergencyReinforcements(Map map, HospitalMapComponent hospital, float raidPoints, bool forced = false)
        {
            if (map == null || hospital == null) return false;
            if (!forced && !IsEnabled) return false;

            int cooldownTicks = HospitalMod.Settings.AlliedReinforcementCooldownDays * 60000;
            if (!forced && hospital.LastAlliedReinforcementTick > 0
                && (Find.TickManager.TicksGame - hospital.LastAlliedReinforcementTick) < cooldownTicks)
            {
                return false;
            }

            int prestigeTier = (HospitalMod.Settings.EnableReputationSystem && hospital.Reputation != null)
                ? (int)hospital.Reputation.Tier
                : 0;
            HospitalCharter charter = HospitalCharterUtility.GetActiveCharter(hospital);

            bool allowHighNeutral = charter == HospitalCharter.AlliedMedicalBase || prestigeTier >= 2 || forced;
            Faction ally = FindBestRespondingAlly(hospital, allowHighNeutral);
            if (ally == null) return false;

            if (!forced)
            {
                float chance = 0.50f + (prestigeTier * 0.12f);
                if (charter == HospitalCharter.AlliedMedicalBase) chance += 0.25f;
                if (ally.RelationKindWith(Faction.OfPlayer) == FactionRelationKind.Ally) chance += 0.15f;
                if (!Rand.Chance(Mathf.Clamp01(chance)))
                {
                    return false;
                }
            }

            float scale = 0.60f + (prestigeTier * 0.10f) + (charter == HospitalCharter.AlliedMedicalBase ? 0.15f : 0f);
            float basePoints = raidPoints > 0f ? raidPoints : StorytellerUtility.DefaultThreatPointsNow(map);
            float friendlyPoints = Mathf.Clamp(basePoints * scale, 220f, 3500f);

            IncidentParms friendlyParms = StorytellerUtility.DefaultParmsNow(IncidentDefOf.RaidFriendly.category, map);
            friendlyParms.faction = ally;
            friendlyParms.points = friendlyPoints;
            friendlyParms.raidArrivalMode = prestigeTier >= 2
                ? PawnsArrivalModeDefOf.CenterDrop
                : PawnsArrivalModeDefOf.EdgeWalkIn;
            friendlyParms.customLetterLabel = "HospitalAlliedReinforcementsTitle".Translate(ally.Name);
            friendlyParms.customLetterText = "HospitalAlliedReinforcementsText".Translate(ally.Name);

            bool fired = IncidentDefOf.RaidFriendly.Worker.TryExecute(friendlyParms);
            if (fired)
            {
                hospital.LastAlliedReinforcementTick = Find.TickManager.TicksGame;
                hospital.AlliedDefenseActiveUntilTick = Find.TickManager.TicksGame + 60000;
            }
            return fired;
        }

        /// <summary>
        /// Self-reinforcing loop: wounded/downed allied soldiers who fought to defend the hospital
        /// are automatically admitted as hospital patients so colony doctors rescue and treat them.
        /// </summary>
        public static void AdmitWoundedAlliedDefenders(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null || !IsEnabled) return;
            if (Find.TickManager.TicksGame > hospital.AlliedDefenseActiveUntilTick) return;
            if (!hospital.openForBusiness || hospital.FreePatientSlots() <= 0) return;

            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            int admittedCount = 0;

            for (int i = 0; i < allPawns.Count; i++)
            {
                if (hospital.FreePatientSlots() <= 0) break;

                Pawn p = allPawns[i];
                if (p == null || p.Dead || !p.RaceProps.Humanlike || p.Faction == null || p.Faction.IsPlayer) continue;
                if (p.Faction.HostileTo(Faction.OfPlayer)) continue;
                if (p.IsPrisoner || p.IsSlave) continue;
                if (hospital.Patients.ContainsKey(p)) continue;

                // Only admit downed or actively bleeding allied defenders
                bool severelyWounded = p.Downed || (p.health?.hediffSet?.BleedRateTotal ?? 0f) > 0.10f;
                if (!severelyWounded) continue;

                // Transfer into hospital care
                Lord oldLord = p.GetLord();
                if (oldLord != null)
                {
                    oldLord.Notify_PawnLost(p, PawnLostCondition.ForcedByPlayerAction);
                }

                p.guest?.SetGuestStatus(Faction.OfPlayer);
                if (p.playerSettings != null)
                {
                    p.playerSettings.selfTend = false;
                }
                if (HospitalMod.Settings.PreventPatientsFromJoining && p.mindState != null)
                {
                    p.mindState.WillJoinColonyIfRescued = false;
                }

                PatientData data = new PatientData(GenDate.TicksGame, p.MarketValue, p.needs?.mood?.curLevelInt ?? 0.5f, PatientType.Wounds)
                {
                    FromMassCasualty = true,
                    Diagnosis = "HospitalAlliedDefenderDiagnosis".Translate(),
                    Cure = "HospitalAlliedDefenderCure".Translate()
                };

                hospital.PatientArrived(p, data);
                p.foodRestriction = new Pawn_FoodRestrictionTracker(p)
                {
                    CurrentFoodPolicy = hospital.PatientFoodPolicy
                };
                LordMaker.MakeNewLord(p.Faction, new LordJob_VisitColonyAsPatient(p.Faction), map, new List<Pawn> { p });
                admittedCount++;
            }

            if (admittedCount > 0)
            {
                Messages.Message(
                    "HospitalAlliedDefendersAdmitted".Translate(admittedCount),
                    MessageTypeDefOf.PositiveEvent);
            }
        }
    }
}
