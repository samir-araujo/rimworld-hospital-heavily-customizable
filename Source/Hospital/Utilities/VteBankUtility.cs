using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Utilities
{
    /*
     * Soft compatibility bridge for Vanilla Trading Expanded's banking system
     * (VanillaExpanded.VanillaTradingExpanded).
     *
     * All VTE types and members are resolved once via reflection so Hospital has zero
     * compile-time dependency on VanillaTradingExpanded.dll and remains completely inert
     * when VTE is not loaded.
     */
    public static class VteBankUtility
    {
        public struct BankInfo
        {
            public Faction Faction;
            public object BankObject;
            public string Name;
            public int Balance;
            public float Fees;
            public bool IsHostile;
        }

        private static bool initialized;
        private static bool available;

        private static Type tradingManagerType;
        private static FieldInfo instanceField;
        private static FieldInfo banksByFactionField;

        private static Type bankType;
        private static FieldInfo parentFactionField;
        private static FieldInfo bankExtensionField;
        private static PropertyInfo depositAmountProp;
        private static PropertyInfo feesProp;
        private static PropertyInfo nameProp;

        private static Type tradingTerminalType;
        private static PropertyInfo canUseTerminalNowProp;

        public static bool IsAvailable
        {
            get
            {
                EnsureInitialized();
                return available;
            }
        }

        private static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            try
            {
                tradingManagerType = AccessTools.TypeByName("VanillaTradingExpanded.TradingManager");
                bankType = AccessTools.TypeByName("VanillaTradingExpanded.Bank");
                if (tradingManagerType == null || bankType == null)
                {
                    available = false;
                    return;
                }

                instanceField = AccessTools.Field(tradingManagerType, "Instance");
                banksByFactionField = AccessTools.Field(tradingManagerType, "banksByFaction");

                parentFactionField = AccessTools.Field(bankType, "parentFaction");
                bankExtensionField = AccessTools.Field(bankType, "bankExtension");
                depositAmountProp = AccessTools.Property(bankType, "DepositAmount");
                feesProp = AccessTools.Property(bankType, "Fees");
                nameProp = AccessTools.Property(bankType, "Name");

                tradingTerminalType = AccessTools.TypeByName("VanillaTradingExpanded.Building_TradingTerminal");
                if (tradingTerminalType != null)
                {
                    canUseTerminalNowProp = AccessTools.Property(tradingTerminalType, "CanUseTerminalNow");
                }

                available = instanceField != null
                    && banksByFactionField != null
                    && parentFactionField != null
                    && bankExtensionField != null
                    && depositAmountProp != null
                    && depositAmountProp.CanRead
                    && depositAmountProp.CanWrite
                    && feesProp != null
                    && nameProp != null;

                if (!available)
                {
                    Log.Message("[Hospital] Vanilla Trading Expanded detected, but its Bank API could not be resolved; VTE bank integration is disabled.");
                }
                else if (HospitalMod.Settings != null && HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message("[Hospital] Vanilla Trading Expanded bank integration initialized.");
                }
            }
            catch (Exception ex)
            {
                available = false;
                Log.Warning($"[Hospital] Failed to initialize Vanilla Trading Expanded bank compatibility: {ex.Message}");
            }
        }

        public static bool HasPoweredTradingTerminal(Map map)
        {
            if (!IsAvailable || map == null || tradingTerminalType == null) return false;

            List<Building> buildings = map.listerBuildings?.allBuildingsColonist;
            if (buildings == null) return false;

            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || b.Destroyed || !b.Spawned) continue;
                if (!tradingTerminalType.IsInstanceOfType(b)) continue;

                if (canUseTerminalNowProp == null) return true;
                try
                {
                    if ((bool)canUseTerminalNowProp.GetValue(b)) return true;
                }
                catch
                {
                    // Ignore faulty terminal state and keep checking others.
                }
            }
            return false;
        }

        public static List<BankInfo> GetAvailableBanks(bool includeHostile = false)
        {
            List<BankInfo> result = new List<BankInfo>();
            if (!IsAvailable) return result;

            try
            {
                object manager = instanceField.GetValue(null);
                if (manager == null) return result;

                IDictionary dict = banksByFactionField.GetValue(manager) as IDictionary;
                if (dict == null || dict.Count == 0) return result;

                foreach (DictionaryEntry entry in dict)
                {
                    Faction faction = entry.Key as Faction;
                    object bankObj = entry.Value;
                    if (faction == null || bankObj == null || faction.defeated) continue;
                    if (parentFactionField.GetValue(bankObj) == null) continue;
                    if (bankExtensionField.GetValue(bankObj) == null) continue;

                    bool hostile = faction.HostileTo(Faction.OfPlayer);
                    if (hostile && !includeHostile) continue;

                    int balance = (int)depositAmountProp.GetValue(bankObj);
                    float fees = Mathf.Clamp01((float)feesProp.GetValue(bankObj));
                    string name = (nameProp.GetValue(bankObj) as string) ?? faction.Name;

                    result.Add(new BankInfo
                    {
                        Faction = faction,
                        BankObject = bankObj,
                        Name = name,
                        Balance = balance,
                        Fees = fees,
                        IsHostile = hostile
                    });
                }
            }
            catch (Exception ex)
            {
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Warning($"[Hospital] Error reading VTE banks: {ex.Message}");
                }
            }

            return result;
        }

        public static bool TryResolveTargetBank(
            Map map,
            HospitalMapComponent hospital,
            Faction preferredFaction,
            out BankInfo targetBank,
            out string failReason)
        {
            targetBank = default;
            failReason = null;

            if (!IsAvailable)
            {
                failReason = "VTE not available";
                return false;
            }

            if (HospitalMod.Settings.VteRequireTradingTerminal && !HasPoweredTradingTerminal(map))
            {
                failReason = "no powered Trading Terminal on map";
                return false;
            }

            List<BankInfo> banks = GetAvailableBanks(includeHostile: false);
            if (banks.Count == 0)
            {
                failReason = "no non-hostile VTE bank available";
                return false;
            }

            // 1. Explicit per-map bank selection by the player
            Faction selectedFaction = hospital?.vteBankFaction;
            if (selectedFaction != null)
            {
                for (int i = 0; i < banks.Count; i++)
                {
                    if (banks[i].Faction == selectedFaction)
                    {
                        targetBank = banks[i];
                        return true;
                    }
                }
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] Selected VTE bank faction '{selectedFaction.Name}' is unavailable/hostile; falling back to automatic selection.");
                }
            }

            // 2. Automatic mode: prefer the paying faction's own bank if it has one
            if (preferredFaction != null)
            {
                for (int i = 0; i < banks.Count; i++)
                {
                    if (banks[i].Faction == preferredFaction)
                    {
                        targetBank = banks[i];
                        return true;
                    }
                }
            }

            // 3. Automatic fallback: pick the bank with the lowest fee (tie-break by highest balance, then goodwill)
            BankInfo best = banks[0];
            for (int i = 1; i < banks.Count; i++)
            {
                BankInfo candidate = banks[i];
                if (candidate.Fees < best.Fees - 0.0001f)
                {
                    best = candidate;
                }
                else if (Mathf.Abs(candidate.Fees - best.Fees) <= 0.0001f)
                {
                    if (candidate.Balance > best.Balance
                        || (candidate.Balance == best.Balance
                            && candidate.Faction.GoodwillWith(Faction.OfPlayer) > best.Faction.GoodwillWith(Faction.OfPlayer)))
                    {
                        best = candidate;
                    }
                }
            }

            targetBank = best;
            return true;
        }

        /// <summary>
        /// Deposits silver directly into a Vanilla Trading Expanded bank account.
        /// Uses the DepositAmount property setter so overdue VTE loans are repaid automatically.
        /// </summary>
        public static bool TryDeposit(
            Map map,
            HospitalMapComponent hospital,
            int grossSilver,
            Faction preferredFaction,
            out int netDeposited,
            out int feePaid,
            out string bankName)
        {
            netDeposited = 0;
            feePaid = 0;
            bankName = null;

            if (grossSilver <= 0) return false;

            if (!TryResolveTargetBank(map, hospital, preferredFaction, out BankInfo bank, out string failReason))
            {
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] VTE bank deposit skipped ({grossSilver} silver): {failReason}. Falling back to physical silver.");
                }
                return false;
            }

            try
            {
                if (HospitalMod.Settings.VteApplyBankFees)
                {
                    netDeposited = Mathf.Max(0, (int)(grossSilver * (1f - bank.Fees)));
                    feePaid = grossSilver - netDeposited;
                }
                else
                {
                    netDeposited = grossSilver;
                    feePaid = 0;
                }

                int currentBalance = (int)depositAmountProp.GetValue(bank.BankObject);
                // Guard against int overflow for ultra-late-game saves.
                long nextBalance = (long)currentBalance + netDeposited;
                int clampedBalance = nextBalance > int.MaxValue ? int.MaxValue : (int)nextBalance;
                depositAmountProp.SetValue(bank.BankObject, clampedBalance);

                bankName = bank.Name;

                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] Deposited {netDeposited} silver (gross {grossSilver}, fee {feePaid}) into VTE bank '{bankName}' (new balance {clampedBalance}).");
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning($"[Hospital] Failed to deposit silver into VTE bank: {ex.Message}");
                return false;
            }
        }

        public static int GetTotalUsableBankBalance(Map map, HospitalMapComponent hospital)
        {
            if (!IsAvailable) return 0;
            if (!HospitalMod.Settings.EnableVteBankIntegration || !HospitalMod.Settings.VtePayAcademyWorkshops) return 0;
            if (HospitalMod.Settings.VteRequireTradingTerminal && !HasPoweredTradingTerminal(map)) return 0;

            List<BankInfo> banks = GetAvailableBanks(includeHostile: false);
            if (banks.Count == 0) return 0;

            Faction selectedFaction = hospital?.vteBankFaction;
            if (selectedFaction != null)
            {
                for (int i = 0; i < banks.Count; i++)
                {
                    if (banks[i].Faction == selectedFaction)
                    {
                        return Mathf.Max(0, banks[i].Balance);
                    }
                }
            }

            long total = 0;
            for (int i = 0; i < banks.Count; i++)
            {
                if (banks[i].Balance > 0) total += banks[i].Balance;
            }
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }

        /// <summary>
        /// Debits silver directly from VTE bank balance(s) to cover a Hospital expense (e.g. Medical Academy workshop).
        /// </summary>
        public static bool TryWithdrawForExpense(
            Map map,
            HospitalMapComponent hospital,
            int amount,
            out string primaryBankName)
        {
            primaryBankName = null;
            if (amount <= 0) return true;
            if (!IsAvailable) return false;
            if (HospitalMod.Settings.VteRequireTradingTerminal && !HasPoweredTradingTerminal(map)) return false;

            List<BankInfo> banks = GetAvailableBanks(includeHostile: false);
            if (banks.Count == 0) return false;

            Faction selectedFaction = hospital?.vteBankFaction;
            if (selectedFaction != null)
            {
                for (int i = 0; i < banks.Count; i++)
                {
                    if (banks[i].Faction == selectedFaction)
                    {
                        if (banks[i].Balance < amount) return false;
                        try
                        {
                            int cur = (int)depositAmountProp.GetValue(banks[i].BankObject);
                            if (cur < amount) return false;
                            depositAmountProp.SetValue(banks[i].BankObject, cur - amount);
                            primaryBankName = banks[i].Name;
                            if (HospitalMod.Settings.EnableDebugLogging)
                            {
                                Log.Message($"[Hospital] Debited {amount} silver from VTE bank '{primaryBankName}' for hospital expense.");
                            }
                            return true;
                        }
                        catch (Exception ex)
                        {
                            Log.Warning($"[Hospital] Failed to debit VTE bank '{banks[i].Name}': {ex.Message}");
                            return false;
                        }
                    }
                }
            }

            // Automatic mode: check total balance first, then debit starting from the highest-balance bank.
            long totalAvail = 0;
            for (int i = 0; i < banks.Count; i++)
            {
                if (banks[i].Balance > 0) totalAvail += banks[i].Balance;
            }
            if (totalAvail < amount) return false;

            banks.Sort((a, b) => b.Balance.CompareTo(a.Balance));
            int remaining = amount;
            try
            {
                for (int i = 0; i < banks.Count && remaining > 0; i++)
                {
                    int cur = (int)depositAmountProp.GetValue(banks[i].BankObject);
                    if (cur <= 0) continue;
                    int take = Mathf.Min(remaining, cur);
                    depositAmountProp.SetValue(banks[i].BankObject, cur - take);
                    if (primaryBankName == null) primaryBankName = banks[i].Name;
                    remaining -= take;
                }

                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] Debited {amount} silver from VTE bank(s) (primary '{primaryBankName}') for hospital expense.");
                }
                return remaining == 0;
            }
            catch (Exception ex)
            {
                Log.Warning($"[Hospital] Failed to debit VTE bank balance: {ex.Message}");
                return false;
            }
        }
    }
}
