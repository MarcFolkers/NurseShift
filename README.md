# NurseShift

A serious game about one night on a hospital ward. You are the nurse in charge of Ward 4B
from 23:00 to 07:00: six patients, three colleagues and one doctor for the whole hospital.

* Hidden physiology: patients deteriorate (or recover) in real time. What you see is only the
  last set of observations you took - numbers age. NEWS2 early warning scores guide escalation.
* Your team gets tired; tired people make mistakes. Assign them, send them on breaks, or don't.
* Twelve dilemmas (handover, a sick child at home, a daughter who wants CPR for a DNACPR patient,
  a full emergency department, a medication error, a delirious patient, a dangerous phone order,
  an exhausted colleague, writing the handover) with consequences that echo through the night.
* Morning report: outcome per patient, three scores (patient safety, team, integrity), what
  happened next, and your night decision by decision.

## Running it

Unity 6 (URP). Copy `Assets/NurseShift` into a URP project. On first compile the editor script
creates `Assets/NurseShift/Scenes/NurseShift.unity` (menu: **NurseShift > Open Scene**) and adds it
to the build settings. Press Play.

Everything (ward, characters, lighting, post-processing, UI, sounds) is built from code at runtime;
the only assets are four base URP materials the setup script creates.
