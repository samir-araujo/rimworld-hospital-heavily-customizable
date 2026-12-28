using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.MainTab
{
    /// <summary>
    /// Black-Market Orbital Slave Ship dialog accessible via Comms Console for Clandestine hospitals.
    /// Lists conditioned patients (and restrained patients with unpaid debt) so the player can choose whom to sell.
    /// </summary>
    public class Dialog_OrbitalSlaveShip : Window
    {
        private readonly Map map;
        private readonly HospitalMapComponent hospital;
        private Vector2 scrollPos = Vector2.zero;

        public override Vector2 InitialSize => new Vector2(640f, 440f);

        public Dialog_OrbitalSlaveShip(Map map, HospitalMapComponent hospital)
        {
            this.map = map;
            this.hospital = hospital;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.92f, 0.42f, 0.56f);
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f), "HospitalSlaveShipTitle".Translate());
            GUI.color = Color.white;

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(inRect.x, inRect.y + 34f, inRect.width, 44f), "HospitalSlaveShipDesc".Translate());

            List<KeyValuePair<Pawn, PatientData>> candidates = new List<KeyValuePair<Pawn, PatientData>>();
            if (hospital?.Patients != null)
            {
                foreach (var pair in hospital.Patients)
                {
                    Pawn p = pair.Key;
                    PatientData d = pair.Value;
                    if (p == null || d == null || d.Dismissed || p.Dead || !p.Spawned) continue;
                    if (d.IsConditioned || d.ConditioningProgress >= 0.5f)
                    {
                        candidates.Add(pair);
                    }
                }
            }

            Rect listRect = new Rect(inRect.x, inRect.y + 86f, inRect.width, inRect.height - 132f);
            Widgets.DrawMenuSection(listRect);
            Rect inner = listRect.ContractedBy(8f);

            if (candidates.Count == 0)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.gray;
                Widgets.Label(inner, "HospitalSlaveShipNoCandidates".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
            else
            {
                float rowH = 54f;
                Rect viewRect = new Rect(0f, 0f, inner.width - 16f, candidates.Count * rowH);
                Widgets.BeginScrollView(inner, ref scrollPos, viewRect);
                float y = 0f;
                for (int i = 0; i < candidates.Count; i++)
                {
                    Pawn p = candidates[i].Key;
                    PatientData d = candidates[i].Value;
                    Rect row = new Rect(0f, y, viewRect.width, rowH - 4f);
                    if (i % 2 == 1) Widgets.DrawLightHighlight(row);

                    int price = HospitalAlignmentExclusives.CalculateBlackMarketSlavePrice(p, d);
                    string status = d.IsConditioned
                        ? "HospitalSlaveShipConditionedReady".Translate().ToString()
                        : "HospitalSlaveShipConditioningPct".Translate(Mathf.RoundToInt(d.ConditioningProgress * 100f)).ToString();

                    Widgets.Label(new Rect(row.x + 8f, row.y + 4f, row.width - 170f, 22f),
                        $"{p.LabelShortCap} ({p.Faction?.Name ?? "-"}) — {status}");
                    GUI.color = Color.gray;
                    Widgets.Label(new Rect(row.x + 8f, row.y + 26f, row.width - 170f, 20f),
                        "HospitalSlaveShipOfferLine".Translate(price, Mathf.RoundToInt(d.Bill + d.SurgeryBill)));
                    GUI.color = Color.white;

                    Rect sellBtn = new Rect(row.xMax - 150f, row.y + 10f, 142f, 30f);
                    if (d.IsConditioned)
                    {
                        if (Widgets.ButtonText(sellBtn, "HospitalSlaveShipSellButton".Translate(price)))
                        {
                            HospitalAlignmentExclusives.SellConditionedPatientToSlaveShip(p, map, hospital);
                            break;
                        }
                    }
                    else
                    {
                        GUI.color = Color.gray;
                        Widgets.ButtonText(sellBtn, "HospitalSlaveShipNotReadyButton".Translate(), active: false);
                        GUI.color = Color.white;
                    }

                    y += rowH;
                }
                Widgets.EndScrollView();
            }

            if (Widgets.ButtonText(new Rect(inRect.xMax - 110f, inRect.yMax - 34f, 110f, 30f), "Close".Translate()))
            {
                Close();
            }
        }
    }
}
