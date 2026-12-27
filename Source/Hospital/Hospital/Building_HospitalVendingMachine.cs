using System.Collections.Generic;
using System.Text;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Hospital
{
    public enum VendingPriceTier
    {
        FreeOrCost = 0,
        Fair = 1,
        Overpriced = 2
    }

    public class Building_HospitalVendingMachine : Building
    {
        public const int MaxStock = 20;
        public const int MaxCashbox = 500;
        public const int CashboxAlertThreshold = 250;
        public const int MaxCarryPerRestock = 5;

        // Real base items stored inside the machine (ThingDef -> count)
        public Dictionary<ThingDef, int> StoredItems = new Dictionary<ThingDef, int>();
        // Player-selected item defs allowed to be stocked & sold in this machine
        public HashSet<ThingDef> AllowedItemDefs = new HashSet<ThingDef>();
        private bool allowedDefaultsInitialized;

        // Legacy fallback count for saves created before real-item storage
        public int Stock = 0;
        public int CashboxSilver = 0;
        public VendingPriceTier PriceTier = VendingPriceTier.Fair;
        public int TotalSales = 0;

        private List<ThingDef> _storedKeysWorking;
        private List<int> _storedValsWorking;

        private Graphic cachedFullGraphic;
        private Graphic cachedEmptyGraphic;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            EnsureAllowedDefaults();
        }

        public void EnsureAllowedDefaults()
        {
            AllowedItemDefs ??= new HashSet<ThingDef>();
            StoredItems ??= new Dictionary<ThingDef, int>();
            if (allowedDefaultsInitialized) return;
            allowedDefaultsInitialized = true;

            if (AllowedItemDefs.Count == 0)
            {
                string[] defaultDefs =
                {
                    "MealSimple",
                    "MealFine",
                    "MealSurvivalPack",
                    "Chocolate",
                    "Beer",
                    "PsychiteTea",
                    "Pemmican"
                };
                for (int i = 0; i < defaultDefs.Length; i++)
                {
                    ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(defaultDefs[i]);
                    if (d != null) AllowedItemDefs.Add(d);
                }
            }
        }

        public int TotalStock
        {
            get
            {
                int sum = Mathf.Max(0, Stock);
                if (StoredItems != null)
                {
                    foreach (var pair in StoredItems)
                    {
                        if (pair.Key != null && pair.Value > 0) sum += pair.Value;
                    }
                }
                return sum;
            }
        }

        public bool IsEmpty => TotalStock <= 0;
        public bool NeedsRestock => TotalStock < MaxStock && AllowedItemDefs != null && AllowedItemDefs.Count > 0;
        public bool IsCashboxFull => CashboxSilver >= CashboxAlertThreshold;
        public bool CanDispense => TotalStock > 0 && CashboxSilver < MaxCashbox;
        public int FreeStockSpace => Mathf.Max(0, MaxStock - TotalStock);

        public bool IsItemAllowed(ThingDef def)
        {
            EnsureAllowedDefaults();
            return def != null && AllowedItemDefs.Contains(def);
        }

        public float PriceMultiplier
        {
            get
            {
                switch (PriceTier)
                {
                    case VendingPriceTier.FreeOrCost: return 0.75f;
                    case VendingPriceTier.Overpriced: return 2.40f;
                    default: return 1.35f;
                }
            }
        }

        public int ComputePriceFor(ThingDef itemDef)
        {
            float mv = itemDef != null ? Mathf.Max(4f, itemDef.BaseMarketValue) : 12f;
            return Mathf.Max(3, Mathf.RoundToInt(mv * PriceMultiplier));
        }

        public override Graphic Graphic
        {
            get
            {
                if (IsEmpty)
                {
                    cachedEmptyGraphic ??= GraphicDatabase.Get<Graphic_Single>(
                        "Things/Building/Misc/VendingMachine_Empty",
                        def.graphicData.shaderType.Shader,
                        def.graphicData.drawSize,
                        DrawColor);
                    return cachedEmptyGraphic;
                }
                cachedFullGraphic ??= GraphicDatabase.Get<Graphic_Single>(
                    "Things/Building/Misc/VendingMachine_Full",
                    def.graphicData.shaderType.Shader,
                    def.graphicData.drawSize,
                    DrawColor);
                return cachedFullGraphic;
            }
        }

        public void AddRealItems(ThingDef itemDef, int count)
        {
            if (itemDef == null || count <= 0) return;
            StoredItems ??= new Dictionary<ThingDef, int>();
            bool wasEmpty = IsEmpty;
            int add = Mathf.Min(count, FreeStockSpace);
            if (add <= 0) return;

            if (StoredItems.TryGetValue(itemDef, out int cur))
            {
                StoredItems[itemDef] = cur + add;
            }
            else
            {
                StoredItems[itemDef] = add;
            }

            if (wasEmpty && !IsEmpty && Map != null)
            {
                Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
            }
        }

        public void ClearAllStock()
        {
            Stock = 0;
            StoredItems?.Clear();
            if (Map != null)
            {
                Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
            }
        }

        private ThingDef PopOneStoredItem()
        {
            if (StoredItems != null && StoredItems.Count > 0)
            {
                ThingDef chosen = null;
                foreach (var pair in StoredItems)
                {
                    if (pair.Key != null && pair.Value > 0)
                    {
                        chosen = pair.Key;
                        break;
                    }
                }
                if (chosen != null)
                {
                    StoredItems[chosen]--;
                    if (StoredItems[chosen] <= 0) StoredItems.Remove(chosen);
                    return chosen;
                }
            }
            if (Stock > 0)
            {
                Stock--;
                return DefDatabase<ThingDef>.GetNamedSilentFail("MealSimple");
            }
            return null;
        }

        public void DispenseTo(Pawn buyer)
        {
            if (IsEmpty) return;
            ThingDef soldDef = PopOneStoredItem();
            if (soldDef == null) return;

            int price = ComputePriceFor(soldDef);
            CashboxSilver = Mathf.Min(MaxCashbox, CashboxSilver + price);
            TotalSales++;

            if (buyer?.needs?.food != null)
            {
                float nutrition = soldDef.ingestible?.CachedNutrition ?? 0.35f;
                buyer.needs.food.CurLevel = Mathf.Min(buyer.needs.food.MaxLevel, buyer.needs.food.CurLevel + Mathf.Max(0.25f, nutrition));
            }
            if (buyer?.needs?.joy != null && (soldDef.ingestible?.joy ?? 0f) > 0f)
            {
                buyer.needs.joy.GainJoy(soldDef.ingestible.joy, soldDef.ingestible.joyKind ?? JoyKindDefOf.Gluttonous);
            }

            HospitalMapComponent hospital = Map?.GetComponent<HospitalMapComponent>();
            if (hospital?.Reputation != null && HospitalMod.Settings.EnableAlignmentSystem)
            {
                if (PriceTier == VendingPriceTier.FreeOrCost)
                {
                    hospital.Reputation.AltruismScore = Mathf.Min(100f, hospital.Reputation.AltruismScore + 0.5f);
                }
                else if (PriceTier == VendingPriceTier.Overpriced)
                {
                    hospital.Reputation.CorporateScore = Mathf.Min(100f, hospital.Reputation.CorporateScore + 0.8f);
                }
            }

            HospitalVisualOverlay.TryEmitBubble(buyer, HospitalBubbleType.Silver, bypassCooldown: true);
            if (IsEmpty && Map != null)
            {
                Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
            }
        }

        public int CollectCashbox(IntVec3 dropCell)
        {
            int amount = CashboxSilver;
            if (amount <= 0 || Map == null) return 0;
            CashboxSilver = 0;

            int stackLimit = Mathf.Max(1, ThingDefOf.Silver.stackLimit);
            int remaining = amount;
            while (remaining > 0)
            {
                int count = Mathf.Min(remaining, stackLimit);
                Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                silver.stackCount = count;
                GenPlace.TryPlaceThing(silver, dropCell, Map, ThingPlaceMode.Near);
                remaining -= count;
            }
            return amount;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Stock, "stock", 0);
            Scribe_Values.Look(ref CashboxSilver, "cashboxSilver", 0);
            Scribe_Values.Look(ref PriceTier, "priceTier", VendingPriceTier.Fair);
            Scribe_Values.Look(ref TotalSales, "totalSales", 0);
            Scribe_Values.Look(ref allowedDefaultsInitialized, "allowedDefaultsInitialized", false);
            Scribe_Collections.Look(ref StoredItems, "storedItems", LookMode.Def, LookMode.Value, ref _storedKeysWorking, ref _storedValsWorking);
            Scribe_Collections.Look(ref AllowedItemDefs, "allowedItemDefs", LookMode.Def);
            StoredItems ??= new Dictionary<ThingDef, int>();
            AllowedItemDefs ??= new HashSet<ThingDef>();
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            string tierLabel = GetPriceTierLabel(PriceTier);
            int pct = Mathf.RoundToInt(PriceMultiplier * 100f);
            StringBuilder sb = new StringBuilder();
            if (!string.IsNullOrEmpty(baseStr)) sb.AppendLine(baseStr);
            sb.Append("HospitalVendingInspectReal".Translate(TotalStock, MaxStock, CashboxSilver, MaxCashbox, tierLabel, pct));

            if (StoredItems != null && StoredItems.Count > 0)
            {
                sb.AppendLine();
                List<string> items = new List<string>(StoredItems.Count);
                foreach (var pair in StoredItems)
                {
                    if (pair.Key != null && pair.Value > 0)
                    {
                        items.Add($"{pair.Key.LabelCap} x{pair.Value}");
                    }
                }
                if (items.Count > 0)
                {
                    sb.Append("HospitalVendingContentsLine".Translate(string.Join(", ", items)));
                }
            }
            return sb.ToString();
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;

            yield return new Command_Action
            {
                defaultLabel = "HospitalVendingItemsGizmo".Translate(AllowedItemDefs?.Count ?? 0),
                defaultDesc = "HospitalVendingItemsGizmoDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/AsSurgery"),
                action = delegate
                {
                    EnsureAllowedDefaults();
                    Find.WindowStack.Add(new Dialog_VendingMachineConfig(this));
                }
            };

            yield return new Command_Action
            {
                defaultLabel = "HospitalVendingPriceGizmo".Translate(GetPriceTierLabel(PriceTier)),
                defaultDesc = "HospitalVendingPriceGizmoDescReal".Translate(Mathf.RoundToInt(PriceMultiplier * 100f)),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/AsHospital"),
                action = delegate
                {
                    PriceTier = (VendingPriceTier)(((int)PriceTier + 1) % 3);
                }
            };

            if (CashboxSilver > 0)
            {
                yield return new Command_Action
                {
                    defaultLabel = "HospitalVendingCollectNow".Translate(CashboxSilver),
                    defaultDesc = "HospitalVendingCollectNowDesc".Translate(),
                    icon = HospitalTextures.VendingCashFull ?? ContentFinder<Texture2D>.Get("UI/Commands/AsHospital"),
                    action = delegate
                    {
                        int collected = CollectCashbox(InteractionCell.IsValid ? InteractionCell : Position);
                        if (collected > 0)
                        {
                            Messages.Message("HospitalVendingCollectedMsg".Translate(collected), this, MessageTypeDefOf.PositiveEvent, false);
                        }
                    }
                };
            }
        }

        public static string GetPriceTierLabel(VendingPriceTier tier)
        {
            return $"HospitalVendingPrice_{tier}".Translate();
        }

        public static List<ThingDef> GetCandidateVendingItems()
        {
            List<ThingDef> list = new List<ThingDef>(32);
            List<ThingDef> all = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < all.Count; i++)
            {
                ThingDef d = all[i];
                if (d == null || !d.IsIngestible || d.ingestible == null || d.IsCorpse || d.IsMeat) continue;
                if (d.ingestible.HumanEdible && d.ingestible.preferability >= FoodPreferability.RawTasty && d.BaseMarketValue > 0f)
                {
                    list.Add(d);
                }
                else if (d.IsDrug && d.ingestible.drugCategory == DrugCategory.Social)
                {
                    list.Add(d);
                }
            }
            list.Sort((a, b) => string.Compare(a.label, b.label, System.StringComparison.OrdinalIgnoreCase));
            return list;
        }
    }

    public class Dialog_VendingMachineConfig : Window
    {
        private readonly Building_HospitalVendingMachine machine;
        private readonly List<ThingDef> candidates;
        private Vector2 scrollPos = Vector2.zero;

        public Dialog_VendingMachineConfig(Building_HospitalVendingMachine machine)
        {
            this.machine = machine;
            this.candidates = Building_HospitalVendingMachine.GetCandidateVendingItems();
            forcePause = true;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(450f, 520f);

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 28f), "HospitalVendingConfigTitle".Translate());
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.82f, 0.86f, 0.92f);
            Widgets.Label(new Rect(inRect.x, inRect.y + 28f, inRect.width, 32f), "HospitalVendingConfigDesc".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            float btnY = inRect.y + 64f;
            float halfW = (inRect.width - 8f) / 2f;
            if (Widgets.ButtonText(new Rect(inRect.x, btnY, halfW, 24f), "HospitalVendingSelectAll".Translate()))
            {
                for (int i = 0; i < candidates.Count; i++) machine.AllowedItemDefs.Add(candidates[i]);
            }
            if (Widgets.ButtonText(new Rect(inRect.x + halfW + 8f, btnY, halfW, 24f), "HospitalVendingSelectNone".Translate()))
            {
                machine.AllowedItemDefs.Clear();
            }

            Rect listRect = new Rect(inRect.x, btnY + 32f, inRect.width, inRect.height - (btnY + 32f) - 44f);
            float rowH = 26f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, candidates.Count * rowH);
            Widgets.BeginScrollView(listRect, ref scrollPos, viewRect);
            for (int i = 0; i < candidates.Count; i++)
            {
                ThingDef d = candidates[i];
                bool allowed = machine.AllowedItemDefs.Contains(d);
                bool prev = allowed;
                int price = machine.ComputePriceFor(d);
                string label = $"{d.LabelCap}  ({price} Ag)";
                Widgets.CheckboxLabeled(new Rect(4f, i * rowH, viewRect.width - 8f, rowH), label, ref allowed);
                if (allowed != prev)
                {
                    if (allowed) machine.AllowedItemDefs.Add(d);
                    else machine.AllowedItemDefs.Remove(d);
                }
            }
            Widgets.EndScrollView();
        }
    }

    public class JobDriver_UseVendingMachine : JobDriver
    {
        private Building_HospitalVendingMachine Machine => TargetThingA as Building_HospitalVendingMachine;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil buy = Toils_General.Wait(90);
            buy.WithProgressBarToilDelay(TargetIndex.A);
            buy.tickAction = delegate
            {
                if (Machine != null) pawn.rotationTracker.FaceTarget(Machine);
            };
            buy.AddFinishAction(delegate
            {
                if (Machine == null || !Machine.CanDispense || Map == null) return;
                Machine.DispenseTo(pawn);
                HospitalMapComponent hospital = Map.GetComponent<HospitalMapComponent>();
                if (hospital != null && hospital.GetPatientData(pawn, out PatientData data) && data != null)
                {
                    data.LastVendingPurchaseTick = Find.TickManager.TicksGame;
                }
            });
            yield return buy;
        }
    }

    public class WorkGiver_RestockVendingMachine : WorkGiver_Scanner
    {
        private static ThingDef vendingDef;
        private static JobDef restockJobDef;

        public override ThingRequest PotentialWorkThingRequest
        {
            get
            {
                vendingDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_VendingMachine");
                return vendingDef != null ? ThingRequest.ForDef(vendingDef) : ThingRequest.ForGroup(ThingRequestGroup.Nothing);
            }
        }

        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (pawn?.Map == null) return true;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.StaffSchedule != null && !forced
                && !hospital.StaffSchedule.ShouldPawnPerformRoleJob(pawn, pawn.Map, HospitalStaffRole.Receptionist))
            {
                return true;
            }
            return false;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_HospitalVendingMachine vm) || !vm.Spawned || vm.IsBurning() || vm.IsForbidden(pawn)) return false;
            if (!vm.NeedsRestock) return false;
            if (!pawn.CanReserveAndReach(vm, PathEndMode.InteractionCell, Danger.Some, 1, -1, null, forced)) return false;
            return FindRestockItemFor(pawn, vm) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_HospitalVendingMachine vm)) return null;
            Thing item = FindRestockItemFor(pawn, vm);
            if (item == null) return null;
            restockJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_RestockVendingMachine");
            if (restockJobDef == null) return null;
            Job job = JobMaker.MakeJob(restockJobDef, vm, item);
            job.count = Mathf.Min(vm.FreeStockSpace, Mathf.Min(Building_HospitalVendingMachine.MaxCarryPerRestock, item.stackCount));
            return job;
        }

        private static Thing FindRestockItemFor(Pawn pawn, Building_HospitalVendingMachine vm)
        {
            vm.EnsureAllowedDefaults();
            if (vm.AllowedItemDefs == null || vm.AllowedItemDefs.Count == 0) return null;

            return GenClosest.ClosestThingReachable(
                pawn.Position,
                pawn.Map,
                ThingRequest.ForGroup(ThingRequestGroup.HaulableEver),
                PathEndMode.ClosestTouch,
                TraverseParms.For(pawn),
                9999f,
                t => t.Spawned
                    && vm.IsItemAllowed(t.def)
                    && !t.IsForbidden(pawn)
                    && pawn.CanReserve(t));
        }
    }

    public class JobDriver_RestockVendingMachine : JobDriver
    {
        private Building_HospitalVendingMachine Machine => TargetThingA as Building_HospitalVendingMachine;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(TargetB, job, 1, Mathf.Max(1, job.count), null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.B)
                .FailOnSomeonePhysicallyInteracting(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B, putRemainderInQueue: false, subtractNumTakenFromJobCount: false)
                .FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil restock = Toils_General.Wait(100);
            restock.WithProgressBarToilDelay(TargetIndex.A);
            restock.AddFinishAction(delegate
            {
                if (Machine == null || !Machine.Spawned) return;
                Thing carried = pawn.carryTracker?.CarriedThing;
                if (carried != null && carried.stackCount > 0)
                {
                    int toStore = Mathf.Min(carried.stackCount, Machine.FreeStockSpace);
                    if (toStore > 0)
                    {
                        ThingDef itemDef = carried.def;
                        if (carried.stackCount > toStore)
                        {
                            carried.SplitOff(toStore).Destroy();
                        }
                        else
                        {
                            carried.Destroy();
                        }
                        Machine.AddRealItems(itemDef, toStore);
                    }
                }
            });
            yield return restock;
        }
    }

    public class WorkGiver_CollectVendingCash : WorkGiver_Scanner
    {
        private static ThingDef vendingDef;
        private static JobDef collectJobDef;

        public override ThingRequest PotentialWorkThingRequest
        {
            get
            {
                vendingDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_VendingMachine");
                return vendingDef != null ? ThingRequest.ForDef(vendingDef) : ThingRequest.ForGroup(ThingRequestGroup.Nothing);
            }
        }

        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (pawn?.Map == null) return true;
            HospitalMapComponent hospital = pawn.Map.GetComponent<HospitalMapComponent>();
            if (hospital?.StaffSchedule != null && !forced
                && !hospital.StaffSchedule.ShouldPawnPerformRoleJob(pawn, pawn.Map, HospitalStaffRole.Receptionist))
            {
                return true;
            }
            return false;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_HospitalVendingMachine vm) || !vm.Spawned || vm.IsBurning() || vm.IsForbidden(pawn)) return false;
            if (!forced && !vm.IsCashboxFull) return false;
            if (vm.CashboxSilver <= 0) return false;
            return pawn.CanReserveAndReach(vm, PathEndMode.InteractionCell, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            collectJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("Hospital_CollectVendingCash");
            if (collectJobDef == null) return null;
            return JobMaker.MakeJob(collectJobDef, t);
        }
    }

    public class JobDriver_CollectVendingCash : JobDriver
    {
        private Building_HospitalVendingMachine Machine => TargetThingA as Building_HospitalVendingMachine;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil collect = Toils_General.Wait(80);
            collect.WithProgressBarToilDelay(TargetIndex.A);
            collect.AddFinishAction(delegate
            {
                if (Machine == null || !Machine.Spawned) return;
                Machine.CollectCashbox(pawn.Position);
            });
            yield return collect;
        }
    }
}
