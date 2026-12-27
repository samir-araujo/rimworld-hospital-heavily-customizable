using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital
{
    public class CompProperties_HospitalWaitingSpot : CompProperties
    {
        public CompProperties_HospitalWaitingSpot()
        {
            compClass = typeof(CompHospitalWaitingSpot);
        }
    }

    /// <summary>
    /// Upgrades HospitalWaitingSpot into a Specialized Waiting Room with custom name,
    /// patient profile filters (Standard/VIP/Charity/Companions), case type filters
    /// (Wounds/Disease/Surgery/Rehab), automatic overflow, contagion risk, and configurable vomit.
    /// </summary>
    public class CompHospitalWaitingSpot : ThingComp
    {
        public string CustomName = "";

        // Profile filters (all enabled by default for backward compatibility)
        public bool AllowStandard = true;
        public bool AllowVip = true;
        public bool AllowCharity = true;
        public bool AllowCompanions = true;

        // Case type filters
        public bool AllowWounds = true;
        public bool AllowDisease = true;
        public bool AllowSurgery = true;
        public bool AllowRehab = true;

        // Allow patients to overflow here if their preferred specialized room is full/missing
        public bool AllowOverflow = true;

        public string DisplayName => string.IsNullOrWhiteSpace(CustomName)
            ? parent.LabelCap
            : CustomName;

        public bool IsDiseaseOnly => AllowDisease && !AllowWounds && !AllowSurgery && !AllowRehab;
        public bool IsVipOnly => AllowVip && !AllowStandard && !AllowCharity;

        public bool AcceptsPatient(PatientData data)
        {
            if (data == null) return AllowStandard;

            bool profileMatch;
            if (data.IsVip) profileMatch = AllowVip;
            else if (data.IsCharityPatient) profileMatch = AllowCharity;
            else profileMatch = AllowStandard;

            if (!profileMatch) return false;

            switch (data.Type)
            {
                case PatientType.Disease: return AllowDisease;
                case PatientType.Surgery: return AllowSurgery;
                case PatientType.Rehab: return AllowRehab;
                default: return AllowWounds;
            }
        }

        /// <summary>
        /// Scores how well this waiting room specializes for the given patient (higher = better match).
        /// Returns -1 if not accepted and overflow is disabled.
        /// </summary>
        public float ScoreForPatient(PatientData data)
        {
            bool exact = AcceptsPatient(data);
            if (!exact)
            {
                return AllowOverflow ? 5f : -1f;
            }

            float score = 50f;
            if (data != null)
            {
                if (data.IsVip && IsVipOnly) score += 60f;
                else if (!data.IsVip && IsVipOnly) score -= 40f;

                if (data.Type == PatientType.Disease && IsDiseaseOnly) score += 65f;
                if (data.Type == PatientType.Surgery && AllowSurgery && !AllowDisease && !AllowWounds) score += 45f;
                if (data.Type == PatientType.Rehab && AllowRehab && !AllowDisease && !AllowWounds) score += 45f;
                if (data.IsCharityPatient && AllowCharity && !AllowVip && !AllowStandard) score += 45f;
            }
            return score;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref CustomName, "customName", "");
            Scribe_Values.Look(ref AllowStandard, "allowStandard", true);
            Scribe_Values.Look(ref AllowVip, "allowVip", true);
            Scribe_Values.Look(ref AllowCharity, "allowCharity", true);
            Scribe_Values.Look(ref AllowCompanions, "allowCompanions", true);
            Scribe_Values.Look(ref AllowWounds, "allowWounds", true);
            Scribe_Values.Look(ref AllowDisease, "allowDisease", true);
            Scribe_Values.Look(ref AllowSurgery, "allowSurgery", true);
            Scribe_Values.Look(ref AllowRehab, "allowRehab", true);
            Scribe_Values.Look(ref AllowOverflow, "allowOverflow", true);
        }

        public override string CompInspectStringExtra()
        {
            string profiles = BuildProfileSummary();
            string cases = BuildCaseSummary();
            return "HospitalWaitingSpotInspect".Translate(DisplayName, profiles, cases);
        }

        private string BuildProfileSummary()
        {
            if (AllowStandard && AllowVip && AllowCharity && AllowCompanions)
            {
                return "HospitalWaitingFilterAll".Translate();
            }
            List<string> parts = new List<string>(4);
            if (AllowStandard) parts.Add("HospitalWaitingProfileStandard".Translate());
            if (AllowVip) parts.Add("HospitalWaitingProfileVip".Translate());
            if (AllowCharity) parts.Add("HospitalWaitingProfileCharity".Translate());
            if (AllowCompanions) parts.Add("HospitalWaitingProfileCompanions".Translate());
            return parts.Count > 0 ? string.Join(", ", parts) : "None".Translate().ToString();
        }

        private string BuildCaseSummary()
        {
            if (AllowWounds && AllowDisease && AllowSurgery && AllowRehab)
            {
                return "HospitalWaitingFilterAll".Translate();
            }
            List<string> parts = new List<string>(4);
            if (AllowWounds) parts.Add("HospitalCase_Wounds".Translate());
            if (AllowDisease) parts.Add("HospitalCase_Disease".Translate());
            if (AllowSurgery) parts.Add("HospitalCase_Surgery".Translate());
            if (AllowRehab) parts.Add("HospitalCase_Rehab".Translate());
            return parts.Count > 0 ? string.Join(", ", parts) : "None".Translate().ToString();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            yield return new Command_Action
            {
                defaultLabel = "HospitalWaitingConfigButton".Translate(),
                defaultDesc = "HospitalWaitingConfigButtonDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/AsHospital"),
                action = delegate
                {
                    Find.WindowStack.Add(new Dialog_WaitingSpotConfig(this));
                }
            };
        }
    }

    public class Dialog_WaitingSpotConfig : Window
    {
        private readonly CompHospitalWaitingSpot comp;

        public Dialog_WaitingSpotConfig(CompHospitalWaitingSpot comp)
        {
            this.comp = comp;
            forcePause = true;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(440f, 470f);

        public override void DoWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(new Rect(inRect.x, inRect.y, inRect.width, inRect.height - 46f));

            Text.Font = GameFont.Medium;
            listing.Label("HospitalWaitingConfigTitle".Translate());
            Text.Font = GameFont.Small;
            listing.Gap(6f);

            Rect nameRow = listing.GetRect(28f);
            Widgets.Label(new Rect(nameRow.x, nameRow.y + 4f, 130f, 24f), "HospitalWaitingCustomName".Translate());
            comp.CustomName = Widgets.TextField(new Rect(nameRow.x + 135f, nameRow.y, nameRow.width - 135f, 26f), comp.CustomName ?? "");
            listing.Gap(6f);

            // Quick specialization presets
            Rect presetRow = listing.GetRect(28f);
            float bw = (presetRow.width - 12f) / 4f;
            if (Widgets.ButtonText(new Rect(presetRow.x, presetRow.y, bw, 26f), "HospitalWaitingPresetGeneral".Translate()))
            {
                comp.CustomName = "HospitalWaitingPresetGeneral".Translate();
                comp.AllowStandard = comp.AllowVip = comp.AllowCharity = comp.AllowCompanions = true;
                comp.AllowWounds = comp.AllowDisease = comp.AllowSurgery = comp.AllowRehab = true;
                comp.AllowOverflow = true;
            }
            if (Widgets.ButtonText(new Rect(presetRow.x + bw + 4f, presetRow.y, bw, 26f), "HospitalWaitingPresetVip".Translate()))
            {
                comp.CustomName = "HospitalWaitingPresetVip".Translate();
                comp.AllowStandard = comp.AllowCharity = false;
                comp.AllowVip = comp.AllowCompanions = true;
                comp.AllowWounds = comp.AllowDisease = comp.AllowSurgery = comp.AllowRehab = true;
                comp.AllowOverflow = false;
            }
            if (Widgets.ButtonText(new Rect(presetRow.x + (bw + 4f) * 2f, presetRow.y, bw, 26f), "HospitalWaitingPresetIsolation".Translate()))
            {
                comp.CustomName = "HospitalWaitingPresetIsolation".Translate();
                comp.AllowStandard = comp.AllowVip = comp.AllowCharity = true;
                comp.AllowCompanions = false;
                comp.AllowDisease = true;
                comp.AllowWounds = comp.AllowSurgery = comp.AllowRehab = false;
                comp.AllowOverflow = false;
            }
            if (Widgets.ButtonText(new Rect(presetRow.x + (bw + 4f) * 3f, presetRow.y, bw, 26f), "HospitalWaitingPresetSurgery".Translate()))
            {
                comp.CustomName = "HospitalWaitingPresetSurgery".Translate();
                comp.AllowStandard = comp.AllowVip = comp.AllowCharity = comp.AllowCompanions = true;
                comp.AllowSurgery = true;
                comp.AllowWounds = comp.AllowDisease = comp.AllowRehab = false;
                comp.AllowOverflow = false;
            }

            listing.GapLine();
            listing.Label("HospitalWaitingProfilesHeader".Translate());
            listing.CheckboxLabeled("HospitalWaitingProfileStandard".Translate(), ref comp.AllowStandard);
            listing.CheckboxLabeled("HospitalWaitingProfileVip".Translate(), ref comp.AllowVip);
            listing.CheckboxLabeled("HospitalWaitingProfileCharity".Translate(), ref comp.AllowCharity);
            listing.CheckboxLabeled("HospitalWaitingProfileCompanions".Translate(), ref comp.AllowCompanions);

            listing.GapLine();
            listing.Label("HospitalWaitingCasesHeader".Translate());
            listing.CheckboxLabeled("HospitalCase_Wounds".Translate(), ref comp.AllowWounds);
            listing.CheckboxLabeled("HospitalCase_Disease".Translate(), ref comp.AllowDisease);
            listing.CheckboxLabeled("HospitalCase_Surgery".Translate(), ref comp.AllowSurgery);
            listing.CheckboxLabeled("HospitalCase_Rehab".Translate(), ref comp.AllowRehab);

            listing.GapLine();
            listing.CheckboxLabeled("HospitalWaitingAllowOverflow".Translate(), ref comp.AllowOverflow, "HospitalWaitingAllowOverflowTooltip".Translate());

            listing.End();
        }
    }

    public static class WaitingRoomUtility
    {
        private static ThingDef waitingSpotDef;

        public static Building FindBestWaitingSpotFor(Pawn pawn, PatientData data)
        {
            if (pawn?.Map == null) return null;
            waitingSpotDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
            if (waitingSpotDef == null) return null;

            List<Building> spots = pawn.Map.listerBuildings.AllBuildingsColonistOfDef(waitingSpotDef);
            if (spots == null || spots.Count == 0) return null;

            Building best = null;
            float bestScore = -9999f;
            for (int i = 0; i < spots.Count; i++)
            {
                Building s = spots[i];
                if (s == null || !s.Spawned || !pawn.CanReach(s.Position, PathEndMode.OnCell, Danger.Some)) continue;

                CompHospitalWaitingSpot comp = s.TryGetComp<CompHospitalWaitingSpot>();
                float score = comp != null ? comp.ScoreForPatient(data) : 50f;
                if (score < 0f) continue;

                float distPenalty = Mathf.Sqrt(s.Position.DistanceToSquared(pawn.Position)) * 0.35f;
                score -= distPenalty;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }
            return best;
        }

        /// <summary>
        /// Periodic tick (every 500 ticks) handling configurable Waiting Room Contagion
        /// (when Disease patients share a non-isolated waiting room) and configurable Vomit
        /// scaled by patient case type (Disease 2.2x, Rehab 2.0x, Wounds 1.0x, Surgery 0.2x).
        /// </summary>
        public static void TickWaitingRoomEvents(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital?.Patients == null || hospital.Patients.Count == 0) return;
            bool checkVomit = HospitalMod.Settings.EnableWaitingRoomVomit && HospitalMod.Settings.WaitingRoomVomitBaseChance > 0f;
            bool checkContagion = HospitalMod.Settings.EnableWaitingRoomContagion && HospitalMod.Settings.WaitingRoomContagionChance > 0f;
            if (!checkVomit && !checkContagion) return;

            waitingSpotDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
            if (waitingSpotDef == null) return;
            List<Building> spots = map.listerBuildings.AllBuildingsColonistOfDef(waitingSpotDef);
            if (spots == null || spots.Count == 0) return;

            for (int i = 0; i < spots.Count; i++)
            {
                Building spot = spots[i];
                if (spot == null || !spot.Spawned) continue;
                Room room = spot.GetRoom();
                if (room == null) continue;

                CompHospitalWaitingSpot spotComp = spot.TryGetComp<CompHospitalWaitingSpot>();
                bool hasContagious = false;
                List<Pawn> waitingHere = null;

                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    PatientData d = pair.Value;
                    if (p == null || d == null || d.Dismissed || p.Dead || p.Downed || !p.Spawned || p.InBed()) continue;
                    if (p.GetRoom() != room && p.Position.DistanceToSquared(spot.Position) > 64) continue;

                    waitingHere ??= new List<Pawn>(4);
                    waitingHere.Add(p);

                    if (d.Type == PatientType.Disease)
                    {
                        hasContagious = true;
                    }

                    // Configurable vomit roll while waiting
                    if (checkVomit)
                    {
                        float typeMult = GetVomitTypeMultiplier(d.Type);
                        // Scale base chance per 500 ticks (~120 rolls per day) so 8% base means occasional realistic episodes
                        float rollChance = (HospitalMod.Settings.WaitingRoomVomitBaseChance * typeMult) / 14f;
                        if (Rand.Chance(rollChance))
                        {
                            TriggerWaitingRoomVomit(p, map, waitingHere);
                        }
                    }
                }

                // Contagion risk if a Disease patient shares a non-isolated waiting room with non-disease patients
                if (checkContagion && hasContagious && waitingHere != null && waitingHere.Count >= 2 && (spotComp == null || !spotComp.IsDiseaseOnly))
                {
                    float spreadChance = HospitalMod.Settings.WaitingRoomContagionChance / 18f;
                    if (Rand.Chance(spreadChance))
                    {
                        for (int j = 0; j < waitingHere.Count; j++)
                        {
                            Pawn target = waitingHere[j];
                            if (!hospital.GetPatientData(target, out PatientData td) || td == null || td.Type == PatientType.Disease) continue;
                            HediffDef fluDef = DefDatabase<HediffDef>.GetNamedSilentFail("Flu");
                            if (fluDef == null || target.health?.hediffSet?.HasHediff(fluDef) == true) continue;

                            target.health?.AddHediff(fluDef);
                            HospitalVisualOverlay.TryEmitBubble(target, HospitalBubbleType.Dirty, bypassCooldown: true);
                            Messages.Message("HospitalWaitingContagionMsg".Translate(target.NameFullColored), target, MessageTypeDefOf.NegativeEvent, false);
                            break;
                        }
                    }
                }
            }
        }

        public static float GetVomitTypeMultiplier(PatientType type)
        {
            switch (type)
            {
                case PatientType.Disease: return 2.2f;
                case PatientType.Rehab: return 2.0f;
                case PatientType.Wounds: return 1.0f;
                case PatientType.Surgery: return 0.2f;
                default: return 0.5f;
            }
        }

        public static Building FindBestWaitingSpotForCompanion(Map map)
        {
            if (map == null) return null;
            waitingSpotDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("HospitalWaitingSpot");
            if (waitingSpotDef == null) return null;
            List<Building> spots = map.listerBuildings.AllBuildingsColonistOfDef(waitingSpotDef);
            if (spots == null || spots.Count == 0) return null;

            Building best = null;
            float bestScore = -1f;
            for (int i = 0; i < spots.Count; i++)
            {
                Building b = spots[i];
                if (b == null || !b.Spawned) continue;
                CompHospitalWaitingSpot comp = b.TryGetComp<CompHospitalWaitingSpot>();
                float score = 20f;
                if (comp != null)
                {
                    if (comp.AllowCompanions)
                    {
                        score = 60f;
                        if (!comp.AllowDisease) score += 20f;
                        if (!comp.AllowStandard && !comp.AllowVip && !comp.AllowCharity) score += 40f;
                    }
                    else if (comp.AllowOverflow)
                    {
                        score = 5f;
                    }
                    else
                    {
                        score = -1f;
                    }
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = b;
                }
            }
            return best;
        }

        public static void TriggerWaitingRoomVomit(Pawn sickPawn, Map map, List<Pawn> nearbyPawns = null)
        {
            if (sickPawn == null || !sickPawn.Spawned || map == null) return;
            FilthMaker.TryMakeFilth(sickPawn.Position, map, ThingDefOf.Filth_Vomit, sickPawn.LabelIndefinite());
            HospitalVisualOverlay.TryEmitBubble(sickPawn, HospitalBubbleType.Dirty, bypassCooldown: true);

            if (nearbyPawns != null)
            {
                for (int i = 0; i < nearbyPawns.Count; i++)
                {
                    Pawn other = nearbyPawns[i];
                    if (other != null && other != sickPawn && other.Spawned && other.Position.DistanceToSquared(sickPawn.Position) <= 36)
                    {
                        HospitalVisualOverlay.TryEmitBubble(other, HospitalBubbleType.Dirty);
                    }
                }
            }
        }
    }
}
