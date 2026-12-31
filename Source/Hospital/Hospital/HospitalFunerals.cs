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

    public enum FuneralCeremonyStage
    {
        None = 0,
        PreparingBody = 1,
        WaitingForAttendees = 2,
        VigilInProgress = 3,
        PostVigilDisposition = 4,
        PostFuneralReception = 5,
        Finished = 6
    }

    public struct FuneralRoomSummary
    {
        public Room Room;
        public Building Bier;
        public float Beauty;
        public float Impressiveness;
        public bool HasChapelPews;
    }

    public class HospitalFuneralCeremony : IExposable
    {
        public FuneralCeremonyStage Stage = FuneralCeremonyStage.None;
        public bool IsRental;
        public bool FreeCharity;
        public int Fee;
        public FuneralBodyDisposition Disposition = FuneralBodyDisposition.ReturnToFaction;
        public Faction ClientFaction;
        public Building Bier;
        public Thing RemainsThing; // Corpse or Hospital_FuneralUrn
        public Pawn Representative;
        public List<Pawn> Attendees = new List<Pawn>();
        public string DeceasedName = "";
        public int StageStartTick;
        public int VigilEndTick;
        public int ReceptionEndTick;
        public bool VigilRewardsGranted;
        public bool RemainsPickedUpOrHandled;

        public bool IsActive => Stage != FuneralCeremonyStage.None && Stage != FuneralCeremonyStage.Finished;

        public bool ProtectsRemains(Thing t)
        {
            return IsActive && t != null && RemainsThing == t;
        }

        public bool IsRemainsOnBier()
        {
            if (Bier == null || !Bier.Spawned) return false;
            if (RemainsThing == null || RemainsThing.Destroyed || !RemainsThing.Spawned) return false;
            return RemainsThing.Position.DistanceToSquared(Bier.Position) <= 2;
        }

        public bool AreAttendeesInFuneralRoom(Map map)
        {
            if (Bier == null || !Bier.Spawned || map == null) return false;
            Room bierRoom = Bier.GetRoom();
            if (bierRoom == null) return false;

            int validCount = 0;
            int arrivedCount = 0;
            for (int i = 0; i < Attendees.Count; i++)
            {
                Pawn p = Attendees[i];
                if (p == null || p.Dead || p.Destroyed || !p.Spawned || p.Map != map) continue;
                validCount++;
                if (p.GetRoom() == bierRoom || p.Position.DistanceToSquared(Bier.Position) <= 25)
                {
                    arrivedCount++;
                }
            }
            if (validCount == 0) return true;
            return arrivedCount >= Mathf.CeilToInt(validCount * 0.6f);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Stage, "stage", FuneralCeremonyStage.None);
            Scribe_Values.Look(ref IsRental, "isRental", false);
            Scribe_Values.Look(ref FreeCharity, "freeCharity", false);
            Scribe_Values.Look(ref Fee, "fee", 0);
            Scribe_Values.Look(ref Disposition, "disposition", FuneralBodyDisposition.ReturnToFaction);
            Scribe_References.Look(ref ClientFaction, "clientFaction");
            Scribe_References.Look(ref Bier, "bier");
            Scribe_References.Look(ref RemainsThing, "remainsThing");
            Scribe_References.Look(ref Representative, "representative");
            Scribe_Collections.Look(ref Attendees, "attendees", LookMode.Reference);
            Attendees ??= new List<Pawn>();
            Scribe_Values.Look(ref DeceasedName, "deceasedName", "");
            Scribe_Values.Look(ref StageStartTick, "stageStartTick", 0);
            Scribe_Values.Look(ref VigilEndTick, "vigilEndTick", 0);
            Scribe_Values.Look(ref ReceptionEndTick, "receptionEndTick", 0);
            Scribe_Values.Look(ref VigilRewardsGranted, "vigilRewardsGranted", false);
            Scribe_Values.Look(ref RemainsPickedUpOrHandled, "remainsPickedUpOrHandled", false);
        }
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

        public static Building FindUsableCrematorium(Map map)
        {
            if (map == null) return null;
            List<Building> list = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < list.Count; i++)
            {
                Building b = list[i];
                if (b == null || !b.Spawned || b.IsBurning() || b.IsForbidden(Faction.OfPlayer)) continue;
                string dn = b.def.defName ?? "";
                if (dn != "ElectricCrematorium" && dn.IndexOf("Crematorium", System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                CompPowerTrader power = b.TryGetComp<CompPowerTrader>();
                if (power != null && !power.PowerOn) continue;
                return b;
            }
            return null;
        }

        public static float GetBierCorpseAngle(Rot4 bierRot)
        {
            if (bierRot == Rot4.South) return 270f; // Horizontal, head on the left pillow
            if (bierRot == Rot4.North) return 90f;  // Horizontal, head on the right pillow
            return 0f;                              // Vertical (East/West), head on the top pillow
        }

        public static void AlignCorpseOnBier(Thing remains, Building bier)
        {
            if (bier == null || !bier.Spawned || !(remains is Corpse corpse) || corpse.InnerPawn == null) return;
            Pawn p = corpse.InnerPawn;
            p.Rotation = Rot4.South;
            if (p.Drawer?.renderer?.wiggler != null)
            {
                p.Drawer.renderer.wiggler.downedAngle = GetBierCorpseAngle(bier.Rotation);
            }
        }

        public static Building FindFuneralBierUnderCorpse(Corpse corpse)
        {
            if (corpse == null || !corpse.Spawned || corpse.Map == null) return null;
            Building b = corpse.Position.GetFirstBuilding(corpse.Map);
            if (b != null && b.def.defName == "Hospital_FuneralBier")
            {
                return b;
            }
            return null;
        }

        public static bool IsPreferredFuneralAttendant(Pawn pawn, HospitalMapComponent hospital)
        {
            if (pawn == null || hospital == null) return false;
            if (!HospitalMod.Settings.EnableStaffSchedule || hospital.StaffSchedule == null) return true;
            HospitalStaffRole role = hospital.StaffSchedule.GetCurrentRole(pawn, pawn.Map);
            return role == HospitalStaffRole.Receptionist || role == HospitalStaffRole.Janitor || role == HospitalStaffRole.None;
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
            if (hospital.Funerals != null && hospital.Funerals.HasActiveCeremony) return false;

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
                        hospital?.Funerals?.StartPatientFuneralCeremony(map, hospital, deceased, deceasedFaction, bier, freeCharity: true, fee: 0, disposition: defaultDisp);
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
                        hospital?.Funerals?.StartPatientFuneralCeremony(map, hospital, deceased, deceasedFaction, bier, freeCharity: false, fee: funeralFee, disposition: defaultDisp);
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
                        hospital?.Funerals?.StartPatientFuneralCeremony(map, hospital, deceased, deceasedFaction, bier, freeCharity: false, fee: funeralFee, disposition: FuneralBodyDisposition.CremateAtHospital);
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

    // --- STAFF WORKGIVERS & JOBDRIVERS (Physical Corpse Transport, Cremation & Urn Delivery) ---

    public class WorkGiver_CarryCorpseToBier : WorkGiver_Scanner
    {
        private static JobDef carryJobDef;

        public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            HospitalMapComponent hospital = pawn?.Map?.GetComponent<HospitalMapComponent>();
            HospitalFuneralCeremony c = hospital?.Funerals?.ActiveCeremony;
            if (c != null && c.IsActive && !c.IsRental && c.Stage == FuneralCeremonyStage.PreparingBody
                && c.RemainsThing != null && c.RemainsThing.Spawned && !c.IsRemainsOnBier()
                && c.Bier != null && c.Bier.Spawned)
            {
                yield return c.RemainsThing;
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (pawn == null || t == null || !t.Spawned || pawn.Map == null) return false;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            HospitalFuneralCeremony c = hospital?.Funerals?.ActiveCeremony;
            if (c == null || c.Stage != FuneralCeremonyStage.PreparingBody || c.RemainsThing != t) return false;
            if (c.Bier == null || !c.Bier.Spawned || c.IsRemainsOnBier()) return false;
            if (!forced && !HospitalFuneralUtility.IsPreferredFuneralAttendant(pawn, hospital)) return false;
            return pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)
                && pawn.CanReach(c.Bier, PathEndMode.Touch, Danger.Some);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            HospitalFuneralCeremony c = hospital?.Funerals?.ActiveCeremony;
            if (c == null || c.Bier == null) return null;
            carryJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_CarryCorpseToBier");
            if (carryJobDef == null) return null;
            Job job = JobMaker.MakeJob(carryJobDef, t, c.Bier);
            job.count = 1;
            return job;
        }
    }

    public class JobDriver_CarryCorpseToBier : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOnDestroyedOrNull(TargetIndex.B);
            AddFinishAction(condition =>
            {
                if (condition != JobCondition.Succeeded && pawn?.carryTracker?.CarriedThing != null)
                {
                    pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
                }
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
            yield return Toils_Haul.StartCarryThing(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);

            Toil place = ToilMaker.MakeToil("HospitalPlaceOnFuneralBier");
            place.initAction = delegate
            {
                Thing carried = pawn.carryTracker?.CarriedThing;
                Building bier = TargetB.Thing as Building;
                if (carried != null && bier != null && bier.Spawned)
                {
                    if (pawn.carryTracker.TryDropCarriedThing(bier.Position, ThingPlaceMode.Direct, out Thing dropped)
                        || pawn.carryTracker.TryDropCarriedThing(bier.Position, ThingPlaceMode.Near, out dropped))
                    {
                        HospitalFuneralUtility.AlignCorpseOnBier(dropped, bier);
                        MoteMaker.ThrowText(bier.DrawPos, Map, "HospitalFuneralBodyPreparedFloat".Translate(), Color.white, 3.0f);
                    }
                }
            };
            place.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return place;
        }
    }

    public class WorkGiver_CremateAndDeliverUrn : WorkGiver_Scanner
    {
        private static JobDef cremateJobDef;

        public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            HospitalMapComponent hospital = pawn?.Map?.GetComponent<HospitalMapComponent>();
            HospitalFuneralCeremony c = hospital?.Funerals?.ActiveCeremony;
            if (c != null && c.IsActive && c.Stage == FuneralCeremonyStage.PostVigilDisposition
                && c.Disposition == FuneralBodyDisposition.CremateAtHospital
                && !c.RemainsPickedUpOrHandled
                && c.RemainsThing is Corpse corpse && corpse.Spawned)
            {
                yield return corpse;
            }
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (pawn == null || t == null || !t.Spawned || pawn.Map == null) return false;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            HospitalFuneralCeremony c = hospital?.Funerals?.ActiveCeremony;
            if (c == null || c.Stage != FuneralCeremonyStage.PostVigilDisposition || c.RemainsThing != t) return false;
            if (c.Disposition != FuneralBodyDisposition.CremateAtHospital || c.RemainsPickedUpOrHandled) return false;
            if (!forced && !HospitalFuneralUtility.IsPreferredFuneralAttendant(pawn, hospital)) return false;

            Building crematorium = HospitalFuneralUtility.FindUsableCrematorium(pawn.Map);
            if (crematorium == null) return false;
            return pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)
                && pawn.CanReserveAndReach(crematorium, PathEndMode.InteractionCell, Danger.Some);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            HospitalFuneralCeremony c = hospital?.Funerals?.ActiveCeremony;
            Building crematorium = HospitalFuneralUtility.FindUsableCrematorium(pawn.Map);
            if (c == null || crematorium == null) return null;

            cremateJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_CremateAndDeliverUrn");
            if (cremateJobDef == null) return null;

            Pawn rep = c.Representative;
            Job job = JobMaker.MakeJob(cremateJobDef, t, crematorium, rep);
            job.count = 1;
            return job;
        }
    }

    public class JobDriver_CremateAndDeliverUrn : JobDriver
    {
        private const int CremationDurationTicks = 240;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(TargetB, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.B);
            AddFinishAction(condition =>
            {
                if (condition != JobCondition.Succeeded && pawn?.carryTracker?.CarriedThing != null)
                {
                    pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
                }
            });

            // 1. Pick up corpse from Funeral Bier
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
            yield return Toils_Haul.StartCarryThing(TargetIndex.A);

            // 2. Carry corpse to Crematorium
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell);

            // 3. Cremate corpse inside Crematorium with smoke/heat feedback
            Toil cremate = ToilMaker.MakeToil("HospitalCremateBody");
            cremate.initAction = delegate { pawn.pather?.StopDead(); };
            cremate.tickAction = delegate
            {
                pawn.rotationTracker?.FaceTarget(TargetB);
                if (pawn.IsHashIntervalTick(40) && TargetB.Thing != null)
                {
                    FleckMaker.ThrowSmoke(TargetB.Thing.DrawPos, Map, 1.2f);
                }
            };
            cremate.WithProgressBarToilDelay(TargetIndex.B);
            cremate.defaultCompleteMode = ToilCompleteMode.Delay;
            cremate.defaultDuration = CremationDurationTicks;
            cremate.AddFinishAction(delegate
            {
                Thing carried = pawn.carryTracker?.CarriedThing;
                if (carried != null && !carried.Destroyed)
                {
                    carried.Destroy(DestroyMode.Vanish);
                }
                ThingDef urnDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_FuneralUrn");
                if (urnDef != null)
                {
                    Thing urn = ThingMaker.MakeThing(urnDef);
                    pawn.carryTracker.TryStartCarry(urn, 1);
                    HospitalMapComponent hosp = Map?.GetComponent<HospitalMapComponent>();
                    if (hosp?.Funerals?.ActiveCeremony != null)
                    {
                        hosp.Funerals.ActiveCeremony.RemainsThing = urn;
                    }
                }
                if (TargetB.Thing != null)
                {
                    MoteMaker.ThrowText(TargetB.Thing.DrawPos, Map, "HospitalFuneralCrematedFloat".Translate(), new Color(1f, 0.85f, 0.55f), 3.0f);
                }
            });
            yield return cremate;

            // 4. Carry Urn to the Funeral Representative and hand it over
            Toil deliverGoto = Toils_Goto.GotoThing(TargetIndex.C, PathEndMode.Touch);
            deliverGoto.FailOn(() => TargetC.Thing == null || TargetC.Thing.Destroyed || !TargetC.Thing.Spawned);
            yield return deliverGoto;

            Toil handOver = ToilMaker.MakeToil("HospitalHandOverFuneralUrn");
            handOver.initAction = delegate
            {
                Pawn rep = TargetC.Thing as Pawn;
                Thing urn = pawn.carryTracker?.CarriedThing;
                if (urn != null && rep != null && !rep.Dead && rep.inventory?.innerContainer != null)
                {
                    pawn.carryTracker.innerContainer.TryTransferToContainer(urn, rep.inventory.innerContainer, 1);
                    HospitalVisualOverlay.TryEmitBubble(rep, HospitalBubbleType.Funeral, bypassCooldown: true);
                    MoteMaker.ThrowText(rep.DrawPos, Map, "HospitalFuneralUrnDeliveredFloat".Translate(), new Color(0.85f, 0.80f, 1f), 3.4f);
                }
                else if (urn != null)
                {
                    pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
                }

                HospitalMapComponent hosp = Map?.GetComponent<HospitalMapComponent>();
                if (hosp?.Funerals?.ActiveCeremony != null)
                {
                    hosp.Funerals.ActiveCeremony.RemainsPickedUpOrHandled = true;
                }
            };
            handOver.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return handOver;
        }
    }

    // --- VISITOR / ATTENDEE JOBDRIVERS (Deliver Remains, Sit on Pew for Vigil, Pick Up Remains) ---

    public class JobDriver_DeliverRemainsToBier : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);

            Toil place = ToilMaker.MakeToil("HospitalVisitorPlaceRemainsOnBier");
            place.initAction = delegate
            {
                Building bier = TargetB.Thing as Building;
                Thing remains = TargetA.Thing;
                if (bier == null || !bier.Spawned) return;

                if (pawn.carryTracker?.CarriedThing == remains)
                {
                    if (!pawn.carryTracker.TryDropCarriedThing(bier.Position, ThingPlaceMode.Direct, out Thing dropped))
                    {
                        pawn.carryTracker.TryDropCarriedThing(bier.Position, ThingPlaceMode.Near, out dropped);
                    }
                    remains = dropped ?? remains;
                }
                else if (remains != null && pawn.inventory?.innerContainer != null && pawn.inventory.innerContainer.Contains(remains))
                {
                    pawn.inventory.innerContainer.TryDrop(remains, bier.Position, Map, ThingPlaceMode.Direct, out Thing dropped);
                    remains = dropped ?? remains;
                }

                if (remains != null && !remains.Destroyed)
                {
                    if (!remains.Spawned)
                    {
                        GenSpawn.Spawn(remains, bier.Position, Map, WipeMode.VanishOrMoveAside);
                    }
                    else if (remains.Position.DistanceToSquared(bier.Position) > 2)
                    {
                        remains.Position = bier.Position;
                    }
                    remains.SetForbidden(false, warnOnFail: false);
                    HospitalFuneralUtility.AlignCorpseOnBier(remains, bier);
                }

                // Immediately advance stage so DeliverRemainsToBier can never loop
                HospitalMapComponent hosp = Map?.GetComponent<HospitalMapComponent>();
                if (hosp?.Funerals?.ActiveCeremony != null && hosp.Funerals.ActiveCeremony.Stage == FuneralCeremonyStage.PreparingBody)
                {
                    hosp.Funerals.ActiveCeremony.Stage = FuneralCeremonyStage.WaitingForAttendees;
                    hosp.Funerals.ActiveCeremony.StageStartTick = Find.TickManager.TicksGame;
                }

                MoteMaker.ThrowText(bier.DrawPos, Map, "HospitalFuneralBodyPreparedFloat".Translate(), Color.white, 3.0f);
            };
            place.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return place;
        }
    }

    public class JobDriver_AttendFuneralVigil : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (TargetB.IsValid && TargetB.Cell.IsValid)
            {
                pawn.Reserve(TargetB, job, 1, -1, null, errorOnFailed: false);
            }
            return true;
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil mourn = ToilMaker.MakeToil("HospitalAttendFuneralVigil");
            mourn.initAction = delegate
            {
                pawn.pather?.StopDead();
                pawn.rotationTracker?.FaceTarget(TargetA);
            };
            mourn.tickAction = delegate
            {
                pawn.pather?.StopDead();
                pawn.rotationTracker?.FaceTarget(TargetA);
                if (pawn.IsHashIntervalTick(240))
                {
                    HospitalVisualOverlay.TryEmitBubble(pawn, HospitalBubbleType.Funeral);
                }
                HospitalMapComponent hosp = Map?.GetComponent<HospitalMapComponent>();
                HospitalFuneralCeremony c = hosp?.Funerals?.ActiveCeremony;
                if (c == null || !c.IsActive
                    || c.Stage == FuneralCeremonyStage.PostFuneralReception
                    || c.Stage == FuneralCeremonyStage.Finished
                    || (c.Stage == FuneralCeremonyStage.PostVigilDisposition
                        && c.Disposition == FuneralBodyDisposition.ReturnToFaction
                        && pawn == c.Representative
                        && !c.RemainsPickedUpOrHandled))
                {
                    ReadyForNextToil();
                }
            };
            mourn.handlingFacing = true;
            mourn.defaultCompleteMode = ToilCompleteMode.Delay;
            mourn.defaultDuration = 900;
            yield return mourn;
        }
    }

    public class JobDriver_PickUpFuneralRemains : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);

            Toil pickUp = ToilMaker.MakeToil("HospitalPickUpFuneralRemains");
            pickUp.initAction = delegate
            {
                Thing remains = TargetA.Thing;
                if (remains != null && remains.Spawned)
                {
                    if (remains is Corpse)
                    {
                        pawn.carryTracker?.TryStartCarry(remains, 1);
                    }
                    else
                    {
                        remains.DeSpawn();
                        pawn.inventory?.innerContainer?.TryAdd(remains);
                    }
                    HospitalVisualOverlay.TryEmitBubble(pawn, HospitalBubbleType.Funeral, bypassCooldown: true);
                }
                HospitalMapComponent hosp = Map?.GetComponent<HospitalMapComponent>();
                if (hosp?.Funerals?.ActiveCeremony != null)
                {
                    hosp.Funerals.ActiveCeremony.RemainsPickedUpOrHandled = true;
                }

                // If carrying a Corpse (not an inventory Urn), carry it all the way off the map in this same job
                // so RimWorld's JobTracker doesn't auto-drop carried things when switching to Wander/ExitMap!
                if (pawn.carryTracker?.CarriedThing is Corpse)
                {
                    if (RCellFinder.TryFindBestExitSpot(pawn, out IntVec3 exitSpot, TraverseMode.ByPawn))
                    {
                        job.SetTarget(TargetIndex.B, exitSpot);
                    }
                    else
                    {
                        EndJobWith(JobCondition.Succeeded);
                    }
                }
                else
                {
                    EndJobWith(JobCondition.Succeeded);
                }
            };
            pickUp.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return pickUp;

            // Carry corpse physically to the map edge and depart cleanly with it
            Toil walkToEdge = Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            walkToEdge.FailOn(() => !TargetB.IsValid || !TargetB.Cell.IsValid);
            yield return walkToEdge;

            Toil exitWithBody = ToilMaker.MakeToil("HospitalExitMapWithFuneralCorpse");
            exitWithBody.initAction = delegate
            {
                Thing carried = pawn.carryTracker?.CarriedThing;
                if (carried != null && !carried.Destroyed)
                {
                    carried.Destroy(DestroyMode.Vanish);
                }
                if (pawn != null && pawn.Spawned && !pawn.Dead)
                {
                    pawn.ExitMap(allowedToJoinOrCreateCaravan: false, CellRect.WholeMap(Map).GetClosestEdge(pawn.Position));
                }
            };
            exitWithBody.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return exitWithBody;
        }
    }

    // --- LORD & AI FOR FUNERAL VISITORS ---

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

    public class Trigger_FuneralCeremonyFinished : Trigger
    {
        public override bool ActivateOn(Lord lord, TriggerSignal signal)
        {
            if (signal.type != TriggerSignalType.Tick || lord?.Map == null) return false;
            if (Find.TickManager.TicksGame % 120 != 0) return false;
            HospitalMapComponent hospital = lord.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Funerals == null) return true;
            return !hospital.Funerals.HasActiveCeremony;
        }
    }

    public class LordJob_FuneralProcession : LordJob
    {
        private IntVec3 bierCell;

        public LordJob_FuneralProcession()
        {
        }

        public LordJob_FuneralProcession(IntVec3 bierCell)
        {
            this.bierCell = bierCell;
        }

        public override StateGraph CreateGraph()
        {
            StateGraph graph = new StateGraph();
            LordToil_FuneralProcession vigil = new LordToil_FuneralProcession(bierCell);
            graph.AddToil(vigil);

            LordToil_ExitMap exit = new LordToil_ExitMap(LocomotionUrgency.Walk, canDig: false, interruptCurrentJob: true);
            graph.AddToil(exit);

            Transition finishTransition = new Transition(vigil, exit);
            finishTransition.AddTrigger(new Trigger_FuneralCeremonyFinished());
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
        }
    }

    public class JobGiver_FuneralVisitor : ThinkNode_JobGiver
    {
        private static JobDef deliverJobDef;
        private static JobDef vigilJobDef;
        private static JobDef pickUpJobDef;

        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Downed) return null;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            HospitalFuneralCeremony c = hospital?.Funerals?.ActiveCeremony;
            if (c == null || !c.IsActive || c.Bier == null || !c.Bier.Spawned) return null;

            // Stage 1 (Rental): Representative delivers carried body/urn to the Funeral Bier
            if (c.Stage == FuneralCeremonyStage.PreparingBody && c.IsRental && pawn == c.Representative && !c.IsRemainsOnBier() && c.RemainsThing != null)
            {
                deliverJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_DeliverRemainsToBier");
                if (deliverJobDef != null)
                {
                    return JobMaker.MakeJob(deliverJobDef, c.RemainsThing, c.Bier);
                }
            }

            // Stage 4 (ReturnToFaction): Representative picks up corpse/urn from Bier after vigil
            if (c.Stage == FuneralCeremonyStage.PostVigilDisposition
                && c.Disposition == FuneralBodyDisposition.ReturnToFaction
                && !c.RemainsPickedUpOrHandled
                && pawn == c.Representative
                && c.RemainsThing != null && c.RemainsThing.Spawned)
            {
                pickUpJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_PickUpFuneralRemains");
                if (pickUpJobDef != null)
                {
                    return JobMaker.MakeJob(pickUpJobDef, c.RemainsThing);
                }
            }

            // Stages 1..4: Gather inside the Funeral Hall and sit on Chapel Pews facing the Bier
            if (c.Stage == FuneralCeremonyStage.PreparingBody
                || c.Stage == FuneralCeremonyStage.WaitingForAttendees
                || c.Stage == FuneralCeremonyStage.VigilInProgress
                || c.Stage == FuneralCeremonyStage.PostVigilDisposition)
            {
                vigilJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_AttendFuneralVigil");
                if (vigilJobDef != null)
                {
                    Room room = c.Bier.GetRoom();
                    IntVec3 seat = HospitalSanctuaryUtility.FindFreeSeatCellInRoom(room, pawn.Map, pawn);
                    if (!seat.IsValid)
                    {
                        seat = CellFinder.RandomClosewalkCellNear(c.Bier.Position, pawn.Map, 3);
                    }
                    return JobMaker.MakeJob(vigilJobDef, c.Bier, seat);
                }
            }

            // Stage 5 (Post-Funeral Reception): buy snacks from Vending Machines or pray in the Chapel!
            // Skip if this pawn is currently carrying the deceased corpse in their arms so they never drop it!
            if (c.Stage == FuneralCeremonyStage.PostFuneralReception && !(pawn.carryTracker?.CarriedThing is Corpse))
            {
                if (Rand.Chance(0.42f))
                {
                    Building_HospitalVendingMachine vm = JobGiver_HospitalWaitingAndRehab.FindUsableVendingMachine(pawn);
                    JobDef vmJob = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_UseVendingMachine");
                    if (vm != null && vmJob != null)
                    {
                        return JobMaker.MakeJob(vmJob, vm);
                    }
                }
                if (HospitalSanctuaryUtility.IsEnabled && Rand.Chance(0.42f))
                {
                    Job pray = HospitalSanctuaryUtility.TryMakePrayJob(pawn);
                    if (pray != null) return pray;
                }
            }

            return null;
        }
    }

    // --- FUNERAL MANAGER (State Machine + Periodic Faction Rental Offers) ---

    public class HospitalFuneralManager : IExposable
    {
        public int NextRentalOfferTick = -1;
        public int TotalFuneralsHeld;
        public int TotalRentalsCompleted;
        public HospitalFuneralCeremony ActiveCeremony;

        public bool HasActiveCeremony => ActiveCeremony != null && ActiveCeremony.IsActive;

        public void Tick(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null) return;

            if (HasActiveCeremony)
            {
                TickActiveCeremony(map, hospital);
            }

            if (!HospitalFuneralUtility.IsRentalsEnabled || !hospital.openForBusiness) return;

            int now = Find.TickManager.TicksGame;
            int intervalTicks = Mathf.Max(2, HospitalMod.Settings.FuneralRentalIntervalDays) * GenDate.TicksPerDay;
            if (NextRentalOfferTick < 0)
            {
                NextRentalOfferTick = now + intervalTicks;
                return;
            }

            if (now >= NextRentalOfferTick && !HasActiveCeremony)
            {
                NextRentalOfferTick = now + intervalTicks;
                TrySendRentalOffer(map, hospital, force: false);
            }
        }

        public void TickActiveCeremony(Map map, HospitalMapComponent hospital)
        {
            HospitalFuneralCeremony c = ActiveCeremony;
            if (c == null || !c.IsActive) return;

            if (c.Bier == null || !c.Bier.Spawned)
            {
                FinishCeremony(map, hospital, aborted: true);
                return;
            }

            int now = Find.TickManager.TicksGame;
            int ticksInStage = now - c.StageStartTick;

            switch (c.Stage)
            {
                case FuneralCeremonyStage.PreparingBody:
                {
                    bool bodyReady = c.IsRemainsOnBier() || c.RemainsThing == null || c.RemainsThing.Destroyed;
                    if (!bodyReady && !c.IsRental && c.RemainsThing != null && c.RemainsThing.Spawned)
                    {
                        TryDispatchStaffJob(map, hospital, "Hospital_CarryCorpseToBier", c.RemainsThing, c.Bier, null);
                    }
                    // Safety timeout (4 in-game hours) so ceremony never hangs forever if path is blocked
                    if (bodyReady || ticksInStage > GenDate.TicksPerHour * 4)
                    {
                        c.Stage = FuneralCeremonyStage.WaitingForAttendees;
                        c.StageStartTick = now;
                    }
                    break;
                }

                case FuneralCeremonyStage.WaitingForAttendees:
                {
                    bool bodyReady = c.IsRemainsOnBier() || c.RemainsThing == null || c.RemainsThing.Destroyed;
                    bool attendeesReady = c.AreAttendeesInFuneralRoom(map);
                    if ((bodyReady && attendeesReady) || ticksInStage > GenDate.TicksPerHour * 3)
                    {
                        c.Stage = FuneralCeremonyStage.VigilInProgress;
                        c.StageStartTick = now;
                        c.VigilEndTick = now + 2600; // ~1 in-game hour of solemn seated vigil
                        Messages.Message(
                            "HospitalFuneralVigilStartedMsg".Translate(c.DeceasedName, c.ClientFaction?.Name ?? ""),
                            new LookTargets(c.Bier),
                            MessageTypeDefOf.NeutralEvent);
                    }
                    break;
                }

                case FuneralCeremonyStage.VigilInProgress:
                {
                    if (now >= c.VigilEndTick)
                    {
                        if (!c.VigilRewardsGranted)
                        {
                            c.VigilRewardsGranted = true;
                            GrantVigilRewards(map, hospital, c);
                        }
                        c.Stage = FuneralCeremonyStage.PostVigilDisposition;
                        c.StageStartTick = now;
                        if (c.RemainsThing != null && c.RemainsThing.Spawned)
                        {
                            c.RemainsThing.SetForbidden(false, warnOnFail: false);
                        }

                        if (c.Disposition == FuneralBodyDisposition.KeepForLocalBurial
                            || c.RemainsThing == null || c.RemainsThing.Destroyed)
                        {
                            c.RemainsPickedUpOrHandled = true;
                        }
                        else if (c.Disposition == FuneralBodyDisposition.CremateAtHospital
                            && HospitalFuneralUtility.FindUsableCrematorium(map) == null)
                        {
                            // Fallback if no powered Crematorium exists on map: prepare urn cleanly on the bier
                            Messages.Message("HospitalFuneralNoCrematoriumFallbackMsg".Translate(), c.Bier, MessageTypeDefOf.CautionInput);
                            if (c.RemainsThing is Corpse corpse && !corpse.Destroyed)
                            {
                                FleckMaker.ThrowSmoke(corpse.DrawPos, map, 1.4f);
                                corpse.Destroy(DestroyMode.Vanish);
                            }
                            ThingDef urnDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_FuneralUrn");
                            if (urnDef != null && c.Representative != null && !c.Representative.Dead)
                            {
                                Thing urn = ThingMaker.MakeThing(urnDef);
                                c.Representative.inventory?.innerContainer?.TryAdd(urn);
                            }
                            c.RemainsPickedUpOrHandled = true;
                        }
                    }
                    break;
                }

                case FuneralCeremonyStage.PostVigilDisposition:
                {
                    if (!c.RemainsPickedUpOrHandled
                        && c.Disposition == FuneralBodyDisposition.ReturnToFaction
                        && c.RemainsThing != null && c.RemainsThing.Spawned
                        && c.Representative != null && !c.Representative.Dead && c.Representative.Spawned)
                    {
                        JobDef pickDef = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_PickUpFuneralRemains");
                        if (pickDef != null && c.Representative.CurJobDef != pickDef)
                        {
                            Job pickJob = JobMaker.MakeJob(pickDef, c.RemainsThing);
                            pickJob.count = 1;
                            c.Representative.jobs?.TryTakeOrderedJob(pickJob, JobTag.MiscWork);
                        }
                    }

                    if (!c.RemainsPickedUpOrHandled
                        && c.Disposition == FuneralBodyDisposition.CremateAtHospital
                        && c.RemainsThing is Corpse corpse && corpse.Spawned)
                    {
                        corpse.SetForbidden(false, warnOnFail: false);
                        Building crematorium = HospitalFuneralUtility.FindUsableCrematorium(map);
                        if (crematorium != null)
                        {
                            TryDispatchStaffJob(map, hospital, "Hospital_CremateAndDeliverUrn", corpse, crematorium, c.Representative);
                        }
                    }

                    bool cremationInProgress = false;
                    if (!c.RemainsPickedUpOrHandled && c.Disposition == FuneralBodyDisposition.CremateAtHospital)
                    {
                        foreach (Pawn col in map.mapPawns.FreeColonistsSpawned)
                        {
                            if (col?.CurJobDef?.defName == "Hospital_CremateAndDeliverUrn")
                            {
                                cremationInProgress = true;
                                break;
                            }
                        }
                    }

                    if (c.RemainsPickedUpOrHandled || (!cremationInProgress && ticksInStage > GenDate.TicksPerHour * 5))
                    {
                        // Guarantee clean map if cremation timed out due to unreachable path
                        if (!c.RemainsPickedUpOrHandled && c.Disposition == FuneralBodyDisposition.CremateAtHospital && c.RemainsThing != null && !c.RemainsThing.Destroyed)
                        {
                            if (c.RemainsThing.Spawned) FleckMaker.ThrowSmoke(c.RemainsThing.DrawPos, map, 1.4f);
                            c.RemainsThing.Destroy(DestroyMode.Vanish);
                            ThingDef urnDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_FuneralUrn");
                            if (urnDef != null && c.Representative != null && !c.Representative.Dead)
                            {
                                c.Representative.inventory?.innerContainer?.TryAdd(ThingMaker.MakeThing(urnDef));
                            }
                            c.RemainsPickedUpOrHandled = true;
                        }
                        c.Stage = FuneralCeremonyStage.PostFuneralReception;
                        c.StageStartTick = now;
                        c.ReceptionEndTick = now + 1800; // Time to visit Vending Machines & Sanctuary
                    }
                    break;
                }

                case FuneralCeremonyStage.PostFuneralReception:
                {
                    if (now >= c.ReceptionEndTick)
                    {
                        FinishCeremony(map, hospital, aborted: false);
                    }
                    break;
                }
            }
        }

        private static void TryDispatchStaffJob(Map map, HospitalMapComponent hospital, string jobDefName, Thing targetA, Thing targetB, Pawn targetC)
        {
            if (map == null || targetA == null || !targetA.Spawned || targetB == null || !targetB.Spawned) return;
            JobDef jDef = DefDatabase<JobDef>.GetNamedSilentFail(jobDefName);
            if (jDef == null) return;

            // Already being executed by a colonist?
            foreach (Pawn col in map.mapPawns.FreeColonistsSpawned)
            {
                if (col?.CurJobDef == jDef) return;
            }

            // Pick best available colonist (prefer Receptionist/Janitor, fallback to any idle/non-critical colonist)
            Pawn preferred = null;
            Pawn fallback = null;
            foreach (Pawn col in map.mapPawns.FreeColonistsSpawned)
            {
                if (col == null || col.Dead || col.Downed || col.Drafted || col.InMentalState || !col.Awake()) continue;
                if (col.WorkTagIsDisabled(WorkTags.Hauling)) continue;
                if (!col.CanReserveAndReach(targetA, PathEndMode.ClosestTouch, Danger.Some)) continue;
                if (!col.CanReach(targetB, PathEndMode.Touch, Danger.Some)) continue;

                // Don't interrupt active doctors tending/operating
                if (col.CurJobDef == JobDefOf.TendPatient || col.CurJobDef == JobDefOf.DoBill) continue;

                if (HospitalFuneralUtility.IsPreferredFuneralAttendant(col, hospital))
                {
                    preferred ??= col;
                }
                else
                {
                    fallback ??= col;
                }
            }

            Pawn chosen = preferred ?? fallback;
            if (chosen == null) return;

            Job job = targetC != null
                ? JobMaker.MakeJob(jDef, targetA, targetB, targetC)
                : JobMaker.MakeJob(jDef, targetA, targetB);
            job.count = 1;
            chosen.jobs?.TryTakeOrderedJob(job, JobTag.MiscWork);
        }

        private void GrantVigilRewards(Map map, HospitalMapComponent hospital, HospitalFuneralCeremony c)
        {
            if (c.IsRental)
            {
                float bonusMult = 1f;
                Room room = c.Bier?.GetRoom();
                if (room != null && !room.PsychologicallyOutdoors)
                {
                    float imp = room.GetStat(RoomStatDefOf.Impressiveness);
                    if (imp >= 70f) bonusMult += 0.25f;
                    else if (imp >= 40f) bonusMult += 0.12f;
                }

                if (HospitalSanctuaryUtility.IsEnabled)
                {
                    List<SanctuaryRoomSummary> sanctuaries = HospitalSanctuaryUtility.ScanSanctuaryRooms(map);
                    bool exactIdeoMatch = false;
                    bool hasEcumenical = false;
                    Ideo clientIdeo = ModsConfig.IdeologyActive ? c.ClientFaction?.ideos?.PrimaryIdeo : null;
                    for (int i = 0; i < sanctuaries.Count; i++)
                    {
                        if (sanctuaries[i].Kind == SanctuaryRoomKind.IdeologicalShrine && clientIdeo != null && sanctuaries[i].ShrineIdeo == clientIdeo)
                            exactIdeoMatch = true;
                        else if (sanctuaries[i].Kind == SanctuaryRoomKind.EcumenicalChapel)
                            hasEcumenical = true;
                    }
                    if (exactIdeoMatch) bonusMult += 0.25f;
                    else if (hasEcumenical) bonusMult += 0.12f;
                }

                int totalPayout = Mathf.RoundToInt(c.Fee * bonusMult);
                HospitalRoyaltyUtility.DeliverSilverToHospital(map, hospital, totalPayout, c.ClientFaction);
                int goodwillGain = bonusMult >= 1.25f ? 5 : 3;
                if (c.ClientFaction != null && !c.ClientFaction.IsPlayer)
                {
                    c.ClientFaction.TryAffectGoodwillWith(Faction.OfPlayer, goodwillGain, false);
                }
                hospital.Reputation?.DebugAddXp(20, "HospitalFuneralRentalXpLog".Translate(c.ClientFaction?.Name ?? "Faction"), map);
                TotalRentalsCompleted++;

                Messages.Message(
                    "HospitalFuneralRentalCompletedMsg".Translate(c.ClientFaction?.Name ?? "Faction", totalPayout, goodwillGain),
                    c.Bier,
                    MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                int goodwillRecovery = ModsConfig.IdeologyActive ? 5 : 4;
                if (c.Bier?.GetRoom() != null && c.Bier.GetRoom().GetStat(RoomStatDefOf.Impressiveness) >= 50f)
                {
                    goodwillRecovery += 2;
                }
                if (c.ClientFaction != null && !c.ClientFaction.IsPlayer)
                {
                    c.ClientFaction.TryAffectGoodwillWith(Faction.OfPlayer, goodwillRecovery, false);
                }

                int calmed = 0;
                if (hospital.Companions != null)
                {
                    foreach (var kv in hospital.Companions)
                    {
                        Pawn comp = kv.Key;
                        CompanionData cdata = kv.Value;
                        if (comp == null || comp.Dead || cdata == null) continue;
                        if (c.Attendees.Contains(comp))
                        {
                            cdata.InGriefOutburst = false;
                            if (comp.InMentalState) comp.MentalState.RecoverFromState();
                            HospitalVisualOverlay.TryEmitBubble(comp, HospitalBubbleType.Funeral, bypassCooldown: true);
                            calmed++;
                        }
                    }
                }

                if (c.FreeCharity)
                {
                    if (hospital.Reputation != null)
                    {
                        hospital.Reputation.AltruismScore += 4f;
                        hospital.Reputation.DebugAddXp(18, "HospitalFuneralXpLog".Translate(), map);
                    }
                }
                else if (c.Fee > 0)
                {
                    HospitalRoyaltyUtility.DeliverSilverToHospital(map, hospital, c.Fee, c.ClientFaction);
                    if (hospital.Reputation != null)
                    {
                        hospital.Reputation.CorporateScore += 3f;
                        hospital.Reputation.DebugAddXp(12, "HospitalFuneralXpLog".Translate(), map);
                    }
                }

                TotalFuneralsHeld++;
                string dispLabel = $"HospitalFuneralDisposition_{c.Disposition}".Translate();
                Messages.Message(
                    c.FreeCharity
                        ? "HospitalFuneralHeldFreeMsg".Translate(c.DeceasedName, goodwillRecovery, dispLabel, calmed)
                        : "HospitalFuneralHeldPaidMsg".Translate(c.DeceasedName, c.Fee, goodwillRecovery, dispLabel, calmed),
                    c.Bier,
                    MessageTypeDefOf.PositiveEvent);
            }
        }

        private void FinishCeremony(Map map, HospitalMapComponent hospital, bool aborted)
        {
            if (ActiveCeremony == null) return;

            // Release companions so they can depart cleanly after the funeral
            if (hospital.Companions != null)
            {
                foreach (var kv in hospital.Companions)
                {
                    if (kv.Key != null && kv.Value != null && ActiveCeremony.Attendees.Contains(kv.Key))
                    {
                        kv.Value.ShouldLeave = true;
                    }
                }
            }

            ActiveCeremony.Stage = FuneralCeremonyStage.Finished;
            ActiveCeremony = null;
        }

        public void StartPatientFuneralCeremony(Map map, HospitalMapComponent hospital, Pawn deceased, Faction faction, Building bier, bool freeCharity, int fee, FuneralBodyDisposition disposition)
        {
            if (map == null || hospital == null || bier == null || !bier.Spawned) return;
            if (HasActiveCeremony) return;

            Corpse corpse = deceased?.Corpse;
            // If triggered on a living mock pawn in Dev Mode, ensure a real Corpse exists so staff physically carry it!
            if ((corpse == null || corpse.Destroyed) && deceased != null && !deceased.Dead)
            {
                IntVec3 spawnLoc = CellFinder.RandomClosewalkCellNear(bier.Position, map, 12);
                if (!deceased.Spawned) GenSpawn.Spawn(deceased, spawnLoc, map);
                deceased.Kill(null);
                corpse = deceased.Corpse;
            }
            if (corpse != null && corpse.Spawned)
            {
                corpse.SetForbidden(false, warnOnFail: false);
            }

            List<Pawn> attendees = new List<Pawn>();
            Pawn rep = null;

            // Gather existing living companions of the deceased patient
            if (hospital.Companions != null)
            {
                foreach (var kv in hospital.Companions)
                {
                    Pawn comp = kv.Key;
                    CompanionData cdata = kv.Value;
                    if (comp == null || comp.Dead || !comp.Spawned || cdata == null) continue;
                    if (deceased == null || cdata.Patient == deceased)
                    {
                        cdata.ShouldLeave = false;
                        cdata.LeaveAfterTick = -1;
                        cdata.InGriefOutburst = false;
                        if (comp.InMentalState) comp.MentalState.RecoverFromState();
                        attendees.Add(comp);
                        rep ??= comp;
                    }
                }
            }

            // Spawn 2 faction family/mourners who arrive to attend the vigil & visit vending machines afterward
            List<Pawn> newMourners = new List<Pawn>();
            if (faction != null && !faction.IsPlayer)
            {
                int extraCount = attendees.Count == 0 ? 3 : 2;
                if (!RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 entryCell, map, CellFinder.EdgeRoadChance_Friendly))
                {
                    entryCell = DropCellFinder.TradeDropSpot(map);
                }
                for (int i = 0; i < extraCount; i++)
                {
                    PawnKindDef kind = faction.RandomPawnKind() ?? PawnKindDefOf.SpaceRefugee;
                    Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                        kind, faction, PawnGenerationContext.NonPlayer, map.Tile,
                        forceGenerateNewPawn: true, allowDead: false, allowDowned: false, canGeneratePawnRelations: false, allowAddictions: false));
                    if (p == null) continue;
                    GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(entryCell, map, 3), map);
                    newMourners.Add(p);
                    attendees.Add(p);
                    rep ??= p;
                }
            }

            ActiveCeremony = new HospitalFuneralCeremony
            {
                Stage = FuneralCeremonyStage.PreparingBody,
                IsRental = false,
                FreeCharity = freeCharity,
                Fee = fee,
                Disposition = disposition,
                ClientFaction = faction,
                Bier = bier,
                RemainsThing = corpse,
                Representative = rep,
                Attendees = attendees,
                DeceasedName = deceased?.LabelShortCap ?? "Patient",
                StageStartTick = Find.TickManager.TicksGame
            };

            if (newMourners.Count > 0 && faction != null)
            {
                LordMaker.MakeNewLord(faction, new LordJob_FuneralProcession(bier.Position), map, newMourners);
            }

            Messages.Message(
                "HospitalFuneralPreparingMsg".Translate(ActiveCeremony.DeceasedName, attendees.Count),
                new LookTargets(bier),
                MessageTypeDefOf.NeutralEvent);
        }

        public bool TrySendRentalOffer(Map map, HospitalMapComponent hospital, bool force = false)
        {
            if (map == null || hospital == null) return false;
            if (!force && !HospitalFuneralUtility.IsRentalsEnabled) return false;
            if (HasActiveCeremony) return false;

            Building bier = HospitalFuneralUtility.FindBestFuneralBier(map);
            if (bier == null) return false;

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

        public void StartRentalProcession(Map map, HospitalMapComponent hospital, Faction faction, Building bier, int baseFee, int visitorCount, bool includeCremationService)
        {
            if (map == null || faction == null || bier == null || !bier.Spawned) return;
            if (HasActiveCeremony) return;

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
                    kind, faction, PawnGenerationContext.NonPlayer, map.Tile,
                    forceGenerateNewPawn: true, allowDead: false, allowDowned: false, canGeneratePawnRelations: false, allowAddictions: false));
                if (p == null) continue;
                GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(entryCell, map, 3), map);
                visitors.Add(p);
            }

            if (visitors.Count == 0) return;

            Pawn rep = visitors[0];
            Thing remains = null;
            string deceasedName = faction.Name;

            // Bring a real Corpse (always for cremation service, or 65% otherwise) or a Memorial Urn
            bool bringCorpse = includeCremationService || Rand.Chance(0.65f);
            if (bringCorpse)
            {
                PawnKindDef kind = faction.RandomPawnKind() ?? PawnKindDefOf.SpaceRefugee;
                Pawn deadMember = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    kind, faction, PawnGenerationContext.NonPlayer, map.Tile,
                    forceGenerateNewPawn: true, allowDead: true, allowDowned: false, canGeneratePawnRelations: false, allowAddictions: false));
                if (deadMember != null)
                {
                    if (!deadMember.Dead)
                    {
                        GenSpawn.Spawn(deadMember, rep.Position, map);
                        deadMember.Kill(null);
                    }
                    deceasedName = deadMember.LabelShortCap;
                    if (deadMember.Corpse != null)
                    {
                        remains = deadMember.Corpse;
                        if (remains.Spawned) remains.DeSpawn();
                        rep.carryTracker?.TryStartCarry(remains, 1);
                    }
                }
            }
            else
            {
                ThingDef urnDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_FuneralUrn");
                if (urnDef != null)
                {
                    remains = ThingMaker.MakeThing(urnDef);
                    rep.inventory?.innerContainer?.TryAdd(remains);
                }
            }

            ActiveCeremony = new HospitalFuneralCeremony
            {
                Stage = FuneralCeremonyStage.PreparingBody,
                IsRental = true,
                FreeCharity = false,
                Fee = baseFee,
                Disposition = includeCremationService ? FuneralBodyDisposition.CremateAtHospital : FuneralBodyDisposition.ReturnToFaction,
                ClientFaction = faction,
                Bier = bier,
                RemainsThing = remains,
                Representative = rep,
                Attendees = new List<Pawn>(visitors),
                DeceasedName = deceasedName,
                StageStartTick = Find.TickManager.TicksGame
            };

            LordMaker.MakeNewLord(faction, new LordJob_FuneralProcession(bier.Position), map, visitors);

            Messages.Message(
                "HospitalFuneralRentalArrivedMsg".Translate(faction.Name, visitors.Count),
                new LookTargets(rep),
                MessageTypeDefOf.PositiveEvent);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref NextRentalOfferTick, "nextRentalOfferTick", -1);
            Scribe_Values.Look(ref TotalFuneralsHeld, "totalFuneralsHeld", 0);
            Scribe_Values.Look(ref TotalRentalsCompleted, "totalRentalsCompleted", 0);
            Scribe_Deep.Look(ref ActiveCeremony, "activeCeremony");
        }
    }

    /// <summary>
    /// Centers and rotates corpses lying on a Hospital Funeral Bier so they rest neatly
    /// along the bier with their head on the pillow (and survive save/load).
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(PawnRenderer), nameof(PawnRenderer.RenderPawnAt))]
    public static class FuneralBierCorpseRender_Patch
    {
        [HarmonyLib.HarmonyPrefix]
        public static void Prefix(Pawn ___pawn, ref Vector3 drawLoc)
        {
            if (___pawn == null || !___pawn.Dead) return;
            Corpse corpse = ___pawn.Corpse;
            if (corpse == null || !corpse.Spawned) return;
            Building bier = HospitalFuneralUtility.FindFuneralBierUnderCorpse(corpse);
            if (bier == null) return;

            Vector3 center = bier.TrueCenter();
            drawLoc.x = center.x;
            drawLoc.z = center.z;
            ___pawn.Rotation = Rot4.South;
            if (___pawn.Drawer?.renderer?.wiggler != null)
            {
                ___pawn.Drawer.renderer.wiggler.downedAngle = HospitalFuneralUtility.GetBierCorpseAngle(bier.Rotation);
            }
        }
    }

    /// <summary>
    /// Prevents vanilla hauling / corpse-dumping / PickUpAndHaul colonists from taking a corpse
    /// off the Funeral Bier while a hospital funeral ceremony is preparing, waiting, or in vigil,
    /// without needing to mark the corpse as Forbidden (no ugly red X).
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(HaulAIUtility), nameof(HaulAIUtility.PawnCanAutomaticallyHaulFast))]
    public static class FuneralBierCorpseProtectHaul_Patch
    {
        [HarmonyLib.HarmonyPostfix]
        public static void Postfix(Pawn p, Thing t, ref bool __result)
        {
            if (!__result || t == null || t.Map == null) return;
            HospitalMapComponent hospital = t.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Funerals?.ActiveCeremony != null && hospital.Funerals.ActiveCeremony.ProtectsRemains(t))
            {
                __result = false;
            }
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(WorkGiver_HaulCorpses), nameof(WorkGiver_HaulCorpses.JobOnThing))]
    public static class FuneralBierCorpseProtectHaulCorpses_Patch
    {
        [HarmonyLib.HarmonyPrefix]
        public static bool Prefix(Thing t, ref Job __result)
        {
            if (t == null || t.Map == null) return true;
            HospitalMapComponent hospital = t.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.Funerals?.ActiveCeremony != null && hospital.Funerals.ActiveCeremony.ProtectsRemains(t))
            {
                __result = null;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Soft-forbids the funeral corpse to all non-funeral colony jobs (including PickUpAndHaul,
    /// HarvestOrgansPostMortem, vanilla bills, etc.) during Waiting &amp; Vigil without showing a red X.
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(ForbidUtility), nameof(ForbidUtility.IsForbidden), typeof(Thing), typeof(Pawn))]
    public static class FuneralBierCorpseSoftForbid_Patch
    {
        [HarmonyLib.HarmonyPostfix]
        public static void Postfix(Thing t, Pawn pawn, ref bool __result)
        {
            if (__result || t == null || pawn == null || t.Map == null) return;
            if (pawn.Faction != Faction.OfPlayer) return;
            HospitalMapComponent hospital = t.Map.GetComponent<HospitalMapComponent>();
            HospitalFuneralCeremony c = hospital?.Funerals?.ActiveCeremony;
            if (c == null || !c.ProtectsRemains(t)) return;

            // Allow our own funeral staff jobs to touch the corpse
            string curJob = pawn.CurJobDef?.defName;
            if (curJob == "Hospital_CarryCorpseToBier" || curJob == "Hospital_CremateAndDeliverUrn") return;

            // Block every other colonist job while waiting for attendees, during vigil, or awaiting pickup
            if (c.Stage == FuneralCeremonyStage.WaitingForAttendees
                || c.Stage == FuneralCeremonyStage.VigilInProgress
                || (c.Stage == FuneralCeremonyStage.PreparingBody && c.IsRemainsOnBier())
                || (c.Stage == FuneralCeremonyStage.PostVigilDisposition && c.Disposition != FuneralBodyDisposition.KeepForLocalBurial))
            {
                __result = true;
            }
        }
    }
}
