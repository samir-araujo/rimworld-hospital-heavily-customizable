# Reputation, Prestige & Alignment

<div class="module-tags">
  <span class="module-tags-label">Modules:</span>
  <ModuleTag id="reputation" />
  <ModuleTag id="alignment" />
</div>

<div class="quick-box">
<strong>In 15 seconds:</strong><br>
• <strong>What it does:</strong> Tracks Hospital XP → Stars (0★–5★) → 5 Prestige Tiers, plus your hospital's ethical Alignment (Altruistic, Corporate, or Clandestine).<br>
• <strong>How to enable:</strong> Toggle <code>Reputation &amp; Prestige</code> and <code>Hospital Alignment</code> in Mod Settings (or pick any Full Overhaul preset).<br>
• <strong>Quick tip:</strong> Open the <code>Overview &amp; Reputation</code> tab inside the Patients window to see your ledger, performance pillars, and live bonuses.
</div>

## Prestige Progression

Every cured patient, high-quality room, successful surgery, or event outcome awards **Hospital XP** (tunable via `Reputation XP multiplier` from `25%` to `500%`). Deaths and failed surgeries reduce XP.

- **Uncapped per-patient XP scaling:** XP is **not** capped per patient. Beyond the base cure/surgery XP, rating, and room bonuses, performing **multiple surgeries** on the same patient adds `+10` XP per additional surgery, high-value **bionics & implants** add `+1` XP per `100` base surgical value above `250`, **VIP** patients add `+5` XP, and **Psychiatric / Rehab** stays add `+6` XP — rewarding boutique bionics and specialist clinics just as much as high-volume ERs.

```mermaid
flowchart TD
    T0["Tier 0 — Medical Post (0★ → 5★)"] --> T1["Tier 1 — Local Clinic (0★ → 5★)"]
    T1 --> T2["Tier 2 — Regional Hospital (0★ → 5★)"]
    T2 --> T3["Tier 3 — Trauma Center (0★ → 5★)"]
    T3 --> T4["Tier 4 — World Medical Sanctuary (0★ → 5★)"]
```

### What Each Tier Unlocks

| Tier | Name | Passive Bonuses | Milestones |
| :--- | :--- | :--- | :--- |
| **0** | Medical Post | Base payouts | Starting tier (works with any number of beds) |
| **1** | Local Clinic | `+5%` silver, goodwill & gift chance | +1 Specialization Point |
| **2** | Regional Hospital | `+10%` silver, goodwill & gift chance | +1 Spec Point • Allied Reinforcements drop-pod directly in |
| **3** | Trauma Center | `+15%` silver, goodwill & gift chance | +1 Spec Point • Higher-tier events & VIPs |
| **4** | World Medical Sanctuary | `+20%` silver, goodwill & gift chance | +1 Spec Point (+1 extra Mastery Point at `5★`, up to 5 total) |

---

## Hospital Alignment

<div class="module-tags">
  <span class="module-tags-label">Requires:</span>
  <ModuleTag id="reputation" />
  <ModuleTag id="alignment" />
</div>

Your hospital starts as **Balanced** and shifts organically once any alignment reaches **`25` points** (the highest score wins):

| Alignment | How You Reach It (Exact Thresholds) | Identity & Bonuses |
| :--- | :--- | :--- |
| <span class="align-badge align-altruistic">💙 Altruistic</span> | <ul class="cell-list"><li>Enable <code>Charity Care</code> (<code>+10</code> pts/patient)</li><li>Treat factionless patients (<code>+5</code> pts)</li><li>Keep bills low: final bill <code>≤ 120</code> silver with <code>Base consultation fee</code> = <code>0</code> (<code>+2.5</code> pts)</li><li>Pick rescue & humanitarian event choices</li></ul> | <ul class="cell-list"><li>Bonus faction goodwill</li><li>Higher thank-you gift rates</li><li>Extra Reputation XP from charitable care</li></ul> |
| <span class="align-badge align-corporate">💰 Corporate</span> | <ul class="cell-list"><li>Charge premium rates: final bill <code>≥ 500</code> silver, OR <code>Base consultation fee</code> <code>≥ 200</code>, OR <code>Bed cost/day</code> <code>≥ 100</code> (<code>+4.5</code> pts standard / <code>+7</code> pts surgery)</li><li>Paid surgeries between <code>250–499</code> silver (<code>+3</code> pts)</li><li>Focus on VIP patients & high-margin billing</li></ul> | <ul class="cell-list"><li>Stronger silver payouts</li><li>Higher luxury VIP appeal</li></ul> |
| <span class="align-badge align-clandestine">🎭 Clandestine</span> | <ul class="cell-list"><li>Capture an admitted patient (<code>+15</code> pts, <code>-8</code> Altruistic)</li><li>Patient deaths under care (<code>+12</code> pts, <code>-4</code> Altruistic)</li><li>Failed surgeries (<code>+6</code> pts)</li><li>Shelter mysterious fugitives & shady event choices</li></ul> | <ul class="cell-list"><li>High-payout underground opportunities</li><li>Black-market rewards</li><li>Heightened scrutiny and risk</li></ul> |

### Charity Care Policy

Found in **Hospital Policies** (when Reputation is enabled):
- Waives patient silver bills in exchange for **bonus goodwill**, **extra Reputation XP**, **Altruistic alignment**, and **higher thank-you gift chances**.

::: info Coming in Living Hospital (Phase 1)
Alignment is expanding into a **Hybrid Primary + Secondary system** (e.g., *Private Philanthropic Hospital* or *Front Clinic*), live alignment tags on every policy, and a **configurable Charity Quota** so you can treat a set number of free patients without waiving all revenue.
:::

<div class="search-keywords">
Keywords: reputation, prestige, stars, xp, tiers, medical post, local clinic, regional hospital, trauma center, world medical sanctuary, alignment, altruistic, corporate, clandestine, charity care
</div>
