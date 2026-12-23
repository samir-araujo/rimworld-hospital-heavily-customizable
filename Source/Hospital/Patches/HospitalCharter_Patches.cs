using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital.Patches
{
    public static class HospitalCharter_Patches
    {
        /// <summary>
        /// Neutral Sanctuary (Red Cross): non-permanent hostile factions have a high chance
        /// to respect the hospital's neutrality and stand down from direct raids.
        /// </summary>
        [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), nameof(IncidentWorker_RaidEnemy.TryExecuteWorker))]
        public static class RaidEnemy_SanctuaryProtection
        {
            [HarmonyPrefix]
            public static bool Prefix(IncidentParms parms, ref bool __result)
            {
                if (!HospitalCharterUtility.IsEnabled) return true;
                Map map = parms?.target as Map;
                if (map == null || parms.faction == null) return true;

                // Never block forced assassination raids in War Hospital
                HospitalMapComponent hospital = map.GetComponent<HospitalMapComponent>();
                if (HospitalCharterUtility.GetActiveCharter(hospital) != HospitalCharter.NeutralSanctuary)
                {
                    return true;
                }

                if (HospitalCharterUtility.ShouldSanctuaryBlockRaid(map, parms.faction))
                {
                    Messages.Message(
                        "HospitalSanctuaryRaidBlocked".Translate(parms.faction.Name),
                        MessageTypeDefOf.PositiveEvent);
                    __result = false;
                    return false;
                }

                return true;
            }
        }

        /// <summary>
        /// War Hospital Targeted Assassination: raiders prioritize the marked target patient
        /// while the assassination alert is active and the target is reachable.
        /// </summary>
        [HarmonyPatch(typeof(AttackTargetFinder), nameof(AttackTargetFinder.BestAttackTarget))]
        public static class AttackTargetFinder_AssassinationTarget
        {
            [HarmonyPostfix]
            public static void Postfix(IAttackTargetSearcher searcher, ref IAttackTarget __result)
            {
                if (!HospitalCharterUtility.IsEnabled) return;
                Pawn attacker = searcher?.Thing as Pawn;
                if (attacker == null || attacker.Map == null || attacker.Faction == null || !attacker.Faction.HostileTo(Faction.OfPlayer))
                {
                    return;
                }

                HospitalMapComponent hospital = attacker.Map.GetComponent<HospitalMapComponent>();
                if (hospital == null || HospitalCharterUtility.GetActiveCharter(hospital) != HospitalCharter.WarHospital)
                {
                    return;
                }

                Pawn target = hospital.CurrentAssassinationTarget;
                if (target == null || target.Dead || !target.Spawned || target.Map != attacker.Map
                    || Find.TickManager.TicksGame > hospital.AssassinationAlertExpiryTick)
                {
                    hospital.CurrentAssassinationTarget = null;
                    return;
                }

                if (attacker.Faction == target.Faction) return;
                if (attacker.CanReach(target, PathEndMode.Touch, Danger.Deadly))
                {
                    __result = target;
                }
            }
        }
    }
}
