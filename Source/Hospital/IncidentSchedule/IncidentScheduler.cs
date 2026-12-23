using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital;

/*
 * tries to trigger an incident every hour
 */
public class IncidentScheduler : MapComponent
{
    private bool MCEtriggered;
    private bool nicheEventTriggered;
    private bool charterEventTriggered;
    private HospitalMapComponent cachedHospital;
    private static IncidentDef patientArrivesDef;
    private static IncidentDef massCasualtyEventDef;
    private static IncidentDef nicheEventDef;

    public IncidentScheduler(Map map) : base(map)
    {
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref MCEtriggered, "MCEtriggered");
        Scribe_Values.Look(ref nicheEventTriggered, "nicheEventTriggered", false);
        Scribe_Values.Look(ref charterEventTriggered, "charterEventTriggered", false);
    }

    public override void MapComponentTick()
    {
        base.MapComponentTick();
        if (GenTicks.TicksGame % 42 != 0) // every ingame minute
        {
            return;
        }

        cachedHospital ??= map.GetComponent<HospitalMapComponent>();
        if (cachedHospital == null)
        {
            return;
        }

        int daysPassed = GenDate.DaysPassed;
        int mceInterval = Math.Max(1, HospitalMod.Settings.MassCasualtyIntervalDays);
        bool isMceDay = daysPassed % mceInterval == 0 && daysPassed > 0;
        if (!isMceDay)
        {
            MCEtriggered = false;
        }

        int nicheInterval = Math.Max(1, HospitalMod.Settings.NicheEventIntervalDays);
        bool isNicheDay = daysPassed % nicheInterval == 0 && daysPassed > 0;
        if (!isNicheDay)
        {
            nicheEventTriggered = false;
        }

        bool isCharterDay = daysPassed % 5 == 0 && daysPassed > 0;
        if (!isCharterDay)
        {
            charterEventTriggered = false;
        }

        // Skip bed scans and RNG rolls completely when the hospital is closed
        if (!cachedHospital.IsOpen())
        {
            return;
        }

        int freeSlots = cachedHospital.FreePatientSlots();
        if (freeSlots > 0)
        {
            // every ingame minute there is a chance of patients arriving
            float baseChance = (daysPassed % 2 == 0) ? 0.008f : 0.004f;
            if (HospitalMod.Settings.ChaosModeEnabled)
            {
                // Chaos Mode keeps beds packed and builds up the overbooking queue aggressively.
                baseChance = Mathf.Max(baseChance, 0.04f);
            }
            else if (HospitalMod.Settings.ScaleFrequencyWithFreeBeds)
            {
                baseChance *= Mathf.InverseLerp(0f, 20f, freeSlots); // the more free beds, the higher the chance of patients
            }
            baseChance *= HospitalMod.Settings.PatientArrivalFrequencyMultiplier;

            if (Rand.Chance(Mathf.Clamp01(baseChance)))
            {
                patientArrivesDef ??= DefDatabase<IncidentDef>.GetNamed("PatientArrives");
                IncidentParms parms = new IncidentParms { target = map };
                bool executed = patientArrivesDef.Worker.TryExecuteWorker(parms);
                if (HospitalMod.Settings.EnableDebugLogging)
                {
                    Log.Message($"[Hospital] Arrival roll succeeded (chance={baseChance:P2}, freeSlots={freeSlots}, chaos={HospitalMod.Settings.ChaosModeEnabled}, freq={HospitalMod.Settings.PatientArrivalFrequencyMultiplier:P0}, avg={HospitalMod.Settings.AveragePatientsPerArrival:0.0}) -> executed={executed}");
                }
            }
        }

        if (isMceDay && !MCEtriggered && cachedHospital.MassCasualties)
        {
            massCasualtyEventDef ??= DefDatabase<IncidentDef>.GetNamed("MassCasualtyEvent");
            IncidentParms parms = new IncidentParms { target = map };
            MCEtriggered = massCasualtyEventDef.Worker.TryExecuteWorker(parms);
        }

        if (isNicheDay && !nicheEventTriggered && HospitalMod.Settings.EnableNicheEvents)
        {
            nicheEventDef ??= DefDatabase<IncidentDef>.GetNamedSilentFail("Hospital_NicheEvent");
            if (nicheEventDef != null)
            {
                IncidentParms parms = new IncidentParms { target = map };
                nicheEventTriggered = nicheEventDef.Worker.TryExecuteWorker(parms);
            }
        }

        if (isCharterDay && !charterEventTriggered && HospitalCharterUtility.IsEnabled)
        {
            HospitalCharter charter = HospitalCharterUtility.GetActiveCharter(cachedHospital);
            if (charter == HospitalCharter.AlliedMedicalBase)
            {
                charterEventTriggered = HospitalCharterUtility.TrySendAlliedCarePackage(map, cachedHospital);
            }
            else if (charter == HospitalCharter.WarHospital && cachedHospital.ActivePatientCount() > 0 && Rand.Chance(0.55f))
            {
                charterEventTriggered = HospitalCharterUtility.TryTriggerAssassinationRaid(map, cachedHospital);
            }
            else
            {
                charterEventTriggered = true;
            }
        }
    }
}