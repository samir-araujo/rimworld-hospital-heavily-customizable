using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Hospital
{
    public static class AlliedGarrisonUtility
    {
        public const int MaxGarrisonGuards = 6;

        public static bool CanRequestGarrison(Map map, HospitalMapComponent hospital, out string failReason)
        {
            failReason = null;
            if (!AlliedDefenseUtility.IsEnabled || map == null || hospital == null)
            {
                failReason = "HospitalGarrisonDisabled".Translate();
                return false;
            }

            int garrisonBeds = hospital.GarrisonBedCount();
            if (garrisonBeds <= 0)
            {
                failReason = "HospitalGarrisonNeedBeds".Translate();
                return false;
            }

            int current = hospital.ActiveGarrisonCount();
            int cap = Math.Min(MaxGarrisonGuards, garrisonBeds);
            if (current >= cap)
            {
                failReason = "HospitalGarrisonAtCap".Translate(current, cap);
                return false;
            }

            Faction ally = AlliedDefenseUtility.FindBestRespondingAlly(hospital, allowHighGoodwillNeutral: true);
            if (ally == null)
            {
                failReason = "HospitalGarrisonNeedAlly".Translate();
                return false;
            }

            return true;
        }

        public static bool TryRequestGarrison(Map map, HospitalMapComponent hospital, bool forced = false)
        {
            if (map == null || hospital == null) return false;
            if (!forced && !CanRequestGarrison(map, hospital, out string reason))
            {
                Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                return false;
            }

            int garrisonBeds = hospital.GarrisonBedCount();
            int cap = forced ? Math.Max(2, Math.Min(MaxGarrisonGuards, garrisonBeds > 0 ? garrisonBeds : 2)) : Math.Min(MaxGarrisonGuards, garrisonBeds);
            int toSpawn = Math.Max(0, cap - hospital.ActiveGarrisonCount());
            if (toSpawn <= 0) return false;

            Faction ally = hospital.GarrisonFaction;
            if (ally == null || ally.defeated || ally.HostileTo(Faction.OfPlayer))
            {
                ally = AlliedDefenseUtility.FindBestRespondingAlly(hospital, allowHighGoodwillNeutral: true);
            }
            if (ally == null)
            {
                Messages.Message("HospitalGarrisonNeedAlly".Translate(), MessageTypeDefOf.RejectInput, false);
                return false;
            }

            if (!CellFinder.TryFindRandomEdgeCellWith(c => map.reachability.CanReachColony(c) && !c.Fogged(map), map, CellFinder.EdgeRoadChance_Friendly, out IntVec3 spawnEdge))
            {
                spawnEdge = DropCellFinder.TryFindSafeLandingSpotCloseToColony(map, IntVec2.Two);
            }

            // Patrol center: near a garrison bed or hospital landing spot
            IntVec3 patrolCenter = hospital.FindGarrisonPatrolCenter();
            List<Pawn> newGuards = new List<Pawn>(toSpawn);

            for (int i = 0; i < toSpawn; i++)
            {
                PawnKindDef kind = PickGuardKind(ally);
                Pawn guard = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    kind,
                    ally,
                    PawnGenerationContext.NonPlayer,
                    forceGenerateNewPawn: true,
                    allowDead: false,
                    allowDowned: false,
                    canGeneratePawnRelations: false,
                    mustBeCapableOfViolence: true));

                IntVec3 cell = CellFinder.RandomClosewalkCellNear(spawnEdge, map, 4);
                GenSpawn.Spawn(guard, cell, map);
                guard.guest?.SetGuestStatus(Faction.OfPlayer);
                hospital.MarkKnownHospitalPawn(guard);
                newGuards.Add(guard);
                hospital.GarrisonGuards.Add(guard);
            }

            hospital.GarrisonFaction = ally;
            hospital.AlliedDefenseActiveUntilTick = Math.Max(hospital.AlliedDefenseActiveUntilTick, Find.TickManager.TicksGame + 300000);

            LordMaker.MakeNewLord(
                ally,
                new LordJob_DefendPoint(patrolCenter, wanderRadius: 24f, defendRadius: 34f, isCaravanSendable: false, addFleeToil: false),
                map,
                newGuards);

            Find.LetterStack.ReceiveLetter(
                "HospitalGarrisonArrivedTitle".Translate(ally.Name),
                "HospitalGarrisonArrivedText".Translate(newGuards.Count, ally.Name),
                LetterDefOf.PositiveEvent,
                new LookTargets(newGuards));

            return true;
        }

        public static void DismissGarrison(Map map, HospitalMapComponent hospital, string customMessage = null)
        {
            if (map == null || hospital == null || hospital.GarrisonGuards == null || hospital.GarrisonGuards.Count == 0) return;

            List<Pawn> exiting = new List<Pawn>();
            for (int i = hospital.GarrisonGuards.Count - 1; i >= 0; i--)
            {
                Pawn g = hospital.GarrisonGuards[i];
                if (g == null || g.Dead || g.Destroyed || !g.Spawned || g.Map != map) continue;

                Lord oldLord = g.GetLord();
                if (oldLord != null)
                {
                    oldLord.Notify_PawnLost(g, PawnLostCondition.ForcedByPlayerAction);
                }
                g.guest?.SetGuestStatus(null);
                g.ownership?.UnclaimBed();
                exiting.Add(g);
            }

            Faction f = hospital.GarrisonFaction;
            hospital.GarrisonGuards.Clear();
            hospital.GarrisonFaction = null;

            if (exiting.Count > 0 && f != null)
            {
                LordMaker.MakeNewLord(f, new LordJob_ExitMapBest(Verse.AI.LocomotionUrgency.Walk, canDig: false, canDefendSelf: true), map, exiting);
            }

            string msg = string.IsNullOrEmpty(customMessage)
                ? "HospitalGarrisonDismissed".Translate().ToString()
                : customMessage;
            Messages.Message(msg, MessageTypeDefOf.NeutralEvent);
        }

        public static void TickGarrisonMaintenance(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null || hospital.GarrisonGuards == null || hospital.GarrisonGuards.Count == 0) return;

            hospital.GarrisonGuards.RemoveAll(g => g == null || g.Dead || g.Destroyed || g.MapHeld != map);
            if (hospital.GarrisonGuards.Count == 0)
            {
                hospital.GarrisonFaction = null;
                return;
            }

            // Keep AlliedDefenseActiveUntilTick refreshed while garrison is stationed so wounded guards get admitted automatically
            hospital.AlliedDefenseActiveUntilTick = Math.Max(hospital.AlliedDefenseActiveUntilTick, Find.TickManager.TicksGame + 6000);

            // Withdraw garrison if faction became hostile or goodwill dropped below 0
            if (hospital.GarrisonFaction != null
                && (hospital.GarrisonFaction.HostileTo(Faction.OfPlayer) || hospital.GarrisonFaction.PlayerGoodwill < 0))
            {
                DismissGarrison(map, hospital, "HospitalGarrisonWithdrewRelations".Translate(hospital.GarrisonFaction.Name));
            }
        }

        private static PawnKindDef PickGuardKind(Faction faction)
        {
            if (faction?.def?.pawnGroupMakers != null)
            {
                for (int i = 0; i < faction.def.pawnGroupMakers.Count; i++)
                {
                    PawnGroupMaker maker = faction.def.pawnGroupMakers[i];
                    if (maker.kindDef == PawnGroupKindDefOf.Combat && maker.options != null && maker.options.Count > 0)
                    {
                        return maker.options.RandomElementByWeight(o => o.selectionWeight).kind;
                    }
                }
            }
            return faction.RandomPawnKind();
        }
    }
}
