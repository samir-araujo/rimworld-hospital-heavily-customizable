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

            // Spacious 38x34 full hospital complex with wide central corridor, 4 north wards,
            // 3 luxury VIP suites, large Reception & General Waiting Hall, Isolation Waiting Room,
            // Staff Quarters (5 private bedrooms + lounge/dining room) & supply depot.
            const int width = 38;
            const int height = 34;
            if (!origin.InBounds(map) || !(origin + new IntVec3(width, 0, height)).InBounds(map))
            {
                Messages.Message("[Hospital Debug] Click further away from the map edge (needs 38x34 space).", MessageTypeDefOf.RejectInput, false);
                return;
            }

            ThingDef wallDef = ThingDefOf.Wall;
            ThingDef doorDef = ThingDefOf.Door;
            ThingDef bedDef = DefDatabase<ThingDef>.GetNamedSilentFail("HospitalBed") ?? ThingDefOf.Bed;
            ThingDef colonistBedDef = ThingDefOf.Bed;
            ThingDef endTableDef = DefDatabase<ThingDef>.GetNamedSilentFail("EndTable");
            ThingDef dresserDef = DefDatabase<ThingDef>.GetNamedSilentFail("Dresser");
            ThingDef tableDef = DefDatabase<ThingDef>.GetNamedSilentFail("Table2x2c");
            ThingDef chessDef = DefDatabase<ThingDef>.GetNamedSilentFail("ChessTable");
            ThingDef stoolDef = DefDatabase<ThingDef>.GetNamedSilentFail("Stool");
            ThingDef armchairDef = DefDatabase<ThingDef>.GetNamedSilentFail("Armchair") ?? stoolDef;
            ThingDef lightDef = DefDatabase<ThingDef>.GetNamedSilentFail("StandingLamp");
            ThingDef vitalsDef = DefDatabase<ThingDef>.GetNamedSilentFail("VitalsMonitor");
            ThingDef sculptureDef = DefDatabase<ThingDef>.GetNamedSilentFail("SculptureLarge");
            ThingDef plantPotDef = DefDatabase<ThingDef>.GetNamedSilentFail("PlantPot");
            ThingDef landingDef = DefDatabase<ThingDef>.GetNamedSilentFail("PatientLandingSpot");
            ThingDef waitingDef = DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
            ThingDef receptionDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_ReceptionDesk");
            ThingDef vendingDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_VendingMachine");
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

            // Wide roofed Central Corridor (x: 0..38, z: 12..15) with sculptures & lights for Corridor Beauty
            BuildRoom(map, origin, 0, 12, 38, 15, wallDef, stoneStuff, sterileFloor, new IntVec3(19, 0, 12), doorDef);
            // West & East corridor entrances
            PlaceDoorAt(map, origin + new IntVec3(0, 0, 13), doorDef);
            PlaceDoorAt(map, origin + new IntVec3(38, 0, 13), doorDef);
            ThingDef marbleStuff = DefDatabase<ThingDef>.GetNamedSilentFail("BlocksMarble") ?? stoneStuff;
            PlaceStuffedArt(map, origin + new IntVec3(5, 0, 14), sculptureDef, marbleStuff);
            PlaceStuffedArt(map, origin + new IntVec3(18, 0, 14), sculptureDef, marbleStuff);
            PlaceStuffedArt(map, origin + new IntVec3(31, 0, 14), sculptureDef, marbleStuff);
            PlaceSimpleThing(map, origin + new IntVec3(10, 0, 14), lightDef);
            PlaceSimpleThing(map, origin + new IntVec3(26, 0, 14), lightDef);

            // --- NORTH WING (z: 15..26) ---
            // 1. Standard Ward (x: 0..10, z: 15..26) - 6 well-spaced beds
            BuildRoom(map, origin, 0, 15, 10, 26, wallDef, stoneStuff, woodFloor, new IntVec3(5, 0, 15), doorDef);
            for (int bx = 2; bx <= 8; bx += 3)
            {
                PlaceHospitalBed(map, origin + new IntVec3(bx, 0, 24), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.General);
                PlaceHospitalBed(map, origin + new IntVec3(bx, 0, 18), bedDef, Rot4.North, false, HospitalBedClass.StandardWard, HospitalWardType.General);
            }
            PlaceSimpleThing(map, origin + new IntVec3(1, 0, 21), lightDef);
            PlaceSimpleThing(map, origin + new IntVec3(9, 0, 21), lightDef);

            // 2. Surgery Wing (x: 10..20, z: 15..26) - 4 surgical beds + vitals monitors
            BuildRoom(map, origin, 10, 15, 20, 26, wallDef, stoneStuff, sterileFloor, new IntVec3(15, 0, 15), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(12, 0, 24), bedDef, Rot4.South, true, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceHospitalBed(map, origin + new IntVec3(15, 0, 24), bedDef, Rot4.South, true, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceHospitalBed(map, origin + new IntVec3(18, 0, 24), bedDef, Rot4.South, true, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceHospitalBed(map, origin + new IntVec3(12, 0, 18), bedDef, Rot4.North, true, HospitalBedClass.StandardWard, HospitalWardType.General);
            PlaceSimpleThing(map, origin + new IntVec3(13, 0, 25), vitalsDef);
            PlaceSimpleThing(map, origin + new IntVec3(16, 0, 25), vitalsDef);
            PlaceSimpleThing(map, origin + new IntVec3(13, 0, 17), vitalsDef);
            PlaceSimpleThing(map, origin + new IntVec3(19, 0, 20), lightDef);

            // 3. ICU / Quarantine Wing (x: 20..29, z: 15..26) - 4 ICU beds + vitals
            BuildRoom(map, origin, 20, 15, 29, 26, wallDef, stoneStuff, sterileFloor, new IntVec3(24, 0, 15), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(22, 0, 24), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.IcuQuarantine);
            PlaceHospitalBed(map, origin + new IntVec3(26, 0, 24), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.IcuQuarantine);
            PlaceHospitalBed(map, origin + new IntVec3(22, 0, 18), bedDef, Rot4.North, false, HospitalBedClass.StandardWard, HospitalWardType.IcuQuarantine);
            PlaceHospitalBed(map, origin + new IntVec3(26, 0, 18), bedDef, Rot4.North, false, HospitalBedClass.StandardWard, HospitalWardType.IcuQuarantine);
            PlaceSimpleThing(map, origin + new IntVec3(24, 0, 25), vitalsDef);
            PlaceSimpleThing(map, origin + new IntVec3(24, 0, 17), vitalsDef);
            PlaceSimpleThing(map, origin + new IntVec3(28, 0, 21), lightDef);

            // 4. Psychiatric / Rehab Wing (x: 29..38, z: 15..26) - 4 Rehab beds
            BuildRoom(map, origin, 29, 15, 38, 26, wallDef, stoneStuff, woodFloor, new IntVec3(33, 0, 15), doorDef);
            PlaceHospitalBed(map, origin + new IntVec3(31, 0, 24), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.PsychiatricRehab);
            PlaceHospitalBed(map, origin + new IntVec3(35, 0, 24), bedDef, Rot4.South, false, HospitalBedClass.StandardWard, HospitalWardType.PsychiatricRehab);
            PlaceHospitalBed(map, origin + new IntVec3(31, 0, 18), bedDef, Rot4.North, false, HospitalBedClass.StandardWard, HospitalWardType.PsychiatricRehab);
            PlaceHospitalBed(map, origin + new IntVec3(35, 0, 18), bedDef, Rot4.North, false, HospitalBedClass.StandardWard, HospitalWardType.PsychiatricRehab);
            PlaceSimpleThing(map, origin + new IntVec3(37, 0, 21), lightDef);

            // --- SOUTH WING (z: 0..12) ---
            // 5. Luxury VIP Suites (x: 0..7, 7..14) + Royal Suite (x: 14..21 when Royalty is active, otherwise 3rd VIP Suite)
            ThingDef royalCrestDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_RoyalCrest");
            for (int s = 0; s < 3; s++)
            {
                int sx0 = s * 7;
                int sx1 = sx0 + 7;
                bool makeRoyal = (s == 2 && ModsConfig.RoyaltyActive);
                TerrainDef suiteFloor = makeRoyal ? sterileFloor : woodFloor;
                HospitalBedClass suiteClass = makeRoyal ? HospitalBedClass.RoyalSuite : HospitalBedClass.VipSuite;
                BuildRoom(map, origin, sx0, 0, sx1, 12, wallDef, stoneStuff, suiteFloor, new IntVec3(sx0 + 3, 0, 12), doorDef);
                PlaceHospitalBed(map, origin + new IntVec3(sx0 + 3, 0, 5), bedDef, Rot4.North, false, suiteClass, HospitalWardType.General);
                PlaceStuffedArt(map, origin + new IntVec3(sx0 + 5, 0, 2), sculptureDef, ThingDefOf.Gold);
                if (makeRoyal && royalCrestDef != null)
                {
                    PlaceSimpleThing(map, origin + new IntVec3(sx0 + 1, 0, 2), royalCrestDef);
                    PlaceStuffedArt(map, origin + new IntVec3(sx0 + 5, 0, 9), sculptureDef, ThingDefOf.Gold);
                }
                else
                {
                    PlaceStuffedThing(map, origin + new IntVec3(sx0 + 2, 0, 2), armchairDef, ThingDefOf.Cloth ?? ThingDefOf.WoodLog);
                }
                PlaceSimpleThing(map, origin + new IntVec3(sx0 + 1, 0, 10), lightDef);
                PlaceStuffedThing(map, origin + new IntVec3(sx0 + 6, 0, 10), plantPotDef, ThingDefOf.WoodLog);
            }

            // 6. Main Reception Hall & General Waiting Room (x: 21..32, z: 0..12)
            // South main entrance door at (26, 0) + North corridor door at (26, 12)
            BuildRoom(map, origin, 21, 0, 32, 12, wallDef, stoneStuff, sterileFloor, new IntVec3(26, 0, 12), doorDef);
            PlaceDoorAt(map, origin + new IntVec3(26, 0, 0), doorDef);
            // Reception Desk rotated SOUTH (red cross faces south toward incoming patients; staff sits NORTH behind desk!)
            PlaceRotatedThing(map, origin + new IntVec3(26, 0, 8), receptionDef, Rot4.South);
            PlaceStuffedRotatedThing(map, origin + new IntVec3(26, 0, 9), armchairDef, ThingDefOf.Cloth ?? ThingDefOf.WoodLog, Rot4.South);
            // Two Vending Machines along the west/east walls (pre-stocked with real items for instant testing)
            PlaceSimpleThing(map, origin + new IntVec3(22, 0, 9), vendingDef);
            PlaceSimpleThing(map, origin + new IntVec3(31, 0, 9), vendingDef);
            PlaceSimpleThing(map, origin + new IntVec3(26, 0, 4), waitingDef);
            for (int sx = 23; sx <= 29; sx += 2)
            {
                PlaceStuffedThing(map, origin + new IntVec3(sx, 0, 2), armchairDef, ThingDefOf.Cloth ?? ThingDefOf.WoodLog);
                PlaceStuffedThing(map, origin + new IntVec3(sx, 0, 5), stoolDef, ThingDefOf.WoodLog);
            }
            PlaceSimpleThing(map, origin + new IntVec3(22, 0, 2), lightDef);
            PlaceSimpleThing(map, origin + new IntVec3(31, 0, 2), lightDef);

            // 7. Specialized Isolation Waiting Room (x: 32..38, z: 0..12)
            BuildRoom(map, origin, 32, 0, 38, 12, wallDef, stoneStuff, sterileFloor, new IntVec3(35, 0, 12), doorDef);
            PlaceSimpleThing(map, origin + new IntVec3(35, 0, 6), waitingDef);
            Building isoSpot = (origin + new IntVec3(35, 0, 6)).GetFirstBuilding(map);
            CompHospitalWaitingSpot isoComp = isoSpot?.TryGetComp<CompHospitalWaitingSpot>();
            if (isoComp != null)
            {
                isoComp.CustomName = "HospitalWaitingPresetIsolation".Translate();
                isoComp.AllowDisease = true;
                isoComp.AllowWounds = isoComp.AllowSurgery = isoComp.AllowRehab = false;
                isoComp.AllowCompanions = false;
                isoComp.AllowOverflow = false;
            }
            PlaceStuffedThing(map, origin + new IntVec3(34, 0, 3), stoolDef, ThingDefOf.WoodLog);
            PlaceStuffedThing(map, origin + new IntVec3(36, 0, 3), stoolDef, ThingDefOf.WoodLog);
            PlaceSimpleThing(map, origin + new IntVec3(37, 0, 10), lightDef);

            // Outdoor Landing Spot + rich real-item supplies south of Reception
            PlaceSimpleThing(map, origin + new IntVec3(26, 0, -2), landingDef);
            SpawnSupplyStack(map, origin + new IntVec3(23, 0, 9), ThingDefOf.MedicineIndustrial, 50);
            SpawnSupplyStack(map, origin + new IntVec3(23, 0, 10), ThingDefOf.MedicineHerbal, 50);
            SpawnSupplyStack(map, origin + new IntVec3(24, 0, 10), ThingDefOf.MedicineUltratech, 20);
            SpawnSupplyStack(map, origin + new IntVec3(28, 0, 10), DefDatabase<ThingDef>.GetNamedSilentFail("MealLavish"), 30);
            SpawnSupplyStack(map, origin + new IntVec3(29, 0, 10), DefDatabase<ThingDef>.GetNamedSilentFail("MealFine"), 30);
            SpawnSupplyStack(map, origin + new IntVec3(30, 0, 10), DefDatabase<ThingDef>.GetNamedSilentFail("MealSimple"), 30);
            SpawnSupplyStack(map, origin + new IntVec3(22, 0, 7), DefDatabase<ThingDef>.GetNamedSilentFail("Chocolate"), 30);
            SpawnSupplyStack(map, origin + new IntVec3(31, 0, 7), DefDatabase<ThingDef>.GetNamedSilentFail("Beer"), 25);
            SpawnSupplyStack(map, origin + new IntVec3(30, 0, 9), BloodTransfusionUtility.GetPreferredBloodPackDef(), 20);

            // --- STAFF QUARTERS & LOUNGE (z: 28..40, north of hospital with 2-cell walkway) ---
            // 10 comfortable private colonist bedrooms (5 in row 1 z: 28..34 + 5 in row 2 z: 34..40)
            for (int r = 0; r < 5; r++)
            {
                int rx0 = r * 5;
                int rx1 = rx0 + 5;
                BuildRoom(map, origin, rx0, 28, rx1, 34, wallDef, stoneStuff, woodFloor, new IntVec3(rx0 + 2, 0, 28), doorDef);
                PlaceColonistBed(map, origin + new IntVec3(rx0 + 2, 0, 32), colonistBedDef, Rot4.South);
                PlaceStuffedThing(map, origin + new IntVec3(rx0 + 3, 0, 32), endTableDef, ThingDefOf.WoodLog);
                PlaceStuffedThing(map, origin + new IntVec3(rx0 + 1, 0, 33), dresserDef, ThingDefOf.WoodLog);
                PlaceSimpleThing(map, origin + new IntVec3(rx0 + 4, 0, 29), lightDef);
            }

            if (origin.z + 41 < map.Size.z)
            {
                // Clear upper staff row (z: 35..41)
                for (int x = 0; x <= 25; x++)
                {
                    for (int z = 35; z <= 41; z++)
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
                for (int r = 0; r < 5; r++)
                {
                    int rx0 = r * 5;
                    int rx1 = rx0 + 5;
                    BuildRoom(map, origin, rx0, 34, rx1, 40, wallDef, stoneStuff, woodFloor, new IntVec3(rx0 + 2, 0, 40), doorDef);
                    PlaceColonistBed(map, origin + new IntVec3(rx0 + 2, 0, 36), colonistBedDef, Rot4.North);
                    PlaceStuffedThing(map, origin + new IntVec3(rx0 + 3, 0, 36), endTableDef, ThingDefOf.WoodLog);
                    PlaceStuffedThing(map, origin + new IntVec3(rx0 + 1, 0, 35), dresserDef, ThingDefOf.WoodLog);
                    PlaceSimpleThing(map, origin + new IntVec3(rx0 + 4, 0, 39), lightDef);
                }
            }

            // Staff Lounge & Dining Room (x: 25..38, z: 28..34)
            BuildRoom(map, origin, 25, 28, 38, 34, wallDef, stoneStuff, woodFloor, new IntVec3(31, 0, 28), doorDef);
            PlaceStuffedThing(map, origin + new IntVec3(29, 0, 31), tableDef, ThingDefOf.WoodLog);
            PlaceStuffedThing(map, origin + new IntVec3(28, 0, 31), armchairDef, ThingDefOf.Cloth ?? ThingDefOf.WoodLog);
            PlaceStuffedThing(map, origin + new IntVec3(31, 0, 31), armchairDef, ThingDefOf.Cloth ?? ThingDefOf.WoodLog);
            PlaceStuffedThing(map, origin + new IntVec3(29, 0, 30), armchairDef, ThingDefOf.Cloth ?? ThingDefOf.WoodLog);
            PlaceStuffedThing(map, origin + new IntVec3(29, 0, 33), armchairDef, ThingDefOf.Cloth ?? ThingDefOf.WoodLog);
            PlaceStuffedThing(map, origin + new IntVec3(35, 0, 31), chessDef, ThingDefOf.WoodLog);
            PlaceStuffedThing(map, origin + new IntVec3(34, 0, 31), stoolDef, ThingDefOf.WoodLog);
            PlaceStuffedThing(map, origin + new IntVec3(36, 0, 31), stoolDef, ThingDefOf.WoodLog);
            PlaceSimpleThing(map, origin + new IntVec3(26, 0, 33), lightDef);
            PlaceSimpleThing(map, origin + new IntVec3(37, 0, 33), lightDef);

            // --- PHASE 4 MODULAR ROOMS & CLANDESTINE TEST WING (x: 38..47) ---
            ThingDef fountainDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_ZenFountain");
            ThingDef planterDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_HealingFlowerPlanter");
            ThingDef benchDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_GardenBench");
            ThingDef donationDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_DonationStation");
            ThingDef hotTubDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_HotTub");
            ThingDef ofuroDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_OfuroBath");
            ThingDef candlesDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_AromaCandles");
            ThingDef saunaDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_SaunaHeater");
            ThingDef condDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_ConditioningTerminal");
            ThingDef restraintDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_RestraintBed");

            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();

            // Therapeutic Garden (x: 38..47, z: 16..26)
            if (origin.x + 47 < map.Size.x)
            {
                BuildRoom(map, origin, 38, 16, 47, 26, wallDef, stoneStuff, woodFloor, new IntVec3(38, 0, 21), doorDef);
                PlaceStuffedThing(map, origin + new IntVec3(42, 0, 21), fountainDef, stoneStuff);
                PlaceStuffedThing(map, origin + new IntVec3(40, 0, 18), planterDef, ThingDefOf.WoodLog);
                PlaceStuffedThing(map, origin + new IntVec3(45, 0, 18), planterDef, ThingDefOf.WoodLog);
                PlaceStuffedRotatedThing(map, origin + new IntVec3(42, 0, 24), benchDef, ThingDefOf.WoodLog, Rot4.South);
                PlaceRotatedThing(map, origin + new IntVec3(43, 0, 18), donationDef, Rot4.South);
                PlaceSimpleThing(map, origin + new IntVec3(46, 0, 25), lightDef);

                // Medical Spa (x: 38..47, z: 8..16)
                BuildRoom(map, origin, 38, 8, 47, 16, wallDef, stoneStuff, sterileFloor, new IntVec3(38, 0, 12), doorDef);
                PlaceSimpleThing(map, origin + new IntVec3(42, 0, 12), hotTubDef);
                PlaceStuffedRotatedThing(map, origin + new IntVec3(45, 0, 10), ofuroDef, ThingDefOf.WoodLog, Rot4.East);
                PlaceSimpleThing(map, origin + new IntVec3(40, 0, 14), candlesDef);
                PlaceSimpleThing(map, origin + new IntVec3(45, 0, 14), candlesDef);
                PlaceSimpleThing(map, origin + new IntVec3(46, 0, 15), lightDef);

                // Standalone Clinical Sauna (x: 38..47, z: 0..8)
                BuildRoom(map, origin, 38, 0, 47, 8, wallDef, stoneStuff, woodFloor, new IntVec3(38, 0, 4), doorDef);
                PlaceSimpleThing(map, origin + new IntVec3(44, 0, 4), saunaDef);
                PlaceStuffedRotatedThing(map, origin + new IntVec3(42, 0, 6), benchDef, ThingDefOf.WoodLog, Rot4.South);
                PlaceStuffedRotatedThing(map, origin + new IntVec3(42, 0, 2), benchDef, ThingDefOf.WoodLog, Rot4.North);
                PlaceSimpleThing(map, origin + new IntVec3(45, 0, 6), candlesDef);

                // Clandestine Conditioning Room behind a Restricted Access door (x: 38..47, z: 28..34)
                BuildRoom(map, origin, 38, 28, 47, 34, wallDef, stoneStuff, sterileFloor, new IntVec3(42, 0, 28), doorDef);
                Building_Door secretDoor = (origin + new IntVec3(42, 0, 28)).GetEdifice(map) as Building_Door;
                if (secretDoor != null && hospital != null)
                {
                    hospital.RestrictedDoorIds ??= new HashSet<int>();
                    hospital.RestrictedDoorIds.Add(secretDoor.thingIDNumber);
                }
                PlaceRotatedThing(map, origin + new IntVec3(41, 0, 32), condDef, Rot4.South);
                if (restraintDef != null)
                {
                    PlaceHospitalBed(map, origin + new IntVec3(45, 0, 31), restraintDef, Rot4.South, false, HospitalBedClass.PrivateRoom, HospitalWardType.PsychiatricRehab);
                }
                PlaceSimpleThing(map, origin + new IntVec3(46, 0, 33), lightDef);
            }

            // --- PHASE 5: SANCTUARY / ECUMENICAL CHAPEL & FUNERAL HALL (x: 47..56) ---
            ThingDef pulpitDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_SanctuaryPulpit");
            ThingDef pewDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_ChapelPew");
            ThingDef bierDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_FuneralBier");

            if (origin.x + 56 < map.Size.x)
            {
                // Clear east Phase 5 wing area
                for (int x = 48; x <= 56; x++)
                {
                    for (int z = 0; z <= 26; z++)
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

                // Ecumenical Sanctuary / Chapel Wing (x: 47..56, z: 16..26)
                BuildRoom(map, origin, 47, 16, 56, 26, wallDef, stoneStuff, woodFloor, new IntVec3(47, 0, 21), doorDef);
                PlaceDoorAt(map, origin + new IntVec3(51, 0, 16), doorDef); // Direct door to Funeral Hall
                PlaceRotatedThing(map, origin + new IntVec3(51, 0, 24), pulpitDef, Rot4.South);
                PlaceRotatedThing(map, origin + new IntVec3(49, 0, 21), pewDef, Rot4.North);
                PlaceRotatedThing(map, origin + new IntVec3(53, 0, 21), pewDef, Rot4.North);
                PlaceRotatedThing(map, origin + new IntVec3(49, 0, 19), pewDef, Rot4.North);
                PlaceRotatedThing(map, origin + new IntVec3(53, 0, 19), pewDef, Rot4.North);
                PlaceStuffedArt(map, origin + new IntVec3(48, 0, 25), sculptureDef, marbleStuff);
                PlaceStuffedArt(map, origin + new IntVec3(55, 0, 25), sculptureDef, marbleStuff);
                PlaceSimpleThing(map, origin + new IntVec3(48, 0, 17), lightDef);
                PlaceSimpleThing(map, origin + new IntVec3(55, 0, 17), lightDef);

                // Hospital Funeral Hall & Faction Rental Venue (x: 47..56, z: 0..16)
                BuildRoom(map, origin, 47, 0, 56, 16, wallDef, stoneStuff, sterileFloor, new IntVec3(47, 0, 12), doorDef);
                PlaceDoorAt(map, origin + new IntVec3(51, 0, 0), doorDef); // South entrance for visiting funeral processions
                PlaceRotatedThing(map, origin + new IntVec3(51, 0, 12), bierDef, Rot4.South);
                PlaceRotatedThing(map, origin + new IntVec3(49, 0, 8), pewDef, Rot4.North);
                PlaceRotatedThing(map, origin + new IntVec3(53, 0, 8), pewDef, Rot4.North);
                PlaceRotatedThing(map, origin + new IntVec3(49, 0, 5), pewDef, Rot4.North);
                PlaceRotatedThing(map, origin + new IntVec3(53, 0, 5), pewDef, Rot4.North);
                PlaceSimpleThing(map, origin + new IntVec3(49, 0, 13), candlesDef);
                PlaceSimpleThing(map, origin + new IntVec3(54, 0, 13), candlesDef);
                PlaceStuffedArt(map, origin + new IntVec3(48, 0, 14), sculptureDef, marbleStuff);
                PlaceStuffedArt(map, origin + new IntVec3(55, 0, 14), sculptureDef, marbleStuff);
                PlaceSimpleThing(map, origin + new IntVec3(48, 0, 2), lightDef);
                PlaceSimpleThing(map, origin + new IntVec3(55, 0, 2), lightDef);

                // Powered Crematorium Room (x: 47..56, z: 28..34) for real physical cremation & Funeral Urn delivery
                for (int x = 48; x <= 56; x++)
                {
                    for (int z = 28; z <= 34; z++)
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
                BuildRoom(map, origin, 47, 28, 56, 34, wallDef, stoneStuff, sterileFloor, new IntVec3(51, 0, 28), doorDef);
                ThingDef crematoriumDef = DefDatabase<ThingDef>.GetNamedSilentFail("ElectricCrematorium");
                PlaceRotatedThing(map, origin + new IntVec3(51, 0, 32), crematoriumDef, Rot4.South);
                PlaceSimpleThing(map, origin + new IntVec3(48, 0, 33), lightDef);
            }

            // Full clean electrical grid (hidden conduits along main walls + 4 Vanometric Power Cells = 4,000W)
            BuildHospitalPowerGrid(map, origin, origin.x + 56 < map.Size.x ? 56 : (origin.x + 47 < map.Size.x ? 47 : width), origin.z + 40 < map.Size.z ? 40 : height);

            // Spawn 7 extra skilled colonists (all skills level 20) so the full test hospital has 10 staff ready
            SpawnMaxSkillTestColonists(map, origin + new IntVec3(31, 0, 30), 7, hospital);

            // Enable Phase 5 DLC integration modules for immediate testing
            HospitalMod.Settings.EnableSanctuaryWing = true;
            HospitalMod.Settings.EnableHospitalFunerals = true;
            HospitalMod.Settings.EnableFuneralRentals = true;
            if (ModsConfig.RoyaltyActive)
            {
                HospitalMod.Settings.EnableRoyaltySuites = true;
            }

            // Open hospital 24h & enable modules for immediate testing
            if (hospital != null)
            {
                hospital.openForBusiness = true;
                hospital.AcceptSurgery = true;
                hospital.MassCasualties = true;
                for (int h = 0; h < hospital.openingHours.Count; h++)
                {
                    hospital.openingHours[h] = true;
                }
                hospital.RoomOverlay?.MarkDirty();
            }

            Messages.Message("[Hospital Debug] Built full hospital complex with 10 staff bedrooms, +7 level-20 colonists, Royal Suite, Modular Rooms, Clandestine Room, Sanctuary Chapel, Funeral Hall & Powered Crematorium!",
                new LookTargets(origin + new IntVec3(22, 0, 13), map), MessageTypeDefOf.PositiveEvent, false);
        }

        private static void BuildHospitalPowerGrid(Map map, IntVec3 origin, int maxX, int maxZ)
        {
            ThingDef conduitDef = DefDatabase<ThingDef>.GetNamedSilentFail("HiddenConduit")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("PowerConduit");
            ThingDef powerCellDef = DefDatabase<ThingDef>.GetNamedSilentFail("VanometricPowerCell")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("ChemfuelPoweredGenerator");

            if (conduitDef != null)
            {
                int[] horizRows = { 0, 12, 15, 26, 28, 34, 40 };
                for (int r = 0; r < horizRows.Length; r++)
                {
                    int z = horizRows[r];
                    if (z > maxZ) continue;
                    for (int x = 0; x <= maxX; x++)
                    {
                        PlaceConduitSafe(map, origin + new IntVec3(x, 0, z), conduitDef);
                    }
                }

                int[] vertCols = { 0, 10, 20, 32, 38, 47, 56 };
                for (int c = 0; c < vertCols.Length; c++)
                {
                    int x = vertCols[c];
                    if (x > maxX) continue;
                    for (int z = 0; z <= maxZ; z++)
                    {
                        PlaceConduitSafe(map, origin + new IntVec3(x, 0, z), conduitDef);
                    }
                }
            }

            // Place 4 Vanometric Power Cells (4,000W clean continuous power) connected to the main grid
            if (powerCellDef != null)
            {
                IntVec3[] powerCells =
                {
                    new IntVec3(1, 0, 13),
                    new IntVec3(37, 0, 13),
                    new IntVec3(26, 0, 29),
                    new IntVec3(55, 0, 33)
                };
                for (int i = 0; i < powerCells.Length; i++)
                {
                    IntVec3 cell = origin + powerCells[i];
                    if (cell.InBounds(map) && powerCells[i].x <= maxX && powerCells[i].z <= maxZ)
                    {
                        PlaceSimpleThing(map, cell, powerCellDef);
                        if (conduitDef != null)
                        {
                            PlaceConduitSafe(map, cell, conduitDef);
                            // Connect down/up 1 cell to nearest wall conduit spine
                            PlaceConduitSafe(map, cell + IntVec3.South, conduitDef);
                            PlaceConduitSafe(map, cell + IntVec3.North, conduitDef);
                        }
                    }
                }
            }
        }

        private static void PlaceConduitSafe(Map map, IntVec3 cell, ThingDef conduitDef)
        {
            if (conduitDef == null || !cell.InBounds(map)) return;
            List<Thing> list = cell.GetThingList(map);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].def == conduitDef || list[i].def.EverTransmitsPower) return;
            }
            Thing t = ThingMaker.MakeThing(conduitDef);
            if (t.def.CanHaveFaction) t.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(t, cell, map);
        }

        private static void SpawnMaxSkillTestColonists(Map map, IntVec3 center, int count, HospitalMapComponent hospital)
        {
            if (map == null || count <= 0) return;

            for (int i = 0; i < count; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    PawnKindDefOf.Colonist,
                    Faction.OfPlayer,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    allowDead: false,
                    allowDowned: false,
                    canGeneratePawnRelations: false,
                    mustBeCapableOfViolence: true,
                    allowAddictions: false,
                    fixedBiologicalAge: 28f));

                if (pawn == null) continue;

                // Ensure all 12 skills are maxed at level 20 with full passion and healthy body
                FullHealPawnInternal(pawn);
                if (pawn.skills?.skills != null)
                {
                    for (int s = 0; s < pawn.skills.skills.Count; s++)
                    {
                        SkillRecord rec = pawn.skills.skills[s];
                        if (rec == null || rec.TotallyDisabled) continue;
                        rec.Level = 20;
                        rec.passion = Passion.Major;
                    }
                }
                if (pawn.workSettings != null)
                {
                    pawn.workSettings.EnableAndInitialize();
                }

                IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(center, map, 4);
                GenSpawn.Spawn(pawn, spawnCell, map);
            }

            // Auto-assign balanced 24h staff roles across all colonists if Staff Schedule is active
            if (hospital?.StaffSchedule != null)
            {
                HospitalStaffRole[] roles =
                {
                    HospitalStaffRole.Doctor,
                    HospitalStaffRole.Nurse,
                    HospitalStaffRole.Receptionist,
                    HospitalStaffRole.Janitor,
                    HospitalStaffRole.Security
                };
                int idx = 0;
                foreach (Pawn c in map.mapPawns.FreeColonistsSpawned)
                {
                    if (c == null || c.Dead) continue;
                    HospitalStaffRole role = roles[idx % roles.Length];
                    hospital.StaffSchedule.FillRange(c, 0, 24, role);
                    idx++;
                }
            }
        }

        private static void PlaceColonistBed(Map map, IntVec3 cell, ThingDef bedDef, Rot4 rot)
        {
            if (bedDef == null || !cell.InBounds(map)) return;
            ThingDef stuff = bedDef.MadeFromStuff ? ThingDefOf.WoodLog : null;
            Building_Bed bed = ThingMaker.MakeThing(bedDef, stuff) as Building_Bed;
            if (bed == null) return;
            bed.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(bed, cell, map, rot);
            bed.Medical = false;
            CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
            if (comp != null)
            {
                comp.Hospital = false;
                comp.Surgery = false;
                comp.Garrison = false;
            }
        }

        private static void PlaceDoorAt(Map map, IntVec3 cell, ThingDef doorDef)
        {
            if (doorDef == null || !cell.InBounds(map)) return;
            Thing existing = cell.GetEdifice(map);
            if (existing != null) existing.Destroy();
            Thing door = ThingMaker.MakeThing(doorDef, ThingDefOf.WoodLog);
            door.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(door, cell, map);
        }

        private static void PlaceRotatedThing(Map map, IntVec3 cell, ThingDef def, Rot4 rot)
        {
            if (def == null || !cell.InBounds(map)) return;
            ThingDef stuff = def.MadeFromStuff ? ThingDefOf.Steel : null;
            Thing t = ThingMaker.MakeThing(def, stuff);
            if (t.def.CanHaveFaction) t.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(t, cell, map, rot);
        }

        private static void PlaceStuffedRotatedThing(Map map, IntVec3 cell, ThingDef def, ThingDef stuff, Rot4 rot)
        {
            if (def == null || !cell.InBounds(map)) return;
            Thing t = ThingMaker.MakeThing(def, def.MadeFromStuff ? stuff : null);
            if (t.def.CanHaveFaction) t.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(t, cell, map, rot);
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

        [DebugAction(Category, "Phase 2: Auto-assign 24h staff roles", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AutoAssignStaffRolesDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital?.StaffSchedule == null) return;

            HospitalMod.Settings.EnableStaffSchedule = true;
            HospitalMod.Settings.EnablePanoramicVisuals = true;
            HospitalMod.Settings.ShowStaffBadges = true;

            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            HospitalStaffRole[] roles =
            {
                HospitalStaffRole.Doctor,
                HospitalStaffRole.Nurse,
                HospitalStaffRole.Receptionist,
                HospitalStaffRole.Janitor,
                HospitalStaffRole.Security
            };
            for (int i = 0; i < colonists.Count; i++)
            {
                HospitalStaffRole r = roles[i % roles.Length];
                hospital.StaffSchedule.FillRange(colonists[i], 0, 24, r);
            }
            Messages.Message($"[Hospital Debug] Assigned 24h staff roles across {colonists.Count} colonist(s).", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Phase 2: Cycle vending states (Empty/CashFull)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void CycleVendingStatesDebug()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            ThingDef vmDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_VendingMachine");
            if (vmDef == null) return;
            List<Building> list = map.listerBuildings.AllBuildingsColonistOfDef(vmDef);
            if (list == null || list.Count == 0)
            {
                Messages.Message("[Hospital Debug] No Vending Machine found on map.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            int updated = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is Building_HospitalVendingMachine vm)) continue;
                if (!vm.IsEmpty && !vm.IsCashboxFull)
                {
                    vm.ClearAllStock();
                    vm.CashboxSilver = 100;
                }
                else if (vm.IsEmpty && !vm.IsCashboxFull)
                {
                    vm.AddRealItems(DefDatabase<ThingDef>.GetNamedSilentFail("Chocolate") ?? ThingDefOf.MealSimple, 10);
                    vm.CashboxSilver = 320;
                }
                else if (!vm.IsEmpty && vm.IsCashboxFull)
                {
                    vm.ClearAllStock();
                    vm.CashboxSilver = 350;
                }
                else
                {
                    vm.AddRealItems(DefDatabase<ThingDef>.GetNamedSilentFail("MealSimple") ?? ThingDefOf.MealSimple, 10);
                    vm.AddRealItems(DefDatabase<ThingDef>.GetNamedSilentFail("Chocolate") ?? ThingDefOf.MealSimple, 10);
                    vm.CashboxSilver = 0;
                }
                map.mapDrawer.MapMeshDirty(vm.Position, MapMeshFlagDefOf.Things);
                updated++;
            }
            Messages.Message($"[Hospital Debug] Cycled state on {updated} vending machine(s) (Stock/Cashbox).", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Phase 2: Trigger waiting room vomit", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerWaitingRoomVomitDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients == null) return;
            foreach (var pair in hospital.Patients)
            {
                Pawn p = pair.Key;
                if (p == null || pair.Value == null || pair.Value.Dismissed || p.Dead || !p.Spawned) continue;
                WaitingRoomUtility.TriggerWaitingRoomVomit(p, map);
                Messages.Message($"[Hospital Debug] Triggered waiting-room vomit on {p.LabelShortCap}.", p, MessageTypeDefOf.NeutralEvent, false);
                return;
            }
            Messages.Message("[Hospital Debug] No active patient found.", MessageTypeDefOf.RejectInput, false);
        }

        [DebugAction(Category, "Phase 2: Show Beauty & VIP Attractiveness", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ShowBeautyAndVipDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            HospitalBeautyUtility.SampleHospitalBeauty(map, hospital, out hospital.CachedHospitalBeauty, out hospital.CachedCorridorBeauty);
            VipAttractivenessBreakdown vip = HospitalBeautyUtility.ComputeVipAttractiveness(map, hospital);
            Messages.Message(
                $"[Hospital Debug] VIP Attractiveness: {vip.TotalChance:0%} (HasSuite={vip.HasVipSuite}, Base={vip.BaseChance:0%}, Prestige=+{vip.PrestigeBonus:0%}, Luxury=+{vip.SuiteLuxuryBonus:0%}, Beauty={vip.BeautyBonus:+0%;-0%;0%}, Security=+{vip.SecurityBonus:0%}) | RoomsBeauty={vip.HospitalBeautyAverage:0.0}, CorridorsBeauty={vip.CorridorBeautyAverage:0.0}",
                MessageTypeDefOf.NeutralEvent,
                false);
        }

        [DebugAction(Category, "Phase 3: Spawn Patient + Companion (Standard)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnPatientWithCompanionDebug()
        {
            SpawnPatientAndCompanionInternal(isVip: false);
        }

        [DebugAction(Category, "Phase 3: Spawn VIP Patient + Companion", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnVipPatientWithCompanionDebug()
        {
            SpawnPatientAndCompanionInternal(isVip: true);
        }

        private static void SpawnPatientAndCompanionInternal(bool isVip)
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (map == null || hospital == null) return;

            HospitalMod.Settings.EnableCompanions = true;
            SpawnSpecialPatientDebug(isVip: isVip, isRehab: false);

            Pawn latest = null;
            PatientData latestData = null;
            int latestTick = -1;
            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && pair.Value != null && !pair.Value.Dismissed && pair.Value.ArrivedAtTick >= latestTick)
                {
                    latestTick = pair.Value.ArrivedAtTick;
                    latest = pair.Key;
                    latestData = pair.Value;
                }
            }
            if (latest != null && latestData != null)
            {
                Pawn comp = CompanionUtility.TrySpawnCompanionFor(map, hospital, latest, latestData, forceSpawn: true);
                if (comp != null)
                {
                    Messages.Message($"[Hospital Debug] Spawned companion {comp.LabelShortCap} for {latest.LabelShortCap} (VIP={isVip}).", comp, MessageTypeDefOf.PositiveEvent, false);
                }
            }
        }

        [DebugAction(Category, "Phase 3: Spawn Detox/Psychiatric patient (Restraint)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnDetoxRestraintPatientDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (map == null || hospital == null) return;

            HospitalMod.Settings.EnablePsychiatricContainment = true;
            SpawnSpecialPatientDebug(isVip: false, isRehab: true);

            Pawn latest = null;
            PatientData latestData = null;
            int latestTick = -1;
            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && pair.Value != null && !pair.Value.Dismissed && pair.Value.Type == PatientType.Rehab && pair.Value.ArrivedAtTick >= latestTick)
                {
                    latestTick = pair.Value.ArrivedAtTick;
                    latest = pair.Key;
                    latestData = pair.Value;
                }
            }
            if (latest != null && latestData != null)
            {
                latestData.NeedsRestraintBed = true;
                Building_HospitalRestraintBed bed = PsychiatricContainmentUtility.FindFreeRestraintBed(map, latest);
                if (bed != null)
                {
                    PsychiatricContainmentUtility.RestrainPawnInBed(latest, bed);
                    Messages.Message($"[Hospital Debug] Placed detox patient {latest.LabelShortCap} in Restraint Bed.", latest, MessageTypeDefOf.PositiveEvent, false);
                }
                else
                {
                    PsychiatricContainmentUtility.TriggerPsychiatricOutburst(latest, latestData, escapedFromRestraints: false);
                    Messages.Message($"[Hospital Debug] No free Restraint Bed — triggered outburst on {latest.LabelShortCap}.", latest, MessageTypeDefOf.NeutralEvent, false);
                }
            }
        }

        [DebugAction(Category, "Phase 3: Wear straps / Trigger Outburst", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerPsychiatricOutburstDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (map == null || hospital == null) return;

            HospitalMod.Settings.EnablePsychiatricContainment = true;
            ThingDef bedDef = PsychiatricContainmentUtility.RestraintBedDef;
            if (bedDef != null)
            {
                List<Building> beds = map.listerBuildings.AllBuildingsColonistOfDef(bedDef);
                if (beds != null)
                {
                    for (int i = 0; i < beds.Count; i++)
                    {
                        if (beds[i] is Building_HospitalRestraintBed bed && bed.RestrainedPawn != null && !bed.RestrainedPawn.Dead)
                        {
                            bed.RestraintIntegrity = 0.25f;
                            PsychiatricContainmentUtility.ReleaseFromRestraints(bed, bed.RestrainedPawn, escaped: true);
                            Messages.Message("[Hospital Debug] Triggered restraint escape outburst.", bed, MessageTypeDefOf.ThreatSmall, false);
                            return;
                        }
                    }
                }
            }

            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && pair.Value != null && !pair.Value.Dismissed && !pair.Key.Dead && !pair.Key.Downed && pair.Key.Spawned)
                {
                    PsychiatricContainmentUtility.TriggerPsychiatricOutburst(pair.Key, pair.Value, escapedFromRestraints: false);
                    return;
                }
            }
            Messages.Message("[Hospital Debug] No active patient found for outburst.", MessageTypeDefOf.RejectInput, false);
        }

        [DebugAction(Category, "Phase 3: Spawn Pharmacy supplies & Phase 3 items", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnPhase3SuppliesDebug()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            HospitalMod.Settings.EnableWheelchairs = true;
            HospitalMod.Settings.EnableCompanions = true;
            HospitalMod.Settings.EnablePsychiatricContainment = true;
            HospitalMod.Settings.EnableHospitalPharmacy = true;

            IntVec3 center = DropCellFinder.TradeDropSpot(map);
            SpawnSupplyStack(map, center, DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_CalmingShot"), 6);
            SpawnSupplyStack(map, center, DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_EnrichedBloodBag"), 6);
            SpawnSupplyStack(map, center, DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_ImmunitySerum"), 6);
            SpawnSupplyStack(map, center, DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_SurgicalKit"), 4);
            Messages.Message("[Hospital Debug] Spawned Phase 3 Pharmacy supplies and enabled all Phase 3 modules.", new TargetInfo(center, map), MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction(Category, "Phase 3: Test Wheelchair Transfer now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TestWheelchairTransferDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (map == null || hospital == null) return;

            HospitalMod.Settings.EnableWheelchairs = true;
            ThingDef wcDef = WheelchairUtility.WheelchairDef;
            List<Building> chairs = wcDef != null ? map.listerBuildings.AllBuildingsColonistOfDef(wcDef) : null;
            if (chairs == null || chairs.Count == 0)
            {
                Messages.Message("[Hospital Debug] Build a Hospital Wheelchair on a floored tile first.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Building_HospitalWheelchair chair = chairs[0] as Building_HospitalWheelchair;
            if (chair == null) return;

            Pawn target = null;
            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && pair.Value != null && !pair.Value.Dismissed && !pair.Key.Dead && pair.Key.Spawned)
                {
                    target = pair.Key;
                    pair.Value.LastWheelchairTransferTick = -99999;
                    break;
                }
            }
            if (target == null)
            {
                Messages.Message("[Hospital Debug] No active patient found on map.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            IntVec3 spot = CellFinder.RandomClosewalkCellNear(chair.Position, map, 3);
            if (spot.IsValid)
            {
                if (hospital.GetPatientData(target, out PatientData pData) && pData != null)
                {
                    pData.CheckedInAtReception = true;
                    pData.LastWheelchairTransferTick = -99999;
                }
                target.Position = spot;
                target.Notify_Teleported(endCurrentJob: true, resetTweenedPos: false);
                Hediff anesthetic = target.health?.AddHediff(HediffDefOf.Anesthetic);
                if (anesthetic != null) anesthetic.Severity = 0.45f;

                // Immediately dispatch an available colonist (preferring Nurse/Doctor) to push the wheelchair
                JobDef wcJobDef = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_WheelchairTransfer");
                Pawn chosen = null;
                List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn c = colonists[i];
                    if (c == null || c.Dead || c.Downed || c.InMentalState) continue;
                    if (c.WorkTagIsDisabled(WorkTags.Caring)) continue;
                    chosen = c;
                    HospitalStaffRole r = hospital.StaffSchedule != null ? hospital.StaffSchedule.GetCurrentRole(c, map) : HospitalStaffRole.None;
                    if (r == HospitalStaffRole.Nurse || r == HospitalStaffRole.Doctor) break;
                }

                if (chosen != null && wcJobDef != null)
                {
                    Building_Bed destBed = WheelchairUtility.FindHospitalBedForWheelchair(target, chosen);
                    if (destBed != null)
                    {
                        Verse.AI.Job job = JobMaker.MakeJob(wcJobDef, target, destBed, chair);
                        job.count = 1;
                        chosen.jobs?.TryTakeOrderedJob(job);
                        Messages.Message($"[Hospital Debug] Dispatched {chosen.LabelShortCap} to wheel {target.LabelShortCap} to bed!", target, MessageTypeDefOf.PositiveEvent, false);
                        return;
                    }
                }
                Messages.Message($"[Hospital Debug] Placed slow/downed {target.LabelShortCap} near Wheelchair (ensure a free hospital bed exists).", target, MessageTypeDefOf.NeutralEvent, false);
            }
        }

        // --- Phase 4 Debug Actions ---

        [DebugAction("Hospital", "Spawn Physical Sanitary Inspector", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnPhysicalInspector()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            HospitalMod.Settings.EnablePhysicalInspector = true;
            if (hospital.ActiveInspection != null) hospital.ActiveInspection.Phase = InspectionPhase.None;
            bool ok = HospitalInspectorUtility.TrySpawnPhysicalInspector(map, hospital);
            Messages.Message(ok ? "[Hospital Debug] Spawned Physical Sanitary Inspector!" : "[Hospital Debug] Could not spawn inspector (no friendly faction).", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction("Hospital", "Raise Inspector Suspicion (+40%)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void RaiseInspectorSuspicion()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.ActiveInspection == null || !hospital.ActiveInspection.IsActive)
            {
                Messages.Message("[Hospital Debug] No active physical inspector on map.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            hospital.ActiveInspection.Suspicion = UnityEngine.Mathf.Clamp01(hospital.ActiveInspection.Suspicion + 0.40f);
            Messages.Message($"[Hospital Debug] Inspector suspicion is now {UnityEngine.Mathf.RoundToInt(hospital.ActiveInspection.Suspicion * 100f)}%.", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction("Hospital", "Publish Medical Gazette Issue (Open)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void PublishGazetteIssueDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            HospitalMod.Settings.EnableMedicalGazette = true;
            hospital.Gazette.PeriodCured = UnityEngine.Mathf.Max(4, hospital.Gazette.PeriodCured);
            hospital.Gazette.PublishIssue(map, hospital, openImmediately: false);
        }

        [DebugAction("Hospital", "Publish Scandal Gazette Issue (Open)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void PublishScandalGazetteDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            HospitalMod.Settings.EnableMedicalGazette = true;
            hospital.Gazette.PublishIssue(map, hospital, openImmediately: false, forceScandal: true);
        }

        [DebugAction("Hospital", "Enroll Friendly Faction in Executive Insurance", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void EnrollInsuranceDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            HospitalMod.Settings.EnableHealthInsurance = true;
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (!f.IsPlayer && !f.defeated && !f.HostileTo(Faction.OfPlayer) && !f.Hidden && f.def.humanlikeFaction && hospital.Insurance.GetPlanFor(f) == null)
                {
                    if (hospital.Insurance.TryEnrollFaction(f, InsuranceTier.Executive, map, hospital))
                    {
                        return;
                    }
                }
            }
            Messages.Message("[Hospital Debug] No eligible un-enrolled friendly faction found.", MessageTypeDefOf.RejectInput, false);
        }

        [DebugAction("Hospital", "Complete Clandestine Conditioning on Patient", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void CompleteConditioningDebug()
        {
            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            if (hospital?.Patients == null) return;
            HospitalMod.Settings.EnableAlignmentExclusives = true;
            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && pair.Value != null && !pair.Value.Dismissed && !pair.Key.Dead)
                {
                    pair.Value.ConditioningProgress = 1f;
                    pair.Value.IsConditioned = true;
                    if (pair.Key.guest != null) pair.Key.guest.Recruitable = true;
                    Messages.Message($"[Hospital Debug] {pair.Key.LabelShortCap} is now Conditioned and ready for the Orbital Slave Ship!", pair.Key, MessageTypeDefOf.PositiveEvent, false);
                    return;
                }
            }
            Messages.Message("[Hospital Debug] No active patient found.", MessageTypeDefOf.RejectInput, false);
        }

        [DebugAction("Hospital", "Open Black-Market Orbital Slave Ship", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void OpenSlaveShipDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            HospitalMod.Settings.EnableAlignmentExclusives = true;
            Find.WindowStack.Add(new MainTab.Dialog_OrbitalSlaveShip(map, hospital));
        }

        [DebugAction("Hospital", "Deliver Altruistic Donation / Spa Wellness Income", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DeliverAlignmentExclusivesDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            HospitalMod.Settings.EnableAlignmentExclusives = true;
            HospitalAlignmentExclusives.DeliverAltruisticDonation(map, hospital, 2);
            HospitalAlignmentExclusives.DeliverSpaWellnessIncome(map, hospital, 320);
        }

        // --- Phase 5 Debug Actions (Royalty Suites, Sanctuary Wing, Hospital Funerals & Faction Funeral Rentals) ---

        [DebugAction("Hospital", "Spawn Royal Patient (High Title)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnRoyalHighTitleDebug()
        {
            SpawnRoyalPatientDebugInternal(highTitle: true);
        }

        [DebugAction("Hospital", "Spawn Royal Patient (Low Title)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnRoyalLowTitleDebug()
        {
            SpawnRoyalPatientDebugInternal(highTitle: false);
        }

        private static void SpawnRoyalPatientDebugInternal(bool highTitle)
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (map == null || hospital == null) return;

            if (!ModsConfig.RoyaltyActive)
            {
                Messages.Message("[Hospital Debug] Royalty DLC is not active.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            HospitalMod.Settings.EnableRoomTiersAndWards = true;
            HospitalMod.Settings.EnableRoyaltySuites = true;

            Faction empire = HospitalRoyaltyUtility.FindEmpireOrRoyalFaction();
            if (empire == null)
            {
                Messages.Message("[Hospital Debug] No friendly/neutral Empire or Royal faction found.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn pawn = IncidentHelper.GeneratePawn(empire);
            if (pawn == null) return;

            IncidentHelper.SetUpNewPatient(pawn);
            PatientData data = new PatientData(GenDate.TicksGame, pawn.MarketValue, pawn.needs?.mood?.curLevelInt ?? 0.5f, PatientType.Wounds);
            HospitalRoyaltyUtility.TryAssignRoyalPatient(pawn, data, map, hospital, forceHighTitle: highTitle, forceLowTitle: !highTitle);

            IntVec3 loc = DropCellFinder.TryFindSafeLandingSpotCloseToColony(map, IntVec2.Two);
            GenSpawn.Spawn(pawn, loc, map);
            PatientUtility.DamagePawn(pawn, data, hospital);
            hospital.PatientArrived(pawn, data);
            pawn.foodRestriction = new Pawn_FoodRestrictionTracker(pawn)
            {
                CurrentFoodPolicy = hospital.PatientFoodPolicy
            };
            Verse.AI.Group.LordMaker.MakeNewLord(empire, new LordJob_VisitColonyAsPatient(empire), map, new List<Pawn> { pawn });

            string titleLabel = HospitalRoyaltyUtility.GetRoyalTitleLabel(pawn, data);
            Messages.Message($"[Hospital Debug] Spawned Royal patient: {titleLabel} {pawn.LabelShortCap}.", pawn, MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction("Hospital", "Trigger Royal Reward Choice Letter", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerRoyalRewardLetterDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (map == null || hospital == null) return;

            if (!ModsConfig.RoyaltyActive)
            {
                Messages.Message("[Hospital Debug] Royalty DLC is not active.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            HospitalMod.Settings.EnableRoomTiersAndWards = true;
            HospitalMod.Settings.EnableRoyaltySuites = true;
            HospitalMod.Settings.RoyalOfferFavorChoiceLetter = true;

            Pawn royalPatient = null;
            PatientData royalData = null;
            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && pair.Value != null && !pair.Value.Dismissed && pair.Value.IsRoyal)
                {
                    royalPatient = pair.Key;
                    royalData = pair.Value;
                    break;
                }
            }

            if (royalPatient == null)
            {
                Faction empire = HospitalRoyaltyUtility.FindEmpireOrRoyalFaction();
                if (empire == null) return;
                royalPatient = IncidentHelper.GeneratePawn(empire);
                royalData = new PatientData(GenDate.TicksGame, royalPatient.MarketValue, 0.7f, PatientType.Wounds);
                HospitalRoyaltyUtility.TryAssignRoyalPatient(royalPatient, royalData, map, hospital, forceHighTitle: true);
            }

            bool sent = HospitalRoyaltyUtility.TrySendRoyalRewardLetter(map, hospital, royalPatient, royalData, 850f, 0.92f);
            Messages.Message(sent
                ? "[Hospital Debug] Sent Royal Reward choice letter."
                : "[Hospital Debug] Could not send Royal Reward letter (check Empire faction).", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction("Hospital", "Trigger Hospital Funeral Offer (Active Patient / Mock)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerHospitalFuneralOfferDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (map == null || hospital == null) return;

            HospitalMod.Settings.EnableHospitalFunerals = true;
            if (HospitalFuneralUtility.FindBestFuneralBier(map) == null)
            {
                Messages.Message("[Hospital Debug] Build a Hospital Funeral Bier first (Architect -> Hospital) to test funerals.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn target = null;
            PatientData targetData = null;
            foreach (var pair in hospital.Patients)
            {
                if (pair.Key != null && !pair.Key.Dead && pair.Value != null && !pair.Value.Dismissed)
                {
                    target = pair.Key;
                    targetData = pair.Value;
                    break;
                }
            }

            if (target == null)
            {
                Faction fac = Find.FactionManager.RandomNonHostileFaction(allowHidden: false, allowDefeated: false, allowNonHumanlike: false);
                if (fac == null) return;
                target = IncidentHelper.GeneratePawn(fac);
                targetData = new PatientData(GenDate.TicksGame, target.MarketValue, 0.5f, PatientType.Wounds);
            }

            bool offered = HospitalFuneralUtility.TryOfferPatientFuneral(map, hospital, target, targetData);
            Messages.Message(offered
                ? $"[Hospital Debug] Triggered Hospital Funeral offer for {target.LabelShortCap}."
                : "[Hospital Debug] Could not trigger funeral offer.", MessageTypeDefOf.PositiveEvent, false);
        }

        [DebugAction("Hospital", "Trigger Faction Funeral Rental Offer", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerFuneralRentalOfferDebug()
        {
            Map map = Find.CurrentMap;
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (map == null || hospital == null) return;

            HospitalMod.Settings.EnableFuneralRentals = true;
            bool sent = hospital.Funerals != null && hospital.Funerals.TrySendRentalOffer(map, hospital, force: true);
            Messages.Message(sent
                ? "[Hospital Debug] Triggered Faction Funeral Rental offer letter."
                : "[Hospital Debug] Build a Hospital Funeral Bier first (and ensure no procession is already active).", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction("Hospital", "Evaluate Sanctuary & Funeral Rooms", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void EvaluateSanctuaryAndFuneralRoomsDebug()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            HospitalMod.Settings.EnableSanctuaryWing = true;
            HospitalMod.Settings.EnableHospitalFunerals = true;
            HospitalMod.Settings.EnableFuneralRentals = true;

            var sanctuaries = HospitalSanctuaryUtility.ScanSanctuaryRooms(map);
            var funerals = HospitalFuneralUtility.ScanFuneralRooms(map);
            bool hasRoyal = HospitalRoyaltyUtility.HasAnyRoyalSuiteBed(map);
            bool hasSec = HospitalRoyaltyUtility.HasSecurityCoverage(map);

            Messages.Message(
                $"[Hospital Debug] Sanctuaries: {sanctuaries.Count} | Funeral Halls: {funerals.Count} | Royal Suite Beds: {hasRoyal} | Security Coverage: {hasSec}",
                MessageTypeDefOf.NeutralEvent, false);
        }
    }
}
