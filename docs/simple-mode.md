# Simple Mode, Economy & Chaos Mode

<div class="module-tags">
  <span class="module-tags-label">Modules:</span>
  <ModuleTag id="simple" />
  <ModuleTag id="chaos" />
</div>

<div class="quick-box">
<strong>In 15 seconds:</strong><br>
• <strong>What it does:</strong> Full control over patient arrival frequency, group size, billing multipliers, thank-you gifts, and Chaos Mode.<br>
• <strong>How to configure:</strong> <code>Options → Mod Settings → Hospital (Heavily Customizable)</code> (every slider supports <code>[-]</code>/<code>[+]</code> fine steps — <code>Shift</code> ×10, <code>Ctrl</code> micro-step — or typing any exact number directly).<br>
• <strong>Quick tip:</strong> Want patients even with just 2–3 beds? Turn OFF <code>Scale arrival frequency with free beds</code>.
</div>

## Patient Arrivals

| Setting | Range (Default) | What It Controls |
| :--- | :--- | :--- |
| **Require permission before joining colony (global)** | `ON` / `OFF` (`ON`) | Globally intercepts any automatic colony join (patients, garrison guards, rescued pawns, allies, or mods — excluding prisoner/slave recruitment and Dev Mode) and opens an interactive `Accept / Decline` choice letter so nobody joins without asking. |
| **Prevent incapacitated arrivals** | `ON` / `OFF` (`ON`) | Prevents patients from spawning already downed at the map edge. |
| **Patient arrival frequency** | `10% – 2000%` (`100%`) | Global multiplier for how often patient arrival events trigger. |
| **Average patients per arrival** | `1.0 – 10.0` (`1.0`) | Gaussian average per wave (capped by free capacity). Each patient gets their own Lord and leaves independently once cured. |
| **Scale frequency with free beds** | `ON` / `OFF` (`ON`) | Classic `freeBeds / 20` scaling. Disable to run at full arrival speed whenever at least 1 slot is free. |
| **Allow hidden neutral factions** | `ON` / `OFF` (`OFF`) | Lets hidden neutral humanlike factions (refugees, ancients, etc.) send patients even if all major factions are hostile. |
| **Mass casualty event interval** | `1 – 30 days` (`7`) | Check interval when Mass Casualty Events are enabled in Hospital Policies. |
| **Only accept executable surgeries** | `ON` / `OFF` (`ON`) | Validates that required organs, implants, and supplies are currently available and unforbidden on the map (subtracting ingredients already committed to other pending patients) before admitting a surgery patient. |
| **Max wait for missing surgery ingredients** | `0 – 240 h` (`48 h`) | Maximum in-game time a surgery patient waits when required organs/ingredients are missing before giving up, cancelling the pending surgery bill, and leaving the map normally (`0` = disabled). |

---

## Economy & Billing

Every treatment, meal, and surgery is tracked per patient (`Bill` for standard care and `SurgeryBill` for operations) and paid in silver upon discharge (large payouts are automatically split into valid `500`-silver stacks).

| Setting | Range (Default) | Effect |
| :--- | :--- | :--- |
| **Global silver multiplier** | `0% – 5000%` (`100%`) | Multiplies the entire final bill. |
| **Surgery silver multiplier** | `0% – 5000%` (`100%`) | Extra multiplier on surgery bills. |
| **Standard care silver multiplier** | `0% – 5000%` (`100%`) | Extra multiplier on wound/disease tending and meals. |
| **Supply price markup** | `0% – 1000%` (`0%`) | Marks up medicine, meals, and surgery materials used on patients. |
| **Base consultation fee** | `0 – 10000` (`0`) | Flat silver fee added to every cured patient. |
| **Bed cost per day** | `0 – 10000` (`0`) | Daily stay charge proportional to time spent admitted. |
| **Thank-you gift chance** | `0% – 500%` (`0%`) | Chance for discharged patients to drop gifts (medicine, luxury meals, gold, jade, components, plasteel, neutroamine, fine textiles). Values above `100%` guarantee multiple gifts (e.g., `250%` = 2 guaranteed + `50%` chance for a 3rd). |

---

## Chaos Mode

<div class="module-tags">
  <span class="module-tags-label">Requires:</span>
  <ModuleTag id="chaos" />
</div>

Turn **Chaos Mode** on when you want a high-pressure emergency room where beds stay full and doctors are pushed to the limit.

| Setting | Range (Default) | Effect |
| :--- | :--- | :--- |
| **Overbooking capacity** | `0% – 1000%` (`50%`) | Lets extra patients arrive and queue in your Waiting Room beyond your total bed count. |
| **Chaos payment bonus** | `0% – 500%` (`50%`) | Bonus silver payout while Chaos Mode is active. |
| **Chaos goodwill gain bonus** | `0% – 500%` (`50%`) | Extra faction goodwill from happy discharged patients. |
| **Chaos goodwill loss penalty** | `0% – 500%` (`50%`) | Heavier goodwill penalty for deaths or failed surgeries. |
| **Chaos doctor exhaustion** | `0% – 500%` (`50%`) | Extra rest drain on doctors after every tend or surgery. |

---

## Difficulty Tuning

You can also fine-tune `Goodwill gain multiplier`, `Death goodwill penalty` (`10`), `Surgery fail goodwill penalty` (`1`), `Disease severity multiplier`, and `Wound severity multiplier` directly in Mod Settings.

<div class="search-keywords">
Keywords: silver, money, billing, economy, arrival rate, frequency, chaos mode, overbooking, doctor fatigue, gifts, join colony, hidden factions, consultation fee, bed cost
</div>
