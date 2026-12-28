using System.Collections.Generic;
using Hospital.Utilities;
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
            Overview = 1,
            Specializations = 2,
            AcademyContracts = 3,
            Rooms = 4,
            Staff = 5
        }

        private static PawnTableDef pawnTableDef;
        private HospitalTab currentTab = HospitalTab.Patients;
        private Vector2 ledgerScrollPos = Vector2.zero;
        private Vector2 specScrollPos = Vector2.zero;
        private Vector2 academyScrollPos = Vector2.zero;
        private Vector2 contractsScrollPos = Vector2.zero;
        private Vector2 roomsScrollPos = Vector2.zero;
        private Vector2 staffScrollPos = Vector2.zero;
        private HospitalStaffRole selectedStaffBrush = HospitalStaffRole.Doctor;

        private static readonly Color GoldColor = new Color(1f, 0.84f, 0.25f);
        private static readonly Color MutedStarColor = new Color(0.45f, 0.45f, 0.45f);
        private static readonly Color PositiveColor = new Color(0.45f, 0.90f, 0.45f);
        private static readonly Color NegativeColor = new Color(0.95f, 0.42f, 0.42f);
        private static readonly Color AltruisticColor = new Color(0.35f, 0.78f, 0.95f);
        private static readonly Color CorporateColor = new Color(0.95f, 0.78f, 0.30f);
        private static readonly Color ClandestineColor = new Color(0.85f, 0.38f, 0.55f);

        public override PawnTableDef PawnTableDef => pawnTableDef ??= DefDatabase<PawnTableDef>.GetNamed("Patients");

        public override IEnumerable<Pawn> Pawns => Find.CurrentMap.GetComponent<HospitalMapComponent>().ActivePatientsList();

        private static bool HasAnyExtraTabs =>
            HospitalMod.Settings.EnableReputationSystem
            || HospitalMod.Settings.EnableRoomTiersAndWards
            || HospitalMod.Settings.EnableMedicalAcademy
            || HospitalMod.Settings.EnableFactionContracts
            || HospitalMod.Settings.EnableStaffSchedule
            || HospitalMod.Settings.EnableMedicalGazette
            || HospitalMod.Settings.EnableHealthInsurance
            || HospitalMod.Settings.EnableAlignmentExclusives;

        public override float ExtraTopSpace => HasAnyExtraTabs ? 38f : 0f;

        public override Vector2 RequestedTabSize
        {
            get
            {
                Vector2 baseSize = base.RequestedTabSize;
                if (HasAnyExtraTabs)
                {
                    if (currentTab != HospitalTab.Patients)
                    {
                        float desiredHeight = (currentTab == HospitalTab.Specializations || currentTab == HospitalTab.AcademyContracts || currentTab == HospitalTab.Rooms || currentTab == HospitalTab.Staff)
                            ? 580f
                            : (HospitalCharterUtility.IsEnabled || AlliedDefenseUtility.IsEnabled ? 610f : 520f);
                        return new Vector2(Mathf.Max(baseSize.x, 1080f), Mathf.Max(baseSize.y, desiredHeight));
                    }
                    return new Vector2(Mathf.Max(baseSize.x, 1080f), baseSize.y);
                }
                return baseSize;
            }
        }

        private void SwitchTab(HospitalTab tab)
        {
            if (currentTab == tab) return;
            currentTab = tab;
            SetInitialSizeAndPosition();
        }

        public override void DoWindowContents(Rect rect)
        {
            if (!HasAnyExtraTabs)
            {
                currentTab = HospitalTab.Patients;
                base.DoWindowContents(rect);
                return;
            }

            if (currentTab == HospitalTab.Overview && !HospitalMod.Settings.EnableReputationSystem)
            {
                SwitchTab(HospitalTab.Patients);
            }
            if (currentTab == HospitalTab.Specializations && (!HospitalMod.Settings.EnableReputationSystem || !HospitalMod.Settings.EnableSpecializations))
            {
                SwitchTab(HospitalTab.Patients);
            }
            if (currentTab == HospitalTab.AcademyContracts && !HospitalAcademy.IsEnabled && !HospitalContracts.IsEnabled && !HospitalInsuranceManager.IsEnabled)
            {
                SwitchTab(HospitalTab.Patients);
            }
            if (currentTab == HospitalTab.Rooms && !HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                SwitchTab(HospitalTab.Patients);
            }
            if (currentTab == HospitalTab.Staff && !HospitalMod.Settings.EnableStaffSchedule)
            {
                SwitchTab(HospitalTab.Patients);
            }

            HospitalMapComponent hospital = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
            DrawTopBar(new Rect(rect.x, rect.y, rect.width, 32f), hospital);

            if (currentTab == HospitalTab.Patients)
            {
                base.DoWindowContents(rect);
            }
            else if (currentTab == HospitalTab.Overview)
            {
                Rect bodyRect = new Rect(rect.x, rect.y + ExtraTopSpace, rect.width, rect.height - ExtraTopSpace);
                DrawOverview(bodyRect, hospital);
            }
            else if (currentTab == HospitalTab.Specializations)
            {
                Rect bodyRect = new Rect(rect.x, rect.y + ExtraTopSpace, rect.width, rect.height - ExtraTopSpace);
                DrawSpecializations(bodyRect, hospital);
            }
            else if (currentTab == HospitalTab.Rooms)
            {
                Rect bodyRect = new Rect(rect.x, rect.y + ExtraTopSpace, rect.width, rect.height - ExtraTopSpace);
                DrawRoomsTab(bodyRect, hospital);
            }
            else if (currentTab == HospitalTab.Staff)
            {
                Rect bodyRect = new Rect(rect.x, rect.y + ExtraTopSpace, rect.width, rect.height - ExtraTopSpace);
                DrawStaffTab(bodyRect, hospital);
            }
            else
            {
                Rect bodyRect = new Rect(rect.x, rect.y + ExtraTopSpace, rect.width, rect.height - ExtraTopSpace);
                DrawAcademyAndContracts(bodyRect, hospital);
            }
        }

        private void DrawTopBar(Rect barRect, HospitalMapComponent hospital)
        {
            float cursorX = barRect.x;
            Text.Font = GameFont.Small;

            string patientsLabel = "HospitalTabPatients".Translate();
            float patientsW = Mathf.Max(92f, Text.CalcSize(patientsLabel).x + 22f);
            Rect patientsTabRect = new Rect(cursorX, barRect.y, patientsW, 28f);
            DrawTabButton(patientsTabRect, patientsLabel, currentTab == HospitalTab.Patients, () => SwitchTab(HospitalTab.Patients));
            cursorX = patientsTabRect.xMax + 6f;

            if (HospitalMod.Settings.EnableReputationSystem)
            {
                string overviewLabel = "HospitalTabOverview".Translate();
                float overviewW = Mathf.Max(140f, Text.CalcSize(overviewLabel).x + 22f);
                Rect overviewTabRect = new Rect(cursorX, barRect.y, overviewW, 28f);
                DrawTabButton(overviewTabRect, overviewLabel, currentTab == HospitalTab.Overview, () => SwitchTab(HospitalTab.Overview));
                cursorX = overviewTabRect.xMax + 6f;

                if (HospitalMod.Settings.EnableSpecializations)
                {
                    int avail = hospital?.Specializations != null && hospital.Reputation != null
                        ? hospital.Specializations.GetAvailablePoints(hospital.Reputation)
                        : 0;
                    string specTabLabel = avail > 0
                        ? $"{("HospitalTabSpecializations".Translate())} ({avail})"
                        : "HospitalTabSpecializations".Translate().ToString();
                    float specW = Mathf.Max(125f, Text.CalcSize(specTabLabel).x + 22f);
                    Rect specTabRect = new Rect(cursorX, barRect.y, specW, 28f);
                    DrawTabButton(specTabRect, specTabLabel, currentTab == HospitalTab.Specializations, () => SwitchTab(HospitalTab.Specializations));
                    cursorX = specTabRect.xMax + 6f;
                }
            }

            if (HospitalAcademy.IsEnabled || HospitalContracts.IsEnabled || HospitalInsuranceManager.IsEnabled)
            {
                string acadLabel = "HospitalTabAcademyContracts".Translate();
                float acadW = Mathf.Max(140f, Text.CalcSize(acadLabel).x + 22f);
                Rect acadTabRect = new Rect(cursorX, barRect.y, acadW, 28f);
                DrawTabButton(acadTabRect, acadLabel, currentTab == HospitalTab.AcademyContracts, () => SwitchTab(HospitalTab.AcademyContracts));
                cursorX = acadTabRect.xMax + 6f;
            }

            if (HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                hospital?.RoomOverlay?.EnsureFresh();
                int warnCount = hospital?.RoomOverlay?.WarningBeds?.Count ?? 0;
                string roomsLabel = warnCount > 0
                    ? $"{"HospitalTabRooms".Translate()} (⚠{warnCount})"
                    : "HospitalTabRooms".Translate().ToString();
                float roomsW = Mathf.Max(110f, Text.CalcSize(roomsLabel).x + 20f);
                Rect roomsTabRect = new Rect(cursorX, barRect.y, roomsW, 28f);
                DrawTabButton(roomsTabRect, roomsLabel, currentTab == HospitalTab.Rooms, () => SwitchTab(HospitalTab.Rooms));
                cursorX = roomsTabRect.xMax + 6f;
            }

            if (HospitalMod.Settings.EnableStaffSchedule)
            {
                string staffLabel = "HospitalTabStaff".Translate();
                float staffW = Mathf.Max(105f, Text.CalcSize(staffLabel).x + 20f);
                Rect staffTabRect = new Rect(cursorX, barRect.y, staffW, 28f);
                DrawTabButton(staffTabRect, staffLabel, currentTab == HospitalTab.Staff, () => SwitchTab(HospitalTab.Staff));
                cursorX = staffTabRect.xMax + 6f;
            }

            if (HospitalGazette.IsEnabled && hospital?.Gazette != null)
            {
                string gazLabel = "HospitalTabGazetteBtn".Translate();
                float gazW = Mathf.Max(90f, Text.CalcSize(gazLabel).x + 18f);
                Rect gazBtn = new Rect(cursorX, barRect.y, gazW, 28f);
                if (Widgets.ButtonText(gazBtn, gazLabel))
                {
                    Find.WindowStack.Add(new Dialog_HospitalGazette(hospital));
                }
                cursorX = gazBtn.xMax + 6f;
            }

            if (HospitalAlignmentExclusives.IsEnabled && hospital?.AlignmentExclusives != null)
            {
                string polLabel = "HospitalTabAlignmentPoliciesBtn".Translate();
                float polW = Mathf.Max(95f, Text.CalcSize(polLabel).x + 18f);
                Rect polBtn = new Rect(cursorX, barRect.y, polW, 28f);
                if (Widgets.ButtonText(polBtn, polLabel))
                {
                    OpenAlignmentPoliciesMenu(hospital);
                }
                cursorX = polBtn.xMax + 6f;
            }

            float rightStart = cursorX + 8f;
            if (!HospitalMod.Settings.EnableReputationSystem || hospital?.Reputation == null) return;
            if (barRect.xMax - rightStart < 60f) return;

            HospitalReputation rep = hospital.Reputation;
            rep.ComputeProgress(out HospitalTier tier, out int stars, out _, out _);
            string starsText = BuildStarsString(stars, HospitalReputation.StarsPerTier);
            string summary = $"{HospitalReputation.GetTierLabel(tier)}  {starsText}";
            if (HospitalMod.Settings.EnableAlignmentSystem)
            {
                summary += $"  |  {rep.GetHybridIdentityLabel()}";
            }
            if ((hospital.CharityProgram != null && hospital.CharityProgram.Enabled) || hospital.CharityMode)
            {
                summary += $"  |  {"HospitalCharityBadge".Translate()}";
            }
            if (HospitalCharterUtility.IsEnabled && hospital.Charter != HospitalCharter.Standard)
            {
                summary += $"  |  {HospitalCharterUtility.GetLabel(hospital.Charter)}";
            }

            Rect summaryRect = new Rect(rightStart, barRect.y, barRect.xMax - rightStart, 28f);
            bool prevWrap = Text.WordWrap;
            GameFont prevFont = Text.Font;
            Text.Font = GameFont.Tiny;
            Text.WordWrap = false;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = GoldColor;
            Widgets.Label(summaryRect, summary.Truncate(summaryRect.width));
            TooltipHandler.TipRegion(summaryRect, summary);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = prevWrap;
            Text.Font = prevFont;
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

            float topOffset = 0f;
            if (HospitalCharterUtility.IsEnabled || AlliedDefenseUtility.IsEnabled)
            {
                float charterCardHeight = 84f;
                DrawCharterAndGarrisonBanner(new Rect(rect.x, rect.y, rect.width, charterCardHeight), hospital);
                topOffset = charterCardHeight + 10f;
            }

            Rect contentRect = new Rect(rect.x, rect.y + topOffset, rect.width, rect.height - topOffset);

            float colGap = 14f;
            float leftWidth = (contentRect.width - colGap) * 0.46f;
            float rightWidth = contentRect.width - colGap - leftWidth;

            Rect leftCol = new Rect(contentRect.x, contentRect.y, leftWidth, contentRect.height);
            Rect rightCol = new Rect(contentRect.x + leftWidth + colGap, contentRect.y, rightWidth, contentRect.height);

            // Left column: Prestige card + Alignment card
            float prestigeHeight = 212f;
            DrawPrestigeCard(new Rect(leftCol.x, leftCol.y, leftCol.width, prestigeHeight), rep, hospital);
            DrawAlignmentCard(new Rect(leftCol.x, leftCol.y + prestigeHeight + 12f, leftCol.width, leftCol.height - prestigeHeight - 12f), rep);

            // Right column: Performance Pillars + Recent Ledger
            float pillarsHeight = 155f;
            DrawPillarsCard(new Rect(rightCol.x, rightCol.y, rightCol.width, pillarsHeight), rep, hospital);
            DrawLedgerCard(new Rect(rightCol.x, rightCol.y + pillarsHeight + 12f, rightCol.width, rightCol.height - pillarsHeight - 12f), rep);
        }

        private static void DrawCharterAndGarrisonBanner(Rect rect, HospitalMapComponent hospital)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);

            bool showCharter = HospitalCharterUtility.IsEnabled;
            bool showGarrison = AlliedDefenseUtility.IsEnabled;

            float rightX = inner.xMax;
            if (showGarrison)
            {
                int activeGuards = hospital.ActiveGarrisonCount();
                int garrisonBeds = hospital.GarrisonBedCount();
                int cap = System.Math.Min(AlliedGarrisonUtility.MaxGarrisonGuards, garrisonBeds);

                if (activeGuards > 0)
                {
                    float dismissW = 105f;
                    Rect dismissRect = new Rect(rightX - dismissW, inner.y + 8f, dismissW, 32f);
                    if (Widgets.ButtonText(dismissRect, "HospitalGarrisonDismissButton".Translate()))
                    {
                        AlliedGarrisonUtility.DismissGarrison(hospital.map, hospital);
                    }
                    rightX = dismissRect.x - 6f;
                }

                float reqW = 185f;
                Rect reqRect = new Rect(rightX - reqW, inner.y + 8f, reqW, 32f);
                string reqLabel = "HospitalGarrisonButton".Translate(activeGuards, cap);
                TooltipHandler.TipRegion(reqRect, "HospitalGarrisonButtonTooltip".Translate(garrisonBeds));
                if (Widgets.ButtonText(reqRect, reqLabel))
                {
                    AlliedGarrisonUtility.TryRequestGarrison(hospital.map, hospital);
                }
                rightX = reqRect.x - 8f;
            }

            if (showCharter)
            {
                float btnWidth = 175f;
                Rect btnRect = new Rect(rightX - btnWidth, inner.y + 8f, btnWidth, 32f);
                if (Widgets.ButtonText(btnRect, "HospitalCharterChangeButton".Translate()))
                {
                    List<FloatMenuOption> opts = new List<FloatMenuOption>(4);
                    foreach (HospitalCharter c in System.Enum.GetValues(typeof(HospitalCharter)))
                    {
                        HospitalCharter localCharter = c;
                        opts.Add(new FloatMenuOption(
                            HospitalCharterUtility.GetLabel(localCharter),
                            delegate
                            {
                                hospital.Charter = localCharter;
                                Messages.Message("HospitalCharterChanged".Translate(HospitalCharterUtility.GetLabel(localCharter)), MessageTypeDefOf.NeutralEvent, false);
                            }));
                    }
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
                rightX = btnRect.x - 10f;

                Text.Font = GameFont.Medium;
                GUI.color = GoldColor;
                Widgets.Label(new Rect(inner.x, inner.y - 2f, rightX - inner.x, 26f),
                    "HospitalCharterBannerTitle".Translate(HospitalCharterUtility.GetLabel(hospital.Charter)));
                GUI.color = Color.white;
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.84f, 0.88f, 0.94f);
                Rect descRect = new Rect(inner.x, inner.y + 24f, rightX - inner.x, inner.height - 22f);
                string charterDesc = HospitalCharterUtility.GetDescription(hospital.Charter);
                Widgets.Label(descRect, charterDesc);
                TooltipHandler.TipRegion(descRect, charterDesc);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
            else if (showGarrison)
            {
                Text.Font = GameFont.Medium;
                GUI.color = GoldColor;
                Widgets.Label(new Rect(inner.x, inner.y - 2f, rightX - inner.x, 26f),
                    "HospitalGarrisonBannerTitle".Translate(hospital.ActiveGarrisonCount(), hospital.GarrisonBedCount()));
                GUI.color = Color.white;
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.84f, 0.88f, 0.94f);
                Widgets.Label(new Rect(inner.x, inner.y + 24f, rightX - inner.x, 28f),
                    "HospitalGarrisonBannerDesc".Translate());
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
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

            // Active Prestige bonuses (+3% per tier, up to +33% at Tier 11)
            y += 32f;
            int tierBonusPct = (int)tier * 3;
            Widgets.Label(new Rect(inner.x, y, inner.width, 40f),
                "HospitalPrestigeBonuses".Translate(tierBonusPct, tierBonusPct, tierBonusPct));

            // Combined effective totals (Settings + Prestige + Alignment + Specializations + Chaos)
            y += 44f;
            bool charity = hospital != null && ((hospital.CharityProgram != null && hospital.CharityProgram.IsUnlimitedActive) || hospital.CharityMode);
            HospitalSpecializations specs = hospital?.Specializations;
            string stdSilver = charity ? "0%" : rep.GetEffectiveStandardSilverMultiplier().ToString("0%");
            string surgSilver = charity ? "0%" : rep.GetEffectiveSurgerySilverMultiplier(specs).ToString("0%");
            string goodwill = rep.GetEffectiveGoodwillMultiplier(specs).ToString("0%");
            string gifts = rep.GetEffectiveGiftChance(charity, specs).ToString("0%");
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

            HospitalAlignment primary = rep.Alignment;
            HospitalAlignment secondary = rep.SecondaryAlignment;
            GUI.color = GetAlignmentColor(primary);
            Widgets.Label(new Rect(inner.x, y, inner.width, 24f), rep.GetHybridIdentityLabel());
            GUI.color = Color.white;

            y += 22f;
            if (primary != HospitalAlignment.Balanced)
            {
                Text.Font = GameFont.Tiny;
                string focusLine = secondary != HospitalAlignment.Balanced
                    ? "HospitalAlignmentHybridBadges".Translate(HospitalReputation.GetAlignmentLabel(primary), HospitalReputation.GetAlignmentLabel(secondary)).ToString()
                    : "HospitalAlignmentPrimaryOnlyBadge".Translate(HospitalReputation.GetAlignmentLabel(primary)).ToString();
                GUI.color = new Color(0.84f, 0.88f, 0.94f);
                Widgets.Label(new Rect(inner.x, y, inner.width, 20f), focusLine);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                y += 18f;
            }

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, y, inner.width, 38f), rep.GetHybridIdentityDesc());
            Text.Font = GameFont.Small;

            y += 42f;
            float maxScore = Mathf.Max(50f, rep.AltruismScore, rep.CorporateScore, rep.ClandestineScore);
            DrawAxisBar(new Rect(inner.x, y, inner.width, 22f), "HospitalAlignment_Altruistic".Translate(), rep.AltruismScore, maxScore, AltruisticColor, rep.GetAlignmentLevel(HospitalAlignment.Altruistic));
            y += 26f;
            DrawAxisBar(new Rect(inner.x, y, inner.width, 22f), "HospitalAlignment_Corporate".Translate(), rep.CorporateScore, maxScore, CorporateColor, rep.GetAlignmentLevel(HospitalAlignment.Corporate));
            y += 26f;
            DrawAxisBar(new Rect(inner.x, y, inner.width, 22f), "HospitalAlignment_Clandestine".Translate(), rep.ClandestineScore, maxScore, ClandestineColor, rep.GetAlignmentLevel(HospitalAlignment.Clandestine));
        }

        private static void DrawAxisBar(Rect rect, string label, float score, float maxScore, Color color, int level)
        {
            float labelWidth = 100f;
            float badgeWidth = 96f;
            Widgets.Label(new Rect(rect.x, rect.y, labelWidth, rect.height), label);

            Rect barRect = new Rect(rect.x + labelWidth + 6f, rect.y + 2f, rect.width - labelWidth - badgeWidth - 14f, rect.height - 4f);
            Widgets.DrawBoxSolid(barRect, new Color(0.15f, 0.15f, 0.15f, 0.85f));
            float pct = Mathf.Clamp01(score / maxScore);
            Widgets.DrawBoxSolid(new Rect(barRect.x, barRect.y, barRect.width * pct, barRect.height), color * 0.85f);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(barRect, $"{score:0}");

            Rect badgeRect = new Rect(barRect.xMax + 6f, rect.y + 1f, badgeWidth, rect.height - 2f);
            string badgeText;
            Color badgeBg;
            Color badgeFg;
            if (level == 2)
            {
                badgeText = "HospitalAlignmentLevel2Badge".Translate();
                badgeBg = color * 0.35f;
                badgeBg.a = 0.95f;
                badgeFg = Color.white;
            }
            else if (level == 1)
            {
                badgeText = "HospitalAlignmentLevel1Badge".Translate();
                badgeBg = color * 0.22f;
                badgeBg.a = 0.90f;
                badgeFg = new Color(0.92f, 0.94f, 0.96f);
            }
            else
            {
                badgeText = "HospitalAlignmentLevel0Badge".Translate();
                badgeBg = new Color(0.16f, 0.17f, 0.19f, 0.75f);
                badgeFg = MutedStarColor;
            }

            Widgets.DrawBoxSolid(badgeRect, badgeBg);
            Text.Font = GameFont.Tiny;
            GUI.color = badgeFg;
            Widgets.Label(badgeRect, badgeText);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            TooltipHandler.TipRegion(badgeRect, "HospitalAlignmentLevelTooltip".Translate());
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

        private void DrawSpecializations(Rect rect, HospitalMapComponent hospital)
        {
            if (hospital?.Reputation == null || hospital.Specializations == null) return;

            HospitalReputation rep = hospital.Reputation;
            HospitalSpecializations specs = hospital.Specializations;

            int totalPoints = specs.GetTotalPoints(rep);
            int availablePoints = specs.GetAvailablePoints(rep);

            // Header bar with point count, hint, and Respec button
            Rect headerRect = new Rect(rect.x, rect.y, rect.width, 66f);
            Widgets.DrawMenuSection(headerRect);
            Rect hInner = headerRect.ContractedBy(10f);

            float respecWidth = 230f;
            Rect respecRect = new Rect(hInner.xMax - respecWidth, hInner.y + 6f, respecWidth, 30f);

            Text.Font = GameFont.Medium;
            GUI.color = availablePoints > 0 ? GoldColor : Color.white;
            Widgets.Label(new Rect(hInner.x, hInner.y - 2f, respecRect.x - hInner.x - 10f, 28f),
                "HospitalSpecPointsHeader".Translate(availablePoints, totalPoints));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            Rect hintRect = new Rect(hInner.x, hInner.y + 26f, respecRect.x - hInner.x - 10f, 22f);
            GUI.color = new Color(0.82f, 0.86f, 0.92f);
            Widgets.Label(hintRect, "HospitalSpecPointsHint".Translate());
            GUI.color = Color.white;

            float cooldownDays = specs.GetRespecCooldownDaysRemaining();
            string respecLabel;
            if (cooldownDays > 0f)
            {
                respecLabel = "HospitalSpecRespecCooldownButton".Translate(cooldownDays.ToString("0.0"));
            }
            else if (HospitalMod.Settings.SpecializationRespecCooldownDays <= 0)
            {
                respecLabel = "HospitalSpecRespecFreeButton".Translate();
            }
            else
            {
                respecLabel = "HospitalSpecRespecButton".Translate(HospitalMod.Settings.SpecializationRespecCooldownDays);
            }

            bool canRespec = specs.CanRespec();
            GUI.color = canRespec ? Color.white : MutedStarColor;
            if (Widgets.ButtonText(respecRect, respecLabel, active: canRespec) && canRespec)
            {
                specs.TryRespec();
            }
            GUI.color = Color.white;

            // Scrollable list of the 5 specialization tracks
            Rect listOuter = new Rect(rect.x, headerRect.yMax + 10f, rect.width, rect.height - headerRect.height - 10f);
            float cardHeight = 132f;
            float cardGap = 8f;
            float viewHeight = HospitalSpecializations.TrackCount * (cardHeight + cardGap);
            Rect viewRect = new Rect(0f, 0f, listOuter.width - 16f, viewHeight);

            Widgets.BeginScrollView(listOuter, ref specScrollPos, viewRect);
            for (int i = 0; i < HospitalSpecializations.TrackCount; i++)
            {
                HospitalSpecialization spec = (HospitalSpecialization)i;
                Rect cardRect = new Rect(0f, i * (cardHeight + cardGap), viewRect.width, cardHeight);
                DrawSpecializationCard(cardRect, spec, specs, rep, hospital.map);
            }
            Widgets.EndScrollView();
        }

        private static void DrawSpecializationCard(Rect rect, HospitalSpecialization spec, HospitalSpecializations specs, HospitalReputation rep, Map map)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);

            int level = specs.GetRawLevel(spec);
            bool maxed = level >= HospitalSpecializations.MaxLevelPerTrack;
            bool canUpgrade = specs.CanUpgrade(spec, rep);

            // Top row: Track Name + Level badge + Unlock button
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, 420f, 26f), HospitalSpecializations.GetTrackLabel(spec));
            Text.Font = GameFont.Small;

            Rect levelBadge = new Rect(inner.x + 426f, inner.y + 2f, 110f, 24f);
            GUI.color = level > 0 ? GoldColor : MutedStarColor;
            Widgets.Label(levelBadge, "HospitalSpecLevelBadge".Translate(level, HospitalSpecializations.MaxLevelPerTrack));
            GUI.color = Color.white;

            float btnWidth = 175f;
            Rect btnRect = new Rect(inner.xMax - btnWidth, inner.y, btnWidth, 26f);
            if (maxed)
            {
                GUI.color = PositiveColor;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(btnRect, "HospitalSpecMaxed".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
            else
            {
                string btnLabel = "HospitalSpecUnlockLevel".Translate(level + 1);
                GUI.color = canUpgrade ? Color.white : MutedStarColor;
                if (Widgets.ButtonText(btnRect, btnLabel, active: canUpgrade) && canUpgrade)
                {
                    specs.TryUpgrade(spec, rep, map);
                }
                GUI.color = Color.white;
            }

            // Track summary
            float y = inner.y + 28f;
            GUI.color = new Color(0.80f, 0.84f, 0.90f);
            Widgets.Label(new Rect(inner.x, y, inner.width, 20f), HospitalSpecializations.GetTrackSummary(spec));
            GUI.color = Color.white;

            // 3 Level columns side by side
            y += 24f;
            float colGap = 8f;
            float colWidth = (inner.width - colGap * 2f) / 3f;
            float colHeight = inner.yMax - y;

            for (int lvl = 1; lvl <= HospitalSpecializations.MaxLevelPerTrack; lvl++)
            {
                Rect box = new Rect(inner.x + (lvl - 1) * (colWidth + colGap), y, colWidth, colHeight);
                bool unlocked = level >= lvl;
                bool isNext = level + 1 == lvl;

                Color bg = unlocked
                    ? new Color(0.14f, 0.28f, 0.16f, 0.85f)
                    : (isNext ? new Color(0.22f, 0.22f, 0.26f, 0.85f) : new Color(0.14f, 0.14f, 0.16f, 0.70f));
                Widgets.DrawBoxSolid(box, bg);
                if (unlocked)
                {
                    GUI.color = PositiveColor * 0.65f;
                    Widgets.DrawBox(box, 1);
                    GUI.color = Color.white;
                }

                Rect boxInner = box.ContractedBy(5f);
                GUI.color = unlocked ? PositiveColor : (isNext ? GoldColor : MutedStarColor);
                string tierHeader = "HospitalSpecTierPrefix".Translate(lvl);
                Widgets.Label(new Rect(boxInner.x, boxInner.y, boxInner.width, 18f), tierHeader);

                GUI.color = unlocked ? Color.white : new Color(0.75f, 0.75f, 0.75f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(boxInner.x, boxInner.y + 17f, boxInner.width, boxInner.height - 17f),
                    HospitalSpecializations.GetLevelDescription(spec, lvl));
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
            }
        }

        private void DrawRoomsTab(Rect rect, HospitalMapComponent hospital)
        {
            if (hospital?.RoomOverlay == null) return;
            hospital.RoomOverlay.EnsureFresh(force: true);

            Rect headerRect = new Rect(rect.x, rect.y, rect.width, 82f);
            Widgets.DrawMenuSection(headerRect);
            Rect hInner = headerRect.ContractedBy(10f);

            float toggleW = 240f;
            Rect toggleBtn = new Rect(hInner.xMax - toggleW, hInner.y + 3f, toggleW, 30f);
            string toggleLbl = HospitalRoomOverlay.ShowRoomQualityOverlay
                ? "HospitalRoomsOverlayOnBtn".Translate()
                : "HospitalRoomsOverlayOffBtn".Translate();
            if (Widgets.ButtonText(toggleBtn, toggleLbl))
            {
                HospitalRoomOverlay.ShowRoomQualityOverlay = !HospitalRoomOverlay.ShowRoomQualityOverlay;
                hospital.RoomOverlay.MarkDirty();
            }

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(hInner.x, hInner.y - 2f, toggleBtn.x - hInner.x - 10f, 26f), "HospitalRoomsHeader".Translate());
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.82f, 0.86f, 0.92f);
            int emergencyBeds = hospital.EmergencyBedCount();
            string subText = emergencyBeds > 0
                ? $"{"HospitalRoomsSubtitle".Translate()}  |  {"HospitalRoomsEmergencyReserveCount".Translate(emergencyBeds)}"
                : "HospitalRoomsSubtitle".Translate().ToString();
            Widgets.Label(new Rect(hInner.x, hInner.y + 22f, toggleBtn.x - hInner.x - 10f, 18f), subText);

            // Phase 2: Hospital Beauty & VIP Attractiveness summary line
            VipAttractivenessBreakdown vip = HospitalBeautyUtility.ComputeVipAttractiveness(hospital.map, hospital);
            string vipLine = vip.HasVipSuite
                ? "HospitalVipAttractivenessLine".Translate(
                    vip.TotalChance.ToString("0%"),
                    vip.HospitalBeautyAverage.ToString("0.0"),
                    vip.CorridorBeautyAverage.ToString("0.0"))
                : "HospitalVipAttractivenessNoSuite".Translate(
                    vip.HospitalBeautyAverage.ToString("0.0"),
                    vip.CorridorBeautyAverage.ToString("0.0"));
            GUI.color = vip.HasVipSuite ? GoldColor : MutedStarColor;
            Rect vipRect = new Rect(hInner.x, hInner.y + 42f, hInner.width, 20f);
            Widgets.Label(vipRect, vipLine);
            TooltipHandler.TipRegion(vipRect, "HospitalVipAttractivenessTooltip".Translate(
                vip.BaseChance.ToString("0%"),
                vip.PrestigeBonus.ToString("0%"),
                vip.SuiteLuxuryBonus.ToString("0%"),
                vip.BeautyBonus.ToString("+0%;-0%;0%"),
                vip.SecurityBonus.ToString("0%")));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            Rect listOuter = new Rect(rect.x, headerRect.yMax + 10f, rect.width, rect.height - headerRect.height - 10f);
            Widgets.DrawMenuSection(listOuter);
            Rect listInner = listOuter.ContractedBy(10f);

            IReadOnlyList<HospitalRoomSnapshot> rooms = hospital.RoomOverlay.Rooms;
            List<ModularRoomSummary> modularRooms = HospitalAlignmentExclusives.ScanModularRooms(hospital.map);
            int totalEntries = (rooms?.Count ?? 0) + modularRooms.Count;
            if (totalEntries == 0)
            {
                GUI.color = MutedStarColor;
                Widgets.Label(listInner, "HospitalRoomsEmpty".Translate());
                GUI.color = Color.white;
                return;
            }

            float rowH = 58f;
            Rect viewRect = new Rect(0f, 0f, listInner.width - 16f, totalEntries * (rowH + 6f));
            Widgets.BeginScrollView(listInner, ref roomsScrollPos, viewRect);

            int bedRoomsCount = rooms?.Count ?? 0;
            for (int i = 0; i < bedRoomsCount; i++)
            {
                HospitalRoomSnapshot snap = rooms[i];
                Rect row = new Rect(0f, i * (rowH + 6f), viewRect.width, rowH);
                Widgets.DrawBoxSolid(row, i % 2 == 0 ? new Color(0.14f, 0.16f, 0.19f, 0.85f) : new Color(0.17f, 0.19f, 0.22f, 0.85f));
                Color statusCol = HospitalRoomOverlay.GetSnapshotColor(snap);
                Widgets.DrawBoxSolid(new Rect(row.x, row.y, 5f, row.height), statusCol);

                Rect inner = row.ContractedBy(8f);
                inner.xMin += 4f;

                float focusW = 105f;
                Rect focusBtn = new Rect(inner.xMax - focusW, inner.y + 6f, focusW, 30f);
                if (Widgets.ButtonText(focusBtn, "HospitalRoomsFocusBtn".Translate()))
                {
                    CameraJumper.TryJumpAndSelect(snap.RepresentativeBed);
                }

                float infoW = focusBtn.x - inner.x - 10f;
                string statusIcon = snap.HasWarning ? "⚠" : "✓";
                string wardSuffix = snap.HasSurgeryBed
                    ? $" • {"HospitalRoomSurgeryTag".Translate()}"
                    : (snap.PrimaryWardType != HospitalWardType.General ? $" • {RoomTierUtility.GetWardTypeLabel(snap.PrimaryWardType)}" : "");
                string titleLine = $"{statusIcon}  {RoomTierUtility.GetBedClassLabel(snap.HighestBedClass)}  ({snap.HospitalBedCount} {"HospitalRoomsBedsUnit".Translate()})  —  {RoomTierUtility.GetRoomTierLabel(snap.Evaluation.Tier)}{wardSuffix}";

                GUI.color = snap.HasWarning ? NegativeColor : PositiveColor;
                Widgets.Label(new Rect(inner.x, inner.y, infoW, 22f), titleLine);
                GUI.color = Color.white;

                Text.Font = GameFont.Tiny;
                string metrics = "HospitalRoomsMetricsLine".Translate(
                    snap.Evaluation.Impressiveness.ToString("0"),
                    snap.Evaluation.Cleanliness.ToString("0.0"),
                    snap.Evaluation.Beauty.ToString("0.0"),
                    snap.Evaluation.Space.ToString("0"));
                if (snap.HasWarning && snap.Evaluation.Bottleneck != RoomQualityBottleneck.None)
                {
                    metrics += "  |  " + RoomTierUtility.GetBottleneckTip(snap.Evaluation.Bottleneck);
                }
                GUI.color = new Color(0.84f, 0.88f, 0.92f);
                Widgets.Label(new Rect(inner.x, inner.y + 22f, infoW, 22f), metrics);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }

            for (int m = 0; m < modularRooms.Count; m++)
            {
                ModularRoomSummary mr = modularRooms[m];
                int rowIdx = bedRoomsCount + m;
                Rect row = new Rect(0f, rowIdx * (rowH + 6f), viewRect.width, rowH);
                Widgets.DrawBoxSolid(row, rowIdx % 2 == 0 ? new Color(0.14f, 0.16f, 0.19f, 0.85f) : new Color(0.17f, 0.19f, 0.22f, 0.85f));
                Color accent = mr.Type == ModularHospitalRoomType.TherapeuticGarden ? AltruisticColor : GoldColor;
                Widgets.DrawBoxSolid(new Rect(row.x, row.y, 5f, row.height), accent);

                Rect inner = row.ContractedBy(8f);
                inner.xMin += 4f;
                float focusW = 105f;
                Rect focusBtn = new Rect(inner.xMax - focusW, inner.y + 6f, focusW, 30f);
                if (Widgets.ButtonText(focusBtn, "HospitalRoomsFocusBtn".Translate()) && mr.Room != null)
                {
                    foreach (IntVec3 cell in mr.Room.Cells)
                    {
                        if (cell.IsValid)
                        {
                            CameraJumper.TryJump(new TargetInfo(cell, hospital.map));
                            break;
                        }
                    }
                }

                float infoW = focusBtn.x - inner.x - 10f;
                GUI.color = accent;
                Widgets.Label(new Rect(inner.x, inner.y, infoW, 22f),
                    $"★  {HospitalAlignmentExclusives.GetModularRoomLabel(mr.Type)}  —  {"HospitalModularRoomQuality".Translate(Mathf.RoundToInt(mr.QualityScore))}");
                GUI.color = new Color(0.84f, 0.88f, 0.92f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(inner.x, inner.y + 22f, infoW, 22f),
                    "HospitalModularRoomElementsLine".Translate(mr.KeyElementsCount));
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }

            Widgets.EndScrollView();
        }

        private void DrawAcademyAndContracts(Rect rect, HospitalMapComponent hospital)
        {
            if (hospital == null) return;

            float colGap = 14f;
            float leftWidth = (rect.width - colGap) * 0.50f;
            float rightWidth = rect.width - colGap - leftWidth;

            DrawAcademyPanel(new Rect(rect.x, rect.y, leftWidth, rect.height), hospital);
            DrawContractsPanel(new Rect(rect.x + leftWidth + colGap, rect.y, rightWidth, rect.height), hospital);
        }

        private void DrawAcademyPanel(Rect rect, HospitalMapComponent hospital)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(12f);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 28f), "HospitalAcademyTitle".Translate());
            Text.Font = GameFont.Small;

            float y = inner.y + 32f;
            if (!HospitalAcademy.IsEnabled || hospital.Academy == null)
            {
                GUI.color = MutedStarColor;
                Widgets.Label(new Rect(inner.x, y, inner.width, 50f), "HospitalAcademyDisabledHint".Translate());
                GUI.color = Color.white;
                return;
            }

            HospitalAcademy academy = hospital.Academy;
            academy.Cleanup();

            GUI.color = new Color(0.84f, 0.88f, 0.94f);
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, y, inner.width, 34f), "HospitalAcademyDesc".Translate());
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            // Action buttons: Visiting Workshop + Exchange Resident
            y += 38f;
            float halfW = (inner.width - 8f) / 2f;
            float workshopCd = academy.GetWorkshopCooldownDaysRemaining();
            string workshopLbl = workshopCd > 0f
                ? "HospitalWorkshopCooldownBtn".Translate(workshopCd.ToString("0.0"))
                : "HospitalWorkshopBtn".Translate(HospitalAcademy.WorkshopCostSilver);
            if (Widgets.ButtonText(new Rect(inner.x, y, halfW, 30f), workshopLbl))
            {
                academy.TryRunVisitingWorkshop(hospital.map);
            }

            float exchCd = academy.GetExchangeCooldownDaysRemaining();
            string exchLbl = exchCd > 0f
                ? "HospitalExchangeCooldownBtn".Translate(exchCd.ToString("0.0"))
                : "HospitalExchangeBtn".Translate();
            if (Widgets.ButtonText(new Rect(inner.x + halfW + 8f, y, halfW, 30f), exchLbl))
            {
                academy.TryAcceptExchangeResident(hospital.map, hospital);
            }

            // Colonist Mentorship roster
            y += 40f;
            Widgets.Label(new Rect(inner.x, y, inner.width, 22f), "HospitalAcademyRosterHeader".Translate());
            y += 24f;

            List<Pawn> colonists = hospital.map.mapPawns.FreeColonistsSpawned;
            Rect listRect = new Rect(inner.x, y, inner.width, inner.yMax - y);
            float rowH = 30f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, colonists.Count * rowH + 4f);

            Widgets.BeginScrollView(listRect, ref academyScrollPos, viewRect);
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn c = colonists[i];
                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 2f);
                if (i % 2 == 1) Widgets.DrawLightHighlight(row);

                int medLvl = c.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                Widgets.Label(new Rect(row.x + 4f, row.y + 4f, row.width - 160f, 22f),
                    $"{c.LabelShortCap}  ({SkillDefOf.Medicine.LabelCap}: {medLvl})");

                AcademyRole role = academy.GetRole(c);
                string roleLbl = role == AcademyRole.Mentor
                    ? "HospitalRoleMentor".Translate().ToString()
                    : (role == AcademyRole.Resident ? "HospitalRoleResident".Translate().ToString() : "HospitalRoleNone".Translate().ToString());

                GUI.color = role == AcademyRole.Mentor ? GoldColor : (role == AcademyRole.Resident ? AltruisticColor : Color.white);
                if (Widgets.ButtonText(new Rect(row.xMax - 148f, row.y + 2f, 144f, 24f), roleLbl))
                {
                    academy.CycleRole(c);
                }
                GUI.color = Color.white;
            }
            Widgets.EndScrollView();
        }

        private void DrawContractsPanel(Rect rect, HospitalMapComponent hospital)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(12f);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 28f), "HospitalContractsTitle".Translate());
            Text.Font = GameFont.Small;

            float y = inner.y + 32f;
            if (!HospitalContracts.IsEnabled || hospital.Contracts == null)
            {
                GUI.color = MutedStarColor;
                Widgets.Label(new Rect(inner.x, y, inner.width, 50f), "HospitalContractsDisabledHint".Translate());
                GUI.color = Color.white;
                return;
            }

            HospitalContracts contracts = hospital.Contracts;

            GUI.color = new Color(0.84f, 0.88f, 0.94f);
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, y, inner.width, 34f), "HospitalContractsDesc".Translate());
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            // Buttons: Sign New Contract + Emergency Medical Drop
            y += 38f;
            float halfW = (inner.width - 8f) / 2f;
            bool canSign = contracts.ActiveContracts.Count < HospitalContracts.MaxActiveContracts;
            GUI.color = canSign ? Color.white : MutedStarColor;
            if (Widgets.ButtonText(new Rect(inner.x, y, halfW, 30f), "HospitalSignContractBtn".Translate(contracts.ActiveContracts.Count, HospitalContracts.MaxActiveContracts), active: canSign) && canSign)
            {
                OpenSignContractMenu(hospital);
            }
            GUI.color = Color.white;

            float dropCd = contracts.GetEmergencyDropCooldownDaysRemaining();
            string dropLbl = dropCd > 0f
                ? "HospitalEmergencyDropCooldownBtn".Translate(dropCd.ToString("0.0"))
                : "HospitalEmergencyDropBtn".Translate(HospitalContracts.EmergencyDropCostSilver);
            if (Widgets.ButtonText(new Rect(inner.x + halfW + 8f, y, halfW, 30f), dropLbl))
            {
                contracts.TryRequestEmergencySupplyDrop(hospital.map, hospital);
            }

            // Active contracts & Tiered Insurance list
            y += 40f;
            if (HospitalInsuranceManager.IsEnabled && hospital.Insurance != null)
            {
                Rect insHeaderRow = new Rect(inner.x, y, inner.width, 28f);
                GUI.color = GoldColor;
                Widgets.Label(new Rect(insHeaderRow.x, insHeaderRow.y + 3f, insHeaderRow.width - 175f, 24f),
                    "HospitalInsurance_SectionTitle".Translate(hospital.Insurance.ActivePlans.Count, HospitalInsuranceManager.MaxActivePlans));
                GUI.color = Color.white;
                bool canEnroll = hospital.Insurance.ActivePlans.Count < HospitalInsuranceManager.MaxActivePlans;
                if (Widgets.ButtonText(new Rect(insHeaderRow.xMax - 170f, insHeaderRow.y, 170f, 26f), "HospitalInsurance_EnrollBtn".Translate(), active: canEnroll) && canEnroll)
                {
                    OpenEnrollInsuranceMenu(hospital);
                }
                y += 32f;

                for (int pIdx = 0; pIdx < hospital.Insurance.ActivePlans.Count; pIdx++)
                {
                    FactionInsurancePlan plan = hospital.Insurance.ActivePlans[pIdx];
                    Rect pCard = new Rect(inner.x, y, inner.width, 46f);
                    Widgets.DrawBoxSolid(pCard, new Color(0.15f, 0.19f, 0.24f, 0.92f));
                    Texture2D badge = HospitalTextures.GetInsuranceBadge(plan.Tier);
                    if (badge != null) GUI.DrawTexture(new Rect(pCard.x + 6f, pCard.y + 7f, 32f, 32f), badge);
                    string pTitle = $"{plan.Faction?.Name ?? "?"} — {HospitalInsuranceManager.GetTierLabel(plan.Tier)} ({HospitalInsuranceManager.GetQuadrumFee(plan.Tier)} Ag/Q)";
                    Widgets.Label(new Rect(pCard.x + 44f, pCard.y + 4f, pCard.width - 130f, 20f), pTitle);
                    Text.Font = GameFont.Tiny;
                    GUI.color = new Color(0.82f, 0.86f, 0.92f);
                    Widgets.Label(new Rect(pCard.x + 44f, pCard.y + 24f, pCard.width - 130f, 18f),
                        "HospitalInsurance_PlanStatsLine".Translate(
                            HospitalInsuranceManager.GetCommonDiscount(plan.Tier).ToString("0%"),
                            plan.DaysUntilRenewal.ToString("0.0"),
                            plan.AverageRating.ToString("0%")));
                    GUI.color = Color.white;
                    Text.Font = GameFont.Small;
                    if (Widgets.ButtonText(new Rect(pCard.xMax - 78f, pCard.y + 9f, 72f, 26f), "Cancel".Translate()))
                    {
                        hospital.Insurance.CancelPlan(plan.Faction);
                        break;
                    }
                    y += 50f;
                }
                y += 6f;
            }

            Rect listRect = new Rect(inner.x, y, inner.width, Mathf.Max(60f, inner.yMax - y));
            if (contracts.ActiveContracts.Count == 0)
            {
                GUI.color = MutedStarColor;
                Widgets.Label(listRect, "HospitalContractsEmpty".Translate());
                GUI.color = Color.white;
                return;
            }

            float cardH = 92f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, contracts.ActiveContracts.Count * (cardH + 8f));
            Widgets.BeginScrollView(listRect, ref contractsScrollPos, viewRect);
            for (int i = 0; i < contracts.ActiveContracts.Count; i++)
            {
                MedicalContract c = contracts.ActiveContracts[i];
                Rect card = new Rect(0f, i * (cardH + 8f), viewRect.width, cardH);
                Widgets.DrawBoxSolid(card, new Color(0.16f, 0.18f, 0.22f, 0.90f));
                Rect ci = card.ContractedBy(8f);

                string rewardLabel = c.RewardType == ContractRewardType.SilverStipend
                    ? "HospitalContractRewardSilver".Translate().ToString()
                    : "HospitalContractRewardSupplies".Translate().ToString();

                GUI.color = GoldColor;
                Widgets.Label(new Rect(ci.x, ci.y, ci.width, 22f), $"{c.Faction?.Name ?? "?"}  —  {rewardLabel}");
                GUI.color = Color.white;

                Widgets.Label(new Rect(ci.x, ci.y + 24f, ci.width, 22f),
                    "HospitalContractStatsLine".Translate(c.DaysRemaining.ToString("0.0"), c.PatientsCured, c.PatientsDied));

                GUI.color = c.SurvivalRate >= 0.90f ? PositiveColor : NegativeColor;
                Widgets.Label(new Rect(ci.x, ci.y + 46f, ci.width, 22f),
                    "HospitalContractSurvivalLine".Translate(c.SurvivalRate.ToString("0.0%")));
                GUI.color = Color.white;
            }
            Widgets.EndScrollView();
        }

        private static void OpenSignContractMenu(HospitalMapComponent hospital)
        {
            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (f.IsPlayer || f.defeated || f.Hidden || f.HostileTo(Faction.OfPlayer) || !f.def.humanlikeFaction) continue;
                if (hospital.Contracts.HasContractWith(f)) continue;

                Faction localFaction = f;
                opts.Add(new FloatMenuOption(
                    "HospitalContractOptionSilver".Translate(localFaction.Name),
                    () => hospital.Contracts.TrySignContract(localFaction, ContractRewardType.SilverStipend, hospital.map)));
                opts.Add(new FloatMenuOption(
                    "HospitalContractOptionSupplies".Translate(localFaction.Name),
                    () => hospital.Contracts.TrySignContract(localFaction, ContractRewardType.MedicalSupplies, hospital.map)));
            }

            if (opts.Count == 0)
            {
                Messages.Message("HospitalContractNoEligibleFactions".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new FloatMenu(opts));
        }

        private static void OpenEnrollInsuranceMenu(HospitalMapComponent hospital)
        {
            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (f.IsPlayer || f.defeated || f.Hidden || f.HostileTo(Faction.OfPlayer) || !f.def.humanlikeFaction) continue;
                if (hospital.Insurance.GetPlanFor(f) != null) continue;

                Faction localFaction = f;
                foreach (InsuranceTier tier in new[] { InsuranceTier.Basic, InsuranceTier.Intermediate, InsuranceTier.Executive, InsuranceTier.Premium })
                {
                    InsuranceTier localTier = tier;
                    opts.Add(new FloatMenuOption(
                        $"{localFaction.Name} — {HospitalInsuranceManager.GetTierLabel(localTier)} ({HospitalInsuranceManager.GetQuadrumFee(localTier)} Ag/Q, {HospitalInsuranceManager.GetCommonDiscount(localTier):0%})",
                        () => hospital.Insurance.TryEnrollFaction(localFaction, localTier, hospital.map, hospital)));
                }
            }
            if (opts.Count == 0)
            {
                Messages.Message("HospitalContractNoEligibleFactions".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new FloatMenu(opts));
        }

        private static void OpenAlignmentPoliciesMenu(HospitalMapComponent hospital)
        {
            HospitalAlignmentExclusives ex = hospital.AlignmentExclusives;
            HospitalReputation rep = hospital.Reputation;
            List<FloatMenuOption> opts = new List<FloatMenuOption>();

            int altLvl = rep?.GetAlignmentLevel(HospitalAlignment.Altruistic) ?? 0;
            int corpLvl = rep?.GetAlignmentLevel(HospitalAlignment.Corporate) ?? 0;
            int clanLvl = rep?.GetAlignmentLevel(HospitalAlignment.Clandestine) ?? 0;

            string altPrefix = ex.AltruisticShelterPolicy ? "[ON] " : "[OFF] ";
            opts.Add(new FloatMenuOption(
                altPrefix + "HospitalPolicy_AltruisticShelter".Translate().ToString() + (altLvl < 1 ? " (" + "HospitalPolicy_RequiresAltruistic".Translate().ToString() + ")" : ""),
                altLvl >= 1 ? () => { ex.AltruisticShelterPolicy = !ex.AltruisticShelterPolicy; } : (System.Action)null));

            string corpPrefix = ex.CorporateConciergePolicy ? "[ON] " : "[OFF] ";
            opts.Add(new FloatMenuOption(
                corpPrefix + "HospitalPolicy_CorporateConcierge".Translate().ToString() + (corpLvl < 1 ? " (" + "HospitalPolicy_RequiresCorporate".Translate().ToString() + ")" : ""),
                corpLvl >= 1 ? () => { ex.CorporateConciergePolicy = !ex.CorporateConciergePolicy; } : (System.Action)null));

            string prolongPrefix = ex.ClandestineProlongStayPolicy ? "[ON] " : "[OFF] ";
            opts.Add(new FloatMenuOption(
                prolongPrefix + "HospitalPolicy_ClandestineProlong".Translate().ToString() + (clanLvl < 1 ? " (" + "HospitalPolicy_RequiresClandestine".Translate().ToString() + ")" : ""),
                clanLvl >= 1 ? () => { ex.ClandestineProlongStayPolicy = !ex.ClandestineProlongStayPolicy; } : (System.Action)null));

            string relapsePrefix = ex.ClandestineRelapseProtocolPolicy ? "[ON] " : "[OFF] ";
            opts.Add(new FloatMenuOption(
                relapsePrefix + "HospitalPolicy_ClandestineRelapse".Translate().ToString() + (clanLvl < 1 ? " (" + "HospitalPolicy_RequiresClandestine".Translate().ToString() + ")" : ""),
                clanLvl >= 1 ? () => { ex.ClandestineRelapseProtocolPolicy = !ex.ClandestineRelapseProtocolPolicy; } : (System.Action)null));

            Find.WindowStack.Add(new FloatMenu(opts));
        }

        private void DrawStaffTab(Rect rect, HospitalMapComponent hospital)
        {
            if (hospital?.StaffSchedule == null) return;
            HospitalStaffSchedule sched = hospital.StaffSchedule;

            // Top brush selector + global duty mode bar
            Rect headerRect = new Rect(rect.x, rect.y, rect.width, 84f);
            Widgets.DrawMenuSection(headerRect);
            Rect hInner = headerRect.ContractedBy(10f);

            float modeBtnW = 230f;
            Rect modeBtnRect = new Rect(hInner.xMax - modeBtnW, hInner.y, modeBtnW, 28f);
            string modeLabel = sched.GlobalStrictDutyMode
                ? "HospitalStaffGlobalStrict".Translate()
                : "HospitalStaffGlobalFlexible".Translate();
            TooltipHandler.TipRegion(modeBtnRect, "HospitalStaffGlobalModeTooltip".Translate());
            if (Widgets.ButtonText(modeBtnRect, modeLabel))
            {
                sched.GlobalStrictDutyMode = !sched.GlobalStrictDutyMode;
            }

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(hInner.x, hInner.y - 2f, modeBtnRect.x - hInner.x - 10f, 26f), "HospitalStaffHeader".Translate());
            Text.Font = GameFont.Small;

            // Role Paint Brushes
            float brushY = hInner.y + 34f;
            float brushGap = 6f;
            int roleCount = 6;
            float brushW = (hInner.width - brushGap * (roleCount - 1)) / roleCount;
            for (int r = 0; r < roleCount; r++)
            {
                HospitalStaffRole role = (HospitalStaffRole)r;
                Rect bRect = new Rect(hInner.x + r * (brushW + brushGap), brushY, brushW, 28f);
                Color roleCol = HospitalStaffSchedule.GetRoleColor(role);
                Widgets.DrawBoxSolid(bRect, roleCol * (selectedStaffBrush == role ? 0.95f : 0.45f));
                if (selectedStaffBrush == role)
                {
                    GUI.color = Color.white;
                    Widgets.DrawBox(bRect, 2);
                }
                else
                {
                    GUI.color = new Color(0.85f, 0.85f, 0.85f);
                }
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(bRect, HospitalStaffSchedule.GetRoleLabel(role));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                TooltipHandler.TipRegion(bRect, HospitalStaffSchedule.GetRoleTooltip(role));
                if (Widgets.ButtonInvisible(bRect))
                {
                    selectedStaffBrush = role;
                }
            }

            // 24h Schedule Grid
            Rect gridOuter = new Rect(rect.x, headerRect.yMax + 10f, rect.width, rect.height - headerRect.height - 10f);
            Widgets.DrawMenuSection(gridOuter);
            Rect gInner = gridOuter.ContractedBy(10f);

            List<Pawn> colonists = hospital.map.mapPawns.FreeColonistsSpawned;
            if (colonists == null || colonists.Count == 0)
            {
                GUI.color = MutedStarColor;
                Widgets.Label(gInner, "HospitalStaffEmpty".Translate());
                GUI.color = Color.white;
                return;
            }

            float nameColW = 148f;
            float modeColW = 92f;
            float quickColW = 114f;
            float hoursX = gInner.x + nameColW + modeColW + 8f;
            float hoursW = gInner.width - nameColW - modeColW - quickColW - 14f;
            float hourCellW = hoursW / 24f;
            int curHour = GenLocalDate.HourOfDay(hospital.map);

            // Hour header row
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            for (int h = 0; h < 24; h++)
            {
                Rect hrRect = new Rect(hoursX + h * hourCellW, gInner.y, hourCellW, 20f);
                if (h == curHour)
                {
                    Widgets.DrawBoxSolid(hrRect, new Color(1f, 0.84f, 0.25f, 0.25f));
                    GUI.color = GoldColor;
                }
                Widgets.Label(hrRect, h.ToString());
                GUI.color = Color.white;
            }
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            float rowH = 30f;
            Rect listRect = new Rect(gInner.x, gInner.y + 24f, gInner.width, gInner.height - 24f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, colonists.Count * (rowH + 4f));
            Widgets.BeginScrollView(listRect, ref staffScrollPos, viewRect);

            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn c = colonists[i];
                if (c == null || c.Dead) continue;

                float ry = i * (rowH + 4f);
                Rect rowRect = new Rect(0f, ry, viewRect.width, rowH);
                Widgets.DrawBoxSolid(rowRect, i % 2 == 0 ? new Color(0.14f, 0.16f, 0.19f, 0.75f) : new Color(0.17f, 0.19f, 0.22f, 0.75f));

                // Colonist name + Medical/Social quick hint (click to focus & select colonist)
                int medLvl = c.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                int socLvl = c.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;
                Rect nameRect = new Rect(6f, ry + 4f, nameColW - 8f, 22f);
                Widgets.DrawHighlightIfMouseover(nameRect);
                Widgets.Label(nameRect, c.LabelShortCap.Truncate(nameRect.width));
                if (Widgets.ButtonInvisible(nameRect))
                {
                    CameraJumper.TryJumpAndSelect(c);
                }
                TooltipHandler.TipRegion(nameRect, "HospitalStaffPawnTooltip".Translate(c.LabelShortCap, medLvl, socLvl));

                // Per-colonist Duty Mode cycle button
                StaffDutyMode pMode = sched.GetDutyModeSetting(c);
                string pModeStr = $"HospitalStaffMode_{pMode}".Translate();
                Rect pModeRect = new Rect(nameColW, ry + 3f, modeColW - 4f, 24f);
                Text.Font = GameFont.Tiny;
                if (Widgets.ButtonText(pModeRect, pModeStr))
                {
                    sched.SetDutyModeSetting(c, (StaffDutyMode)(((int)pMode + 1) % 3));
                }
                Text.Font = GameFont.Small;

                // 24h cells (click or drag to paint selected role brush)
                float localHoursX = nameColW + modeColW + 4f;
                for (int h = 0; h < 24; h++)
                {
                    Rect cell = new Rect(localHoursX + h * hourCellW, ry + 3f, hourCellW - 1f, rowH - 6f);
                    HospitalStaffRole cellRole = sched.GetRoleAtHour(c, h);
                    Color col = HospitalStaffSchedule.GetRoleColor(cellRole);
                    if (h == curHour) col *= 1.25f;
                    Widgets.DrawBoxSolid(cell, col);

                    if (cellRole != HospitalStaffRole.None)
                    {
                        Text.Font = GameFont.Tiny;
                        Text.Anchor = TextAnchor.MiddleCenter;
                        Widgets.Label(cell, HospitalStaffSchedule.GetRoleShortLabel(cellRole));
                        Text.Anchor = TextAnchor.UpperLeft;
                        Text.Font = GameFont.Small;
                    }

                    if (Mouse.IsOver(cell))
                    {
                        Widgets.DrawBox(cell, 1);
                        if (Input.GetMouseButton(0))
                        {
                            sched.SetRoleAtHour(c, h, selectedStaffBrush);
                        }
                        else if (Input.GetMouseButton(1))
                        {
                            sched.SetRoleAtHour(c, h, HospitalStaffRole.None);
                        }
                    }
                }

                // Quick shift buttons: Day (6-18), Night (18-6), Clear
                float qx = localHoursX + hoursW + 4f;
                float qbw = (quickColW - 10f) / 3f;
                Text.Font = GameFont.Tiny;
                if (Widgets.ButtonText(new Rect(qx, ry + 3f, qbw, 24f), "HospitalStaffQuickDay".Translate()))
                {
                    sched.FillRange(c, 6, 18, selectedStaffBrush);
                }
                if (Widgets.ButtonText(new Rect(qx + qbw + 2f, ry + 3f, qbw, 24f), "HospitalStaffQuickNight".Translate()))
                {
                    sched.FillRange(c, 18, 6, selectedStaffBrush);
                }
                if (Widgets.ButtonText(new Rect(qx + (qbw + 2f) * 2f, ry + 3f, qbw, 24f), "HospitalStaffQuickClear".Translate()))
                {
                    sched.ClearPawn(c);
                }
                Text.Font = GameFont.Small;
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
