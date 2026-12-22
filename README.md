# Hospital (Heavily Customizable)

A RimWorld mod fork of [Hospital](https://github.com/tomvd/Hospital) by **Adamas** (Steam Workshop ID `2992224079`), licensed under **GNU GPL v3**.

## What's new in this fork

### Patient Arrival Settings (`Options → Mod Settings → Hospital (Heavily Customizable)`)
- **Patient arrival frequency (`10%` – `2000%`, default `100%`)**: Multiplier for how often patients arrive at your hospital.
- **Average patients per arrival (`1.0` – `10.0`, default `1.0`)**: Average number of patients arriving per event (Gaussian distribution around the average, automatically capped by available free hospital beds). Multiple arriving patients receive individual Lords so they leave independently when healed, and a single grouped arrival letter/message.
- **Scale arrival frequency with free beds (default `ON`)**: Toggle the original `freeBeds / 20` scaling. Uncheck to apply the full arrival frequency whenever at least 1 hospital bed is free.
- **Allow hidden neutral factions (default `OFF`)**: Allows hidden neutral/allied humanlike factions (such as refugees or ancients) to send patients, even when all regular factions are hostile.
- **Mass casualty event interval (`1` – `30` days, default `7`)**: Configure how often Mass Casualty Events are checked when enabled in Hospital Policies.
- **Silver multiplier (`0%` – `1000%`, default `100%`)**: Expanded from `200%` up to `1000%`, with the maximum payout cap scaled accordingly.
- **Enable debug logging (default `OFF`)**: Logs arrival rolls and detailed skip/abort reasons to RimWorld's debug console.

### Optimizations & Fixes
- Fixed hidden-faction check (`!f.Hidden` instead of `!f.def.hidden`) so revealed factions like `OutlanderRefugee` are properly recognized as eligible patient factions.
- Cached `HospitalMapComponent` and `IncidentDef` lookups in `IncidentScheduler`, skipping bed scans completely when the hospital is closed.
- Allocation-free `BedCount()` and `FreeMedicalBeds()` loops calling `TryGetComp<CompHospitalBed>()` once per bed instead of twice.
- Single-pass bed finder in `Patients_BedFinder_Patch` with early exit on preferred surgery/non-surgery bed match.
- `AcceptDanger` now also bypasses the hostile-faction-on-map blocker in `IncidentWorker_PatientArrives`.
- Added retry cap (`maxAttempts = 20`) during patient generation to prevent potential infinite loops with non-bleeding factions.

## Credits & License
- Original mod created by **Adamas**: [tomvd/Hospital](https://github.com/tomvd/Hospital) / [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2992224079).
- Distributed under the **GNU General Public License v3.0** — see [LICENSE](LICENSE).
