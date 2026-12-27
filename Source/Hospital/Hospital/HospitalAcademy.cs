using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Hospital
{
    public enum AcademyRole
    {
        None = 0,
        Mentor = 1,
        Resident = 2
    }

    public class HospitalAcademy : IExposable
    {
        public const int TrainingSoftCapLevel = 12;
        public const int WorkshopCostSilver = 400;
        public const int WorkshopCooldownTicks = 7 * 60000;
        public const int ExchangeCooldownTicks = 7 * 60000;

        public List<Pawn> Mentors = new List<Pawn>();
        public List<Pawn> Residents = new List<Pawn>();
        public int LastWorkshopTick = -1;
        public int LastExchangeTick = -1;

        public static bool IsEnabled => HospitalMod.Settings.EnableMedicalAcademy;

        public void ExposeData()
        {
            Scribe_Collections.Look(ref Mentors, "mentors", LookMode.Reference);
            Scribe_Collections.Look(ref Residents, "residents", LookMode.Reference);
            Scribe_Values.Look(ref LastWorkshopTick, "lastWorkshopTick", -1);
            Scribe_Values.Look(ref LastExchangeTick, "lastExchangeTick", -1);
            Mentors ??= new List<Pawn>();
            Residents ??= new List<Pawn>();
        }

        public void Cleanup()
        {
            Mentors.RemoveAll(p => p == null || p.Dead || p.Destroyed || p.Faction != Faction.OfPlayer);
            Residents.RemoveAll(p => p == null || p.Dead || p.Destroyed || p.Faction != Faction.OfPlayer);
        }

        public AcademyRole GetRole(Pawn pawn)
        {
            if (pawn == null) return AcademyRole.None;
            if (Mentors.Contains(pawn)) return AcademyRole.Mentor;
            if (Residents.Contains(pawn)) return AcademyRole.Resident;
            return AcademyRole.None;
        }

        public void SetRole(Pawn pawn, AcademyRole role)
        {
            if (pawn == null) return;
            Mentors.Remove(pawn);
            Residents.Remove(pawn);
            if (role == AcademyRole.Mentor) Mentors.Add(pawn);
            else if (role == AcademyRole.Resident) Residents.Add(pawn);
        }

        public void CycleRole(Pawn pawn)
        {
            AcademyRole next = (AcademyRole)(((int)GetRole(pawn) + 1) % 3);
            SetRole(pawn, next);
        }

        public bool HasNearbyResident(Pawn mentor)
        {
            if (!IsEnabled || mentor == null || mentor.Map == null || !Mentors.Contains(mentor)) return false;
            for (int i = 0; i < Residents.Count; i++)
            {
                Pawn r = Residents[i];
                if (r != null && !r.Dead && !r.Downed && r.Spawned && r.Map == mentor.Map
                    && r.Position.DistanceToSquared(mentor.Position) <= 225)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Called when a colony doctor finishes tending or operating on a hospital patient.
        /// Awards mentorship XP to nearby/active Residents and applies Under-Pressure Intern
        /// bonuses when a junior Resident handles high-pressure procedures.
        /// </summary>
        public void NotifyMedicalProcedureCompleted(Pawn doctor, Pawn patient, HospitalMapComponent hospital, bool isSurgery)
        {
            if (!IsEnabled || doctor == null || doctor.Map == null) return;
            Cleanup();

            // 1. Mentor -> Residents accelerated medical XP
            if (Mentors.Contains(doctor) && Residents.Count > 0)
            {
                float xpAmount = isSurgery ? 900f : 350f;
                for (int i = 0; i < Residents.Count; i++)
                {
                    Pawn res = Residents[i];
                    if (res == null || res.Dead || res.Downed || !res.Spawned || res.Map != doctor.Map) continue;
                    if (res.skills?.GetSkill(SkillDefOf.Medicine) == null) continue;

                    // Full XP if nearby (<= 15 tiles), half XP if observing from further in the hospital
                    float mult = res.Position.DistanceToSquared(doctor.Position) <= 225 ? 1f : 0.45f;
                    float gained = xpAmount * mult;
                    res.skills.Learn(SkillDefOf.Medicine, gained, direct: true);

                    if (mult >= 1f)
                    {
                        MoteMaker.ThrowText(
                            res.DrawPos,
                            res.Map,
                            "HospitalFloatMentorXp".Translate(Mathf.RoundToInt(gained)),
                            new Color(0.75f, 0.55f, 1f),
                            3.0f);
                    }
                }
            }

            // 2. Under-Pressure Interns: junior Resident (< level 8) succeeding during Mass Casualty or Chaos Mode
            if (Residents.Contains(doctor) && doctor.skills != null)
            {
                int medLevel = doctor.skills.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                bool highPressure = HospitalMod.Settings.ChaosModeEnabled
                    || (hospital != null && hospital.GetPatientData(patient, out PatientData pd) && pd.FromMassCasualty);

                if (medLevel < 8 && highPressure)
                {
                    float bonusXp = isSurgery ? 1400f : 700f;
                    doctor.skills.Learn(SkillDefOf.Medicine, bonusXp, direct: true);

                    ThoughtDef positiveThought = DefDatabase<ThoughtDef>.GetNamedSilentFail("Hospital_SavedLifeUnderPressure");
                    if (positiveThought != null)
                    {
                        doctor.needs?.mood?.thoughts?.memories?.TryGainMemory(positiveThought);
                    }

                    MoteMaker.ThrowText(
                        doctor.DrawPos,
                        doctor.Map,
                        "HospitalFloatUnderPressureSuccess".Translate(Mathf.RoundToInt(bonusXp)),
                        new Color(0.45f, 0.95f, 0.55f),
                        3.5f);

                    Messages.Message(
                        "HospitalUnderPressureSuccessMessage".Translate(doctor.LabelShortCap, Mathf.RoundToInt(bonusXp)),
                        doctor,
                        MessageTypeDefOf.PositiveEvent,
                        historical: false);
                }
            }
        }

        public void NotifyProcedureFailedOrDied(Map map)
        {
            if (!IsEnabled || map == null) return;
            Cleanup();
            ThoughtDef traumaThought = DefDatabase<ThoughtDef>.GetNamedSilentFail("Hospital_ResidentTrauma");
            if (traumaThought == null) return;

            for (int i = 0; i < Residents.Count; i++)
            {
                Pawn res = Residents[i];
                if (res != null && !res.Dead && res.Spawned && res.Map == map)
                {
                    res.needs?.mood?.thoughts?.memories?.TryGainMemory(traumaThought);
                }
            }
        }

        public float GetWorkshopCooldownDaysRemaining()
        {
            if (LastWorkshopTick < 0) return 0f;
            float rem = WorkshopCooldownTicks - (Find.TickManager.TicksGame - LastWorkshopTick);
            return rem > 0f ? rem / 60000f : 0f;
        }

        public bool TryRunVisitingWorkshop(Map map, bool freeDebug = false)
        {
            if (map == null) return false;
            if (!freeDebug && GetWorkshopCooldownDaysRemaining() > 0f)
            {
                Messages.Message("HospitalAcademyCooldown".Translate(GetWorkshopCooldownDaysRemaining().ToString("0.0")), MessageTypeDefOf.RejectInput, false);
                return false;
            }

            int bankDebited = 0;
            string debitedBankName = null;
            if (!freeDebug)
            {
                int mapSilver = CountMapSilver(map);
                if (mapSilver >= WorkshopCostSilver)
                {
                    ConsumeMapSilver(map, WorkshopCostSilver);
                }
                else
                {
                    int shortfall = WorkshopCostSilver - mapSilver;
                    HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
                    if (HospitalMod.Settings.EnableVteBankIntegration
                        && HospitalMod.Settings.VtePayAcademyWorkshops
                        && VteBankUtility.GetTotalUsableBankBalance(map, hospital) >= shortfall
                        && VteBankUtility.TryWithdrawForExpense(map, hospital, shortfall, out debitedBankName))
                    {
                        if (mapSilver > 0)
                        {
                            ConsumeMapSilver(map, mapSilver);
                        }
                        bankDebited = shortfall;
                    }
                    else
                    {
                        Messages.Message("HospitalAcademyNotEnoughSilver".Translate(WorkshopCostSilver), MessageTypeDefOf.RejectInput, false);
                        return false;
                    }
                }
            }

            int trainedCount = 0;
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn c = colonists[i];
                if (c == null || c.Dead || c.WorkTagIsDisabled(WorkTags.Caring)) continue;
                c.skills?.Learn(SkillDefOf.Medicine, 2000f, direct: true);
                MoteMaker.ThrowText(c.DrawPos, map, "+2000 Med XP", new Color(0.55f, 0.85f, 1f), 3.5f);
                trainedCount++;
            }

            LastWorkshopTick = Find.TickManager.TicksGame;
            if (bankDebited > 0)
            {
                Messages.Message("HospitalWorkshopCompletedBank".Translate(trainedCount, ((float)bankDebited).ToStringMoney(), debitedBankName), MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                Messages.Message("HospitalWorkshopCompleted".Translate(trainedCount), MessageTypeDefOf.PositiveEvent);
            }
            return true;
        }

        public float GetExchangeCooldownDaysRemaining()
        {
            if (LastExchangeTick < 0) return 0f;
            float rem = ExchangeCooldownTicks - (Find.TickManager.TicksGame - LastExchangeTick);
            return rem > 0f ? rem / 60000f : 0f;
        }

        public bool TryAcceptExchangeResident(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null) return false;
            if (GetExchangeCooldownDaysRemaining() > 0f)
            {
                Messages.Message("HospitalAcademyCooldown".Translate(GetExchangeCooldownDaysRemaining().ToString("0.0")), MessageTypeDefOf.RejectInput, false);
                return false;
            }

            Faction ally = AlliedDefenseUtility.FindBestRespondingAlly(hospital, allowHighGoodwillNeutral: true);
            if (ally == null)
            {
                foreach (Faction f in Find.FactionManager.AllFactions)
                {
                    if (!f.IsPlayer && !f.defeated && !f.Hidden && !f.HostileTo(Faction.OfPlayer) && f.def.humanlikeFaction)
                    {
                        ally = f;
                        break;
                    }
                }
            }
            if (ally == null) return false;

            // Award tuition silver + Prestige XP and send a friendly visiting exchange resident
            int netDeposited = 0;
            int feePaid = 0;
            string bankName = null;
            bool deposited = HospitalMod.Settings.EnableVteBankIntegration
                && HospitalMod.Settings.VteDepositAcademyTuition
                && VteBankUtility.TryDeposit(map, hospital, 250, ally, out netDeposited, out feePaid, out bankName);

            hospital.Reputation?.DebugAddXp(25, "HospitalExchangeResidentLog".Translate(ally.Name), map);
            LastExchangeTick = Find.TickManager.TicksGame;

            if (deposited)
            {
                string msg = feePaid > 0
                    ? "HospitalExchangeAcceptedBankFee".Translate(ally.Name, ((float)netDeposited).ToStringMoney(), ((float)feePaid).ToStringMoney(), bankName)
                    : "HospitalExchangeAcceptedBank".Translate(ally.Name, ((float)netDeposited).ToStringMoney(), bankName);
                Messages.Message(msg, MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                silver.stackCount = 250;
                IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
                DropPodUtility.DropThingsNear(dropCell, map, new List<Thing> { silver }, 110, false, false);
                Messages.Message("HospitalExchangeAccepted".Translate(ally.Name, 250), new LookTargets(dropCell, map), MessageTypeDefOf.PositiveEvent);
            }
            return true;
        }

        public static int CountMapSilver(Map map)
        {
            if (map == null) return 0;
            int total = 0;
            List<Thing> things = map.listerThings.ThingsOfDef(ThingDefOf.Silver);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] != null && !things[i].Destroyed && !things[i].IsForbidden(Faction.OfPlayer))
                {
                    total += things[i].stackCount;
                }
            }
            return total;
        }

        public static void ConsumeMapSilver(Map map, int amount)
        {
            int remaining = amount;
            List<Thing> things = map.listerThings.ThingsOfDef(ThingDefOf.Silver);
            for (int i = things.Count - 1; i >= 0 && remaining > 0; i--)
            {
                Thing s = things[i];
                if (s == null || s.Destroyed || s.IsForbidden(Faction.OfPlayer)) continue;
                int take = Mathf.Min(remaining, s.stackCount);
                if (take >= s.stackCount) s.Destroy();
                else s.SplitOff(take).Destroy();
                remaining -= take;
            }
        }
    }
}
