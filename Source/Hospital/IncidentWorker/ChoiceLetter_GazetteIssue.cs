using System.Collections.Generic;
using Hospital.MainTab;
using RimWorld;
using Verse;

namespace Hospital
{
    /// <summary>
    /// Non-pausing interactive notification letter for new Frontier Medical Gazette editions.
    /// Clicking the letter opens the custom 2-column newspaper dialog directly at that edition.
    /// </summary>
    public class ChoiceLetter_GazetteIssue : ChoiceLetter
    {
        public Map TargetMap;
        public int IssueIndex;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                yield return new DiaOption("HospitalGazette_ReadIssueBtn".Translate())
                {
                    action = () =>
                    {
                        HospitalMapComponent hospital = (TargetMap ?? Find.CurrentMap)?.GetComponent<HospitalMapComponent>();
                        if (hospital != null)
                        {
                            Find.WindowStack.Add(new Dialog_HospitalGazette(hospital, IssueIndex));
                        }
                        Find.LetterStack.RemoveLetter(this);
                    },
                    resolveTree = true
                };
                yield return Option_Close;
            }
        }

        public override void OpenLetter()
        {
            HospitalMapComponent hospital = (TargetMap ?? Find.CurrentMap)?.GetComponent<HospitalMapComponent>();
            if (hospital != null && hospital.Gazette != null && hospital.Gazette.Issues.Count > 0)
            {
                Find.WindowStack.Add(new Dialog_HospitalGazette(hospital, IssueIndex));
                Find.LetterStack.RemoveLetter(this);
                return;
            }
            base.OpenLetter();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref TargetMap, "targetMap");
            Scribe_Values.Look(ref IssueIndex, "issueIndex", 0);
        }
    }
}
