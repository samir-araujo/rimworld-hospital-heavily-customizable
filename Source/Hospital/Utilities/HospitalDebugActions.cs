using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using Verse;

namespace Hospital.Utilities
{
    public static class HospitalDebugActions
    {
        private const string Category = "Hospital";

        [DebugAction(Category, "Build test hospital complex", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void BuildTestHospitalComplex()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            IntVec3 origin = UI.MouseCell();

            // Layout footprint: 22 wide x 15 tall, anchored from origin (bottom-left)
            const int width = 22;
            const int height = 15;
            if (!origin.InBounds(map) || !(origin + new IntVec3(width, 0, height)).InBounds(map))
            {
                Messages.Message("[Hospital Debug] Click further away from the map edge (needs 22x15 space).", MessageTypeDefOf.RejectInput, false);
                return;
            }

            ThingDef wallDef = ThingDefOf.Wall;
            ThingDef doorDef = ThingDefOf.Door;
            ThingDef bedDef = DefDatabase<ThingDef>.GetNamedSilentFail("HospitalBed") ?? ThingDefOf.Bed;
            ThingDef stoolDef = DefDatabase<ThingDef>.GetNamedSilentFail("Stool");
            ThingDef lightDef = DefDatabase<ThingDef>.GetNamedSilentFail("StandingLamp");
            ThingDef vitalsDef = DefDatabase<ThingDef>.GetNamedSilentFail("VitalsMonitor");
            ThingDef sculptureDef = DefDatabase<ThingDef>.GetNamedSilentFail("SculptureLarge");
            ThingDef landingDef = DefDatabase<ThingDef>.GetNamedSilentFail("PatientLandingSpot");
            ThingDef waitingDef = DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
            TerrainDef woodFloor = DefDatabase<TerrainDef>.GetNamedSilentFail("WoodPlankFloor") ?? TerrainDefOf.Concrete;
            TerrainDef sterileFloor = DefDatabase<TerrainDef>.GetNamedSilentFail("SterileTile") ?? woodFloor;
            ThingDef stoneStuff = ThingDefOf.BlocksGranite ?? ThingDefOf.WoodLog;

            // Clear area
            for (int x = 0; x <= width; x++)
            {
                for (int z = 0; z <= height; z++)
                {
                    IntVec3 c = origin + new IntVec3(x, 0, z);
                    List<Thing> things = new List<Thing>(c.GetThingList(map));
                    for (int i = 0; i < things.Count; i++)
                    {
                        if (!(things[i] is Pawn) && things[i].def.destroyable)
                        {
                            things[i].Destroy();
                        }
                    }
                }
            }

            // 1. Standard Ward (x: 0..6, z: 7..14)
            BuildRoom(map, origin, 0, 7, 6, 14, wallDef, stoneStuff, woodFloor, new IntVec3(3, 0, 7), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(1, 0, 12), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceHospitalBed(map, origin + new IntVec3(3, 0, 12), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceHospitalBed(map, origin + new IntVec3(5, 0, 12), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceHospitalBed(map, origin + new IntVec3(1, 0, 9), bedDef, Rot4.North, false, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceSimpleThing(map, origin + new IntVec3(5, 0, 8), lightDef);

            // 2. Surgery Room (x: 6..12, z: 7..14) - sterile
            BuildRoom(map, origin, 6, 7, 12, 14, wallDef, stoneStuff, sterileFloor, new IntVec3(9, 0, 7), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(7, 0, 12), bedDef, Rot4.South, true, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceHospitalBed(map, origin + new IntVec3(9, 0, 12), bedDef, Rot4.South, true, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceHospitalBed(map, origin + new IntVec3(11, 0, 12), bedDef, Rot4.South, true, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceSimpleThing(map, origin + new IntVec3(8, 0, 13), vitalsDef);
            PlaceSimpleThing(map, origin + new IntVec3(10, 0, 13), vitalsDef);
            PlaceSimpleThing(map, origin + new IntVec3(7, 0, 8), lightDef);

            // 3. ICU / Quarantine (x: 12..17, z: 7..14) - sterile
            BuildRoom(map, origin, 12, 7, 17, 14, wallDef, stoneStuff, sterileFloor, new IntVec3(14, 0, 7), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(13, 0, 12), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.IcuQuarantine);
            PlaceHospitalBed(map, origin + new IntVec3(15, 0, 12), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.IcuQuarantine);
            PlaceSimpleThing(map, origin + new IntVec3(16, 0, 8), lightDef);

            // 4. Psychiatric / Rehab (x: 17..22, z: 7..14)
            BuildRoom(map, origin, 17, 7, 22, 14, wallDef, stoneStuff, woodFloor, new IntVec3(19, 0, 7), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(18, 0, 12), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.PsychiatricRehab);
            PlaceHospitalBed(map, origin + new IntVec3(20, 0, 12), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.PsychiatricRehab);
            PlaceSimpleThing(map, origin + new IntVec3(21, 0, 8), lightDef);

            // 5. VIP Suite #1 (x: 0..5, z: 0..5)
            BuildRoom(map, origin, 0, 0, 5, 5, wallDef, stoneStuff, woodFloor, new IntVec3(2, 0, 5), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(2, 0, 2), bedDef, Rot4.North, false, HospitalBedClass.VipSuite, HospitalWardType.General);
            PlaceStuffedArt(map, origin + new IntVec3(4, 0, 1), sculptureDef, ThingDefOf.Gold);
            PlaceSimpleThing(map, origin + new IntVec3(1, 0, 4), lightDef);

            // 6. VIP Suite #2 (x: 5..10, z: 0..5)
            BuildRoom(map, origin, 5, 0, 10, 5, wallDef, stoneStuff, woodFloor, new IntVec3(7, 0, 5), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(7, 0, 2), bedDef, Rot4.North, false, HospitalBedClass.VipSuite, HospitalWardType.General);
            PlaceStuffedArt(map, origin + new IntVec3(9, 0, 1), sculptureDef, ThingDefOf.Gold);
            PlaceSimpleThing(map, origin + new IntVec3(6, 0, 4), lightDef);

            // 7. Waiting Room (x: 11..19, z: 0..5)
            BuildRoom(map, origin, 11, 0, 19, 5, wallDef, stoneStuff, woodFloor, new IntVec3(15, 0, 5), doorDef);
            PlaceSimpleThing(map, origin + new IntVec3(15, 0, 3), waitingDef);
            for (int sx = 12; sx <= 18; sx += 2)
            {
                PlaceStuffedThing(map, origin + new IntVec3(sx, 0, 1), stoolDef, ThingDefOf.WoodLog);
                PlaceStuffedThing(map, origin + new IntVec3(sx, 0, 2), stoolDef, ThingDefOf.WoodLog);
            }
            PlaceSimpleThing(map, origin + new IntVec3(18, 0, 4), lightDef);

            // Outdoor Landing Spot + test supplies in courtyard (z = 6)
            PlaceSimpleThing(map, origin + new IntVec3(10, 0, 6), landingDef);
            SpawnSupplyStack(map, origin + new IntVec3(20, 0, 2), ThingDefOf.MedicineIndustrial, 50);
            SpawnSupplyStack(map, origin + new IntVec3(21, 0, 2), ThingDefOf.MedicineHerbal, 50);
            SpawnSupplyStack(map, origin + new IntVec3(20, 0, 3), ThingDefOf.MedicineUltratech, 20);
            SpawnSupplyStack(map, origin + new IntVec3(21, 0, 3), DefDatabase<ThingDef>.GetNamedSilentFail("MealLavish"), 30);
            SpawnSupplyStack(map, origin + new IntVec3(20, 0, 4), DefDatabase<ThingDef>.GetNamedSilentFail("MealSimple"), 30);
            SpawnSupplyStack(map, origin + new IntVec3(21, 0, 4), BloodTransfusionUtility.GetPreferredBloodPackDef(), 20);

            // Open hospital 24h for immediate testing
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital != null)
            {
                hospital.openForBusiness = true;
                hospital.AcceptSurgery = true;
                hospital.MassCasualties = true;
                for (int h = 0; h < hospital.openingHours.Count; h++)
                {
                    hospital.openingHours[h] = true;
                }
            }

            Messages.Message("[Hospital Debug] Built full test hospital complex (Ward, Surgery, ICU, Rehab, 2x VIP Suites, Waiting Room, Landing Spot & supplies) and opened 24h!",
                new LookTargets(origin + new IntVec3(10, 0, 7), map), MessageTypeDefOf.PositiveEvent, false);
        }

        private static void BuildRoom(Map map, IntVec3 origin, int x0, int z0, int x1, int z1,
            ThingDef wallDef, ThingDef wallStuff, TerrainDef floor, IntVec3 doorOffset, ThingDef doorDef)
        {
            IntVec3 doorCell = origin + doorOffset;
            for (int x = x0; x <= x1; x++)
            {
                for (int z = z0; z <= z1; z++)
                {
                    IntVec3 c = origin + new IntVec3(x, 0, z);
                    map.terrainGrid.SetTerrain(c, floor);
                    map.roofGrid.SetRoof(c, RoofDefOf.RoofConstructed);

                    bool isBorder = (x == x0 || x == x1 || z == z0 || z == z1);
                    if (!isBorder) continue;

                    if (c == doorCell)
                    {
                        Thing existing = c.GetEdifice(map);
                        if (existing != null) existing.Destroy();
                        Thing door = ThingMaker.MakeThing(doorDef, ThingDefOf.WoodLog);
                        door.SetFactionDirect(Faction.OfPlayer);
                        GenSpawn.Spawn(door, c, map);
                    }
                    else if (c.GetEdifice(map) == null)
                    {
                        Thing wall = ThingMaker.MakeThing(wallDef, wallStuff);
                        wall.SetFactionDirect(Faction.OfPlayer);
                        GenSpawn.Spawn(wall, c, map);
                    }
                }
            }
        }

        private static void PlaceHospitalBed(Map map, IntVec3 cell, ThingDef bedDef, Rot4 rot,
            bool isSurgery, HospitalBedClass bedClass, HospitalWardType wardType)
        {
            if (bedDef == null || !cell.InBounds(map)) return;
            ThingDef stuff = bedDef.MadeFromStuff ? ThingDefOf.Steel : null;
            Building_Bed bed = ThingMaker.MakeThing(bedDef, stuff) as Building_Bed;
            if (bed == null) return;
            bed.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(bed, cell, map, rot);
            bed.Medical = true;
            CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
            if (comp != null)
            {
                comp.Hospital = true;
                comp.Surgery = isSurgery;
                comp.BedClass = bedClass;
                comp.WardType = wardType;
            }
        }

        private static void PlaceSimpleThing(Map map, IntVec3 cell, ThingDef def)
        {
            if (def == null || !cell.InBounds(map)) return;
            ThingDef stuff = def.MadeFromStuff ? ThingDefOf.Steel : null;
            Thing t = ThingMaker.MakeThing(def, stuff);
            if (t.def.CanHaveFaction) t.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(t, cell, map);
        }

        private static void PlaceStuffedThing(Map map, IntVec3 cell, ThingDef def, ThingDef stuff)
        {
            if (def == null || !cell.InBounds(map)) return;
            Thing t = ThingMaker.MakeThing(def, def.MadeFromStuff ? stuff : null);
            if (t.def.CanHaveFaction) t.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(t, cell, map);
        }

        private static void PlaceStuffedArt(Map map, IntVec3 cell, ThingDef def, ThingDef stuff)
        {
            if (def == null || !cell.InBounds(map)) return;
            Thing t = ThingMaker.MakeThing(def, def.MadeFromStuff ? stuff : null);
            CompQuality q = t.TryGetComp<CompQuality>();
            q?.SetQuality(QualityCategory.Masterwork, ArtGenerationContext.Colony);
            if (t.def.CanHaveFaction) t.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(t, cell, map);
        }

        private static void SpawnSupplyStack(Map map, IntVec3 cell, ThingDef def, int count)
        {
            if (def == null || !cell.InBounds(map)) return;
            Thing t = ThingMaker.MakeThing(def);
            t.stackCount = UnityEngine.Mathf.Min(count, def.stackLimit);
            GenPlace.TryPlaceThing(t, cell, map, ThingPlaceMode.Near);
        }

        [DebugAction(Category, "Spawn patient now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnPatientNow()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail("PatientArrives");
            if (def == null)
            {
                Messages.Message("PatientArrives IncidentDef not found.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            if (!def.Worker.TryExecute(parms))
            {
                Messages.Message("PatientArrives did not fire (check Hospital Policies: open, free beds, no danger).", MessageTypeDefOf.RejectInput, false);
            }
        }

        [DebugAction(Category, "Spawn mass casualty now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnMassCasualtyNow()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail("MassCasualtyEvent");
            if (def == null)
            {
                Messages.Message("MassCasualtyEvent IncidentDef not found.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            if (!def.Worker.TryExecute(parms))
            {
                Messages.Message("MassCasualtyEvent did not fire (check Hospital Policies: open, MCE enabled, free beds).", MessageTypeDefOf.RejectInput, false);
            }
        }

        [DebugAction(Category, "Add +100 Reputation XP", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddReputationXp100()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.DebugAddXp(100, "Debug (+100 XP)", Find.CurrentMap);
        }

        [DebugAction(Category, "Add -50 Reputation XP", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void RemoveReputationXp50()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.DebugAddXp(-50, "Debug (-50 XP)", Find.CurrentMap);
        }

        [DebugAction(Category, "Add +30 Altruistic", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddAltruistic()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.AltruismScore += 30f;
            Messages.Message($"[Hospital Debug] Altruistic = {hospital.Reputation.AltruismScore:0} (Active: {hospital.Reputation.Alignment})", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Add +30 Corporate", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddCorporate()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.CorporateScore += 30f;
            Messages.Message($"[Hospital Debug] Corporate = {hospital.Reputation.CorporateScore:0} (Active: {hospital.Reputation.Alignment})", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Add +30 Clandestine", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddClandestine()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;
            hospital.Reputation.ClandestineScore += 30f;
            Messages.Message($"[Hospital Debug] Clandestine = {hospital.Reputation.ClandestineScore:0} (Active: {hospital.Reputation.Alignment})", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Reset Reputation & Alignment", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ResetReputation()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            hospital.Reputation = new HospitalReputation();
            Messages.Message("[Hospital Debug] Reputation and Alignment reset.", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Add +1 Specialization Point", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddSpecializationPoint()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Specializations == null) return;
            hospital.Specializations.BonusDebugPoints++;
            int avail = hospital.Specializations.GetAvailablePoints(hospital.Reputation);
            Messages.Message($"[Hospital Debug] +1 Specialization Point (Available: {avail}).", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Reset Specializations (free)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ResetSpecializationsFree()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Specializations == null) return;
            hospital.Specializations.TryRespec(ignoreCooldown: true);
        }

        [DebugAction(Category, "Spawn VIP patient now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnVipPatientNow()
        {
            SpawnSpecialPatientDebug(isVip: true, isRehab: false);
        }

        [DebugAction(Category, "Spawn Rehab patient now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnRehabPatientNow()
        {
            SpawnSpecialPatientDebug(isVip: false, isRehab: true);
        }

        [DebugAction(Category, "Trigger Emergency Medical Supply Drop", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerEmergencyDropNow()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            hospital?.Contracts?.TryRequestEmergencySupplyDrop(map, hospital, automatic: false, forcedDebug: true);
        }

        [DebugAction(Category, "Trigger Visiting Specialist Workshop (free)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerWorkshopFreeNow()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            hospital?.Academy?.TryRunVisitingWorkshop(map, freeDebug: true);
        }

        [DebugAction(Category, "Advance active contracts by +5 days", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AdvanceContracts5Days()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital?.Contracts == null || hospital.Contracts.ActiveContracts.Count == 0)
            {
                Messages.Message("[Hospital Debug] No active contracts.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            for (int i = 0; i < hospital.Contracts.ActiveContracts.Count; i++)
            {
                hospital.Contracts.ActiveContracts[i].NextPayoutTick -= 5 * 60000;
                hospital.Contracts.ActiveContracts[i].EndTick -= 5 * 60000;
            }
            hospital.Contracts.TickContracts(map, hospital);
            Messages.Message("[Hospital Debug] Advanced active contracts by 5 days.", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Spawn Allied Garrison now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnAlliedGarrisonNow()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            AlliedGarrisonUtility.TryRequestGarrison(map, hospital, forced: true);
        }

        [DebugAction(Category, "Dismiss Allied Garrison", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DismissAlliedGarrisonNow()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            AlliedGarrisonUtility.DismissGarrison(map, hospital);
        }

        [DebugAction(Category, "Trigger Allied Emergency Reinforcements now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerAlliedReinforcementsNow()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            if (!AlliedDefenseUtility.TryDispatchEmergencyReinforcements(map, hospital, 0f, forced: true))
            {
                Messages.Message("[Hospital Debug] No allied or high-goodwill (>=45) faction available.", MessageTypeDefOf.RejectInput, false);
            }
        }

        [DebugAction(Category, "Trigger Allied Care Package now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerAlliedCarePackageNow()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            if (!HospitalCharterUtility.TrySendAlliedCarePackage(map, hospital))
            {
                Messages.Message("[Hospital Debug] No allied or high-goodwill (>=40) faction found.", MessageTypeDefOf.RejectInput, false);
            }
        }

        [DebugAction(Category, "Trigger War Hospital Assassination Raid", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerAssassinationRaidNow()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            if (!HospitalCharterUtility.TryTriggerAssassinationRaid(map, hospital, force: true))
            {
                Messages.Message("[Hospital Debug] Need at least 1 active patient and 1 hostile faction.", MessageTypeDefOf.RejectInput, false);
            }
        }

        [DebugAction(Category, "Trigger random Niche Event now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerRandomNicheEventNow()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            if (!HospitalNicheEvents.TriggerRandomEligibleEvent(map))
            {
                Messages.Message("[Hospital Debug] Could not trigger niche event (check eligible factions).", MessageTypeDefOf.RejectInput, false);
            }
        }

        [DebugAction(Category, "Trigger specific Niche Event...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static List<DebugActionNode> TriggerSpecificNicheEventMenu()
        {
            List<DebugActionNode> list = new List<DebugActionNode>();
            foreach (HospitalNicheEventKind kind in System.Enum.GetValues(typeof(HospitalNicheEventKind)))
            {
                HospitalNicheEventKind localKind = kind;
                list.Add(new DebugActionNode(localKind.ToString(), DebugActionType.Action, delegate
                {
                    Map map = Find.CurrentMap;
                    if (map != null)
                    {
                        HospitalNicheEvents.TriggerEvent(map, localKind);
                    }
                }));
            }
            return list;
        }

        [DebugAction(Category, "Spawn 10 Blood Packs (click)", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnBloodPacksAtClick()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            IntVec3 cell = UI.MouseCell();
            if (!cell.InBounds(map)) return;

            ThingDef packDef = BloodTransfusionUtility.GetPreferredBloodPackDef();
            if (packDef == null)
            {
                Messages.Message("[Hospital Debug] No blood pack ThingDef found.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            SpawnSupplyStack(map, cell, packDef, 10);
            Messages.Message($"[Hospital Debug] Spawned 10x {packDef.LabelCap}.", new LookTargets(cell, map), MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Spawn downed patient (click)", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnDownedPatientAtClick()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            IntVec3 cell = UI.MouseCell();
            if (!cell.InBounds(map) || !cell.Standable(map))
            {
                Messages.Message("[Hospital Debug] Click a valid standable cell on the map.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Faction faction = null;
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (!f.IsPlayer && !f.defeated && !f.Hidden && f.AllyOrNeutralTo(Faction.OfPlayer) && f.def.humanlikeFaction)
                {
                    faction = f;
                    break;
                }
            }
            if (faction == null)
            {
                Messages.Message("[Hospital Debug] No eligible neutral/allied faction found.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn pawn = IncidentHelper.GeneratePawn(faction);
            IncidentHelper.SetUpNewPatient(pawn);
            PatientData data = new PatientData(GenDate.TicksGame, pawn.MarketValue, pawn.needs.mood.curLevelInt, PatientType.Wounds);

            GenSpawn.Spawn(pawn, cell, map);
            PatientUtility.DamagePawn(pawn, data, hospital);

            // Guarantee downed state with significant BloodLoss for rescue & field transfusion testing
            Hediff bloodLoss = HediffMaker.MakeHediff(HediffDefOf.BloodLoss, pawn);
            bloodLoss.Severity = 0.65f;
            pawn.health.AddHediff(bloodLoss);
            pawn.health.CheckForStateChange(null, bloodLoss);

            hospital.PatientArrived(pawn, data);
            pawn.foodRestriction = new Pawn_FoodRestrictionTracker(pawn)
            {
                CurrentFoodPolicy = hospital.PatientFoodPolicy
            };
            Verse.AI.Group.LordMaker.MakeNewLord(faction, new LordJob_VisitColonyAsPatient(faction), map, new List<Pawn> { pawn });

            Messages.Message($"[Hospital Debug] Spawned downed patient: {pawn.LabelShortCap} (BloodLoss 65%).", pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        private static void SpawnSpecialPatientDebug(bool isVip, bool isRehab)
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            Faction faction = null;
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (!f.IsPlayer && !f.defeated && !f.Hidden && f.AllyOrNeutralTo(Faction.OfPlayer) && f.def.humanlikeFaction)
                {
                    faction = f;
                    break;
                }
            }
            if (faction == null)
            {
                Messages.Message("[Hospital Debug] No eligible neutral/allied faction found.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn pawn = IncidentHelper.GeneratePawn(faction);
            IncidentHelper.SetUpNewPatient(pawn);
            PatientType type = isRehab ? PatientType.Rehab : PatientType.Wounds;
            PatientData data = new PatientData(GenDate.TicksGame, pawn.MarketValue, pawn.needs.mood.curLevelInt, type)
            {
                IsVip = isVip
            };

            IntVec3 loc = DropCellFinder.TryFindSafeLandingSpotCloseToColony(map, IntVec2.Two);
            GenSpawn.Spawn(pawn, loc, map);
            PatientUtility.DamagePawn(pawn, data, hospital);
            hospital.PatientArrived(pawn, data);
            pawn.foodRestriction = new Pawn_FoodRestrictionTracker(pawn)
            {
                CurrentFoodPolicy = hospital.PatientFoodPolicy
            };
            Verse.AI.Group.LordMaker.MakeNewLord(faction, new LordJob_VisitColonyAsPatient(faction), map, new List<Pawn> { pawn });

            string kind = isVip ? "VIP" : "Rehab";
            Messages.Message($"[Hospital Debug] Spawned {kind} patient: {pawn.LabelShortCap}.", pawn, MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Cure & discharge patient", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void CurePatientNow(Pawn pawn)
        {
            if (pawn == null || !pawn.IsPatient(out HospitalMapComponent hospital))
            {
                Messages.Message("[Hospital Debug] Selected pawn is not an active patient.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            CureAndDischargeSinglePatient(pawn, hospital);
        }

        [DebugAction(Category, "Cure & discharge ALL patients", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void CureAllPatientsNow()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            List<Pawn> activePatients = new List<Pawn>();
            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && !pair.Key.Dead && !pair.Key.Destroyed && !pair.Value.Dismissed)
                {
                    activePatients.Add(pair.Key);
                }
            }

            if (activePatients.Count == 0)
            {
                Messages.Message("[Hospital Debug] No active patients to cure.", MessageTypeDefOf.NeutralEvent, false);
                return;
            }

            for (int i = 0; i < activePatients.Count; i++)
            {
                CureAndDischargeSinglePatient(activePatients[i], hospital);
            }

            Messages.Message($"[Hospital Debug] Cured and discharged {activePatients.Count} patient(s).", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Full heal pawn (restore limbs & conditions)", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void FullHealAnyPawn(Pawn pawn)
        {
            if (pawn == null || pawn.Dead)
            {
                Messages.Message("[Hospital Debug] Select a living pawn to heal.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            FullHealPawnInternal(pawn);
            Messages.Message($"[Hospital Debug] Fully healed {pawn.LabelShortCap} (limbs & conditions restored).", MessageTypeDefOf.PositiveEvent, false);
        }

        private static void CureAndDischargeSinglePatient(Pawn pawn, HospitalMapComponent hospital)
        {
            FullHealPawnInternal(pawn);

            if (hospital.GetPatientData(pawn, out PatientData data))
            {
                data.HasPendingSurgeryBill = false;
                data.RehabStayEndTick = 0;
                if (data.Bill <= 0f && data.SurgeryBill <= 0f)
                {
                    data.Bill = 120f;
                }
            }

            hospital.PatientLeaves(pawn);
        }

        private static void FullHealPawnInternal(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return;

            // Remove missing parts first (restoring limbs/organs), then all injuries, diseases, addictions, and negative conditions.
            // Keeps beneficial implants/bionics intact.
            List<Hediff> hediffs = new List<Hediff>(pawn.health.hediffSet.hediffs);
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null) continue;
                bool shouldRemove = h is Hediff_MissingPart
                    || h is Hediff_Injury
                    || h is Hediff_Addiction
                    || h.def.isBad
                    || h.TendableNow()
                    || h.def == HediffDefOf.BloodLoss
                    || h.def == HediffDefOf.Anesthetic
                    || h.def == HediffDefOf.Malnutrition
                    || h.def == HediffDefOf.Hypothermia
                    || h.def == HediffDefOf.Heatstroke
                    || h.def == HediffDefOf.ToxicBuildup;

                if (shouldRemove)
                {
                    pawn.health.RemoveHediff(h);
                }
            }

            pawn.health.hediffSet.DirtyCache();
            pawn.health.capacities.Clear();
            pawn.health.CheckForStateChange(null, null);
        }

        // --- Phase 1 Debug Actions (12 Tiers, Hybrid Alignment, Charity Quota, Panoramic Visuals, Room Quality Inspector) ---

        [DebugAction(Category, "Set Prestige Tier...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SetPrestigeTierMenu()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;

            List<DebugMenuOption> opts = new List<DebugMenuOption>();
            foreach (HospitalTier tier in System.Enum.GetValues(typeof(HospitalTier)))
            {
                HospitalTier localTier = tier;
                float minXp = HospitalReputation.GetMinXpForTier(localTier);
                opts.Add(new DebugMenuOption($"T{(int)localTier}: {HospitalReputation.GetTierLabel(localTier)} ({minXp:0} XP)", DebugMenuOptionMode.Action, () =>
                {
                    hospital.Reputation.TotalXp = minXp;
                    Messages.Message($"[Hospital Debug] Prestige set to T{(int)localTier} {HospitalReputation.GetTierLabel(localTier)} ({minXp:0} XP).", MessageTypeDefOf.PositiveEvent, false);
                }));
            }
            opts.Add(new DebugMenuOption($"T11 5★ Mastery ({HospitalReputation.GetMaxMasteryXp():0} XP)", DebugMenuOptionMode.Action, () =>
            {
                hospital.Reputation.TotalXp = HospitalReputation.GetMaxMasteryXp();
                Messages.Message($"[Hospital Debug] Prestige set to Max Mastery ({hospital.Reputation.TotalXp:0} XP).", MessageTypeDefOf.PositiveEvent, false);
            }));

            Find.WindowStack.Add(new Dialog_DebugOptionListLister(opts));
        }

        [DebugAction(Category, "Set Hybrid Alignment...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SetHybridAlignmentMenu()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation == null) return;

            var presets = new (string label, float alt, float corp, float clan)[]
            {
                ("Balanced (0 / 0 / 0)", 0f, 0f, 0f),
                ("Altruistic + Corporate (Philanthropic Private)", 80f, 45f, 5f),
                ("Corporate + Altruistic (Social Corporate)", 45f, 80f, 5f),
                ("Corporate + Clandestine (Front Clinic)", 5f, 80f, 45f),
                ("Clandestine + Corporate (Clandestine Syndicate)", 5f, 45f, 80f),
                ("Altruistic + Clandestine (Underground Sanctuary)", 80f, 5f, 45f),
                ("Clandestine + Altruistic (No-Questions Refuge)", 45f, 5f, 80f)
            };

            List<DebugMenuOption> opts = new List<DebugMenuOption>(presets.Length);
            for (int i = 0; i < presets.Length; i++)
            {
                var p = presets[i];
                opts.Add(new DebugMenuOption(p.label, DebugMenuOptionMode.Action, () =>
                {
                    HospitalMod.Settings.EnableReputationSystem = true;
                    HospitalMod.Settings.EnableAlignmentSystem = true;
                    hospital.Reputation.AltruismScore = p.alt;
                    hospital.Reputation.CorporateScore = p.corp;
                    hospital.Reputation.ClandestineScore = p.clan;
                    Messages.Message($"[Hospital Debug] Alignment: {hospital.Reputation.GetHybridIdentityLabel()}", MessageTypeDefOf.PositiveEvent, false);
                }));
            }

            Find.WindowStack.Add(new Dialog_DebugOptionListLister(opts));
        }

        [DebugAction(Category, "Emit emotion bubbles on all patients", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void EmitEmotionBubblesAllPatients()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients == null) return;

            HospitalMod.Settings.EnablePanoramicVisuals = true;
            HospitalVisualOverlay.QuickVisualsVisible = true;
            int idx = 0;
            int count = 0;
            foreach (var pair in hospital.Patients)
            {
                Pawn p = pair.Key;
                if (p == null || pair.Value == null || pair.Value.Dismissed || p.Dead || !p.Spawned) continue;
                HospitalBubbleType type = (HospitalBubbleType)(idx % 6);
                HospitalVisualOverlay.TryEmitBubble(p, type, bypassCooldown: true);
                idx++;
                count++;
            }
            Messages.Message($"[Hospital Debug] Emitted emotion bubbles on {count} active patient(s).", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Toggle Room Quality Overlay", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ToggleRoomQualityOverlayDebug()
        {
            HospitalMod.Settings.EnableRoomTiersAndWards = true;
            HospitalRoomOverlay.ShowRoomQualityOverlay = !HospitalRoomOverlay.ShowRoomQualityOverlay;
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            hospital?.RoomOverlay?.MarkDirty();
            Messages.Message($"[Hospital Debug] Room Quality Overlay = {HospitalRoomOverlay.ShowRoomQualityOverlay}.", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Dirty room under mouse (test quality alert)", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DirtyRoomUnderMouse()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            IntVec3 cell = UI.MouseCell();
            if (!cell.InBounds(map)) return;
            Room room = cell.GetRoom(map);
            if (room == null || room.PsychologicallyOutdoors)
            {
                Messages.Message("[Hospital Debug] Click inside an enclosed room.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            int placed = 0;
            foreach (IntVec3 c in room.Cells)
            {
                if (placed >= 8) break;
                if (c.Standable(map))
                {
                    FilthMaker.TryMakeFilth(c, map, ThingDefOf.Filth_Blood, 2);
                    placed++;
                }
            }
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            hospital?.RoomOverlay?.MarkDirty();
            Messages.Message($"[Hospital Debug] Added filth to {placed} cells in room to test quality alerts.", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Enable Charity Quota (2) & Spawn Patient", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void EnableCharityQuotaAndSpawn()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            HospitalMod.Settings.EnableReputationSystem = true;
            hospital.CharityProgram ??= new HospitalCharityProgram();
            hospital.CharityProgram.Enabled = true;
            hospital.CharityProgram.QuotaMode = CharityQuotaMode.FixedCount;
            hospital.CharityProgram.FixedQuotaCount = 2;
            hospital.CharityProgram.AcceptWounds = true;
            hospital.CharityProgram.AcceptDiseases = true;
            hospital.CharityProgram.AcceptSurgeries = true;
            hospital.CharityProgram.AcceptRehab = true;

            SpawnPatientNow();
        }
    }
}
