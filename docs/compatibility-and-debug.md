# Compatibility & Debug Tools

<div class="quick-box">
<strong>In 15 seconds:</strong><br>
• <strong>What it does:</strong> Lists built-in compatibility patches for popular mods and every Dev Mode debug action available for testing.<br>
• <strong>Need another mod supported?</strong> <a href="https://github.com/samir-araujo/rimworld-hospital-heavily-customizable/issues/new?template=mod-compatibility.yml">Open a Mod Compatibility Request</a> on GitHub.<br>
• <strong>Quick tip:</strong> Enable <code>Enable debug logging</code> in Mod Settings if patients aren't arriving — the RimWorld log will tell you the exact reason!
</div>

## Supported Versions & Core Dependencies

- **RimWorld:** `1.6` and `1.7`
- **Required:** **Harmony** (`brrainz.harmony`)
- **Incompatible with:** Original `Hospital` (`Adamas.Hospital`) — remove it when using this fork.

---

## Built-in Mod Compatibility Patches

| Mod | What the Built-in Patch Does |
| :--- | :--- |
| **Vanilla Trading Expanded (Bank)** | Opt-in direct banking integration with individual toggles for patient payments, faction contract payouts, Health Inspection grants, Medical Academy exchange tuition, and paying Academy workshops from bank balance. Configure in <code>Options → Mod Settings → Hospital → Vanilla Trading Expanded (Bank)</code> (including <code>Apply VTE bank transaction fees</code> and <code>Require powered Trading Terminal on map</code>) and pick a per-map bank in <code>Hospital Tab → Settings → VTE Bank</code> (<code>Automatic</code> prefers the paying faction's bank or lowest-fee bank; safely falls back to physical silver if unavailable). |
| **IV Drug Infuser** | Automatically bills admitted patients for drugs, medicine tend boosts, serums, and hemogen packs administered via IV Drug Infusers (no price cap; respects your `Supply price markup` and silver multipliers). |
| **Combat Extended (CE)** | Prevents admitted hospital patients from getting out of bed to perform CE tactical self-tending. |
| **Enemy Self Preservation** | Prevents arriving patients from fleeing when arrival wounds or diseases are applied. |
| **Modded Surgeries & Implants** *(Integrated Implants, More Injuries, Questionable Ethics Enhanced, etc.)* | Generic medical bill completion hook bills custom recipes and implants regardless of their worker class; strict ingredient & subclass validation prevents stuck patients requesting unavailable organs. |
| **Character Editor & Prepare Carefully** | Automatically detects when Character Editor or Prepare Carefully UI is open so spawning, editing, or recruiting pawns through those editors is never intercepted by the ask-before-joining guard. |
| **RimWorld Multiplayer** | Built-in Multiplayer API synchronization for hospital controls and policies. |
| **Biotech DLC** *(Optional)* | Native `HemogenPack` integration for Blood Transfusions and Maternity & Fertility specialization perks, with automatic fallback when inactive. |

---

## Dev Mode Debug Actions (`Hospital` Category)

Enable **Development Mode** in RimWorld options and open the **Debug Actions Menu** (`Hospital` category) to test any feature instantly:

| Action | What It Does |
| :--- | :--- |
| **Build test hospital complex** | Instantly constructs a spacious `38×34` hospital complex (4 north wards, 3 VIP suites, central corridor, Reception Hall with 2 Vending Machines, Isolation Waiting Room, and 5 Staff Bedrooms + Dining Lounge) |
| **Phase 2 Debug Actions** | Auto-assign 24h staff roles, cycle Vending Machine stock/cashbox states, trigger waiting-room vomit, and inspect Hospital Beauty & VIP Attractiveness breakdown |
| **Spawn patients** | Spawn normal, VIP, Rehab, or downed patients on demand |
| **Spawn blood packs** | Drops `HemogenPack` / `Hospital_BloodBag` for testing transfusions |
| **Cure & discharge patient / ALL** | Immediately cures and discharges a single patient or every active patient |
| **Full-heal colonist** | Restores missing limbs, wounds, and conditions on any colonist |
| **Adjust Reputation / Alignment / Spec Points** | Instantly add XP, shift alignment, or grant Specialization Points |

<div class="search-keywords">
Keywords: compatibility, vanilla trading expanded, vte, bank, banking, silver deposit, trading terminal, iv drug infuser, combat extended, ce, enemy self preservation, integrated implants, more injuries, multiplayer, biotech, harmony, debug, dev mode, debug logging, test hospital
</div>
