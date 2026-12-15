# NurseShift - Career mode ("Your first week in charge")

## Loop
Title -> (Continue night N | New career | Free shift)
Career: Story intro card -> night (same sim) -> Morning report (stars, rank, budget, badges)
-> Next night -> Shop (spend ward budget) -> scene reload -> Story intro of the next night ...
After night 7: Ending card (reacts to the whole week) -> title. Free shift = the classic night, no upgrades.

## Seven nights
| # | Day | Title | Twist (applied by `Campaign.ApplyTo`) | Story beats (Dilemmas) |
|---|-----|-------|---------------------------------------|------------------------|
| 1 | Mon | First night in charge | Classic night | All classic dilemmas |
| 2 | Tue | One down | Sam off sick, agency nurse Ruth from 01:00, new admissions | Lina asks to run Bay A; Ruth's orientation |
| 3 | Wed | The Vos family | Mrs. Vos (long-stay) worse; her son Ruud visits | Ruud wants to take her home |
| 4 | Thu | Winter pressure | All patients sicker (+0.05 severity, x1.2 trend), corridor bay full at 23:00 | ED wants to borrow a member of staff |
| 5 | Fri | The locum | Doctor slower (queue starts at 2), Mr. Harris readmitted | Locum's ward round, oxygen phone order |
| 6 | Sat | Inspection | Normal acuity, inspector on the ward | Inspector shadows you / asks the team "do you feel safe?" |
| 7 | Sun | A quiet night | Everyone calmer (x0.6 trend) except one "quiet" patient who isn't | Power cut; Lina asks for a reference |

Recurring cast: Marieke (ward manager, emails), Lina (junior nurse; `lina` confidence 0-10 changes her skill and
morale each night), Ruud Vos (son of long-stay Mrs. Vos; `ruud` -2..2), Henk de Vries continues on night 2 if alive.
Any sim flag named `story.*` is saved and read by later intros and the ending.

## Rating
Scores = the report's three 0-5 scores (safety, team, integrity). Average >= 4 -> 3 stars, >= 3 -> 2, >= 2 -> 1.
An unexpected death caps the night at 1 star. Night rank from average: Student nurse < Staff nurse < Charge nurse
< Ward sister < Matron material. Career rank from total stars (max 21).

## Ward budget (EUR)
Earned = 40 + 10 x (safety + team + integrity) + 20 x stars (+60 passed inspection, +15 per new badge, +5 x manager trust).
Typical night 150-230 -> roughly 1000 in a career, shop total ~1400, so a career can't buy everything.

| Upgrade | Price | Effect |
|---|---|---|
| Bank HCA (one night) | 90 | Extra healthcare assistant all night |
| Telemetry box (max 2) | 180 | +1 telemetry slot (`sim.telemetrySlots`) |
| Rapid obs machine | 150 | Team obs take 30% less time (10 -> 7 min) |
| Coffee machine | 80 | Team morale +0.08 at 23:00 |
| Falls sensor mats | 130 | Falls risk builds 0.035/h slower |
| Bed-exit alarms | 110 | Alarm when a patient tries to get up; risk -0.12 |
| Training day (3 levels) | 120 | Nurse/HCA skill +0.06 per level (Lina +0.09) |
| Better rota | 140 | All staff start 0.12 less tired |

## Badges (12, kept across careers)
Safe hands, No falls, Not alone, By the book, Happy team, Speak up, Just culture, Every bell answered,
Integrity, Everyone better, The week is done, Matron material.

## Save
PlayerPrefs "NurseShift.Campaign" (JsonUtility `CampaignSave`). Static queue survives the scene reload;
statics reset on SubsystemRegistration (the save is not touched).
