using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum ModularHospitalRoomType
    {
        None = 0,
        TherapeuticGarden = 1,
        MedicalSpa = 2,
        Sauna = 3
    }

    public struct ModularRoomSummary
    {
        public Room Room;
        public ModularHospitalRoomType Type;
        public int KeyElementsCount;
        public float QualityScore;
    }

    public class HospitalAlignmentExclusives : IExposable
    {
        public bool AltruisticShelterPolicy;
        public bool CorporateConciergePolicy;
        public bool ClandestineProlongStayPolicy;
        public bool ClandestineRelapseProtocolPolicy;

        public int NextDonationTick = -1;
        public int NextSpaIncomeTick = -1;

        public static bool IsEnabled => HospitalMod.Settings.EnableAlignmentExclusives;

        public void ExposeData()
        {
            Scribe_Values.Look(ref AltruisticShelterPolicy, "altruisticShelterPolicy", false);
            Scribe_Values.Look(ref CorporateConciergePolicy, "corporateConciergePolicy", false);
            Scribe_Values.Look(ref ClandestineProlongStayPolicy, "clandestineProlongStayPolicy", false);
            Scribe_Values.Look(ref ClandestineRelapseProtocolPolicy, "clandestineRelapseProtocolPolicy", false);
            Scribe_Values.Look(ref NextDonationTick, "nextDonationTick", -1);
            Scribe_Values.Look(ref NextSpaIncomeTick, "nextSpaIncomeTick", -1);
        }

        public static ModularHospitalRoomType ClassifyRoom(Room room, out int keyElements, out float qualityScore)
        {
            keyElements = 0;
            qualityScore = 0f;
            if (room == null || room.PsychologicallyOutdoors) return ModularHospitalRoomType.None;

            int fountains = 0;
            int planters = 0;
            int benches = 0;
            int sculptures = 0;
            int hotTubs = 0;
            int ofuros = 0;
            int candles = 0;
            int saunaHeaters = 0;

            List<Thing> things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || t.Destroyed || !t.Spawned) continue;
                string defName = t.def.defName;
                if (defName == "Hospital_ZenFountain") fountains++;
                else if (defName == "Hospital_HealingFlowerPlanter") planters++;
                else if (defName == "Hospital_GardenBench") benches++;
                else if (defName == "Hospital_HotTub") hotTubs++;
                else if (defName == "Hospital_OfuroBath") ofuros++;
                else if (defName == "Hospital_AromaCandles") candles++;
                else if (defName == "Hospital_SaunaHeater") saunaHeaters++;
                else if (t is Building_Art) sculptures++;
            }

            // Priority 1: Dedicated Sauna (Sauna Heater without HotTub/Ofuro)
            if (saunaHeaters > 0 && hotTubs == 0 && ofuros == 0)
            {
                keyElements = saunaHeaters + benches + candles;
                qualityScore = Mathf.Clamp(40f + saunaHeaters * 20f + benches * 12f + candles * 10f + Mathf.Max(0f, room.GetStat(RoomStatDefOf.Beauty) * 4f), 20f, 100f);
                return ModularHospitalRoomType.Sauna;
            }

            // Priority 2: Medical Spa (Hot Tub or Ofuro Bath)
            if (hotTubs > 0 || ofuros > 0)
            {
                keyElements = hotTubs + ofuros + candles + saunaHeaters + benches;
                qualityScore = Mathf.Clamp(35f + hotTubs * 28f + ofuros * 18f + candles * 10f + saunaHeaters * 12f + Mathf.Max(0f, room.GetStat(RoomStatDefOf.Beauty) * 3f), 20f, 100f);
                return ModularHospitalRoomType.MedicalSpa;
            }

            // Priority 3: Therapeutic Garden (Zen Fountain, OR 2+ Healing Planters + Bench)
            if (fountains > 0 || (planters >= 2 && benches >= 1))
            {
                keyElements = fountains + planters + benches + sculptures;
                qualityScore = Mathf.Clamp(35f + fountains * 25f + planters * 10f + benches * 10f + sculptures * 12f + Mathf.Max(0f, room.GetStat(RoomStatDefOf.Beauty) * 3f), 20f, 100f);
                return ModularHospitalRoomType.TherapeuticGarden;
            }

            return ModularHospitalRoomType.None;
        }

        public static List<ModularRoomSummary> ScanModularRooms(Map map)
        {
            List<ModularRoomSummary> results = new List<ModularRoomSummary>();
            if (map == null) return results;

            HashSet<int> checkedRooms = new HashSet<int>();
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || !b.Spawned) continue;
                string dn = b.def.defName;
                if (dn != "Hospital_ZenFountain" && dn != "Hospital_HealingFlowerPlanter" && dn != "Hospital_HotTub"
                    && dn != "Hospital_OfuroBath" && dn != "Hospital_SaunaHeater")
                {
                    continue;
                }

                Room room = b.GetRoom();
                if (room == null || !checkedRooms.Add(room.ID)) continue;

                ModularHospitalRoomType type = ClassifyRoom(room, out int count, out float score);
                if (type != ModularHospitalRoomType.None)
                {
                    results.Add(new ModularRoomSummary
                    {
                        Room = room,
                        Type = type,
                        KeyElementsCount = count,
                        QualityScore = score
                    });
                }
            }
            return results;
        }

        public static string GetModularRoomLabel(ModularHospitalRoomType type)
        {
            switch (type)
            {
                case ModularHospitalRoomType.TherapeuticGarden: return "HospitalModularRoom_Garden".Translate();
                case ModularHospitalRoomType.MedicalSpa: return "HospitalModularRoom_Spa".Translate();
                case ModularHospitalRoomType.Sauna: return "HospitalModularRoom_Sauna".Translate();
                default: return "";
            }
        }

        public void TickExclusives(Map map, HospitalMapComponent hospital)
        {
            if (!IsEnabled || map == null || hospital == null) return;
            int now = Find.TickManager.TicksGame;

            TickClandestineConditioning(map, hospital);

            if (now % 2000 != 0) return;

            // 1. Altruistic Donation Station periodic care drops (every 5 days)
            int altLevel = hospital.Reputation?.GetAlignmentLevel(HospitalAlignment.Altruistic) ?? 0;
            if (altLevel >= 1 && HasBuilding(map, "Hospital_DonationStation"))
            {
                if (NextDonationTick < 0) NextDonationTick = now + (5 * 60000);
                else if (now >= NextDonationTick)
                {
                    NextDonationTick = now + (5 * 60000);
                    DeliverAltruisticDonation(map, hospital, altLevel);
                }
            }

            // 2. Corporate Medical Spa & Sauna periodic VIP wellness income (every 3 days)
            int corpLevel = hospital.Reputation?.GetAlignmentLevel(HospitalAlignment.Corporate) ?? 0;
            List<ModularRoomSummary> rooms = ScanModularRooms(map);
            bool hasGarden = false;
            int spaBonusSilver = 0;
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i].Type == ModularHospitalRoomType.TherapeuticGarden) hasGarden = true;
                else if (rooms[i].Type == ModularHospitalRoomType.MedicalSpa) spaBonusSilver += Mathf.RoundToInt(120f + rooms[i].QualityScore * 2.2f);
                else if (rooms[i].Type == ModularHospitalRoomType.Sauna) spaBonusSilver += Mathf.RoundToInt(80f + rooms[i].QualityScore * 1.4f);
            }

            // Therapeutic Garden passive benefit: accelerates Rehab stay progress & boosts mood of patients
            if (hasGarden && hospital.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    PatientData data = pair.Value;
                    if (p == null || data == null || data.Dismissed || p.Dead || !p.Spawned) continue;
                    if (data.Type == PatientType.Rehab && data.RehabStayEndTick > now)
                    {
                        data.RehabStayEndTick -= 800; // Faster rehab recovery!
                    }
                }
            }

            if (spaBonusSilver > 0 && (corpLevel >= 1 || HospitalMod.Settings.EnableRoomTiersAndWards))
            {
                if (NextSpaIncomeTick < 0) NextSpaIncomeTick = now + (3 * 60000);
                else if (now >= NextSpaIncomeTick)
                {
                    NextSpaIncomeTick = now + (3 * 60000);
                    int payout = corpLevel >= 2 ? Mathf.RoundToInt(spaBonusSilver * 1.35f) : spaBonusSilver;
                    DeliverSpaWellnessIncome(map, hospital, payout);
                }
            }
        }

        private static void TickClandestineConditioning(Map map, HospitalMapComponent hospital)
        {
            if (hospital.Patients == null || hospital.Patients.Count == 0) return;

            bool hasSerum = CountItem(map, "Hospital_ExperimentalSerum") > 0;
            foreach (var pair in hospital.Patients)
            {
                Pawn pawn = pair.Key;
                PatientData data = pair.Value;
                if (pawn == null || data == null || data.Dismissed || pawn.Dead || !pawn.Spawned || data.IsConditioned) continue;
                if (!(pawn.CurrentBed() is Building_HospitalRestraintBed)) continue;

                Room room = pawn.GetRoom();
                if (room == null || !RoomHasBuilding(room, "Hospital_ConditioningTerminal")) continue;

                float step = hasSerum ? 0.065f : 0.035f;
                data.ConditioningProgress = Mathf.Clamp01(data.ConditioningProgress + step);
                if (data.ConditioningProgress >= 1f)
                {
                    data.IsConditioned = true;
                    if (pawn.guest != null)
                    {
                        pawn.guest.Recruitable = true; // Breaks Unwaveringly Loyal!
                    }
                    if (hospital.Reputation != null)
                    {
                        hospital.Reputation.ClandestineScore += 10f;
                    }
                    Messages.Message(
                        "HospitalConditioningComplete".Translate(pawn.LabelShortCap),
                        new LookTargets(pawn),
                        MessageTypeDefOf.NeutralEvent);
                }
            }
        }

        public static void DeliverAltruisticDonation(Map map, HospitalMapComponent hospital, int level = 1)
        {
            List<Thing> gifts = new List<Thing>();
            Thing herbal = ThingMaker.MakeThing(ThingDefOf.MedicineHerbal);
            herbal.stackCount = level >= 2 ? 12 : 6;
            gifts.Add(herbal);

            ThingDef bloodDef = DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_BloodBag");
            if (bloodDef != null)
            {
                Thing bags = ThingMaker.MakeThing(bloodDef);
                bags.stackCount = level >= 2 ? 4 : 2;
                gifts.Add(bags);
            }

            if (level >= 2)
            {
                Thing ind = ThingMaker.MakeThing(ThingDefOf.MedicineIndustrial);
                ind.stackCount = 4;
                gifts.Add(ind);
            }

            IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropCell, map, gifts, 110, false, false);
            Messages.Message(
                "HospitalAltruisticDonationDelivered".Translate(),
                new LookTargets(dropCell, map),
                MessageTypeDefOf.PositiveEvent);
        }

        public static void DeliverSpaWellnessIncome(Map map, HospitalMapComponent hospital, int silverAmount)
        {
            if (silverAmount <= 0) return;

            if (HospitalMod.Settings.EnableVteBankIntegration
                && VteBankUtility.TryDeposit(map, hospital, silverAmount, null, out int net, out _, out string bankName))
            {
                Messages.Message(
                    "HospitalSpaWellnessIncomeBank".Translate(((float)net).ToStringMoney(), bankName),
                    MessageTypeDefOf.PositiveEvent);
                return;
            }

            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
            silver.stackCount = Mathf.Min(silverAmount, ThingDefOf.Silver.stackLimit);
            IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropCell, map, new List<Thing> { silver }, 110, false, false);
            Messages.Message(
                "HospitalSpaWellnessIncomeDrop".Translate(silverAmount),
                new LookTargets(dropCell, map),
                MessageTypeDefOf.PositiveEvent);
        }

        public static int CalculateBlackMarketSlavePrice(Pawn pawn, PatientData data)
        {
            if (pawn == null) return 0;
            float baseVal = Mathf.Max(250f, pawn.MarketValue * 0.65f);
            float billBonus = data != null ? Mathf.Min(400f, (data.Bill + data.SurgeryBill) * 0.35f) : 0f;
            return Mathf.RoundToInt(baseVal + billBonus);
        }

        public static bool SellConditionedPatientToSlaveShip(Pawn pawn, Map map, HospitalMapComponent hospital)
        {
            if (pawn == null || map == null || hospital == null) return false;
            if (!hospital.GetPatientData(pawn, out PatientData data)) return false;

            int price = CalculateBlackMarketSlavePrice(pawn, data);
            Faction originFaction = pawn.Faction;

            // Pay player
            if (!(HospitalMod.Settings.EnableVteBankIntegration
                && VteBankUtility.TryDeposit(map, hospital, price, null, out _, out _, out _)))
            {
                Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                silver.stackCount = Mathf.Min(price, ThingDefOf.Silver.stackLimit);
                IntVec3 dropCell = DropCellFinder.TradeDropSpot(map);
                DropPodUtility.DropThingsNear(dropCell, map, new List<Thing> { silver }, 110, false, false);
            }

            // Remove patient cleanly as sold to orbital ship
            data.Dismissed = true;
            hospital.Patients.Remove(pawn);
            if (pawn.Spawned)
            {
                pawn.DeSpawn(DestroyMode.Vanish);
            }

            if (hospital.Reputation != null)
            {
                hospital.Reputation.ClandestineScore += 18f;
            }

            // Slight chance the origin faction gets suspicious (-10 goodwill)
            if (originFaction != null && !originFaction.IsPlayer && !originFaction.defeated && Rand.Chance(0.35f))
            {
                originFaction.TryAffectGoodwillWith(Faction.OfPlayer, -10, canSendMessage: false);
            }

            Messages.Message(
                "HospitalSlaveShipSoldMessage".Translate(pawn.LabelShortCap, price),
                MessageTypeDefOf.NeutralEvent);
            return true;
        }

        private static bool HasBuilding(Map map, string defName)
        {
            List<Building> all = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].Spawned && all[i].def.defName == defName) return true;
            }
            return false;
        }

        private static bool RoomHasBuilding(Room room, string defName)
        {
            List<Thing> things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] != null && things[i].Spawned && things[i].def.defName == defName) return true;
            }
            return false;
        }

        private static int CountItem(Map map, string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null) return 0;
            return map.resourceCounter.GetCount(def);
        }
    }
}
