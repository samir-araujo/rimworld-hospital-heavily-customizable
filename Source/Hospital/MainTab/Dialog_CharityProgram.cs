using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.MainTab
{
    public class Dialog_CharityProgram : Window
    {
        private readonly HospitalMapComponent hospital;
        private readonly HospitalCharityProgram charity;
        private static readonly Color AltruisticColor = new Color(0.35f, 0.78f, 0.95f);

        public Dialog_CharityProgram(HospitalMapComponent hospital)
        {
            this.hospital = hospital;
            this.charity = hospital.CharityProgram;
            forcePause = true;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(500f, 540f);

        public override void DoWindowContents(Rect inRect)
        {
            Listing_Standard list = new Listing_Standard { ColumnWidth = inRect.width };
            list.Begin(inRect);

            Text.Font = GameFont.Medium;
            list.Label("HospitalCharityDialogTitle".Translate());
            Text.Font = GameFont.Small;

            // Alignment tag
            GUI.color = AltruisticColor;
            list.Label("HospitalAlignmentTag_Altruistic_Charity".Translate());
            GUI.color = Color.white;
            list.Gap(4f);

            bool enabled = charity.Enabled;
            list.CheckboxLabeled("HospitalCharityEnableLabel".Translate(), ref enabled, "HospitalCharityEnableTooltip".Translate());
            charity.Enabled = enabled;
            hospital.CharityMode = enabled && charity.QuotaMode == CharityQuotaMode.Unlimited;

            list.GapLine();

            // Quota mode selector
            Rect modeRow = list.GetRect(28f);
            Widgets.Label(new Rect(modeRow.x, modeRow.y + 3f, 170f, 24f), "HospitalCharityQuotaModeLabel".Translate());
            string modeLabel = $"HospitalCharityMode_{charity.QuotaMode}".Translate();
            if (Widgets.ButtonText(new Rect(modeRow.x + 175f, modeRow.y, modeRow.width - 175f, 26f), modeLabel))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>(3);
                foreach (CharityQuotaMode m in Enum.GetValues(typeof(CharityQuotaMode)))
                {
                    CharityQuotaMode local = m;
                    opts.Add(new FloatMenuOption($"HospitalCharityMode_{local}".Translate(), () =>
                    {
                        charity.QuotaMode = local;
                        hospital.CharityMode = charity.Enabled && local == CharityQuotaMode.Unlimited;
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            if (charity.QuotaMode == CharityQuotaMode.FixedCount)
            {
                float count = charity.FixedQuotaCount;
                list.SliderLabeled(
                    "HospitalCharityFixedCountLabel".Translate(),
                    ref count,
                    count.ToString("0"),
                    0f,
                    20f,
                    "HospitalCharityFixedCountTooltip".Translate());
                charity.FixedQuotaCount = Mathf.Clamp(Mathf.RoundToInt(count), 0, 20);
            }
            else if (charity.QuotaMode == CharityQuotaMode.PercentOfBeds)
            {
                list.SliderLabeled(
                    "HospitalCharityBedPercentLabel".Translate(),
                    ref charity.BedPercentQuota,
                    charity.BedPercentQuota.ToString("0%"),
                    0.05f,
                    1f,
                    "HospitalCharityBedPercentTooltip".Translate());
                charity.BedPercentQuota = Mathf.Round(charity.BedPercentQuota * 20f) / 20f;
            }

            // Live status preview
            int active = charity.GetActiveCharityCount(hospital);
            int max = charity.GetMaxConcurrentCharityPatients(hospital);
            string statusText = charity.QuotaMode == CharityQuotaMode.Unlimited
                ? "HospitalCharityStatusUnlimited".Translate(active)
                : "HospitalCharityStatusQuota".Translate(active, max);
            GUI.color = new Color(0.82f, 0.92f, 1f);
            list.Label(statusText);
            GUI.color = Color.white;

            list.GapLine();

            // Accepted patient types
            list.Label("HospitalCharityAcceptedTypesHeader".Translate());
            list.CheckboxLabeled("HospitalCharityAcceptWounds".Translate(), ref charity.AcceptWounds);
            list.CheckboxLabeled("HospitalCharityAcceptDiseases".Translate(), ref charity.AcceptDiseases);
            list.CheckboxLabeled("HospitalCharityAcceptSurgeries".Translate(), ref charity.AcceptSurgeries);
            list.CheckboxLabeled("HospitalCharityAcceptRehab".Translate(), ref charity.AcceptRehab);

            list.GapLine();

            // Room restriction
            list.CheckboxLabeled(
                "HospitalCharityRestrictStandardWard".Translate(),
                ref charity.RestrictToStandardWard,
                "HospitalCharityRestrictStandardWardTooltip".Translate());

            // Food Policy
            Rect foodRow = list.GetRect(26f);
            Widgets.Label(new Rect(foodRow.x, foodRow.y + 2f, 170f, 24f), "HospitalCharityFoodPolicy".Translate());
            string foodLabel = charity.CharityFoodPolicy != null
                ? charity.CharityFoodPolicy.label
                : "FoodPolicyUseDefault".Translate().ToString();
            if (Widgets.ButtonText(new Rect(foodRow.x + 175f, foodRow.y, foodRow.width - 175f, 24f), foodLabel))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("FoodPolicyUseDefault".Translate(), () => charity.CharityFoodPolicy = null));
                List<FoodPolicy> all = Current.Game.foodRestrictionDatabase.AllFoodRestrictions;
                for (int i = 0; i < all.Count; i++)
                {
                    FoodPolicy fp = all[i];
                    opts.Add(new FloatMenuOption(fp.label, () => charity.CharityFoodPolicy = fp));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            list.Gap(4f);
            list.CheckboxLabeled("HospitalCharityCustomMedCare".Translate(), ref charity.UseCustomMedicalCare);
            if (charity.UseCustomMedicalCare)
            {
                Rect medRow = list.GetRect(28f);
                Widgets.Label(new Rect(medRow.x, medRow.y + 3f, 170f, 24f), "HospitalCharityMedCareLabel".Translate());
                MedicalCareUtility.MedicalCareSetter(new Rect(medRow.x + 175f, medRow.y, 140f, 26f), ref charity.CharityMedicalCare);
            }

            list.End();
        }
    }
}
