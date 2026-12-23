using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum HospitalCharter
    {
        Standard = 0,
        NeutralSanctuary = 1,
        AlliedMedicalBase = 2,
        WarHospital = 3
    }

    public static class HospitalCharterUtility
    {
        public static bool IsEnabled => HospitalMod.Settings.EnableHospitalCharters;

        public static HospitalCharter GetActiveCharter(HospitalMapComponent hospital)
        {
            if (!IsEnabled || hospital == null) return HospitalCharter.Standard;
            return hospital.Charter;
        }

        public static string GetLabel(HospitalCharter charter)
        {
            switch (charter)
            {
                case HospitalCharter.NeutralSanctuary: return "HospitalCharter_Sanctuary_Name".Translate();
                case HospitalCharter.AlliedMedicalBase: return "HospitalCharter_AlliedBase_Name".Translate();
                case HospitalCharter.WarHospital: return "HospitalCharter_WarHospital_Name".Translate();
                default: return "HospitalCharter_Standard_Name".Translate();
            }
        }

        public static string GetDescription(HospitalCharter charter)
        {
            switch (charter)
            {
                case HospitalCharter.NeutralSanctuary: return "HospitalCharter_Sanctuary_Desc".Translate();
                case HospitalCharter.AlliedMedicalBase: return "HospitalCharter_AlliedBase_Desc".Translate();
                case HospitalCharter.WarHospital: return "HospitalCharter_WarHospital_Desc".Translate();
                default: return "HospitalCharter_Standard_Desc".Translate();
            }
        }

        /// <summary>
        /// Counts offensive player turrets on the map (used by Neutral Sanctuary's Medical Oath).
        /// </summary>
        public static int CountOffensiveTurrets(Map map)
        {
            if (map == null) return 0;
            int count = 0;
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] is Building_Turret)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Checks whether Neutral Sanctuary currently prevents/softens a raid from a non-permanent hostile faction.
        /// </summary>
        public static bool ShouldSanctuaryBlockRaid(Map map, Faction raidFaction)
        {
            if (!IsEnabled || map == null || raidFaction == null) return false;
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (GetActiveCharter(hospital) != HospitalCharter.NeutralSanctuary) return false;
            if (raidFaction.def.permanentEnemy) return false;

            // Medical Oath: heavy turret arrays (> 4 turrets) weaken Neutral Sanctuary protection
            int turrets = CountOffensiveTurrets(map);
            float blockChance = turrets > 4 ? 0.35f : 0.80f;
            return Rand.Chance(blockChance);
        }

        /// <summary>
        /// Sends a periodic Allied Medical Base care package from a random allied/friendly faction.
        /// </summary>
        public static bool TrySendAlliedCarePackage(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null) return false;

            Faction donor = null;
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (!f.IsPlayer && !f.defeated && !f.Hidden && f.def.humanlikeFaction
                    && f.RelationKindWith(Faction.OfPlayer) == FactionRelationKind.Ally)
                {
                    donor = f;
                    break;
                }
            }

            // Fallback to high-goodwill neutral faction (>= 40) if no formal ally yet
            if (donor == null)
            {
                foreach (Faction f in Find.FactionManager.AllFactions)
                {
                    if (!f.IsPlayer && !f.defeated && !f.Hidden && f.def.humanlikeFaction
                        && !f.HostileTo(Faction.OfPlayer) && f.PlayerGoodwill >= 40)
                    {
                        donor = f;
                        break;
                    }
                }
            }

            if (donor == null) return false;

            List<Thing> supplies = new List<Thing>(3);
            Thing med = ThingMaker.MakeThing(ThingDefOf.MedicineIndustrial);
            med.stackCount = Rand.RangeInclusive(4, 8);
            supplies.Add(med);

            ThingDef neutroDef = DefDatabase<ThingDef>.GetNamedSilentFail("Neutroamine");
            if (neutroDef != null)
            {
                Thing neutro = ThingMaker.MakeThing(neutroDef);
                neutro.stackCount = Rand.RangeInclusive(6, 12);
                supplies.Add(neutro);
            }

            ThingDef mealDef = DefDatabase<ThingDef>.GetNamedSilentFail("MealFine") ?? DefDatabase<ThingDef>.GetNamedSilentFail("MealSimple");
            if (mealDef != null)
            {
                Thing meals = ThingMaker.MakeThing(mealDef);
                meals.stackCount = Rand.RangeInclusive(6, 10);
                supplies.Add(meals);
            }

            IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropCell, map, supplies, 110, canInstaDropDuringInit: false, leaveSlag: false);

            Find.LetterStack.ReceiveLetter(
                "HospitalAlliedCarePackageTitle".Translate(),
                "HospitalAlliedCarePackageText".Translate(donor.Name),
                LetterDefOf.PositiveEvent,
                new LookTargets(dropCell, map));
            return true;
        }

        /// <summary>
        /// Triggers a War Hospital Targeted Assassination Raid: an enemy faction sends a hit squad
        /// targeting a specific admitted patient from a rival faction.
        /// </summary>
        public static bool TryTriggerAssassinationRaid(Map map, HospitalMapComponent hospital, bool force = false)
        {
            if (map == null || hospital == null) return false;
            if (!force && GetActiveCharter(hospital) != HospitalCharter.WarHospital) return false;

            // Pick a live active patient with a faction
            List<Pawn> candidates = new List<Pawn>();
            foreach (var pair in hospital.Patients)
            {
                Pawn p = pair.Key;
                if (p != null && !pair.Value.Dismissed && !p.Dead && p.Spawned && p.Faction != null)
                {
                    candidates.Add(p);
                }
            }

            if (candidates.Count == 0) return false;
            Pawn targetPatient = candidates.RandomElement();

            // Find an enemy faction hostile to the patient's faction (or hostile to player)
            Faction hitFaction = null;
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (f.IsPlayer || f.defeated || f.Hidden || !f.def.humanlikeFaction) continue;
                if (f == targetPatient.Faction) continue;
                if (f.HostileTo(targetPatient.Faction) && f.HostileTo(Faction.OfPlayer))
                {
                    hitFaction = f;
                    break;
                }
            }

            if (hitFaction == null)
            {
                foreach (Faction f in Find.FactionManager.AllFactions)
                {
                    if (!f.IsPlayer && !f.defeated && !f.Hidden && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer))
                    {
                        hitFaction = f;
                        break;
                    }
                }
            }

            if (hitFaction == null) return false;

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
            parms.faction = hitFaction;
            parms.points = Mathf.Max(220f, parms.points * 0.65f);
            parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
            parms.customLetterLabel = "HospitalAssassinationRaidTitle".Translate(targetPatient.LabelShortCap);
            parms.customLetterText = "HospitalAssassinationRaidText".Translate(
                hitFaction.Name,
                targetPatient.NameFullColored,
                targetPatient.Faction.Name);

            bool fired = IncidentDefOf.RaidEnemy.Worker.TryExecute(parms);
            if (fired)
            {
                hospital.CurrentAssassinationTarget = targetPatient;
                hospital.AssassinationAlertExpiryTick = Find.TickManager.TicksGame + 60000;
            }
            return fired;
        }
    }
}
