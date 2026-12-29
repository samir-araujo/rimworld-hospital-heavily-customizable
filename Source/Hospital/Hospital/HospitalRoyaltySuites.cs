using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public static class HospitalRoyaltyUtility
    {
        public const float RoyalSuiteImpressiveness = 90f;
        public const float RoyalSuiteCleanliness = 0.0f;
        public const int HighTitleSeniorityThreshold = 300; // Praetor / Baron / Count / Stellarch

        public static bool IsEnabled =>
            ModsConfig.RoyaltyActive
            && HospitalMod.Settings.EnableRoyaltySuites
            && HospitalMod.Settings.EnableRoomTiersAndWards;

        public static bool HasAnyRoyalSuiteBed(Map map)
        {
            if (map == null || !IsEnabled) return false;
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (bed == null || !bed.Spawned || !bed.Medical || bed.ForPrisoners || bed.IsBurning() || bed.IsForbidden(Faction.OfPlayer))
                    continue;
                if (!bed.def.building.bed_humanlike) continue;
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp != null && comp.Hospital && comp.BedClass == HospitalBedClass.RoyalSuite)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasSecurityCoverage(Map map, HospitalMapComponent hospital = null)
        {
            if (map == null) return false;
            hospital ??= map.GetComponent<HospitalMapComponent>();

            // Allied Garrison guards always provide valid security coverage
            if (hospital != null && hospital.GarrisonGuards != null)
            {
                for (int i = 0; i < hospital.GarrisonGuards.Count; i++)
                {
                    Pawn g = hospital.GarrisonGuards[i];
                    if (g != null && !g.Dead && g.Spawned && g.Map == map && !g.Downed)
                    {
                        return true;
                    }
                }
            }

            // If 24h Staff Schedule is active, check whether at least one colonist is scheduled on Security duty
            if (HospitalMod.Settings.EnableStaffSchedule && hospital?.StaffSchedule != null)
            {
                foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
                {
                    if (colonist == null || colonist.Dead || colonist.Downed) continue;
                    for (int h = 0; h < 24; h++)
                    {
                        if (hospital.StaffSchedule.GetRoleAtHour(colonist, h) == HospitalStaffRole.Security)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }

            // Fallback when 24h Staff Schedule is disabled: at least one capable armed colonist on the map
            foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
            {
                if (colonist != null && !colonist.Dead && !colonist.Downed && !colonist.WorkTagIsDisabled(WorkTags.Violent))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool RoomHasRoyalFlooring(Room room, Map map)
        {
            if (room == null || map == null || room.PsychologicallyOutdoors) return false;
            int total = 0;
            int fine = 0;
            foreach (IntVec3 cell in room.Cells)
            {
                total++;
                TerrainDef terrain = cell.GetTerrain(map);
                if (terrain == null) continue;
                if (IsNobleTerrain(terrain))
                {
                    fine++;
                }
            }
            return total > 0 && fine >= Mathf.CeilToInt(total * 0.75f);
        }

        private static bool IsNobleTerrain(TerrainDef terrain)
        {
            if (terrain == null) return false;
            if (terrain.tags != null && terrain.tags.Contains("FineFloor")) return true;
            string name = terrain.defName ?? "";
            if (name.IndexOf("Fine", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Carpet", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Gold", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Silver", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Sterile", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Royal", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            return terrain.GetStatValueAbstract(StatDefOf.Beauty) >= 2f;
        }

        public static bool RoomHasRoyalDecor(Room room)
        {
            if (room == null || room.PsychologicallyOutdoors) return false;
            List<Thing> things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || !t.Spawned || t.GetRoom() != room) continue;
                string dn = t.def.defName ?? "";
                if (dn == "Hospital_RoyalCrest"
                    || dn.IndexOf("Brazier", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Drape", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Harp", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Piano", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Column", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
                if (t.def.IsArt && t.TryGetQuality(out QualityCategory q) && q >= QualityCategory.Good)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool RequiresFullRoyalSuite(PatientData data)
        {
            return data != null && data.IsRoyal && data.RoyalSeniority >= HighTitleSeniorityThreshold;
        }

        public static RoyalTitleDef GetMostSeniorTitle(Pawn pawn)
        {
            if (!ModsConfig.RoyaltyActive || pawn?.royalty == null) return null;
            return pawn.royalty.MostSeniorTitle?.def;
        }

        public static bool TryAssignRoyalPatient(Pawn pawn, PatientData data, Map map, HospitalMapComponent hospital, bool forceHighTitle = false, bool forceLowTitle = false)
        {
            if (!IsEnabled || pawn == null || data == null || map == null || hospital == null) return false;

            // Zero-obligation rule: never demand a Royal Suite unless at least one Royal Suite bed exists
            // (unless explicitly forced via Dev Mode debug action)
            bool hasRoyalSuite = HasAnyRoyalSuiteBed(map);
            if (!forceHighTitle && !forceLowTitle && !hasRoyalSuite)
            {
                return false;
            }

            RoyalTitleDef existing = GetMostSeniorTitle(pawn);
            if (existing != null && !forceHighTitle && !forceLowTitle)
            {
                data.IsRoyal = true;
                data.IsVip = true;
                data.RoyalTitleDefName = existing.defName;
                data.RoyalSeniority = existing.seniority;
                return true;
            }

            if (!forceHighTitle && !forceLowTitle)
            {
                VipAttractivenessBreakdown vip = HospitalBeautyUtility.ComputeVipAttractiveness(map, hospital);
                float royalChance = Mathf.Clamp(0.10f + vip.TotalChance * 0.45f, 0.08f, 0.42f);
                if (!Rand.Chance(royalChance))
                {
                    return false;
                }
            }

            Faction empire = FindEmpireOrRoyalFaction(pawn.Faction);
            if (empire == null) return false;

            List<RoyalTitleDef> titles = empire.def.RoyalTitlesAwardableInSeniorityOrderForReading;
            if (titles == null || titles.Count == 0) return false;

            RoyalTitleDef chosen = null;
            if (forceHighTitle)
            {
                for (int i = titles.Count - 1; i >= 0; i--)
                {
                    if (titles[i].seniority >= HighTitleSeniorityThreshold)
                    {
                        chosen = titles[i];
                        break;
                    }
                }
                chosen ??= titles[titles.Count - 1];
            }
            else if (forceLowTitle)
            {
                for (int i = 0; i < titles.Count; i++)
                {
                    if (titles[i].seniority > 0 && titles[i].seniority < HighTitleSeniorityThreshold)
                    {
                        chosen = titles[i];
                        break;
                    }
                }
                chosen ??= titles[0];
            }
            else
            {
                int tier = hospital.Reputation != null ? (int)hospital.Reputation.Tier : 0;
                bool allowHigh = tier >= 4 || Rand.Chance(0.45f);
                List<RoyalTitleDef> pool = new List<RoyalTitleDef>();
                for (int i = 0; i < titles.Count; i++)
                {
                    if (titles[i].seniority <= 0) continue;
                    if (allowHigh || titles[i].seniority < HighTitleSeniorityThreshold)
                    {
                        pool.Add(titles[i]);
                    }
                }
                chosen = pool.Count > 0 ? pool.RandomElement() : titles[0];
            }

            if (chosen == null) return false;

            if (pawn.Faction != empire && !empire.HostileTo(Faction.OfPlayer))
            {
                pawn.SetFactionDirect(empire);
            }
            if (pawn.royalty != null)
            {
                pawn.royalty.SetTitle(empire, chosen, grantRewards: false, rewardsOnlyForNewestTitle: false, sendLetter: false);
            }

            data.IsRoyal = true;
            data.IsVip = true;
            data.IsCharityPatient = false;
            data.RoyalTitleDefName = chosen.defName;
            data.RoyalSeniority = chosen.seniority;
            return true;
        }

        public static Faction FindEmpireOrRoyalFaction(Faction preferred = null)
        {
            if (!ModsConfig.RoyaltyActive) return null;
            if (preferred != null && !preferred.IsPlayer && !preferred.defeated
                && preferred.def.RoyalTitlesAwardableInSeniorityOrderForReading.Count > 0)
            {
                return preferred;
            }
            if (Faction.OfEmpire != null && !Faction.OfEmpire.defeated && !Faction.OfEmpire.HostileTo(Faction.OfPlayer))
            {
                return Faction.OfEmpire;
            }
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (f != null && !f.IsPlayer && !f.defeated && !f.HostileTo(Faction.OfPlayer)
                    && f.def.RoyalTitlesAwardableInSeniorityOrderForReading.Count > 0)
                {
                    return f;
                }
            }
            return null;
        }

        public static string GetRoyalTitleLabel(Pawn pawn, PatientData data)
        {
            RoyalTitleDef def = GetMostSeniorTitle(pawn);
            if (def == null && data != null && !string.IsNullOrEmpty(data.RoyalTitleDefName))
            {
                def = DefDatabase<RoyalTitleDef>.GetNamedSilentFail(data.RoyalTitleDefName);
            }
            if (def != null)
            {
                return pawn != null ? def.GetLabelCapFor(pawn) : def.LabelCap.ToString();
            }
            return "HospitalRoyalGenericTitle".Translate();
        }

        public static float GetRoyalSilverMultiplier(PatientData data, bool hasSecurity)
        {
            if (data == null || !data.IsRoyal) return 1f;
            bool highTitle = RequiresFullRoyalSuite(data);

            if (data.LastRoomTier == HospitalRoomTier.RoyalSuite && hasSecurity)
            {
                return highTitle ? 2.45f : 2.10f;
            }
            if (!highTitle && (data.LastRoomTier == HospitalRoomTier.LuxuryVip || data.LastBedClass == HospitalBedClass.VipSuite) && hasSecurity)
            {
                return 1.85f;
            }
            if (!hasSecurity)
            {
                return 0.72f;
            }
            return highTitle ? 0.85f : 1.15f;
        }

        public static float GetRoyalRatingDelta(PatientData data, bool hasSecurity)
        {
            if (data == null || !data.IsRoyal) return 0f;
            bool highTitle = RequiresFullRoyalSuite(data);

            if (data.LastRoomTier == HospitalRoomTier.RoyalSuite && hasSecurity)
            {
                return 0.22f;
            }
            if (!highTitle && data.LastRoomTier == HospitalRoomTier.LuxuryVip && hasSecurity)
            {
                return 0.14f;
            }
            if (!hasSecurity)
            {
                return -0.32f;
            }
            return highTitle ? -0.25f : -0.08f;
        }

        public static int CalculateRoyalFavorReward(PatientData data, float rating)
        {
            if (data == null || !data.IsRoyal) return 1;
            int baseFavor = data.RoyalSeniority >= HighTitleSeniorityThreshold ? 3 : 2;
            if (rating >= 0.80f && data.LastRoomTier == HospitalRoomTier.RoyalSuite)
            {
                baseFavor += 1;
            }
            else if (rating < 0.45f)
            {
                baseFavor = Mathf.Max(1, baseFavor - 1);
            }
            return Mathf.Clamp(baseFavor, 1, 5);
        }

        public static Pawn ResolvePrimaryDoctor(Map map, PatientData data)
        {
            if (data?.PrimaryDoctor != null && !data.PrimaryDoctor.Dead && data.PrimaryDoctor.Faction == Faction.OfPlayer)
            {
                return data.PrimaryDoctor;
            }
            if (map == null) return null;
            Pawn best = null;
            int bestSkill = -1;
            foreach (Pawn c in map.mapPawns.FreeColonistsSpawned)
            {
                if (c == null || c.Dead || c.WorkTagIsDisabled(WorkTags.Caring)) continue;
                int med = c.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                if (med > bestSkill)
                {
                    bestSkill = med;
                    best = c;
                }
            }
            return best;
        }

        public static bool TrySendRoyalRewardLetter(Map map, HospitalMapComponent hospital, Pawn patient, PatientData data, float silverAmount, float rating)
        {
            if (!IsEnabled || !HospitalMod.Settings.RoyalOfferFavorChoiceLetter) return false;
            if (map == null || hospital == null || patient == null || data == null || !data.IsRoyal) return false;

            Faction faction = patient.Faction ?? FindEmpireOrRoyalFaction();
            if (faction == null || faction.def.RoyalTitlesAwardableInSeniorityOrderForReading.Count == 0)
            {
                return false;
            }

            Pawn doctor = ResolvePrimaryDoctor(map, data);
            int favor = CalculateRoyalFavorReward(data, rating);
            string titleLabel = GetRoyalTitleLabel(patient, data);

            LetterDef letterDef = DefDatabase<LetterDef>.GetNamedSilentFail("Hospital_RoyalRewardLetter");
            if (letterDef == null) return false;

            ChoiceLetter_RoyalReward letter = (ChoiceLetter_RoyalReward)LetterMaker.MakeLetter(
                "HospitalRoyalRewardLetterTitle".Translate(titleLabel, patient.LabelShortCap),
                "HospitalRoyalRewardLetterText".Translate(
                    titleLabel,
                    patient.NameFullColored,
                    faction.Name,
                    Mathf.RoundToInt(silverAmount),
                    favor,
                    doctor != null ? doctor.LabelShortCap.ToString() : "HospitalRoyalNoDoctor".Translate().ToString()),
                letterDef,
                new LookTargets(patient));

            letter.map = map;
            letter.patient = patient;
            letter.patientFaction = faction;
            letter.primaryDoctor = doctor;
            letter.silverAmount = Mathf.Max(50, Mathf.RoundToInt(silverAmount));
            letter.favorAmount = favor;
            letter.royalTitleLabel = titleLabel;
            letter.StartTimeout(GenDate.TicksPerDay * 2);

            Find.LetterStack.ReceiveLetter(letter);
            return true;
        }

        public static void DeliverSilverToHospital(Map map, HospitalMapComponent hospital, int amount, Faction sourceFaction)
        {
            if (map == null || amount <= 0) return;

            if (HospitalMod.Settings.EnableVteBankIntegration
                && HospitalMod.Settings.VteDepositPatientPayments
                && VteBankUtility.TryDeposit(map, hospital, amount, sourceFaction, out _, out _, out _))
            {
                return;
            }

            int stackLimit = Mathf.Max(1, ThingDefOf.Silver.stackLimit);
            IntVec3 dropPos = DropCellFinder.TradeDropSpot(map);
            int remaining = amount;
            while (remaining > 0)
            {
                int stack = Mathf.Min(remaining, stackLimit);
                Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                silver.stackCount = stack;
                GenPlace.TryPlaceThing(silver, dropPos, map, ThingPlaceMode.Near);
                remaining -= stack;
            }
        }
    }

    public class ChoiceLetter_RoyalReward : ChoiceLetter
    {
        public Map map;
        public Pawn patient;
        public Faction patientFaction;
        public Pawn primaryDoctor;
        public int silverAmount;
        public int favorAmount;
        public string royalTitleLabel = "";

        public override bool CanDismissWithRightClick => false;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                // Option 1: Full Silver Payment (+15% imperial bonus)
                int fullSilver = Mathf.RoundToInt(silverAmount * 1.15f);
                DiaOption silverOpt = new DiaOption("HospitalRoyalRewardOptSilver".Translate(fullSilver))
                {
                    action = delegate
                    {
                        HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
                        HospitalRoyaltyUtility.DeliverSilverToHospital(map, hospital, fullSilver, patientFaction);
                        Messages.Message(
                            "HospitalRoyalRewardChosenSilver".Translate(royalTitleLabel, fullSilver),
                            MessageTypeDefOf.PositiveEvent);
                        Find.LetterStack.RemoveLetter(this);
                    },
                    resolveTree = true
                };
                yield return silverOpt;

                // Option 2: Royal Favor for the attending doctor + 50% Silver
                if (ModsConfig.RoyaltyActive && primaryDoctor != null && !primaryDoctor.Dead && primaryDoctor.royalty != null && patientFaction != null)
                {
                    int halfSilver = Mathf.RoundToInt(silverAmount * 0.5f);
                    DiaOption favorOpt = new DiaOption("HospitalRoyalRewardOptFavor".Translate(favorAmount, primaryDoctor.LabelShortCap, halfSilver))
                    {
                        action = delegate
                        {
                            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
                            primaryDoctor.royalty.GainFavor(patientFaction, favorAmount);
                            HospitalRoyaltyUtility.DeliverSilverToHospital(map, hospital, halfSilver, patientFaction);
                            Messages.Message(
                                "HospitalRoyalRewardChosenFavor".Translate(primaryDoctor.LabelShortCap, favorAmount, patientFaction.Name, halfSilver),
                                primaryDoctor,
                                MessageTypeDefOf.PositiveEvent);
                            Find.LetterStack.RemoveLetter(this);
                        },
                        resolveTree = true
                    };
                    yield return favorOpt;
                }

                // Option 3: Imperial Gift (Glitterworld Medicine / Gold) + extra Goodwill + 40% Silver
                int partialSilver = Mathf.RoundToInt(silverAmount * 0.4f);
                DiaOption giftOpt = new DiaOption("HospitalRoyalRewardOptGift".Translate(partialSilver))
                {
                    action = delegate
                    {
                        HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
                        HospitalRoyaltyUtility.DeliverSilverToHospital(map, hospital, partialSilver, patientFaction);
                        if (map != null)
                        {
                            IntVec3 spot = DropCellFinder.TradeDropSpot(map);
                            ThingDef giftDef = ThingDefOf.MedicineUltratech ?? ThingDefOf.Gold;
                            Thing gift = ThingMaker.MakeThing(giftDef);
                            gift.stackCount = giftDef == ThingDefOf.Gold ? 25 : 4;
                            GenPlace.TryPlaceThing(gift, spot, map, ThingPlaceMode.Near);
                        }
                        if (patientFaction != null)
                        {
                            patientFaction.TryAffectGoodwillWith(Faction.OfPlayer, 6, false);
                        }
                        Messages.Message(
                            "HospitalRoyalRewardChosenGift".Translate(royalTitleLabel, partialSilver),
                            MessageTypeDefOf.PositiveEvent);
                        Find.LetterStack.RemoveLetter(this);
                    },
                    resolveTree = true
                };
                yield return giftOpt;

                yield return Option_Postpone;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref patient, "patient");
            Scribe_References.Look(ref patientFaction, "patientFaction");
            Scribe_References.Look(ref primaryDoctor, "primaryDoctor");
            Scribe_Values.Look(ref silverAmount, "silverAmount", 200);
            Scribe_Values.Look(ref favorAmount, "favorAmount", 2);
            Scribe_Values.Look(ref royalTitleLabel, "royalTitleLabel", "");
        }
    }
}
