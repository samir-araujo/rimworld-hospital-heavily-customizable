# Hospital (Heavily Customizable) — Gameplay Expansion Roadmap

This document outlines the planned gameplay systems, events, and modular features designed to evolve **Hospital (Heavily Customizable)** into a full hospital-focused RimWorld experience while preserving the original, lightweight mode.

---

## Progress Overview

- [x] **Phase 1 — Foundation: Reputation, Alignment, Presets & UI** *(Completed)*
- [ ] **Phase 2 — Specializations, Room Tiers, Blood Transfusions & Niche Events** *(Next)*
- [ ] **Phase 3 — Hospital Charters, Allied Defense & War Hospital Mode**
- [ ] **Phase 4 — Medical Academy, Staff Training & Faction Contracts**

---

## Core Design Principles

1. **100% Modular & Opt-In:** The mod must remain fully playable in its current simple/classic form. Every new major system will be toggleable in Mod Settings.
2. **One-Click Presets:** Both **Classic/Simple Mode** and **Full Overhaul Mode** will include quick presets so players can tune pacing, economy, and active modules without manually tweaking dozens of sliders.
3. **Save Compatibility:** All new data stored in `HospitalMapComponent`, `PatientData`, or `Settings` must use safe defaults in `ExposeData()` so existing saves load cleanly.
4. **Performance First:** Avoid LINQ and unnecessary allocations in tick hot paths (`MapComponentTick`, bed scans, patient finders).
5. **Version & DLC Compatibility:** Target RimWorld **1.6** and **1.7**. DLC-specific features (such as Biotech `HemogenPack` or maternity/fertility events) should integrate cleanly when the DLC is active and degrade gracefully (or provide lightweight fallbacks) when it is not.

---

## Configuration Presets

Settings will offer two groups of one-click presets:

### Simple Mode Presets (Classic Gameplay, No Overhaul Modules Required)
- **Vanilla Classic:** Default original Hospital pacing and economy.
- **Steady & Profitable:** Tuned for a rewarding hospital economy without becoming trivial — standard treatments can generate up to ~2,000 silver, with a steady flow of patients keeping occupancy around ~50% on average and frequently surging toward 100%.
- **Relaxed Clinic:** Lower arrival pressure, generous payouts, forgiving goodwill penalties.
- **Busy ER:** High patient throughput and frequent surges with tighter margins.

### Full Overhaul Presets (Modular Systems Enabled)
- **Cozy Medical Haven:** Reputation + Staff Training + Neutral Sanctuary + Allied Defense enabled; Chaos Mode and punitive crises disabled.
- **War Hospital:** War Hospital charter + Chaos Mode + Allied Garrison + Targeted Assassination raids + Under-Pressure Interns.
- **Underground Clinic:** Clandestine/Black-Market alignment focus, fugitive patients, illicit high-value surgeries, and high risk/reward.
- **Total Chaos:** All systems active, high overbooking, doctor exhaustion, outbreaks, and frequent Mass Casualty events.

---

## Phase 1 — Foundation: Reputation, Alignment, Presets & UI ✅ Completed

- [x] **1.1 Hospital Reputation (XP → Stars → Tiers)** (`HospitalReputation.cs`): 5 Prestige Tiers (*Medical Post → Local Clinic → Regional Hospital → Trauma Center → World Medical Sanctuary*), 5 stars per tier, star-gain messages, promotion letters, and progressive bonuses (+5% silver, goodwill, and gift chance per tier).
- [x] **1.2 Hospital Overview UI** (`MainTabWindow_Hospital.cs`): Tabbed Patients / Overview & Reputation window (only shown when Reputation is enabled), Prestige card with star bar & effective combined multipliers (Settings + Prestige + Alignment + Chaos), Alignment bars, Performance Pillars, and scrollable Recent Reputation Ledger.
- [x] **1.3 Hospital Alignment & Charity Care** (`HospitalReputation.cs`, `HospitalMapComponent.cs`, `PatientUtility.cs`, `Dialog_MapSettings.cs`): Altruistic, Corporate, and Clandestine axes with gameplay modifiers, plus Charity Care (free treatment) toggle in Hospital Policies.
- [x] **1.4 Mod Settings Presets & Dev Tools** (`Settings.cs`, `HospitalDebugActions.cs`): 4 Simple Mode presets + 4 Full Overhaul presets, opt-in module toggles (off by default), Dev Mode `Hospital` debug actions category, and full `English` + `PortugueseBrazilian` translations for 1.6 and 1.7.

---

## Phase 2 — Specializations, Room Tiers, Blood Transfusions & Niche Events

### 2.1 Hospital Specialization Tree (Doctrines / Certifications) ✅ Completed
Prestige Tiers grant specialization points to shape the hospital's identity and unlock niche events:
- [x] **Surgery & Aesthetics / Bionics:** Improved surgery success chance, reduced medicine consumption during operations, surgical payout bonus (prepares elite surgical events).
- [x] **Trauma & Emergency:** Faster tending speed, slower patient bleed-out, bonuses during Mass Casualty events.
- [x] **Epidemiology & Pharmacy:** Doctors generate medical research progress while tending, disease tend quality & medicine conservation, faster immunity gain.
- [x] **Maternity & Fertility *(Biotech optional)*:** Obstetric/recovery bonus, unlocks expectant-mother / fragile-recovery readiness, gift & goodwill bonuses (with graceful non-Biotech fallback).
- [x] **Diplomacy & Sanctuary:** Higher goodwill gains, enables truce patients from non-permanent hostile factions, reduced accident penalties.
- [x] **Specializations UI, Configurable Respec & Dev Tools:** Dedicated tab in `MainTabWindow_Hospital`, configurable respec cooldown (15 days default, 0 = free unlimited), and Dev Mode actions.

### 2.2 Room Tiers, Bed Classes & Wards ✅ Completed
- [x] **Room Quality & Privacy Detection** (`RoomTierUtility.cs`): Automatically evaluates shared ward vs. private room, Impressiveness, Comfort, and Cleanliness, classifying rooms into *Basic / Comfortable / Luxury VIP* with inspect panel summary.
- [x] **Bed Classes & Food Rules** (`CompHospitalBed.cs`, `BedColorPatch.cs`, `Dialog_MapSettings.cs`): Designate beds as **Standard Ward**, **Private Room**, or **VIP Suite** with distinct sheet colors and per-class Food Policies (auto-applied on bed claim).
- [x] **VIP Admission Requirements** (`Patients_BedFinder_Patch.cs`, `PatientUtility.cs`): VIP patients prioritize private VIP Suites (+75% silver & rating boost when satisfied, penalty in basic shared wards).
- [x] **Specialized Wards** (`CompHospitalBed.cs`, `JobGiver_HospitalWaitingAndRehab.cs`, `Buildings_Misc_Landing.xml`):
  - **ICU / Quarantine:** Prioritized for diseases/critical patients with +20% immunity gain in clean rooms.
  - **Psychiatric / Rehab Ward:** Multi-day recovery stays (`PatientType.Rehab`) billed per day.
  - **Waiting Room / Reception (`HospitalWaitingSpot`):** Queued patients sit in nearby chairs and wait comfortably instead of wandering aimlessly.

### 2.3 Blood Transfusion System (`HemogenPack` / Blood Bags) ✅ Completed
- [x] **Stabilization Everywhere** (`BloodTransfusionUtility.cs`, `JobDriver_AdministerBloodTransfusion.cs`, `WorkGiver_BloodTransfusion.cs`, `FloatMenuOptionProvider_BloodTransfusion.cs`): Uses Biotech `HemogenPack` natively when active and falls back seamlessly to `Hospital_BloodBag` when Biotech is absent, reducing `BloodLoss` by 35% per pack across all 4 scenarios:
  - **Bedside care:** Automatic doctor WorkGiver above configurable `BloodLoss` threshold (35% default).
  - **Waiting / Pre-bed care:** Stabilizes queued/collapsed patients waiting for a bed.
  - **Field Rescue:** Right-click **"Field blood transfusion + rescue"** stabilizes in the field before immediately carrying to a bed.
  - **Combat Field Tending:** Works while drafted (`Drafted => true`) and pulls packs from the doctor's inventory first.
- [x] **Blood Bank Supply** (`Recipe_DonateBlood.cs`, `Recipes_BloodBank.xml`): Voluntary `Hospital_DonateBlood` operation on healthy colonists/volunteers to produce blood packs safely.

### 2.4 Reputation, Specialization & Rescue Events
- **Distant Crash / Escape Rescue:** One or several injured survivors crash or flee onto the map *far from the hospital landing zone* and require active rescue (pairing naturally with field blood transfusions).
- **Map-Edge Queue / Gatekeeper Arrivals:** Patients walk in a line from the map edge (e.g., epidemic victims or a wave of refugees) and wait for player approval to either open the gates or turn them away.
- **Specialization-Triggered Niche Events:**
  - *Aesthetics:* A shuttle of socialites arrives ahead of a high-society wedding requesting multiple cosmetic surgeries under a tight deadline.
  - *Epidemiology:* Regional outbreak or unknown virus requiring isolation, treatment, and research/cure synthesis.
  - *Trauma / World Scale:* Massive regional war generating waves of wounded; nearby cross-faction battle sending wounded from both sides.
  - *Maternity (Biotech):* Regional birth crisis sending expectant mothers seeking safe care.
  - *Charity Events:* Requests to treat patients completely free of charge, triggering surprise delayed rewards or reputation boosts.
  - *Quality Inspection:* A major faction inspects hospital cleanliness, capacity, supplies, and survival rate for a certification bonus.
  - *Mysterious / Fugitive Patient:* A gravely wounded fugitive seeks shelter, risking pursuit by a hostile faction.

---

## Phase 3 — Hospital Charters, Allied Defense & War Hospital Mode

### 3.1 Hospital Charter / Operating Modes
Selectable in Hospital Map Policies (unlocked via reputation/relations):
- **Standard:** Default RimWorld diplomacy and raid behavior.
- **Neutral Sanctuary (Red Cross):**
  - Significantly reduces direct raids from non-permanent-hostile factions.
  - Bound by a **Medical Oath**: heavy reputation/status penalties for refusing wounded patients, harvesting organs, or building heavy offensive killboxes/turret arrays.
  - Wounded enemies from nearby conflicts may request temporary truce treatment.
- **Allied Medical Base:**
  - Explicitly aligned with friendly factions; enemies treat the base normally (or as a strategic target), while allied factions visit more frequently, send periodic **care packages / supply gifts** (medicine, organs, food, neutroamine), and provide military defense.
- **War Hospital:**
  - Treats wounded combatants from **all warring factions simultaneously**, with no truce enforced between them.
  - **Targeted Assassination Raids:** While a patient from Faction A is admitted, enemy Faction B may send an infiltration/hit squad whose primary goal is to breach the ward and **kill that specific patient** rather than destroy the whole colony.
  - Encourages interior security, ward lockdown, evacuating targets, and using stationed guards rather than outer killboxes.

### 3.2 Automatic Allied Emergency Reinforcements
- When a raid targets the colony, allied factions automatically dispatch reinforcements (drop pods or map edge) based on **Hospital Reputation** and faction goodwill — no manual Comms Console call required.
- Higher reputation improves response speed and squad strength.
- **Self-Reinforcing Loop:** Allied soldiers injured while defending the hospital automatically enter the hospital as patients afterward, turning raids into authentic Mass Casualty events.

### 3.3 Stationed Allied Garrison & Dedicated Garrison Beds
- At sufficient reputation/goodwill, players can request a **Stationed Security Garrison** (e.g., 2–6 allied guards) to patrol the hospital perimeter and wards.
- **Dedicated Garrison Beds:** Add a bed designation toggle (alongside `Hospital` and `Surgery`) for **Allied Garrison Quarters**. Stationed allies exclusively sleep in garrison beds, preventing them from taking colonist or patient beds. The number of designated garrison beds also caps how many guards can be hosted.
- **Upkeep & Limits:** Guards are non-controllable allied NPCs who consume colony food and require ongoing reputation/goodwill. If reputation drops or too many patients from their faction die, the garrison withdraws.

---

## Phase 4 — Medical Academy, Staff Training & Faction Contracts

### 4.1 Staff Training & Mentorship
- **Mentor / Resident System:** Assign an experienced doctor as **Mentor** and a junior colonist as **Resident/Intern**. Residents observe and assist during treatments/surgeries, gaining accelerated Medical XP and slightly speeding up procedures.
- **Under-Pressure Interns (Mass Casualty):** When senior doctors are overwhelmed during a Mass Casualty event, residents can be forced to handle procedures above their comfort level:
  - Gains a temporary **Under Pressure / Nervous** state (increased failure risk, slower work speed).
  - **Success:** Grants a massive Medical XP bonus and a positive mood buff (*"Saved a life under pressure"*).
  - **Failure:** Inflicts a temporary guilt/trauma mood debuff, adding organic colony drama.
- **Training Stations:** Constructible practice dummy or anatomy study desk allowing colonists to train Medical skill during downtime up to a soft level cap.
- **Visiting Specialists & Exchange Residents:** High-reputation hospitals can host visiting allied doctors (temporary XP/quality workshops) or accept allied interns who help with cleaning, feeding, and basic tending in exchange for silver and reputation.

### 4.2 Faction Contracts & Emergency Logistics
- **Medical Contracts:** Sign timed agreements (e.g., 15 days) with a faction guaranteeing priority care and a target survival rate (e.g., 90%+) in exchange for regular silver stipends or weekly medical supply caravans (medicine, neutroamine, components, prosthetics). Breaching a contract penalizes reputation and goodwill.
- **Emergency Supply Drops:** If medicine stocks drop critically low during an active Mass Casualty event, allied factions can drop emergency medical supplies billed against colony silver or hospital prestige.
