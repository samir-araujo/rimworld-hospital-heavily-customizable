using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.MainTab
{
    public class MainTabWindow_Hospital : MainTabWindow_PawnTable
    {
        private enum HospitalTab
        {
            Patients = 0,
            Overview = 1
        }

        private static PawnTableDef pawnTableDef;
        private HospitalTab currentTab = HospitalTab.Patients;
        private Vector2 ledgerScrollPos = Vector2.zero;

        private static readonly Color GoldColor = new Color(1f, 0.84f, 0.25f);
        private static readonly Color MutedStarColor = new Color(0.45f, 0.45f, 0.45f);
        private static readonly Color PositiveColor = new Color(0.45f, 0.90f, 0.45f);
        private static readonly Color NegativeColor = new Color(0.95f, 0.42f, 0.42f);
        private static readonly Color AltruisticColor = new Color(0.35f, 0.78f, 0.95f);
        private static readonly Color CorporateColor = new Color(0.95f, 0.78f, 0.30f);
        private static readonly Color ClandestineColor = new Color(0.85f, 0.38f, 0.55f);

        public override PawnTableDef PawnTableDef => pawnTableDef ??= DefDatabase<PawnTableDef>.GetNamed("Patients");

        public override IEnumerable<Pawn> Pawns => Find.CurrentMap.GetComponent<HospitalMapComponent>().ActivePatientsList();

        public override float ExtraTopSpace => HospitalMod.Settings.EnableReputationSystem ? 38f : 0f;

        public override Vector2 RequestedTabSize
        {
            get
            {
                Vector2 baseSize = base.RequestedTabSize;
                if (HospitalMod.Settings.EnableReputationSystem && currentTab == HospitalTab.Overview)
                {
                    return new Vector2(Mathf.Max(baseSize.x, 900f), Mathf.Max(baseSize.y, 460f));
                }
                return baseSize;
            }
        }

        public override void DoWindowContents(Rect rect)
        {
            if (!HospitalMod.Settings.EnableReputationSystem)
            {
                currentTab = HospitalTab.Patients;
                base.DoWindowContents(rect);
                return;
            }

            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            DrawTopBar(new Rect(rect.x, rect.y, rect.width, 32f), hospital);

            if (currentTab == HospitalTab.Patients)
            {
                base.DoWindowContents(rect);
            }
            else
            {
                Rect bodyRect = new Rect(rect.x, rect.y + ExtraTopSpace, rect.width, rect.height - ExtraTopSpace);
                DrawOverview(bodyRect, hospital);
            }
        }

        private void DrawTopBar(Rect barRect, HospitalMapComponent hospital)
        {
            float tabWidth = 170f;
            Rect patientsTabRect = new Rect(barRect.x, barRect.y, tabWidth, 28f);
            Rect overviewTabRect = new Rect(barRect.x + tabWidth + 6f, barRect.y, tabWidth + 20f, 28f);

            DrawTabButton(patientsTabRect, "HospitalTabPatients".Translate(), currentTab == HospitalTab.Patients, () => currentTab = HospitalTab.Patients);
            DrawTabButton(overviewTabRect, "HospitalTabOverview".Translate(), currentTab == HospitalTab.Overview, () => currentTab = HospitalTab.Overview);

            if (hospital?.Reputation == null) return;

            HospitalReputation rep = hospital.Reputation;
            rep.ComputeProgress(out HospitalTier tier, out int stars, out _, out _);
            string starsText = BuildStarsString(stars, HospitalReputation.StarsPerTier);
            string summary = $"{HospitalReputation.GetTierLabel(tier)}  {starsText}";
            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                summary += $"  |  {HospitalReputation.GetAlignmentLabel(rep.Alignment)}";
            }
            if (hospital.CharityMode)
            {
                summary += $"  |  {"HospitalCharityBadge".Translate()}";
            }

            Rect summaryRect = new Rect(overviewTabRect.xMax + 12f, barRect.y, barRect.xMax - (overviewTabRect.xMax + 12f), 28f);
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = GoldColor;
            Widgets.Label(summaryRect, summary);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static void DrawTabButton(Rect rect, string label, bool selected, System.Action onClick)
        {
            Color prev = GUI.color;
            if (selected)
            {
                Widgets.DrawHighlightSelected(rect);
            }
            if (Widgets.ButtonText(rect, label))
            {
                onClick();
            }
            GUI.color = prev;
        }

        private void DrawOverview(Rect rect, HospitalMapComponent hospital)
        {
            if (hospital?.Reputation == null) return;
            HospitalReputation rep = hospital.Reputation;

            float colGap = 14f;
            float leftWidth = (rect.width - colGap) * 0.46f;
            float rightWidth = rect.width - colGap - leftWidth;

            Rect leftCol = new Rect(rect.x, rect.y, leftWidth, rect.height);
            Rect rightCol = new Rect(rect.x + leftWidth + colGap, rect.y, rightWidth, rect.height);

            // Left column: Prestige card + Alignment card
            float prestigeHeight = 212f;
            DrawPrestigeCard(new Rect(leftCol.x, leftCol.y, leftCol.width, prestigeHeight), rep, hospital);
            DrawAlignmentCard(new Rect(leftCol.x, leftCol.y + prestigeHeight + 12f, leftCol.width, leftCol.height - prestigeHeight - 12f), rep);

            // Right column: Performance Pillars + Recent Ledger
            float pillarsHeight = 155f;
            DrawPillarsCard(new Rect(rightCol.x, rightCol.y, rightCol.width, pillarsHeight), rep, hospital);
            DrawLedgerCard(new Rect(rightCol.x, rightCol.y + pillarsHeight + 12f, rightCol.width, rightCol.height - pillarsHeight - 12f), rep);
        }

        private static void DrawPrestigeCard(Rect rect, HospitalReputation rep, HospitalMapComponent hospital)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(12f);

            rep.ComputeProgress(out HospitalTier tier, out int stars, out float xpIntoStar, out int xpPerStar);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 30f), HospitalReputation.GetTierLabel(tier));
            Text.Font = GameFont.Small;

            // Star display
            float y = inner.y + 32f;
            Text.Font = GameFont.Medium;
            GUI.color = GoldColor;
            Widgets.Label(new Rect(inner.x, y, 160f, 28f), BuildStarsString(stars, HospitalReputation.StarsPerTier));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(inner.x + 160f, y, inner.width - 160f, 28f),
                "HospitalTotalXpLabel".Translate(Mathf.RoundToInt(rep.TotalXp)));
            Text.Anchor = TextAnchor.UpperLeft;

            // XP Progress bar toward next star
            y += 34f;
            Rect barRect = new Rect(inner.x, y, inner.width, 24f);
            float fillPct = xpPerStar > 0 ? Mathf.Clamp01(xpIntoStar / xpPerStar) : 1f;
            Widgets.FillableBar(barRect, fillPct);
            Text.Anchor = TextAnchor.MiddleCenter;
            string barLabel = (tier == HospitalTier.WorldMedicalSanctuary && stars >= HospitalReputation.StarsPerTier)
                ? "HospitalMaxPrestigeReached".Translate()
                : "HospitalNextStarProgress".Translate(Mathf.RoundToInt(xpIntoStar), xpPerStar);
            Widgets.Label(barRect, barLabel);
            Text.Anchor = TextAnchor.UpperLeft;

            // Active Prestige bonuses
            y += 32f;
            int tierBonusPct = (int)tier * 5;
            Widgets.Label(new Rect(inner.x, y, inner.width, 40f),
                "HospitalPrestigeBonuses".Translate(tierBonusPct, tierBonusPct, tierBonusPct));

            // Combined effective totals (Settings + Prestige + Alignment + Chaos)
            y += 44f;
            bool charity = hospital != null && hospital.CharityMode;
            string stdSilver = charity ? "0%" : rep.GetEffectiveStandardSilverMultiplier().ToString("0%");
            string surgSilver = charity ? "0%" : rep.GetEffectiveSurgerySilverMultiplier().ToString("0%");
            string goodwill = rep.GetEffectiveGoodwillMultiplier().ToString("0%");
            string gifts = rep.GetEffectiveGiftChance(charity).ToString("0%");
            GUI.color = new Color(0.82f, 0.92f, 1f);
            Widgets.Label(new Rect(inner.x, y, inner.width, 44f),
                "HospitalEffectiveTotals".Translate(stdSilver, surgSilver, goodwill, gifts));
            GUI.color = Color.white;
        }

        private static void DrawAlignmentCard(Rect rect, HospitalReputation rep)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(12f);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 28f), "HospitalAlignmentTitle".Translate());
            Text.Font = GameFont.Small;

            float y = inner.y + 32f;
            if (!HospitalMod.Settings.EnableAlignmentSystem)
            {
                GUI.color = MutedStarColor;
                Widgets.Label(new Rect(inner.x, y, inner.width, 60f), "HospitalAlignmentDisabledHint".Translate());
                GUI.color = Color.white;
                return;
            }

            HospitalAlignment active = rep.Alignment;
            GUI.color = GetAlignmentColor(active);
            Widgets.Label(new Rect(inner.x, y, inner.width, 24f), HospitalReputation.GetAlignmentLabel(active));
            GUI.color = Color.white;

            y += 24f;
            Widgets.Label(new Rect(inner.x, y, inner.width, 44f), HospitalReputation.GetAlignmentDesc(active));

            y += 50f;
            float maxScore = Mathf.Max(50f, rep.AltruismScore, rep.CorporateScore, rep.ClandestineScore);
            DrawAxisBar(new Rect(inner.x, y, inner.width, 22f), "HospitalAlignment_Altruistic".Translate(), rep.AltruismScore, maxScore, AltruisticColor);
            y += 28f;
            DrawAxisBar(new Rect(inner.x, y, inner.width, 22f), "HospitalAlignment_Corporate".Translate(), rep.CorporateScore, maxScore, CorporateColor);
            y += 28f;
            DrawAxisBar(new Rect(inner.x, y, inner.width, 22f), "HospitalAlignment_Clandestine".Translate(), rep.ClandestineScore, maxScore, ClandestineColor);
        }

        private static void DrawAxisBar(Rect rect, string label, float score, float maxScore, Color color)
        {
            float labelWidth = 120f;
            Widgets.Label(new Rect(rect.x, rect.y, labelWidth, rect.height), label);
            Rect barRect = new Rect(rect.x + labelWidth + 6f, rect.y + 2f, rect.width - labelWidth - 6f, rect.height - 4f);
            Widgets.DrawBoxSolid(barRect, new Color(0.15f, 0.15f, 0.15f, 0.85f));
            float pct = Mathf.Clamp01(score / maxScore);
            Widgets.DrawBoxSolid(new Rect(barRect.x, barRect.y, barRect.width * pct, barRect.height), color * 0.85f);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(barRect, $"{score:0}");
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static void DrawPillarsCard(Rect rect, HospitalReputation rep, HospitalMapComponent hospital)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(12f);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 28f), "HospitalPerformanceTitle".Translate());
            Text.Font = GameFont.Small;

            float y = inner.y + 34f;
            float halfW = (inner.width - 12f) * 0.5f;

            Widgets.Label(new Rect(inner.x, y, halfW, 24f),
                "HospitalStatSurvivalRate".Translate(rep.SurvivalRate.ToString("0.0%")));
            Widgets.Label(new Rect(inner.x + halfW + 12f, y, halfW, 24f),
                "HospitalStatAvgRating".Translate(rep.RatingCount > 0 ? $"{rep.AverageRating:0}%" : "-"));

            y += 26f;
            Widgets.Label(new Rect(inner.x, y, halfW, 24f),
                "HospitalStatCuredDied".Translate(rep.TotalPatientsCured, rep.TotalPatientsDied));
            Widgets.Label(new Rect(inner.x + halfW + 12f, y, halfW, 24f),
                "HospitalStatAvgStay".Translate(rep.StayHoursCount > 0 ? rep.AverageStayHours.ToString("0.0") : "-"));

            y += 26f;
            Widgets.Label(new Rect(inner.x, y, halfW, 24f),
                "HospitalStatSurgeries".Translate(rep.TotalSurgeriesSucceeded, rep.TotalSurgeriesFailed));
            Widgets.Label(new Rect(inner.x + halfW + 12f, y, halfW, 24f),
                "HospitalStatAvgRoom".Translate(rep.RoomScoreCount > 0 ? rep.AverageRoomImpressiveness.ToString("0") : "-"));

            y += 26f;
            Widgets.Label(new Rect(inner.x, y, halfW, 24f),
                "HospitalStatCharityCount".Translate(rep.TotalCharityTreated));
            Widgets.Label(new Rect(inner.x + halfW + 12f, y, halfW, 24f),
                "HospitalStatBedsOverview".Translate(hospital.ActivePatientCount(), hospital.BedCount()));
        }

        private void DrawLedgerCard(Rect rect, HospitalReputation rep)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(12f);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 28f), "HospitalRecentLedgerTitle".Translate());
            Text.Font = GameFont.Small;

            Rect listOutRect = new Rect(inner.x, inner.y + 32f, inner.width, inner.height - 32f);
            if (rep.RecentLogs == null || rep.RecentLogs.Count == 0)
            {
                GUI.color = MutedStarColor;
                Widgets.Label(listOutRect, "HospitalRecentLedgerEmpty".Translate());
                GUI.color = Color.white;
                return;
            }

            float rowHeight = 24f;
            Rect viewRect = new Rect(0f, 0f, listOutRect.width - 16f, rep.RecentLogs.Count * rowHeight);
            Widgets.BeginScrollView(listOutRect, ref ledgerScrollPos, viewRect);

            for (int i = 0; i < rep.RecentLogs.Count; i++)
            {
                ReputationLogEntry entry = rep.RecentLogs[i];
                Rect row = new Rect(0f, i * rowHeight, viewRect.width, rowHeight);
                if (i % 2 == 1)
                {
                    Widgets.DrawLightHighlight(row);
                }

                Rect deltaRect = new Rect(row.x + 4f, row.y, 64f, row.height);
                GUI.color = entry.DeltaXp >= 0 ? PositiveColor : NegativeColor;
                string deltaText = entry.DeltaXp >= 0 ? $"+{entry.DeltaXp} XP" : $"{entry.DeltaXp} XP";
                Widgets.Label(deltaRect, deltaText);
                GUI.color = Color.white;

                Rect reasonRect = new Rect(deltaRect.xMax + 6f, row.y, row.width - deltaRect.width - 10f, row.height);
                Widgets.Label(reasonRect, entry.Reason);
            }

            Widgets.EndScrollView();
        }

        private static string BuildStarsString(int filled, int total)
        {
            char[] chars = new char[total];
            for (int i = 0; i < total; i++)
            {
                chars[i] = i < filled ? '\u2605' : '\u2606';
            }
            return new string(chars);
        }

        private static Color GetAlignmentColor(HospitalAlignment alignment)
        {
            switch (alignment)
            {
                case HospitalAlignment.Altruistic: return AltruisticColor;
                case HospitalAlignment.Corporate: return CorporateColor;
                case HospitalAlignment.Clandestine: return ClandestineColor;
                default: return Color.white;
            }
        }
    }
}
