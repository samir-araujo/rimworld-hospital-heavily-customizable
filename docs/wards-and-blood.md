# Wards, VIP Suites & Blood Transfusions

<div class="module-tags">
  <span class="module-tags-label">Modules:</span>
  <ModuleTag id="wards" />
  <ModuleTag id="blood" />
</div>

<div class="quick-box">
<strong>In 15 seconds:</strong><br>
• <strong>What it does:</strong> Adds bed classes (Standard, Private, VIP Suite), specialized wards (ICU, Rehab, Waiting Room), and a 4-scenario Blood Transfusion system.<br>
• <strong>How to enable:</strong> Toggle <em>Room Tiers, VIP Suites &amp; Wards</em> and/or <em>Blood Transfusion System</em> in Mod Settings.<br>
• <strong>Quick tip:</strong> Click any hospital bed to change its Bed Class or Ward Role — sheet colors update automatically so you can read your hospital at a glance.
</div>

## Room Tiers & Bed Classes

<div class="module-tags">
  <span class="module-tags-label">Requires:</span>
  <ModuleTag id="wards" />
</div>

The mod automatically inspects every hospital bed's room privacy and quality and displays a live **`✓` / `✗` checklist** plus **automatic bottleneck diagnosis** (*Space, Beauty, Wealth, Cleanliness, or Privacy*) in the bed inspect panel:
- **Basic** — shared ward or simple room
- **Comfortable** — clean room with `40+` Impressiveness
- **Luxury VIP** — private room (`1` bed) with `65+` Impressiveness and clean floor (`≥ -0.2`)

### Visual Room Quality Inspector & Panoramic Visuals
- **Room Quality Overlay (bottom-right map toggle):** Colors all hospital rooms at a glance (**Blue** = Basic, **Green** = Comfortable, **Gold** = VIP-ready, **Red/Orange** = Alert for Private/VIP beds below standard) and shows a live bottleneck checklist card on mouse hover.
- **Discreet Bed Alert (`!`):** Highlights Private or VIP beds that dropped below standard due to dirt, extra beds, or low beauty.
- **`Rooms & Wards` Tab:** Open the Hospital main tab to view every room's real quality tier, metrics, and alerts with a one-click **Focus** camera button.
- **Panoramic Badges & Emotion Bubbles (`Enable Panoramic Visual Layer`):** Displays compact case-type + stage badges on patients, role badges on staff/garrison, and animated satisfaction bubbles (with configurable `0s–30s` cooldown and a 1-click bottom-right map toggle).

### Bed Classes & Food Policies

| Bed Class | Best For | Special Behavior |
| :--- | :--- | :--- |
| **Standard Ward** | Regular patients & mass casualties | Default sheet color; uses your Standard Ward food policy |
| **Private Room** | Comfortable recovery & fussy guests | Distinct sheet color; uses Private Room food policy |
| **VIP Suite** | High-paying **VIP Patients** | Distinct sheet color; VIPs grant **`+75%` silver & rating boost** when satisfied (and take a penalty if forced into a basic shared ward) |
| **Garrison Quarters** *(Allied Defense)* | Stationed allied guards | Olive-green sheets; guards sleep exclusively here |

---

## Specialized Wards

| Ward / Building | Purpose | Key Mechanics |
| :--- | :--- | :--- |
| **ICU / Quarantine Ward** | Severe bleeding & dangerous diseases | **`+20%` immunity gain** in clean rooms; automatically prioritized for critical patients |
| **Psychiatric / Rehab Ward** | Inpatient multi-day recovery | Multi-day stays billed per day |
| **Waiting Room (`HospitalWaitingSpot`)** | Queue & overbooking area | Queued patients land near the spot and spread across available chairs. Patients already resting in beds are never pulled out, and waiting patients automatically move to a bed as soon as one opens |

### Example Clinic Layout

```mermaid
flowchart TB
    Entrance["Main Entrance"] --> Wait["Waiting Room\n(HospitalWaitingSpot + Chairs)"]
    Wait --> ICU["ICU / Quarantine\nSterile Tiles +\nVitals Monitor"]
    Wait --> Ward["Standard Ward\nShared Beds"]
    Wait --> VIP["VIP Wing\nPrivate Luxury\nSuites"]
    Ward --> Rehab["Psychiatric / Rehab Ward"]
```

---

## Blood Transfusion System

<div class="module-tags">
  <span class="module-tags-label">Requires:</span>
  <ModuleTag id="blood" />
</div>

Works seamlessly with or without the **Biotech DLC**:
- **Biotech active:** Uses vanilla `HemogenPack` natively.
- **Biotech inactive:** Uses the mod's built-in `Hospital_BloodBag` (`-35%` Blood Loss per pack).

### 4 Stabilization Scenarios
1. **Automatic Bedside Transfusion:** Doctors automatically transfuse admitted patients whose Blood Loss exceeds the configurable threshold (`15% – 80%`, default `35%`).
2. **Waiting-Queue Transfusion:** Even patients waiting for a bed are stabilized if their Blood Loss crosses the threshold.
3. **Field Blood Transfusion + Rescue:** Right-click any downed survivor on the map with a doctor to transfuse on the spot and rescue them.
4. **Drafted Combat Transfusion:** Drafted doctors can transfuse bleeding pawns mid-battle (pulling blood packs from their own inventory first).

### Blood Bank
- Schedule the voluntary **`Draw blood bag`** medical bill on healthy colonists to build up your hospital's blood reserve.

---

## 24h Hospital Staff, Reception, Specialized Waiting & Vending

<div class="module-tags">
  <span class="module-tags-label">Modules:</span>
  <ModuleTag id="wards" />
</div>

Enable <code>Enable 24h Hospital Staff Schedule (5 Roles)</code> and <code>Enable Clinical Staging, Reception &amp; Waiting Events</code> in Mod Settings (or click any **Overhaul Preset**). Every new building is **100% optional** and falls back cleanly if not built.

### 24h Multi-Role Staff Schedule (`Staff (24h)` Tab)
- Paint 24-hour shift blocks using 5 role brushes (**Doctor**, **Nurse**, **Receptionist**, **Janitor & Maintenance**, **Security**), independent of patient `openingHours`.
- **Flexible vs. Strict Duty Mode** (global or per colonist): *Flexible* prioritizes the hospital role and falls back to colony tasks when idle; *Strict* keeps the colonist dedicated strictly to their hospital role during the shift.

### Reception, Clinical Staging & Specialized Waiting Rooms
- **Hospital Reception Desk (`Hospital_ReceptionDesk`):** Arriving non-critical patients check in with a Receptionist for a trust/rating bonus (or auto-check-in cleanly if unattended).
- **Clinical Staging:** Stabilized ICU patients and post-op Surgery patients automatically release critical beds and transfer to Standard/Private/VIP recovery rooms when available.
- **Specialized Waiting Rooms (`HospitalWaitingSpot`):** Click **Configure Waiting Room** to set a custom name, profile filters (*Standard / VIP / Charity / Companions*), case filters (*Wounds / Disease / Surgery / Rehab*), and overflow rules. Mixing contagious (`Disease`) patients in a general waiting room carries configurable contagion risk (`WaitingRoomContagionChance`), and waiting patients may experience case-scaled nausea/vomit (`WaitingRoomVomitBaseChance`).

### Vending Machine, VIP Room Service & VIP Attractiveness
- **Hospital Vending Machine (`Hospital_VendingMachine`):** Sells snacks/drinks to waiting non-VIP patients and stores silver in an internal cashbox. Receptionists restock it and collect the silver. Choose pricing (*Cost/Cheap* `[+Altruistic]`, *Fair*, or *Overpriced* `[+Corporate]`), with dynamic Full/Empty artwork and 3 status icons (*Empty*, *Cashbox Full*, *Both*).
- **VIP Room Service:** Receptionists/Nurses deliver fine/lavish meals directly to VIP Suites for extra satisfaction and revenue.
- **Hospital Beauty & VIP Attractiveness:** Shown live in the `Rooms & Wards` tab. Without a marked VIP Suite, normal VIP arrival chance is strictly `0%`; with a VIP Suite, chance scales with Prestige, Suite Luxury, Hospital & Corridor Beauty, and active Security.

---

## Wheelchairs, Companions, Psychiatric Containment & Hospital Pharmacy

<div class="module-tags">
  <span class="module-tags-label">Modules:</span>
  <ModuleTag id="wards" />
  <ModuleTag id="blood" />
</div>

Enable <code>Enable Hospital Wheelchairs</code>, <code>Enable Patient Companions &amp; Family</code>, <code>Enable Psychiatric Restraint &amp; Detox Containment</code>, and <code>Enable Hospital Pharmacy</code> in Mod Settings (or click any **Overhaul Preset**). All buildings are **100% optional** and follow the **Zero Obligation** rule.

### Hospital Wheelchairs (`Hospital_Wheelchair`)
- Parkable `1×1` clinical wheelchair placed near the reception or corridors.
- Nurses and Doctors automatically use it to transfer slow/downed patients between wards **strictly on floored indoor hospital rooms/hallways** (never on outdoor dirt or sand) and return the wheelchair to its parking spot afterward.

### Patient Companions & Family
- Arriving patients can bring a companion with a real `PawnRelationDef` (chance controlled by <code>CompanionArrivalChance</code>).
- **VIP Companions:** Stay inside the patient's VIP Suite 24/7 with complimentary room snacks and occasional hallway strolls.
- **Standard Companions:** Wait in companion-friendly Waiting Rooms, buy snacks from Vending Machines, take short hallway strolls evaluating corridor beauty/cleanliness (emitting reaction bubbles), and visit the patient's room during configurable **Visiting Hours** (<code>VisitingHoursStart</code>–<code>VisitingHoursEnd</code>).
- **Grief Outbursts on Patient Death:** If a patient dies and the companion is a loved one, alignment-modulated grief risk (higher in *Corporate/Clandestine*, lower in *Altruistic*) can trigger an outburst that **Security** subdues **non-lethally**.

### Psychiatric Restraint Beds & Detox Containment (`Hospital_RestraintBed`)
- `1×2` reinforced medical bed compatible with **Standard / Private / VIP** bed classes. Can be used for drug detox patients, psychiatric outbursts, and optionally **your own colonists** during mental breaks (<code>AllowRestrainColonists</code>).
- **3 Containment States:** *Loose Outburst* (Security subdues non-lethally and escorts to bed) → *Restrained Agitated* (strap integrity decays over time via <code>RestraintWearRateMultiplier</code>; Nurses check & tighten straps; low integrity risks escape) → *Sedated / Calm* (under a non-addictive **Calming Shot** lasting <code>CalmingShotDurationHours</code>, halting strap wear completely).
- **Zero Obligation:** Restraint-requiring detox patients only arrive when at least one `Hospital_RestraintBed` is built.

### Hospital Pharmacy Bench (`Hospital_PharmacyBench`)
- `3×1` sterile compounding station operated by **Doctors and Nurses** for internal hospital supply or surplus trade:
  - **Calming Shot (`Hospital_CalmingShot`):** Non-addictive clinical sedative for psychiatric restraint care.
  - **Enriched Blood Bag (`Hospital_EnrichedBloodBag`):** Superior blood transfusion (`-60%` Blood Loss per pack, prioritized automatically over standard packs).
  - **Immunity Serum (`Hospital_ImmunitySerum`):** Grants `+28%` Immunity Gain Speed for 2 days (auto-administered when <code>AutoAdministerImmunitySerum</code> is enabled).
  - **Hospital Surgical Kit (`Hospital_SurgicalKit`):** High-potency (`1.45`) sterile surgical medicine for operations or profitable trade.
  - **Medicine Refining:** Refine Herbal → Industrial Medicine and Industrial → Glitterworld Medicine.

<div class="search-keywords">
Keywords: vip, vip suite, vip attractiveness, beauty, room tier, bed class, icu, quarantine, rehab, psychiatric, restraint bed, calming shot, straps, detox, wheelchair, companions, family, visiting hours, pharmacy, pharmacy bench, enriched blood bag, immunity serum, surgical kit, waiting room, specialized waiting, contagion, vomit, reception desk, vending machine, cashbox, vip room service, staff schedule, 24h shifts, janitor, receptionist, nurse, security, blood transfusion, hemogen, blood bag, blood loss, biotech, draw blood
</div>
