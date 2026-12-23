using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Patches;

public class BedColorPatch
{
    private static readonly Color SheetColorHospital = new Color(33f / 85f, 33f / 85f, 0.8862745f);
    private static readonly Color SheetColorSurgery = new Color(0f, 0.9f, 1.0f);
    private static readonly Color SheetColorVip = new Color(0.95f, 0.78f, 0.25f);
    private static readonly Color SheetColorPrivate = new Color(0.35f, 0.65f, 0.95f);
    private static readonly Color SheetColorIcu = new Color(0.22f, 0.85f, 0.65f);
    private static readonly Color SheetColorRehab = new Color(0.68f, 0.50f, 0.90f);
    private static readonly Color SheetColorGarrison = new Color(0.36f, 0.52f, 0.30f);

    /// <summary>
    /// Distinct sheet colors for Hospital, Surgery, VIP Suite, Private Room, ICU/Quarantine, and Rehab beds.
    /// </summary>
    [HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.DrawColorTwo), MethodType.Getter)]
    public class DrawColorTwo
    {
        [HarmonyPostfix]
        public static void Postfix(ref Color __result, Building_Bed __instance)
        {
            if (__instance.forOwnerType == BedOwnerType.Prisoner || __instance.forOwnerType == BedOwnerType.Slave || __instance.def == ThingDefOf.RoyalBed) return;
            CompHospitalBed hospitalBed = __instance.TryGetComp<CompHospitalBed>();
            if (hospitalBed == null) return;

            if (AlliedDefenseUtility.IsEnabled && hospitalBed.Garrison)
            {
                __result = SheetColorGarrison;
                return;
            }

            if (!__instance.Medical) return;

            if (HospitalMod.Settings.EnableRoomTiersAndWards && hospitalBed.Hospital)
            {
                if (hospitalBed.BedClass == HospitalBedClass.VipSuite)
                {
                    __result = SheetColorVip;
                    return;
                }
                if (hospitalBed.WardType == HospitalWardType.IcuQuarantine)
                {
                    __result = SheetColorIcu;
                    return;
                }
                if (hospitalBed.WardType == HospitalWardType.PsychiatricRehab)
                {
                    __result = SheetColorRehab;
                    return;
                }
                if (hospitalBed.Surgery)
                {
                    __result = SheetColorSurgery;
                    return;
                }
                if (hospitalBed.BedClass == HospitalBedClass.PrivateRoom)
                {
                    __result = SheetColorPrivate;
                    return;
                }
            }

            if (hospitalBed.Surgery)
            {
                __result = SheetColorSurgery;
            }
            else if (hospitalBed.Hospital)
            {
                __result = SheetColorHospital;
            }
        }
    }
}
