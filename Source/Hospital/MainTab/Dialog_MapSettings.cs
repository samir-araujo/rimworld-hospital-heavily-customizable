using System;
using System.Collections.Generic;
using System.Linq;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.MainTab
{
    public class Dialog_MapSettings : Window
    {
        private readonly Map map;
        private readonly HospitalMapComponent hospital;

        public Dialog_MapSettings(Map map)
        {
            this.map = map;
            this.hospital = map.GetComponent<HospitalMapComponent>();
            forcePause = true;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(490f,
            615f
            + (HospitalMod.Settings.EnableReputationSystem ? 44f : 0f)
            + (HospitalMod.Settings.EnableReputationSystem && HospitalMod.Settings.EnableAlignmentSystem ? 66f : 0f)
            + (HospitalMod.Settings.EnableRoomTiersAndWards ? 58f : 0f)
            + (HospitalMod.Settings.EnableHospitalCharters ? 36f : 0f)
            + (VteBankUtility.IsAvailable && HospitalMod.Settings.EnableVteBankIntegration ? 32f : 0f));

        public override void DoWindowContents(Rect inRect)
        {
            List<bool> prevOpeningHours = [];
            if (Multiplayer.IsRunning)
            {
                Multiplayer.WatchBegin();
                Multiplayer.Watch(Multiplayer.mapFields, hospital);
                Multiplayer.defaultCareForNeutralFactionField.Watch();
                prevOpeningHours = [.. hospital.openingHours];
            }
            var listingStandard = new Listing_Standard { ColumnWidth = inRect.width };
            listingStandard.Begin(inRect);
            listingStandard.Label("HospitalSettings".Translate());
            listingStandard.Gap();
            listingStandard.CheckboxLabeled("AcceptPatients".Translate(), ref hospital.openForBusiness, "AcceptPatientsTooltip".Translate());
            /*listingStandard.SliderLabeled("BedsReserved".Translate(), ref hospital.bedsReserved, hospital.bedsReserved.ToString("0"), 0f, 10f,
                "BedsReservedTooltip".Translate());*/
            listingStandard.CheckboxLabeled("MassCasualties".Translate(), ref hospital.MassCasualties, "MassCasualtiesTooltip".Translate());
            listingStandard.CheckboxLabeled("AcceptSurgery".Translate(), ref hospital.AcceptSurgery, "AcceptSurgeryTooltip".Translate());
            listingStandard.CheckboxLabeled("AcceptDanger".Translate(), ref hospital.AcceptDanger, "AcceptDangerTooltip".Translate());
            if (HospitalMod.Settings.EnableReputationSystem)
            {
                Rect charityRow = listingStandard.GetRect(28f);
                string summary = hospital.CharityProgram != null
                    ? hospital.CharityProgram.GetCompactSummary(hospital)
                    : (hospital.CharityMode ? "HospitalCharityUnlimitedShort".Translate().ToString() : "HospitalCharityOff".Translate().ToString());
                Rect lblRect = new Rect(charityRow.x, charityRow.y + 3f, 225f, 24f);
                Widgets.Label(lblRect, "HospitalCharityProgramLabel".Translate() + (HospitalMod.Settings.EnableAlignmentSystem ? $"  <color=#59C7F2>{"HospitalTagAltruistic".Translate()}</color>" : ""));
                TooltipHandler.TipRegion(charityRow, "CharityModeTooltip".Translate());
                if (Widgets.ButtonText(new Rect(charityRow.x + 230f, charityRow.y, charityRow.width - 230f, 26f),
                        "HospitalCharityConfigureBtn".Translate(summary)))
                {
                    Find.WindowStack.Add(new Dialog_CharityProgram(hospital));
                }
            }
            listingStandard.End();
            int y = HospitalMod.Settings.EnableReputationSystem ? 156 : 120;
            TimetableUtility.DoHeader(new Rect(0, y, inRect.width, 50));
            y += 60;
            TimetableUtility.DoCell(new Rect(0, y, inRect.width, 20), hospital.openingHours, map);
            y += 34;
            Rect rect = new Rect(inRect.x, y, 170f, 28f);
            Rect rect2 = new Rect(170f, y, 140f, 28f);
            Widgets.LabelFit(rect, "DefaultMedicineSettings".Translate());
            MedicalCareUtility.MedicalCareSetter(rect2, ref Find.PlaySettings.defaultCareForNeutralFaction);
            rect.y += 34f;
            rect2.y += 34f;

            DrawFoodPolicyRow(ref rect, Text.TinyFontSupported ? "FoodPolicy".Translate() : "FoodPolicyShort".Translate(),
                hospital.PatientFoodPolicy.label,
                p => hospital.SetPatientFoodPolicy(p),
                allowDefaultOption: false);

            if (HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                DrawFoodPolicyRow(ref rect, "FoodPolicyPrivate".Translate(),
                    hospital.PrivateFoodPolicy != null ? hospital.PrivateFoodPolicy.label : "FoodPolicyUseDefault".Translate().ToString(),
                    p => hospital.PrivateFoodPolicy = p,
                    allowDefaultOption: true);

                DrawFoodPolicyRow(ref rect, "FoodPolicyVip".Translate(),
                    hospital.VipFoodPolicy != null ? hospital.VipFoodPolicy.label : "FoodPolicyUseDefault".Translate().ToString(),
                    p => hospital.VipFoodPolicy = p,
                    allowDefaultOption: true);
            }

            if (HospitalMod.Settings.EnableHospitalCharters)
            {
                Rect charterLabelRect = new Rect(0f, rect.y, 165f, 26f);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(charterLabelRect, "HospitalCharterLabel".Translate());
                GenUI.ResetLabelAlign();
                Rect charterBtnRect = new Rect(charterLabelRect.width, rect.y, inRect.width - charterLabelRect.width, 26f);
                TooltipHandler.TipRegion(charterBtnRect, HospitalCharterUtility.GetDescription(hospital.Charter));
                string charterTag = GetCharterAlignmentTag(hospital.Charter);
                if (Widgets.ButtonText(charterBtnRect, HospitalCharterUtility.GetLabel(hospital.Charter) + charterTag))
                {
                    List<FloatMenuOption> charterOpts = new List<FloatMenuOption>(4);
                    foreach (HospitalCharter c in Enum.GetValues(typeof(HospitalCharter)))
                    {
                        HospitalCharter localCharter = c;
                        charterOpts.Add(new FloatMenuOption(
                            HospitalCharterUtility.GetLabel(localCharter) + GetCharterAlignmentTag(localCharter),
                            delegate
                            {
                                hospital.Charter = localCharter;
                                Messages.Message("HospitalCharterChanged".Translate(HospitalCharterUtility.GetLabel(localCharter)), MessageTypeDefOf.NeutralEvent, false);
                            }));
                    }
                    Find.WindowStack.Add(new FloatMenu(charterOpts));
                }
                rect.y += 32f;
            }

            if (VteBankUtility.IsAvailable && HospitalMod.Settings.EnableVteBankIntegration)
            {
                Rect bankLabelRect = new Rect(0f, rect.y, 165f, 26f);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(bankLabelRect, "HospitalVteBankLabel".Translate());
                GenUI.ResetLabelAlign();

                List<VteBankUtility.BankInfo> availableBanks = VteBankUtility.GetAvailableBanks(includeHostile: false);
                string currentBankLabel = "HospitalVteBankAuto".Translate().ToString();
                if (hospital.vteBankFaction != null)
                {
                    bool found = false;
                    for (int i = 0; i < availableBanks.Count; i++)
                    {
                        if (availableBanks[i].Faction == hospital.vteBankFaction)
                        {
                            currentBankLabel = $"{availableBanks[i].Name} ({availableBanks[i].Fees:0%})";
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        currentBankLabel = "HospitalVteBankUnavailable".Translate(hospital.vteBankFaction.Name).ToString();
                    }
                }

                Rect bankBtnRect = new Rect(bankLabelRect.width, rect.y, inRect.width - bankLabelRect.width, 26f);
                TooltipHandler.TipRegion(bankBtnRect, "HospitalVteBankTooltip".Translate());
                if (Widgets.ButtonText(bankBtnRect, currentBankLabel))
                {
                    List<FloatMenuOption> bankOpts = new List<FloatMenuOption>
                    {
                        new FloatMenuOption("HospitalVteBankAuto".Translate(), () => hospital.SetVteBankFaction(null))
                    };
                    for (int i = 0; i < availableBanks.Count; i++)
                    {
                        VteBankUtility.BankInfo b = availableBanks[i];
                        Faction localFaction = b.Faction;
                        string optLabel = "HospitalVteBankOption".Translate(b.Name, b.Fees.ToString("0%"), ((float)b.Balance).ToStringMoney()).ToString();
                        bankOpts.Add(new FloatMenuOption(optLabel, () => hospital.SetVteBankFaction(localFaction)));
                    }
                    Find.WindowStack.Add(new FloatMenu(bankOpts));
                }
                rect.y += 32f;
            }

            if (HospitalMod.Settings.EnableReputationSystem && HospitalMod.Settings.EnableAlignmentSystem)
            {
                DrawAlignmentTendencyBar(new Rect(0f, rect.y, inRect.width, 58f), hospital);
                rect.y += 64f;
            }

            // Blacklist pickers - keep the settings window compact by opening a dedicated dialog per category.
            Widgets.Label(new Rect(0f, rect.y, inRect.width, 24f), "Blacklists".Translate());
            rect.y += 26f;

            float btnWidth = inRect.width;
            if (Widgets.ButtonText(new Rect(0f, rect.y, btnWidth, 30f),
                    "BlacklistSurgeries".Translate(hospital.refusedOperations.Count)))
            {
                OpenBlacklist("BlacklistSurgeriesTitle".Translate(),
                    SurgeryUtility.CandidateSurgeries(),
                    d => !hospital.IsSurgeryRecipeAllowed((RecipeDef)d),
                    (d, refused) => hospital.SetRefusedOperation((RecipeDef)d, refused));
            }
            rect.y += 34f;
            if (Widgets.ButtonText(new Rect(0f, rect.y, btnWidth, 30f),
                    "BlacklistDiseases".Translate(hospital.refusedDiseases.Count)))
            {
                OpenBlacklist("BlacklistDiseasesTitle".Translate(),
                    DiseaseUtility.CandidateDiseases(),
                    d => !hospital.IsDiseaseAllowed((HediffDef)d),
                    (d, refused) => hospital.SetRefusedDisease((HediffDef)d, refused));
            }
            rect.y += 34f;
            if (Widgets.ButtonText(new Rect(0f, rect.y, btnWidth, 30f),
                    "BlacklistFactions".Translate(hospital.refusedFactions.Count)))
            {
                OpenBlacklist("BlacklistFactionsTitle".Translate(),
                    CandidateFactions(),
                    d => !hospital.IsFactionAllowed((FactionDef)d),
                    (d, refused) => hospital.SetRefusedFaction((FactionDef)d, refused));
            }

            if (Multiplayer.IsRunning)
            {
                for (int i = 0; i < hospital.openingHours.Count; i++)
                {
                    if (hospital.openingHours[i] != prevOpeningHours[i])
                    {
                        hospital.SyncOpeningHour(i, hospital.openingHours[i]);
                    }
                }
                Multiplayer.WatchEnd();
            }
        }
        private static void DrawFoodPolicyRow(ref Rect rect, string label, string currentLabel, Action<FoodPolicy> onSelect, bool allowDefaultOption)
        {
            Rect labelRect = new Rect(0f, rect.y, 165f, 23f);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            GenUI.ResetLabelAlign();
            if (Widgets.ButtonText(new Rect(labelRect.width, rect.y, 165f, 23f), currentLabel))
            {
                List<FloatMenuOption> list = new List<FloatMenuOption>();
                if (allowDefaultOption)
                {
                    list.Add(new FloatMenuOption("FoodPolicyUseDefault".Translate(), () => onSelect(null)));
                }
                List<FoodPolicy> allFoodRestrictions = Current.Game.foodRestrictionDatabase.AllFoodRestrictions;
                for (int i = 0; i < allFoodRestrictions.Count; i++)
                {
                    FoodPolicy localRestriction = allFoodRestrictions[i];
                    list.Add(new FloatMenuOption(localRestriction.label, () => onSelect(localRestriction)));
                }
                list.Add(new FloatMenuOption("ManageFoodPolicies".Translate(), delegate
                {
                    Find.WindowStack.Add(new Dialog_ManageFoodPolicies(null));
                }));
                Find.WindowStack.Add(new FloatMenu(list));
            }
            rect.y += 28f;
        }

        private void OpenBlacklist(string title, IEnumerable<Def> candidates, Func<Def, bool> isBlacklisted, Action<Def, bool> setBlacklisted)
        {
            Find.WindowStack.Add(new Dialog_Blacklist(title, candidates, isBlacklisted, setBlacklisted));
        }

        // Humanlike factions that could send patients (matches the IncidentWorker_PatientArrives filter).
        private static IEnumerable<Def> CandidateFactions()
        {
            return DefDatabase<FactionDef>.AllDefs
                .Where(f => f.humanlikeFaction && !f.isPlayer && !f.hidden && !f.defName.ToUpper().Contains("VREA"));
        }

        private static string GetCharterAlignmentTag(HospitalCharter charter)
        {
            if (!HospitalMod.Settings.EnableAlignmentSystem) return string.Empty;
            switch (charter)
            {
                case HospitalCharter.NeutralSanctuary:
                    return $" {"HospitalTagAltruistic".Translate()}";
                case HospitalCharter.WarHospital:
                    return $" {"HospitalTagClandestine".Translate()}";
                default:
                    return string.Empty;
            }
        }

        private static void DrawAlignmentTendencyBar(Rect rect, HospitalMapComponent hospital)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);

            HospitalReputation.EstimatePolicyTendency(hospital, out float alt, out float corp, out float clan);
            float total = alt + corp + clan;

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 18f), "HospitalAlignmentTendencyHeader".Translate());
            Text.Font = GameFont.Small;

            Rect barRect = new Rect(inner.x, inner.y + 20f, inner.width, 18f);
            Widgets.DrawBoxSolid(barRect, new Color(0.16f, 0.17f, 0.20f, 0.9f));

            if (total <= 0.01f)
            {
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.75f, 0.78f, 0.82f);
                Widgets.Label(barRect, "HospitalAlignmentTendencyNeutral".Translate());
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
                return;
            }

            float wAlt = barRect.width * (alt / total);
            float wCorp = barRect.width * (corp / total);
            float wClan = barRect.width - wAlt - wCorp;

            float x = barRect.x;
            if (wAlt > 1f)
            {
                Widgets.DrawBoxSolid(new Rect(x, barRect.y, wAlt, barRect.height), new Color(0.35f, 0.78f, 0.95f, 0.85f));
                x += wAlt;
            }
            if (wCorp > 1f)
            {
                Widgets.DrawBoxSolid(new Rect(x, barRect.y, wCorp, barRect.height), new Color(0.95f, 0.78f, 0.30f, 0.85f));
                x += wCorp;
            }
            if (wClan > 1f)
            {
                Widgets.DrawBoxSolid(new Rect(x, barRect.y, wClan, barRect.height), new Color(0.85f, 0.38f, 0.55f, 0.85f));
            }

            string summary = $"{"HospitalTagAltruistic".Translate()} {(alt / total):0%}  |  {"HospitalTagCorporate".Translate()} {(corp / total):0%}  |  {"HospitalTagClandestine".Translate()} {(clan / total):0%}";
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(barRect, summary);
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        public override void PostClose()
        {
            base.PostClose();
            Find.PlaySettings.defaultCareForFriendlyFaction = Find.PlaySettings.defaultCareForNeutralFaction;
        }
    }
}
