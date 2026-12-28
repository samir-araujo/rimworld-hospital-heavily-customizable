using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital
{
    public enum GazetteEffectKind
    {
        None = 0,
        CoverOfExcellence = 1,
        Scandal = 2
    }

    public class GazetteIssue : IExposable
    {
        public int IssueNumber;
        public int PublishedTick;
        public string DateLabel;
        public string Headline;
        public string Subheadline;
        public string BodyText;
        public string TestimonialQuote;
        public string TestimonialAuthor;
        public int PatientsCured;
        public int PatientsDied;
        public int SurgeriesCompleted;
        public int InspectionScore;
        public GazetteEffectKind EffectKind;

        public void ExposeData()
        {
            Scribe_Values.Look(ref IssueNumber, "issueNumber", 1);
            Scribe_Values.Look(ref PublishedTick, "publishedTick", 0);
            Scribe_Values.Look(ref DateLabel, "dateLabel", "");
            Scribe_Values.Look(ref Headline, "headline", "");
            Scribe_Values.Look(ref Subheadline, "subheadline", "");
            Scribe_Values.Look(ref BodyText, "bodyText", "");
            Scribe_Values.Look(ref TestimonialQuote, "testimonialQuote", "");
            Scribe_Values.Look(ref TestimonialAuthor, "testimonialAuthor", "");
            Scribe_Values.Look(ref PatientsCured, "patientsCured", 0);
            Scribe_Values.Look(ref PatientsDied, "patientsDied", 0);
            Scribe_Values.Look(ref SurgeriesCompleted, "surgeriesCompleted", 0);
            Scribe_Values.Look(ref InspectionScore, "inspectionScore", -1);
            Scribe_Values.Look(ref EffectKind, "effectKind", GazetteEffectKind.None);
        }
    }

    public class HospitalGazette : IExposable
    {
        private const int MaxStoredIssues = 20;
        public const int EffectDurationTicks = 10 * 60000;
        public const int PrCampaignCostSilver = 350;

        public List<GazetteIssue> Issues = new List<GazetteIssue>();
        public int NextIssueTick = -1;
        public int PeriodCured;
        public int PeriodDied;
        public int PeriodSurgeries;
        public int LastInspectionScore = -1;
        public bool LastInspectionScandal;
        public string LastHappyPatientName = "";
        public GazetteEffectKind ActiveEffect = GazetteEffectKind.None;
        public int ActiveEffectExpiryTick;

        public static bool IsEnabled => HospitalMod.Settings.EnableMedicalGazette;

        public bool HasActiveExcellence => IsEnabled && ActiveEffect == GazetteEffectKind.CoverOfExcellence && Find.TickManager.TicksGame < ActiveEffectExpiryTick;
        public bool HasActiveScandal => IsEnabled && ActiveEffect == GazetteEffectKind.Scandal && Find.TickManager.TicksGame < ActiveEffectExpiryTick;

        public float VipAttractivenessModifier
        {
            get
            {
                if (HasActiveExcellence) return 0.18f;
                if (HasActiveScandal) return -0.20f;
                return 0f;
            }
        }

        public float DaysRemainingOnEffect
        {
            get
            {
                if (ActiveEffect == GazetteEffectKind.None) return 0f;
                int rem = ActiveEffectExpiryTick - Find.TickManager.TicksGame;
                return rem > 0 ? rem / 60000f : 0f;
            }
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref Issues, "issues", LookMode.Deep);
            Issues ??= new List<GazetteIssue>();
            Scribe_Values.Look(ref NextIssueTick, "nextIssueTick", -1);
            Scribe_Values.Look(ref PeriodCured, "periodCured", 0);
            Scribe_Values.Look(ref PeriodDied, "periodDied", 0);
            Scribe_Values.Look(ref PeriodSurgeries, "periodSurgeries", 0);
            Scribe_Values.Look(ref LastInspectionScore, "lastInspectionScore", -1);
            Scribe_Values.Look(ref LastInspectionScandal, "lastInspectionScandal", false);
            Scribe_Values.Look(ref LastHappyPatientName, "lastHappyPatientName", "");
            Scribe_Values.Look(ref ActiveEffect, "activeEffect", GazetteEffectKind.None);
            Scribe_Values.Look(ref ActiveEffectExpiryTick, "activeEffectExpiryTick", 0);
        }

        public void RecordPatientOutcome(Pawn pawn, bool cured, bool hadSurgery)
        {
            if (!IsEnabled) return;
            if (cured)
            {
                PeriodCured++;
                if (pawn != null && !string.IsNullOrEmpty(pawn.LabelShortCap))
                {
                    LastHappyPatientName = pawn.LabelShortCap;
                }
            }
            else
            {
                PeriodDied++;
            }
            if (hadSurgery) PeriodSurgeries++;
        }

        public void RecordInspectionOutcome(int score, bool scandal, string factionName)
        {
            if (!IsEnabled) return;
            LastInspectionScore = score;
            if (scandal)
            {
                LastInspectionScandal = true;
                ActiveEffect = GazetteEffectKind.Scandal;
                ActiveEffectExpiryTick = Find.TickManager.TicksGame + EffectDurationTicks;
            }
        }

        public void TickGazette(Map map, HospitalMapComponent hospital)
        {
            if (!IsEnabled || map == null || hospital == null) return;
            int now = Find.TickManager.TicksGame;

            if (ActiveEffect != GazetteEffectKind.None && now >= ActiveEffectExpiryTick)
            {
                ActiveEffect = GazetteEffectKind.None;
            }

            int intervalTicks = Mathf.Max(3, HospitalMod.Settings.GazetteIntervalDays) * 60000;
            if (NextIssueTick < 0)
            {
                NextIssueTick = now + intervalTicks;
                return;
            }

            if (now >= NextIssueTick)
            {
                NextIssueTick = now + intervalTicks;
                if (hospital.BedCount() > 0 || PeriodCured > 0 || PeriodDied > 0 || Issues.Count > 0)
                {
                    PublishIssue(map, hospital, openImmediately: false);
                }
            }
        }

        public GazetteIssue PublishIssue(Map map, HospitalMapComponent hospital, bool openImmediately = false, bool forceExcellence = false, bool forceScandal = false)
        {
            int now = Find.TickManager.TicksGame;
            int issueNum = Issues.Count > 0 ? Issues[Issues.Count - 1].IssueNumber + 1 : 1;
            string dateLabel = GenDate.DateFullStringAt(now, Find.WorldGrid.LongLatOf(map.Tile));
            string hospitalName = Faction.OfPlayer?.Name ?? "Hospital";

            GazetteEffectKind effect = GazetteEffectKind.None;
            if (forceScandal || LastInspectionScandal || (PeriodDied >= 2 && PeriodDied > PeriodCured))
            {
                effect = GazetteEffectKind.Scandal;
            }
            else if (forceExcellence || LastInspectionScore >= 80 || (PeriodCured >= 4 && PeriodDied == 0))
            {
                effect = GazetteEffectKind.CoverOfExcellence;
            }

            string headline;
            string subheadline;
            string body;
            string quote;

            if (effect == GazetteEffectKind.Scandal)
            {
                headline = "HospitalGazette_Headline_Scandal".Translate(hospitalName);
                subheadline = "HospitalGazette_Sub_Scandal".Translate();
                body = "HospitalGazette_Body_Scandal".Translate(hospitalName, PeriodCured, PeriodDied, PeriodSurgeries);
                quote = "HospitalGazette_Quote_Scandal".Translate();
                ActiveEffect = GazetteEffectKind.Scandal;
                ActiveEffectExpiryTick = now + EffectDurationTicks;
            }
            else if (effect == GazetteEffectKind.CoverOfExcellence)
            {
                headline = "HospitalGazette_Headline_Excellence".Translate(hospitalName);
                subheadline = "HospitalGazette_Sub_Excellence".Translate(hospital.Reputation != null ? HospitalReputation.GetTierLabel(hospital.Reputation.Tier) : "");
                body = "HospitalGazette_Body_Excellence".Translate(hospitalName, PeriodCured, PeriodSurgeries, hospital.CachedHospitalBeauty.ToString("0.0"));
                quote = "HospitalGazette_Quote_Excellence".Translate();
                ActiveEffect = GazetteEffectKind.CoverOfExcellence;
                ActiveEffectExpiryTick = now + EffectDurationTicks;
            }
            else
            {
                headline = "HospitalGazette_Headline_Neutral".Translate(hospitalName);
                subheadline = "HospitalGazette_Sub_Neutral".Translate();
                body = "HospitalGazette_Body_Neutral".Translate(hospitalName, PeriodCured, PeriodDied, PeriodSurgeries);
                quote = "HospitalGazette_Quote_Neutral".Translate();
            }

            string author = !string.IsNullOrEmpty(LastHappyPatientName)
                ? LastHappyPatientName
                : "HospitalGazette_AnonymousPatient".Translate().ToString();

            GazetteIssue issue = new GazetteIssue
            {
                IssueNumber = issueNum,
                PublishedTick = now,
                DateLabel = dateLabel,
                Headline = headline,
                Subheadline = subheadline,
                BodyText = body,
                TestimonialQuote = quote,
                TestimonialAuthor = author,
                PatientsCured = PeriodCured,
                PatientsDied = PeriodDied,
                SurgeriesCompleted = PeriodSurgeries,
                InspectionScore = LastInspectionScore,
                EffectKind = effect
            };

            Issues.Add(issue);
            if (Issues.Count > MaxStoredIssues)
            {
                Issues.RemoveAt(0);
            }

            // Reset period counters
            PeriodCured = 0;
            PeriodDied = 0;
            PeriodSurgeries = 0;
            LastInspectionScore = -1;
            LastInspectionScandal = false;

            if (openImmediately)
            {
                Find.WindowStack.Add(new MainTab.Dialog_HospitalGazette(hospital, Issues.Count - 1));
            }
            else
            {
                LetterDef gazLetterDef = DefDatabase<LetterDef>.GetNamedSilentFail("Hospital_GazetteLetter");
                ChoiceLetter_GazetteIssue letter = gazLetterDef != null
                    ? LetterMaker.MakeLetter(
                        "HospitalGazette_LetterTitle".Translate(issueNum),
                        "HospitalGazette_LetterText".Translate(headline, subheadline),
                        gazLetterDef) as ChoiceLetter_GazetteIssue
                    : null;

                if (letter != null)
                {
                    letter.TargetMap = map;
                    letter.IssueIndex = Issues.Count - 1;
                    Find.LetterStack.ReceiveLetter(letter);
                }
                else
                {
                    Find.LetterStack.ReceiveLetter(
                        "HospitalGazette_LetterTitle".Translate(issueNum),
                        "HospitalGazette_LetterText".Translate(headline, subheadline),
                        effect == GazetteEffectKind.Scandal ? LetterDefOf.NegativeEvent : LetterDefOf.PositiveEvent);
                }
            }

            return issue;
        }

        /// <summary>
        /// Corporate PR Office action: spend silver to clear a scandal or boost a Cover of Excellence.
        /// </summary>
        public bool TryRunPrCampaign(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null) return false;
            if (hospital.Reputation == null || hospital.Reputation.GetAlignmentLevel(HospitalAlignment.Corporate) < 1)
            {
                Messages.Message("HospitalGazette_PrRequiresCorporate".Translate(), MessageTypeDefOf.RejectInput, false);
                return false;
            }
            if (HospitalAcademy.CountMapSilver(map) < PrCampaignCostSilver)
            {
                Messages.Message("HospitalGazette_PrNotEnoughSilver".Translate(PrCampaignCostSilver), MessageTypeDefOf.RejectInput, false);
                return false;
            }

            HospitalAcademy.ConsumeMapSilver(map, PrCampaignCostSilver);
            hospital.Reputation.CorporateScore += 8f;
            ActiveEffect = GazetteEffectKind.CoverOfExcellence;
            ActiveEffectExpiryTick = Find.TickManager.TicksGame + EffectDurationTicks;
            PublishIssue(map, hospital, openImmediately: false, forceExcellence: true);
            Messages.Message("HospitalGazette_PrSuccess".Translate(PrCampaignCostSilver), MessageTypeDefOf.PositiveEvent);
            return true;
        }
    }
}
