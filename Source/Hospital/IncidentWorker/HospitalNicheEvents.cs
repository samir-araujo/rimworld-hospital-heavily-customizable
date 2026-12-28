using System;
using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Hospital
{
    public enum HospitalNicheEventKind
    {
        // General (6)
        DistantRescue = 0,
        GatekeeperQueue = 1,
        CharityRequest = 2,
        QualityInspection = 3,
        FugitivePatient = 4,
        RehabReferral = 5,

        // Surgery, Aesthetics & Bionics (4)
        HighSocietyShuttle = 6,
        VeteranReconstruction = 7,
        ExperimentalSurgery = 8,
        EliteImplantEntourage = 9,

        // Trauma & Emergency (4)
        RegionalWarWave = 10,
        CrossFactionBattle = 11,
        IndustrialCollapse = 12,
        TransportCrashMassTrauma = 13,

        // Epidemiology & Pharmacy (4)
        RegionalOutbreak = 14,
        ToxicContamination = 15,
        MysteriousPatientZero = 16,
        MedicineShortageAppeal = 17,

        // Maternity & Fertility / Intensive Recovery (3)
        RegionalBirthCrisis = 18,
        VipRiskDelivery = 19,
        RefugeeExpectantMother = 20,

        // Diplomacy & Sanctuary (4)
        TruceWoundedEnemy = 21,
        AmbushedEmissary = 22,
        HumanitarianExchange = 23,
        AmbassadorVipCheckup = 24
    }

    public class IncidentWorker_HospitalNicheEvent : IncidentWorker
    {
        public override bool CanFireNowSub(IncidentParms parms)
        {
            if (!HospitalMod.Settings.EnableNicheEvents) return false;
            Map map = parms.target as Map;
            if (map == null) return false;
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            return hospital != null && hospital.IsOpen() && hospital.BedCount() > 0;
        }

        public override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null) return false;
            return HospitalNicheEvents.TriggerRandomEligibleEvent(map);
        }
    }

    public static class HospitalNicheEvents
    {
        public static bool TriggerRandomEligibleEvent(Map map)
        {
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return false;

            List<HospitalNicheEventKind> pool = GetEligibleEvents(hospital);
            if (pool.Count == 0) return false;

            HospitalNicheEventKind chosen = pool.RandomElement();
            return TriggerEvent(map, chosen);
        }

        public static List<HospitalNicheEventKind> GetEligibleEvents(HospitalMapComponent hospital)
        {
            List<HospitalNicheEventKind> pool = new List<HospitalNicheEventKind>
            {
                HospitalNicheEventKind.DistantRescue,
                HospitalNicheEventKind.GatekeeperQueue,
                HospitalNicheEventKind.CharityRequest,
                HospitalNicheEventKind.QualityInspection,
                HospitalNicheEventKind.FugitivePatient
            };

            if (HospitalMod.Settings.EnableRoomTiersAndWards && hospital.HasBedMatching(requiredWard: HospitalWardType.PsychiatricRehab))
            {
                pool.Add(HospitalNicheEventKind.RehabReferral);
            }

            HospitalSpecializations specs = hospital.Specializations;
            if (specs != null && HospitalSpecializations.IsActive)
            {
                if (specs.GetLevel(HospitalSpecialization.SurgeryAesthetics) >= 1)
                {
                    pool.Add(HospitalNicheEventKind.HighSocietyShuttle);
                    pool.Add(HospitalNicheEventKind.VeteranReconstruction);
                    pool.Add(HospitalNicheEventKind.ExperimentalSurgery);
                    pool.Add(HospitalNicheEventKind.EliteImplantEntourage);
                }
                if (specs.GetLevel(HospitalSpecialization.TraumaEmergency) >= 1)
                {
                    pool.Add(HospitalNicheEventKind.RegionalWarWave);
                    pool.Add(HospitalNicheEventKind.CrossFactionBattle);
                    pool.Add(HospitalNicheEventKind.IndustrialCollapse);
                    pool.Add(HospitalNicheEventKind.TransportCrashMassTrauma);
                }
                if (specs.GetLevel(HospitalSpecialization.EpidemiologyPharmacy) >= 1)
                {
                    pool.Add(HospitalNicheEventKind.RegionalOutbreak);
                    pool.Add(HospitalNicheEventKind.ToxicContamination);
                    pool.Add(HospitalNicheEventKind.MysteriousPatientZero);
                    pool.Add(HospitalNicheEventKind.MedicineShortageAppeal);
                }
                if (specs.GetLevel(HospitalSpecialization.MaternityFertility) >= 1)
                {
                    pool.Add(HospitalNicheEventKind.RegionalBirthCrisis);
                    pool.Add(HospitalNicheEventKind.VipRiskDelivery);
                    pool.Add(HospitalNicheEventKind.RefugeeExpectantMother);
                }
                if (specs.GetLevel(HospitalSpecialization.DiplomacySanctuary) >= 1)
                {
                    pool.Add(HospitalNicheEventKind.TruceWoundedEnemy);
                    pool.Add(HospitalNicheEventKind.AmbushedEmissary);
                    pool.Add(HospitalNicheEventKind.HumanitarianExchange);
                    pool.Add(HospitalNicheEventKind.AmbassadorVipCheckup);
                }
            }

            return pool;
        }

        public static bool TriggerEvent(Map map, HospitalNicheEventKind kind)
        {
            if (map == null) return false;
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital == null) return false;

            Faction friendly = PickFaction(hospital, allowHostile: false);
            if (friendly == null) return false;

            switch (kind)
            {
                // --- GENERAL ---
                case HospitalNicheEventKind.DistantRescue:
                    return FireDistantRescue(map, hospital, friendly, Rand.RangeInclusive(1, 3), "HospitalEvent_DistantRescue_Title", "HospitalEvent_DistantRescue_Text");

                case HospitalNicheEventKind.GatekeeperQueue:
                    SendChoiceLetter(map, kind, friendly, null,
                        "HospitalEvent_GatekeeperQueue_Title".Translate(),
                        "HospitalEvent_GatekeeperQueue_Text".Translate(friendly.Name),
                        LetterDefOf.NeutralEvent);
                    return true;

                case HospitalNicheEventKind.CharityRequest:
                    SendChoiceLetter(map, kind, friendly, null,
                        "HospitalEvent_CharityRequest_Title".Translate(),
                        "HospitalEvent_CharityRequest_Text".Translate(friendly.Name),
                        LetterDefOf.PositiveEvent);
                    return true;

                case HospitalNicheEventKind.QualityInspection:
                    return FireQualityInspection(map, hospital, friendly);

                case HospitalNicheEventKind.FugitivePatient:
                {
                    Faction hostile = PickFaction(hospital, allowHostile: true, requireHostile: true);
                    SendChoiceLetter(map, kind, friendly, hostile,
                        "HospitalEvent_Fugitive_Title".Translate(),
                        "HospitalEvent_Fugitive_Text".Translate(hostile != null ? hostile.Name : "a hostile group"),
                        LetterDefOf.ThreatSmall);
                    return true;
                }

                case HospitalNicheEventKind.RehabReferral:
                    return FireSpawnGroup(map, hospital, friendly, Rand.RangeInclusive(1, 2), PatientType.Rehab, isVip: true, fromMce: false,
                        bonusSilverBill: 350f, titleKey: "HospitalEvent_RehabReferral_Title", textKey: "HospitalEvent_RehabReferral_Text", LetterDefOf.PositiveEvent);

                // --- SURGERY, AESTHETICS & BIONICS ---
                case HospitalNicheEventKind.HighSocietyShuttle:
                    return FireSpawnGroup(map, hospital, friendly, Rand.RangeInclusive(2, 3), PatientType.Surgery, isVip: true, fromMce: false,
                        bonusSilverBill: 450f, titleKey: "HospitalEvent_HighSociety_Title", textKey: "HospitalEvent_HighSociety_Text", LetterDefOf.PositiveEvent);

                case HospitalNicheEventKind.VeteranReconstruction:
                    return FireSpawnGroup(map, hospital, friendly, 1, PatientType.Surgery, isVip: true, fromMce: false,
                        bonusSilverBill: 600f, titleKey: "HospitalEvent_Veteran_Title", textKey: "HospitalEvent_Veteran_Text", LetterDefOf.PositiveEvent);

                case HospitalNicheEventKind.ExperimentalSurgery:
                    SendChoiceLetter(map, kind, friendly, null,
                        "HospitalEvent_Experimental_Title".Translate(),
                        "HospitalEvent_Experimental_Text".Translate(friendly.Name),
                        LetterDefOf.NeutralEvent);
                    return true;

                case HospitalNicheEventKind.EliteImplantEntourage:
                    return FireSpawnGroup(map, hospital, friendly, 1, PatientType.Surgery, isVip: true, fromMce: false,
                        bonusSilverBill: 550f, titleKey: "HospitalEvent_EliteImplant_Title", textKey: "HospitalEvent_EliteImplant_Text", LetterDefOf.PositiveEvent);

                // --- TRAUMA & EMERGENCY ---
                case HospitalNicheEventKind.RegionalWarWave:
                    return FireSpawnGroup(map, hospital, friendly, Rand.RangeInclusive(3, 5), PatientType.Wounds, isVip: false, fromMce: true,
                        bonusSilverBill: 200f, titleKey: "HospitalEvent_RegionalWar_Title", textKey: "HospitalEvent_RegionalWar_Text", LetterDefOf.ThreatSmall, extraBloodLoss: 0.45f);

                case HospitalNicheEventKind.CrossFactionBattle:
                {
                    Faction second = PickFaction(hospital, allowHostile: true, exclude: friendly) ?? friendly;
                    SendChoiceLetter(map, kind, friendly, second,
                        "HospitalEvent_CrossFaction_Title".Translate(),
                        "HospitalEvent_CrossFaction_Text".Translate(friendly.Name, second.Name),
                        LetterDefOf.ThreatSmall);
                    return true;
                }

                case HospitalNicheEventKind.IndustrialCollapse:
                    return FireSpawnGroup(map, hospital, friendly, Rand.RangeInclusive(2, 4), PatientType.Wounds, isVip: false, fromMce: true,
                        bonusSilverBill: 180f, titleKey: "HospitalEvent_IndustrialCollapse_Title", textKey: "HospitalEvent_IndustrialCollapse_Text", LetterDefOf.ThreatSmall, extraBloodLoss: 0.50f);

                case HospitalNicheEventKind.TransportCrashMassTrauma:
                    return FireDistantRescue(map, hospital, friendly, Rand.RangeInclusive(3, 4), "HospitalEvent_TransportCrash_Title", "HospitalEvent_TransportCrash_Text");

                // --- EPIDEMIOLOGY & PHARMACY ---
                case HospitalNicheEventKind.RegionalOutbreak:
                    return FireSpawnGroup(map, hospital, friendly, Rand.RangeInclusive(2, 4), PatientType.Disease, isVip: false, fromMce: false,
                        bonusSilverBill: 220f, titleKey: "HospitalEvent_RegionalOutbreak_Title", textKey: "HospitalEvent_RegionalOutbreak_Text", LetterDefOf.ThreatSmall);

                case HospitalNicheEventKind.ToxicContamination:
                    return FireSpawnGroup(map, hospital, friendly, Rand.RangeInclusive(2, 3), PatientType.Disease, isVip: false, fromMce: false,
                        bonusSilverBill: 250f, titleKey: "HospitalEvent_ToxicContam_Title", textKey: "HospitalEvent_ToxicContam_Text", LetterDefOf.ThreatSmall, addToxicBuildup: true);

                case HospitalNicheEventKind.MysteriousPatientZero:
                {
                    bool ok = FireSpawnGroup(map, hospital, friendly, 1, PatientType.Disease, isVip: false, fromMce: false,
                        bonusSilverBill: 400f, titleKey: "HospitalEvent_PatientZero_Title", textKey: "HospitalEvent_PatientZero_Text", LetterDefOf.NeutralEvent);
                    if (ok && Find.ResearchManager.GetProject() != null)
                    {
                        Find.ResearchManager.ResearchPerformed(250f, null);
                    }
                    return ok;
                }

                case HospitalNicheEventKind.MedicineShortageAppeal:
                    SendChoiceLetter(map, kind, friendly, null,
                        "HospitalEvent_MedShortage_Title".Translate(),
                        "HospitalEvent_MedShortage_Text".Translate(friendly.Name),
                        LetterDefOf.NeutralEvent);
                    return true;

                // --- MATERNITY & FERTILITY / RECOVERY ---
                case HospitalNicheEventKind.RegionalBirthCrisis:
                    return FireSpawnGroup(map, hospital, friendly, Rand.RangeInclusive(2, 3), PatientType.Wounds, isVip: false, fromMce: false,
                        bonusSilverBill: 260f, titleKey: "HospitalEvent_BirthCrisis_Title", textKey: "HospitalEvent_BirthCrisis_Text", LetterDefOf.PositiveEvent);

                case HospitalNicheEventKind.VipRiskDelivery:
                    return FireSpawnGroup(map, hospital, friendly, 1, PatientType.Wounds, isVip: true, fromMce: false,
                        bonusSilverBill: 500f, titleKey: "HospitalEvent_VipDelivery_Title", textKey: "HospitalEvent_VipDelivery_Text", LetterDefOf.PositiveEvent);

                case HospitalNicheEventKind.RefugeeExpectantMother:
                {
                    bool ok = FireSpawnGroup(map, hospital, friendly, 1, PatientType.Wounds, isVip: false, fromMce: false,
                        bonusSilverBill: 0f, titleKey: "HospitalEvent_RefugeeMother_Title", textKey: "HospitalEvent_RefugeeMother_Text", LetterDefOf.PositiveEvent);
                    if (ok && hospital.Reputation != null)
                    {
                        hospital.Reputation.AltruismScore += 12f;
                        hospital.Reputation.DebugAddXp(25, "HospitalEvent_RefugeeMother_Title".Translate(), map);
                    }
                    return ok;
                }

                // --- DIPLOMACY & SANCTUARY ---
                case HospitalNicheEventKind.TruceWoundedEnemy:
                {
                    Faction hostile = PickFaction(hospital, allowHostile: true, requireHostile: true) ?? friendly;
                    return FireSpawnGroup(map, hospital, hostile, 1, PatientType.Wounds, isVip: false, fromMce: false,
                        bonusSilverBill: 200f, titleKey: "HospitalEvent_TruceEnemy_Title", textKey: "HospitalEvent_TruceEnemy_Text", LetterDefOf.NeutralEvent, extraBloodLoss: 0.45f);
                }

                case HospitalNicheEventKind.AmbushedEmissary:
                {
                    bool ok = FireSpawnGroup(map, hospital, friendly, 1, PatientType.Wounds, isVip: true, fromMce: false,
                        bonusSilverBill: 450f, titleKey: "HospitalEvent_Emissary_Title", textKey: "HospitalEvent_Emissary_Text", LetterDefOf.ThreatSmall, extraBloodLoss: 0.55f);
                    if (ok)
                    {
                        foreach (Faction f in Find.FactionManager.AllFactions)
                        {
                            if (!f.IsPlayer && !f.defeated && !f.Hidden && f.AllyOrNeutralTo(Faction.OfPlayer) && f.def.humanlikeFaction)
                            {
                                f.TryAffectGoodwillWith(Faction.OfPlayer, 4, canSendMessage: false);
                            }
                        }
                    }
                    return ok;
                }

                case HospitalNicheEventKind.HumanitarianExchange:
                    return FireSpawnGroup(map, hospital, friendly, 2, PatientType.Wounds, isVip: false, fromMce: false,
                        bonusSilverBill: 250f, titleKey: "HospitalEvent_Humanitarian_Title", textKey: "HospitalEvent_Humanitarian_Text", LetterDefOf.PositiveEvent);

                case HospitalNicheEventKind.AmbassadorVipCheckup:
                {
                    bool ok = FireSpawnGroup(map, hospital, friendly, 1, PatientType.Rehab, isVip: true, fromMce: false,
                        bonusSilverBill: 500f, titleKey: "HospitalEvent_Ambassador_Title", textKey: "HospitalEvent_Ambassador_Text", LetterDefOf.PositiveEvent);
                    if (ok && hospital.Reputation != null)
                    {
                        hospital.Reputation.DebugAddXp(35, "HospitalEvent_Ambassador_Title".Translate(), map);
                    }
                    return ok;
                }

                default:
                    return false;
            }
        }

        // --- Choice Resolvers ---

        public static void ResolveGatekeeperQueue(Map map, Faction faction, int acceptCount, bool altruistic, bool asDisease = false)
        {
            if (map == null) return;
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            faction ??= PickFaction(hospital, allowHostile: false);
            if (faction == null) return;

            List<Pawn> spawned = new List<Pawn>(acceptCount);
            if (!CellFinder.TryFindRandomEdgeCellWith(c => map.reachability.CanReachColony(c) && !c.Fogged(map), map, CellFinder.EdgeRoadChance_Neutral, out IntVec3 edgeCell))
            {
                edgeCell = DropCellFinder.TryFindSafeLandingSpotCloseToColony(map, IntVec2.Two);
            }

            for (int i = 0; i < acceptCount; i++)
            {
                IntVec3 cell = CellFinder.RandomClosewalkCellNear(edgeCell, map, 4);
                Pawn p = SpawnSingleEventPatient(map, hospital, faction, cell, asDisease ? PatientType.Disease : PatientType.Wounds,
                    isVip: false, fromMce: false, bonusSilverBill: 120f, downedWithBloodLoss: 0f, addToxic: false);
                if (p != null) spawned.Add(p);
            }

            if (altruistic && hospital.Reputation != null)
            {
                hospital.Reputation.AltruismScore += 10f;
                hospital.Reputation.DebugAddXp(25, "HospitalEvent_GatekeeperQueue_Title".Translate(), map);
            }

            Messages.Message("HospitalEvent_QueueAccepted".Translate(spawned.Count), new LookTargets(spawned), MessageTypeDefOf.PositiveEvent);
        }

        public static void ResolveCharityRequest(Map map, Faction faction)
        {
            if (map == null) return;
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            faction ??= PickFaction(hospital, allowHostile: false);
            if (faction == null) return;

            List<Pawn> spawned = new List<Pawn>(2);
            for (int i = 0; i < 2; i++)
            {
                IntVec3 loc = IncidentHelper.ResolveArrivalLandingCell(map, hospital);
                Pawn p = SpawnSingleEventPatient(map, hospital, faction, loc, PatientType.Wounds,
                    isVip: false, fromMce: false, bonusSilverBill: 0f, downedWithBloodLoss: 0f, addToxic: false);
                if (p != null) spawned.Add(p);
            }

            if (hospital.Reputation != null)
            {
                hospital.Reputation.AltruismScore += 18f;
                hospital.Reputation.DebugAddXp(40, "HospitalEvent_CharityRequest_Title".Translate(), map);
            }

            // Surprise gratitude care package
            List<Thing> gifts = new List<Thing>();
            Thing med = ThingMaker.MakeThing(ThingDefOf.MedicineIndustrial);
            med.stackCount = 6;
            gifts.Add(med);
            IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropCell, map, gifts, 110, false, false);

            Messages.Message("HospitalEvent_CharityAccepted".Translate(faction.Name), new LookTargets(spawned), MessageTypeDefOf.PositiveEvent);
        }

        public static void ResolveFugitivePatient(Map map, Faction friendly, Faction pursuer)
        {
            if (map == null) return;
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            friendly ??= PickFaction(hospital, allowHostile: false);
            if (friendly == null) return;

            IntVec3 loc = IncidentHelper.ResolveArrivalLandingCell(map, hospital);
            Pawn fugitive = SpawnSingleEventPatient(map, hospital, friendly, loc, PatientType.Wounds,
                isVip: true, fromMce: false, bonusSilverBill: 900f, downedWithBloodLoss: 0.55f, addToxic: false);

            if (hospital.Reputation != null)
            {
                hospital.Reputation.ClandestineScore += 18f;
                hospital.Reputation.DebugAddXp(35, "HospitalEvent_Fugitive_Title".Translate(), map);
            }

            // 45% chance the pursuing faction sends a small raid
            if (pursuer != null && Rand.Chance(0.45f))
            {
                IncidentParms raidParms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
                raidParms.faction = pursuer;
                raidParms.points = Mathf.Max(180f, raidParms.points * 0.45f);
                IncidentDefOf.RaidEnemy.Worker.TryExecute(raidParms);
                Messages.Message("HospitalEvent_FugitivePursuers".Translate(pursuer.Name), MessageTypeDefOf.ThreatBig);
            }
            else
            {
                Messages.Message("HospitalEvent_FugitiveAccepted".Translate(fugitive?.LabelShortCap ?? ""), fugitive, MessageTypeDefOf.PositiveEvent);
            }
        }

        public static void ResolveCrossFactionBattle(Map map, Faction f1, Faction f2, bool bothSides)
        {
            if (map == null) return;
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            List<Pawn> spawned = new List<Pawn>();
            for (int i = 0; i < 2; i++)
            {
                IntVec3 loc = IncidentHelper.ResolveArrivalLandingCell(map, hospital);
                Pawn p = SpawnSingleEventPatient(map, hospital, f1, loc, PatientType.Wounds, false, true, 200f, 0.40f, false);
                if (p != null) spawned.Add(p);
            }

            if (bothSides && f2 != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    IntVec3 loc = IncidentHelper.ResolveArrivalLandingCell(map, hospital);
                    Pawn p = SpawnSingleEventPatient(map, hospital, f2, loc, PatientType.Wounds, false, true, 220f, 0.40f, false);
                    if (p != null) spawned.Add(p);
                }
                if (hospital.Reputation != null)
                {
                    hospital.Reputation.AltruismScore += 12f;
                    hospital.Reputation.DebugAddXp(35, "HospitalEvent_CrossFaction_Title".Translate(), map);
                }
            }

            Messages.Message("HospitalEvent_CrossFactionAccepted".Translate(spawned.Count), new LookTargets(spawned), MessageTypeDefOf.PositiveEvent);
        }

        public static void ResolveMedicineDonation(Map map, Faction faction, int amount)
        {
            if (map == null) return;
            int remaining = amount;
            List<Thing> meds = map.listerThings.ThingsInGroup(ThingRequestGroup.Medicine);
            for (int i = meds.Count - 1; i >= 0 && remaining > 0; i--)
            {
                Thing m = meds[i];
                if (m == null || m.Destroyed || m.IsForbidden(Faction.OfPlayer)) continue;
                int take = Mathf.Min(remaining, m.stackCount);
                if (take >= m.stackCount) m.Destroy();
                else m.SplitOff(take).Destroy();
                remaining -= take;
            }

            faction?.TryAffectGoodwillWith(Faction.OfPlayer, 15, canSendMessage: false);
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation != null)
            {
                hospital.Reputation.AltruismScore += 16f;
                hospital.Reputation.DebugAddXp(40, "HospitalEvent_MedShortage_Title".Translate(), map);
            }

            Messages.Message("HospitalEvent_MedDonated".Translate(amount, faction?.Name ?? ""), MessageTypeDefOf.PositiveEvent);
        }

        public static void ResolveExperimentalSurgery(Map map, Faction faction)
        {
            if (map == null) return;
            HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;
            faction ??= PickFaction(hospital, allowHostile: false);
            if (faction == null) return;

            IntVec3 loc = IncidentHelper.ResolveArrivalLandingCell(map, hospital);
            Pawn p = SpawnSingleEventPatient(map, hospital, faction, loc, PatientType.Surgery, isVip: true, fromMce: false,
                bonusSilverBill: 1000f, downedWithBloodLoss: 0f, addToxic: false);

            if (hospital.Reputation != null)
            {
                hospital.Reputation.CorporateScore += 12f;
                hospital.Reputation.ClandestineScore += 8f;
            }
            Messages.Message("HospitalEvent_ExperimentalAccepted".Translate(p?.LabelShortCap ?? ""), p, MessageTypeDefOf.PositiveEvent);
        }

        public static void ResolveDecline(Map map, int xpPenalty, float corporateGain)
        {
            HospitalMapComponent hospital = map?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation != null)
            {
                if (corporateGain > 0f) hospital.Reputation.CorporateScore += corporateGain;
                if (xpPenalty > 0) hospital.Reputation.DebugAddXp(-xpPenalty, "HospitalEvent_DeclinedLog".Translate(), map);
            }
            Messages.Message("HospitalEvent_DeclinedMessage".Translate(), MessageTypeDefOf.NeutralEvent, historical: false);
        }

        public static int CountColonyMedicine(Map map)
        {
            if (map == null) return 0;
            int total = 0;
            List<Thing> meds = map.listerThings.ThingsInGroup(ThingRequestGroup.Medicine);
            for (int i = 0; i < meds.Count; i++)
            {
                if (meds[i] != null && !meds[i].Destroyed && !meds[i].IsForbidden(Faction.OfPlayer))
                {
                    total += meds[i].stackCount;
                }
            }
            return total;
        }

        // --- Direct Event Helpers ---

        private static bool FireDistantRescue(Map map, HospitalMapComponent hospital, Faction faction, int count, string titleKey, string textKey)
        {
            if (!CellFinder.TryFindRandomEdgeCellWith(c => map.reachability.CanReachColony(c) && !c.Fogged(map), map, CellFinder.EdgeRoadChance_Neutral, out IntVec3 crashCenter))
            {
                return false;
            }

            List<Pawn> spawned = new List<Pawn>(count);
            for (int i = 0; i < count; i++)
            {
                IntVec3 cell = CellFinder.RandomClosewalkCellNear(crashCenter, map, 5);
                Pawn p = SpawnSingleEventPatient(map, hospital, faction, cell, PatientType.Wounds, isVip: false, fromMce: true,
                    bonusSilverBill: 300f, downedWithBloodLoss: Rand.Range(0.55f, 0.70f), addToxic: false);
                if (p != null) spawned.Add(p);
            }

            if (spawned.Count == 0) return false;
            Find.LetterStack.ReceiveLetter(
                titleKey.Translate(),
                textKey.Translate(spawned.Count, faction.Name),
                LetterDefOf.ThreatSmall,
                new LookTargets(spawned));
            return true;
        }

        private static bool FireQualityInspection(Map map, HospitalMapComponent hospital, Faction faction)
        {
            if (HospitalInspectorUtility.IsEnabled
                && HospitalInspectorUtility.TrySpawnPhysicalInspector(map, hospital, faction))
            {
                return true;
            }

            float survival = hospital.Reputation != null ? hospital.Reputation.SurvivalRate : 1f;
            int beds = hospital.BedCount();
            int meds = CountColonyMedicine(map);

            int score = 0;
            if (survival >= 0.90f) score += 35;
            else if (survival >= 0.75f) score += 20;
            if (beds >= 6) score += 25;
            else if (beds >= 3) score += 15;
            if (meds >= 20) score += 25;
            else if (meds >= 8) score += 12;

            // Check average cleanliness of hospital beds
            float cleanSum = 0f;
            int cleanCount = 0;
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                CompHospitalBed comp = bed.TryGetComp<CompHospitalBed>();
                if (comp != null && comp.Hospital && bed.Medical)
                {
                    Room r = bed.GetRoom();
                    if (r != null && !r.PsychologicallyOutdoors)
                    {
                        cleanSum += r.GetStat(RoomStatDefOf.Cleanliness);
                        cleanCount++;
                    }
                }
            }
            float avgClean = cleanCount > 0 ? cleanSum / cleanCount : 0f;
            if (avgClean >= 0.2f) score += 15;
            else if (avgClean >= -0.2f) score += 8;

            int xpReward = score >= 80 ? 75 : (score >= 55 ? 35 : 10);
            int silverGrant = score >= 80 ? 600 : (score >= 55 ? 250 : 0);

            hospital.Reputation?.DebugAddXp(xpReward, "HospitalEvent_Inspection_Title".Translate(), map);
            string inspectionText = "HospitalEvent_Inspection_Text".Translate(faction.Name, score, survival.ToString("0%"), beds, meds, xpReward, silverGrant).ToString();
            if (silverGrant > 0)
            {
                int netDeposited = 0;
                int feePaid = 0;
                string bankName = null;
                bool deposited = HospitalMod.Settings.EnableVteBankIntegration
                    && HospitalMod.Settings.VteDepositInspectionGrants
                    && VteBankUtility.TryDeposit(map, hospital, silverGrant, faction, out netDeposited, out feePaid, out bankName);

                if (deposited)
                {
                    string bankNote = feePaid > 0
                        ? "HospitalVteBankNoteFee".Translate(((float)netDeposited).ToStringMoney(), ((float)feePaid).ToStringMoney(), bankName).ToString()
                        : "HospitalVteBankNote".Translate(((float)netDeposited).ToStringMoney(), bankName).ToString();
                    inspectionText += "\n\n" + bankNote;
                }
                else
                {
                    Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                    silver.stackCount = Mathf.Min(silverGrant, ThingDefOf.Silver.stackLimit);
                    IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
                    DropPodUtility.DropThingsNear(dropCell, map, new List<Thing> { silver }, 110, false, false);
                }
            }

            Find.LetterStack.ReceiveLetter(
                "HospitalEvent_Inspection_Title".Translate(),
                inspectionText,
                score >= 55 ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent);
            return true;
        }

        private static bool FireSpawnGroup(Map map, HospitalMapComponent hospital, Faction faction, int count,
            PatientType type, bool isVip, bool fromMce, float bonusSilverBill,
            string titleKey, string textKey, LetterDef letterDef, float extraBloodLoss = 0f, bool addToxicBuildup = false)
        {
            List<Pawn> spawned = new List<Pawn>(count);
            for (int i = 0; i < count; i++)
            {
                IntVec3 loc = IncidentHelper.ResolveArrivalLandingCell(map, hospital);
                Pawn p = SpawnSingleEventPatient(map, hospital, faction, loc, type, isVip, fromMce, bonusSilverBill, extraBloodLoss, addToxicBuildup);
                if (p != null) spawned.Add(p);
            }

            if (spawned.Count == 0) return false;
            Find.LetterStack.ReceiveLetter(
                titleKey.Translate(),
                textKey.Translate(spawned.Count, faction.Name),
                letterDef,
                new LookTargets(spawned));
            return true;
        }

        private static Pawn SpawnSingleEventPatient(Map map, HospitalMapComponent hospital, Faction faction, IntVec3 loc,
            PatientType type, bool isVip, bool fromMce, float bonusSilverBill, float downedWithBloodLoss, bool addToxic)
        {
            Pawn pawn = IncidentHelper.GeneratePawn(faction);
            if (pawn == null) return null;

            IncidentHelper.SetUpNewPatient(pawn);
            PatientData data = new PatientData(GenDate.TicksGame, pawn.MarketValue, pawn.needs.mood.curLevelInt, type)
            {
                IsVip = isVip,
                FromMassCasualty = fromMce,
                AllowEmergencyBed = true,
                Bill = bonusSilverBill
            };

            GenSpawn.Spawn(pawn, loc, map);
            PatientUtility.DamagePawn(pawn, data, hospital);

            if (downedWithBloodLoss > 0f)
            {
                Hediff bl = HediffMaker.MakeHediff(HediffDefOf.BloodLoss, pawn);
                bl.Severity = downedWithBloodLoss;
                pawn.health.AddHediff(bl);
                pawn.health.CheckForStateChange(null, bl);
            }

            if (addToxic && HediffDefOf.ToxicBuildup != null)
            {
                Hediff tox = HediffMaker.MakeHediff(HediffDefOf.ToxicBuildup, pawn);
                tox.Severity = Rand.Range(0.35f, 0.65f);
                pawn.health.AddHediff(tox);
            }

            hospital.PatientArrived(pawn, data);
            pawn.foodRestriction = new Pawn_FoodRestrictionTracker(pawn)
            {
                CurrentFoodPolicy = hospital.PatientFoodPolicy
            };
            LordMaker.MakeNewLord(faction, new LordJob_VisitColonyAsPatient(faction), map, new List<Pawn> { pawn });
            return pawn;
        }

        private static void SendChoiceLetter(Map map, HospitalNicheEventKind kind, Faction primary, Faction secondary,
            string title, string text, LetterDef fallbackDef)
        {
            LetterDef choiceDef = DefDatabase<LetterDef>.GetNamedSilentFail("Hospital_ChoiceLetter") ?? fallbackDef;
            ChoiceLetter_HospitalEvent letter = LetterMaker.MakeLetter(title, text, choiceDef) as ChoiceLetter_HospitalEvent;
            if (letter == null)
            {
                Find.LetterStack.ReceiveLetter(title, text, fallbackDef);
                return;
            }
            letter.EventKind = kind;
            letter.TargetMap = map;
            letter.PrimaryFaction = primary;
            letter.SecondaryFaction = secondary;
            letter.StartTimeout(60000); // 1 day to respond
            Find.LetterStack.ReceiveLetter(letter);
        }

        private static Faction PickFaction(HospitalMapComponent hospital, bool allowHostile, bool requireHostile = false, Faction exclude = null)
        {
            bool allowHidden = HospitalMod.Settings.AllowHiddenNeutralFactions;
            List<Faction> candidates = new List<Faction>();
            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (f.IsPlayer || f.defeated || f == exclude) continue;
                if (f.Hidden && !allowHidden) continue;
                if (!f.def.humanlikeFaction || f.def.defName.ToUpper().Contains("VREA")) continue;
                if (!hospital.IsFactionAllowed(f.def)) continue;

                bool isHostile = f.HostileTo(Faction.OfPlayer);
                if (requireHostile && (!isHostile || f.def.permanentEnemy)) continue;
                if (!allowHostile && isHostile) continue;

                candidates.Add(f);
            }

            return candidates.Count > 0 ? candidates.RandomElement() : null;
        }
    }
}
