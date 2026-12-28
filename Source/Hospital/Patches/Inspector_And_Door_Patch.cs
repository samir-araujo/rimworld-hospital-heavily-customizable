using System.Collections.Generic;
using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Patches
{
    /// <summary>
    /// Adds a "Restricted Access (Hide from Inspector)" toggle gizmo to player doors
    /// without injecting ThingComps into vanilla doors (100% save-safe).
    /// </summary>
    [HarmonyPatch(typeof(Building_Door), nameof(Building_Door.GetGizmos))]
    public static class Door_RestrictedAccess_Gizmo_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Building_Door __instance, ref IEnumerable<Gizmo> __result)
        {
            if (__instance == null || !__instance.Spawned || __instance.Faction != Faction.OfPlayer) return;
            if (!HospitalInspectorUtility.IsEnabled) return;
            HospitalMapComponent hospital = __instance.Map?.GetComponent<HospitalMapComponent>();
            if (hospital == null) return;

            __result = AppendGizmo(__result, __instance, hospital);
        }

        private static IEnumerable<Gizmo> AppendGizmo(IEnumerable<Gizmo> original, Building_Door door, HospitalMapComponent hospital)
        {
            foreach (Gizmo g in original)
            {
                yield return g;
            }

            Command_Toggle toggle = new Command_Toggle
            {
                defaultLabel = "HospitalRestrictedDoorLabel".Translate(),
                defaultDesc = "HospitalRestrictedDoorDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Hospital/RestrictedAccess", false) ?? BaseContent.BadTex,
                isActive = () => HospitalInspectorUtility.IsDoorRestricted(door, hospital),
                toggleAction = () => HospitalInspectorUtility.ToggleDoorRestricted(door, hospital)
            };
            yield return toggle;
        }
    }

    /// <summary>
    /// Shows [Restricted Access] in door inspect string when enabled.
    /// </summary>
    [HarmonyPatch(typeof(Building_Door), nameof(Building_Door.GetInspectString))]
    public static class Door_RestrictedAccess_Inspect_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Building_Door __instance, ref string __result)
        {
            if (__instance == null || !__instance.Spawned || !HospitalInspectorUtility.IsEnabled) return;
            HospitalMapComponent hospital = __instance.Map?.GetComponent<HospitalMapComponent>();
            if (!HospitalInspectorUtility.IsDoorRestricted(__instance, hospital)) return;

            string tag = "HospitalRestrictedDoorInspect".Translate();
            __result = string.IsNullOrEmpty(__result) ? tag : __result + "\n" + tag;
        }
    }

    /// <summary>
    /// Right-click FloatMenu options on an active Physical Sanitary Inspector:
    /// Guided Tour (Social/Receptionist) and Bribe (Silver -> Clandestine).
    /// </summary>
    public class FloatMenuOptionProvider_HospitalInspector : FloatMenuOptionProvider
    {
        public override bool Drafted => true;
        public override bool Undrafted => true;
        public override bool Multiselect => false;

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
        {
            Pawn actor = context?.FirstSelectedPawn;
            if (actor == null || clickedPawn == null || actor == clickedPawn) yield break;
            if (!actor.IsColonistPlayerControlled) yield break;
            if (!HospitalInspectorUtility.IsInspector(clickedPawn, out HospitalMapComponent hospital)) yield break;

            HospitalInspectionSession session = hospital.ActiveInspection;
            if (session == null || !session.IsActive) yield break;

            if (!session.GuidedTourCompleted)
            {
                yield return new FloatMenuOption(
                    "HospitalInspectorActionGuidedTour".Translate(clickedPawn.LabelShortCap),
                    () =>
                    {
                        JobDef tourJob = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_InspectorGuidedTour");
                        if (tourJob != null)
                        {
                            actor.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(tourJob, clickedPawn), Verse.AI.JobTag.Misc);
                        }
                        else
                        {
                            HospitalInspectorUtility.ApplyGuidedTour(actor, hospital);
                        }
                    });
            }

            if (!session.BribeAttempted)
            {
                int bribeCost = HospitalInspectorUtility.GetCurrentBribeCost(session, hospital);
                yield return new FloatMenuOption(
                    "HospitalInspectorActionBribe".Translate(clickedPawn.LabelShortCap, bribeCost),
                    () =>
                    {
                        JobDef bribeJob = DefDatabase<JobDef>.GetNamedSilentFail("Hospital_InspectorBribe");
                        if (bribeJob != null)
                        {
                            actor.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(bribeJob, clickedPawn), Verse.AI.JobTag.Misc);
                        }
                        else
                        {
                            HospitalInspectorUtility.AttemptBribe(actor, actor.Map, hospital);
                        }
                    });
            }
        }
    }

    /// <summary>
    /// Allows the player to explicitly designate any active patient for the Clandestine Conditioning room,
    /// so normal patients never wander into the secret room automatically.
    /// </summary>
    public class FloatMenuOptionProvider_ClandestineConditioning : FloatMenuOptionProvider
    {
        public override bool Drafted => true;
        public override bool Undrafted => true;
        public override bool Multiselect => false;

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
        {
            Pawn actor = context?.FirstSelectedPawn;
            if (actor == null || clickedPawn == null || actor == clickedPawn) yield break;
            if (!actor.IsColonistPlayerControlled || !HospitalAlignmentExclusives.IsEnabled) yield break;
            if (!clickedPawn.IsPatient(out HospitalMapComponent hospital)) yield break;
            if (!hospital.GetPatientData(clickedPawn, out PatientData data) || data == null || data.Dismissed || data.IsConditioned) yield break;

            // Only show if the map actually has a Conditioning Terminal built
            bool hasTerminal = false;
            List<Building> all = actor.Map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].Spawned && all[i].def.defName == "Hospital_ConditioningTerminal")
                {
                    hasTerminal = true;
                    break;
                }
            }
            if (!hasTerminal) yield break;

            if (!data.DesignatedForConditioning)
            {
                yield return new FloatMenuOption(
                    "HospitalClandestineDesignateOption".Translate(clickedPawn.LabelShortCap),
                    () =>
                    {
                        data.DesignatedForConditioning = true;
                        data.NeedsRestraintBed = true;
                        clickedPawn.jobs?.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
                        Messages.Message(
                            "HospitalClandestineDesignatedMsg".Translate(clickedPawn.LabelShortCap),
                            new LookTargets(clickedPawn),
                            MessageTypeDefOf.NeutralEvent);
                    });
            }
            else
            {
                yield return new FloatMenuOption(
                    "HospitalClandestineCancelDesignateOption".Translate(clickedPawn.LabelShortCap),
                    () =>
                    {
                        data.DesignatedForConditioning = false;
                        data.NeedsRestraintBed = false;
                        clickedPawn.jobs?.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
                    });
            }
        }
    }
}
