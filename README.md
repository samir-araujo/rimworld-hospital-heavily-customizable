# Hospital (Heavily Customizable)

A RimWorld mod fork of [Hospital](https://github.com/tomvd/Hospital) by **Adamas** (Steam Workshop ID `2992224079`), licensed under **GNU GPL v3**.

## Why this fork?

I love playing RimWorld colonies that act as the world's hospital — where instead of focusing on wars or raids, the story revolves around running and managing a busy medical center. That's why this fork adds so many customization options: so you can tune the experience to be as relaxed or as chaotic and brutal as you want. At the end of the day, what matters most is having fun!

---

## Features & Settings (`Options → Mod Settings → Hospital (Heavily Customizable)`)

### Patient Arrivals
- **Patient arrival frequency (`10%` – `2000%`, default `100%`)**: Multiplier for how frequently patients arrive at your hospital.
- **Average patients per arrival (`1.0` – `10.0`, default `1.0`)**: Average number of patients arriving per event (Gaussian distribution around the average, capped by available capacity). Multiple arriving patients get individual Lords so they leave independently when healed, and a single grouped arrival letter/message.
- **Scale arrival frequency with free beds (default `ON`)**: Toggle the original `freeBeds / 20` scaling. Uncheck to use the full arrival frequency whenever at least 1 slot is free.
- **Allow hidden neutral factions (default `OFF`)**: Allows hidden neutral/allied humanlike factions (such as refugees or ancients) to send patients even if all regular factions are hostile.
- **Mass casualty event interval (`1` – `30` days, default `7`)**: Configure how often Mass Casualty Events are checked when enabled in Hospital Policies.

### Economy & Billing
- **Global silver multiplier (`0%` – `5000%`, default `100%`)**: Global multiplier applied to the patient's entire final bill.
- **Surgery silver multiplier (`0%` – `5000%`, default `100%`)**: Extra multiplier applied specifically to surgery bills.
- **Standard care silver multiplier (`0%` – `5000%`, default `100%`)**: Extra multiplier applied to standard care (wounds/disease tending and feeding).
- **Supply price markup (`0%` – `1000%`, default `0%`)**: Inflates the price of basic supplies (medicine, meals, and surgery materials).
- **Base consultation fee (`0` – `10000` silver, default `0`)**: Fixed consultation fee added to every cured patient's bill.
- **Bed cost per day (`0` – `10000` silver/day, default `0`)**: Daily stay fee charged proportionally to time spent in your hospital.
- **Patient thank-you gift chance (`0%` – `500%`, default `0%`)**: Chance for a leaving patient to drop thank-you gifts (medicine, luxury meals, chocolate, beer, ambrosia, gold, jade, components, plasteel, neutroamine, fine textiles). Values above `100%` guarantee multiple gifts (e.g. `250%` = 2 guaranteed gifts + `50%` chance for a 3rd).

### Chaos Mode
- **Enable Chaos Mode (default `OFF`)**: Keeps hospital beds aggressively filled and allows an overbooking queue so your medical staff is constantly under pressure.
- **Overbooking capacity (`0%` – `1000%` of total hospital beds, default `50%`)**: Allows extra patients to arrive and wait in queue beyond your total hospital beds (regardless of occupancy).
- **Chaos payment bonus (`0%` – `500%`, default `50%`)**: Bonus percentage added to silver payouts while Chaos Mode is active.
- **Chaos goodwill gain bonus (`0%` – `500%`, default `50%`)**: Bonus percentage added to goodwill gained from happy patients.
- **Chaos goodwill loss penalty (`0%` – `500%`, default `50%`)**: Extra penalty percentage applied to goodwill lost on patient deaths or failed surgeries.
- **Chaos doctor exhaustion (`0%` – `500%`, default `50%`)**: Extra rest drain on doctors after each tending or surgery, limiting how many treatments a doctor can perform per day.

### Diagnostics, Optimizations & Fixes
- **Enable debug logging (default `OFF`)**: Logs arrival rolls, spawned counts, and detailed skip/abort reasons to RimWorld's debug console.
- Fixed hidden-faction check (`!f.Hidden` instead of `!f.def.hidden`) so revealed factions like `OutlanderRefugee` are properly recognized.
- `AcceptDanger` now also bypasses the hostile-faction-on-map blocker in `IncidentWorker_PatientArrives`.
- Large silver payouts are properly split into valid stacks (`500` silver per stack).
- Cached `HospitalMapComponent` and `IncidentDef` lookups in `IncidentScheduler`, skipping bed scans when closed.
- Allocation-free `BedCount()` / `FreeMedicalBeds()` and single-pass `Patients_BedFinder_Patch`.
- Added retry cap (`maxAttempts = 20`) during patient generation to prevent potential infinite loops with non-bleeding factions.

---

## Compatibility
- **RimWorld:** 1.6 and 1.7
- **Required:** Harmony
- **Incompatible with:** Original `Hospital` (`Adamas.Hospital`) — do not enable both at the same time.

## Credits & License
- Original mod created by **Adamas**: [tomvd/Hospital](https://github.com/tomvd/Hospital) / [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2992224079).
- Distributed under the **GNU General Public License v3.0** — see [LICENSE](LICENSE).
