using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Hospital
{
    /// <summary>
    /// Interactive choice letter shown whenever a rescued pawn (hospital patient, garrison guard,
    /// allied defender, or any other rescued pawn on the map) wants to join the player's colony.
    /// Replaces RimWorld's silent automatic rescue-join so nobody joins without asking.
    /// </summary>
    public class ChoiceLetter_RescueJoinOffer : ChoiceLetter
    {
        private static readonly HashSet<int> DeclinedPawnIds = new HashSet<int>();

        public Pawn Candidate;
        public Pawn Rescuer;
        public bool Resolved;

        public override bool CanShowInLetterStack
        {
            get
            {
                if (Resolved) return false;
                if (Candidate == null || Candidate.Dead || Candidate.Destroyed) return false;
                if (Candidate.Faction == Faction.OfPlayer) return false;
                return true;
            }
        }

        public static bool HasPendingOfferFor(Pawn pawn)
        {
            if (pawn == null || Find.LetterStack?.LettersListForReading == null) return false;
            List<Letter> letters = Find.LetterStack.LettersListForReading;
            for (int i = 0; i < letters.Count; i++)
            {
                if (letters[i] is ChoiceLetter_RescueJoinOffer offer && !offer.Resolved && offer.Candidate == pawn)
                {
                    return true;
                }
            }
            return false;
        }

        public static void SendOffer(Pawn candidate, Pawn rescuer)
        {
            if (candidate == null || candidate.Destroyed || candidate.MapHeld == null || candidate.health == null || candidate.Dead || candidate.Faction == Faction.OfPlayer)
            {
                return;
            }
            if (DeclinedPawnIds.Contains(candidate.thingIDNumber) || HasPendingOfferFor(candidate))
            {
                return;
            }

            LetterDef def = DefDatabase<LetterDef>.GetNamedSilentFail("Hospital_RescueJoinOffer") ?? LetterDefOf.PositiveEvent;
            string shortLabel = candidate.Name != null ? candidate.LabelShortCap : (candidate.KindLabel ?? "Pawn");
            string fullLabel = candidate.Name != null ? candidate.NameFullColored.Resolve() : shortLabel;
            TaggedString title = "HospitalRescueJoinOfferTitle".Translate(shortLabel);
            TaggedString text = rescuer != null
                ? "HospitalRescueJoinOfferTextWithRescuer".Translate(fullLabel, rescuer.NameFullColored, candidate.Named("PAWN"))
                : "HospitalRescueJoinOfferText".Translate(fullLabel, candidate.Named("PAWN"));

            ChoiceLetter_RescueJoinOffer letter = LetterMaker.MakeLetter(title, text, def) as ChoiceLetter_RescueJoinOffer;
            if (letter == null)
            {
                return;
            }

            letter.Candidate = candidate;
            letter.Rescuer = rescuer;
            letter.lookTargets = new LookTargets(candidate);
            letter.StartTimeout(60000); // 1 in-game day to decide
            Find.LetterStack.ReceiveLetter(letter);
        }

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly || Resolved || Candidate == null || Candidate.Dead || Candidate.Destroyed || Candidate.Faction == Faction.OfPlayer)
                {
                    yield return Option_Close;
                    yield break;
                }

                yield return new DiaOption("HospitalRescueJoinAccept".Translate())
                {
                    action = AcceptCandidate,
                    resolveTree = true
                };

                yield return new DiaOption("HospitalRescueJoinDecline".Translate())
                {
                    action = DeclineCandidate,
                    resolveTree = true
                };

                yield return Option_JumpToLocationAndPostpone;
                yield return Option_Postpone;
            }
        }

        private void AcceptCandidate()
        {
            if (Resolved) return;
            Resolved = true;

            if (Candidate != null && !Candidate.Dead && !Candidate.Destroyed && Candidate.Faction != Faction.OfPlayer)
            {
                if (Candidate.mindState != null)
                {
                    Candidate.mindState.willJoinColonyIfRescuedInt = false;
                }

                Patches.PatientOutcome_Patches.AllowingApprovedJoinFor = Candidate;
                try
                {
                    Candidate.SetFaction(Faction.OfPlayer, Rescuer);
                }
                finally
                {
                    Patches.PatientOutcome_Patches.AllowingApprovedJoinFor = null;
                }

                Messages.Message(
                    "HospitalRescueJoinAccepted".Translate(Candidate.NameFullColored),
                    Candidate,
                    MessageTypeDefOf.PositiveEvent);
            }

            Find.LetterStack.RemoveLetter(this);
        }

        private void DeclineCandidate()
        {
            if (Resolved) return;
            Resolved = true;

            if (Candidate != null && !Candidate.Dead && !Candidate.Destroyed)
            {
                DeclinedPawnIds.Add(Candidate.thingIDNumber);
                if (Candidate.mindState != null)
                {
                    Candidate.mindState.willJoinColonyIfRescuedInt = false;
                }
                Messages.Message(
                    "HospitalRescueJoinDeclined".Translate(Candidate.NameFullColored),
                    Candidate,
                    MessageTypeDefOf.NeutralEvent,
                    historical: false);
            }

            Find.LetterStack.RemoveLetter(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref Candidate, "candidate");
            Scribe_References.Look(ref Rescuer, "rescuer");
            Scribe_Values.Look(ref Resolved, "resolved", false);
        }
    }
}
