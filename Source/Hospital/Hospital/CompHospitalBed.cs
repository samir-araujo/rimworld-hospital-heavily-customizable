using System.Collections.Generic;
using Hospital.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital;

public enum HospitalBedClass
{
    StandardWard = 0,
    PrivateRoom = 1,
    VipSuite = 2,
    RoyalSuite = 3
}

public enum HospitalWardType
{
    General = 0,
    IcuQuarantine = 1,
    PsychiatricRehab = 2
}

public class CompHospitalBed : ThingComp
{
    private bool hospitalInt;
    private bool surgeryInt;
    private bool garrisonInt;
    private bool emergencyOnlyInt;
    private HospitalBedClass bedClassInt = HospitalBedClass.StandardWard;
    private HospitalWardType wardTypeInt = HospitalWardType.General;

    public override void PostPostMake()
    {
        base.PostPostMake();
        hospitalInt = !parent.def.defName.Contains("Pod");
    }

    public bool Hospital
    {
        get => hospitalInt;
        set
        {
            if (value == hospitalInt) return;
            RemoveAllOwners();
            hospitalInt = value;
            if (value) garrisonInt = false;
            if (!value) emergencyOnlyInt = false;
            parent.Notify_ColorChanged();
        }
    }

    public bool Surgery
    {
        get => surgeryInt;
        set
        {
            if (value == surgeryInt) return;
            if (value)
            {
                hospitalInt = true; // surgery means hospital as well
                garrisonInt = false;
            }
            surgeryInt = value;
            parent.Notify_ColorChanged();
        }
    }

    public bool Garrison
    {
        get => garrisonInt;
        set
        {
            if (value == garrisonInt) return;
            garrisonInt = value;
            if (value)
            {
                hospitalInt = false;
                surgeryInt = false;
                emergencyOnlyInt = false;
            }
            parent.Notify_ColorChanged();
        }
    }

    public bool EmergencyOnly
    {
        get => emergencyOnlyInt;
        set
        {
            if (value == emergencyOnlyInt) return;
            if (value)
            {
                hospitalInt = true;
                garrisonInt = false;
            }
            emergencyOnlyInt = value;
            parent.Notify_ColorChanged();
            parent.Map?.GetComponent<HospitalMapComponent>()?.RoomOverlay?.MarkDirty();
        }
    }

    public HospitalBedClass BedClass
    {
        get => bedClassInt;
        set
        {
            if (value == bedClassInt) return;
            bedClassInt = value;
            parent.Notify_ColorChanged();
        }
    }

    public HospitalWardType WardType
    {
        get => wardTypeInt;
        set
        {
            if (value == wardTypeInt) return;
            wardTypeInt = value;
            parent.Notify_ColorChanged();
        }
    }

    private void RemoveAllOwners(bool destroyed = false)
    {
        for (int num = ((Building_Bed)parent).OwnersForReading.Count - 1; num >= 0; num--)
        {
            Pawn pawn = ((Building_Bed)parent).OwnersForReading[num];
            if ((!hospitalInt && pawn.IsPatient(out _)) || (hospitalInt && !pawn.IsPatient(out _)))
            {
                // pawns in the wrong bed should look for another one...
                pawn.ownership.UnclaimBed();
                string key = "MessageBedLostAssignment";
                if (destroyed)
                {
                    key = "MessageBedDestroyed";
                }
                Messages.Message(key.Translate(parent.def, pawn), new LookTargets(parent, pawn),
                    MessageTypeDefOf.CautionInput, historical: false);
            }
        }
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref hospitalInt, "hospitalInt", true);
        Scribe_Values.Look(ref surgeryInt, "surgeryInt");
        Scribe_Values.Look(ref garrisonInt, "garrisonInt", false);
        Scribe_Values.Look(ref emergencyOnlyInt, "emergencyOnlyInt", false);
        Scribe_Values.Look(ref bedClassInt, "bedClassInt", HospitalBedClass.StandardWard);
        Scribe_Values.Look(ref wardTypeInt, "wardTypeInt", HospitalWardType.General);
    }

    public override string CompInspectStringExtra()
    {
        if (Garrison && AlliedDefenseUtility.IsEnabled)
        {
            return "HospitalBedGarrisonInspect".Translate();
        }
        if (EmergencyOnly && Hospital && !HospitalMod.Settings.EnableRoomTiersAndWards)
        {
            return "HospitalBedEmergencyInspect".Translate();
        }
        if (!HospitalMod.Settings.EnableRoomTiersAndWards || !Hospital) return null;
        if (!(parent is Building_Bed { Medical: true, ForPrisoners: false } bed)) return null;

        RoomEvaluation eval = RoomTierUtility.EvaluateBedRoom(bed, BedClass);
        string privacyText = eval.HasRoom
            ? (eval.IsPrivate ? "HospitalRoomPrivacyPrivate".Translate().ToString() : "HospitalRoomPrivacyShared".Translate(eval.BedCount).ToString())
            : "HospitalRoomPrivacyOutdoors".Translate().ToString();

        string summary = "HospitalBedInspectSummary".Translate(
            RoomTierUtility.GetBedClassLabel(BedClass),
            RoomTierUtility.GetWardTypeLabel(WardType),
            RoomTierUtility.GetRoomTierLabel(eval.Tier),
            privacyText);

        if (EmergencyOnly)
        {
            summary += " [" + "HospitalBedEmergencyTag".Translate() + "]";
        }

        string checklist = RoomTierUtility.BuildChecklistSummary(eval, BedClass);
        if (!string.IsNullOrEmpty(checklist))
        {
            summary += "\n" + checklist;
        }
        return summary;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent is Building_Bed { Medical: true, ForPrisoners: false, def.building.bed_humanlike: true })
        {
            Command_Toggle commandToggle2 = new Command_Toggle();
            commandToggle2.defaultLabel = "CommandBedSetAsHospitalLabel".Translate();
            commandToggle2.defaultDesc = "CommandBedSetAsHospitalDesc".Translate();
            commandToggle2.icon = ContentFinder<Texture2D>.Get("UI/Commands/AsHospital");
            commandToggle2.isActive = () => Hospital;
            commandToggle2.toggleAction = delegate
            {
                Hospital = !Hospital;
            };
            commandToggle2.hotKey = KeyBindingDefOf.Misc4;
            yield return commandToggle2;

            if (!parent.def.defName.Contains("Pod")) // medpods no surgery
            {
                Command_Toggle commandToggle3 = new Command_Toggle();
                commandToggle3.defaultLabel = "CommandBedSetAsSurgeryLabel".Translate();
                commandToggle3.defaultDesc = "CommandBedSetAsSurgeryDesc".Translate();
                commandToggle3.icon = ContentFinder<Texture2D>.Get("UI/Commands/AsSurgery");
                commandToggle3.isActive = () => Surgery;
                commandToggle3.toggleAction = delegate { Surgery = !Surgery; };
                commandToggle3.hotKey = KeyBindingDefOf.Misc5;
                yield return commandToggle3;
            }

            if (Hospital)
            {
                Command_Toggle emergencyToggle = new Command_Toggle
                {
                    defaultLabel = "CommandBedSetAsEmergencyLabel".Translate(),
                    defaultDesc = "CommandBedSetAsEmergencyDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Hospital/Alert_RoomWarning", false) ?? ContentFinder<Texture2D>.Get("UI/Commands/AsHospital"),
                    isActive = () => EmergencyOnly,
                    toggleAction = delegate { EmergencyOnly = !EmergencyOnly; }
                };
                yield return emergencyToggle;
            }

            if (Hospital && HospitalMod.Settings.EnableRoomTiersAndWards)
            {
                Command_Action classCycle = new Command_Action
                {
                    defaultLabel = "CommandBedClassLabel".Translate(RoomTierUtility.GetBedClassLabel(BedClass)),
                    defaultDesc = "CommandBedClassDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/AsHospital"),
                    action = delegate
                    {
                        int count = HospitalRoyaltyUtility.IsEnabled ? 4 : 3;
                        BedClass = (HospitalBedClass)(((int)BedClass + 1) % count);
                        parent.Map?.GetComponent<HospitalMapComponent>()?.RoomOverlay?.MarkDirty();
                    }
                };
                yield return classCycle;

                Command_Action wardCycle = new Command_Action
                {
                    defaultLabel = "CommandBedWardLabel".Translate(RoomTierUtility.GetWardTypeLabel(WardType)),
                    defaultDesc = "CommandBedWardDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/AsSurgery"),
                    action = delegate
                    {
                        HospitalWardType nextWard = (HospitalWardType)(((int)WardType + 1) % 3);
                        Room room = parent.GetRoom();
                        if (room != null && !room.PsychologicallyOutdoors)
                        {
                            foreach (Building_Bed otherBed in room.ContainedBeds)
                            {
                                if (otherBed == null || !otherBed.Medical || otherBed.ForPrisoners) continue;
                                CompHospitalBed otherComp = otherBed.TryGetComp<CompHospitalBed>();
                                if (otherComp != null && otherComp.Hospital)
                                {
                                    otherComp.WardType = nextWard;
                                }
                            }
                        }
                        else
                        {
                            WardType = nextWard;
                        }
                        parent.Map?.GetComponent<HospitalMapComponent>()?.RoomOverlay?.MarkDirty();
                    }
                };
                yield return wardCycle;
            }
        }

        if (parent is Building_Bed { ForPrisoners: false, def.building.bed_humanlike: true } bed2
            && bed2.forOwnerType != BedOwnerType.Slave
            && !parent.def.defName.Contains("Pod")
            && AlliedDefenseUtility.IsEnabled)
        {
            Command_Toggle garrisonToggle = new Command_Toggle
            {
                defaultLabel = "CommandBedSetAsGarrisonLabel".Translate(),
                defaultDesc = "CommandBedSetAsGarrisonDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/AsHospital"),
                isActive = () => Garrison,
                toggleAction = delegate { Garrison = !Garrison; }
            };
            yield return garrisonToggle;
        }
    }
}

public class CompProperties_HospitalBed : CompProperties
{
    public CompProperties_HospitalBed()
    {
        compClass = typeof(CompHospitalBed);
    }
}
