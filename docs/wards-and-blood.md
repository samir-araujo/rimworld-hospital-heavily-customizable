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

<div class="search-keywords">
Keywords: vip, vip suite, room tier, bed class, icu, quarantine, rehab, psychiatric, waiting room, hospitalwaitingspot, chairs, blood transfusion, hemogen, blood bag, blood loss, biotech, draw blood
</div>
