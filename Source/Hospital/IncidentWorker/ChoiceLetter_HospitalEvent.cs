using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Hospital
{
    /// <summary>
    /// Interactive choice letter used by Hospital niche events (Gatekeeper Queue,
    /// Charity Request, Fugitive Patient, Cross-Faction Battle, Medicine Shortage, etc.).
    /// </summary>
    public class ChoiceLetter_HospitalEvent : ChoiceLetter
    {
        public HospitalNicheEventKind EventKind;
        public Map TargetMap;
        public Faction PrimaryFaction;
        public Faction SecondaryFaction;
        public bool Resolved;

        public override bool CanShowInLetterStack => !Resolved;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly || Resolved)
                {
                    yield return Option_Close;
                    yield break;
                }

                switch (EventKind)
                {
                    case HospitalNicheEventKind.GatekeeperQueue:
                        yield return MakeOption("HospitalChoiceAcceptAll".Translate(), () =>
                            HospitalNicheEvents.ResolveGatekeeperQueue(TargetMap, PrimaryFaction, acceptCount: 5, altruistic: true));
                        yield return MakeOption("HospitalChoiceTriageCritical".Translate(), () =>
                            HospitalNicheEvents.ResolveGatekeeperQueue(TargetMap, PrimaryFaction, acceptCount: 2, altruistic: false));
                        yield return MakeOption("HospitalChoiceDecline".Translate(), () =>
                            HospitalNicheEvents.ResolveDecline(TargetMap, xpPenalty: 5, corporateGain: 5f));
                        break;

                    case HospitalNicheEventKind.CharityRequest:
                        yield return MakeOption("HospitalChoiceAcceptCharity".Translate(), () =>
                            HospitalNicheEvents.ResolveCharityRequest(TargetMap, PrimaryFaction));
                        yield return MakeOption("HospitalChoiceDecline".Translate(), () =>
                            HospitalNicheEvents.ResolveDecline(TargetMap, xpPenalty: 2, corporateGain: 6f));
                        break;

                    case HospitalNicheEventKind.FugitivePatient:
                        yield return MakeOption("HospitalChoiceShelterFugitive".Translate(), () =>
                            HospitalNicheEvents.ResolveFugitivePatient(TargetMap, PrimaryFaction, SecondaryFaction));
                        yield return MakeOption("HospitalChoiceTurnAway".Translate(), () =>
                            HospitalNicheEvents.ResolveDecline(TargetMap, xpPenalty: 0, corporateGain: 2f));
                        break;

                    case HospitalNicheEventKind.CrossFactionBattle:
                        yield return MakeOption("HospitalChoiceTreatBothSides".Translate(), () =>
                            HospitalNicheEvents.ResolveCrossFactionBattle(TargetMap, PrimaryFaction, SecondaryFaction, bothSides: true));
                        yield return MakeOption("HospitalChoiceTreatPrimaryOnly".Translate(PrimaryFaction?.Name ?? "Allies"), () =>
                            HospitalNicheEvents.ResolveCrossFactionBattle(TargetMap, PrimaryFaction, SecondaryFaction, bothSides: false));
                        yield return MakeOption("HospitalChoiceDecline".Translate(), () =>
                            HospitalNicheEvents.ResolveDecline(TargetMap, xpPenalty: 4, corporateGain: 0f));
                        break;

                    case HospitalNicheEventKind.MedicineShortageAppeal:
                        bool hasMeds = HospitalNicheEvents.CountColonyMedicine(TargetMap) >= 10;
                        DiaOption donateOpt = MakeOption("HospitalChoiceDonateMedicine".Translate(10), () =>
                            HospitalNicheEvents.ResolveMedicineDonation(TargetMap, PrimaryFaction, 10));
                        if (!hasMeds)
                        {
                            donateOpt.Disable("HospitalChoiceNotEnoughMedicine".Translate(10));
                        }
                        yield return donateOpt;
                        yield return MakeOption("HospitalChoiceAcceptSickInstead".Translate(), () =>
                            HospitalNicheEvents.ResolveGatekeeperQueue(TargetMap, PrimaryFaction, acceptCount: 3, altruistic: true, asDisease: true));
                        yield return MakeOption("HospitalChoiceDecline".Translate(), () =>
                            HospitalNicheEvents.ResolveDecline(TargetMap, xpPenalty: 3, corporateGain: 4f));
                        break;

                    case HospitalNicheEventKind.ExperimentalSurgery:
                        yield return MakeOption("HospitalChoiceAcceptExperimental".Translate(), () =>
                            HospitalNicheEvents.ResolveExperimentalSurgery(TargetMap, PrimaryFaction));
                        yield return MakeOption("HospitalChoiceDecline".Translate(), () =>
                            HospitalNicheEvents.ResolveDecline(TargetMap, xpPenalty: 0, corporateGain: 0f));
                        break;

                    default:
                        yield return Option_Close;
                        break;
                }
            }
        }

        private DiaOption MakeOption(string label, System.Action action)
        {
            return new DiaOption(label)
            {
                action = delegate
                {
                    if (Resolved) return;
                    Resolved = true;
                    action?.Invoke();
                    Find.LetterStack.RemoveLetter(this);
                },
                resolveTree = true
            };
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref EventKind, "eventKind", HospitalNicheEventKind.DistantRescue);
            Scribe_References.Look(ref TargetMap, "targetMap");
            Scribe_References.Look(ref PrimaryFaction, "primaryFaction");
            Scribe_References.Look(ref SecondaryFaction, "secondaryFaction");
            Scribe_Values.Look(ref Resolved, "resolved", false);
        }
    }
}
