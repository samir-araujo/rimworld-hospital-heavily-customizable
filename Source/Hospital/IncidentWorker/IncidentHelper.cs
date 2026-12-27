using System.Collections.Generic;
using System.Linq;
using Hospital.Utilities;
using RimWorld;
using Verse;

namespace Hospital;

public static class IncidentHelper
{
    public static Pawn GeneratePawn(Faction faction)
    {
        Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(faction.RandomPawnKind(), faction,
            PawnGenerationContext.NonPlayer, -1, forceGenerateNewPawn: true, allowDead: false, allowDowned: false,
            canGeneratePawnRelations: true, false, 1f,
            forceAddFreeWarmLayerIfNeeded: false, allowGay: true, allowPregnant: true, allowFood: true,
            allowAddictions: true, inhabitant: false, certainlyBeenInCryptosleep: false,
            forceRedressWorldPawnIfFormerColonist: false, worldPawnFactionDoesntMatter: false, 0f, 0f, null, 1f,
            null, null, null, null, null, null, null, null, null, null, null, null));
        return p;
    }
    
    public static IEnumerable<Pawn> GetKnownPawns(IncidentParms parms)
    {
        return Find.WorldPawns.AllPawnsAlive.Where(pawn => ValidPatient(pawn, parms.faction));
    }

    private static bool ValidPatient(Pawn pawn, Faction faction)
    {
        var validGuest = !pawn.Discarded && !pawn.Dead && !pawn.Spawned && !pawn.NonHumanlikeOrWildMan() && !pawn.Downed && pawn.Faction == faction;
        if (!validGuest) return false;
        // Leader only comes when relations are good
        if (faction.leader == pawn && faction.PlayerGoodwill < 80) return false;
        if (pawn.kindDef == PawnKindDefOf.Empire_Royal_Bestower) return false;
        if (QuestUtility.IsReservedByQuestOrQuestBeingGenerated(pawn)) return false;
        if (pawn.IsPatient(out _, true)) return false;
        return true;
    }        

    public static bool CanSpawnPatient(Map map)
    {
        var hospital = map.GetComponent<HospitalMapComponent>();
        if (!hospital.IsOpen())
        {
            if (HospitalMod.Settings.EnableDebugLogging) Log.Message("[Hospital] CanSpawnPatient=False: hospital is closed (openForBusiness=false or outside openingHours).");
            return false;
        }
        if (hospital.IsFull())
        {
            if (HospitalMod.Settings.EnableDebugLogging) Log.Message($"[Hospital] CanSpawnPatient=False: hospital is full (freeSlots={hospital.FreePatientSlots()}, active={hospital.ActivePatientCount()}, maxCapacity={hospital.MaxPatientCapacity()}, beds={hospital.BedCount()}).");
            return false;
        }
        if (map.GameConditionManager.ConditionIsActive(GameConditionDefOf.ToxicFallout) && !hospital.AcceptDanger)
        {
            if (HospitalMod.Settings.EnableDebugLogging) Log.Message("[Hospital] CanSpawnPatient=False: ToxicFallout active and AcceptDanger=false.");
            return false;
        }
        if (map.GameConditionManager.ConditionIsActive(GameConditionDefOf.VolcanicWinter) && !hospital.AcceptDanger)
        {
            if (HospitalMod.Settings.EnableDebugLogging) Log.Message("[Hospital] CanSpawnPatient=False: VolcanicWinter active and AcceptDanger=false.");
            return false;
        }
        IntVec3 cell;
        bool hasEntry = TryFindEntryCell(map, out cell);
        if (!hasEntry && HospitalMod.Settings.EnableDebugLogging)
        {
            Log.Message("[Hospital] CanSpawnPatient=False: could not find reachable non-fogged map edge entry cell.");
        }
        return hasEntry;
    }
            
    private static bool TryFindEntryCell(Map map, out IntVec3 cell)
    {
        return CellFinder.TryFindRandomEdgeCellWith(
            (IntVec3 c) => map.reachability.CanReachColony(c) && !c.Fogged(map), map,
            CellFinder.EdgeRoadChance_Neutral, out cell);
    }

    public static void SetUpNewPatient(Pawn pawn)
    {
        pawn.guest.SetGuestStatus(Faction.OfPlayer); // mark as guest otherwise the pawn just wanders off again
        pawn.playerSettings.selfTend = false; // otherwise they will start self tending :p
        if (HospitalMod.Settings.PreventPatientsFromJoining && pawn.mindState != null)
        {
            pawn.mindState.WillJoinColonyIfRescued = false;
        }

        pawn.equipment.DestroyAllEquipment(); // avoid exploits
        pawn.inventory.DestroyAll();
    }

    public static IntVec3 ResolveArrivalLandingCell(Map map, HospitalMapComponent hospital)
    {
        // When all hospital beds are currently occupied (e.g. Chaos Mode overbooking queue),
        // prefer landing at/right outside the HospitalWaitingSpot if one exists.
        if (hospital != null && hospital.FreeMedicalBeds() <= 0)
        {
            ThingDef waitingDef = DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
            if (waitingDef != null)
            {
                Building waitingSpot = map.listerBuildings.AllBuildingsColonistOfDef(waitingDef).RandomElementWithFallback();
                if (waitingSpot != null)
                {
                    if (!waitingSpot.Position.Roofed(map))
                    {
                        return waitingSpot.Position;
                    }
                    // Waiting room is roofed: land just outside the nearest unroofed standable cell so pods don't punch through the roof
                    if (CellFinder.TryFindRandomCellNear(waitingSpot.Position, map, 12,
                        c => c.InBounds(map) && c.Standable(map) && !c.Roofed(map) && !c.Fogged(map)
                            && map.reachability.CanReach(c, waitingSpot.Position, Verse.AI.PathEndMode.OnCell, TraverseParms.For(TraverseMode.PassDoors)),
                        out IntVec3 nearDoor))
                    {
                        return nearDoor;
                    }
                }
            }
        }

        ThingDef landingDef = DefDatabase<ThingDef>.GetNamedSilentFail("PatientLandingSpot");
        Building spot = landingDef != null
            ? map.listerBuildings.AllBuildingsColonistOfDef(landingDef).RandomElementWithFallback()
            : null;
        if (spot != null)
        {
            return spot.Position;
        }
        return DropCellFinder.TryFindSafeLandingSpotCloseToColony(map, IntVec2.Two);
    }
}