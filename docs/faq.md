---
pageClass: faq-page
---

# FAQ & Troubleshooting

<div class="quick-box">
<strong>In 15 seconds:</strong><br>
• Quick answers to the most common questions about arrivals, beds, billing, rescues, saves, and Full Overhaul.<br>
• Still stuck? <a href="https://github.com/samir-araujo/rimworld-hospital-heavily-customizable/issues/new/choose">Open an Issue on GitHub</a> or post in the Steam Workshop Discussions.
</div>

## Arrivals & Beds

### Why are no patients arriving at my hospital?
Check these 5 things in order:
1. **Are your beds marked `For Hospital`?** A regular medical bed is not enough — click the bed and toggle `For Hospital`.
2. **Is the hospital open right now?** Open the `Patients` tab and check your `Opening Hours` and `Accepting Patients` toggles (wounds, diseases, surgeries).
3. **Do you have friendly or neutral factions?** If every regular faction is hostile, enable `Allow hidden neutral factions` in Mod Settings (lets refugees/ancients visit).
4. **Only 1–3 beds?** By default, arrival rate scales with `freeBeds / 20`. Uncheck `Scale arrival frequency with free beds` in Mod Settings for full arrival speed even with a tiny clinic.
5. **Still unsure?** Turn on `Enable debug logging` in Mod Settings and open the RimWorld debug log (`Ctrl + F12` or Dev Mode) — every skipped arrival prints the exact reason.

### Can I start a hospital with just 1 or 2 beds?
**Yes!** The hospital works from Day 1 with as little as **1 hospital bed**. Turning off `Scale arrival frequency with free beds` makes small early-game clinics feel lively right away.

### Why did a rescued pawn or patient join my colony without asking?
Make sure `Require permission before joining colony (global)` is checked in `Options → Mod Settings → Hospital (Heavily Customizable)` (it is `ON` by default). When enabled, any automatic join attempt (patients, garrison guards, rescued allies, vanilla rescues, or mods — excluding prisoner/slave recruitment and Dev Mode) opens an interactive **Accept / Decline** choice letter instead of silently adding the pawn.

### Why are patients leaving their beds to sit in the Waiting Room?
This was fixed! Patients resting in hospital beds stay in their beds, and patients waiting at a `HospitalWaitingSpot` automatically claim a hospital bed as soon as one becomes free. Make sure you are on the latest version of the mod.

### Why were cured patients staying inside during Volcanic Winter?
In older versions, `VolcanicWinter` was flagged as a map danger (alongside `ToxicFallout`, raids, and manhunters), which paused normal arrivals and prevented cured patients from leaving for weeks. This has been fixed: `VolcanicWinter` no longer blocks arrivals or discharges, and manually dismissed patients always leave the map immediately.

### How can I set an exact number on a settings slider (e.g., `200` instead of `190` / `210`)?
Every slider in `Options → Mod Settings → Hospital (Heavily Customizable)` (and in the Charity Program dialog) includes **`[-]` / `[+]`** step buttons (`Click` = standard step, `Shift + Click` = ×10 step, `Ctrl + Click` = 1-unit / `1%` fine step) plus a **direct numeric input box** where you can type any exact value.

---

## Full Overhaul & Saves

### Is it safe to add or toggle Full Overhaul mid-save?
**Yes.** All overhaul modules are opt-in and save-safe. You can enable a preset or toggle individual modules on/off anytime without corrupting your save.

### Can I use this alongside Adamas's original Hospital mod?
**No.** This mod is a complete fork and replacement for `Adamas.Hospital`. Disable the original mod before enabling `Hospital (Heavily Customizable)`.

### Do I need the Biotech DLC for Blood Transfusions or Maternity?
**No.** When Biotech is not installed:
- Blood Transfusions automatically use `Hospital_BloodBag` instead of `HemogenPack`.
- The Maternity & Fertility specialization automatically applies non-Biotech wellness/recovery bonuses.

---

## Economy & Billing

### My patients aren't paying enough silver — how do I make a hospital-only colony viable?
- Try the `Steady & Profitable` preset (Simple Mode) or `Cozy Medical Haven` (Full Overhaul).
- In Mod Settings, increase `Standard care silver multiplier`, add a `Base consultation fee`, set a `Bed cost per day`, or raise `Supply price markup`.

### What happens if Thank-you gift chance is over `100%`?
Values over `100%` guarantee multiple gifts! For example, `250%` gives **2 guaranteed gifts** plus a **`50%` chance for a 3rd**.

<div class="search-keywords">
Keywords: faq, help, troubleshooting, no patients arriving, patients not coming, beds, rescued patient joined, waiting room bug, mid-save, safe to add, biotech required, silver low, gifts over 100
</div>
