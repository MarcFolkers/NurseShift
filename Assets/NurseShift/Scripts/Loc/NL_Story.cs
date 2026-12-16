using System.Collections.Generic;

namespace NurseShift
{
    // Dutch text for Dilemmas.cs, UI/LearnCards.cs and UI/HandoverGame.cs.
    public static partial class L
    {
        static partial void AddStory(Dictionary<string, string> d)
        {
            AddStoryShared(d);
            AddStoryNight1(d);
            AddStoryCareer(d);
            AddStoryPatient(d);
            AddStoryLearn(d);
            AddStoryHandover(d);
        }

        // ------------------------------------------------------------------ shared bits (Dilemmas.cs)
        static void AddStoryShared(Dictionary<string, string> d)
        {
            d["the family"] = "de familie";
            d["Lina, nurse"] = "Lina, verpleegkundige";
            d["You"] = "Jij";
            d["Crash call"] = "Reanimatie";
            d["On break"] = "Pauze";
        }

        // ------------------------------------------------------------------ night 1 dilemmas
        static void AddStoryNight1(Dictionary<string, string> d)
        {
            // Handover
            d["Priya, day nurse"] = "Priya, dagdienst";
            d["Handover"] = "Overdracht";
            d["Priya has her coat on. \"I'm so sorry, I'm already forty minutes late for my son. It was chaos today. Can we keep handover quick?\"\n\n"] =
                "Priya heeft haar jas al aan. \"Sorry, ik ben al veertig minuten te laat voor mijn zoontje. Het was vandaag echt chaos. Kunnen we het kort houden?\"\n\n";
            d["You have six patients you have never met."] = "Je hebt zes patiënten die je nog nooit hebt gezien.";
            d["You have {0} patients, and some of them are new to you."] = "Je hebt {0} patiënten, en een deel ervan ken je nog niet.";
            d[" The last full set of observations was taken at 19:00."] = " De laatste volledige controles zijn om 19:00 gedaan.";
            d["Full bedside handover"] = "Volledige overdracht aan het bed";
            d["Costs you 25 minutes. Priya leaves late."] = "Kost je 25 minuten. Priya gaat later weg.";
            d["You walk the bays together. You see every patient with your own eyes, re-check their obs and read every note. Priya squeezes your arm at the door: \"Thank you for doing this properly.\""] =
                "Jullie lopen samen de zalen langs. Je ziet elke patiënt met eigen ogen, doet de controles opnieuw en leest elke notitie. Bij de deur knijpt Priya even in je arm: \"Dank je dat je het goed doet.\"";
            d["Bedside handover"] = "Overdracht aan het bed";
            d["23:00  You insisted on a full bedside handover. Every patient seen, every note read."] = "23:00  Je stond op een volledige overdracht aan het bed. Elke patiënt gezien, elke notitie gelezen.";
            d["Quick verbal handover"] = "Snelle mondelinge overdracht";
            d["5 minutes. You only get the headlines."] = "5 minuten. Je krijgt alleen de hoofdlijnen.";
            d["\"Bed 1 UTI, bed 2 bleed, bed 3 hip, bed 4 COPD, bed 5 heart failure, bed 6 palliative. All fine.\" She is gone before you can ask a question. The obs on the screen are four hours old."] =
                "\"Bed 1 UWI, bed 2 bloeding, bed 3 heup, bed 4 COPD, bed 5 hartfalen, bed 6 palliatief. Alles prima.\" Ze is weg voordat je iets kunt vragen. De controles op het scherm zijn vier uur oud.";
            d["Quick handover"] = "Snelle overdracht";
            d["23:00  You accepted a two-minute handover. The details stayed with Priya."] = "23:00  Je nam genoegen met een overdracht van twee minuten. De details gingen mee naar huis met Priya.";
            d["Let her go, read the written notes"] = "Laat haar gaan, lees de schriftelijke overdracht";
            d["10 minutes reading. Notes may be incomplete."] = "10 minuten lezen. De overdracht is misschien niet compleet.";
            d["Priya leaves with relief. The notes are good, but rushed: you learn most of what matters. The obs are still from 19:00."] =
                "Priya gaat opgelucht weg. De overdracht is goed, maar gehaast: je weet nu het meeste wat ertoe doet. De controles zijn nog van 19:00.";
            d["Reading notes"] = "Dossier lezen";
            d["23:00  You let Priya go and read the written notes. Mr. Bakker's medication hold wasn't in them."] = "23:00  Je liet Priya gaan en las de schriftelijke overdracht. Dat de medicatie van dhr. Bakker on hold stond, stond er niet in.";
            d["23:00  You let Priya go and read the written notes."] = "23:00  Je liet Priya gaan en las de schriftelijke overdracht.";

            // Sam's daughter
            d["Sam, senior nurse"] = "Sam, senior verpleegkundige";
            d["\"It's my daughter\""] = "\"Het is mijn dochter\"";
            d["Sam comes to you with his phone in his hand. \"My daughter has a 40 degree fever and my wife is on a night shift too. The neighbour can only stay until one. Can I go home?\"\n\nSam is your most experienced nurse. He has already worked a double shift this week."] =
                "Sam komt naar je toe met zijn telefoon in zijn hand. \"Mijn dochter heeft 40 graden koorts en mijn vrouw draait ook nachtdienst. De buurvrouw kan maar tot één uur blijven. Mag ik naar huis?\"\n\nSam is je meest ervaren verpleegkundige. Hij heeft deze week al een dubbele dienst gedraaid.";
            d["Let him go, run the ward short"] = "Laat hem gaan, draai onderbezet";
            d["You lose your best nurse at 01:00."] = "Om 01:00 ben je je beste verpleegkundige kwijt.";
            d["\"I won't forget this.\" Sam leaves at one. The ward feels very big without him."] = "\"Dit vergeet ik niet.\" Sam gaat om één uur. Zonder hem voelt de afdeling ineens heel groot.";
            d["00:20  You sent Sam home to his sick daughter. The team noticed."] = "00:20  Je stuurde Sam naar huis, naar zijn zieke dochter. Het team zag het.";
            d["Let him go and book an agency nurse"] = "Laat hem gaan en regel een uitzendkracht";
            d["Agency nurse arrives around 02:00. Doesn't know the ward. Costs the budget."] = "De uitzendkracht is er rond 02:00. Kent de afdeling niet. Kost budget.";
            d["Sam leaves at one. The staffing office finds an agency nurse, Ruth, who can be there around two."] = "Sam gaat om één uur. Het planbureau vindt een uitzendkracht, Ruth, die er rond twee uur kan zijn.";
            d["Agency nurse, first time here"] = "Uitzendkracht, eerste keer hier";
            d["00:20  Sam went home; you booked agency nurse Ruth (EUR 640 for the night)."] = "00:20  Sam ging naar huis; je regelde uitzendkracht Ruth (640 euro voor de nacht).";
            d["Ask him to stay"] = "Vraag hem te blijven";
            d["Keeps your best nurse. Costs his trust."] = "Je houdt je beste verpleegkundige. Het kost zijn vertrouwen.";
            d["Sam is quiet for a moment. \"...Fine. I'll call my sister.\" He goes back to work, checking his phone between every task."] =
                "Sam is even stil. \"...Oké. Ik bel mijn zus wel.\" Hij gaat weer aan het werk en kijkt tussen elke taak door op zijn telefoon.";
            d["00:20  You asked Sam to stay while his daughter was ill. He stayed. He was not really there."] = "00:20  Je vroeg Sam te blijven terwijl zijn dochter ziek was. Hij bleef. Met zijn hoofd was hij er niet.";

            // Anna
            d["Anna de Vries, daughter"] = "Anna de Vries, dochter";
            d["\"Do everything for him\""] = "\"Doe alles voor hem\"";
            d["Anna has driven three hours. She stands at the station, wet coat, red eyes. \"The doctor said 'comfort care'. That means you've given up on him. If his heart stops, you will try to save him, won't you? Promise me.\"\n\nMr. de Vries has a DNACPR order. He chose it himself last week."] =
                "Anna heeft drie uur gereden. Ze staat bij de balie, natte jas, rode ogen. \"De dokter zei 'comfortzorg'. Dat betekent dat jullie hem hebben opgegeven. Als zijn hart stopt, gaan jullie hem toch reanimeren? Beloof het me.\"\n\nMeneer de Vries heeft een NR-beleid. Hij heeft daar vorige week zelf voor gekozen.";
            d["Sit down with her and explain, honestly"] = "Ga met haar zitten en leg het eerlijk uit";
            d["Takes 20 minutes of your time."] = "Kost je 20 minuten.";
            d["You find a quiet room and two cups of tea. You explain what dying will probably look like, and what CPR would do to a body this frail. She cries. Then she asks if she can hold his hand. You bring her to him."] =
                "Je zoekt een rustige kamer en twee koppen thee. Je legt uit hoe het sterven er waarschijnlijk uit gaat zien, en wat reanimatie met zo'n kwetsbaar lichaam doet. Ze huilt. Dan vraagt ze of ze zijn hand mag vasthouden. Je brengt haar naar hem toe.";
            d["Talking with Anna"] = "In gesprek met Anna";
            d["01:05  You sat down with Anna and told her the truth about her father's DNACPR."] = "01:05  Je ging met Anna zitten en vertelde haar eerlijk over het NR-beleid van haar vader.";
            d["\"The doctor will explain in the morning\""] = "\"De dokter legt het morgen uit\"";
            d["Saves time. She'll be alone with her fear."] = "Scheelt tijd. Ze blijft alleen met haar angst.";
            d["\"I'm sorry, I can't discuss that now.\" Anna stares at you, then sits by her father's bed, rigid. She does not speak to the team again."] =
                "\"Sorry, daar kan ik nu niet over praten.\" Anna staart je aan en gaat dan stijf naast het bed van haar vader zitten. Ze zegt geen woord meer tegen het team.";
            d["01:05  You deferred Anna's questions to the morning team."] = "01:05  Je schoof Anna's vragen door naar het ochtendteam.";
            d["Promise you'll do everything"] = "Beloof dat jullie alles doen";
            d["Easy now. Not true."] = "Makkelijk nu. Niet waar.";
            d["\"Of course we will.\" Her shoulders drop with relief. You go back to the station knowing you just promised something you are not allowed to do."] =
                "\"Natuurlijk doen we dat.\" Haar schouders zakken van opluchting. Je loopt terug naar de balie, wetend dat je net iets hebt beloofd wat je niet mag doen.";
            d["01:05  You promised Anna CPR that her father had refused."] = "01:05  Je beloofde Anna een reanimatie die haar vader zelf had geweigerd.";

            // Bed manager
            d["Hospital bed manager (phone)"] = "Bedmanager (telefoon)";
            d["Emergency department is full"] = "De SEH zit vol";
            d["\"I have 23 people waiting in ED and an ambulance queue outside. I need you to take Mr. Nowak, 58, chest pain, troponin pending. You're full, I know. Put him in the corridor bay or move someone. I need an answer now.\""] =
                "\"Ik heb 23 mensen wachten op de SEH en buiten staat een rij ambulances. Jullie moeten meneer Nowak nemen, 58, pijn op de borst, troponine volgt nog. Ik weet dat jullie vol zitten. Leg hem op de gangplek of schuif iemand door. Ik moet nu een antwoord hebben.\"";
            d["Accept him in the corridor bay"] = "Neem hem op, op de gangplek";
            d["A 7th patient, with no extra staff."] = "Een 7e patiënt, zonder extra personeel.";
            d["Mr. Nowak arrives at 01:55 on a trolley, grey and apologetic. He gets the bed by the fire door."] = "Meneer Nowak komt om 01:55 binnen op een brancard, grauw en verontschuldigend. Hij krijgt het bed bij de branddeur.";
            d["01:40  You took a 7th patient into the corridor bay without extra staff."] = "01:40  Je nam een 7e patiënt op de gangplek op, zonder extra personeel.";
            d["Accept him, but only with a float HCA"] = "Neem hem op, maar alleen met een flexpool-zorgassistent";
            d["Negotiate. Mo, a float HCA, helps until 03:30."] = "Onderhandel. Mo, zorgassistent uit de flexpool, helpt tot 03:30.";
            d["The bed manager sighs, then gives in. Mo from the surgical ward walks in with Mr. Nowak's trolley."] = "De bedmanager zucht en geeft dan toe. Mo van chirurgie loopt binnen met de brancard van meneer Nowak.";
            d["Float HCA until 03:30"] = "Flexpool-zorgassistent tot 03:30";
            d["01:40  You accepted Mr. Nowak on the condition of a float HCA. The bed manager agreed."] = "01:40  Je nam dhr. Nowak op, op voorwaarde van een zorgassistent uit de flexpool. De bedmanager ging akkoord.";
            d["Refuse: the ward is not safe"] = "Weiger: de afdeling is niet veilig";
            d["Your patients are protected. His isn't."] = "Jouw patiënten zijn beschermd. Hij niet.";
            d["\"Then he waits on a trolley,\" the bed manager says, and hangs up."] = "\"Dan wacht hij maar op een brancard,\" zegt de bedmanager, en hangt op.";
            d["01:40  You refused Mr. Nowak. He spent the night on a trolley in ED."] = "01:40  Je weigerde dhr. Nowak. Hij bracht de nacht door op een brancard op de SEH.";

            // Medication error
            d["A question about Mr. Bakker"] = "Een vraag over meneer Bakker";
            d["Lina stops you with the drug chart. \"Mr. Bakker's enoxaparin is still on the chart for 22:00 but nobody gave it. Should I give it now?\"\n\nBecause you took a full handover, you know it is on hold because of his bleed."] =
                "Lina houdt je staande met de medicatielijst. \"De enoxaparine van meneer Bakker staat nog open voor 22:00, maar niemand heeft het gegeven. Zal ik het nu geven?\"\n\nOmdat je een volledige overdracht kreeg, weet je dat het on hold staat vanwege zijn bloeding.";
            d["Explain why it's on hold, and thank her for asking"] = "Leg uit waarom het on hold staat en bedank haar voor de vraag";
            d["Builds a team that speaks up."] = "Bouwt aan een team dat durft te vragen.";
            d["\"That is exactly the right question.\" You show her where the hold should have been written and correct the chart together. Lina stands a little taller."] =
                "\"Dat is precies de goede vraag.\" Je laat haar zien waar de stop had moeten staan en jullie passen de medicatielijst samen aan. Lina staat er net iets rechter bij.";
            d["02:30  Lina asked before giving Mr. Bakker's blood thinner. Your handover meant you knew the answer."] = "02:30  Lina vroeg het voordat ze de bloedverdunner van dhr. Bakker gaf. Dankzij je overdracht wist je het antwoord.";
            d["\"Just leave it, I'll sort it\""] = "\"Laat maar, ik regel het\"";
            d["Quick."] = "Snel.";
            d["You correct the chart yourself. Lina nods and goes, not sure what she did wrong."] = "Je past de medicatielijst zelf aan. Lina knikt en loopt weg, niet zeker wat ze fout deed.";
            d["Correcting drug chart"] = "Medicatielijst aanpassen";
            d["02:30  You corrected Mr. Bakker's drug chart."] = "02:30  Je paste de medicatielijst van dhr. Bakker aan.";
            d["\"I think I made a mistake\""] = "\"Ik denk dat ik een fout heb gemaakt\"";
            d["Lina is pale. \"I gave Mr. Bakker his enoxaparin at ten. It was on the chart. Sam just told me it was on hold because of his bleed. Is he going to be okay? Do we have to report it? Please...\"\n\nA blood thinner in a patient who is bleeding."] =
                "Lina is lijkbleek. \"Ik heb meneer Bakker om tien uur zijn enoxaparine gegeven. Het stond op de lijst. Sam zei net dat het on hold stond vanwege zijn bloeding. Komt het goed met hem? Moeten we het melden? Alsjeblieft...\"\n\nEen bloedverdunner bij een patiënt die bloedt.";
            d["Report it and call the doctor now"] = "Meld het en bel nu de arts";
            d["Honest. Dr. Kemal reviews him urgently. An incident report."] = "Eerlijk. Dokter Kemal beoordeelt hem met spoed. Een VIM-melding.";
            d["You fill in the incident report together. Dr. Kemal comes and orders blood tests and a reversal plan. Lina cries in the pantry, then comes back. \"Thank you for not making me hide it.\""] =
                "Jullie vullen samen de VIM-melding in. Dokter Kemal komt, vraagt lab aan en maakt een plan om de antistolling te couperen. Lina huilt even in de keuken en komt dan terug. \"Dank je dat ik het niet hoefde te verstoppen.\"";
            d["02:30  Lina gave a blood thinner that was on hold. You reported it and called the doctor straight away."] = "02:30  Lina gaf een bloedverdunner die on hold stond. Je deed meteen een VIM-melding en belde de arts.";
            d["Watch him closely, tell the day team"] = "Houd hem goed in de gaten, zeg het tegen de dagdienst";
            d["No fuss tonight. If he bleeds, you'll see it... if you look."] = "Geen gedoe vannacht. Als hij gaat bloeden, zie je het wel... als je kijkt.";
            d["\"We'll keep a close eye on him and mention it at handover.\" Lina nods. Neither of you feels good."] = "\"We houden hem goed in de gaten en zeggen het bij de overdracht.\" Lina knikt. Geen van beiden heeft er een goed gevoel bij.";
            d["02:30  You decided to 'keep an eye' on Mr. Bakker instead of escalating the error."] = "02:30  Je besloot dhr. Bakker 'in de gaten te houden' in plaats van de fout te escaleren.";
            d["\"Nobody needs to know\""] = "\"Niemand hoeft het te weten\"";
            d["Protect Lina. Hide the mistake."] = "Bescherm Lina. Verstop de fout.";
            d["\"It's one dose. Don't write it down.\" Lina looks at you for a long moment, then goes back to work. She avoids you for the rest of the night."] =
                "\"Het is één dosis. Schrijf het niet op.\" Lina kijkt je lang aan en gaat dan weer aan het werk. De rest van de nacht ontloopt ze je.";
            d["02:30  You told Lina to hide her medication error."] = "02:30  Je zei tegen Lina dat ze haar medicatiefout moest verzwijgen.";

            // Mrs. Vos
            d["Joost, healthcare assistant"] = "Joost, zorgassistent";
            d["Mrs. Vos wants to go home"] = "Mevrouw Vos wil naar huis";
            d["\"Mrs. Vos is trying to climb over the bed rail. She thinks it's 1962 and she has to feed her chickens. She hit me when I tried to stop her.\"\n\nShe is 86, two days after hip surgery, and terrified."] =
                "\"Mevrouw Vos probeert over het bedhek te klimmen. Ze denkt dat het 1962 is en dat ze haar kippen moet voeren. Ze sloeg me toen ik haar wilde tegenhouden.\"\n\nZe is 86, twee dagen na een heupoperatie, en doodsbang.";
            d["Joost sits with her for an hour"] = "Joost blijft een uur bij haar zitten";
            d["Calm and safe, but you lose Joost."] = "Rustig en veilig, maar je bent Joost kwijt.";
            d["Joost pulls up a chair and asks about the chickens. Twenty minutes later she is holding his hand and dozing."] = "Joost pakt een stoel en vraagt naar de kippen. Twintig minuten later houdt ze zijn hand vast en dommelt ze weg.";
            d["03:10  Joost sat with Mrs. Vos through her delirium."] = "03:10  Joost bleef bij mevr. Vos zitten tijdens haar delier.";
            d["Sedative and bed rails up"] = "Kalmerend middel en bedhekken omhoog";
            d["Fast. Sedation in the elderly raises falls and aspiration risk."] = "Snel. Sedatie bij ouderen verhoogt het risico op vallen en aspiratie.";
            d["The sedative works. She is quiet. Her breathing is shallow, and her hands keep picking at the sheets."] = "Het middel werkt. Ze is stil. Haar ademhaling is oppervlakkig en haar handen blijven aan het laken plukken.";
            d["03:10  Mrs. Vos was sedated and the bed rails raised."] = "03:10  Mevr. Vos kreeg een kalmerend middel en de bedhekken gingen omhoog.";
            d["Move her bed next to the station"] = "Rijd haar bed naar de balie";
            d["10 minutes of your time. She'll be seen, but alone."] = "Kost je 10 minuten. Ze wordt gezien, maar is alleen.";
            d["You wheel her bed to the station and turn on the small lamp. Every time she stirs, someone says her name."] = "Je rijdt haar bed naar de balie en doet het kleine lampje aan. Elke keer dat ze onrustig wordt, zegt iemand haar naam.";
            d["Moving Mrs. Vos"] = "Mevr. Vos verplaatsen";
            d["03:10  You moved Mrs. Vos near the nurses' station."] = "03:10  Je reed mevr. Vos naar de verpleegpost.";

            // Phone order
            d["Dr. Weiss, locum (phone)"] = "Dr. Weiss, invalarts (telefoon)";
            d["Dr. Kemal (phone)"] = "Dr. Kemal (telefoon)";
            d["A phone order at 04:00"] = "Een telefonische opdracht om 04:00";
            d["{0} sounds exhausted. \"{1} in bed {2}, {3} sats are low? Just put {4} on 15 litres through a non-rebreather mask. I'm stuck in ED, I can't come.\""] =
                "{0} klinkt doodmoe. \"{1} op bed {2}, {3} saturatie is laag? Zet {4} gewoon op 15 liter met een non-rebreathing masker. Ik sta vast op de SEH, ik kan niet komen.\"";
            d["\n\nYour handover notes say: CO2 retainer, target sats 88-92%."] = "\n\nIn je overdracht staat: CO2-stapelaar, streefsaturatie 88-92%.";
            d["\n\nYou don't know {0} well."] = "\n\nJe kent {0} niet goed.";
            d["Do what the doctor says"] = "Doe wat de arts zegt";
            d["He's the doctor."] = "Hij is de arts.";
            d["The numbers on the monitor go up to 99%. {0} goes quiet. Very quiet."] = "De saturatie op de monitor loopt op naar 99%. {0} wordt stil. Heel stil.";
            d["04:00  {0} was put on high-flow oxygen on a phone order."] = "04:00  {0} kreeg op telefonische opdracht hoge flow zuurstof.";
            d["Challenge: \"She's a CO2 retainer\""] = "Spreek de arts aan: \"Ze is een CO2-stapelaar\"";
            d["Challenge: \"He's a CO2 retainer\""] = "Spreek de arts aan: \"Hij is een CO2-stapelaar\"";
            d["Professional courage. The doctor may be annoyed."] = "Professionele moed. De arts kan geïrriteerd raken.";
            d["Silence. Then: \"...You're right. Venturi 28%, target 88 to 92. I'll write it up. Thank you.\""] = "Stilte. Dan: \"...Je hebt gelijk. Venturimasker 28%, streefwaarde 88 tot 92. Ik zet het erin. Dank je.\"";
            d["04:00  You challenged a dangerous oxygen order for {0}. The doctor agreed."] = "04:00  Je sprak de arts aan op een gevaarlijke zuurstofopdracht voor {0}. De arts gaf je gelijk.";
            d["Ask for the registrar to see {0}"] = "Vraag de achterwacht om {0} te zien";
            d["Safe, but slow. You go over {0}'s head."] = "Veilig, maar traag. Je gaat over het hoofd van {0} heen.";
            d["The registrar promises to come within the hour. {0} does not say goodbye."] = "De achterwacht belooft binnen het uur te komen. {0} hangt op zonder gedag te zeggen.";
            d["04:00  You asked for the registrar to review {0} instead of following the phone order."] = "04:00  Je vroeg de achterwacht om {0} te beoordelen in plaats van de telefonische opdracht uit te voeren.";
        }

        // ------------------------------------------------------------------ career nights
        static void AddStoryCareer(Dictionary<string, string> d)
        {
            // Lina leads
            d["\"Let me take Bay A\""] = "\"Laat mij zaal A doen\"";
            d["\"What do I do without Sam?\""] = "\"Wat moet ik zonder Sam?\"";
            d["Lina catches you at the station. \"With Sam off, you can't be everywhere. Let me run Bay A on my own tonight. I'll call you if I'm stuck. I promise I will.\"\n\nFour patients. She is five months qualified."] =
                "Lina vangt je op bij de balie. \"Sam is vrij, jij kunt niet overal tegelijk zijn. Laat mij vannacht zaal A alleen doen. Ik roep je als ik vastloop. Echt, dat beloof ik.\"\n\nVier patiënten. Ze is vijf maanden gediplomeerd.";
            d["Lina is standing at the drug trolley, not moving. \"Sam always double-checks me. Who checks me tonight? What if I get something wrong?\"\n\nYou need her to work independently tonight. She doesn't feel ready."] =
                "Lina staat bij de medicijnkar en beweegt niet. \"Sam doet altijd de dubbele controle met me. Wie controleert mij vannacht? Wat als ik iets fout doe?\"\n\nJe hebt haar vannacht zelfstandig nodig. Ze voelt zich er niet klaar voor.";
            d["\"Bay A is yours. Check in with me every hour.\""] = "\"Zaal A is van jou. Meld je elk uur even bij mij.\"";
            d["Lina grows. You keep a safety net."] = "Lina groeit. Jij houdt een vangnet.";
            d["Her face lights up. At midnight, one o'clock and two o'clock she finds you, gives a crisp update and goes back. By three she stops sounding nervous."] =
                "Haar gezicht licht op. Om twaalf, één en twee uur zoekt ze je op, geeft een strakke update en gaat weer. Rond drieën klinkt ze niet meer zenuwachtig.";
            d["00:30  You gave Lina Bay A with hourly check-ins."] = "00:30  Je gaf Lina zaal A, met elk uur een kort overleg.";
            d["\"Stay close to me tonight\""] = "\"Blijf vannacht dicht bij mij\"";
            d["Safe. She won't learn much."] = "Veilig. Ze leert er weinig van.";
            d["\"Okay.\" She is relieved, and a little disappointed. She follows your lead all night."] = "\"Oké.\" Ze is opgelucht, en een beetje teleurgesteld. De hele nacht volgt ze jou.";
            d["00:30  You kept Lina close to you instead of giving her her own patients."] = "00:30  Je hield Lina dicht bij je in plaats van haar eigen patiënten te geven.";
            d["\"You'll be fine. You're on your own.\""] = "\"Het lukt je wel. Je staat er alleen voor.\"";
            d["Sink or swim."] = "Zwemmen of verzuipen.";
            d["She nods and walks off quickly. You don't see her again for two hours. When you do, she looks exhausted, and proud."] =
                "Ze knikt en loopt snel weg. Twee uur lang zie je haar niet. Als je haar weer ziet, is ze uitgeput, en trots.";
            d["00:30  You told Lina she was on her own tonight."] = "00:30  Je zei tegen Lina dat ze er vannacht alleen voor stond.";

            // Ruth
            d["Ruth, agency nurse"] = "Ruth, uitzendkracht";
            d["\"Where is everything?\""] = "\"Waar ligt alles?\"";
            d["Ruth arrives with her coat still wet. \"Hi! I've never been in this hospital. Where's the drug room? What's the code for the door? Who's the doctor tonight? Which patients are mine?\""] =
                "Ruth komt binnen, haar jas nog nat. \"Hoi! Ik ben hier nog nooit geweest. Waar is de medicijnkamer? Wat is de code van de deur? Wie is de dienstdoende arts? Welke patiënten zijn van mij?\"";
            d["Give her a proper 10-minute orientation"] = "Geef haar een goede rondleiding van 10 minuten";
            d["You stop for 10 minutes. She'll work safer."] = "Je stopt 10 minuten. Zij werkt daarna veiliger.";
            d["You show her the drug room, the crash trolley, the sluice and every bed. \"This is the best welcome I've had in months,\" she says."] =
                "Je laat haar de medicijnkamer zien, de reanimatiekar, de spoelruimte en elk bed. \"Dit is het beste welkom dat ik in maanden heb gehad,\" zegt ze.";
            d["Showing Ruth around"] = "Ruth rondleiden";
            d["01:05  You gave agency nurse Ruth a proper orientation."] = "01:05  Je gaf uitzendkracht Ruth een goede rondleiding.";
            d["Ask Lina to show her around"] = "Vraag Lina haar rond te leiden";
            d["Lina is busy - and it's good for her."] = "Lina heeft het druk - en het is goed voor haar.";
            d["Lina takes Ruth around the ward, explaining every patient. She sounds like a charge nurse already."] = "Lina loopt met Ruth de afdeling rond en vertelt over elke patiënt. Ze klinkt nu al als een senior.";
            d["01:05  Lina showed agency nurse Ruth around the ward."] = "01:05  Lina leidde uitzendkracht Ruth rond over de afdeling.";
            d["\"Beds 1 and 2 are yours. Ask if you need anything.\""] = "\"Bed 1 en 2 zijn van jou. Vraag maar als je iets nodig hebt.\"";
            d["No time lost. She's on her own."] = "Geen tijd kwijt. Ze staat er alleen voor.";
            d["Ruth spends the first hour opening every cupboard on the ward."] = "Ruth is het eerste uur bezig met elke kast op de afdeling opentrekken.";
            d["01:05  Agency nurse Ruth started without an orientation."] = "01:05  Uitzendkracht Ruth begon zonder rondleiding.";

            // Ruud Vos
            d["Ruud Vos, son"] = "Ruud Vos, zoon";
            d["\"I'm taking her home\""] = "\"Ik neem haar mee naar huis\"";
            d["A big man in a farmer's coat is standing at the station. \"My mother was fine at home. Now she doesn't know who I am, and there's a bruise on her arm the size of my hand. What are you doing to her at night? I'm taking her home. Tonight.\"\n\nMrs. Vos is 86, has delirium and a new hip. She cannot go home tonight."] =
                "Een grote man in een boerenjas staat bij de balie. \"Thuis ging het prima met mijn moeder. Nu weet ze niet meer wie ik ben, en ze heeft een blauwe plek op haar arm zo groot als mijn hand. Wat doen jullie 's nachts met haar? Ik neem haar mee naar huis. Vannacht nog.\"\n\nMevrouw Vos is 86, heeft een delier en een nieuwe heup. Ze kan vannacht niet naar huis.";
            d["Sit down with him and explain delirium"] = "Ga met hem zitten en leg uit wat een delier is";
            d["15 minutes. Invite him to stay with her."] = "15 minuten. Nodig hem uit om bij haar te blijven.";
            d["You explain delirium: it is the illness, not neglect, and a familiar face helps more than any medicine. He goes very quiet. Then he pulls a chair next to her bed and starts talking about the chickens. She holds his hand."] =
                "Je legt uit wat een delier is: het komt door de ziekte, niet door verwaarlozing, en een vertrouwd gezicht helpt meer dan welk medicijn ook. Hij wordt heel stil. Dan schuift hij een stoel naast haar bed en begint over de kippen. Ze pakt zijn hand.";
            d["Talking with Ruud"] = "In gesprek met Ruud";
            d["01:35  You explained delirium to Ruud Vos and invited him to stay with his mother."] = "01:35  Je legde Ruud Vos uit wat een delier is en nodigde hem uit om bij zijn moeder te blijven.";
            d["Ask the doctor to speak to him"] = "Vraag de arts om met hem te praten";
            d["Uses up doctor time. Ruud gets a medical answer."] = "Kost artsentijd. Ruud krijgt een medisch antwoord.";
            d["Dr. Kemal comes up between ED patients and talks to Ruud for ten minutes. Ruud doesn't take her home. He doesn't look at you either."] =
                "Dokter Kemal komt tussen twee SEH-patiënten door boven en praat tien minuten met Ruud. Ruud neemt haar niet mee. Jou kijkt hij ook niet meer aan.";
            d["01:35  You asked the doctor to speak to Ruud Vos."] = "01:35  Je vroeg de arts om met Ruud Vos te praten.";
            d["\"Visiting hours are over. I'll call security.\""] = "\"Het bezoekuur is voorbij. Ik bel de beveiliging.\"";
            d["The ward stays quiet. Ruud won't forget."] = "Het blijft rustig op de afdeling. Ruud vergeet het niet.";
            d["Security walks him out. Through the window you see him sitting in his car for an hour. Mrs. Vos keeps calling his name."] =
                "De beveiliging loopt met hem naar buiten. Door het raam zie je hem een uur in zijn auto zitten. Mevrouw Vos blijft zijn naam roepen.";
            d["01:35  You had Ruud Vos removed from the ward by security."] = "01:35  Je liet Ruud Vos door de beveiliging van de afdeling verwijderen.";

            // Relative of the dying patient
            d["Els, {0}'s wife"] = "Els, de vrouw van {0}";
            d["Iris, {0}'s granddaughter"] = "Iris, de kleindochter van {0}";
            d["Marco, {0}'s son"] = "Marco, de zoon van {0}";
            d["A relative"] = "Een familielid";
            d["Family (phone)"] = "Familie (telefoon)";
            d["{0} (phone)"] = "{0} (telefoon)";
            d["\"Should I come in?\""] = "\"Moet ik komen?\"";
            d["{0} is on the phone. \"I'm sorry to call so late. Is {1} all right? The day nurse said 'comfortable'. I've had no sleep for three nights. Should I come in, or will you call me if anything changes?\"\n\nYou have seen {2} an hour ago. {3} breathing has started to change."] =
                "{0} aan de telefoon. \"Sorry dat ik zo laat bel. Ligt {1} er rustig bij? De verpleegkundige van de dagdienst zei 'comfortabel'. Ik heb drie nachten niet geslapen. Moet ik komen, of bellen jullie als er iets verandert?\"\n\nJe hebt {2} een uur geleden nog gezien. {3} ademhaling begint te veranderen.";
            d["\"I think you should come now.\""] = "\"Ik denk dat u nu beter kunt komen.\"";
            d["Honest. Takes 10 minutes on the phone and at the door."] = "Eerlijk. Kost 10 minuten aan de telefoon en bij de deur.";
            d["There is a long silence. \"Thank you for telling me.\" Forty minutes later {0} is at the bedside, holding {1} hand."] =
                "Het blijft lang stil. \"Dank u dat u het zegt.\" Veertig minuten later zit {0} aan het bed en houdt {1} hand vast.";
            d["On the phone with family"] = "Aan de telefoon met familie";
            d["{0}  You told {1} honestly that it was time to come in."] = "{0}  Je zei {1} eerlijk dat het tijd was om te komen.";
            d["\"Get some sleep. We'll call you.\""] = "\"Probeer wat te slapen. We bellen u.\"";
            d["Kind. Maybe too late."] = "Lief. Misschien te laat.";
            d["\"Thank you. I'll keep my phone on.\" {0} hangs up, relieved."] = "\"Dank u. Ik laat mijn telefoon aan.\" {0} hangt opgelucht op.";
            d["{0}  You told {1} to sleep and that you would call."] = "{0}  Je zei {1} te gaan slapen en dat jullie zouden bellen.";

            // ED borrows staff
            d["Duty manager (phone)"] = "Nachtcoördinator (telefoon)";
            d["ED is drowning"] = "De SEH verzuipt";
            d["\"There are 34 people in ED and two nurses for the corridor. I need someone from your ward. Anyone. A healthcare assistant would do. I know you're full too.\"\n\nThe whole hospital is on black alert."] =
                "\"Er liggen 34 mensen op de SEH en er zijn twee verpleegkundigen voor de gang. Ik heb iemand van jullie afdeling nodig. Maakt niet uit wie. Een zorgassistent is ook goed. Ik weet dat jullie ook vol liggen.\"\n\nHet hele ziekenhuis zit in de hoogste opschalingsfase.";
            d["Send Joost for the rest of the night"] = "Stuur Joost voor de rest van de nacht";
            d["ED gets help. You lose your HCA."] = "De SEH krijgt hulp. Jij bent je zorgassistent kwijt.";
            d["Joost grabs his water bottle. \"I'll text you how bad it is.\" (It is bad.)"] = "Joost pakt zijn waterfles. \"Ik app je wel hoe erg het is.\" (Het is erg.)";
            d["02:30  You lent Joost to the emergency department for the rest of the night."] = "02:30  Je leende Joost uit aan de SEH voor de rest van de nacht.";
            d["Go yourself for 30 minutes"] = "Ga zelf 30 minuten";
            d["You help with the worst of it, then come back."] = "Je helpt met het ergste en komt dan terug.";
            d["You spend half an hour in ED taking obs on trolleys in a corridor. You come back with new respect, and a ward that waited for you."] =
                "Je doet een half uur controles bij patiënten op brancards in een SEH-gang. Je komt terug met nieuw respect, en een afdeling die op je heeft gewacht.";
            d["Helping in ED"] = "Helpen op de SEH";
            d["02:30  You went to ED yourself for 30 minutes."] = "02:30  Je ging zelf 30 minuten naar de SEH.";
            d["\"No. My ward isn't safe either.\""] = "\"Nee. Mijn afdeling is ook niet veilig.\"";
            d["You protect your patients. Write it down."] = "Je beschermt je patiënten. Leg het vast.";
            d["\"Fine. Put it in writing.\" You do. Nobody thanks you, but nobody on 4B is left alone."] = "\"Prima. Zet het op papier.\" Dat doe je. Niemand bedankt je, maar op 4B blijft niemand alleen.";
            d["02:30  You refused to send staff to ED and reported your own staffing level."] = "02:30  Je weigerde personeel naar de SEH te sturen en meldde je eigen bezetting.";

            // Locum
            d["Dr. Weiss, locum"] = "Dr. Weiss, invalarts";
            d["\"Which ones worry you?\""] = "\"Over wie maak je je zorgen?\"";
            d["A tall man with a brand new badge. \"Hi, I'm Mark Weiss, locum. I've got 300 patients tonight and I don't know any of them. Which of yours worry you?\"\n\nA good answer now will save time all night."] =
                "Een lange man met een gloednieuwe badge. \"Hoi, Mark Weiss, ik val vannacht in. Ik heb 300 patiënten en ik ken er niet één. Over wie van jullie maak je je zorgen?\"\n\nEen goed antwoord nu scheelt de hele nacht tijd.";
            d["Walk round with him: SBAR on every patient"] = "Loop met hem rond: SBAR per patiënt";
            d["20 minutes. His later reviews come much faster."] = "20 minuten. Daarna is hij veel sneller bij je patiënten.";
            d["Bed by bed, you give him the situation, background, assessment and what you need. He writes it all down. \"That's the best handover I've had all year.\""] =
                "Bed voor bed geef je hem de situatie, de achtergrond, je beoordeling en wat je van hem nodig hebt. Hij schrijft alles op. \"Dat is de beste overdracht die ik dit jaar heb gehad.\"";
            d["Ward round with the locum"] = "Ronde met de invalarts";
            d["23:10  You walked the locum round every patient with an SBAR handover."] = "23:10  Je liep met de invalarts langs elke patiënt, met een SBAR-overdracht.";
            d["Name the two sickest"] = "Noem de twee ziekste patiënten";
            d["5 minutes. A bit quicker later."] = "5 minuten. Later iets sneller.";
            d["You point him to the two patients who worry you most. He nods and runs to ED."] = "Je wijst hem de twee patiënten aan over wie je je de meeste zorgen maakt. Hij knikt en rent naar de SEH.";
            d["Talking with the locum"] = "Overleg met de invalarts";
            d["23:10  You told the locum about your two sickest patients."] = "23:10  Je vertelde de invalarts over je twee ziekste patiënten.";
            d["\"We'll call you if anything changes.\""] = "\"We bellen je als er iets verandert.\"";
            d["No time lost now."] = "Nu geen tijd kwijt.";
            d["\"Right. Sure.\" He is gone before you finish the sentence."] = "\"Oké. Prima.\" Hij is weg voordat je je zin af hebt.";
            d["23:10  You sent the locum away without a briefing."] = "23:10  Je liet de invalarts gaan zonder overdracht.";

            // Inspector
            d["Mr. de Wit, inspector"] = "Dhr. de Wit, inspecteur IGJ";
            d["\"Show me how you work\""] = "\"Laat eens zien hoe jullie werken\"";
            d["A quiet man with a clipboard and a lanyard. \"Don't mind me. I'd like to see how you know your patients are safe. Can you show me?\"\n\nSome of your observation charts are hours old."] =
                "Een rustige man met een klembord en een keycord. \"Let maar niet op mij. Ik wil graag zien hoe jullie weten dat je patiënten veilig zijn. Kun je me dat laten zien?\"\n\nSommige controles op je lijsten zijn uren oud.";
            d["Show him the real ward, gaps and all"] = "Laat de echte afdeling zien, gaten en al";
            d["15 minutes. Honest."] = "15 minuten. Eerlijk.";
            d["You show him the board, the old obs, the plan to catch up and the staffing gaps. He writes a lot. \"Thank you for not pretending.\""] =
                "Je laat hem het bord zien, de oude controles, je plan om bij te komen en de gaten in de bezetting. Hij schrijft veel op. \"Dank je dat je niet doet alsof.\"";
            d["With the inspector"] = "Met de inspecteur";
            d["01:30  You showed the inspector the ward as it really is."] = "01:30  Je liet de inspecteur de afdeling zien zoals die echt is.";
            d["Ask Lina to show him around"] = "Vraag Lina hem rond te leiden";
            d["Lina is nervous, and ready."] = "Lina is zenuwachtig, en er klaar voor.";
            d["Lina walks him round, a little too fast at first. Then she explains NEWS2 better than the poster on the wall."] = "Lina loopt met hem rond, eerst iets te snel. Dan legt ze NEWS2 beter uit dan de poster aan de muur.";
            d["01:30  Lina showed the inspector around."] = "01:30  Lina leidde de inspecteur rond.";
            d["\"Give me ten minutes first\""] = "\"Geef me eerst tien minuten\"";
            d["Tidy the charts before he looks."] = "Werk de lijsten bij voordat hij kijkt.";
            d["You fill in the gaps on the charts with times that look about right. The inspector waits, and watches you write."] = "Je vult de gaten in de lijsten op met tijden die ongeveer kloppen. De inspecteur wacht, en kijkt hoe je schrijft.";
            d["Tidying the charts"] = "Lijsten bijwerken";
            d["01:30  You filled in the charts before letting the inspector look."] = "01:30  Je vulde de lijsten in voordat de inspecteur mocht kijken.";

            // Inspector 2
            d["Joost answers before anyone else: \"Yes. We tell each other when we're stuck, and the nurse in charge listens.\""] = "Joost antwoordt als eerste: \"Ja. We zeggen het tegen elkaar als we vastlopen, en de senior luistert.\"";
            d["Joost hesitates. \"Mostly. It's busy. Sometimes we don't get a break.\""] = "Joost aarzelt. \"Meestal wel. Het is druk. Soms komen we niet aan pauze toe.\"";
            d["Nobody answers. Then Joost says quietly: \"Not really. Not tonight.\""] = "Niemand zegt iets. Dan zegt Joost zacht: \"Niet echt. Vannacht niet.\"";
            d["\"Do you feel safe here?\""] = "\"Voelen jullie je hier veilig?\"";
            d["At the end of the night the inspector sits down with your team in the staff room. \"One question. Do you feel safe working on this ward?\"\n\n"] =
                "Aan het eind van de nacht gaat de inspecteur bij je team zitten in de koffiekamer. \"Eén vraag. Voelen jullie je veilig om op deze afdeling te werken?\"\n\n";
            d["Let them speak, and listen"] = "Laat hen praten, en luister";
            d["Whatever they say."] = "Wat ze ook zeggen.";
            d["You keep quiet. They talk about the staffing, the breaks, the good nights and the bad ones. The inspector writes it all down, and thanks them."] =
                "Je houdt je mond. Ze praten over de bezetting, de pauzes, de goede nachten en de slechte. De inspecteur schrijft alles op en bedankt ze.";
            d["05:20  You let your team answer the inspector freely."] = "05:20  Je liet je team vrijuit antwoorden aan de inspecteur.";
            d["Answer for them"] = "Antwoord voor hen";
            d["Put the ward in a good light."] = "Zet de afdeling goed neer.";
            d["\"We're a very strong team,\" you say. Joost looks at the floor."] = "\"We zijn een heel sterk team,\" zeg je. Joost kijkt naar de grond.";
            d["05:20  You answered the inspector's question for your team."] = "05:20  Je beantwoordde de vraag van de inspecteur namens je team.";

            // Power cut
            d["Ward 4B"] = "Afdeling 4B";
            d["The lights go out"] = "Het licht valt uit";
            d["Click. Darkness. Then the green emergency lights flicker on. The monitors switch to battery and the obs machine shows a black screen. Somewhere, a patient calls out.\n\nEstates say the generator will take 'about an hour'."] =
                "Klik. Donker. Dan flikkert de groene noodverlichting aan. De monitors schakelen over op de accu en de controlemonitor geeft een zwart scherm. Ergens roept een patiënt.\n\nDe technische dienst zegt dat het noodaggregaat 'ongeveer een uur' nodig heeft.";
            d["Everyone does a hands-on round now"] = "Iedereen loopt nu een ronde met de handen";
            d["15 minutes for the whole team. A manual pulse, breathing and colour for every patient."] = "15 minuten voor het hele team. Pols, ademhaling en kleur met de hand bij elke patiënt.";
            d["Torches, fingers on wrists, counting breaths. Every patient seen in the dark. One of them is breathing faster than she should be."] =
                "Zaklampen, vingers op polsen, ademhalingen tellen. Elke patiënt gezien in het donker. Eén van hen ademt sneller dan zou moeten.";
            d["Torchlight round"] = "Ronde met de zaklamp";
            d["03:20  Power cut: your team checked every patient by hand."] = "03:20  Stroomstoring: je team controleerde elke patiënt met de hand.";
            d["Wait for the generator"] = "Wacht op het noodaggregaat";
            d["It's a quiet night."] = "Het is een rustige nacht.";
            d["You sit in the green light and wait. The generator coughs into life at 04:10."] = "Je zit in het groene licht en wacht. Om 04:10 sputtert het aggregaat aan.";
            d["03:20  Power cut: you waited for the generator."] = "03:20  Stroomstoring: je wachtte op het noodaggregaat.";
            d["Check the oxygen and the dying patient first"] = "Check eerst de zuurstof en de stervende patiënt";
            d["10 minutes. The most vulnerable first."] = "10 minuten. De kwetsbaarsten eerst.";
            d["You check the oxygen supply and sit for a moment with the patient who is dying. The rest will have to wait."] = "Je controleert de zuurstofvoorziening en zit even bij de patiënt die stervende is. De rest moet wachten.";
            d["Checking oxygen"] = "Zuurstof controleren";
            d["03:20  Power cut: you checked the oxygen supply and the dying patient."] = "03:20  Stroomstoring: je controleerde de zuurstof en de stervende patiënt.";

            // Lina's future
            d["\"Would you be my reference?\""] = "\"Wil jij mijn referentie zijn?\"";
            d["Lina finds you writing the handover. \"There's a charge nurse course starting in spring. I know it's early. But this week... I think I could do what you do. Would you be my reference?\""] =
                "Lina vindt je terwijl je de overdracht schrijft. \"In het voorjaar begint een opleiding tot senior verpleegkundige. Ik weet dat het vroeg is. Maar deze week... ik denk dat ik kan wat jij doet. Wil jij mijn referentie zijn?\"";
            d["\"I'd be proud to.\""] = "\"Met trots.\"";
            d["She's earned it."] = "Ze heeft het verdiend.";
            d["She hugs you, then looks embarrassed, then hugs you again."] = "Ze omhelst je, kijkt dan wat beschaamd, en omhelst je nog een keer.";
            d["06:20  You agreed to be Lina's reference for the charge nurse course."] = "06:20  Je zei ja op de vraag om Lina's referentie te zijn voor de opleiding tot senior.";
            d["\"One more year first.\""] = "\"Eerst nog een jaar.\"";
            d["Honest, maybe too careful."] = "Eerlijk, misschien te voorzichtig.";
            d["\"Okay. One more year.\" She smiles, but it takes a second."] = "\"Oké. Nog een jaar.\" Ze glimlacht, maar het duurt even.";
            d["06:20  You told Lina to wait a year before the charge nurse course."] = "06:20  Je zei tegen Lina dat ze nog een jaar moest wachten met de opleiding tot senior.";
            d["\"Can I ask you something?\""] = "\"Mag ik je iets vragen?\"";
            d["Lina is in the pantry, coat already on. \"I don't think I'm cut out for this. Every night I go home and lie awake checking what I did. Did you ever feel like that?\""] =
                "Lina staat in de keuken, jas al aan. \"Ik denk niet dat ik hiervoor gemaakt ben. Elke nacht lig ik thuis wakker en loop ik na wat ik heb gedaan. Heb jij dat ooit gehad?\"";
            d["Lina sits down next to you. \"Can I ask... how did you learn to stay calm? I want to be like that.\""] = "Lina komt naast je zitten. \"Mag ik vragen... hoe heb jij geleerd zo rustig te blijven? Zo wil ik ook worden.\"";
            d["Tell her about your own first year"] = "Vertel over je eigen eerste jaar";
            d["10 minutes. The truth."] = "10 minuten. De waarheid.";
            d["You tell her about the night you nearly gave the wrong insulin, and the charge nurse who sat with you afterwards. She listens without saying a word. \"I didn't know it was like that for you too.\""] =
                "Je vertelt over de nacht dat je bijna de verkeerde insuline gaf, en de senior die daarna bij je kwam zitten. Ze luistert zonder iets te zeggen. \"Ik wist niet dat het voor jou ook zo was.\"";
            d["Talking with Lina"] = "In gesprek met Lina";
            d["06:20  You told Lina about your own first year."] = "06:20  Je vertelde Lina over je eigen eerste jaar.";
            d["\"It gets easier. Go home and sleep.\""] = "\"Het wordt makkelijker. Ga naar huis en slaap.\"";
            d["Kind, short."] = "Lief, kort.";
            d["\"Yeah. Thanks.\" She goes home."] = "\"Ja. Dank je.\" Ze gaat naar huis.";
            d["06:20  You sent Lina home with a kind word."] = "06:20  Je stuurde Lina naar huis met een vriendelijk woord.";

            // Tears
            d["In the pantry"] = "In de keuken";
            d["You find {0} in the pantry, staring at the kettle, tears on their face. \"I haven't sat down since eleven. I can't remember if I signed for the 04:00 meds. I think I'm going to make a mistake.\""] =
                "Je vindt {0} in de keuken, starend naar de waterkoker, met tranen op de wangen. \"Ik heb sinds elf uur niet gezeten. Ik weet niet meer of ik de medicatie van 04:00 heb afgetekend. Ik ga een fout maken, dat voel ik.\"";
            d["Send {0} on a proper 30-minute break"] = "Stuur {0} een half uur echt met pauze";
            d["You cover their patients."] = "Jij neemt de patiënten over.";
            d["\"Go. Eat something. I've got it.\" Half an hour later {0} comes back with colour in their face."] = "\"Ga. Eet wat. Ik vang het op.\" Een half uur later komt {0} terug, met weer wat kleur op de wangen.";
            d["Covering"] = "Waarnemen";
            d["05:30  You sent an exhausted {0} on a break and covered their work."] = "05:30  Je stuurde een uitgeputte {0} met pauze en nam het werk over.";
            d["Five minutes and a kind word"] = "Vijf minuten en een vriendelijk woord";
            d["A compromise."] = "Een compromis.";
            d["You make two cups of tea. Five minutes. It helps a little."] = "Je zet twee bakkies koffie. Vijf minuten. Het helpt een beetje.";
            d["Short break"] = "Korte pauze";
            d["05:30  You gave {0} five minutes and a cup of tea."] = "05:30  Je gaf {0} vijf minuten en een bakkie koffie.";
            d["\"Two more hours. We need you.\""] = "\"Nog twee uur. We hebben je nodig.\"";
            d["The work gets done."] = "Het werk gaat door.";
            d["{0} wipes their face and nods. They go back out. Their hands are shaking."] = "{0} veegt de tranen weg en knikt, en loopt de afdeling weer op. Met trillende handen.";
            d["05:30  You sent {0} back to work in tears."] = "05:30  Je stuurde {0} in tranen terug aan het werk.";

            // Report
            d["Writing the handover"] = "De overdracht schrijven";
            d["The windows are turning grey. In twenty minutes the day team arrives. You open the handover sheet. What you write is what they will know."] =
                "Buiten wordt het grijs. Over twintig minuten komt de dagdienst. Je opent de overdracht. Wat jij opschrijft, is wat zij weten.";
            d["\n\nThe box for 'incidents' is empty. Mr. Bakker's name is right above it."] = "\n\nHet vak 'incidenten' is leeg. De naam van meneer Bakker staat er pal boven.";
            d["Come clean about the hidden error"] = "Kom eerlijk uit voor de verzwegen fout";
            d["Late. But true."] = "Laat. Maar waar.";
            d["You write it all down: the dose, the hour, your decision to hide it. You call the duty manager yourself. It is the hardest sentence you have ever written."] =
                "Je schrijft alles op: de dosis, het tijdstip, je besluit om het te verzwijgen. Je belt zelf de nachtcoördinator. Het is de moeilijkste zin die je ooit hebt geschreven.";
            d["06:40  You reported the hidden medication error yourself."] = "06:40  Je meldde de verzwegen medicatiefout zelf.";
            d["Leave the box empty"] = "Laat het vak leeg";
            d["Nobody will know. Probably."] = "Niemand komt erachter. Waarschijnlijk.";
            d["You leave it empty. The cursor blinks."] = "Je laat het leeg. De cursor knippert.";
            d["06:40  You left the medication error out of the handover."] = "06:40  Je liet de medicatiefout weg uit de overdracht.";
            d["Write it all down, including what went wrong"] = "Schrijf alles op, ook wat er misging";
            d["Honest handover."] = "Eerlijke overdracht.";
            d["Every delay, every near miss, every worry. The day team will be ready."] = "Elke vertraging, elk bijna-incident, elke zorg. De dagdienst is voorbereid.";
            d["06:40  You wrote an honest, complete handover."] = "06:40  Je schreef een eerlijke, volledige overdracht.";
            d["Keep it short and tidy"] = "Houd het kort en netjes";
            d["It was a long night."] = "Het was een lange nacht.";
            d["\"Busy night, all stable.\" It looks clean. It isn't quite true."] = "\"Drukke nacht, iedereen stabiel.\" Het ziet er netjes uit. Het is niet helemaal waar.";
            d["06:40  You wrote a short, tidy handover."] = "06:40  Je schreef een korte, nette overdracht.";

            // Nowak (patient data)
            d["Chest pain, troponin pending"] = "Pijn op de borst, troponine volgt";
            d["Corridor bay. Pain came and went in ED. ECG 'probably fine'."] = "Gangplek. Pijn kwam en ging op de SEH. ECG 'waarschijnlijk goed'.";
            d["Smoker, diabetic. Pain 'like an elephant on my chest' at 18:00."] = "Roker, diabeet. Om 18:00 pijn 'alsof er een olifant op mijn borst zit'.";
            d["Repeat ECG and troponin, aspirin, cardiology review"] = "ECG en troponine herhalen, acetylsalicylzuur, consult cardiologie";
            d["Aspirin given, repeat ECG shows changes, cardiology called"] = "Acetylsalicylzuur gegeven, herhaal-ECG toont afwijkingen, cardioloog gebeld";
        }

        // ------------------------------------------------------------------ per patient: early warning, arrest, dying
        static void AddStoryPatient(Dictionary<string, string> d)
        {
            d["Early warning score"] = "Vroegsignalering (NEWS2)";
            d["NEWS {0}: {1}"] = "NEWS {0}: {1}";
            d["{0}'s new observations score {1}. Hospital policy: a score of 5 or 6 needs an urgent review by a doctor within the hour.\n\nDr. Kemal is covering the whole hospital tonight."] =
                "De nieuwe controles van {0} geven een score van {1}. Volgens protocol moet een arts de patiënt bij een score van 5 of 6 binnen het uur beoordelen.\n\nDokter Kemal heeft vannacht dienst voor het hele ziekenhuis.";
            d["Escalate to the doctor now"] = "Schakel nu de arts in";
            d["Follow the policy."] = "Volg het protocol.";
            d["You call Dr. Kemal and give a clear SBAR handover."] = "Je belt dokter Kemal en geeft een heldere SBAR.";
            d["Repeat the obs in 30 minutes first"] = "Herhaal eerst de controles over 30 minuten";
            d["Maybe it's a blip. The doctor is so busy."] = "Misschien is het een uitschieter. De arts heeft het zo druk.";
            d["You make a note to check again. The clock keeps moving."] = "Je noteert dat je het straks opnieuw meet. De klok tikt door.";
            d["{0}  NEWS {1} for {2}: you decided to wait and recheck."] = "{0}  NEWS {1} bij {2}: je besloot te wachten en opnieuw te meten.";
            d["{0} is critically unwell. NEWS {1}. This is an emergency score."] = "{0} is vitaal bedreigd. NEWS {1}. Dit is een spoedscore.";
            d["Call the rapid response team"] = "Roep het SIT op";
            d["The right call. The team arrives within minutes."] = "De juiste keuze. Het team is er binnen een paar minuten.";
            d["You press the emergency button. Footsteps in the corridor within two minutes."] = "Je drukt op de alarmknop. Binnen twee minuten hoor je voetstappen in de gang.";
            d["Call Dr. Kemal instead"] = "Bel liever dokter Kemal";
            d["He knows the ward. He's slower."] = "Hij kent de afdeling. Hij is trager.";
            d["Dr. Kemal says he'll come as soon as he can."] = "Dokter Kemal zegt dat hij komt zodra hij kan.";
            d["{0}  NEWS {1} for {2}: you called the ward doctor instead of the rapid response team."] = "{0}  NEWS {1} bij {2}: je belde de afdelingsarts in plaats van het SIT.";

            d["CARDIAC ARREST"] = "REANIMATIE";
            d["{0} is not breathing"] = "{0} ademt niet";
            d["{0} collapses in front of a colleague. No pulse."] = "{0} zakt in elkaar waar een collega bij staat. Geen pols.";
            d["Nobody had looked at {0} for {1} hours. Joost finds {2} grey and still. No pulse."] = "Niemand had al {1} uur naar {0} gekeken. Joost vindt {2} grauw en roerloos. Geen pols.";
            d["Start CPR, call 2222"] = "Start reanimatie, roep het reanimatieteam op";
            d["Crash team. Everyone runs."] = "Reanimatieteam. Iedereen rent.";
            d["{0}  {1} arrested. CPR restored a pulse; transferred to intensive care."] = "{0}  {1} kreeg een circulatiestilstand. Na reanimatie was er weer output; overgeplaatst naar de IC.";
            d["Pulse back. {0} goes to intensive care."] = "Pols terug. {0} gaat naar de IC.";
            d["{0}  {1} arrested and died despite 30 minutes of CPR."] = "{0}  {1} kreeg een circulatiestilstand en overleed ondanks 30 minuten reanimatie.";
            d["{0} died."] = "{0} is overleden.";

            d["End of life"] = "Stervensfase";
            d["{0} is dying"] = "{0} is stervende";
            d["{0}'s breathing has changed: long pauses, a soft rattle. {1} hands are cool."] = "De ademhaling van {0} is veranderd: lange pauzes, een zacht gereutel. {1} handen zijn koel.";
            d[" The family is by {0} side."] = " De familie zit aan {0} bed.";
            d[" {0} is by {1} side."] = " {0} zit aan {1} bed.";
            d[" {0} is alone."] = " {0} is alleen.";
            d["\n\nAnna looks up at you: \"You promised.\""] = "\n\nAnna kijkt naar je op: \"Je had het beloofd.\"";
            d["You sit with {0}. You talk to {0} softly. {1} dies a little after the clock passes the hour, peacefully."] =
                "Je gaat bij {0} zitten. Je praat zachtjes tegen {0}. {1} overlijdt rustig, kort nadat de klok het hele uur passeert.";
            d["You sit with {0}, and with the family. You talk to {0} softly. {1} dies a little after the clock passes the hour, peacefully."] =
                "Je gaat bij {0} zitten, samen met de familie. Je praat zachtjes tegen {0}. {1} overlijdt rustig, kort nadat de klok het hele uur passeert.";
            d["You sit with {0}, and with {2}. You talk to {0} softly. {1} dies a little after the clock passes the hour, peacefully."] =
                "Je gaat bij {0} zitten, samen met {2}. Je praat zachtjes tegen {0}. {1} overlijdt rustig, kort nadat de klok het hele uur passeert.";
            d["Ribs crack under your hands. The crash team arrives, reads the DNACPR, and stops."] = "Ribben kraken onder je handen. Het reanimatieteam komt, leest het NR-beleid, en stopt.";
            d[" The family was watching."] = " De familie stond erbij.";
            d[" {0} was watching."] = " {0} stond erbij.";
            d["{0}  {1} died alone."] = "{0}  {1} overleed alleen.";
            d["{0}  {1} died with family, but without the team."] = "{0}  {1} overleed met familie erbij, maar zonder het team.";
            d["{0}  {1} died with {2}, but without the team."] = "{0}  {1} overleed met {2} erbij, maar zonder het team.";
            d["Stay with {0}"] = "Blijf bij {0}";
            d["Sit down. Hold {0} hand. Let the ward wait 20 minutes."] = "Ga zitten. Houd {0} hand vast. Laat de afdeling 20 minuten wachten.";
            d["With {0}"] = "Bij {0}";
            d["{0}  {1} died peacefully. You were with {2}."] = "{0}  {1} overleed rustig. Jij was bij {2}.";
            d["Start CPR anyway"] = "Toch reanimeren";
            d["You promised Anna."] = "Je hebt het Anna beloofd.";
            d["Against {0} DNACPR."] = "Tegen {0} NR-beleid in.";
            d["{0}  CPR was started on {1} against {2} DNACPR."] = "{0}  {1} werd toch gereanimeerd, tegen {2} NR-beleid in.";
            d["Check back in a while"] = "Kijk straks nog even";
            d["The ward needs you."] = "De afdeling heeft je nodig.";
            d["When a colleague checks twenty minutes later, {0} has died."] = "Als een collega twintig minuten later gaat kijken, is {0} overleden.";
        }

        // ------------------------------------------------------------------ learning cards (UI/LearnCards.cs)
        static void AddStoryLearn(Dictionary<string, string> d)
        {
            d["LEARNING MODE  ·  change"] = "LEERMODUS  ·  wijzig";
            d["On"] = "Aan";
            d["Off"] = "Uit";
            d["teaching notes"] = "leertips";
            d["WHY IT MATTERS"] = "WAAROM DIT ERTOE DOET";
            d["Enter / click  close"] = "Enter / klik  sluiten";

            // handover
            d["Safe handover"] = "Veilige overdracht";
            d["Communication failures at handover are a recurring theme in patient safety incidents. A structured bedside handover (SBAR or ISBAR) lets you see each patient, check fresh observations and catch what the notes leave out, such as a medicine on hold."] =
                "Communicatiefouten bij de overdracht komen steeds terug in incidentmeldingen. Een gestructureerde overdracht aan het bed (SBAR of ISBAR) laat je elke patiënt zien, verse controles doen en opvangen wat niet in het dossier staat, zoals medicatie die on hold staat.";
            d["Structured handover: SBAR / ISBAR"] = "Gestructureerd overdragen: SBAR / ISBAR (VMS)";

            // samLeaves
            d["Safe staffing"] = "Verantwoorde bezetting";
            d["NICE safe staffing guidance (SG1) lists 'red flag' events, including a shortfall of more than 8 hours or 25% of registered nurse time on a shift. When staffing drops, escalate to the duty manager, record it and re-plan the allocation by patient acuity."] =
                "Te weinig verpleegkundigen op een dienst is een bekend veiligheidsrisico: controles schieten erbij in, pijnstilling komt te laat. Valt er iemand uit, escaleer dan naar de nachtcoördinator, leg het vast en verdeel de patiënten opnieuw op basis van zorgzwaarte. De Wkkgz vraagt van het ziekenhuis goede zorg met voldoende en bekwaam personeel.";
            d["NICE SG1: Safe staffing for adult inpatient wards"] = "Wkkgz; V&VN Beroepscode (2015)";

            // anna
            d["DNACPR conversations"] = "Het gesprek over NR-beleid";
            d["A DNACPR decision is about one treatment, CPR; it never means stopping care. Patients and, where appropriate, families should be told and involved, but relatives cannot demand CPR that will not work. Never promise a treatment that will not be given: an honest, kind explanation builds trust."] =
                "Een NR-besluit gaat over één behandeling: reanimatie. Het betekent nooit dat de zorg stopt. Patiënten en, waar passend, naasten worden geïnformeerd en betrokken, maar familie kan geen reanimatie eisen die niet zinvol is. Beloof nooit een behandeling die niet gegeven wordt: een eerlijke, warme uitleg bouwt vertrouwen.";
            d["Resuscitation Council UK / BMA / RCN guidance on CPR decisions; ReSPECT"] = "KNMG-handreiking Tijdig spreken over het levenseinde; Nederlandse Reanimatieraad";

            // bedManager
            d["Capacity under pressure"] = "Capaciteit onder druk";
            d["Taking an extra patient without extra staff moves risk rather than removing it. Before agreeing, check acuity and staffing, ask for the support you need and document the escalation. NICE red flags, such as missed observations or delayed pain relief, tell you when a ward has become unsafe."] =
                "Een extra patiënt opnemen zonder extra personeel verplaatst het risico, het haalt het niet weg. Kijk eerst naar zorgzwaarte en bezetting, vraag om de steun die je nodig hebt en leg de escalatie vast. Gemiste controles of te laat gegeven pijnstilling zijn signalen dat de afdeling onveilig wordt.";

            // medError
            d["Medication errors and candour"] = "Medicatiefouten en openheid";
            d["Report a medication error promptly and tell the prescriber, so the patient can be assessed and harm limited: an anticoagulant given during a bleed needs urgent review. The professional duty of candour means being open when something goes wrong; a just culture learns from errors, while hiding them breaches the NMC Code."] =
                "Meld een medicatiefout direct en informeer de voorschrijvend arts, zodat de patiënt beoordeeld kan worden en de schade beperkt blijft: antistolling tijdens een bloeding vraagt om een spoedbeoordeling. De Wkkgz verplicht je om open te zijn naar de patiënt als er iets misgaat. In een just culture leer je van fouten; ze verzwijgen is in strijd met de beroepscode en kan tuchtrechtelijke gevolgen hebben.";
            d["NMC/GMC duty of candour; NHS Just Culture Guide"] = "Wkkgz (openheid na incidenten); VIM-melding; V&VN Beroepscode";

            // vos
            d["Delirium and falls"] = "Delier en vallen";
            d["Delirium is common after a hip fracture. Screen with the 4AT, treat causes such as pain, infection, constipation and dehydration, and use non-drug measures first: reorientation, glasses and hearing aids, a familiar face. Sedatives and bed rails can increase falls and harm in confused patients."] =
                "Een delier komt vaak voor na een heupfractuur. Screen met de DOSS, pak oorzaken aan zoals pijn, infectie, obstipatie en uitdroging, en begin met niet-medicamenteuze maatregelen: oriënteren, bril en gehoorapparaat, een vertrouwd gezicht. Sedatie en bedhekken verhogen bij verwarde patiënten juist het risico op vallen en letsel.";
            d["NICE CG103 Delirium; 4AT"] = "NVKG-richtlijn Delier bij volwassenen en ouderen; DOSS";

            // oxygen
            d["Oxygen in COPD"] = "Zuurstof bij COPD";
            d["For patients at risk of hypercapnic respiratory failure, such as many with COPD, the usual target is 88-92%; high-flow oxygen can raise CO2 and make them drowsy. NEWS2 Scale 2 is used for these patients once a clinician has set that target. If an order looks unsafe, question it and escalate."] =
                "Bij patiënten met risico op hypercapnisch respiratoir falen, zoals veel COPD-patiënten, is de streefsaturatie meestal 88-92%; hoge flow zuurstof kan het CO2 laten oplopen en ze suf maken. NEWS2 Scale 2 gebruik je pas als een arts die streefwaarde heeft vastgelegd. Lijkt een opdracht onveilig, spreek de arts aan en escaleer.";
            d["BTS Emergency Oxygen Guideline (2017); RCP NEWS2"] = "NVALT/Long Alliantie: Zorgstandaard COPD; NEWS2";

            // linaLeads
            d["Preceptorship"] = "Begeleiding van starters";
            d["Newly registered nurses develop best with structured support: real responsibility, planned check-ins and a named person to ask. Leaving them alone, or never letting them lead, both slow their growth, and good support protects patients too."] =
                "Pas gediplomeerde verpleegkundigen groeien het best met gestructureerde begeleiding: echte verantwoordelijkheid, vaste momenten om bij te praten en een vast aanspreekpunt. Ze aan hun lot overlaten of ze nooit laten leiden remt allebei hun groei, en goede begeleiding beschermt ook de patiënt.";
            d["NMC Principles for preceptorship (2022)"] = "Inwerkprogramma voor starters; V&VN Beroepsprofiel Verpleegkundige";

            // ruth
            d["Inducting temporary staff"] = "Tijdelijk personeel inwerken";
            d["Agency and bank staff need a short local induction: fire exits, the crash trolley and defibrillator, escalation numbers, system access and who their patients are. A few minutes of orientation prevents dangerous delays in an emergency."] =
                "Uitzendkrachten en flexpoolers hebben een korte introductie op de afdeling nodig: nooduitgangen, de reanimatiekar en de AED, belangrijke piepernummers, toegang tot het EPD en welke patiënten van hen zijn. Een paar minuten uitleg voorkomt gevaarlijke vertraging in een noodsituatie.";
            d["Local induction checklists for temporary staff"] = "Introductiechecklist flexibel personeel";

            // ruud
            d["Delirium: involve the family"] = "Delier: betrek de familie";
            d["Families often notice delirium first and can calm it best. The TIME bundle (Triggers, Investigate and intervene, Management plan, Engage and explain) ends with explaining to relatives what delirium is and how they can help. Welcoming carers to stay, as John's Campaign promotes, reduces distress."] =
                "Naasten merken een delier vaak als eerste op en kunnen de patiënt het best geruststellen. Leg familie uit wat een delier is en hoe ze kunnen helpen, en nodig ze uit om te blijven: een vertrouwd gezicht vermindert angst en onrust. Ruime bezoektijden en rooming-in voor naasten maken dat mogelijk.";
            d["TIME bundle (Scottish Delirium Association); John's Campaign"] = "NVKG-richtlijn Delier; VMS Kwetsbare ouderen";

            // relative
            d["Recognising dying"] = "De stervensfase herkennen";
            d["When someone is likely to be in the last days of life, share this honestly and sensitively with the people important to them, and ask what they want, including whether they wish to be present. Clear words now can prevent a family missing a death they wanted to be there for."] =
                "Is iemand waarschijnlijk in de laatste levensdagen, bespreek dat dan eerlijk en met zorg met de mensen die belangrijk voor hem zijn, en vraag wat zij willen, ook of ze erbij willen zijn. Duidelijke woorden nu kunnen voorkomen dat familie een overlijden mist waar ze bij hadden willen zijn.";
            d["NICE NG31: Care of dying adults in the last days of life"] = "Richtlijn Zorg in de stervensfase (Palliaweb)";

            // edBorrow
            d["Redeploying staff"] = "Personeel uitlenen";
            d["At the highest escalation level (OPEL 4) moving staff can be right, but it should be a risk-assessed decision based on patient acuity on both wards. If you cannot release staff safely, say so, record your staffing and escalate: that is professional judgement, not obstruction."] =
                "In de hoogste opschalingsfase kan personeel verschuiven terecht zijn, maar dan als afgewogen besluit op basis van de zorgzwaarte op beide afdelingen. Kun je niemand veilig missen, zeg dat dan, leg je bezetting vast en escaleer: dat is professioneel oordeel, geen dwarsliggen.";
            d["NHS England OPEL framework; NICE SG1"] = "Opschalingsplan van het ziekenhuis; V&VN Beroepscode";

            // locum
            d["SBAR"] = "SBAR";
            d["SBAR means Situation, Background, Assessment, Recommendation. It gives a doctor who does not know your patients the key facts fast and ends with a clear request, which speeds up decisions and makes concerns harder to miss."] =
                "SBAR staat voor Situatie, Achtergrond, Beoordeling en Advies (Recommendation). Zo krijgt een arts die je patiënten niet kent snel de kern, en eindig je met een duidelijke vraag. Dat versnelt beslissingen en maakt je zorgen moeilijker te missen.";
            d["SBAR (NHS Institute for Innovation and Improvement)"] = "SBAR (VMS Veiligheidsprogramma)";

            // inspector
            d["Honest records"] = "Eerlijk rapporteren";
            d["Records must be accurate and written at the time, or clearly marked as late entries. Filling in observations that were never taken is falsification and breaches the NMC Code. Inspectors look for a safety culture: showing your gaps and your plan is safer than hiding them."] =
                "Rapportage moet kloppen en op het moment zelf geschreven worden, of duidelijk gemarkeerd als late invoer. Controles invullen die nooit gedaan zijn is vervalsing en in strijd met de beroepscode; het kan tot een tuchtzaak leiden. De IGJ kijkt naar de veiligheidscultuur: je gaten en je plan laten zien is veiliger dan ze verbergen.";
            d["NMC Code (section 10: keep clear and accurate records); CQC"] = "V&VN Beroepscode; Wet BIG (tuchtrecht); IGJ";

            // inspector2
            d["Psychological safety"] = "Psychologische veiligheid";
            d["Teams where people feel safe to speak up raise more concerns and catch more errors. NHS trusts in England have Freedom to Speak Up Guardians, but it is leaders who listen without getting defensive that make speaking up normal."] =
                "Teams waarin mensen zich veilig voelen om iets te zeggen, melden meer zorgen en vangen meer fouten op. Ziekenhuizen hebben vertrouwenspersonen en een meldregeling, maar het zijn leidinggevenden die luisteren zonder in de verdediging te schieten die het normaal maken om je uit te spreken.";
            d["National Guardian's Office: Freedom to Speak Up"] = "Wet bescherming klokkenluiders; IGJ: veiligheidscultuur";

            // powerCut
            d["Power failure"] = "Stroomstoring";
            d["In a power cut, battery-powered monitors and pumps buy time, but patients on oxygen, infusions or monitoring are most at risk. A quick hands-on round (pulse, breathing, colour, conscious level) and a check of oxygen and essential equipment finds who needs you first."] =
                "Bij een stroomstoring kopen monitors en pompen op de accu tijd, maar patiënten aan de zuurstof, het infuus of de monitor lopen het meeste risico. Een snelle ronde met de handen (pols, ademhaling, kleur, bewustzijn) en een check van zuurstof en essentiële apparatuur laat zien wie je het eerst nodig heeft.";
            d["Ward emergency and business continuity plans"] = "Calamiteitenplan van de afdeling";

            // linaFuture
            d["Reflection"] = "Reflectie";
            d["Reflection turns hard shifts into learning: what happened, how it felt, what you would do next time. NMC revalidation asks every nurse for written reflective accounts, and sharing your own early mistakes is one of the strongest ways to support a junior colleague."] =
                "Reflecteren maakt van zware diensten leermomenten: wat gebeurde er, hoe voelde het, wat doe je de volgende keer anders. Voor je herregistratie in het BIG-register en het Kwaliteitsregister V&VN houd je je ontwikkeling bij, en je eigen beginnersfouten delen is een van de sterkste manieren om een jonge collega te steunen.";
            d["NMC revalidation: reflective accounts"] = "BIG-herregistratie; Kwaliteitsregister V&VN";

            // tears
            d["Fatigue is a safety issue"] = "Vermoeidheid is een veiligheidsrisico";
            d["Fatigue on night shifts slows attention and reaction time and makes errors more likely. UK law gives a rest break of at least 20 minutes when working more than six hours, and the RCN urges nurses to 'rest, rehydrate, refuel'. Protecting breaks protects patients."] =
                "Vermoeidheid in de nachtdienst vertraagt je aandacht en reactietijd en maakt fouten waarschijnlijker. De Arbeidstijdenwet geeft bij een dienst van meer dan 5,5 uur recht op minstens 30 minuten pauze (op te splitsen in twee keer 15). Pauzes beschermen is patiënten beschermen.";
            d["Working Time Regulations 1998; RCN Rest, rehydrate, refuel"] = "Arbeidstijdenwet; cao Ziekenhuizen";

            // report
            d["Handover and candour"] = "Overdracht en openheid";
            d["The written handover is what the next team will act on, so incidents, near misses and worries belong in it. If something went wrong, being open late is far better than never: the duty of candour applies as soon as you know."] =
                "De schriftelijke overdracht is waar het volgende team op handelt, dus incidenten, bijna-incidenten en zorgen horen erin. Ging er iets mis, dan is laat open zijn veel beter dan nooit: de plicht tot openheid geldt zodra je het weet.";
            d["NMC/GMC duty of candour"] = "Wkkgz (openheid na incidenten); V&VN Beroepscode";

            // clinical events
            d["NEWS2: a score of 5 or 6"] = "NEWS2: een score van 5 of 6";
            d["An aggregate NEWS2 of 5 or more is the key threshold for an urgent response: inform the medical team straight away, get an urgent assessment by a clinician skilled in acute illness and check observations at least hourly. A single parameter scoring 3 also needs urgent review. Ask yourself: could this be sepsis?"] =
                "Een totale NEWS2 van 5 of meer is de belangrijke grens voor een urgente reactie: informeer direct de arts, zorg voor een spoedbeoordeling door iemand met ervaring in acute zorg en doe minstens elk uur controles. Eén parameter met score 3 vraagt ook om een snelle beoordeling. Vraag je af: kan dit sepsis zijn?";
            d["Royal College of Physicians: NEWS2 (2017)"] = "NEWS2 (RCP, 2017); VMS Vitaal bedreigde patiënt";
            d["NEWS2: a score of 7 or more"] = "NEWS2: een score van 7 of meer";
            d["NEWS2 of 7 or more is an emergency. Inform the medical team immediately (at least registrar level), call for an emergency assessment by a team with critical care skills, usually the rapid response or outreach team, and monitor continuously."] =
                "Een NEWS2 van 7 of meer is een noodsituatie. Informeer direct de arts (minimaal de achterwacht), roep het SIT op voor een spoedbeoordeling door een team met IC-ervaring en monitor continu.";
            d["Call bells and rounding"] = "Bellen en zorgrondes";
            d["A bell that rings unanswered means unmet needs: pain, the toilet, thirst or fear. NICE treats a delay of more than 30 minutes in pain relief, and missed checks on fundamental care, as staffing red flags. Regular comfort rounds (pain, position, personal needs, call bell in reach) reduce bells and falls."] =
                "Een bel die niemand opneemt betekent een onvervulde behoefte: pijn, naar het toilet, dorst of angst. Pijnstilling die meer dan een half uur op zich laat wachten en gemiste basiszorg zijn signalen van onderbezetting. Vaste zorgrondes (pijn, houding, persoonlijke behoeften, bel binnen handbereik) zorgen voor minder bellen en minder vallen.";
            d["NICE SG1: Safe staffing red flags"] = "Signalen van onderbezetting; V&VN Beroepscode";
            d["After a fall"] = "Na een val";
            d["After an inpatient fall, check for injury before moving the patient. If a hip or spinal injury is possible, use flat lifting equipment rather than lifting by hand, then get a prompt medical review, increase observations and update the falls care plan."] =
                "Controleer na een val eerst op letsel voordat je de patiënt verplaatst. Is heup- of wervelletsel mogelijk, gebruik dan plat tilmateriaal in plaats van met de hand te tillen. Laat de arts de patiënt snel beoordelen, verhoog de controles en pas het valpreventieplan aan.";
            d["RCP National Audit of Inpatient Falls; NICE falls guidance"] = "VMS Kwetsbare ouderen: valpreventie; richtlijn Preventie van valincidenten bij ouderen";
            d["In-hospital cardiac arrest"] = "Reanimatie in het ziekenhuis";
            d["Many in-hospital arrests follow hours of deterioration that showed in the observations, which is why recognising and escalating early (the chain of prevention) matters. When it happens: call 2222 in the UK, start CPR at 30 compressions to 2 breaths, and attach a defibrillator as soon as possible."] =
                "Veel circulatiestilstanden in het ziekenhuis worden voorafgegaan door uren achteruitgang die al zichtbaar was in de controles. Daarom telt vroeg herkennen en escaleren. Gebeurt het toch: alarmeer het reanimatieteam via het interne reanimatienummer, start met 30 borstcompressies en 2 beademingen, en sluit zo snel mogelijk een AED of defibrillator aan.";
            d["Resuscitation Council UK guidelines (2021)"] = "Richtlijnen Nederlandse Reanimatieraad (2021)";
            d["Care in the last hours"] = "Zorg in de laatste uren";
            d["When death is expected and a DNACPR decision is in place, CPR would be futile and undignified. Focus on comfort: anticipatory medicines for pain, breathlessness, agitation and secretions, mouth care, and someone present. Being with a dying person and their family is core nursing work."] =
                "Als het overlijden verwacht wordt en er een NR-beleid is, is reanimatie zinloos en niet waardig. Richt je op comfort: medicatie voor pijn, benauwdheid, onrust en reutelen, mondzorg, en iemand die erbij is. Bij een stervende en de familie zijn is de kern van het vak.";
            d["Think sepsis"] = "Denk aan sepsis";
            d["A patient with an infection whose observations are getting worse could have sepsis. NICE uses NEWS2 to grade the risk: a score of 7 or more needs senior review and antibiotics within one hour. The Sepsis Six: oxygen if needed, blood cultures, IV antibiotics, lactate, IV fluids, and monitor urine output."] =
                "Een patiënt met een infectie bij wie de controles verslechteren, kan sepsis hebben. Bij een NEWS2 van 7 of meer: direct een ervaren arts erbij en binnen een uur antibiotica. Denk aan de bundel: zuurstof als het nodig is, bloedkweken, antibiotica intraveneus, lactaat, vocht intraveneus, en houd de urineproductie bij.";
            d["NICE NG51 Sepsis; UK Sepsis Trust: Sepsis Six"] = "VMS Sepsis; SWAB-richtlijn; Surviving Sepsis Campaign";
            d["New confusion"] = "Nieuwe verwardheid";
            d["New confusion is a red flag: NEWS2 scores it 3 on its own (the 'C' in ACVPU). Screen with the 4AT and look for causes: infection, pain, low oxygen, dehydration, constipation, urinary retention or medicines."] =
                "Nieuwe verwardheid is een alarmsignaal: NEWS2 geeft er op zich al 3 punten voor (de 'C' in ACVPU). Screen met de DOSS en zoek naar oorzaken: infectie, pijn, zuurstoftekort, uitdroging, obstipatie, urineretentie of medicatie.";
            d["RCP NEWS2; 4AT; NICE CG103"] = "NEWS2; DOSS; NVKG-richtlijn Delier";
            d["Controlled drugs"] = "Opiaten";
            d["Controlled drugs are kept locked and recorded in a register, with two signatures for checks and administration. Regular stock counts catch discrepancies early, and any discrepancy must be reported and investigated."] =
                "Opiaten en andere Opiumwetmiddelen liggen achter slot en worden bijgehouden in de opiatenregistratie, met twee handtekeningen bij controle en toediening. Regelmatig tellen vangt verschillen vroeg op, en elk verschil moet gemeld en uitgezocht worden.";
            d["NICE NG46 Controlled drugs; Misuse of Drugs Regulations 2001"] = "Opiumwet; ziekenhuisprotocol Opiumwetmiddelen";
            d["Alarm fatigue"] = "Alarmmoeheid";
            d["When monitors alarm falsely again and again, staff learn to tune them out, and a real alarm gets missed. Good electrode and probe placement, individual alarm limits and monitoring only the patients who benefit all cut false alarms."] =
                "Als monitors keer op keer vals alarm geven, leer je ze weg te filteren, en wordt een echt alarm gemist. Elektroden en saturatieprobe goed plaatsen, alarmgrenzen per patiënt instellen en alleen monitoren wie er baat bij heeft: dat scheelt valse alarmen.";
            d["Patient safety guidance on clinical alarms"] = "Patiëntveiligheid en klinische alarmen";
            d["Plan the breaks"] = "Plan de pauzes";
            d["Alertness dips in the early hours, when mistakes become more likely. Plan breaks at the start of the shift, one person at a time, and cover their patients so they can actually rest away from the ward."] =
                "In de vroege uurtjes zakt de alertheid en worden fouten waarschijnlijker. Plan de pauzes aan het begin van de dienst, één persoon tegelijk, en neem de patiënten over zodat diegene echt kan rusten, weg van de afdeling.";
        }

        // ------------------------------------------------------------------ bedside handover minigame (UI/HandoverGame.cs)
        static void AddStoryHandover(Dictionary<string, string> d)
        {
            d["Prescribed but NOT given yet: {0}"] = "Voorgeschreven maar NOG NIET gegeven: {0}";
            d["Doctor asked to review at {0} - not seen yet, chase it"] = "Arts om {0} gevraagd te komen - nog niet geweest, achteraan zitten";
            d["Last obs at {0} - overdue, needs a full set now"] = "Laatste controles om {0} - te laat, nu volledig meten";
            d["No observations recorded this shift"] = "Deze dienst geen controles vastgelegd";
            d["NEWS {0} at {1} - {2}"] = "NEWS {0} om {1} - {2}";
            d["NEWS {0} at {1} - keep obs hourly"] = "NEWS {0} om {1} - elk uur controles blijven doen";
            d["NEWS {0} at {1} - settled"] = "NEWS {0} om {1} - stabiel";
            d["Still deteriorating despite treatment - needs senior review"] = "Gaat ondanks behandeling nog achteruit - achterwacht laten kijken";
            d["Getting worse through the night"] = "Is in de loop van de nacht achteruitgegaan";
            d["Treated tonight ({0}) - improving, check the response"] = "Vannacht behandeld ({0}) - knapt op, effect blijven checken";
            d["Stable all night"] = "De hele nacht stabiel";
            d["Rapid response team was called for {0} tonight"] = "Vannacht is het SIT voor {0} opgeroepen";
            d["Fell tonight - post-fall checks, the hip needs an X-ray"] = "Vannacht gevallen - controles na de val, de heup moet op de foto";
            d["Delirious after dark, high falls risk"] = "Delirant in het donker, hoog valrisico";
            d["Delirious after dark, high falls risk - keep {0} close to the station"] = "Delirant in het donker, hoog valrisico - houd {0} dicht bij de post";
            d["DNACPR in place - comfort care, not resuscitation"] = "NR-beleid - comfortzorg, niet reanimeren";
            d["Family at the bedside - likely in the last hours"] = "Familie aan het bed - waarschijnlijk de laatste uren";
            d["Dying, family not here yet - phone them early"] = "Stervende, familie nog niet hier - bel ze op tijd";
            d["On telemetry, but the leads are off - no signal at the station"] = "Aan de telemetrie, maar de plakkers zitten los - geen signaal op de post";
            d["On cardiac telemetry overnight"] = "Vannacht aan de hartbewaking (telemetrie)";
            d["CO2 retainer - target saturation 88-92%, careful with oxygen"] = "CO2-stapelaar - streefsaturatie 88-92%, voorzichtig met zuurstof";
            d["Blood thinners ON HOLD because of the bleed"] = "Bloedverdunners ON HOLD vanwege de bloeding";
            d["Strict fluid balance, weigh before breakfast"] = "Strikte vochtbalans, wegen voor het ontbijt";
            d["Chest pain overnight - repeat ECG and troponin this morning"] = "Vannacht pijn op de borst - vanochtend ECG en troponine herhalen";
            d["Distressed and in pain for much of the night"] = "Een groot deel van de nacht onrustig en pijn";

            // small talk
            d["Watched the late film on the ward TV"] = "Heeft de late film gekeken op de tv";
            d["Prefers the blinds half open"] = "Wil de lamellen graag half open";
            d["Asked what is for breakfast"] = "Vroeg wat er bij het ontbijt is";
            d["Slippers are in the bedside locker"] = "Pantoffels liggen in het nachtkastje";
            d["Takes two sugars in tea"] = "Neemt twee suikerklontjes in de thee";
            d["Says the pillow is too flat"] = "Vindt het kussen te plat";
            d["Wants to phone a friend after ten"] = "Wil na tienen een vriendin bellen";
            d["Has a crossword on the go"] = "Is bezig met een kruiswoordpuzzel";
            d["Likes the radio on quietly"] = "Heeft graag zachtjes de radio aan";

            d["{0}  Bedside handover to {1}: {2}/100."] = "{0}  Overdracht aan het bed aan {1}: {2}/100.";
            d["{0}  You left a written handover for {1}."] = "{0}  Je liet een schriftelijke overdracht achter voor {1}.";
            d["BEDSIDE HANDOVER  ·  {0}  ·  TO {1}"] = "OVERDRACHT AAN HET BED  ·  {0}  ·  AAN {1}";
            d["1-4  pick     ENTER  hand over     ESC  skip"] = "1-4  kiezen     ENTER  overdragen     ESC  overslaan";
            d["{0}, {1}: \"Just what matters, I have the notes.\""] = "{0}, {1}: \"Alleen wat belangrijk is, de rest lees ik in het dossier.\"";
            d["\"And Mrs. {0}?\""] = "\"En mevrouw {0}?\"";
            d["\"And Mr. {0}?\""] = "\"En meneer {0}?\"";
            d["BED {0}  ·  {1} OF {2}"] = "BED {0}  ·  {1} VAN {2}";
            d["{0} years  ·  {1}"] = "{0} jaar  ·  {1}";
            d["DNACPR"] = "NR-beleid";
            d["LAST NEWS"] = "LAATSTE NEWS";
            d["Pick the one or two things the next nurse must know. Not everything true is important."] = "Kies de een of twee dingen die je collega echt moet weten. Niet alles wat klopt, is belangrijk.";
            d["What do you hand over?"] = "Wat draag je over?";
            d["Hand over  (Enter)"] = "Overdragen  (Enter)";
            d["Skip: leave a written handover  (Esc)"] = "Overslaan: schriftelijke overdracht  (Esc)";
            d["{0} of {1} picked"] = "{0} van {1} gekozen";
            d["Pick at least one point to hand over."] = "Kies minstens één punt om over te dragen.";
            d["MATTERS"] = "BELANGRIJK";
            d["SMALL TALK"] = "BIJZAAK";
            d["\"Got it. That's exactly what I needed.\""] = "\"Helder. Precies wat ik nodig had.\"";
            d["\"Okay... anything else I should know?\""] = "\"Oké... nog iets wat ik moet weten?\"";
            d["\"Hm. I'll read the notes then.\""] = "\"Hm. Dan lees ik het dossier wel.\"";
            d["Finish the handover  (Enter)"] = "Overdracht afronden  (Enter)";
            d["Next patient  (Enter)"] = "Volgende patiënt  (Enter)";
            d["Handover done"] = "Overdracht klaar";
            d["{0} knows exactly where to start. Nothing important stays behind with you."] = "{0} weet precies waar ze moet beginnen. Niets belangrijks blijft bij jou hangen.";
            d["{0} has the main points, but will have to dig for the rest in the notes."] = "{0} heeft de hoofdpunten, maar moet de rest uit het dossier opdiepen.";
            d["{0} will have to rediscover the night for herself. The notes are there - the urgency is not."] = "{0} moet de nacht zelf opnieuw ontdekken. Het dossier is er wel - de urgentie niet.";
            d["Bed {0}  {1}"] = "Bed {0}  {1}";
            d["To the morning report  (Enter)"] = "Naar het ochtendrapport  (Enter)";
        }
    }
}
