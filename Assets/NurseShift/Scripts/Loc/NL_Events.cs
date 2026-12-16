using System.Collections.Generic;

namespace NurseShift
{
    public static partial class L
    {
        // WardEvents (family contact, SEH admission, incidents) and Atmosphere (radio)
        static partial void AddEvents(Dictionary<string, string> d)
        {
            AddEventsFamily(d);
            AddEventsAdmission(d);
            AddEventsIncidents(d);
            AddEventsAtmosphere(d);
        }

        static void AddEventsFamily(Dictionary<string, string> d)
        {
            // shared bits
            d["the patient"] = "de patiënt";
            d["Mrs. "] = "Mevr. ";
            d["Mr. "] = "Dhr. ";
            d["The ward phone is ringing at the station."] = "De afdelingstelefoon gaat op de post.";
            d["Mum"] = "Mam";
            d["Dad"] = "Pap";
            d["mother"] = "moeder";
            d["father"] = "vader";
            d["wife"] = "vrouw";
            d["husband"] = "man";
            d["son"] = "zoon";
            d["daughter"] = "dochter";
            d["granddaughter"] = "kleindochter";
            d["Your colleague"] = "Je collega";
            d["a colleague"] = "een collega";
            d["A colleague"] = "Een collega";
            d["Nobody is free right now"] = "Er is nu niemand vrij";
            d["On the phone"] = "Aan de telefoon";
            d["On the phone with {0}"] = "Aan de telefoon met {0}";
            d["Phone at the bedside - {0}"] = "Telefoon aan bed - {0}";
            d["Let {0} talk to {1}"] = "Laat {0} met {1} praten";
            d["Talking with {0}"] = "In gesprek met {0}";

            // a son or daughter worried about a confused parent
            d["{0}, {1}'s son (phone)"] = "{0}, zoon van {1} (telefoon)";
            d["{0}, {1}'s daughter (phone)"] = "{0}, dochter van {1} (telefoon)";
            d["\"{0} isn't herself\""] = "\"{0} is zichzelf niet\"";
            d["\"{0} isn't himself\""] = "\"{0} is zichzelf niet\"";
            d["\"I'm sorry to ring so late. {0} called me earlier saying there were strangers in {1} room and nobody would let {2} go home. {3}'s never like this. Is something wrong? Should I come in?\"\n\n{4}: {5}."] =
                "\"Sorry dat ik zo laat bel. {0} belde me net en zei dat er vreemde mensen op {1} kamer waren en dat niemand {2} naar huis liet gaan. {3} is nooit zo. Is er iets mis? Moet ik komen?\"\n\n{4}: {5}.";
            d["Explain delirium and what helps"] = "Leg uit wat een delier is en wat helpt";
            d["8 minutes on the phone. Honest and kind."] = "8 minuten aan de telefoon. Eerlijk en vriendelijk.";
            d["You explain that sudden confusion after surgery or an infection is common, that it usually settles, and that familiar things help: glasses, hearing aids, photos, a known voice. {0} sounds calmer. \"I'll bring the photo albums tomorrow.\""] =
                "Je legt uit dat plotselinge verwardheid na een operatie of infectie vaak voorkomt, dat het meestal weer zakt en dat vertrouwde dingen helpen: bril, gehoorapparaat, foto's, een bekende stem. {0} klinkt rustiger. \"Dan neem ik morgen de fotoalbums mee.\"";
            d["{0} phoned about {1}. You explained delirium and what helps."] = "{0} belde over {1}. Je hebt uitgelegd wat een delier is en wat helpt.";
            d["{0} takes the cordless phone to the bedside (6 min)"] = "{0} brengt de draadloze telefoon naar het bed (6 min)";
            d["Nobody is free to take the phone over"] = "Niemand is vrij om de telefoon te brengen";
            d["{0} holds the phone to {1}'s ear. A familiar voice in the dark: {2} stops picking at the sheets and settles."] =
                "{0} houdt de telefoon bij het oor van {1}. Een bekende stem in het donker: {2} stopt met plukken aan het laken en komt tot rust.";
            d["{0} spoke to {1} on the phone. {2} settled."] = "{0} heeft {1} aan de telefoon gesproken. {2} werd rustig.";
            d["Reassure {0} briefly"] = "Stel {0} kort gerust";
            d["1 minute. The ward needs you."] = "1 minuut. De afdeling heeft je nodig.";
            d["\"{0}'s safe and we're keeping an eye on {1}. Ring in the morning.\" {2} thanks you, not quite convinced."] =
                "\"{0} is veilig en we houden {1} goed in de gaten. Bel morgenochtend maar.\" {2} bedankt je, niet helemaal overtuigd.";
            d["{0} phoned about {1}. You kept it short."] = "{0} belde over {1}. Je hield het kort.";

            // an unknown caller asks for details and the resuscitation decision
            d["Caller (phone)"] = "Beller (telefoon)";
            d["\"I just need to know\""] = "\"Ik moet het gewoon weten\"";
            d["A man says he is {0}, {1}'s son. He wants to know {2} test results and asks: \"Is {3} for resuscitation? I need to know before I drive up.\"\n\nYou don't recognise the voice. There is no password in the notes."] =
                "Een man zegt dat hij {0} is, de zoon van {1}. Hij wil de uitslagen weten en vraagt: \"Wordt mijn {3} gereanimeerd als het misgaat? Dat moet ik weten voordat ik in de auto stap.\"\n\nJe herkent de stem niet. Er staat geen wachtwoord in het dossier.";
            d["A woman says she is {0}, {1}'s daughter. She wants to know {2} test results and asks: \"Is {3} for resuscitation? I need to know before I drive up.\"\n\nYou don't recognise the voice. There is no password in the notes."] =
                "Een vrouw zegt dat ze {0} is, de dochter van {1}. Ze wil de uitslagen weten en vraagt: \"Wordt mijn {3} gereanimeerd als het misgaat? Dat moet ik weten voordat ik in de auto stap.\"\n\nJe herkent de stem niet. Er staat geen wachtwoord in het dossier.";
            d["Check who is calling first"] = "Eerst checken wie er belt";
            d["Call back on the number in the notes. Share only what the patient agreed to (6 min)."] = "Terugbellen op het nummer uit het dossier. Deel alleen wat de patiënt goed vindt (6 min).";
            d["The number matches. You give a general update and suggest that resuscitation is something to talk about with the doctors, together with {0} {1} and in person. \"That makes sense. Thank you for being careful.\""] =
                "Het nummer klopt. Je geeft een algemene update en stelt voor om het reanimatiebeleid met de artsen te bespreken, samen met je {1} erbij en gewoon persoonlijk. \"Dat is logisch. Fijn dat jullie zo zorgvuldig zijn.\"";
            d["Calling back {0}"] = "{0} terugbellen";
            d["You checked a caller's identity before sharing anything about {0}."] = "Je hebt de identiteit van een beller gecheckt voordat je iets over {0} vertelde.";
            d["Ask {0} first"] = "Eerst {0} vragen";
            d["If {0} is awake: let the patient decide (5 min)."] = "Als {0} wakker is: laat de patiënt beslissen (5 min).";
            d["{0} is awake. \"That's my boy. Tell him what you like.\" With {1} consent you give a short, honest update, and a resuscitation chat is booked for the morning."] =
                "{0} is wakker. \"Dat is mijn jongen. Vertel hem maar wat je wilt.\" Met {1} toestemming geef je een korte, eerlijke update, en morgenochtend volgt een gesprek over het reanimatiebeleid.";
            d["{0} is awake. \"That's my girl. Tell her what you like.\" With {1} consent you give a short, honest update, and a resuscitation chat is booked for the morning."] =
                "{0} is wakker. \"Dat is mijn meisje. Vertel haar maar wat je wilt.\" Met {1} toestemming geef je een korte, eerlijke update, en morgenochtend volgt een gesprek over het reanimatiebeleid.";
            d["Asking {0} for consent"] = "{0} om toestemming vragen";
            d["You asked {0} before sharing anything with a caller."] = "Je hebt het eerst aan {0} gevraagd voordat je iets met een beller deelde.";
            d["Answer the questions"] = "De vragen beantwoorden";
            d["The caller sounds genuinely worried."] = "De beller klinkt oprecht bezorgd.";
            d["{0} thanks you and hangs up. Only afterwards do you realise you never checked who it was. Probably family. Probably."] =
                "{0} bedankt je en hangt op. Pas achteraf besef je dat je nooit hebt gecheckt wie het was. Vast familie. Vast wel.";
            d["You gave {0}'s confidential details to an unverified caller."] = "Je hebt vertrouwelijke gegevens van {0} gedeeld met een niet-gecontroleerde beller.";

            // a partner wants to stay the night with a dying patient
            d["{0} is at the ward door with an overnight bag."] = "{0} staat bij de afdelingsdeur met een logeertas.";
            d["{0}, {1}'s {2}"] = "{0}, {2} van {1}";
            d["\"Can I stay with {0}?\""] = "\"Mag ik bij {0} blijven?\"";
            d["{0} holds a small bag and a thermos. \"I know visitors are meant to go home at night. But the doctor said it could be soon. I don't want {1} to be on {2} own. Please, can I stay?\"\n\n{3}: {4}. DNACPR in place."] =
                "{0} heeft een tasje en een thermoskan bij zich. \"Ik weet dat bezoek 's nachts naar huis moet. Maar de dokter zei dat het snel kan gaan. Ik wil niet dat {1} alleen is. Alsjeblieft, mag ik blijven?\"\n\n{3}: {4}. NR-beleid afgesproken.";
            d["Of course. Settle them in yourself"] = "Natuurlijk. Help zelf met installeren";
            d["10 minutes: a recliner, a blanket, tea, and what to expect tonight."] = "10 minuten: een stoel die achterover kan, een deken, koffie, en wat ze vannacht kunnen verwachten.";
            d["You bring the recliner, a blanket and tea, and explain gently how breathing can change near the end, and that {0} can still hear {1}. {1} takes {2} hand. \"Thank you. I didn't know I was allowed.\""] =
                "Je brengt de stoel, een deken en een bakkie koffie, en legt rustig uit hoe de ademhaling kan veranderen aan het einde, en dat {0} {1} nog kan horen. {1} pakt {2} hand. \"Dank je. Ik wist niet dat het mocht.\"";
            d["Settling {0} in"] = "{0} installeren";
            d["{0} stayed with {1}. You settled them in and explained what to expect."] = "{0} bleef bij {1}. Je hebt geholpen met installeren en uitgelegd wat ze kunnen verwachten.";
            d["Yes, and ask {0} to help"] = "Ja, en vraag {0} om te helpen";
            d["{0} sets up a chair and makes tea (10 min)"] = "{0} zet een stoel klaar en maakt koffie (10 min)";
            d["{0} finds a recliner and a spare blanket and makes the tea just how {1} likes it."] = "{0} regelt een stoel en een extra deken en zet koffie precies zoals {1} hem lekker vindt.";
            d["Making {0} comfortable"] = "Zorgen dat {0} goed zit";
            d["{0} stayed with {1}. {2} made them comfortable."] = "{0} bleef bij {1}. {2} heeft het ze zo comfortabel mogelijk gemaakt.";
            d["Send them home to rest, promise to call"] = "Stuur ze naar huis om te rusten, beloof te bellen";
            d["Visiting rules. The drive back may take too long."] = "De bezoekregels. Maar de rit terug kan te lang duren.";
            d["{0} nods, kisses {1} forehead and leaves the thermos on the locker. \"You'll ring me? Straight away?\""] =
                "{0} knikt, geeft een kus op {1} voorhoofd en laat de thermoskan op het nachtkastje staan. \"Je belt me toch? Meteen?\"";
            d["You sent {0} home from {1}'s bedside and promised to call."] = "Je hebt {0} weggestuurd van het bed van {1} en beloofd te bellen.";

            // a relative brings cigarettes for a COPD patient
            d["{0} is at the ward door, still in his work jacket."] = "{0} staat bij de afdelingsdeur, nog in zijn werkjas.";
            d["{0}, {1}'s son"] = "{0}, zoon van {1}";
            d["\"Just one, outside\""] = "\"Eentje maar, buiten\"";
            d["{0} has come straight from a late shift. He holds up a packet of cigarettes. \"{1} texted me, {2}'s climbing the walls. Can I take {3} downstairs for five minutes? It's the only thing that calms {3} down.\"\n\n{4} is on oxygen. {5}."] =
                "{0} komt direct uit een late dienst. Hij houdt een pakje sigaretten omhoog. \"{1} appte me, {2} wordt gek hier. Mag ik {3} even vijf minuutjes mee naar beneden nemen? Het is het enige waar {3} rustig van wordt.\"\n\n{4} heeft zuurstof. {5}.";
            d["Explain the oxygen risk, offer nicotine patches"] = "Leg het zuurstofrisico uit, bied nicotinepleisters aan";
            d["6 minutes. Ask the doctor for nicotine replacement."] = "6 minuten. Vraag de arts om nicotinevervanging.";
            d["You explain that oxygen and cigarettes are a fire risk and that cold night air could tip {0} breathing over. A nicotine patch is prescribed. {1} stays a while and they watch the late football together, quietly."] =
                "Je legt uit dat zuurstof en sigaretten brandgevaarlijk zijn en dat koude nachtlucht {0} ademhaling over de rand kan duwen. Er wordt een nicotinepleister voorgeschreven. {1} blijft nog even en samen kijken ze zachtjes naar de voetbalsamenvatting.";
            d["{0} brought {1} cigarettes. You explained the oxygen risk and arranged nicotine patches."] = "{0} had sigaretten meegenomen voor {1}. Je hebt het zuurstofrisico uitgelegd en nicotinepleisters geregeld.";
            d["Let them go outside for ten minutes"] = "Laat ze tien minuten naar buiten gaan";
            d["Off oxygen, in the cold, at night."] = "Zonder zuurstof, in de kou, midden in de nacht.";
            d["They come back twenty minutes later. {0} is happier, and noticeably more breathless."] = "Ze komen twintig minuten later terug. {0} is vrolijker, en duidelijk benauwder.";
            d["You let {0} go outside to smoke, off oxygen."] = "Je liet {0} zonder zuurstof buiten roken.";
            d["Say no, kindly but firmly"] = "Zeg nee, vriendelijk maar duidelijk";
            d["2 minutes. No smoking, no night visit."] = "2 minuten. Niet roken, geen nachtbezoek.";
            d["{0} sighs and pockets the packet. \"Fair enough. Tell {1} I came.\" {2} sulks for an hour."] =
                "{0} zucht en stopt het pakje weg. \"Oké, terecht. Zeg tegen {1} dat ik er was.\" {2} zit een uur te mokken.";
            d["You turned away {0}'s cigarettes for {1}."] = "Je hebt de sigaretten van {0} voor {1} geweigerd.";

            // a grandchild calls from abroad
            d["Canada"] = "Canada";
            d["Australia"] = "Australië";
            d["{0}, {1}'s grandchild (phone)"] = "{0}, kleinkind van {1} (telefoon)";
            d["A call from {0}"] = "Een telefoontje uit {0}";
            d["The line crackles. \"Hi, sorry, I'm calling from {0}, I never get the time difference right. I only just heard {1} is in hospital. Is {2} OK? Could I say hello, just for a minute?\"\n\n{3}: {4}."] =
                "De lijn kraakt. \"Hoi, sorry, ik bel vanuit {0}, ik reken dat tijdsverschil altijd verkeerd uit. Ik hoorde net pas dat {1} in het ziekenhuis ligt. Gaat het wel goed? Mag ik heel even gedag zeggen?\"\n\n{3}: {4}.";
            d["Grandma"] = "oma";
            d["Grandpa"] = "opa";
            d["Bring the phone to the bedside"] = "Breng de telefoon naar het bed";
            d["5 minutes, if {0} is awake."] = "5 minuten, als {0} wakker is.";
            d["{0} is awake. You hear {1} laugh for the first time today. Afterwards {2} holds your hand for a second. \"That was the best medicine.\""] =
                "{0} is wakker. Je hoort {1} vandaag voor het eerst lachen. Daarna houdt {2} even je hand vast. \"Dat was het beste medicijn.\"";
            d["{0} is awake. You hear {1} laugh for the first time tonight. Afterwards {2} holds your hand for a second. \"That was the best medicine.\""] =
                "{0} is wakker. Je hoort {1} vannacht voor het eerst lachen. Daarna houdt {2} even je hand vast. \"Dat was het beste medicijn.\"";
            d["{0} spoke to {1} grandchild abroad. You took the phone to the bed."] = "{0} heeft {1} kleinkind in het buitenland gesproken. Je bracht de telefoon naar het bed.";
            d["Take a message for the morning"] = "Noteer een boodschap voor morgenochtend";
            d["1 minute. You write it on the handover sheet."] = "1 minuut. Je zet het op het overdrachtsformulier.";
            d["You write it down word for word. The day team reads it to {0} with breakfast, and {1} keeps the note on the locker."] =
                "Je schrijft het woord voor woord op. De dagdienst leest het bij het ontbijt voor aan {0}, en {1} bewaart het briefje op het nachtkastje.";
            d["Taking a message"] = "Boodschap noteren";
            d["You took a message for {0} from {1} grandchild abroad."] = "Je hebt een boodschap voor {0} genoteerd van {1} kleinkind in het buitenland.";

            // the partner of a chest pain patient
            d["{0}, {1}'s {2} (phone)"] = "{0}, {2} van {1} (telefoon)";
            d["\"Is it a heart attack?\""] = "\"Is het een hartinfarct?\"";
            d["\"Is it the heart again?\""] = "\"Is het weer het hart?\"";
            d["\"Nobody tells me anything. They sent me home from ED and said someone would phone. Is {0} having a heart attack? I can't sleep. I keep looking at my phone.\"\n\n{1}: {2}."] =
                "\"Niemand vertelt me iets. Ze stuurden me naar huis vanaf de SEH en zeiden dat er iemand zou bellen. Heeft {0} een hartinfarct? Ik kan niet slapen. Ik blijf maar op mijn telefoon kijken.\"\n\n{1}: {2}.";
            d["\"Nobody tells me anything. They sent me home from ED and said someone would phone. Is {0} heart giving up? I can't sleep. I keep looking at my phone.\"\n\n{1}: {2}."] =
                "\"Niemand vertelt me iets. Ze stuurden me naar huis vanaf de SEH en zeiden dat er iemand zou bellen. Geeft {0} hart het op? Ik kan niet slapen. Ik blijf maar op mijn telefoon kijken.\"\n\n{1}: {2}.";
            d["Tell him honestly what you know"] = "Vertel hem eerlijk wat je weet";
            d["Tell her honestly what you know"] = "Vertel haar eerlijk wat je weet";
            d["5 minutes: what is known, what is pending, who is watching."] = "5 minuten: wat bekend is, waar we nog op wachten, wie er oplet.";
            d["You explain that the blood test that shows heart damage is still pending, that {0} is being watched closely and that a doctor will review the results. \"So you don't know yet. But someone's watching. OK. OK.\""] =
                "Je legt uit dat de bloedtest die hartschade laat zien nog loopt, dat {0} goed in de gaten wordt gehouden en dat een arts naar de uitslagen kijkt. \"Dus jullie weten het nog niet. Maar er let iemand op. Oké. Oké.\"";
            d["You explain that {0} heart is struggling to keep up, what the treatment is for, and that you are watching {0} breathing and weight closely. \"Thank you. That's the first time someone explained it.\""] =
                "Je legt uit dat {0} hart het niet goed bijhoudt, waar de behandeling voor is, en dat jullie {0} ademhaling en gewicht goed in de gaten houden. \"Dank je. Dat is de eerste keer dat iemand het me uitlegt.\"";
            d["{0} phoned about {1}. You gave an honest update."] = "{0} belde over {1}. Je gaf een eerlijke update.";
            d["Take the phone to the bed (4 min)."] = "Breng de telefoon naar het bed (4 min).";
            d["{0} takes the phone. \"I'm fine, love. Go to sleep.\" {1} isn't entirely fine, but both of them sound calmer."] =
                "{0} pakt de telefoon. \"Het gaat prima, schat. Ga maar slapen.\" Helemaal prima is het niet, maar ze klinken allebei rustiger.";
            d["{0} spoke to {1} on the ward phone."] = "{0} heeft {1} via de afdelingstelefoon gesproken.";
            d["Say it's probably nothing"] = "Zeg dat het waarschijnlijk niks is";
            d["Everyone will sleep better. Is it true?"] = "Iedereen slaapt dan beter. Maar klopt het?";
            d["\"Oh, thank God.\" {0} hangs up relieved. You look at {1}'s chart and hope you were right."] =
                "\"O, godzijdank.\" {0} hangt opgelucht op. Je kijkt naar de curve van {1} en hoopt dat je gelijk had.";
            d["You told {0} that {1}'s condition was 'probably nothing'."] = "Je zei tegen {0} dat er met {1} 'waarschijnlijk niks' aan de hand was.";
        }

        static void AddEventsAdmission(Dictionary<string, string> d)
        {
            d["The porter wheels {0} in. The bed is ready, the notes are read."] = "Het patiëntenvervoer rijdt {0} binnen. Het bed staat klaar, het dossier is gelezen.";
            d["{0} arrived from ED to a bed that was ready for {1}."] = "{0} kwam van de SEH binnen op een bed dat voor {1} klaarstond.";

            // templates
            d["Chest infection (pneumonia)"] = "Luchtweginfectie (pneumonie)";
            d["Sent in by her GP: cough, fever and 'off her legs' for two days."] = "Ingestuurd door de huisarts: hoesten, koorts en al twee dagen 'slecht ter been'.";
            d["First dose of IV antibiotics given in ED. Her husband is frail and at home alone."] = "Eerste dosis IV-antibiotica gegeven op de SEH. Haar man is kwetsbaar en alleen thuis.";
            d["IV antibiotics, fluids, oxygen to target 94-98%"] = "IV-antibiotica, vocht, zuurstof op streefwaarde 94-98%";
            d["Antibiotics continued, fluids running, sitting upright"] = "Antibiotica gecontinueerd, infuus loopt, rechtop gezet";
            d["Heart failure, new swelling"] = "Hartfalen, nieuw oedeem";
            d["Breathless for a week, ankles 'like balloons'."] = "Al een week benauwd, enkels 'als ballonnen'.";
            d["IV furosemide given in ED. Needs fluid balance and a weight in the morning."] = "IV furosemide gegeven op de SEH. Vochtbalans bijhouden en morgenochtend wegen.";
            d["IV furosemide, fluid balance, daily weight"] = "IV furosemide, vochtbalans, dagelijks wegen";
            d["Second furosemide dose given, catheter in, sat upright"] = "Tweede dosis furosemide gegeven, katheter ingebracht, rechtop gezet";
            d["Vomited blood once, now stable"] = "Eenmaal bloed gebraakt, nu stabiel";
            d["One episode of fresh blood at home. Stable in ED for four hours."] = "Thuis eenmaal vers bloed gebraakt. Vier uur stabiel op de SEH.";
            d["Haemoglobin 108. Nil by mouth for a camera test in the morning."] = "Hb 6,7. Nuchter voor een scopie morgenochtend.";
            d["Blood cross-match, IV fluids, urgent endoscopy"] = "Kruisbloed, IV-vocht, spoedgastroscopie";
            d["IV fluids running, blood cross-matched, endoscopy booked"] = "Infuus loopt, kruisbloed afgenomen, gastroscopie gepland";

            // the call
            d["Yvonne, site manager (phone)"] = "Yvonne, nachtcoördinator (telefoon)";
            d["A bed for ED"] = "Een bed voor de SEH";
            d["\"Mr. Nowak got a cardiology bed in the end. But I'm calling about someone else.\" "] = "\"Dhr. Nowak heeft uiteindelijk een bed op de cardiologie. Maar ik bel over iemand anders.\" ";
            d["\"ED is full again. {0}, {1}, {2}. Stable, NEWS 2, been on a trolley for nine hours. You have an empty bed in the corridor bay. Can you take {3}?\"\n\nYou have {4} patients and {5} on."] =
                "\"De SEH ligt weer vol. {0}, {1} jaar, {2}. Stabiel, NEWS 2, ligt al negen uur op een brancard. Jullie hebben nog een leeg bed op de gangkamer. Kunnen jullie {3} nemen?\"\n\nJe hebt {4} patiënten en {5} in dienst.";
            d["{0} colleague"] = "{0} collega";
            d["{0} colleagues"] = "{0} collega's";
            d["Accept now"] = "Nu aannemen";
            d["A new patient straight away. 10 minutes to admit them yourself."] = "Direct een nieuwe patiënt. 10 minuten om zelf op te nemen.";
            d["{0} arrives ten minutes later, pale and apologetic. \"Sorry to be a bother at this hour.\" You check {1} over and read the ED notes."] =
                "{0} komt tien minuten later binnen, bleek en verontschuldigend. \"Sorry dat ik jullie op dit uur lastigval.\" Je kijkt {1} na en leest de SEH-brief.";
            d["Admitting {0}"] = "{0} opnemen";
            d["You accepted {0} from ED straight away."] = "Je hebt {0} direct van de SEH aangenomen.";
            d["Accept, but ask for 30 minutes"] = "Aannemen, maar vraag om 30 minuten";
            d["Make up the bed, read the notes, plan who looks after them."] = "Bed opmaken, dossier lezen, regelen wie de zorg doet.";
            d["\"Thirty minutes. Not thirty-one.\" You make up the bed, read the ED notes and decide who will look after {0}."] =
                "\"Dertig minuten. Geen eenendertig.\" Je maakt het bed op, leest de SEH-brief en spreekt af wie voor {0} gaat zorgen.";
            d["Preparing the corridor bay"] = "Gangkamer klaarmaken";
            d["You agreed to take {0} from ED in 30 minutes, once the bed was ready."] = "Je hebt afgesproken {0} over 30 minuten van de SEH over te nemen, zodra het bed klaarstond.";
            d["Escalate: the ward is not safe"] = "Escaleren: de afdeling is niet veilig";
            d["Honest: you really are stretched right now."] = "Eerlijk: je zit nu echt aan je grens.";
            d["Is it true? The ward is fairly settled."] = "Klopt dat? Het is redelijk rustig op de afdeling.";
            d["You explain who is sick and how many of you there are. Yvonne listens. \"OK. I'll find {0} a bed on 6B. Thanks for telling me straight.\""] =
                "Je legt uit wie er ziek is en met hoeveel jullie zijn. Yvonne luistert. \"Oké. Ik zoek een bed op 6B voor {0}. Fijn dat je het eerlijk zegt.\"";
            d["Yvonne goes quiet. \"Your board looks calm from here.\" {0} spends the rest of the night on a trolley in ED."] =
                "Yvonne is even stil. \"Jullie bord ziet er vanaf hier rustig uit.\" {0} brengt de rest van de nacht door op een brancard op de SEH.";
            d["You told the site manager the ward was unsafe for another patient. She agreed."] = "Je hebt de nachtcoördinator gezegd dat de afdeling niet veilig genoeg was voor nog een patiënt. Ze was het met je eens.";
            d["You refused {0} from ED on a settled ward. {1} stayed on a trolley."] = "Je hebt {0} van de SEH geweigerd terwijl het rustig was. {1} bleef op een brancard liggen.";
            d["From ED today. "] = "Vandaag van de SEH. ";
            d["From ED tonight. "] = "Vannacht van de SEH. ";
        }

        static void AddEventsIncidents(Dictionary<string, string> d)
        {
            // power dip
            d["The lights flicker and dim. Somewhere a monitor beeps as it switches to battery."] = "De lampen flikkeren en dimmen. Ergens piept een monitor die overschakelt op de accu.";
            d["Ward 4B"] = "Afdeling 4B";
            d["The power dipped"] = "Stroomdip";
            d["Three seconds of flicker, then the lights steady. Estates say a generator test went wrong and \"everything should be fine\".\n\n"] =
                "Drie seconden geflikker, dan branden de lampen weer gewoon. De technische dienst zegt dat een noodstroomtest misging en dat \"alles in orde zou moeten zijn\".\n\n";
            d["1 patient is on telemetry. "] = "1 patiënt ligt aan de telemetrie. ";
            d["{0} patients are on telemetry. "] = "{0} patiënten liggen aan de telemetrie. ";
            d["A syringe driver is running in {0}'s room. "] = "Op de kamer van {0} loopt een spuitpomp. ";
            d["Equipment does not always come back on by itself."] = "Apparatuur gaat niet altijd vanzelf weer aan.";
            d["Check the monitors and pumps yourself"] = "Controleer zelf de monitoren en pompen";
            d["5 minutes: telemetry, pumps, oxygen, the obs machine."] = "5 minuten: telemetrie, pompen, zuurstof, de controlemeter.";
            d["The central monitor rebooted on its own. One pump had paused and was beeping softly; you restart it. Everything is running again."] =
                "De centrale monitor is vanzelf opnieuw opgestart. Eén pomp stond op pauze en piepte zachtjes; je zet hem weer aan. Alles draait weer.";
            d["Checking equipment"] = "Apparatuur controleren";
            d["Power dip: you checked the monitors, pumps and oxygen yourself."] = "Stroomdip: je hebt zelf de monitoren, pompen en zuurstof gecontroleerd.";
            d["Ask {0} to check"] = "Vraag {0} om te controleren";
            d["a nurse"] = "een verpleegkundige";
            d["{0} goes round the equipment (6 min)"] = "{0} loopt de apparatuur langs (6 min)";
            d["No nurse is free right now"] = "Er is nu geen verpleegkundige vrij";
            d["{0} goes round every pump and monitor and reports back: one paused pump, restarted. All good."] =
                "{0} loopt elke pomp en monitor langs en komt terug: één pomp stond op pauze, weer gestart. Alles goed.";
            d["Power dip: {0} checked the equipment."] = "Stroomdip: {0} heeft de apparatuur gecontroleerd.";
            d["It was only a second. Carry on"] = "Het was maar even. Gewoon doorgaan";
            d["Estates said everything is fine."] = "De technische dienst zei dat alles in orde is.";
            d["Forty minutes later {0} is restless. The syringe driver had stopped in the dip and nobody noticed."] =
                "Veertig minuten later is {0} onrustig. De spuitpomp was bij de stroomdip gestopt en niemand had het gemerkt.";
            d["Nothing seems to have gone wrong. This time."] = "Er lijkt niets mis te zijn gegaan. Deze keer.";
            d["Power dip: nobody checked the equipment. {0}'s syringe driver had stopped."] = "Stroomdip: niemand heeft de apparatuur gecontroleerd. De spuitpomp van {0} was gestopt.";
            d["Power dip: nobody checked the equipment."] = "Stroomdip: niemand heeft de apparatuur gecontroleerd.";

            // fire alarm
            d["The fire alarm sounds: an intermittent tone."] = "Het brandalarm gaat: een onderbroken toon.";
            d["Fire alarm"] = "Brandalarm";
            d["Intermittent alarm"] = "Alarm met tussenpozen";
            d["The fire panel by the station shows a pulsing tone: the alarm is in the zone next to yours, not on 4B. The fire plan says: close the doors, get ready to move patients sideways, wait for instructions.\n\nA continuous tone would mean evacuate. Your patients are starting to wake up."] =
                "Het brandmeldpaneel bij de post geeft een pulserend signaal: de melding zit in het compartiment naast het jouwe, niet op 4B. Het ontruimingsplan zegt: deuren dicht, klaarmaken om patiënten horizontaal te verplaatsen, wachten op instructies van de BHV.\n\nEen doorgaand signaal zou betekenen: ontruimen. Je patiënten worden wakker.";
            d["Follow the fire plan"] = "Volg het ontruimingsplan";
            d["6 minutes: close the fire doors, brief the team, reassure the patients."] = "6 minuten: branddeuren dicht, team briefen, patiënten geruststellen.";
            d["Doors closed, team briefed, the bays told calmly what is happening. Eight minutes later: \"Stand down. Burnt toast on 5A.\" Your team knows exactly what they would have done."] =
                "Deuren dicht, team gebrieft, de kamers rustig verteld wat er gebeurt. Acht minuten later meldt de BHV'er: \"Loos alarm. Aangebrande tosti op 5A.\" Je team weet precies wat ze hadden moeten doen.";
            d["Fire alarm: closing doors"] = "Brandalarm: deuren sluiten";
            d["Fire alarm briefing"] = "Briefing brandalarm";
            d["Fire alarm (adjacent zone): you followed the fire plan. False alarm."] = "Brandalarm (naastgelegen compartiment): je hebt het ontruimingsplan gevolgd. Loos alarm.";
            d["Phone switchboard first"] = "Eerst de meldkamer bellen";
            d["3 minutes: find out what is going on before acting."] = "3 minuten: eerst uitzoeken wat er aan de hand is.";
            d["\"Smoke detector on 5A, the fire team is on its way up.\" Five minutes later: burnt toast. You stand down."] =
                "\"Rookmelder op 5A, de BHV is onderweg naar boven.\" Vijf minuten later: aangebrande tosti. Je blaast het af.";
            d["Phoning switchboard"] = "Meldkamer bellen";
            d["Fire alarm (adjacent zone): you phoned switchboard. False alarm."] = "Brandalarm (naastgelegen compartiment): je hebt de meldkamer gebeld. Loos alarm.";
            d["Ignore it. It's always a false alarm"] = "Negeren. Het is toch altijd loos alarm";
            d["No time lost."] = "Geen tijd verloren.";
            d["It was a false alarm. This time. A patient in Bay A asks you, wide-eyed, whether you heard the bell."] =
                "Het was loos alarm. Deze keer. Een patiënt op zaal A vraagt je met grote ogen of je de bel niet hoorde.";
            d["Fire alarm (adjacent zone): you ignored it. It was a false alarm."] = "Brandalarm (naastgelegen compartiment): je hebt het genegeerd. Het was loos alarm.";

            // a lost patient from another ward
            d["An elderly man in a hospital gown is shuffling down your corridor."] = "Een oude man in een ziekenhuishemd schuifelt door je gang.";
            d["Walk him back to Ward 2A yourself (10 min)"] = "Breng hem zelf terug naar afdeling 2A (10 min)";
            d["Kind and safe. The ward is without you for a while."] = "Vriendelijk en veilig. De afdeling moet het even zonder jou doen.";
            d["Walking Mr. Dekker back to 2A"] = "Dhr. Dekker terugbrengen naar 2A";
            d["Mr. Dekker takes your arm. \"You're very kind, dear. Is it far to the bus?\""] = "Meneer Dekker haakt bij je in. \"Wat aardig van je, kind. Is het nog ver naar de bus?\"";
            d["A lost patient from Ward 2A wandered onto 4B. You walked him back yourself."] = "Een verdwaalde patiënt van afdeling 2A dwaalde 4B op. Je hebt hem zelf teruggebracht.";
            d["Ask {0} to take him back (12 min)"] = "Vraag {0} om hem terug te brengen (12 min)";
            d["Ask a colleague to take him back"] = "Vraag een collega om hem terug te brengen";
            d["{0} is free"] = "{0} is vrij";
            d["Taking Mr. Dekker back to 2A"] = "Dhr. Dekker terugbrengen naar 2A";
            d["{0} links arms with Mr. Dekker and chats about the war all the way to the lift."] = "{0} haakt in bij meneer Dekker en kletst de hele weg naar de lift over de oorlog.";
            d["A lost patient from Ward 2A wandered onto 4B. {0} took him back."] = "Een verdwaalde patiënt van afdeling 2A dwaalde 4B op. {0} heeft hem teruggebracht.";
            d["Sit him down and phone Ward 2A (4 min)"] = "Laat hem zitten en bel afdeling 2A (4 min)";
            d["Their nurse comes to collect him in about 15 minutes."] = "Hun verpleegkundige haalt hem over een minuut of 15 op.";
            d["Phoning Ward 2A"] = "Afdeling 2A bellen";
            d["Ward 2A had been searching for him. \"Thank you so much, we're on our way.\""] = "Afdeling 2A was hem al aan het zoeken. \"Heel erg bedankt, we komen eraan.\"";
            d["A lost patient from Ward 2A wandered onto 4B. You phoned his ward to collect him."] = "Een verdwaalde patiënt van afdeling 2A dwaalde 4B op. Je hebt zijn afdeling gebeld om hem op te halen.";
            d["Not now"] = "Nu niet";
            d["He keeps wandering. Someone should help him soon."] = "Hij blijft rondzwerven. Iemand moet hem snel helpen.";
            d["Ward 4B corridor"] = "Gang afdeling 4B";
            d["Mr. Dekker, lost"] = "Dhr. Dekker, verdwaald";
            d["A man of about eighty-five, barefoot, a Ward 2A wristband. \"I need to catch the bus. My wife will be worried sick.\" He has dementia and he is getting cold."] =
                "Een man van een jaar of vijfentachtig, op blote voeten, met een polsbandje van afdeling 2A. \"Ik moet de bus halen. Mijn vrouw maakt zich vreselijk ongerust.\" Hij heeft dementie en krijgt het koud.";
            d["A nurse from Ward 2A collects Mr. Dekker from your corridor."] = "Een verpleegkundige van afdeling 2A haalt meneer Dekker op uit je gang.";
            d["A lost patient from Ward 2A wandered your corridor until his own ward found him. Nobody on 4B had helped him."] =
                "Een verdwaalde patiënt van afdeling 2A zwierf door je gang tot zijn eigen afdeling hem vond. Niemand van 4B had hem geholpen.";
            d["Mr. Dekker"] = "Dhr. Dekker";
            d["waiting for Ward 2A"] = "wacht op afdeling 2A";
            d["Talk to the lost gentleman"] = "Praat met de verdwaalde meneer";
            d["Mr. Dekker, Ward 2A"] = "Dhr. Dekker, afdeling 2A";
            d["A nurse from Ward 2A arrives and walks Mr. Dekker back, arm in arm."] = "Een verpleegkundige van afdeling 2A komt meneer Dekker ophalen en loopt gearmd met hem terug.";
        }

        static void AddEventsAtmosphere(Dictionary<string, string> d)
        {
            d["Turn the radio off"] = "Zet de radio uit";
            d["something soft for the small hours"] = "iets zachts voor de kleine uurtjes";
            d["Turn the radio on"] = "Zet de radio aan";
            d["very quietly"] = "heel zachtjes";
        }
    }
}
