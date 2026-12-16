using System.Collections.Generic;

namespace NurseShift
{
    public static partial class L
    {
        static partial void AddRound6(Dictionary<string, string> d)
        {
            // NEWS nudges (instead of a pop-up for every score of 5 or 6)
            d["NEWS {0} for {1}: a doctor should review within the hour. Call one at the bed or on the board."] = "NEWS {0} bij {1}: een arts moet binnen het uur beoordelen. Schakel de arts in bij het bed of via het bord.";
            d["{0}  NEWS {1} for {2}: nobody called a doctor within the hour."] = "{0}  NEWS {1} bij {2}: binnen het uur is er geen arts ingeschakeld.";

            // response team
            d["rapid response nurse"] = "SIT-verpleegkundige";
            d["ICU doctor"] = "IC-arts";
            d["nurse from ward 4A"] = "verpleegkundige van 4A";
            d["Bed {0} was alarming red - I'll stay with {1} until one of you gets here."] = "Bed {0} alarmeerde rood - ik blijf bij {1} tot een van jullie er is.";
            d["Rapid response team. What's going on with {0}?"] = "SIT is er. Wat is er aan de hand met {0}?";
            d["Let's get a blood gas and a second line. Can someone grab the notes?"] = "We prikken een bloedgas en leggen een tweede infuus. Kan iemand het dossier pakken?";
            d["We stop here. Thank you, everyone."] = "We stoppen hier. Dank jullie wel, allemaal.";
            d["Your colleague's here. Back to 4A - shout if you need me."] = "Je collega is er. Ik ga terug naar 4A - roep maar als je me nodig hebt.";
            d["I have to get back to 4A. Someone from your team needs to look at this."] = "Ik moet terug naar 4A. Iemand van jullie team moet hiernaar kijken.";
            d["Okay. We'll debrief later - you did well."] = "Oké. We bespreken het straks na - jullie deden het goed.";
            d["Stable for now. Call us again if the score climbs."] = "Voor nu stabiel. Bel ons weer als de score oploopt.";
            d["Starting compressions! Get the crash trolley!"] = "Ik start met borstcompressies! Haal de reanimatiekar!";
            d["Pads on, rhythm check. Everyone clear!"] = "Plakkers erop, ritmecontrole. Iedereen los van het bed!";
            d["I'll take the airway. Bag and mask!"] = "Ik neem de luchtweg. Ballon en masker!";
            d["Call us early. We'd rather come for nothing than come too late."] = "Bel ons vroeg. We komen liever voor niets dan te laat.";
            d["A good SBAR on the phone saves us minutes."] = "Een goede SBAR aan de telefoon scheelt ons minuten.";
            d["Fresh obs every 15 minutes for now, please."] = "Voorlopig elk kwartier controles, graag.";
            d["4A is quiet for once, so I came over."] = "Op 4A is het eens rustig, dus ik kwam even kijken.";
            d["Your monitor was screaming. I couldn't just walk past."] = "Jullie monitor stond te gillen. Daar kon ik niet zomaar langslopen.";

            // learning book and report
            d["WHAT YOU LEARNED TONIGHT"] = "WAT JE VANNACHT LEERDE";
            d["WHAT YOU LEARNED THIS SHIFT"] = "WAT JE DEZE DIENST LEERDE";
            d["Learning book"] = "Leerboek";
            d["{0} of {1} notes"] = "{0} van {1} leerkaarten";
            d["LEARNING BOOK"] = "LEERBOEK";
            d["What you have learned on the ward"] = "Wat je op de afdeling hebt geleerd";
            d["{0} of {1} notes collected. New notes come up during your shifts, with learning mode on or off."] = "{0} van {1} leerkaarten verzameld. Nieuwe kaarten komen tijdens je diensten voorbij, met de leermodus aan of uit.";
            d["Nothing here yet. Play a shift: every dilemma and key moment adds a note."] = "Nog niets hier. Speel een dienst: elk dilemma en elk belangrijk moment levert een leerkaart op.";
            d["1 more note to find. It comes up during a shift."] = "Nog 1 leerkaart te vinden. Die komt tijdens een dienst voorbij.";
            d["{0} more notes to find. They come up during your shifts."] = "Nog {0} leerkaarten te vinden. Die komen tijdens je diensten voorbij.";
            d["Close"] = "Sluiten";
            d["The rapid response team is already on the way"] = "Het SIT is al onderweg";
            d["Rapid response team stepped up the treatment for {0}"] = "Het SIT heeft de behandeling van {0} opgeschaald";
            d["Dr. Kemal reviewed {0} again and changed the treatment"] = "Dr. Kemal heeft {0} opnieuw beoordeeld en de behandeling aangepast";
            d["Priya, late shift"] = "Priya, late dienst";
            d["Priya, night nurse"] = "Priya, nachtdienst";
            d["Esc or Enter  close  ·  scroll to read"] = "Esc of Enter  sluiten  ·  scrol om te lezen";
        }
    }
}
