using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum ContractRewardType
    {
        SilverStipend = 0,
        MedicalSupplies = 1
    }

    public class MedicalContract : IExposable
    {
        public Faction Faction;
        public ContractRewardType RewardType;
        public int StartTick;
        public int EndTick;
        public int NextPayoutTick;
        public int PatientsCured;
        public int PatientsDied;

        public float SurvivalRate
        {
            get
            {
                int total = PatientsCured + PatientsDied;
                return total <= 0 ? 1f : (float)PatientsCured / total;
            }
        }

        public float DaysRemaining => Mathf.Max(0f, (EndTick - Find.TickManager.TicksGame) / 60000f);

        public void ExposeData()
        {
            Scribe_References.Look(ref Faction, "faction");
            Scribe_Values.Look(ref RewardType, "rewardType", ContractRewardType.SilverStipend);
            Scribe_Values.Look(ref StartTick, "startTick", 0);
            Scribe_Values.Look(ref EndTick, "endTick", 0);
            Scribe_Values.Look(ref NextPayoutTick, "nextPayoutTick", 0);
            Scribe_Values.Look(ref PatientsCured, "patientsCured", 0);
            Scribe_Values.Look(ref PatientsDied, "patientsDied", 0);
        }
    }

    public class HospitalContracts : IExposable
    {
        public const int MaxActiveContracts = 2;
        public const int ContractDurationDays = 15;
        public const int PayoutIntervalDays = 5;
        public const int EmergencyDropCooldownTicks = 4 * 60000;
        public const int EmergencyDropCostSilver = 300;

        public List<MedicalContract> ActiveContracts = new List<MedicalContract>();
        public int LastEmergencyDropTick = -1;

        public static bool IsEnabled => HospitalMod.Settings.EnableFactionContracts;

        public void ExposeData()
        {
            Scribe_Collections.Look(ref ActiveContracts, "activeContracts", LookMode.Deep);
            Scribe_Values.Look(ref LastEmergencyDropTick, "lastEmergencyDropTick", -1);
            ActiveContracts ??= new List<MedicalContract>();
        }

        public bool HasContractWith(Faction faction)
        {
            if (faction == null) return false;
            for (int i = 0; i < ActiveContracts.Count; i++)
            {
                if (ActiveContracts[i].Faction == faction) return true;
            }
            return false;
        }

        public bool TrySignContract(Faction faction, ContractRewardType rewardType, Map map)
        {
            if (!IsEnabled || faction == null || ActiveContracts.Count >= MaxActiveContracts || HasContractWith(faction))
            {
                return false;
            }

            int now = Find.TickManager.TicksGame;
            MedicalContract c = new MedicalContract
            {
                Faction = faction,
                RewardType = rewardType,
                StartTick = now,
                EndTick = now + (ContractDurationDays * 60000),
                NextPayoutTick = now + (PayoutIntervalDays * 60000),
                PatientsCured = 0,
                PatientsDied = 0
            };
            ActiveContracts.Add(c);

            Messages.Message(
                "HospitalContractSigned".Translate(faction.Name, ContractDurationDays),
                MessageTypeDefOf.PositiveEvent);
            return true;
        }

        public void RecordOutcome(Faction faction, bool cured)
        {
            if (!IsEnabled || faction == null) return;
            for (int i = 0; i < ActiveContracts.Count; i++)
            {
                if (ActiveContracts[i].Faction == faction)
                {
                    if (cured) ActiveContracts[i].PatientsCured++;
                    else ActiveContracts[i].PatientsDied++;
                }
            }
        }

        public void TickContracts(Map map, HospitalMapComponent hospital)
        {
            if (!IsEnabled || map == null || hospital == null) return;
            int now = Find.TickManager.TicksGame;

            for (int i = ActiveContracts.Count - 1; i >= 0; i--)
            {
                MedicalContract c = ActiveContracts[i];
                if (c == null || c.Faction == null || c.Faction.defeated || c.Faction.HostileTo(Faction.OfPlayer))
                {
                    ActiveContracts.RemoveAt(i);
                    continue;
                }

                // Periodic 5-day stipend or supply drop
                if (now >= c.NextPayoutTick && now < c.EndTick)
                {
                    c.NextPayoutTick += PayoutIntervalDays * 60000;
                    if (c.SurvivalRate >= 0.90f)
                    {
                        DeliverPeriodicReward(map, hospital, c);
                    }
                    else
                    {
                        Messages.Message(
                            "HospitalContractPayoutWithheld".Translate(c.Faction.Name, c.SurvivalRate.ToString("0%")),
                            MessageTypeDefOf.NegativeEvent);
                    }
                }

                // Contract completion after 15 days
                if (now >= c.EndTick)
                {
                    if (c.SurvivalRate >= 0.90f)
                    {
                        int netDeposited = 0;
                        int feePaid = 0;
                        string bankName = null;
                        bool deposited = HospitalMod.Settings.EnableVteBankIntegration
                            && HospitalMod.Settings.VteDepositContractPayouts
                            && VteBankUtility.TryDeposit(map, hospital, 500, c.Faction, out netDeposited, out feePaid, out bankName);

                        LookTargets targets = LookTargets.Invalid;
                        string letterText = "HospitalContractCompletedText".Translate(c.Faction.Name, c.PatientsCured, c.SurvivalRate.ToString("0%")).ToString();

                        if (deposited)
                        {
                            string bankNote = feePaid > 0
                                ? "HospitalVteBankNoteFee".Translate(((float)netDeposited).ToStringMoney(), ((float)feePaid).ToStringMoney(), bankName).ToString()
                                : "HospitalVteBankNote".Translate(((float)netDeposited).ToStringMoney(), bankName).ToString();
                            letterText += "\n\n" + bankNote;
                        }
                        else
                        {
                            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                            silver.stackCount = 500;
                            IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
                            DropPodUtility.DropThingsNear(dropCell, map, new List<Thing> { silver }, 110, false, false);
                            targets = new LookTargets(dropCell, map);
                        }

                        c.Faction.TryAffectGoodwillWith(Faction.OfPlayer, 15, canSendMessage: false);
                        hospital.Reputation?.DebugAddXp(60, "HospitalContractCompletedLog".Translate(c.Faction.Name), map);

                        Find.LetterStack.ReceiveLetter(
                            "HospitalContractCompletedTitle".Translate(c.Faction.Name),
                            letterText,
                            LetterDefOf.PositiveEvent,
                            targets);
                    }
                    else
                    {
                        c.Faction.TryAffectGoodwillWith(Faction.OfPlayer, -12, canSendMessage: false);
                        hospital.Reputation?.DebugAddXp(-30, "HospitalContractBreachedLog".Translate(c.Faction.Name), map);

                        Find.LetterStack.ReceiveLetter(
                            "HospitalContractBreachedTitle".Translate(c.Faction.Name),
                            "HospitalContractBreachedText".Translate(c.Faction.Name, c.SurvivalRate.ToString("0%")),
                            LetterDefOf.NegativeEvent);
                    }

                    ActiveContracts.RemoveAt(i);
                }
            }

            // Automatic emergency logistics check when medicine stock drops critically low (< 5) with active patients
            if (hospital.ActivePatientCount() >= 2
                && HospitalNicheEvents.CountColonyMedicine(map) < 5
                && GetEmergencyDropCooldownDaysRemaining() <= 0f)
            {
                TryRequestEmergencySupplyDrop(map, hospital, automatic: true);
            }
        }

        private static void DeliverPeriodicReward(Map map, HospitalMapComponent hospital, MedicalContract c)
        {
            if (c.RewardType == ContractRewardType.SilverStipend
                && HospitalMod.Settings.EnableVteBankIntegration
                && HospitalMod.Settings.VteDepositContractPayouts
                && VteBankUtility.TryDeposit(map, hospital, 450, c.Faction, out int netDeposited, out int feePaid, out string bankName))
            {
                string msg = feePaid > 0
                    ? "HospitalContractPeriodicDepositedFee".Translate(c.Faction.Name, ((float)netDeposited).ToStringMoney(), ((float)feePaid).ToStringMoney(), bankName)
                    : "HospitalContractPeriodicDeposited".Translate(c.Faction.Name, ((float)netDeposited).ToStringMoney(), bankName);
                Messages.Message(msg, MessageTypeDefOf.PositiveEvent);
                return;
            }

            IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
            List<Thing> items = new List<Thing>();

            if (c.RewardType == ContractRewardType.SilverStipend)
            {
                Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                silver.stackCount = 450;
                items.Add(silver);
            }
            else
            {
                Thing med = ThingMaker.MakeThing(ThingDefOf.MedicineIndustrial);
                med.stackCount = 6;
                items.Add(med);

                ThingDef neutro = DefDatabase<ThingDef>.GetNamedSilentFail("Neutroamine");
                if (neutro != null)
                {
                    Thing n = ThingMaker.MakeThing(neutro);
                    n.stackCount = 8;
                    items.Add(n);
                }

                ThingDef comp = DefDatabase<ThingDef>.GetNamedSilentFail("ComponentIndustrial");
                if (comp != null)
                {
                    Thing cp = ThingMaker.MakeThing(comp);
                    cp.stackCount = 2;
                    items.Add(cp);
                }
            }

            DropPodUtility.DropThingsNear(dropCell, map, items, 110, false, false);
            Messages.Message(
                "HospitalContractPeriodicDelivered".Translate(c.Faction.Name),
                new LookTargets(dropCell, map),
                MessageTypeDefOf.PositiveEvent);
        }

        public float GetEmergencyDropCooldownDaysRemaining()
        {
            if (LastEmergencyDropTick < 0) return 0f;
            float rem = EmergencyDropCooldownTicks - (Find.TickManager.TicksGame - LastEmergencyDropTick);
            return rem > 0f ? rem / 60000f : 0f;
        }

        public bool TryRequestEmergencySupplyDrop(Map map, HospitalMapComponent hospital, bool automatic = false, bool forcedDebug = false)
        {
            if (map == null || hospital == null) return false;
            if (!forcedDebug && GetEmergencyDropCooldownDaysRemaining() > 0f)
            {
                if (!automatic)
                {
                    Messages.Message("HospitalEmergencyDropCooldown".Translate(GetEmergencyDropCooldownDaysRemaining().ToString("0.0")), MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            bool paidSilver = false;
            if (!forcedDebug && HospitalAcademy.CountMapSilver(map) >= EmergencyDropCostSilver)
            {
                HospitalAcademy.ConsumeMapSilver(map, EmergencyDropCostSilver);
                paidSilver = true;
            }
            else if (!forcedDebug)
            {
                hospital.Reputation?.DebugAddXp(-15, "HospitalEmergencyDropCreditLog".Translate(), map);
            }

            List<Thing> supplies = new List<Thing>(3);
            Thing indMed = ThingMaker.MakeThing(ThingDefOf.MedicineIndustrial);
            indMed.stackCount = 10;
            supplies.Add(indMed);

            Thing herbMed = ThingMaker.MakeThing(ThingDefOf.MedicineHerbal);
            herbMed.stackCount = 10;
            supplies.Add(herbMed);

            ThingDef packDef = BloodTransfusionUtility.GetPreferredBloodPackDef();
            if (packDef != null)
            {
                Thing blood = ThingMaker.MakeThing(packDef);
                blood.stackCount = 5;
                supplies.Add(blood);
            }

            IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropCell, map, supplies, 110, false, false);
            LastEmergencyDropTick = Find.TickManager.TicksGame;

            string costNote = paidSilver
                ? "HospitalEmergencyDropPaidSilver".Translate(EmergencyDropCostSilver).ToString()
                : "HospitalEmergencyDropPaidPrestige".Translate().ToString();

            Find.LetterStack.ReceiveLetter(
                "HospitalEmergencyDropTitle".Translate(),
                "HospitalEmergencyDropText".Translate(costNote),
                LetterDefOf.PositiveEvent,
                new LookTargets(dropCell, map));
            return true;
        }
    }
}
