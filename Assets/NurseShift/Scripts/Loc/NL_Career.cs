using System.Collections.Generic;

namespace NurseShift
{
    // Dutch texts for the career (Campaign.cs, UI/CampaignUI.cs, Records.cs).
    public static partial class L
    {
        static partial void AddCareer(Dictionary<string, string> d)
        {
            AddCareerCore(d);
            AddCareerNights(d);
            AddCareerShop(d);
            AddCareerRoster(d);
            AddCareerStory(d);
            AddCareerUI(d);
            AddCareerRecords(d);
        }

        // ------------------------------------------------------------------ Campaign: ranks, budget, misc
        static void AddCareerCore(Dictionary<string, string> d)
        {
            d["Booked"] = "Geboekt";
            d["Max level"] = "Max. niveau";
            d["Owned"] = "In bezit";
            d["Not enough budget"] = "Te weinig budget";

            d["Matron material"] = "Afdelingshoofd in de dop";
            d["Ward sister"] = "Senior verpleegkundige";
            d["Charge nurse"] = "Coördinerend verpleegkundige";
            d["Staff nurse"] = "Verpleegkundige";
            d["Student nurse"] = "Student-verpleegkundige";
            d["Matron"] = "Afdelingshoofd";

            d["Nurse, growing into the job"] = "Verpleegkundige, groeit in haar rol";
            d["Off sick tonight"] = "Vannacht ziek gemeld";
            d["Agency nurse, from 01:00"] = "Uitzendkracht, vanaf 01:00";
            d["Bank HCA (booked)"] = "Flexpool-zorgassistent (geboekt)";
            d["Arrived from ED at 22:30 because there was nowhere else."] = "Om 22:30 van de SEH gekomen, omdat er nergens anders plek was.";
            d["23:00  Night {0} of {1}, {2}: {3}. You take charge of Ward 4B: {4} patients."] = "23:00  Nacht {0} van {1}, {2}: {3}. Jij coördineert vannacht Afdeling 4B: {4} patiënten.";
            d["the family"] = "de familie";

            d["Night shift allowance<pos=70%>{0}"] = "Nachttoeslag (ORT)<pos=70%>{0}";
            d["Scores ({0:0.#} + {1:0.#} + {2:0.#}) x 10<pos=70%>{3}"] = "Scores ({0:0.#} + {1:0.#} + {2:0.#}) x 10<pos=70%>{3}";
            d["{0} star x 20<pos=70%>{1}"] = "{0} ster x 20<pos=70%>{1}";
            d["{0} stars x 20<pos=70%>{1}"] = "{0} sterren x 20<pos=70%>{1}";
            d["Inspection passed<pos=70%>{0}"] = "IGJ-bezoek goed doorstaan<pos=70%>{0}";
            d["Inspection failed<pos=70%>{0}"] = "IGJ-bezoek niet goed doorstaan<pos=70%>{0}";
            d["Manager's trust ({0}/10) x 5<pos=70%>{1}"] = "Vertrouwen teamleider ({0}/10) x 5<pos=70%>{1}";
            d["New badges x 15<pos=70%>{0}"] = "Nieuwe badges x 15<pos=70%>{0}";
            d["Already paid for this night<pos=70%>-{0}"] = "Al uitbetaald voor deze nacht<pos=70%>-{0}";

            d["Bed-exit alarm: {0} is trying to get up"] = "Uitstapalarm: {0} probeert op te staan";
            d["{0}  The bed-exit alarm went off for {1}. Someone got there in time."] = "{0}  Het uitstapalarm ging af bij {1}. Er was op tijd iemand bij.";

            // ending titles and paragraphs (each line of the stored English ending is a key)
            d["The leadership programme"] = "Het leiderschapstraject";
            d["Night charge nurse"] = "Vaste nachtcoördinator";
            d["A conversation with HR"] = "Een gesprek met HR";
            d["Another week with a mentor"] = "Nog een week met een werkbegeleider";
            d["Monday, 09:00. Marieke closes the door and smiles. \"The day team asks for you by name. The inspector wrote two pages about your ward. I've put you forward for the leadership programme - matron one day, if you want it.\""] =
                "Maandag, 09:00. Marieke doet de deur dicht en glimlacht. \"De dagdienst vraagt naar jou, bij naam. De inspecteur van de IGJ schreef twee kantjes over jouw afdeling. Ik heb je voorgedragen voor het leiderschapstraject. Afdelingshoofd, ooit, als je dat wilt.\"";
            d["Monday, 09:00. \"It wasn't perfect,\" Marieke says, \"and it never is. But you kept them safe and you kept your team. The night charge post is yours if you want it.\""] =
                "Maandag, 09:00. \"Het was niet perfect,\" zegt Marieke, \"en dat is het nooit. Maar je patiënten waren veilig en je team bleef overeind. De vaste plek als nachtcoördinator is van jou, als je wilt.\"";
            d["Monday, 09:00. There is someone from HR in Marieke's office. The Bakker drug chart is on the table between them."] =
                "Maandag, 09:00. Er zit iemand van HR in Marieke's kantoor. De toedienlijst van dhr. Bakker ligt tussen hen in op tafel.";
            d["Monday, 09:00. Marieke pours two coffees. \"This is the hardest job on the ward. Another week with Sam beside you, and then we'll try again. Everybody's first week looks like this.\""] =
                "Maandag, 09:00. Marieke schenkt twee bakkies koffie in. \"Dit is het zwaarste werk op de afdeling. Nog een week met Sam naast je, en dan proberen we het opnieuw. Iedereens eerste week ziet er zo uit.\"";
            d["Lina applied for the charge nurse course in spring. On her application, under 'who taught you the most', she wrote your name."] =
                "In het voorjaar schreef Lina zich in voor de opleiding tot senior verpleegkundige. Op haar aanmelding, bij 'van wie heb je het meest geleerd', schreef ze jouw naam.";
            d["Lina handed in her notice two months later. 'It's not the work,' she said. 'It's that I was always scared.'"] =
                "Twee maanden later nam Lina ontslag. 'Het ligt niet aan het werk,' zei ze. 'Ik was gewoon altijd bang.'";
            d["Lina stayed on 4B. She still checks the drug chart twice, and still asks when she's not sure. Good."] =
                "Lina bleef op 4B. Ze checkt de toedienlijst nog steeds twee keer, en vraagt het nog steeds als ze twijfelt. Mooi zo.";
            d["Mrs. Vos moved to a care home near her old farm. Ruud brought the night team a tin of biscuits and a photo of the chickens."] =
                "Mevr. Vos verhuisde naar een verpleeghuis vlak bij haar oude boerderij. Ruud bracht de nachtdienst een trommel koekjes en een foto van de kippen.";
            d["Ruud Vos's complaint about the night staff is still open. His mother never really settled."] =
                "De klacht van Ruud Vos over de nachtdienst loopt nog steeds. Zijn moeder is nooit echt tot rust gekomen.";
            d["Mrs. Vos moved to a care home. On her last morning she waved at the night team and called them all 'nurse'."] =
                "Mevr. Vos verhuisde naar een verpleeghuis. Op haar laatste ochtend zwaaide ze naar de nachtdienst en noemde ze iedereen 'zuster'.";
        }

        // ------------------------------------------------------------------ Campaign: the seven nights
        static void AddCareerNights(Dictionary<string, string> d)
        {
            d["Monday"] = "maandag";
            d["Tuesday"] = "dinsdag";
            d["Wednesday"] = "woensdag";
            d["Thursday"] = "donderdag";
            d["Friday"] = "vrijdag";
            d["Saturday"] = "zaterdag";
            d["Sunday"] = "zondag";
            d["Mon"] = "ma";
            d["Tue"] = "di";
            d["Wed"] = "wo";
            d["Thu"] = "do";
            d["Fri"] = "vr";
            d["Sat"] = "za";
            d["Sun"] = "zo";

            d["First night in charge"] = "Eerste nacht als coördinator";
            d["Six patients, three colleagues, one doctor for the whole hospital."] = "Zes patiënten, drie collega's, één arts voor het hele ziekenhuis.";
            d["The classic night: the ward exactly as Priya leaves it"] = "De klassieke nacht: de afdeling precies zoals Priya hem overdraagt";
            d["Sam, Lina and Joost are on with you"] = "Sam, Lina en Joost staan met je ingeroosterd";

            d["One down"] = "Eén man minder";
            d["Sam has called in sick. The rota hasn't noticed."] = "Sam heeft zich ziek gemeld. De planning heeft het nog niet door.";
            d["Sam is off sick: no senior nurse"] = "Sam is ziek: geen senior verpleegkundige";
            d["Agency nurse Ruth arrives at 01:00"] = "Uitzendkracht Ruth komt om 01:00";
            d["Two new admissions"] = "Twee nieuwe opnames";

            d["The Vos family"] = "De familie Vos";
            d["Mrs. Vos is getting worse after dark. Her son is on his way."] = "Mevr. Vos wordt 's avonds steeds onrustiger. Haar zoon is onderweg.";
            d["Mrs. Vos is more confused and in more pain"] = "Mevr. Vos is verwarder en heeft meer pijn";
            d["Her son Ruud will visit tonight"] = "Haar zoon Ruud komt vannacht langs";
            d["Four new admissions"] = "Vier nieuwe opnames";

            d["Winter pressure"] = "Griepgolf";
            d["Flu season. The hospital is on black alert."] = "Griepseizoen. Het ziekenhuis zit potdicht.";
            d["Every patient is sicker (+5% severity, deteriorates 20% faster)"] = "Elke patiënt is zieker (+5% ernst, gaat 20% sneller achteruit)";
            d["The corridor bay is already full at 23:00"] = "De gangbedden liggen om 23:00 al vol";
            d["ED will ask you for staff"] = "De SEH gaat je om personeel vragen";

            d["The locum"] = "De invalarts";
            d["Dr. Kemal is on leave. The locum has never seen this hospital."] = "Dr. Kemal is met verlof. De invalarts kent dit ziekenhuis niet.";
            d["Doctor reviews take about 35 minutes longer"] = "Een arts aan het bed duurt zo'n 35 minuten langer";
            d["Mr. Harris has been readmitted"] = "Dhr. Harris is heropgenomen";
            d["Phone orders from someone who doesn't know your patients"] = "Telefonische orders van iemand die je patiënten niet kent";

            d["Inspection"] = "IGJ-bezoek";
            d["An inspector will be on the ward tonight. Unannounced, of course."] = "Er loopt vannacht een inspecteur van de IGJ mee. Onaangekondigd, natuurlijk.";
            d["The inspector shadows you and talks to your team"] = "De inspecteur loopt met je mee en praat met je team";
            d["Pass: +EUR 60 and your manager's trust"] = "Goed doorstaan: +EUR 60 en het vertrouwen van je teamleider";
            d["Integrity counts double tonight"] = "Integriteit telt vannacht dubbel";

            d["A quiet night"] = "Een rustige nacht";
            d["Everyone is settled. Nothing could possibly happen."] = "Iedereen ligt er rustig bij. Wat kan er nou misgaan?";
            d["Patients deteriorate 40% slower..."] = "Patiënten gaan 40% langzamer achteruit...";
            d["...except one"] = "...op één na";
            d["The last night of your week"] = "De laatste nacht van je week";
        }

        // ------------------------------------------------------------------ Campaign: upgrades and badges
        static void AddCareerShop(Dictionary<string, string> d)
        {
            d["Bank HCA (one night)"] = "Flexpool-zorgassistent (één nacht)";
            d["Book an extra healthcare assistant for the next night only. Obs, comfort and sitting with patients."] = "Boek een extra zorgassistent, alleen voor de volgende nacht. Controles, comfortzorg en bij patiënten waken.";
            d["Telemetry box"] = "Telemetriekastje";
            d["+1 patient on continuous telemetry (heart rate and SpO2 at the station). Up to 2 extra."] = "+1 patiënt aan de telemetrie (hartslag en saturatie op de post). Maximaal 2 extra.";
            d["Rapid obs machine"] = "Snelle controlemonitor";
            d["Your team's observations take 30% less time: 10 -> 7 minutes per set."] = "Controles kosten je team 30% minder tijd: 10 -> 7 minuten per ronde.";
            d["Coffee machine"] = "Koffiemachine";
            d["A real one, in the staff room. Team morale +8% at the start of every night."] = "Een echte, in de teampost. Teammoraal +8% aan het begin van elke nacht.";
            d["Falls sensor mats"] = "Valsensormatten";
            d["Falls risk builds 0.035 per hour slower (a calm patient's risk barely rises)."] = "Valrisico stijgt 0.035 per uur langzamer (bij een rustige patiënt nauwelijks nog).";
            d["Bed-exit alarms"] = "Uitstapalarmen";
            d["Alarms when a confused patient tries to get up (falls risk -0.12, max once per 30 min)."] = "Gaat af als een verwarde patiënt probeert op te staan (valrisico -0.12, max. één keer per 30 min).";
            d["Training day"] = "Scholingsdag";
            d["Nurses and HCAs +6% skill per level (Lina +9%). Faster, safer tasks."] = "Verpleegkundigen en zorgassistenten +6% vaardigheid per niveau (Lina +9%). Sneller en veiliger werken, plus punten voor het kwaliteitsregister.";
            d["Better rota"] = "Beter rooster";
            d["No more quick returns. Everyone starts the night 12% less tired."] = "Geen nacht-na-late-dienst meer. Iedereen begint de nacht 12% minder moe.";

            d["Safe hands"] = "In veilige handen";
            d["Earn 3 stars on a night"] = "Haal 3 sterren in één nacht";
            d["No falls"] = "Geen valincidenten";
            d["Nobody fell all night"] = "Niemand is de hele nacht gevallen";
            d["Nobody died alone"] = "Niemand stierf alleen";
            d["A dying patient had a peaceful death"] = "Een stervende patiënt overleed rustig";
            d["By the book"] = "Volgens het boekje";
            d["Escalated every NEWS of 5 or more"] = "Elke NEWS van 5 of hoger opgeschaald";
            d["Kept the team happy"] = "Tevreden team";
            d["Team score 4.5 or higher"] = "Teamscore 4.5 of hoger";
            d["Speak up"] = "Spreek je uit";
            d["Challenged a dangerous order"] = "Een gevaarlijke opdracht ter discussie gesteld";
            d["Just culture"] = "Veilig melden";
            d["Reported a medication error"] = "Een medicatiefout gemeld (VIM-melding)";
            d["Every bell answered"] = "Elke bel beantwoord";
            d["No call bell rang for 45 minutes"] = "Geen enkele bel ging 45 minuten lang";
            d["Integrity"] = "Integriteit";
            d["Integrity score of 5"] = "Integriteitsscore van 5";
            d["Everyone better"] = "Iedereen beter";
            d["Every patient recovering or improving at 07:00"] = "Om 07:00 is elke patiënt herstellende of vooruitgegaan";
            d["The week is done"] = "De week zit erop";
            d["Finish all seven nights of a career"] = "Speel alle zeven nachten van een carrière uit";
            d["Finish a career with 18+ stars"] = "Rond een carrière af met 18+ sterren";
        }

        // ------------------------------------------------------------------ Campaign: patients per night
        static void AddCareerRoster(Dictionary<string, string> d)
        {
            d["Pneumonia"] = "Longontsteking";
            d["Sent in by his GP this evening. Coughing, a bit muddled."] = "Vanavond ingestuurd door de huisarts. Hoest, een beetje in de war.";
            d["His wife says he 'hasn't eaten for two days'. Temperature 38.4 at 20:00."] = "Zijn vrouw zegt dat hij 'al twee dagen niet eet'. Temperatuur 38.4 om 20:00.";
            d["Heart failure, swollen legs"] = "Hartfalen, dikke benen";
            d["Admitted on Sunday, 4 kg above her usual weight."] = "Zondag opgenomen, 4 kg boven haar gewone gewicht.";
            d["Water tablets increased today. Fluid limit 1.5 L - she keeps asking for tea."] = "Plaspillen vandaag opgehoogd. Vochtbeperking 1.5 L - ze blijft om een kopje thee vragen.";
            d["Endoscopy today: a bleeding ulcer was clipped."] = "Vandaag gastroscopie: een bloedende maagzweer is geclipt.";
            d["Blood thinners stay on hold. Watch for black stools or a falling blood pressure."] = "Bloedverdunners blijven gestopt. Let op zwarte ontlasting of een dalende bloeddruk.";
            d["Better than Monday. Nebulisers 4-hourly."] = "Beter dan maandag. Vernevelen elke 4 uur.";
            d["Still a CO2 retainer: target saturation 88-92%."] = "Nog steeds een CO2-stapelaar: streefsaturatie 88-92%.";
            d["Day 3 after her new hip. Still confused after dark."] = "Dag 3 na haar nieuwe heup. 's Avonds nog steeds in de war.";
            d["Settles with her glasses on and someone to talk to. High falls risk."] = "Wordt rustig met haar bril op en iemand om mee te praten. Hoog valrisico.";
            d["Comfort care only. DNACPR in place."] = "Alleen nog comfortzorg. NR-beleid afgesproken.";
            d["Still with us. Anna slept in the chair. His breathing has changed since lunchtime."] = "Hij is er nog. Anna sliep in de stoel. Zijn ademhaling is sinds de lunch veranderd.";
            d["Bowel cancer, end of life care"] = "Darmkanker, terminale fase";
            d["Moved to comfort care today. DNACPR in place."] = "Vandaag overgegaan op comfortzorg. NR-beleid afgesproken.";
            d["His wife Els is on her way. He likes music on, quietly."] = "Zijn vrouw Els is onderweg. Hij houdt van zachte muziek.";

            d["Kidney infection, diabetic"] = "Nierbekkenontsteking, diabeet";
            d["Admitted with back pain and high sugars."] = "Opgenomen met rugpijn en hoge suikers.";
            d["Says he feels 'fine, just tired'. Blood sugar 19 at 21:00."] = "Zegt dat hij zich 'prima, alleen moe' voelt. Glucose 19 om 21:00.";
            d["Day 3. Ankles less swollen."] = "Dag 3. Enkels minder dik.";
            d["Fluid limit 1.5 L. Weigh her at 06:00."] = "Vochtbeperking 1.5 L. Om 06:00 wegen.";
            d["Bleeding veins in the gullet (liver disease)"] = "Bloedende slokdarmvarices (leverziekte)";
            d["Vomited blood in ED. Veins banded this afternoon."] = "Bloed gebraakt op de SEH. Vanmiddag varices geligeerd.";
            d["Liver disease. The bleeding can restart without warning."] = "Leverziekte. De bloeding kan zonder waarschuwing opnieuw beginnen.";
            d["COPD flare-up"] = "COPD-exacerbatie";
            d["Lifelong smoker, keeps asking to go outside."] = "Rookt haar hele leven al, vraagt steeds of ze even naar buiten mag.";
            d["Also a CO2 retainer! Target 88-92%. She hates the mask."] = "Ook een CO2-stapelaar! Streef 88-92%. Ze haat het kapje.";
            d["Comfort care. DNACPR in place."] = "Comfortzorg. NR-beleid afgesproken.";
            d["His wife Els goes home at night to feed the dog. He likes music on, quietly."] = "Zijn vrouw Els gaat 's nachts naar huis om de hond te voeren. Hij houdt van zachte muziek.";
            d["Day 4 after her new hip. Long-stay: waiting for a care plan."] = "Dag 4 na haar nieuwe heup. Ligt lang: wacht op een zorgplan.";
            d["Worse tonight. Pulled out her drip at 18:00. Her son Ruud is upset and says he is coming in."] = "Slechter vanavond. Trok om 18:00 haar infuus eruit. Haar zoon Ruud is boos en zegt dat hij langskomt.";

            d["Flu, now sepsis"] = "Griep, nu sepsis";
            d["Mother of three. Flu for a week, then a chest infection."] = "Moeder van drie. Een week griep, daarna een longontsteking.";
            d["Very anxious. Husband at home with the kids. Asks every hour if she can go home."] = "Erg angstig. Man thuis met de kinderen. Vraagt elk uur of ze naar huis mag.";
            d["Heart failure, irregular heartbeat"] = "Hartfalen, boezemfibrilleren";
            d["Fast irregular pulse and fluid on the lungs."] = "Snelle, onregelmatige pols en vocht achter de longen.";
            d["Rate control started this afternoon. Weigh him at 06:00."] = "Vanmiddag gestart met frequentiecontrole. Om 06:00 wegen.";
            d["Day 2 after banding."] = "Dag 2 na het ligeren.";
            d["Day 2. Still wheezy."] = "Dag 2. Piept nog.";
            d["CO2 retainer! Target 88-92%. Wants a cigarette."] = "CO2-stapelaar! Streef 88-92%. Wil een sigaretje.";
            d["Frailty, end of life care"] = "Kwetsbare oudere, terminale fase";
            d["Ninety. Stopped eating last week. Comfort care, DNACPR."] = "Negentig. Is vorige week gestopt met eten. Comfortzorg, NR-beleid.";
            d["Granddaughter Iris wants to be phoned 'if anything changes'."] = "Kleindochter Iris wil gebeld worden 'als er iets verandert'.";
            d["Day 5. Long-stay: waiting for a care home bed."] = "Dag 5. Ligt lang: wacht op een verpleeghuisplek.";
            d["Ruud now visits every evening. She is calmer when he's been."] = "Ruud komt nu elke avond. Ze is rustiger als hij geweest is.";
            d["Still frightened after dark. Her son has not been back."] = "'s Avonds nog steeds bang. Haar zoon is niet meer geweest.";

            d["Cellulitis, spreading"] = "Cellulitis, breidt uit";
            d["Red, hot leg. The redness is past the pen line drawn at 18:00."] = "Rood, warm been. De roodheid gaat al over de stiftlijn van 18:00 heen.";
            d["Penicillin allergy (rash). Taxi driver, wants to work on Monday."] = "Penicilline-allergie (huiduitslag). Taxichauffeur, wil maandag weer werken.";
            d["Day 2. Pulse a bit slower."] = "Dag 2. Pols iets rustiger.";
            d["Rate control. Weigh him at 06:00."] = "Frequentiecontrole. Om 06:00 wegen.";
            d["Stomach bleed (painkillers)"] = "Maagbloeding (pijnstillers)";
            d["Took ibuprofen for her back for weeks. Black stools."] = "Slikte wekenlang ibuprofen voor haar rug. Zwarte ontlasting.";
            d["Haemoglobin 82 this afternoon. One unit of blood given. Hates needles."] = "Hb vanmiddag 82 g/l (5.1 mmol/l). Eén zak bloed gegeven. Heeft een hekel aan naalden.";
            d["COPD flare-up (readmitted)"] = "COPD-exacerbatie (heropname)";
            d["Back again: went home Wednesday, readmitted this afternoon."] = "Alweer terug: woensdag naar huis, vanmiddag heropgenomen.";
            d["CO2 retainer! Target 88-92%. The locum doesn't know him."] = "CO2-stapelaar! Streef 88-92%. De invalarts kent hem niet.";
            d["Comfort care, DNACPR."] = "Comfortzorg, NR-beleid.";
            d["Iris came in after college and is staying tonight."] = "Iris kwam na school langs en blijft vannacht.";
            d["Day 6. Long-stay."] = "Dag 6. Ligt lang.";
            d["Calmer in the evenings. Still a high falls risk."] = "'s Avonds rustiger. Nog steeds hoog valrisico.";

            d["Abscess after appendix surgery"] = "Abces na blindedarmoperatie";
            d["Day 3 after surgery. Spiking temperatures."] = "Dag 3 na de operatie. Koortspieken.";
            d["Surgeons want to know at once if she goes above 38.5."] = "De chirurgen willen het meteen weten als ze boven de 38.5 komt.";
            d["Heart failure"] = "Hartfalen";
            d["Retired baker. Breathless lying flat."] = "Gepensioneerd bakker. Benauwd als hij plat ligt.";
            d["Up 2 kg since yesterday. Check his 22:00 water tablet was given."] = "2 kg aangekomen sinds gisteren. Check of zijn plaspil van 22:00 gegeven is.";
            d["Day 2. Two units of blood so far."] = "Dag 2. Tot nu toe twee zakken bloed.";
            d["Hates needles. Haemoglobin due at 06:00."] = "Heeft een hekel aan naalden. Hb-controle om 06:00.";
            d["Day 2. Settling."] = "Dag 2. Komt tot rust.";
            d["CO2 retainer! Target 88-92%."] = "CO2-stapelaar! Streef 88-92%.";
            d["Heart failure, end of life care"] = "Hartfalen, terminale fase";
            d["Chose comfort care with his family yesterday. DNACPR."] = "Koos gisteren samen met zijn familie voor comfortzorg. NR-beleid.";
            d["His son Marco is staying in the family room."] = "Zijn zoon Marco slaapt in de familiekamer.";
            d["Day 7. Moving to a care home next week."] = "Dag 7. Gaat volgende week naar het verpleeghuis.";
            d["Settled most nights now. Still a falls risk."] = "De meeste nachten nu rustig. Nog steeds valrisico.";

            d["Urine infection, settling"] = "Urineweginfectie, knapt op";
            d["Three days of antibiotics. Nearly ready to go home."] = "Drie dagen antibiotica. Bijna klaar om naar huis te gaan.";
            d["Easy patient. Likes the radio."] = "Makkelijke patiënt. Houdt van de radio.";
            d["Social admission (husband in hospital)"] = "Sociale opname (man ligt in het ziekenhuis)";
            d["Can't manage alone at home this week. 'Nothing medical.'"] = "Redt het deze week niet alleen thuis. 'Niets medisch.'";
            d["A bit breathless on the stairs, she says. Ankles swollen. No obs since 14:00."] = "Een beetje benauwd op de trap, zegt ze. Dikke enkels. Geen controles sinds 14:00.";
            d["Day 3. Haemoglobin stable."] = "Dag 3. Hb stabiel.";
            d["Going home tomorrow if bloods are fine."] = "Morgen naar huis als het bloed goed is.";
            d["Day 3. Much better."] = "Dag 3. Veel beter.";
            d["CO2 retainer. Target 88-92%. Going home Tuesday."] = "CO2-stapelaar. Streef 88-92%. Dinsdag naar huis.";
            d["Marco is still here. Quiet day."] = "Marco is er nog. Rustige dag.";
            d["Last night before the care home."] = "Laatste nacht voor het verpleeghuis.";
            d["Ruud brought photos of her chickens. She smiled all afternoon."] = "Ruud nam foto's van haar kippen mee. Ze heeft de hele middag geglimlacht.";
            d["Nobody has visited today."] = "Er is vandaag niemand op bezoek geweest.";
        }

        // ------------------------------------------------------------------ Campaign: night intro messages
        static void AddCareerStory(Dictionary<string, string> d)
        {
            d["Marieke Jansen, ward manager"] = "Marieke Jansen, teamleider";
            d["Priya, day charge nurse"] = "Priya, dienstdoende senior dagdienst";
            d["Notes for tonight"] = "Aantekeningen voor vannacht";

            d["Your first week in charge"] = "Je eerste week als coördinator";
            d["Welcome to the night charge role! I know you have been waiting for this.\n\nSeven nights, Monday to Sunday. I won't be on the ward, but I read every handover. Use your team, escalate early, and be honest when things go wrong - I can fix almost anything except a secret.\n\nCome and see me next Monday at nine."] =
                "Welkom als coördinerend verpleegkundige in de nacht! Ik weet dat je hier lang op hebt gewacht.\n\nZeven nachten, maandag tot en met zondag. Ik ben niet op de afdeling, maar ik lees elke overdracht. Gebruik je team, schaal op tijd op en wees eerlijk als er iets misgaat. Ik kan bijna alles oplossen, behalve een geheim.\n\nKom volgende week maandag om negen uur bij me langs.";
            d["omg you're in charge tonight?? I'm on too. Still a bit scared of the drug round tbh. See you at 11"] = "omg jij bent vannacht coördinator?? ik sta ook. eerlijk gezegd nog steeds een beetje bang voor de medicijnronde. tot 11 uur";

            d["Monday night, and tonight"] = "Maandagnacht, en vannacht";
            d["I read Monday's handover. Good work - the day team said the ward was in safe hands."] = "Ik heb de overdracht van maandag gelezen. Goed gedaan - de dagdienst zei dat de afdeling in veilige handen was.";
            d["I read Monday's handover. A hard first night. We'll talk about it on Monday; for now, rest and go again."] = "Ik heb de overdracht van maandag gelezen. Een zware eerste nacht. We bespreken het maandag; rust nu eerst uit en ga er weer voor.";
            d["Thank you for reporting Lina's medication error. That's exactly the culture we want."] = "Dank je voor de VIM-melding van Lina's medicatiefout. Precies de cultuur die we willen.";
            d["Something on the Bakker drug chart doesn't add up. I'm sure there's an explanation."] = "Er klopt iets niet op de toedienlijst van dhr. Bakker. Er is vast een verklaring voor.";
            d["Bad news: Sam has called in sick. The staffing office found an agency nurse, Ruth, but not before 01:00."] = "Slecht nieuws: Sam heeft zich ziek gemeld. Het flexbureau heeft een uitzendkracht gevonden, Ruth, maar pas vanaf 01:00.";
            d["Henk de Vries is still with us. Anna slept in the chair; please look after her too. Two new admissions in beds 1 and 5. Mr. Bakker had his endoscopy."] =
                "Henk de Vries is er nog. Anna heeft in de stoel geslapen; let je ook een beetje op haar? Twee nieuwe opnames in bed 1 en 5. Dhr. Bakker heeft zijn gastroscopie gehad.";
            d["Anna sent a card for 'the night nurse'."] = "Anna heeft een kaartje gestuurd voor 'de nachtzuster'.";
            d["Mr. de Vries died on your shift."] = "Dhr. de Vries is in jouw dienst overleden.";
            d["Mr. Bos is new and dying; his wife Els is on her way. Two more new admissions in beds 1 and 5."] = "Dhr. Bos is nieuw en stervende; zijn vrouw Els is onderweg. Nog twee nieuwe opnames in bed 1 en 5.";
            d["Sam's off?! Ok. I can do this. Can I take more patients tonight? I want to learn"] = "Sam is ziek?! Ok. Ik kan dit. Mag ik vannacht meer patiënten? Ik wil leren";
            d["Sam's off?? I don't know if I can do this without him"] = "Sam is ziek?? Ik weet niet of ik dit zonder hem kan";

            d["Mrs. Vos had an awful day. She pulled out her drip and hit a physio. Her son Ruud saw a bruise on her arm and he is FURIOUS. He says he's coming in tonight to 'see what you lot do at night'.\n\nFour new admissions. Sorry."] =
                "Mevr. Vos had een vreselijke dag. Ze trok haar infuus eruit en sloeg de fysiotherapeut. Haar zoon Ruud zag een blauwe plek op haar arm en is WOEDEND. Hij zegt dat hij vannacht komt 'kijken wat jullie 's nachts eigenlijk doen'.\n\nVier nieuwe opnames. Sorry.";
            d["Mrs. Vos's family"] = "De familie van mevr. Vos";
            d["Ruud Vos phoned me twice today. Please listen to him - he is frightened, not dangerous. If he wants to make a complaint, he can."] = "Ruud Vos heeft me vandaag twee keer gebeld. Luister alsjeblieft naar hem - hij is bang, niet gevaarlijk. Als hij een klacht wil indienen, mag dat.";
            d["I trust your judgement."] = "Ik vertrouw op jouw oordeel.";
            d["Please keep it calm."] = "Hou het alsjeblieft rustig.";

            d["BLACK ALERT - all wards"] = "CAPACITEITSCRISIS - alle afdelingen";
            d["The hospital is on black alert: flu, three wards closed, 31 patients waiting in ED.\n\nEvery ward will run hot tonight. ED may ask for staff. Please help where you safely can, and tell me where you can't."] =
                "Het ziekenhuis zit vol: griepgolf, drie afdelingen dicht, 31 patiënten wachten op de SEH.\n\nElke afdeling draait vannacht op het randje. De SEH kan om personeel vragen. Help waar het veilig kan, en laat de nachtcoördinator weten waar het niet kan.";
            d["I saw you booked a bank HCA. Good call."] = "Ik zag dat je een flexpool-zorgassistent hebt geboekt. Goeie zet.";
            d["No bank staff left anywhere, I'm afraid."] = "Er is nergens meer flexpool te krijgen, helaas.";
            d["Snow on the bike path. I'll be there. Bringing stroopwafels"] = "Sneeuw op het fietspad. Ik kom eraan. Neem stroopwafels mee";

            d["Dr. Kemal is on leave. Tonight's doctor is a locum, Dr. Weiss. Nice man, has never worked here, doesn't know where anything is. Reviews will be slow.\n\nFrank Harris is back! Went home Wednesday, readmitted this afternoon. You know his oxygen rules. The locum doesn't."] =
                "Dr. Kemal is met verlof. Vannacht dient een invalarts, dokter Weiss. Aardige man, heeft hier nooit gewerkt, weet nergens de weg. Het gaat traag met de beoordelingen.\n\nFrank Harris is terug! Woensdag naar huis, vanmiddag heropgenomen. Jij kent zijn zuurstofregels. De invalarts niet.";
            d["Weiss asked ME where the crash trolley was. I knew!! Ok see you tonight boss"] = "Weiss vroeg MIJ waar de reanimatiekar stond. En ik wist het!! Ok tot vannacht baas";
            d["Not sure I'm coming in tonight. I'll be there. Probably."] = "Weet niet of ik vannacht kom. Ik ben er wel. Denk ik.";
            d["Locum tonight :/ at least we know Frank"] = "Invalarts vannacht :/ we kennen Frank tenminste";

            d["Unannounced inspection"] = "Onaangekondigd IGJ-bezoek";
            d["The inspectors are in the hospital this weekend. One of them, Mr. de Wit, will be on 4B tonight.\n\nDon't put on a show. Show them how you actually work. They are looking for honesty, safe care and a team that can speak up."] =
                "De Inspectie Gezondheidszorg en Jeugd is dit weekend in huis. Een van de inspecteurs, dhr. de Wit, loopt vannacht mee op 4B.\n\nGeen toneelstukje opvoeren. Laat zien hoe jullie echt werken. Ze letten op eerlijkheid, veilige zorg en een team dat zich durft uit te spreken.";
            d["I'm not worried about you."] = "Over jou maak ik me geen zorgen.";
            d["We need this to go well. Please."] = "Dit moet goed gaan. Alsjeblieft.";
            d["Good luck."] = "Succes.";
            d["Inspector?? Do I need to iron my scrubs"] = "Inspectie?? Moet ik mijn pakje strijken";

            d["Last night of the week! Quiet one tonight, everyone's settled. Proud of us"] = "Laatste nacht van de week! Rustig vannacht, iedereen ligt er goed bij. Trots op ons";
            d["Last one. Everyone's settled. Can't wait to sleep"] = "De laatste. Iedereen ligt rustig. Ik wil alleen nog maar slapen";
            d["Monday 09:00"] = "Maandag 09:00";
            d["Last night of your week. The ward is calm - Priya says 'boring'. Enjoy it.\n\nOne new admission: Mrs. Brouwer, a social admission while her husband is in hospital. 'Nothing medical', according to ED.\n\nSee you Monday at nine. Bring your thoughts on the week."] =
                "De laatste nacht van je week. Het is rustig op de afdeling - Priya noemt het 'saai'. Geniet ervan.\n\nEén nieuwe opname: mevr. Brouwer, een sociale opname omdat haar man in het ziekenhuis ligt. 'Niets medisch', volgens de SEH.\n\nTot maandag om negen uur. Neem je gedachten over de week mee.";
        }

        // ------------------------------------------------------------------ CampaignUI
        static void AddCareerUI(Dictionary<string, string> d)
        {
            d["NIGHT {0} OF {1}  ·  {2}"] = "NACHT {0} VAN {1}  ·  {2}";
            d["ACUITY"] = "ZORGZWAARTE";
            d["TONIGHT"] = "VANNACHT";
            d["YOUR UPGRADES"] = "JOUW UPGRADES";
            d["None yet. Earn ward budget to buy them between nights."] = "Nog geen. Verdien afdelingsbudget en koop ze tussen de nachten door.";
            d["Reputation: <b>{0}</b>   ·   {1} stars   ·   Lina's confidence {2}/10   ·   Manager's trust {3}/10"] = "Reputatie: <b>{0}</b>   ·   {1} sterren   ·   Lina's zelfvertrouwen {2}/10   ·   Vertrouwen teamleider {3}/10";
            d["Take the handover"] = "Neem de overdracht aan";
            d["Title screen"] = "Titelscherm";
            d["EMAIL"] = "E-MAIL";
            d["TEXT MESSAGE"] = "APPJE";
            d["HANDOVER NOTE"] = "OVERDRACHT";
            d["NOTE"] = "NOTITIE";

            d["BETWEEN SHIFTS  ·  WARD BUDGET"] = "TUSSEN DE DIENSTEN  ·  AFDELINGSBUDGET";
            d["Spend it on the ward"] = "Besteed het aan de afdeling";
            d["AVAILABLE"] = "BESCHIKBAAR";
            d["NEXT  ·  NIGHT {0}, {1}:  {2}"] = "VOLGENDE  ·  NACHT {0}, {1}:  {2}";
            d["Press <b>1-8</b> to buy  ·  <b>Enter</b> to start the night  ·  Upgrades last the whole career (the bank HCA is for one night).  Total stars: <b>{0}</b>"] =
                "Druk <b>1-8</b> om te kopen  ·  <b>Enter</b> om de nacht te starten  ·  Upgrades blijven de hele carrière (de flexpool-zorgassistent is voor één nacht).  Sterren totaal: <b>{0}</b>";
            d["Start night {0}"] = "Start nacht {0}";
            d["BOOKED"] = "GEBOEKT";
            d["ONE NIGHT"] = "ÉÉN NACHT";
            d["LEVEL {0}/{1}"] = "NIVEAU {0}/{1}";
            d["OWNED"] = "IN BEZIT";
            d["PERMANENT"] = "BLIJVEND";
            d["Buy   EUR {0}"] = "Koop   EUR {0}";
            d["EUR {0}  <size=14>· need {1} more</size>"] = "EUR {0}  <size=14>· nog {1} nodig</size>";

            d["Your week"] = "Jouw week";
            d["MONDAY, 09:00  ·  THE END OF YOUR FIRST WEEK"] = "MAANDAG, 09:00  ·  HET EINDE VAN JE EERSTE WEEK";
            d["REPUTATION"] = "REPUTATIE";
            d["{0} / {1} stars   ·   EUR {2} earned"] = "{0} / {1} sterren   ·   EUR {2} verdiend";
            d["Back to the title"] = "Terug naar het titelscherm";
            d["Start a new week (keep your badges)"] = "Begin een nieuwe week (je badges blijven)";

            d["YOUR CAREER"] = "JOUW CARRIÈRE";
            d["Week complete"] = "Week voltooid";
            d["Next: night {0} of {1}"] = "Volgende: nacht {0} van {1}";
            d["{0}   ·   {1} stars   ·   EUR {2}"] = "{0}   ·   {1} sterren   ·   EUR {2}";
            d["Seven nights on Ward 4B, Monday to Sunday. A story that remembers what you did. Earn stars and ward budget, buy upgrades for your ward, and see how your week ends."] =
                "Zeven nachten op Afdeling 4B, maandag tot en met zondag. Een verhaal dat onthoudt wat jij deed. Verdien sterren en afdelingsbudget, koop upgrades voor je afdeling en ontdek hoe je week afloopt.";
            d["BADGES"] = "BADGES";

            d["TONIGHT'S RATING"] = "BEOORDELING VANNACHT";
            d["<size=13><color={0}>WARD BUDGET</color></size>\n+EUR {1}   <size=16><color={0}>total EUR {2}</color></size>"] = "<size=13><color={0}>AFDELINGSBUDGET</color></size>\n+EUR {1}   <size=16><color={0}>totaal EUR {2}</color></size>";
            d["FREE SHIFT"] = "VRIJE DIENST";
            d["Play a career to earn ward budget, buy upgrades and follow the story."] = "Speel een carrière om afdelingsbudget te verdienen, upgrades te kopen en het verhaal te volgen.";
            d["NEW BADGES"] = "NIEUWE BADGES";
            d["NO NEW BADGES TONIGHT"] = "GEEN NIEUWE BADGES VANNACHT";
            d["{0} of {1} collected. Try for one you don't have yet:"] = "{0} van {1} verzameld. Probeer er een te halen die je nog niet hebt:";
            d["INSPECTION PASSED."] = "IGJ-BEZOEK GOED DOORSTAAN.";
            d["Mr. de Wit's report: \"An honest, safe ward with a team that speaks up.\""] = "Uit het rapport van dhr. de Wit: \"Een eerlijke, veilige afdeling met een team dat zich uitspreekt.\"";
            d["INSPECTION: REQUIRES IMPROVEMENT."] = "IGJ-BEZOEK: VERBETERING NODIG.";
            d["Mr. de Wit's report lists concerns about safety, honesty or staffing on 4B."] = "Het rapport van dhr. de Wit noemt zorgen over veiligheid, eerlijkheid of bezetting op 4B.";
            d["You have them all. Matron would be proud."] = "Je hebt ze allemaal. Je afdelingshoofd zou trots zijn.";
        }

        // ------------------------------------------------------------------ Records
        static void AddCareerRecords(Dictionary<string, string> d)
        {
            d["Free shift, night"] = "Vrije dienst, nacht";
            d["Free shift, day"] = "Vrije dienst, dag";
            d["Night {0}, {1}"] = "Nacht {0}, {1}";
            // The comfort-round log line (written in WardJobs); Records matches the translated text to count rounds.
            d["{0}  You did a comfort round of the whole ward."] = "{0}  Je hebt een comfortronde over de hele afdeling gelopen.";

            d["<color={0}><b>First personal best</b></color>  {1}: {2}, score {3:0.0}"] = "<color={0}><b>Eerste persoonlijk record</b></color>  {1}: {2}, score {3:0.0}";
            d["<color={0}><b>New personal best!</b></color>  {1}: {2}, score {3:0.0}  <color={4}>(was {5}, {6:0.0})</color>"] = "<color={0}><b>Nieuw persoonlijk record!</b></color>  {1}: {2}, score {3:0.0}  <color={4}>(was {5}, {6:0.0})</color>";
            d["<color={0}>Personal best</color>  {1}: {2}, score {3:0.0}  <color={0}>(tonight {4}, {5:0.0})</color>"] = "<color={0}>Persoonlijk record</color>  {1}: {2}, score {3:0.0}  <color={0}>(vannacht {4}, {5:0.0})</color>";
            d["<color={0}><b>Perfect night!</b></color>  <color={1}>All scores 4+, nobody lost or hurt, every bell answered within 15 minutes. Perfect nights so far: {2}</color>"] =
                "<color={0}><b>Perfecte nacht!</b></color>  <color={1}>Alle scores 4+, niemand verloren of gewond, elke bel binnen 15 minuten beantwoord. Perfecte nachten tot nu toe: {2}</color>";
            d["a score under 4"] = "een score onder de 4";
            d["an unexpected death"] = "een onverwacht overlijden";
            d["a fall"] = "een valincident";
            d["a bell waited {0} minutes"] = "een bel die {0} minuten wachtte";
            d["a bell left ringing"] = "een bel die bleef rinkelen";
            d["<color={0}>Perfect night missed by {1}.</color>"] = "<color={0}>Perfecte nacht gemist door {1}.</color>";
            d["and"] = "en";
            d["Achievements:"] = "Prestaties:";
            d["Achievement:"] = "Prestatie:";
            d["{0} star"] = "{0} ster";
            d["{0} stars"] = "{0} sterren";

            d["PERSONAL BESTS"] = "PERSOONLIJKE RECORDS";
            d["Perfect nights  <color={0}><b>{1}</b></color>   <color={2}>·</color>   Shifts  <b>{3}</b>"] = "Perfecte nachten  <color={0}><b>{1}</b></color>   <color={2}>·</color>   Diensten  <b>{3}</b>";
            d["Night shift"] = "Nachtdienst";
            d["Day shift"] = "Dagdienst";
            d["ACHIEVEMENTS"] = "PRESTATIES";
            d["Next: <color={0}>{1}</color>  <color={2}>{3}</color>"] = "Volgende: <color={0}>{1}</color>  <color={2}>{3}</color>";
            d["Every achievement unlocked."] = "Alle prestaties behaald.";
            d["not played yet"] = "nog niet gespeeld";
            d["ACHIEVEMENT UNLOCKED"] = "PRESTATIE BEHAALD";

            d["Perfect night"] = "Perfecte nacht";
            d["All three scores 4+, no unexpected death, no falls, every bell answered within 15 minutes"] = "Alle drie de scores 4+, geen onverwacht overlijden, geen valincidenten, elke bel binnen 15 minuten beantwoord";
            d["Intentional rounding"] = "Proactieve rondes";
            d["Three comfort rounds of the whole ward in one shift"] = "Drie comfortrondes over de hele afdeling in één dienst";
            d["Nothing left undone"] = "Niets blijft liggen";
            d["Crash trolley, fridge, CD count, linen, care plans and teaching all done in one shift"] = "Reanimatiekar, koelkast, opiatentelling, linnen, zorgplannen en klinische les allemaal gedaan in één dienst";
            d["Quick to the bell"] = "Snel bij de bel";
            d["No call bell waited over 10 minutes (at least three bells)"] = "Geen enkele bel wachtte langer dan 10 minuten (minstens drie bellen)";
            d["Early caller"] = "Op tijd gebeld";
            d["Called the doctor within 30 minutes of every NEWS of 5 or more"] = "Binnen 30 minuten de arts gebeld bij elke NEWS van 5 of hoger";
            d["Ready for anything"] = "Overal op voorbereid";
            d["Checked the crash trolley in the first hour"] = "De reanimatiekar gecontroleerd in het eerste uur";
            d["Round the clock"] = "De klok rond";
            d["Three stars on a free night shift and on a free day shift"] = "Drie sterren in een vrije nachtdienst én in een vrije dagdienst";
            d["Part of the furniture"] = "Hoort bij het meubilair";
            d["Finish ten shifts"] = "Rond tien diensten af";
        }
    }
}
