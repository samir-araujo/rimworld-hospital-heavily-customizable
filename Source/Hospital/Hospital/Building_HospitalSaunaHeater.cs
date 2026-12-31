using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Interactive Sauna Heater: maintains a decaying SteamLevel (0..1) that emits visible steam/smoke
    /// flecks and pushes heat into the Sauna room. Walking patients, companions, or colonists can
    /// pour water on the hot stones (Hospital_PourSaunaWater) to replenish steam and heat.
    /// </summary>
    public class Building_HospitalSaunaHeater : Building
    {
        public float SteamLevel = 0.65f;
        private int lastAutoPourCheckTick = -9999;

        public bool NeedsWater => SteamLevel < 0.45f;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref SteamLevel, "steamLevel", 0.65f);
        }

        public void PourWater(Pawn actor)
        {
            SteamLevel = 1f;
            if (Spawned && Map != null)
            {
                Vector3 pos = DrawPos;
                for (int i = 0; i < 4; i++)
                {
                    FleckMaker.ThrowSmoke(pos + new Vector3(Rand.Range(-0.35f, 0.35f), 0f, Rand.Range(-0.25f, 0.35f)), Map, Rand.Range(1.1f, 1.8f));
                }
                FleckMaker.ThrowAirPuffUp(pos, Map);
                MoteMaker.ThrowText(pos + new Vector3(0f, 0f, 0.5f), Map, "HospitalSaunaSteamFloat".Translate(), new Color(0.85f, 0.94f, 1f));
            }

            if (actor?.needs?.joy != null)
            {
                actor.needs.joy.GainJoy(0.22f, JoyKindDefOf.Meditative);
            }
            ThoughtDef saunaThought = DefDatabase<ThoughtDef>.GetNamedSilentFail("Hospital_SaunaRelaxed");
            if (saunaThought != null && actor?.needs?.mood?.thoughts?.memories != null)
            {
                actor.needs.mood.thoughts.memories.TryGainMemory(saunaThought);
            }
        }

        public override void Tick()
        {
            base.Tick();
            if (!Spawned || Map == null) return;

            int ticks = Find.TickManager.TicksGame;
            if (ticks % 60 == 0)
            {
                if (SteamLevel > 0f)
                {
                    // Gradual steam dissipation (~4 minutes real-time at 1x)
                    SteamLevel = Mathf.Max(0f, SteamLevel - 0.0045f);

                    // Push heat proportional to steam level
                    GenTemperature.PushHeat(Position, Map, 16f * SteamLevel);

                    // Emit ambient sauna steam/smoke that fades as SteamLevel drops
                    if (SteamLevel > 0.08f && Rand.Chance(0.25f + SteamLevel * 0.65f))
                    {
                        Room room = this.GetRoom();
                        IntVec3 puffCell = Position;
                        if (room != null && !room.PsychologicallyOutdoors && Rand.Chance(0.65f))
                        {
                            // Pick a random cell in the sauna room so the steam fills the sauna softly
                            int tries = 0;
                            foreach (IntVec3 c in room.Cells)
                            {
                                if (tries++ > 20) break;
                                if (Rand.Chance(0.18f))
                                {
                                    puffCell = c;
                                    break;
                                }
                            }
                        }
                        float size = Mathf.Lerp(0.55f, 1.45f, SteamLevel);
                        FleckMaker.ThrowSmoke(puffCell.ToVector3Shifted(), Map, size);
                    }
                }
            }

            // Periodically invite a nearby walking patient or companion to pour water when steam is low
            if (NeedsWater && ticks - lastAutoPourCheckTick >= 600)
            {
                lastAutoPourCheckTick = ticks;
                TryDispatchWaterPourer();
            }
        }

        private void TryDispatchWaterPourer()
        {
            Room room = this.GetRoom();
            if (room == null || room.PsychologicallyOutdoors) return;

            HospitalMapComponent hospital = Map.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            JobDef pourJob = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_PourSaunaWater");
            if (pourJob == null) return;

            // Only invite recovering / VIP / Rehab patients who are already checked in and NOT needing urgent tend/bed,
            // or idle companions strolling the hospital (never newly arriving/wounded patients!)
            Pawn candidate = null;
            if (hospital.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    PatientData d = pair.Value;
                    if (p == null || d == null || d.Dismissed || p.Dead || p.Downed || !p.Spawned || p.Map != Map) continue;
                    if (!d.CheckedInAtReception || p.InBed() || d.RestraintState != RestraintState.None) continue;
                    if (d.Stage == PatientStage.Arriving || d.Stage == PatientStage.CriticalIcu || d.Stage == PatientStage.Surgery) continue;
                    if ((p.health?.HasHediffsNeedingTend() ?? false) || (p.health?.hediffSet?.BleedRateTotal ?? 0f) > 0.05f) continue;
                    if (!d.IsVip && d.Type != PatientType.Rehab && d.Stage != PatientStage.Recovery) continue;
                    if (p.CurJobDef == pourJob) return; // Someone is already on the way
                    if (p.CanReach(this, PathEndMode.Touch, Danger.None) && p.CanReserve(this))
                    {
                        candidate = p;
                        break;
                    }
                }
            }

            if (candidate == null && hospital.Companions != null)
            {
                foreach (var pair in hospital.Companions)
                {
                    Pawn c = pair.Key;
                    if (c == null || c.Dead || c.Downed || !c.Spawned || c.Map != Map) continue;
                    if (c.CurJobDef == pourJob) return;
                    if (c.CanReach(this, PathEndMode.Touch, Danger.None) && c.CanReserve(this))
                    {
                        candidate = c;
                        break;
                    }
                }
            }

            if (candidate != null)
            {
                Job relaxJob = HospitalSpaUtility.TryMakeSaunaRelaxJob(candidate) ?? JobMaker.MakeJob(pourJob, this);
                candidate.jobs?.TryTakeOrderedJob(relaxJob, JobTag.Misc);
            }
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            string steamStr = "HospitalSaunaInspectSteam".Translate(Mathf.RoundToInt(SteamLevel * 100f));
            if (NeedsWater)
            {
                steamStr += " (" + "HospitalSaunaNeedsWater".Translate() + ")";
            }
            string fx = "HospitalSaunaEffectsHint".Translate();
            string combined = steamStr + "\n" + fx;
            return string.IsNullOrEmpty(baseStr) ? combined : baseStr + "\n" + combined;
        }
    }

    /// <summary>
    /// Enables ambulatory patients (waiting/recovering/VIP/Rehab) and companions to physically
    /// step inside the Hydrotherapy Hot Tub or Ofuro Bath, or sit on benches inside the Sauna,
    /// relaxing for several seconds before gaining mood/joy bonuses.
    /// </summary>
    public static class HospitalSpaUtility
    {
        private static JobDef spaJobDef;
        private static JobDef saunaJobDef;
        private static ThoughtDef spaThoughtDef;
        private static ThoughtDef saunaThoughtDef;

        public static Job TryMakeSpaOrSaunaJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Downed || pawn.InMentalState) return null;
            if ((pawn.health?.HasHediffsNeedingTend() ?? false) || (pawn.health?.hediffSet?.BleedRateTotal ?? 0f) > 0.05f)
            {
                return null;
            }

            // Pick randomly whether to try Spa first or Sauna first so both rooms get lively traffic
            if (Rand.Bool)
            {
                return TryMakeSpaBathJob(pawn) ?? TryMakeSaunaRelaxJob(pawn);
            }
            return TryMakeSaunaRelaxJob(pawn) ?? TryMakeSpaBathJob(pawn);
        }

        public static Job TryMakeSpaBathJob(Pawn pawn)
        {
            if (pawn?.Map == null) return null;
            spaJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_UseSpaBath");
            if (spaJobDef == null) return null;

            List<Building> tubs = new List<Building>();
            List<Building> all = pawn.Map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < all.Count; i++)
            {
                Building b = all[i];
                if (b == null || !b.Spawned || b.IsBurning()) continue;
                if (b.def.defName == "Hospital_HotTub" || b.def.defName == "Hospital_OfuroBath")
                {
                    tubs.Add(b);
                }
            }
            if (tubs.Count == 0) return null;

            tubs.Shuffle();
            for (int i = 0; i < tubs.Count; i++)
            {
                Building tub = tubs[i];
                List<IntVec3> freeCells = new List<IntVec3>();
                foreach (IntVec3 c in tub.OccupiedRect())
                {
                    if (!c.InBounds(pawn.Map) || !c.Standable(pawn.Map)) continue;
                    if (!pawn.CanReach(c, PathEndMode.OnCell, Danger.None)) continue;
                    if (IsCellOccupiedOrReserved(c, pawn.Map, pawn)) continue;
                    freeCells.Add(c);
                }
                if (freeCells.Count > 0)
                {
                    IntVec3 chosenCell = freeCells.RandomElement();
                    return JobMaker.MakeJob(spaJobDef, tub, chosenCell);
                }
            }
            return null;
        }

        public static Job TryMakeSaunaRelaxJob(Pawn pawn)
        {
            if (pawn?.Map == null) return null;
            saunaJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_RelaxInSauna");
            if (saunaJobDef == null) return null;

            List<Building> all = pawn.Map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < all.Count; i++)
            {
                if (!(all[i] is Building_HospitalSaunaHeater heater) || !heater.Spawned || heater.IsBurning()) continue;
                Room room = heater.GetRoom();
                if (room == null || room.PsychologicallyOutdoors) continue;

                IntVec3 seat = HospitalSanctuaryUtility.FindFreeSeatCellInRoom(room, pawn.Map, pawn);
                if (!seat.IsValid)
                {
                    seat = CellFinder.RandomClosewalkCellNear(heater.Position, pawn.Map, 2);
                }
                if (seat.IsValid && pawn.CanReach(seat, PathEndMode.OnCell, Danger.None))
                {
                    return JobMaker.MakeJob(saunaJobDef, heater, seat);
                }
            }
            return null;
        }

        private static bool IsCellOccupiedOrReserved(IntVec3 cell, Map map, Pawn seeker)
        {
            List<Thing> list = map.thingGrid.ThingsListAtFast(cell);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is Pawn p && p != seeker && !p.Dead) return true;
            }
            return map.reservationManager.IsReservedByAnyoneOf(cell, seeker.Faction);
        }

        public static void ApplySpaRelaxedBonus(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return;
            spaThoughtDef ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("Hospital_SpaRelaxed");
            if (spaThoughtDef != null && pawn.needs?.mood?.thoughts?.memories != null)
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(spaThoughtDef);
            }
            if (pawn.needs?.joy != null)
            {
                pawn.needs.joy.GainJoy(0.28f, JoyKindDefOf.Meditative);
            }
            Hospital.Utilities.HospitalVisualOverlay.TryEmitBubble(pawn, Hospital.Utilities.HospitalBubbleType.Beauty, bypassCooldown: true);
        }

        public static void ApplySaunaRelaxedBonus(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return;
            saunaThoughtDef ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("Hospital_SaunaRelaxed");
            if (saunaThoughtDef != null && pawn.needs?.mood?.thoughts?.memories != null)
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(saunaThoughtDef);
            }
            if (pawn.needs?.joy != null)
            {
                pawn.needs.joy.GainJoy(0.24f, JoyKindDefOf.Meditative);
            }
            Hospital.Utilities.HospitalVisualOverlay.TryEmitBubble(pawn, Hospital.Utilities.HospitalBubbleType.Happy, bypassCooldown: true);
        }
    }

    public class JobDriver_UseSpaBath : JobDriver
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

            Toil soak = ToilMaker.MakeToil("HospitalSoakInSpaBath");
            soak.initAction = delegate
            {
                pawn.pather?.StopDead();
            };
            soak.tickAction = delegate
            {
                pawn.pather?.StopDead();
                if (pawn.IsHashIntervalTick(55) && Map != null)
                {
                    FleckMaker.ThrowAirPuffUp(pawn.DrawPos, Map);
                }
                if (pawn.IsHashIntervalTick(160) && Map != null)
                {
                    FleckMaker.ThrowSmoke(pawn.DrawPos, Map, 0.7f);
                }
                if (pawn.needs?.joy != null)
                {
                    pawn.needs.joy.GainJoy(0.0005f, JoyKindDefOf.Meditative);
                }
            };
            soak.defaultCompleteMode = ToilCompleteMode.Delay;
            soak.defaultDuration = Rand.RangeInclusive(500, 720);
            soak.AddFinishAction(delegate
            {
                if (pawn != null && !pawn.Dead && pawn.Spawned)
                {
                    HospitalSpaUtility.ApplySpaRelaxedBonus(pawn);
                }
            });
            yield return soak;
        }
    }

    public class JobDriver_RelaxInSauna : JobDriver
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

            Toil relax = ToilMaker.MakeToil("HospitalRelaxInSauna");
            relax.initAction = delegate
            {
                pawn.pather?.StopDead();
                pawn.rotationTracker?.FaceTarget(TargetA);
                if (TargetA.Thing is Building_HospitalSaunaHeater heater && heater.NeedsWater)
                {
                    heater.PourWater(pawn);
                }
            };
            relax.tickAction = delegate
            {
                pawn.pather?.StopDead();
                pawn.rotationTracker?.FaceTarget(TargetA);
                if (pawn.needs?.joy != null)
                {
                    pawn.needs.joy.GainJoy(0.00045f, JoyKindDefOf.Meditative);
                }
            };
            relax.handlingFacing = true;
            relax.defaultCompleteMode = ToilCompleteMode.Delay;
            relax.defaultDuration = Rand.RangeInclusive(500, 720);
            relax.AddFinishAction(delegate
            {
                if (pawn != null && !pawn.Dead && pawn.Spawned)
                {
                    HospitalSpaUtility.ApplySaunaRelaxedBonus(pawn);
                }
            });
            yield return relax;
        }
    }
}
