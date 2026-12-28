using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.MainTab
{
    /// <summary>
    /// Custom newspaper-styled UI window for the Frontier Medical Gazette.
    /// Features warm newsprint parchment, double masthead borders, 2-column layout,
    /// patient testimonial, period metrics, issue archive navigation, and Corporate PR button.
    /// </summary>
    public class Dialog_HospitalGazette : Window
    {
        private readonly HospitalMapComponent hospital;
        private int selectedIndex;

        private static readonly Color PaperColor = new Color(0.91f, 0.87f, 0.77f, 1f);
        private static readonly Color PaperInsetColor = new Color(0.85f, 0.80f, 0.69f, 1f);
        private static readonly Color InkColor = new Color(0.14f, 0.12f, 0.10f, 1f);
        private static readonly Color MutedInkColor = new Color(0.35f, 0.31f, 0.26f, 1f);
        private static readonly Color AccentRed = new Color(0.68f, 0.16f, 0.16f, 1f);
        private static readonly Color AccentGreen = new Color(0.14f, 0.45f, 0.22f, 1f);

        public override Vector2 InitialSize => new Vector2(760f, 560f);

        public Dialog_HospitalGazette(HospitalMapComponent hospital, int issueIndex = -1)
        {
            this.hospital = hospital;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            int count = hospital?.Gazette?.Issues?.Count ?? 0;
            selectedIndex = issueIndex >= 0 && issueIndex < count ? issueIndex : Mathf.Max(0, count - 1);
        }

        public override void DoWindowContents(Rect inRect)
        {
            // Newsprint paper background
            Widgets.DrawBoxSolid(inRect, PaperColor);
            GUI.color = InkColor;
            Widgets.DrawBox(inRect, 2);
            Widgets.DrawBox(inRect.ContractedBy(5f), 1);

            Rect inner = inRect.ContractedBy(16f);
            HospitalGazette gazette = hospital?.Gazette;

            // Masthead
            Rect mastRect = new Rect(inner.x, inner.y, inner.width, 46f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = InkColor;
            Widgets.Label(mastRect, "HospitalGazette_Masthead".Translate());
            Text.Anchor = TextAnchor.UpperLeft;

            // Double rule line under masthead
            GUI.color = InkColor;
            Widgets.DrawLineHorizontal(inner.x, mastRect.yMax + 2f, inner.width);
            Widgets.DrawLineHorizontal(inner.x, mastRect.yMax + 5f, inner.width);

            if (gazette == null || gazette.Issues == null || gazette.Issues.Count == 0)
            {
                Text.Font = GameFont.Small;
                GUI.color = MutedInkColor;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(new Rect(inner.x, mastRect.yMax + 40f, inner.width, 80f), "HospitalGazette_NoIssuesYet".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                return;
            }

            selectedIndex = Mathf.Clamp(selectedIndex, 0, gazette.Issues.Count - 1);
            GazetteIssue issue = gazette.Issues[selectedIndex];

            // Edition bar
            Rect metaRect = new Rect(inner.x, mastRect.yMax + 10f, inner.width, 22f);
            Text.Font = GameFont.Tiny;
            GUI.color = MutedInkColor;
            Widgets.Label(new Rect(metaRect.x, metaRect.y, metaRect.width * 0.5f, 22f),
                "HospitalGazette_IssueNumber".Translate(issue.IssueNumber, gazette.Issues.Count));
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(new Rect(metaRect.x + metaRect.width * 0.5f, metaRect.y, metaRect.width * 0.5f, 22f),
                issue.DateLabel ?? "");
            Text.Anchor = TextAnchor.UpperLeft;

            // Cover Headline
            Rect headRect = new Rect(inner.x, metaRect.yMax + 6f, inner.width, 36f);
            Text.Font = GameFont.Medium;
            GUI.color = issue.EffectKind == GazetteEffectKind.Scandal ? AccentRed : InkColor;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(headRect, issue.Headline ?? "");
            Text.Anchor = TextAnchor.UpperLeft;

            // Subheadline
            Rect subRect = new Rect(inner.x, headRect.yMax, inner.width, 24f);
            Text.Font = GameFont.Small;
            GUI.color = MutedInkColor;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(subRect, issue.Subheadline ?? "");
            Text.Anchor = TextAnchor.UpperLeft;

            GUI.color = InkColor;
            Widgets.DrawLineHorizontal(inner.x, subRect.yMax + 4f, inner.width);

            // 2-Column Newspaper Body
            float colTop = subRect.yMax + 14f;
            float colHeight = inner.yMax - colTop - 48f;
            float leftW = inner.width * 0.58f;
            float rightW = inner.width - leftW - 18f;

            // Left Column: Main Article + Patient Testimonial Box
            Rect leftCol = new Rect(inner.x, colTop, leftW, colHeight);
            Text.Font = GameFont.Small;
            GUI.color = InkColor;
            Widgets.Label(new Rect(leftCol.x, leftCol.y, leftCol.width, colHeight * 0.56f), issue.BodyText ?? "");

            Rect quoteBox = new Rect(leftCol.x, leftCol.y + colHeight * 0.58f, leftCol.width, colHeight * 0.40f);
            Widgets.DrawBoxSolid(quoteBox, PaperInsetColor);
            GUI.color = MutedInkColor;
            Widgets.DrawBox(quoteBox, 1);
            Rect qInner = quoteBox.ContractedBy(10f);
            Text.Font = GameFont.Small;
            GUI.color = InkColor;
            Widgets.Label(new Rect(qInner.x, qInner.y, qInner.width, qInner.height - 22f), "\"" + (issue.TestimonialQuote ?? "") + "\"");
            Text.Font = GameFont.Tiny;
            GUI.color = MutedInkColor;
            Text.Anchor = TextAnchor.LowerRight;
            Widgets.Label(qInner, "— " + (issue.TestimonialAuthor ?? ""));
            Text.Anchor = TextAnchor.UpperLeft;

            // Vertical divider
            GUI.color = MutedInkColor;
            Widgets.DrawLineVertical(leftCol.xMax + 9f, colTop, colHeight);

            // Right Column: Numbers of the Period + Active Press Effect + Corporate PR
            Rect rightCol = new Rect(leftCol.xMax + 18f, colTop, rightW, colHeight);
            Widgets.DrawBoxSolid(rightCol, PaperInsetColor);
            GUI.color = InkColor;
            Widgets.DrawBox(rightCol, 1);
            Rect rIn = rightCol.ContractedBy(10f);
            float ry = rIn.y;

            Text.Font = GameFont.Small;
            GUI.color = InkColor;
            Widgets.Label(new Rect(rIn.x, ry, rIn.width, 24f), "HospitalGazette_PeriodNumbers".Translate());
            ry += 26f;
            GUI.color = MutedInkColor;
            Widgets.DrawLineHorizontal(rIn.x, ry, rIn.width);
            ry += 8f;

            Text.Font = GameFont.Small;
            GUI.color = InkColor;
            Widgets.Label(new Rect(rIn.x, ry, rIn.width, 22f), "HospitalGazette_StatCured".Translate(issue.PatientsCured));
            ry += 22f;
            Widgets.Label(new Rect(rIn.x, ry, rIn.width, 22f), "HospitalGazette_StatDied".Translate(issue.PatientsDied));
            ry += 22f;
            Widgets.Label(new Rect(rIn.x, ry, rIn.width, 22f), "HospitalGazette_StatSurgeries".Translate(issue.SurgeriesCompleted));
            ry += 22f;
            if (issue.InspectionScore >= 0)
            {
                Widgets.Label(new Rect(rIn.x, ry, rIn.width, 22f), "HospitalGazette_StatInspection".Translate(issue.InspectionScore));
                ry += 22f;
            }

            ry += 10f;
            GUI.color = MutedInkColor;
            Widgets.DrawLineHorizontal(rIn.x, ry, rIn.width);
            ry += 10f;

            // Active Press Effect
            if (gazette.HasActiveExcellence)
            {
                GUI.color = AccentGreen;
                Widgets.Label(new Rect(rIn.x, ry, rIn.width, 48f),
                    "HospitalGazette_EffectExcellenceActive".Translate(gazette.DaysRemainingOnEffect.ToString("0.0")));
            }
            else if (gazette.HasActiveScandal)
            {
                GUI.color = AccentRed;
                Widgets.Label(new Rect(rIn.x, ry, rIn.width, 48f),
                    "HospitalGazette_EffectScandalActive".Translate(gazette.DaysRemainingOnEffect.ToString("0.0")));
            }
            else
            {
                GUI.color = MutedInkColor;
                Widgets.Label(new Rect(rIn.x, ry, rIn.width, 40f), "HospitalGazette_EffectNone".Translate());
            }

            // Corporate PR Button (if Corporate alignment >= Level 1)
            GUI.color = Color.white;
            if (hospital.Reputation != null && hospital.Reputation.GetAlignmentLevel(HospitalAlignment.Corporate) >= 1)
            {
                Rect prBtn = new Rect(rIn.x, rIn.yMax - 34f, rIn.width, 32f);
                if (Widgets.ButtonText(prBtn, "HospitalGazette_PrButton".Translate(HospitalGazette.PrCampaignCostSilver)))
                {
                    if (gazette.TryRunPrCampaign(hospital.map, hospital))
                    {
                        selectedIndex = gazette.Issues.Count - 1;
                    }
                }
            }

            // Footer Navigation Bar
            GUI.color = Color.white;
            float footY = inner.yMax - 34f;
            if (Widgets.ButtonText(new Rect(inner.x, footY, 130f, 30f), "HospitalGazette_PrevIssue".Translate()) && selectedIndex > 0)
            {
                selectedIndex--;
            }
            if (Widgets.ButtonText(new Rect(inner.x + 140f, footY, 130f, 30f), "HospitalGazette_NextIssue".Translate()) && selectedIndex < gazette.Issues.Count - 1)
            {
                selectedIndex++;
            }
            if (Widgets.ButtonText(new Rect(inner.xMax - 110f, footY, 110f, 30f), "Close".Translate()))
            {
                Close();
            }
        }
    }
}
