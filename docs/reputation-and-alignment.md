# Reputation, Prestige & Alignment

<div class="module-tags">
  <span class="module-tags-label">Modules:</span>
  <ModuleTag id="reputation" />
  <ModuleTag id="alignment" />
</div>

<div class="quick-box">
<strong>In 15 seconds:</strong><br>
• <strong>What it does:</strong> Tracks Hospital XP → Stars (0★–5★) → 12 Prestige Tiers (up to <code>40,000 XP</code>), Hybrid Primary + Secondary Alignment, configurable price thresholds, and a Charity Quota program.<br>
• <strong>How to enable:</strong> Toggle <code>Reputation &amp; Prestige</code> and <code>Hospital Alignment</code> in Mod Settings (or pick any Full Overhaul preset).<br>
• <strong>Quick tip:</strong> Open <code>Hospital Policies</code> to see live alignment tags and your real-time predicted alignment tendency bar before changing fees or charity quotas.
</div>

## Prestige Progression (12 Tiers)

Every cured patient, high-quality room, successful surgery, or event outcome awards **Hospital XP** (tunable via `Reputation XP multiplier` from `25%` to `500%`). Deaths and failed surgeries reduce XP.

- **Uncapped per-patient XP scaling:** XP is **not** capped per patient. Beyond the base cure/surgery XP, rating, and room bonuses, performing **multiple surgeries** on the same patient adds `+10` XP per additional surgery, high-value **bionics & implants** add `+1` XP per `100` base surgical value above `250`, **VIP** patients add `+5` XP, and **Psychiatric / Rehab** stays add `+6` XP — rewarding boutique bionics and specialist clinics just as much as high-volume ERs.

### The 12 Prestige Tiers (`Tier 0 → Tier 11`)

Each tier progresses from `0★` to `5★` before promoting. Every promotion grants **`+3%`** passive silver, goodwill & gift bonus (up to **`+33%`** at Tier 11) and **`+1` Specialization Point** (plus **`+1` Mastery Point** at Tier 11 `5★`, up to **12 total Specialization Points**):

| Tier | Name | Cumulative XP | Passive Bonus |
| :--- | :--- | :--- | :--- |
| **0** | Medical Post | `0` | Base payouts (works with any number of beds) |
| **1** | Rural Outpost | `250` | `+3%` silver, goodwill & gifts |
| **2** | Local Clinic | `700` | `+6%` silver, goodwill & gifts |
| **3** | Community ER | `1,400` | `+9%` silver, goodwill & gifts |
| **4** | Clinical Center | `2,400` | `+12%` silver, goodwill & gifts |
| **5** | Municipal Hospital | `3,800` | `+15%` silver, goodwill & gifts |
| **6** | Regional Hospital | `5,700` | `+18%` silver, goodwill & gifts |
| **7** | Trauma Center | `8,200` | `+21%` silver, goodwill & gifts |
| **8** | Reference Hospital | `11,450` | `+24%` silver, goodwill & gifts |
| **9** | Advanced Medical Institute | `15,700` | `+27%` silver, goodwill & gifts |
| **10** | Intercolonial Medical Complex | `21,200` | `+30%` silver, goodwill & gifts |
| **11** | World Medical Sanctuary | `28,700` (`40,000` at `5★`) | `+33%` silver, goodwill & gifts (+1 Mastery Point at `5★`) |

---

## Hybrid Hospital Alignment & Configurable Price Thresholds

<div class="module-tags">
  <span class="module-tags-label">Requires:</span>
  <ModuleTag id="reputation" />
  <ModuleTag id="alignment" />
</div>

Your hospital starts as **Balanced**. Once any axis reaches **`25` points**, it becomes your **Primary Focus (Lv. 2)**. If a second axis reaches at least **`18` points** and **`40%`** of your primary score, it becomes your **Secondary Trait (Lv. 1)**, unlocking a named **Hybrid Identity** (such as *Private Philanthropic Hospital*, *Social Corporate Clinic*, *Front Clinic*, *Clandestine Medical Syndicate*, *Underground Sanctuary*, or *No-Questions Refuge*) with combined primary + secondary bonuses.

- **Configurable Price Thresholds:** Under `Mod Settings → Overhaul Modules → Hospital Alignment`, tune what counts as a cheap bill (`≤ 120` default → `+Altruistic`), expensive bill (`≥ 500` default → `+Corporate`), high consultation fee (`≥ 200`), and high daily bed cost (`≥ 100`) to fit any custom economy.
- **Live Intentionality Feedback:** `Hospital Policies` displays explicit `[+Altruistic]`, `[+Corporate]`, and `[+Clandestine]` tags alongside a real-time **Alignment Tendency Bar**.

### Charity Program & Quota

Open `Hospital Policies → Charity program → Configure` to run a tailored humanitarian wing without waiving all income:
- **Quota Modes:** `Unlimited (100%)`, `Fixed concurrent patients` (`0–20`), or `Percentage of hospital beds` (`5%–100%`).
- **Case Filters:** Independently toggle Wounds, Diseases, Surgeries, and Psychiatric/Rehab.
- **Ward & Care Policies:** Optionally restrict charity patients to the `Standard Ward` and assign dedicated charity Food and Medical Care policies.

<div class="search-keywords">
Keywords: reputation, prestige, stars, xp, 12 tiers, medical post, rural outpost, local clinic, community er, municipal hospital, regional hospital, trauma center, reference hospital, world medical sanctuary, hybrid alignment, altruistic, corporate, clandestine, charity quota, price thresholds
</div>
