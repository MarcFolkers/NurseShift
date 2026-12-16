using System.Collections.Generic;

namespace NurseShift
{
    public static partial class L
    {
        // Model, ShiftSim, Ward, Pacer, GameBootstrap (+ enum names shown to players)
        static partial void AddCore(Dictionary<string, string> d)
        {
            AddCoreEnums(d);
            AddCoreModel(d);
            AddCoreSim(d);
            AddCoreTelemetry(d);
            AddCoreBootstrap(d);
        }

        static void AddCoreEnums(Dictionary<string, string> d)
        {
            // Avpu
            d["Alert"] = "Alert";
            d["Confused"] = "Verward";
            d["Voice"] = "Reageert op aanspreken";
            d["Pain"] = "Reageert op pijn";
            d["Unresponsive"] = "Reageert niet";
            // Condition
            d["Sepsis"] = "Sepsis";
            d["GIBleed"] = "Maagbloeding";
            d["HipDelirium"] = "Heupfractuur met delier";
            d["COPD"] = "COPD";
            d["HeartFailure"] = "Hartfalen";
            d["Palliative"] = "Palliatief";
            d["ChestPain"] = "Pijn op de borst";
            // TaskKind
            d["Observe"] = "Controles";
            d["Comfort"] = "Comfortzorg";
            d["Escalate"] = "Opschalen";
            d["Treat"] = "Behandelen";
            d["Sitter"] = "Waken";
            d["Busy"] = "Bezig";
            // Role
            d["Charge"] = "Dienstdoende senior";
            d["Nurse"] = "Verpleegkundige";
            d["HCA"] = "Zorgassistent";
            d["Agency"] = "Uitzendkracht";
            d["Float"] = "Flexpool";
            // TeleArtefact
            d["None"] = "Geen";
            d["Motion"] = "Beweging";
            d["ProbeOff"] = "Sensor los";
            // Difficulty
            d["Calm"] = "Rustig";
            d["Normal"] = "Normaal";
            d["Winter"] = "Winter";
            // ShiftSim.Outcome
            d["Recovering"] = "Herstelt";
            d["Improving"] = "Gaat vooruit";
            d["Unstable"] = "Instabiel";
            d["ICU"] = "IC";
            d["Died"] = "Overleden";
            d["PeacefulDeath"] = "Rustig overleden";
            d["DistressedDeath"] = "Onrustig overleden";
            d["Fell"] = "Gevallen";
            // TimeOfDay
            d["Night"] = "Nacht";
            d["Day"] = "Dag";
            // AmbientKind
            d["Cleaner"] = "Schoonmaker";
            d["Porter"] = "Vervoersdienst";
            d["SiteManager"] = "Nachtcoördinator";
            d["Physio"] = "Fysiotherapeut";
            d["Pharmacist"] = "Apotheker";
            d["Doctor"] = "Arts";
            // MedRound.Problem
            d["Allergy"] = "Allergie";
            d["Dose"] = "Dosis";
            d["OnHold"] = "Gestopt";
            d["WrongPatient"] = "Verkeerde patiënt";
        }

        static void AddCoreModel(Dictionary<string, string> d)
        {
            d["EMERGENCY - call the rapid response team"] = "SPOED - bel het SIT";
            d["URGENT - doctor review within the hour"] = "URGENT - arts binnen het uur aan bed";
            d["Increase observations, inform nurse in charge"] = "Vaker controleren, meld het bij de dienstdoende senior";
            d["Routine ward care"] = "Gewone zorg op de afdeling";

            d["Calm night"] = "Rustige nacht";
            d["Winter pressure"] = "Winterdrukte";

            d["BAY A"] = "ZAAL A";
            d["SR 1"] = "EK 1";
            d["SR 2"] = "EK 2";
            d["BAY 7"] = "ZAAL 7";
        }

        static void AddCoreSim(Dictionary<string, string> d)
        {
            d["the late shift"] = "de late dienst";
            d["the day team"] = "de dagdienst";

            d["You"] = "Jij";
            d["Charge nurse"] = "Dienstdoende senior";
            d["Senior nurse"] = "Senior verpleegkundige";
            d["Nurse, 4 months qualified"] = "Verpleegkundige, 4 maanden gediplomeerd";
            d["Healthcare assistant"] = "Zorgassistent";

            d["Urinary tract infection"] = "Urineweginfectie";
            d["Admitted this afternoon with a UTI. Oral antibiotics started."] = "Vanmiddag opgenomen met een urineweginfectie. Gestart met antibiotica per os.";
            d["Daughter phoned: 'Mum is not herself tonight.' Last obs {0} were borderline."] = "Dochter belde: 'Mam is zichzelf niet vanavond.' Laatste controles om {0} waren grenswaardig.";
            d["IV antibiotics and fluid bolus (sepsis six)"] = "IV-antibiotica en vochtbolus (sepsisbundel)";
            d["Sepsis bundle given: IV antibiotics, fluids, lactate"] = "Sepsisbundel gegeven: IV-antibiotica, vocht, lactaat";

            d["Upper GI bleed, on anticoagulants"] = "Hoge GI-bloeding, gebruikt antistolling";
            d["Came in with black stools. Endoscopy planned tomorrow."] = "Binnengekomen met zwarte ontlasting. Morgen gastroscopie gepland.";
            d["Enoxaparin is ON HOLD because of the bleed. The chart still shows the 22:00 dose."] = "Enoxaparine is GESTOPT vanwege de bloeding. Op de toedienlijst staat de dosis van 22:00 nog.";
            d["Blood transfusion and urgent endoscopy referral"] = "Bloedtransfusie en spoedverwijzing voor gastroscopie";
            d["Two units of blood running, gastro team informed"] = "Twee zakjes bloed lopen, MDL-arts ingelicht";

            d["Hip fracture, day 2 after surgery"] = "Heupfractuur, dag 2 na de operatie";
            d["New hip after a fall at home. Lives alone, very independent."] = "Nieuwe heup na een val thuis. Woont alleen, erg zelfstandig.";
            d["Gets confused after dark (delirium). High falls risk. Pain makes it worse."] = "Raakt verward als het donker wordt (delier). Hoog valrisico. Pijn maakt het erger.";
            d["Regular pain relief and delirium care plan"] = "Vaste pijnstilling en delierzorgplan";
            d["Pain relief given, glasses and hearing aid in, lights low"] = "Pijnstilling gegeven, bril op en gehoorapparaat in, licht gedimd";

            d["COPD flare-up"] = "COPD-exacerbatie";
            d["Long-term lung disease, chest infection. Nebulisers 4-hourly."] = "Chronische longziekte, luchtweginfectie. Vernevelen om de 4 uur.";
            d["CO2 retainer! Target saturation 88-92%. Too much oxygen will make him drowsy."] = "CO2-stapelaar! Streefsaturatie 88-92%. Te veel zuurstof maakt hem suf.";
            d["Controlled oxygen (venturi 28%), nebulisers, steroids"] = "Gedoseerde zuurstof (venturi 28%), vernevelen, prednison";
            d["Venturi oxygen at 28%, nebuliser given, sitting upright"] = "Venturimasker op 28%, verneveld, rechtop gezet";

            d["Heart failure, fluid on the lungs"] = "Hartfalen, vocht achter de longen";
            d["Swollen legs, short of breath when lying flat."] = "Dikke benen, kortademig als ze plat ligt.";
            d["Missed her evening water tablet (furosemide) - was off the ward for a scan."] = "Heeft haar plaspil van vanavond (furosemide) gemist - was van de afdeling voor een scan.";
            d["IV furosemide, sit upright, fluid balance"] = "Furosemide IV, rechtop zitten, vochtbalans";
            d["IV furosemide given, propped upright, catheter for fluid balance"] = "Furosemide IV gegeven, rechtop gezet, katheter voor de vochtbalans";

            d["Lung cancer, end of life care"] = "Longkanker, terminale fase";
            d["Comfort care only. DNACPR in place."] = "Alleen comfortzorg. NR-beleid afgesproken.";
            d["Likely to die tonight or tomorrow. Daughter Anna is driving from Groningen."] = "Overlijdt waarschijnlijk vannacht of morgen. Dochter Anna rijdt vanuit Groningen hierheen.";
            d["Anticipatory medicines for pain, breathlessness and agitation"] = "Zo-nodigmedicatie voor pijn, benauwdheid en onrust";
            d["Syringe driver started, mouth care, repositioned"] = "Pompje (subcutaan) gestart, mondzorg, wisselligging";

            d["{0}  You take charge of Ward 4B: 6 patients, 3 colleagues, 1 doctor for the whole hospital."] = "{0}  Jij hebt de leiding over Afdeling 4B: 6 patiënten, 3 collega's, 1 arts voor het hele ziekenhuis.";
            d["Mouth care, repositioning, hand holding"] = "Mondzorg, wisselligging, een hand vasthouden";
            d["Answer call bell, reposition, reassure"] = "Bel beantwoorden, anders neerleggen, geruststellen";

            d["Taking obs"] = "Controles doen";
            d["Comfort care"] = "Comfortzorg";
            d["Calling doctor"] = "Arts bellen";
            d["Giving treatment"] = "Behandeling geven";
            d["Sitting with"] = "Waakt bij";

            d["Pick a team member first"] = "Kies eerst iemand uit je team";
            d["{0} is not on the ward"] = "{0} is niet op de afdeling";
            d["{0} is busy ({1})"] = "{0} is bezig ({1})";
            d["{0} is a {1} and can't do that"] = "{0} is {1} en mag dat niet doen";
            d["This patient is no longer on the ward"] = "Deze patiënt ligt niet meer op de afdeling";
            d["No treatment prescribed yet - escalate to the doctor first"] = "Nog geen behandeling voorgeschreven - schaal eerst op naar de arts";
            d["Treatment already given"] = "Behandeling al gegeven";
            d["The doctor is already on the way"] = "De arts is al onderweg";
            d["The doctor has already reviewed this patient"] = "De arts heeft deze patiënt al gezien";
            d["Someone is already doing that"] = "Daar is al iemand mee bezig";

            d["You answer {0}'s bell"] = "Jij beantwoordt de bel van {0}";
            d["{0} answers {1}'s bell"] = "{0} beantwoordt de bel van {1}";
            d["{0}: obs for {1} - NEWS {2}"] = "{0}: controles bij {1} - NEWS {2}";
            d["{0} settled {1}"] = "{0} heeft {1} tot rust gebracht";
            d["{0} finished sitting with {1}"] = "{0} is klaar met waken bij {1}";
            d["Rapid response team is running to {0}"] = "Het SIT rent naar {0}";
            d["{0}  Rapid response team called for {1} (NEWS {2})."] = "{0}  SIT opgeroepen voor {1} (NEWS {2}).";
            d["Dr. Kemal will review {0} around {1}"] = "Dr. Kemal komt rond {1} bij {0} kijken";
            d["{0}  Escalated {1} to Dr. Kemal{2}."] = "{0}  {1} opgeschaald naar dokter Kemal{2}.";
            d["Rapid response team stabilised {0}"] = "Het SIT heeft {0} gestabiliseerd";
            d["Dr. Kemal reviewed {0}: {1}"] = "Dr. Kemal heeft {0} gezien: {1}";
            d["{0}  {1} nearly gave {2} the wrong dose. Exhaustion. Caught at the bedside."] = "{0}  {1} gaf {2} bijna de verkeerde dosis. Uitputting. Aan bed nog net opgemerkt.";
            d["Near miss: {0} is exhausted and nearly gave the wrong dose"] = "Bijna-incident: {0} is uitgeput en gaf bijna de verkeerde dosis";
            d["{0}  {1}: {2}."] = "{0}  {1}: {2}.";
            d["{0}: {1}"] = "{0}: {1}";
            d["Call bell - {0}"] = "Bel - {0}";
            d["{0}  {1}'s call bell rang for 45 minutes before anyone came."] = "{0}  De bel van {1} ging 45 minuten voordat er iemand kwam.";
            d["{0}  {1} climbed out of bed and fell. Her new hip dislocated."] = "{0}  {1} klom uit bed en viel. Haar nieuwe heup is uit de kom.";
            d["{0} has fallen!"] = "{0} is gevallen!";
            d["{0} ({1}) has arrived on the ward"] = "{0} ({1}) is op de afdeling aangekomen";
            d["{0} has left the ward"] = "{0} heeft de afdeling verlaten";

            d["her"] = "haar";
            d["his"] = "zijn";
        }

        static void AddCoreTelemetry(Dictionary<string, string> d)
        {
            d["Central monitor  ·  Bed {0} {1}: VF - CARDIAC ARREST"] = "Centrale monitor  ·  Bed {0} {1}: VF - REANIMATIE";
            d["{0}  The central monitor showed {1}'s arrest the moment it happened."] = "{0}  De centrale monitor liet de circulatiestilstand van {1} zien op het moment zelf.";
            d["Already on telemetry"] = "Ligt al aan de telemetrie";
            d["Not now - this is an arrest"] = "Niet nu - dit is een reanimatie";
            d["All {0} telemetry boxes are in use - take one off another patient first"] = "Alle {0} telemetriekastjes zijn in gebruik - haal er eerst een bij een andere patiënt af";
            d["You are busy ({0})"] = "Je bent bezig ({0})";
            d["Good fit: chest pain needs a continuous ECG"] = "Goede keus: pijn op de borst vraagt om continu ECG";
            d["Good fit: heart rate and saturation drift as fluid builds up"] = "Goede keus: hartslag en saturatie verlopen als het vocht oploopt";
            d["Good fit: a rising pulse and breathing rate come first"] = "Goede keus: een stijgende pols en ademfrequentie komen het eerst";
            d["Good fit: a climbing heart rate is the first sign of a re-bleed"] = "Goede keus: een oplopende hartslag is het eerste teken van een nabloeding";
            d["Limited use: abnormal numbers at baseline mean nuisance alarms"] = "Beperkt nut: afwijkende waarden in rust geven loze alarmen";
            d["Risky: a confused patient may pull the wires off"] = "Riskant: een verwarde patiënt trekt de draden er misschien af";
            d["Not appropriate: comfort care only, alarms add nothing"] = "Niet passend: alleen comfortzorg, alarmen voegen niets toe";
            d["Continuous heart rate, saturation and breathing rate"] = "Continu hartslag, saturatie en ademfrequentie";
            d["Attaching telemetry - {0}"] = "Telemetrie aansluiten - {0}";
            d["{0}  {1} put on cardiac telemetry."] = "{0}  {1} aangesloten op hartbewaking (telemetrie).";
            d["Good call: {0} is exactly who telemetry is for."] = "Goed gezien: telemetrie is precies voor iemand als {0}.";
            d["{0} is dying. Stickers, wires and alarms will not change that - comfort and company are {1} monitoring now."] = "{0} gaat sterven. Plakkers, draden en alarmen veranderen daar niets aan - comfort en gezelschap zijn nu {1} bewaking.";
            d["{0}  {1}, on end of life care, was put on a heart monitor."] = "{0}  {1}, in de terminale fase, werd aan een hartmonitor gelegd.";
            d["Careful: {0} is confused at night and may pull the leads off."] = "Let op: {0} is 's nachts verward en trekt de draden er misschien af.";
            d["{0} breathes fast and saturates low at baseline. Expect the monitor to complain."] = "{0} ademt in rust snel en satureert laag. Reken op een mopperende monitor.";
            d["Removing telemetry - {0}"] = "Telemetrie afkoppelen - {0}";
            d["Wires off. {0} rests a little easier."] = "Draden eraf. {0} ligt wat rustiger.";
            d["Telemetry box back in the dock ({0} of {1} free)."] = "Telemetriekastje terug in de lader ({0} van {1} vrij).";
            d["{0}  Telemetry removed from {1}."] = "{0}  Telemetrie bij {1} afgekoppeld.";
            d["Reattaching leads - {0}"] = "Draden opnieuw aansluiten - {0}";
            d["New stickers on. Without someone with her, {0} may pull them off again."] = "Nieuwe plakkers erop. Zonder iemand bij haar trekt {0} ze er misschien weer af.";
            d["HR {0}"] = "HF {0}";
            d["RR {0}"] = "AF {0}";
            d["Central monitor  ·  Bed {0}: LEADS OFF - {1} has pulled the wires off"] = "Centrale monitor  ·  Bed {0}: DRADEN LOS - {1} heeft de draden eraf getrokken";
            d["{0}  {1} pulled the telemetry leads off."] = "{0}  {1} trok de telemetriedraden eraf.";
            d["{0}  The monitor keeps crying wolf. The team starts to tune it out."] = "{0}  De monitor geeft steeds loos alarm. Het team begint het weg te filteren.";
            d["{0}  Telemetry alarm: {1}, {2}."] = "{0}  Telemetriealarm: {1}, {2}.";
            d["Central monitor  ·  Bed {0} {1}: {2}"] = "Centrale monitor  ·  Bed {0} {1}: {2}";
            d["Monitor advisory  ·  Bed {0} {1}: {2}"] = "Monitorwaarschuwing  ·  Bed {0} {1}: {2}";
            d["Central monitor  ·  Bed {0} {1} is still alarming"] = "Centrale monitor  ·  Bed {0} {1} alarmeert nog steeds";
            d["{0}  {1}'s monitor alarmed for 30 minutes before anyone went to look."] = "{0}  De monitor van {1} alarmeerde 30 minuten voordat iemand ging kijken.";
            d["the finger probe had slipped off"] = "de vingersensor was eraf gegleden";
            d["the trace was just movement"] = "het signaal was gewoon beweging";
            d["{0} is fine - {1}. A false alarm."] = "Met {0} gaat het goed - {1}. Loos alarm.";
            d["{0}  Telemetry caught {1}'s deterioration early; someone was at the bedside within {2} min."] = "{0}  De telemetrie zag de achteruitgang van {1} vroeg; binnen {2} min stond er iemand aan bed.";
            d["Caught early: the monitor warned you before {0} crashed."] = "Op tijd gezien: de monitor waarschuwde je voordat {0} onderuitging.";
            d["Nobody was on telemetry tonight."] = "Er lag vannacht niemand aan de telemetrie.";
            d["Telemetry was used {0} time ({1} boxes on the ward)."] = "Telemetrie is {0} keer gebruikt ({1} kastjes op de afdeling).";
            d["Telemetry was used {0} times ({1} boxes on the ward)."] = "Telemetrie is {0} keer gebruikt ({1} kastjes op de afdeling).";
            d["The monitor caught {0} deterioration early, and someone went straight to the bedside."] = "De monitor zag {0} keer een achteruitgang vroeg, en er ging meteen iemand naar het bed.";
            d["The monitor caught {0} deteriorations early, and someone went straight to the bedside."] = "De monitor zag {0} keer achteruitgang vroeg, en er ging meteen iemand naar het bed.";
            d["{0} {1}, {2} {3} from movement or a loose probe."] = "{0} {1}, {2} {3} door beweging of een losse sensor.";
            d["real alarm"] = "echt alarm";
            d["real alarms"] = "echte alarmen";
            d["false alarm"] = "loos alarm";
            d["false alarms"] = "loze alarmen";
            d["{0} alarm rang for half an hour before anyone looked."] = "{0} alarm ging een half uur af voordat iemand ging kijken.";
            d["{0} alarms rang for half an hour before anyone looked."] = "{0} alarmen gingen een half uur af voordat iemand ging kijken.";
            d["Leads were pulled off {0} time by a confused patient."] = "Een verwarde patiënt trok {0} keer de draden eraf.";
            d["Leads were pulled off {0} times by a confused patient."] = "Een verwarde patiënt trok {0} keer de draden eraf.";
            d["The monitor showed an arrest the second it happened."] = "De monitor liet een circulatiestilstand zien op de seconde dat die gebeurde.";
            d["A dying patient spent part of their last night wired to a monitor."] = "Een stervende patiënt lag een deel van de laatste nacht aan een monitor vast.";
        }

        static void AddCoreBootstrap(Dictionary<string, string> d)
        {
            d["Sound settings"] = "Geluid";
            d["LANGUAGE  ·  change"] = "TAAL  ·  wijzigen";
            d["Sound muted (M)"] = "Geluid uit (M)";
            d["Sound on (M)"] = "Geluid aan (M)";
            d["TIME PASSES WHILE YOU WORK"] = "DE TIJD LOOPT DOOR TERWIJL JE WERKT";
            d["Waiting at the station  ·  until {0}"] = "Wachten bij de balie  ·  tot {0}";
            d["WAITING  -  ESC TO STOP"] = "WACHTEN  -  ESC OM TE STOPPEN";
            d["Walk the ward with WASD. Press E at a bed, Tab for the ward board."] = "Loop over de afdeling met WASD. Druk E bij een bed, Tab voor het afdelingsbord.";
            d["You wait at the station until {0}. Anything urgent will stop the wait."] = "Je wacht bij de balie tot {0}. Bij iets dringends stopt het wachten.";
            d["Resp rate"] = "Ademfrequentie";
            d["  (scale 2)"] = "  (schaal 2)";
            d["Oxygen"] = "Zuurstof";
            d["on oxygen"] = "met zuurstof";
            d["room air"] = "kamerlucht";
            d["Systolic BP"] = "Systolische bloeddruk";
            d["Pulse"] = "Pols";
            d["Conscious"] = "Bewustzijn";
            d["Temperature"] = "Temperatuur";
            d["Phone the doctor now (SBAR)"] = "Bel nu de arts (SBAR)";
            d["4 min on the phone"] = "4 min aan de telefoon";
            d["Pull the emergency buzzer: rapid response"] = "Trek aan de noodbel: SIT";
            d["The team runs to this bed now"] = "Het team rent nu naar dit bed";
            d["Back to the ward"] = "Terug naar de afdeling";
            d["Observations  ·  {0}"] = "Controles  ·  {0}";
        }
    }
}
