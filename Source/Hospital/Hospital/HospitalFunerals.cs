using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Hospital
{
    public enum FuneralBodyDisposition
    {
        ReturnToFaction = 0,
        CremateAtHospital = 1,
        KeepForLocalBurial = 2
    }

    public struct FuneralRoomSummary
    {
        public Room Room;
        public Building Bier;
        public float Beauty;
        public float Impressiveness;
        public bool HasChapelPews;
    }

    public static class HospitalFuneralUtility
    {
        public static bool IsFuneralsEnabled => HospitalMod.Settings.EnableHospitalFunerals;
        public static bool IsRentalsEnabled => HospitalMod.Settings.EnableFuneralRentals;

        public static List<FuneralRoomSummary> ScanFuneralRooms(Map map)
        {
            List<FuneralRoomSummary> results = new List<FuneralRoomSummary>();
            if (map == null || (!IsFuneralsEnabled && !IsRentalsEnabled)) return results;

            HashSet<Room> seen = new HashSet<Room>();
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || !b.Spawned || b.IsBurning() || b.def.defName != "Hospital_FuneralBier") continue;
                Room room = b.GetRoom();
                if (room == null || room.PsychologicallyOutdoors) continue;
                if (!seen.Add(room)) continue;

                bool hasPews = false;
                List<Thing> things = room.ContainedAndAdjacentThings;
                for (int j = 0; j < things.Count; j++)
                {
                    Thing t = things[j];
                    if (t != null && t.Spawned && t.GetRoom() == room
                        && (t.def.defName == "Hospital_ChapelPew" || t.def.defName == "Hospital_SanctuaryPulpit"))
                    {
                        hasPews = true;
                        break;
                    }
                }

                results.Add(new FuneralRoomSummary
                {
                    Room = room,
                    Bier = b,
                    Beauty = room.GetStat(RoomStatDefOf.Beauty),
                    Impressiveness = room.GetStat(RoomStatDefOf.Impressiveness),
                    HasChapelPews = hasPews
                });
            }
            return results;
        }

        public static Building FindBestFuneralBier(Map map)
        {
            List<FuneralRoomSummary> rooms = ScanFuneralRooms(map);
            if (rooms.Count == 0) return null;
            FuneralRoomSummary best = rooms[0];
            for (int i = 1; i < rooms.Count; i++)
            {
                if (rooms[i].Impressiveness > best.Impressiveness)
                {
                    best = rooms[i];
                }
            }
            return best.Bier;
        }

        public static void DescribeIdeoFuneralPrecept(Pawn pawn, Faction faction, out string ideoName, out string preceptSummary)
        {
            if (!ModsConfig.IdeologyActive)
            {
                ideoName = "HospitalFuneralTraditionalIdeo".Translate();
                preceptSummary = "HospitalFuneralTraditionalRite".Translate();
                return;
            }

            Ideo ideo = pawn?.Ideo ?? faction?.ideos?.PrimaryIdeo;
            if (ideo == null)
            {
                ideoName = "HospitalFuneralTraditionalIdeo".Translate();
                preceptSummary = "HospitalFuneralTraditionalRite".Translate();
                return;
            }

            ideoName = ideo.name;
            List<Precept> precepts = ideo.PreceptsListForReading;
            for (int i = 0; i < precepts.Count; i++)
            {
                Precept p = precepts[i];
                if (p?.def == null) continue;
                string dn = p.def.defName ?? "";
                if (dn.IndexOf("Funeral", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (dn.IndexOf("NoCorpse", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        preceptSummary = "HospitalFuneralRite_Memorial".Translate(p.LabelCap);
                        return;
                    }
                    preceptSummary = "HospitalFuneralRite_Formal".Translate(p.LabelCap);
                    return;
                }
                if (dn.IndexOf("Cannibal", System.StringComparison.OrdinalIgnoreCase) >= 0 && dn.IndexOf("Preferred", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    preceptSummary = "HospitalFuneralRite_Exotic".Translate(p.LabelCap);
                    return;
                }
            }

            preceptSummary = "HospitalFuneralRite_GeneralIdeo".Translate(ideo.name);
        }

        public static bool TryOfferPatientFuneral(Map map, HospitalMapComponent hospital, Pawn deceased, PatientData data)
        {
            if (!IsFuneralsEnabled || map == null || hospital == null || deceased == null) return false;
            if (deceased.Faction == null || deceased.Faction == Faction.OfPlayer) return false;

            // Zero-obligation rule: only offer hospital funerals if the player built a Funeral Bier
            Building bier = FindBestFuneralBier(map);
            if (bier == null) return false;

            LetterDef letterDef = DefDatabase<LetterDef>.GetNamedSilentFail("Hospital_FuneralOfferLetter");
            if (letterDef == null) return false;

            DescribeIdeoFuneralPrecept(deceased, deceased.Faction, out string ideoName, out string riteSummary);
            int fee = HospitalMod.Settings.HospitalFuneralFee;

            ChoiceLetter_HospitalFuneral letter = (ChoiceLetter_HospitalFuneral)LetterMaker.MakeLetter(
                "HospitalFuneralOfferTitle".Translate(deceased.LabelShortCap),
                "HospitalFuneralOfferText".Translate(
                    deceased.NameFullColored,
                    deceased.Faction.Name,
                    ideoName,
                    riteSummary,
                    fee),
                letterDef,
                new LookTargets(bier));

            letter.map = map;
            letter.deceased = deceased;
            letter.deceasedFaction = deceased.Faction;
            letter.bier = bier;
            letter.funeralFee = fee;
            letter.ideoName = ideoName;
            letter.StartTimeout(GenDate.TicksPerDay);

            Find.LetterStack.ReceiveLetter(letter);
            return true;
        }

        public static void ExecutePatientFuneral(Map map, HospitalMapComponent hospital, Pawn deceased, Faction faction, Building bier, bool freeCharity, int fee, FuneralBodyDisposition disposition)
        {
            if (map == null || hospital == null) return;

            int goodwillRecovery = ModsConfig.IdeologyActive ? 5 : 4;
            if (bier != null && bier.GetRoom() != null && bier.GetRoom().GetStat(RoomStatDefOf.Impressiveness) >= 50f)
            {
                goodwillRecovery += 2;
            }

            if (faction != null && !faction.IsPlayer)
            {
                faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwillRecovery, false);
            }

            // Calm grieving companions so they don't erupt into violent outbursts
            int calmedCompanions = 0;
            if (hospital.Companions != null)
            {
                foreach (var kv in hospital.Companions)
                {
                    Pawn comp = kv.Key;
                    CompanionData cdata = kv.Value;
                    if (comp == null || comp.Dead || cdata == null) continue;
                    if (deceased == null || cdata.Patient == deceased)
                    {
                        cdata.InGriefOutburst = false;
                        cdata.ShouldLeave = true;
                        if (comp.InMentalState)
                        {
                            comp.MentalState.RecoverFromState();
                        }
                        HospitalVisualOverlay.TryEmitBubble(comp, HospitalBubbleType.Funeral, bypassCooldown: true);
                        calmedCompanions++;
                    }
                }
            }

            // Alignment & payment
            if (freeCharity)
            {
                if (hospital.Reputation != null)
                {
                    hospital.Reputation.AltruismScore += 4f;
                    hospital.Reputation.DebugAddXp(18, "HospitalFuneralXpLog".Translate(), map);
                }
            }
            else if (fee > 0)
            {
                HospitalRoyaltyUtility.DeliverSilverToHospital(map, hospital, fee, faction);
                if (hospital.Reputation != null)
                {
                    hospital.Reputation.CorporateScore += 3f;
                    hospital.Reputation.DebugAddXp(12, "HospitalFuneralXpLog".Translate(), map);
                }
            }

            // Clean body disposition
            Corpse corpse = deceased?.Corpse;
            if (corpse != null && !corpse.Destroyed)
            {
                if (disposition == FuneralBodyDisposition.ReturnToFaction)
                {
                    if (corpse.Spawned && corpse.Map != null)
                    {
                        FleckMaker.ThrowAirPuffUp(corpse.DrawPos, corpse.Map);
                    }
                    corpse.Destroy(DestroyMode.Vanish);
                }
                else if (disposition == FuneralBodyDisposition.CremateAtHospital)
                {
                    if (corpse.Spawned && corpse.Map != null)
                    {
                        FleckMaker.ThrowSmoke(corpse.DrawPos, corpse.Map, 1.5f);
                    }
                    corpse.Destroy(DestroyMode.Vanish);
                }
                else if (disposition == FuneralBodyDisposition.KeepForLocalBurial && bier != null && bier.Spawned && corpse.Spawned)
                {
                    IntVec3 dest = bier.Position;
                    if (dest.InBounds(map))
                    {
                        corpse.Position = dest;
                    }
                }
            }

            hospital.Funerals?.RecordHospitalFuneralHeld();

            string dispLabel = $"HospitalFuneralDisposition_{disposition}".Translate();
            Messages.Message(
                freeCharity
                    ? "HospitalFuneralHeldFreeMsg".Translate(deceased?.LabelShortCap ?? "Patient", goodwillRecovery, dispLabel, calmedCompanions)
                    : "HospitalFuneralHeldPaidMsg".Translate(deceased?.LabelShortCap ?? "Patient", fee, goodwillRecovery, dispLabel, calmedCompanions),
                bier != null ? new LookTargets(bier) : LookTargets.Invalid,
                MessageTypeDefOf.PositiveEvent);
        }
    }

    public class ChoiceLetter_HospitalFuneral : ChoiceLetter
    {
        public Map map;
        public Pawn deceased;
        public Faction deceasedFaction;
        public Building bier;
        public int funeralFee = 180;
        public string ideoName = "";

        public override bool CanDismissWithRightClick => true;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                FuneralBodyDisposition defaultDisp = (FuneralBodyDisposition)Mathf.Clamp(HospitalMod.Settings.DefaultFuneralBodyDisposition, 0, 2);
                string dispLabel = $"HospitalFuneralDisposition_{defaultDisp}".Translate();

                DiaOption freeOpt = new DiaOption("HospitalFuneralOptFree".Translate(dispLabel))
                {
                    action = delegate
                    {
                        HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
                        HospitalFuneralUtility.ExecutePatientFuneral(map, hospital, deceased, deceasedFaction, bier, freeCharity: true, fee: 0, disposition: defaultDisp);
                        Find.LetterStack.RemoveLetter(this);
                    },
                    resolveTree = true
                };
                yield return freeOpt;

                DiaOption paidOpt = new DiaOption("HospitalFuneralOptPaid".Translate(funeralFee, dispLabel))
                {
                    action = delegate
                    {
                        HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
                        HospitalFuneralUtility.ExecutePatientFuneral(map, hospital, deceased, deceasedFaction, bier, freeCharity: false, fee: funeralFee, disposition: defaultDisp);
                        Find.LetterStack.RemoveLetter(this);
                    },
                    resolveTree = true
                };
                yield return paidOpt;

                DiaOption cremateOpt = new DiaOption("HospitalFuneralOptCremate".Translate(funeralFee))
                {
                    action = delegate
                    {
                        HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
                        HospitalFuneralUtility.ExecutePatientFuneral(map, hospital, deceased, deceasedFaction, bier, freeCharity: false, fee: funeralFee, disposition: FuneralBodyDisposition.CremateAtHospital);
                        Find.LetterStack.RemoveLetter(this);
                    },
                    resolveTree = true
                };
                yield return cremateOpt;

                DiaOption declineOpt = new DiaOption("HospitalFuneralOptDecline".Translate())
                {
                    action = delegate { Find.LetterStack.RemoveLetter(this); },
                    resolveTree = true
                };
                yield return declineOpt;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref deceased, "deceased");
            Scribe_References.Look(ref deceasedFaction, "deceasedFaction");
            Scribe_References.Look(ref bier, "bier");
            Scribe_Values.Look(ref funeralFee, "funeralFee", 180);
            Scribe_Values.Look(ref ideoName, "ideoName", "");
        }
    }

    public class ChoiceLetter_FuneralRentalOffer : ChoiceLetter
    {
        public Map map;
        public Faction clientFaction;
        public Building bier;
        public int baseFee = 320;
        public int visitorCount = 5;
        public string ideoName = "";
        public string bonusHints = "";

        public override bool CanDismissWithRightClick => true;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                DiaOption acceptOpt = new DiaOption("HospitalFuneralRentalOptAccept".Translate(baseFee, visitorCount))
                {
                    action = delegate
                    {
                        HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
                        hospital?.Funerals?.StartRentalProcession(map, hospital, clientFaction, bier, baseFee, visitorCount, includeCremationService: false);
                        Find.LetterStack.RemoveLetter(this);
                    },
                    resolveTree = true
                };
                yield return acceptOpt;

                int withCremation = baseFee + 120;
                DiaOption cremateOpt = new DiaOption("HospitalFuneralRentalOptAcceptCremate".Translate(withCremation))
                {
                    action = delegate
                    {
                        HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
                        hospital?.Funerals?.StartRentalProcession(map, hospital, clientFaction, bier, withCremation, visitorCount, includeCremationService: true);
                        Find.LetterStack.RemoveLetter(this);
                    },
                    resolveTree = true
                };
                yield return cremateOpt;

                DiaOption declineOpt = new DiaOption("HospitalFuneralRentalOptDecline".Translate())
                {
                    action = delegate { Find.LetterStack.RemoveLetter(this); },
                    resolveTree = true
                };
                yield return declineOpt;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref clientFaction, "clientFaction");
            Scribe_References.Look(ref bier, "bier");
            Scribe_Values.Look(ref baseFee, "baseFee", 320);
            Scribe_Values.Look(ref visitorCount, "visitorCount", 5);
            Scribe_Values.Look(ref ideoName, "ideoName", "");
            Scribe_Values.Look(ref bonusHints, "bonusHints", "");
        }
    }

    public class LordToil_FuneralProcession : LordToil
    {
        private static DutyDef funeralDutyDef;
        private readonly IntVec3 bierCell;

        public LordToil_FuneralProcession(IntVec3 bierCell)
        {
            this.bierCell = bierCell;
        }

        public override void UpdateAllDuties()
        {
            funeralDutyDef ??= DefDatabase<DutyDef>.GetNamedSilentFail("Hospital_FuneralVisitor");
            DutyDef dutyDef = funeralDutyDef ?? DutyDefOf.TravelOrLeave;
            for (int i = 0; i < lord.ownedPawns.Count; i++)
            {
                Pawn p = lord.ownedPawns[i];
                if (p?.mindState != null)
                {
                    p.mindState.duty = new PawnDuty(dutyDef, bierCell);
                }
            }
        }
    }

    public class LordJob_FuneralProcession : LordJob
    {
        private IntVec3 bierCell;
        private int endTick;
        private int baseFee;
        private Faction clientFaction;
        private bool paidOut;

        public LordJob_FuneralProcession()
        {
        }

        public LordJob_FuneralProcession(IntVec3 bierCell, int durationTicks, int baseFee, Faction clientFaction)
        {
            this.bierCell = bierCell;
            this.endTick = Find.TickManager.TicksGame + durationTicks;
            this.baseFee = baseFee;
            this.clientFaction = clientFaction;
        }

        public override StateGraph CreateGraph()
        {
            StateGraph graph = new StateGraph();
            LordToil_FuneralProcession vigil = new LordToil_FuneralProcession(bierCell);
            graph.AddToil(vigil);

            LordToil_ExitMap exit = new LordToil_ExitMap(LocomotionUrgency.Walk, canDig: false, interruptCurrentJob: true);
            graph.AddToil(exit);

            Transition finishTransition = new Transition(vigil, exit);
            finishTransition.AddTrigger(new Trigger_TicksPassed(Mathf.Max(2500, endTick - Find.TickManager.TicksGame)));
            finishTransition.AddPreAction(new TransitionAction_Custom(() =>
            {
                if (!paidOut && lord?.Map != null)
                {
                    paidOut = true;
                    HospitalMapComponent hospital = lord.Map.GetComponent<HospitalMapComponent>();
                    hospital?.Funerals?.CompleteRentalProcession(lord.Map, hospital, clientFaction, bierCell, baseFee, lord.ownedPawns);
                }
            }));
            finishTransition.AddPreAction(new TransitionAction_EnsureHaveNearbyExitDestination());
            graph.AddTransition(finishTransition);

            Transition hostileTransition = new Transition(vigil, exit);
            hostileTransition.AddTrigger(new Trigger_BecamePlayerEnemy());
            hostileTransition.AddPreAction(new TransitionAction_EnsureHaveNearbyExitDestination());
            graph.AddTransition(hostileTransition);

            return graph;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref bierCell, "bierCell", IntVec3.Invalid);
            Scribe_Values.Look(ref endTick, "endTick", 0);
            Scribe_Values.Look(ref baseFee, "baseFee", 320);
            Scribe_References.Look(ref clientFaction, "clientFaction");
            Scribe_Values.Look(ref paidOut, "paidOut", false);
        }
    }

    public class JobGiver_FuneralVisitor : ThinkNode_JobGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Downed) return null;

            // Occasional vending machine purchase during the funeral reception
            if (Rand.Chance(0.14f))
            {
                Building_HospitalVendingMachine vm = JobGiver_HospitalWaitingAndRehab.FindUsableVendingMachine(pawn);
                JobDef vmJob = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_UseVendingMachine");
                if (vm != null && vmJob != null)
                {
                    return JobMaker.MakeJob(vmJob, vm);
                }
            }

            // Occasional visit to the Sanctuary / Chapel for prayer
            if (HospitalSanctuaryUtility.IsEnabled && Rand.Chance(0.24f))
            {
                Job pray = HospitalSanctuaryUtility.TryMakePrayJob(pawn);
                if (pray != null) return pray;
            }

            return null;
        }
    }

    public class HospitalFuneralManager : IExposable
    {
        public int NextRentalOfferTick = -1;
        public int TotalFuneralsHeld;
        public int TotalRentalsCompleted;

        public void RecordHospitalFuneralHeld()
        {
            TotalFuneralsHeld++;
        }

        public void Tick(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null || !HospitalFuneralUtility.IsRentalsEnabled) return;
            if (!hospital.openForBusiness) return;

            int now = Find.TickManager.TicksGame;
            int intervalTicks = Mathf.Max(2, HospitalMod.Settings.FuneralRentalIntervalDays) * GenDate.TicksPerDay;
            if (NextRentalOfferTick < 0)
            {
                NextRentalOfferTick = now + intervalTicks;
                return;
            }

            if (now >= NextRentalOfferTick)
            {
                NextRentalOfferTick = now + intervalTicks;
                TrySendRentalOffer(map, hospital, force: false);
            }
        }

        public bool TrySendRentalOffer(Map map, HospitalMapComponent hospital, bool force = false)
        {
            if (map == null || hospital == null) return false;
            if (!force && !HospitalFuneralUtility.IsRentalsEnabled) return false;

            Building bier = HospitalFuneralUtility.FindBestFuneralBier(map);
            if (bier == null) return false;

            // Don't overlap two funeral processions at the same time
            if (HasActiveProcession(map)) return false;

            List<Faction> candidates = new List<Faction>();
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (f != null && !f.IsPlayer && !f.defeated && !f.Hidden
                    && f.def.humanlikeFaction && f.AllyOrNeutralTo(Faction.OfPlayer))
                {
                    candidates.Add(f);
                }
            }
            if (candidates.Count == 0) return false;

            Faction client = candidates.RandomElement();
            LetterDef letterDef = DefDatabase<LetterDef>.GetNamedSilentFail("Hospital_FuneralRentalLetter");
            if (letterDef == null) return false;

            HospitalFuneralUtility.DescribeIdeoFuneralPrecept(null, client, out string ideoName, out string riteSummary);
            int visitors = Rand.RangeInclusive(3, 7);
            int baseFee = Mathf.RoundToInt(Rand.RangeInclusive(260, 420) * HospitalMod.Settings.SilverMultiplier);

            ChoiceLetter_FuneralRentalOffer letter = (ChoiceLetter_FuneralRentalOffer)LetterMaker.MakeLetter(
                "HospitalFuneralRentalOfferTitle".Translate(client.Name),
                "HospitalFuneralRentalOfferText".Translate(client.Name, ideoName, riteSummary, visitors, baseFee),
                letterDef,
                new LookTargets(bier));

            letter.map = map;
            letter.clientFaction = client;
            letter.bier = bier;
            letter.baseFee = baseFee;
            letter.visitorCount = visitors;
            letter.ideoName = ideoName;
            letter.bonusHints = riteSummary;
            letter.StartTimeout(GenDate.TicksPerDay);

            Find.LetterStack.ReceiveLetter(letter);
            return true;
        }

        public bool HasActiveProcession(Map map)
        {
            if (map?.lordManager?.lords == null) return false;
            for (int i = 0; i < map.lordManager.lords.Count; i++)
            {
                if (map.lordManager.lords[i]?.LordJob is LordJob_FuneralProcession)
                {
                    return true;
                }
            }
            return false;
        }

        public void StartRentalProcession(Map map, HospitalMapComponent hospital, Faction faction, Building bier, int baseFee, int visitorCount, bool includeCremationService)
        {
            if (map == null || faction == null || bier == null || !bier.Spawned) return;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 entryCell, map, CellFinder.EdgeRoadChance_Friendly))
            {
                entryCell = DropCellFinder.TradeDropSpot(map);
            }

            List<Pawn> visitors = new List<Pawn>();
            int count = Mathf.Clamp(visitorCount, 3, 8);
            for (int i = 0; i < count; i++)
            {
                PawnKindDef kind = faction.RandomPawnKind() ?? PawnKindDefOf.SpaceRefugee;
                Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    kind,
                    faction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    allowDead: false,
                    allowDowned: false,
                    canGeneratePawnRelations: false,
                    allowAddictions: false));
                if (p == null) continue;
                IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(entryCell, map, 3);
                GenSpawn.Spawn(p, spawnCell, map);
                visitors.Add(p);
            }

            if (visitors.Count == 0) return;

            int durationTicks = GenDate.TicksPerHour * 5;
            LordJob_FuneralProcession job = new LordJob_FuneralProcession(bier.Position, durationTicks, baseFee, faction);
            LordMaker.MakeNewLord(faction, job, map, visitors);

            Messages.Message(
                "HospitalFuneralRentalArrivedMsg".Translate(faction.Name, visitors.Count),
                new LookTargets(visitors[0]),
                MessageTypeDefOf.PositiveEvent);
        }

        public void CompleteRentalProcession(Map map, HospitalMapComponent hospital, Faction faction, IntVec3 bierCell, int baseFee, List<Pawn> visitors)
        {
            if (map == null || hospital == null) return;

            float bonusMult = 1f;
            Room room = bierCell.InBounds(map) ? bierCell.GetRoom(map) : null;
            if (room != null && !room.PsychologicallyOutdoors)
            {
                float imp = room.GetStat(RoomStatDefOf.Impressiveness);
                if (imp >= 70f) bonusMult += 0.25f;
                else if (imp >= 40f) bonusMult += 0.12f;
            }

            // Ideology / Sanctuary compatibility bonus
            if (HospitalSanctuaryUtility.IsEnabled)
            {
                List<SanctuaryRoomSummary> sanctuaries = HospitalSanctuaryUtility.ScanSanctuaryRooms(map);
                bool exactIdeoMatch = false;
                bool hasEcumenical = false;
                Ideo clientIdeo = ModsConfig.IdeologyActive ? faction?.ideos?.PrimaryIdeo : null;
                for (int i = 0; i < sanctuaries.Count; i++)
                {
                    if (sanctuaries[i].Kind == SanctuaryRoomKind.IdeologicalShrine && clientIdeo != null && sanctuaries[i].ShrineIdeo == clientIdeo)
                    {
                        exactIdeoMatch = true;
                    }
                    else if (sanctuaries[i].Kind == SanctuaryRoomKind.EcumenicalChapel)
                    {
                        hasEcumenical = true;
                    }
                }
                if (exactIdeoMatch) bonusMult += 0.25f;
                else if (hasEcumenical) bonusMult += 0.12f;
            }

            int totalPayout = Mathf.RoundToInt(baseFee * bonusMult);
            HospitalRoyaltyUtility.DeliverSilverToHospital(map, hospital, totalPayout, faction);

            int goodwillGain = bonusMult >= 1.25f ? 5 : 3;
            if (faction != null && !faction.IsPlayer)
            {
                faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwillGain, false);
            }

            hospital.Reputation?.DebugAddXp(20, "HospitalFuneralRentalXpLog".Translate(faction?.Name ?? "Faction"), map);
            TotalRentalsCompleted++;

            if (visitors != null)
            {
                for (int i = 0; i < visitors.Count; i++)
                {
                    Pawn v = visitors[i];
                    if (v != null && !v.Dead && v.Spawned)
                    {
                        HospitalVisualOverlay.TryEmitBubble(v, HospitalBubbleType.Funeral, bypassCooldown: true);
                    }
                }
            }

            Messages.Message(
                "HospitalFuneralRentalCompletedMsg".Translate(faction?.Name ?? "Faction", totalPayout, goodwillGain),
                MessageTypeDefOf.PositiveEvent);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref NextRentalOfferTick, "nextRentalOfferTick", -1);
            Scribe_Values.Look(ref TotalFuneralsHeld, "totalFuneralsHeld", 0);
            Scribe_Values.Look(ref TotalRentalsCompleted, "totalRentalsCompleted", 0);
        }
    }
}
