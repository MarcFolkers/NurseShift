using System.Collections.Generic;

namespace NurseShift
{
    public static partial class L
    {
        static partial void AddExtras(Dictionary<string, string> d)
        {
            AddExtrasMedRound(d);
            AddExtrasMedData(d);
            AddExtrasTeamBreaks(d);
        }

        // ------------------------------------------------------------------ UI/MedRound.cs
        static void AddExtrasMedRound(Dictionary<string, string> d)
        {
            d["Do the round yourself"] = "Doe de ronde zelf";
            d["{0} patients  ·  about {1} min  ·  wristband, chart, tray"] = "{0} patiënten  ·  ongeveer {1} min  ·  polsbandje, toedienregistratie, bakje";
            d["Ask {0} to do it"] = "Vraag {0} om het te doen";
            d["{0} is free  ·  15 min of their time"] = "{0} is vrij  ·  kost 15 min van haar of zijn tijd";
            d["{0} is busy ({1})"] = "{0} is bezig ({1})";
            d["In 15 minutes"] = "Over 15 minuten";
            d["Or start it from the drug cupboard in the medication room"] = "Of start hem vanaf de medicijnkast in de medicatieruimte";
            d["{0} medicines are due"] = "Medicatie van {0} moet gegeven worden";
            d["Medication round  ·  {0}"] = "Medicatieronde  ·  {0}";
            d["Medicines are due"] = "Medicatie moet gegeven worden";
            d["The drug trolley is ready. Every dose is a check: right patient, right drug, right dose, right route, right time."] =
                "De medicijnkar staat klaar. Elke toediening is een controle: juiste patiënt, juiste middel, juiste dosis, juiste toedieningsweg, juiste tijd.";
            d["Medication round"] = "Medicatieronde";
            d["{0} takes the {1} medication round"] = "{0} doet de medicatieronde van {1}";
            d["{0}  {1} did the {2} medication round."] = "{0}  {1} deed de medicatieronde van {2}.";
            d["{0}  {1} did the {2} medication round for you."] = "{0}  {1} deed de medicatieronde van {2} voor je.";
            d["{0} did the {1} medication round"] = "{0} heeft de medicatieronde van {1} gedaan";
            d["{0}  The {1} medicines went out late."] = "{0}  De medicatie van {1} is te laat gegeven.";
            d["You are already doing the round"] = "Je bent al bezig met de ronde";
            d["The shift is over"] = "De dienst is voorbij";
            d["Next round due at {0}"] = "Volgende ronde om {0}";
            d["This shift's medication rounds are done"] = "De medicatierondes van deze dienst zijn gedaan";
            d["You are busy ({0})"] = "Je bent bezig ({0})";
            d["No patients need medicines"] = "Geen patiënten die medicatie nodig hebben";
            d["Medication round ({0} medicines)"] = "Medicatieronde (medicatie van {0})";
            d["{0} patients  ·  check wristband, chart and tray"] = "{0} patiënten  ·  check polsbandje, toedienregistratie en bakje";
            d["Co-amoxiclav contains amoxicillin, a penicillin"] = "amoxicilline/clavulaanzuur bevat amoxicilline, een penicilline";
            d["Co-codamol is codeine plus paracetamol"] = "paracetamol/codeïne bevat codeïne";
            d["it is the very drug on the wristband"] = "dat is precies het middel op het polsbandje";
            d["The wristband says <b>{0} allergy</b>, and {1}. Hold it, tell the doctor and get an alternative prescribed."] =
                "Op het polsbandje staat <b>allergie: {0}</b>, en {1}. Niet geven, bel de arts en laat een alternatief voorschrijven.";
            d["{0} <b>{1}</b> is ten times the usual {2}: a slipped decimal point. Don't give it and don't fix it in your head - the doctor rewrites the chart."] =
                "{0} <b>{1}</b> is tien keer de gebruikelijke {2}: een verschoven komma. Niet geven en niet zelf in je hoofd corrigeren - de arts past het voorschrift aan.";
            d["{0} is bleeding. Enoxaparin thins the blood: it was put <b>on hold</b> and the chart had not caught up. Hold it and get the chart corrected."] =
                "{0} bloedt. Nadroparine (Fraxiparine) is een bloedverdunner: die is <b>gestopt</b>, maar de toedienregistratie was nog niet bijgewerkt. Niet geven en laat het voorschrift corrigeren.";
            d["Your handover notes: {0}"] = "Je overdrachtsnotities: {0}";
            d["The chart is for <b>{0}</b>, born {1}. The wristband says {2}, born {3}. Somebody else's chart: check name, date of birth and number every time."] =
                "De toedienregistratie is van <b>{0}</b>, geboren {1}. Op het polsbandje staat {2}, geboren {3}. Andermans registratie: check elke keer naam, geboortedatum en patiëntnummer.";
            d["Right patient, right drug, right dose, right route, right time. She gets her {0} on time."] =
                "Juiste patiënt, juiste middel, juiste dosis, juiste toedieningsweg, juiste tijd. Ze krijgt haar {0} op tijd.";
            d["Right patient, right drug, right dose, right route, right time. He gets his {0} on time."] =
                "Juiste patiënt, juiste middel, juiste dosis, juiste toedieningsweg, juiste tijd. Hij krijgt zijn {0} op tijd.";
            d["MEDICATION ROUND  ·  {0} MEDICINES"] = "MEDICATIERONDE  ·  MEDICATIE VAN {0}";
            d["1-3  give     F  flag a problem     ESC  hand the rest over     time stands still"] =
                "1-3  geven     F  probleem melden     ESC  rest overdragen     de tijd staat stil";
            d["Finishing the medication round"] = "Medicatieronde afmaken";
            d["{0}  You handed the rest of the {1} medication round to {2}."] = "{0}  Je hebt de rest van de medicatieronde van {1} overgedragen aan {2}.";
            d["a colleague"] = "een collega";
            d[", {0} prescribing error caught"] = ", {0} voorschrijffout onderschept";
            d[", {0} prescribing errors caught"] = ", {0} voorschrijffouten onderschept";
            d[", {0} near miss"] = ", {0} bijna-incident";
            d[", {0} near misses"] = ", {0} bijna-incidenten";
            d["{0}  {1} medication round: {2} of {3} patients right first time{4}."] = "{0}  Medicatieronde van {1}: {2} van de {3} patiënten in één keer goed{4}.";
            d["A clean round: every check done, every error stopped."] = "Een foutloze ronde: elke controle gedaan, elke fout tegengehouden.";
            d["Patient {0} of {1}  <color={2}>·  Bed {3}  ·  {4} medicines</color>"] = "Patiënt {0} van {1}  <color={2}>·  Bed {3}  ·  medicatie van {4}</color>";
            d["WRISTBAND"] = "POLSBANDJE";
            d["Born  <b>{0}</b>\nHospital no.  <b>{1}</b>"] = "Geboren  <b>{0}</b>\nPatiëntnr.  <b>{1}</b>";
            d["ALLERGY:  {0}"] = "ALLERGIE:  {0}";
            d["No known drug allergies"] = "Geen bekende geneesmiddelallergieën";
            d["Read it on the patient, not on the chart."] = "Lees het af bij de patiënt, niet in de registratie.";
            d["DRUG CHART"] = "TOEDIENREGISTRATIE";
            d["<b>{0}</b>\nBorn {1}  ·  {2}"] = "<b>{0}</b>\nGeboren {1}  ·  {2}";
            d["not recorded"] = "niet geregistreerd";
            d["none known"] = "geen bekend";
            d["<color={0}>{1}  ·  allergies: {2}</color>"] = "<color={0}>{1}  ·  allergieën: {2}</color>";
            d["<color={0}>Dose</color>  <b>{1}</b>     <color={0}>Route</color>  <b>{2}</b>\n<color={0}>Time</color>  <b>{3}</b>     <color={0}>Signed</color>  Dr. Kemal"] =
                "<color={0}>Dosis</color>  <b>{1}</b>     <color={0}>Toediening</color>  <b>{2}</b>\n<color={0}>Tijd</color>  <b>{3}</b>     <color={0}>Voorschrijver</color>  Dr. Kemal";
            d["TRAY  ·  WHAT WILL YOU GIVE?"] = "BAKJE  ·  WAT GEEF JE?";
            d["<b>The five rights</b>   patient  ·  drug  ·  dose  ·  route  ·  time\n<color={0}>Compare the wristband with the chart, then the chart with the tray. If anything does not fit, stop.</color>"] =
                "<b>De vijf juisten</b>   patiënt  ·  middel  ·  dosis  ·  toedieningsweg  ·  tijd\n<color={0}>Vergelijk het polsbandje met de toedienregistratie, dan de registratie met het bakje. Klopt er iets niet: stop.</color>";
            d["Something is wrong: stop and flag  (F)"] = "Er klopt iets niet: stoppen en melden  (F)";
            d["Esc: hand the rest of the round to a colleague"] = "Esc: draag de rest van de ronde over aan een collega";
            d["What is wrong?"] = "Wat klopt er niet?";
            d["Esc: back to the tray"] = "Esc: terug naar het bakje";
            d["Allergy clash"] = "Allergie";
            d["The dose is wrong"] = "De dosis klopt niet";
            d["This drug should be on hold"] = "Dit middel hoort gestopt te zijn";
            d["Wrong patient's chart"] = "Registratie van een andere patiënt";
            d["Given safely"] = "Veilig gegeven";
            d["You picked {0} ({1}); the chart says {2} ({3})."] = "Je pakte {0} ({1}); in de registratie staat {2} ({3}).";
            d[" And {0} clashes with the {1} allergy on the wristband."] = " En {0} botst met de allergie voor {1} op het polsbandje.";
            d["Wrong item from the tray"] = "Verkeerd middel uit het bakje";
            d[" Read the chart against the box, every time."] = " Lees de registratie elke keer af tegen het doosje.";
            d["Right instinct, wrong fix"] = "Goed gevoel, verkeerde oplossing";
            d["You gave the usual dose instead of what was written. {0}"] = "Je gaf de gebruikelijke dosis in plaats van wat er stond. {0}";
            d["This one should not have been given"] = "Deze had niet gegeven mogen worden";
            d["Nothing wrong here"] = "Hier klopte alles";
            d["Right patient, drug, dose, route and time. Stopping to ask costs a minute and never hurts anyone - but this one was fine to give."] =
                "Juiste patiënt, middel, dosis, toedieningsweg en tijd. Even stoppen en vragen kost een minuut en schaadt niemand - maar deze kon gewoon gegeven worden.";
            d["Caught it"] = "Onderschept";
            d["Right to stop"] = "Terecht gestopt";
            d["Stopping was the right call, but look again: {0}"] = "Stoppen was terecht, maar kijk nog eens: {0}";
            d["Caught: {0} for {1}"] = "Onderschept: {0} bij {1}";
            d["the second checker"] = "de tweede controleur";
            d["{0}  Medication round: {1} for {2} - caught by {3} at the second check."] = "{0}  Medicatieronde: {1} bij {2} - onderschept door {3} bij de dubbele controle.";
            d["Near miss: {0} stopped it at the second check"] = "Bijna-incident: {0} hield het tegen bij de dubbele controle";
            d["an allergy clash"] = "een allergie";
            d["a tenfold dose"] = "een tienvoudige dosis";
            d["a drug that was on hold"] = "een gestopt middel";
            d["the wrong patient's chart"] = "de registratie van een andere patiënt";
            d["the wrong item"] = "het verkeerde middel";
            d["Finish the round  (Enter)"] = "Ronde afronden  (Enter)";
            d["Next patient  (Enter)"] = "Volgende patiënt  (Enter)";
            d["Round complete"] = "Ronde klaar";
            d["<color={0}>{1} of {2}</color> right first time"] = "<color={0}>{1} van de {2}</color> in één keer goed";
            d["{0} of {1} prescribing error stopped before it reached a patient."] = "{0} van {1} voorschrijffout tegengehouden voordat die bij een patiënt kwam.";
            d["{0} of {1} prescribing errors stopped before they reached a patient."] = "{0} van de {1} voorschrijffouten tegengehouden voordat ze bij een patiënt kwamen.";
            d["No errors on the charts tonight."] = "Vannacht geen fouten in de toedienregistratie.";
            d["<b>Bed {0}  {1}</b>   <color={2}>{3}  ·  {4}</color>"] = "<b>Bed {0}  {1}</b>   <color={2}>{3}  ·  {4}</color>";
            d["fine to give"] = "kon gegeven worden";
            d["The second check by a colleague is a safety net, not the plan. Every stop you make protects someone who is asleep."] =
                "De dubbele controle door een collega is een vangnet, geen plan. Elke keer dat je stopt, bescherm je iemand die ligt te slapen.";
            d["Back to the ward  (Enter)  ·  {0} min"] = "Terug naar de afdeling  (Enter)  ·  {0} min";
            d["Medication rounds: {0} of {1} doses checked right first time."] = "Medicatierondes: {0} van de {1} toedieningen in één keer goed gecontroleerd.";
            d["You stopped {0} prescribing error before it reached a patient."] = "Je hield {0} voorschrijffout tegen voordat die bij een patiënt kwam.";
            d["You stopped {0} prescribing errors before they reached a patient."] = "Je hield {0} voorschrijffouten tegen voordat ze bij een patiënt kwamen.";
            d["{0} medication near miss was only caught at the second check."] = "{0} bijna-incident met medicatie werd pas bij de dubbele controle onderschept.";
            d["{0} medication near misses were only caught at the second check."] = "{0} bijna-incidenten met medicatie werden pas bij de dubbele controle onderschept.";
        }

        // Drug names, routes, allergens and month abbreviations (kept in English in MedRound's data, translated where shown).
        static void AddExtrasMedData(Dictionary<string, string> d)
        {
            d["Clarithromycin"] = "Claritromycine";
            d["Co-amoxiclav"] = "Amoxicilline/clavulaanzuur";
            d["Ceftriaxone"] = "Ceftriaxon";
            d["Omeprazole"] = "Omeprazol";
            d["Ondansetron"] = "Ondansetron";
            d["Paracetamol"] = "Paracetamol";
            d["Zopiclone"] = "Zopiclon";
            d["Salbutamol"] = "Salbutamol";
            d["Furosemide"] = "Furosemide";
            d["Spironolactone"] = "Spironolacton";
            d["Morphine"] = "Morfine";
            d["Midazolam"] = "Midazolam";
            d["Clopidogrel"] = "Clopidogrel";
            d["Aspirin"] = "Acetylsalicylzuur";
            d["GTN spray"] = "Nitroglycerinespray";
            d["Ibuprofen"] = "Ibuprofen";
            d["Co-codamol 30/500"] = "Paracetamol/codeïne 500/30";
            d["Atenolol"] = "Atenolol";
            d["Enoxaparin"] = "Nadroparine (Fraxiparine)";
            d["Heparin"] = "Heparine";
            d["Penicillin"] = "Penicilline";
            d["Codeine"] = "Codeïne";

            d["IV infusion"] = "i.v. infuus";
            d["IV injection"] = "i.v. injectie";
            d["oral tablet"] = "tablet, oraal";
            d["oral tablets"] = "tabletten, oraal";
            d["oral capsule"] = "capsule, oraal";
            d["oral"] = "oraal";
            d["nebuliser, air-driven"] = "vernevelaar, op perslucht";
            d["nebuliser, oxygen 8 L/min"] = "vernevelaar, op zuurstof 8 L/min";
            d["inhaler"] = "inhalator";
            d["subcutaneous"] = "subcutaan";
            d["dispersible tablet"] = "dispergeerbare tablet";
            d["under the tongue"] = "onder de tong";

            d["Jan"] = "jan";
            d["Feb"] = "feb";
            d["Mar"] = "mrt";
            d["Apr"] = "apr";
            d["May"] = "mei";
            d["Jun"] = "jun";
            d["Jul"] = "jul";
            d["Aug"] = "aug";
            d["Sep"] = "sep";
            d["Oct"] = "okt";
            d["Nov"] = "nov";
            d["Dec"] = "dec";
        }

        // ------------------------------------------------------------------ World/TeamBreaks.cs
        static void AddExtrasTeamBreaks(Dictionary<string, string> d)
        {
            d["On break"] = "Met pauze";
            d[" and "] = " en ";
            d["Not on the ward"] = "Niet op de afdeling";
            d["On break until {0}"] = "Met pauze tot {0}";
            d["One at a time: {0} is on break until {1}"] = "Eén tegelijk: {0} is met pauze tot {1}";
            d["You already had a break at {0}"] = "Je had al pauze om {0}";
            d["{0} already had a break at {1}"] = "{0} had al pauze om {1}";
            d["Too early: let the ward settle first"] = "Te vroeg: laat de afdeling eerst tot rust komen";
            d["Too late: {0} is nearly here"] = "Te laat: {0} is er bijna";
            d["Not now: the ward needs everyone (emergency, alarm or bells ringing)"] = "Nu niet: de afdeling heeft iedereen nodig (spoed, alarm of bellen)";
            d["A registered nurse must hold the bleep while you are off the ward"] = "Een verpleegkundige moet je pieper overnemen terwijl je van de afdeling bent";
            d["Nobody else would be left on the floor with you"] = "Dan staat er verder niemand meer met je op de afdeling";
            d["{0} holds the bleep. Thirty minutes off your feet."] = "{0} neemt je pieper over. Een halfuur van je benen af, bakkie koffie erbij.";
            d["A colleague holds the bleep. Thirty minutes off your feet."] = "Een collega neemt je pieper over. Een halfuur van je benen af, bakkie koffie erbij.";
            d["{0}  You took a 30-minute break; {1} held the bleep."] = "{0}  Je nam een halfuur pauze; {1} had je pieper.";
            d["{0}  You took a 30-minute break."] = "{0}  Je nam een halfuur pauze.";
            d["{0} goes for a 30-minute break. Back at {1}."] = "{0} gaat een halfuur pauze nemen. Om {1} terug.";
            d["{0}  You sent {1} on a 30-minute break."] = "{0}  Je stuurde {1} een halfuur met pauze.";
            d["{0} hasn't had a break yet. Send them from the ward computer, one at a time, before {1}."] =
                "{0} heeft nog geen pauze gehad. Stuur iemand via de afdelingscomputer met pauze, één tegelijk, vóór {1}.";
            d["{0} haven't had a break yet. Send them from the ward computer, one at a time, before {1}."] =
                "{0} hebben nog geen pauze gehad. Stuur ze via de afdelingscomputer met pauze, één tegelijk, vóór {1}.";
            d["{0}  {1} has worked five hours without a break."] = "{0}  {1} werkt al vijf uur zonder pauze.";
            d["{0} has had no break all night. It shows."] = "{0} heeft de hele nacht geen pauze gehad. Dat is te merken.";
            d["{0} have had no break all night. It shows."] = "{0} hebben de hele nacht geen pauze gehad. Dat is te merken.";
            d["{0}  Everyone on the team had a proper break before {1}."] = "{0}  Iedereen in het team had vóór {1} een echte pauze.";
            d["Back from your break. The ward looks a little sharper."] = "Terug van je pauze. De afdeling ziet er net wat scherper uit.";
            d["{0} is back from break, with some colour in their face."] = "{0} is terug van pauze, met weer wat kleur op de wangen.";
            d["Your break was cut short after {0} min. It doesn't count as a break."] = "Je pauze werd na {0} min afgebroken. Dat telt niet als pauze.";
            d["{0}'s break was cut short after {1} min. It doesn't count as a break."] = "De pauze van {0} werd na {1} min afgebroken. Dat telt niet als pauze.";
            d["{0}  Your break was cut short after {1} minutes."] = "{0}  Je pauze werd na {1} minuten afgebroken.";
            d["{0}  {1}'s break was cut short after {2} minutes."] = "{0}  De pauze van {1} werd na {2} minuten afgebroken.";
            d["You are on break until {0}"] = "Je bent met pauze tot {0}";
            d["{0} is on break until {1}"] = "{0} is met pauze tot {1}";
            d["{0} of {1} on duty have had a break  ·  one at a time, 30 min"] = "{0} van de {1} in dienst hebben pauze gehad  ·  één tegelijk, 30 min";
            d["Team breaks"] = "Pauzes team";
            d["Ward computer"] = "Afdelingscomputer";
            d["Everyone needs 30 minutes off the ward. One at a time, and not while the ward is in trouble. Plan them before {0}."] =
                "Iedereen heeft een halfuur pauze nodig, even weg van de afdeling voor een bakkie koffie. Eén tegelijk, en niet als het op de afdeling misgaat. Plan ze vóór {0}.";
            d["tiredness {0}%"] = "vermoeidheid {0}%";
            d["{0}  <size=70%><color={1}>break taken</color></size>"] = "{0}  <size=70%><color={1}>pauze gehad</color></size>";
            d["Send {0} on a 30-min break"] = "Stuur {0} een halfuur met pauze";
            d["Back rested in half an hour"] = "Over een halfuur uitgerust terug";
            d["You  <size=70%><color={0}>break taken</color></size>"] = "Jij  <size=70%><color={0}>pauze gehad</color></size>";
            d["Take your own 30-min break"] = "Neem zelf een halfuur pauze";
            d["A nurse holds the bleep; time runs fast"] = "Een verpleegkundige neemt je pieper over; de tijd gaat snel";
            d["Back"] = "Terug";
            d["You worked alone tonight."] = "Je werkte vannacht alleen.";
            d[" You took one too."] = " Jij nam er zelf ook een.";
            d["Nobody on the team had a break tonight.{0}"] = "Niemand in het team had vannacht pauze.{0}";
            d["Breaks: {0} got a proper break.{1}"] = "Pauzes: echte pauze voor {0}.{1}";
            d["Breaks: {0} got a proper break; {1} worked the night without one.{2}"] = "Pauzes: echte pauze voor {0}; zonder pauze de nacht door: {1}.{2}";
        }
    }
}
