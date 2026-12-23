using HarmonyLib;
using RimWorld;
using Verse;

namespace Hospital.Patches
{
    public static class AlliedDefense_Patches
    {
        /// <summary>
        /// Automatically dispatches allied emergency reinforcements when an enemy raid strikes
        /// a renowned hospital, scaling response chance and squad strength with Prestige and Charter.
        /// </summary>
        [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), nameof(IncidentWorker_RaidEnemy.TryExecuteWorker))]
        public static class RaidEnemy_AutoAlliedReinforcements
        {
            [HarmonyPostfix]
            public static void Postfix(IncidentParms parms, bool __result)
            {
                if (!__result || !AlliedDefenseUtility.IsEnabled) return;
                Map map = parms?.target as Map;
                if (map == null) return;

                HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
                if (hospital == null || !hospital.openForBusiness) return;

                AlliedDefenseUtility.TryDispatchEmergencyReinforcements(map, hospital, parms.points, forced: false);
            }
        }
    }
}
