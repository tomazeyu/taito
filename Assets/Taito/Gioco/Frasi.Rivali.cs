using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Fermento 5: uomini legati agli isolati, la reazione piu' forte del rivale, le sue mosse nuove. Numeri solo da Parametri.
    public static partial class Frasi
    {
        // ------------------------------------------------------------------ uomini legati agli isolati

        private static string RegolaDelLimite(ParametriSimulazione p) =>
            $"{p.UominiBase}, più {p.UominiPerIsolato} per ogni isolato tuo ({p.UominiPerIsolatoConCampo} dove c'è un campo sportivo, " +
            $"{p.UominiInPiuConCovo} in più con il tuo covo)";

        private static string RifiutoRivali(MotivoRifiuto motivo, ParametriSimulazione p) =>
            motivo == MotivoRifiuto.TroppiUomini
                ? $"Hai già tutti gli uomini che i tuoi isolati reggono: {RegolaDelLimite(p)}."
                : null;

        private static string MotivoBreveRivali(MotivoRifiuto motivo) =>
            motivo == MotivoRifiuto.TroppiUomini ? "troppi uomini" : null;

        /// <summary>Nella barra in alto: "4/6 (1 libero)"; senza la regola, "4 (1 liberi)" come prima.</summary>
        public static string UominiInAlto(Partita p)
        {
            Fazione tu = p.Fazione(IdFazione.Giocatore);
            int totali = p.UominiTotali(IdFazione.Giocatore);
            if (!p.Parametri.UominiLegatiAgliIsolati) return $"{totali} ({tu.UominiNonAssegnati} liberi)";
            return $"{totali}/{p.LimiteUomini(IdFazione.Giocatore)} ({tu.UominiNonAssegnati} {(tu.UominiNonAssegnati == 1 ? "libero" : "liberi")})";
        }

        /// <summary>Il suggerimento sugli uomini nella barra in alto.</summary>
        public static string SpiegaUomini(Partita p) =>
            p.Parametri.UominiLegatiAgliIsolati
                ? $"Uomini tuoi / quanti ne reggi: {RegolaDelLimite(p.Parametri)}. Oltre il limite, uno se ne va ogni settimana."
                : null;

        private static string CausaRivali(Causa causa) =>
            causa == Simulazione.Causa.Sindacato ? "l'assemblea sindacale del rivale" : null;

        // ------------------------------------------------------------------ cronaca

        /// <summary>
        /// Le mosse nuove del rivale in cronaca (la festa e l'uomo portato via sono gia' nei fatti dei lavori; rivale vivo 7:
        /// la loro frase serve alle ultime mosse del pannello).
        /// </summary>
        private static string AzioneDelRivaleNovita(TipoAzione tipo, string chi, string dove)
        {
            switch (tipo)
            {
                case TipoAzione.FestaDiQuartiere: return $"{chi} ha organizzato una festa{dove}.";
                case TipoAzione.PortareViaUnUomo: return $"{chi} ha portato via un uomo alla banda{dove}.";
                case TipoAzione.Volantini: return $"{chi} ha distribuito volantini{dove}.";
                case TipoAzione.NominareCollaboratore: return $"{chi} ha un collaboratore nuovo{dove}.";
                case TipoAzione.ApriBancarella: return $"{chi} ha aperto una bancarella{dove}.";
                case TipoAzione.ApriBottega: return $"{chi} ha aperto una bottega{dove}.";
                case TipoAzione.Copertura: return $"{chi} usa la sua attività{dove} come copertura.";
                case TipoAzione.CorrompereLaPolizia: return $"{chi} ha corrotto il posto di polizia.";
                case TipoAzione.Riparare: return $"{chi} ha riparato ciò che era bruciato{dove}.";
                default: return AzioneDelRivaleMosseNuove(tipo, chi, dove); // rivale vivo 2
            }
        }

        /// <summary>T73: la reazione nuova e' accesa per questo rivale.</summary>
        private static bool ReazioneMisurata(Partita p) =>
            p.Rivale == TipoRivale.BandaDelMercato ? p.Parametri.ReazioneMisurataBanda
            : p.Rivale == TipoRivale.Imprenditore ? p.Parametri.ReazioneMisurataImprenditore
            : p.Parametri.ReazioneMisurataAttivista;

        private static string Lasciato(FattoSituazione f, Partita p) =>
            $"{Maiuscola(IlRivale(p.Rivale))} lascia perdere l'isolato {f.Isolato}: in {p.Parametri.SettimaneControlloPiano} settimane nessuno ti ha lasciato.";

        /// <summary>I fatti della parte 5 in una frase.</summary>
        private static string FattoRivali(FattoSituazione f, Partita p)
        {
            switch (f.Tipo)
            {
                case TipoFattoSituazione.UomoOltreIlLimite:
                    return f.Fazione == IdFazione.Giocatore
                        ? $"I tuoi isolati reggono {Uomini(f.Quanti)} e ne hai di più: uno se ne va."
                        : $"{Maiuscola(IlRivale(p.Rivale))} ha più uomini di quanti i suoi isolati ne reggano: uno se ne va.";
                case TipoFattoSituazione.ReazioneLasciata: return Lasciato(f, p);
                case TipoFattoSituazione.TornaADifendere:
                    return $"{Maiuscola(IlRivale(p.Rivale))} torna a difendere il suo isolato {f.Isolato}: sta per perderlo.";
                case TipoFattoSituazione.ReazioneAnnunciata when ReazioneMisurata(p):
                    return $"{Maiuscola(IlRivale(p.Rivale))} ha messo gli occhi sull'isolato {f.Isolato}: se arrivi a " +
                           $"{p.Parametri.IsolatiPerVittoria} isolati, prova a togliertelo.";
                case TipoFattoSituazione.ReazioneForte when ReazioneMisurata(p):
                    return $"{Maiuscola(IlRivale(p.Rivale))} prova a toglierti l'isolato {f.Isolato}: è dove pensa di riuscirci prima.";
                case TipoFattoSituazione.ReazioneAnnunciata:
                    return $"{Maiuscola(IlRivale(p.Rivale))} ha messo gli occhi sull'isolato {f.Isolato}: se arrivi a " +
                           $"{p.Parametri.IsolatiPerVittoria} isolati, ci metterà tutto quello che ha.";
                case TipoFattoSituazione.ReazioneForte:
                    return $"{Maiuscola(IlRivale(p.Rivale))} mette tutto il suo tempo e i suoi crediti sull'isolato {f.Isolato}.";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ pannello del rivale

        /// <summary>La riga della reazione nel pannello del rivale, con l'isolato; null se non c'e'.</summary>
        public static (string Testo, int Isolato)? ReazioneNelPannello(Partita p)
        {
            if (p.IsolatoCheDifende is int suo)
                return ($"<b>Difende il suo isolato {suo}</b>: sta per perderlo."
                        + (p.IsolatoDellaReazione is int anche ? $" Punta anche al tuo isolato {anche}." : ""), suo);
            if (p.IsolatoDellaReazione is int punta && ReazioneMisurata(p))
                return ($"<b>Punta al tuo isolato {punta}</b>: se in {p.Parametri.SettimaneControlloPiano} settimane non convince nessuno, cambia.", punta);
            if (p.IsolatoAnnunciatoDalRivale is int occhi && ReazioneMisurata(p))
                return ($"Ha messo gli occhi sull'isolato {occhi}: se arrivi a {p.Parametri.IsolatiPerVittoria} isolati, prova a togliertelo.", occhi);
            if (p.IsolatoDellaReazione is int forte)
                return ($"<b>Tutto sull'isolato {forte}</b>: ogni settimana ci mette il suo tempo e i suoi crediti, prima di ogni altra cosa.", forte);
            if (p.IsolatoAnnunciatoDalRivale is int annunciato)
                return ($"Ha messo gli occhi sull'isolato {annunciato}: se arrivi a {p.Parametri.IsolatiPerVittoria} isolati, ci metterà tutto.",
                    annunciato);
            return null;
        }

        // ------------------------------------------------------------------ guida

        public static List<string> GuidaRivaliBasi(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.UominiLegatiAgliIsolati)
                righe.Add($"Uomini legati agli isolati: ne reggi {RegolaDelLimite(p)}; vale anche per la banda. Se perdi isolati e resti oltre il limite, uno se ne va ogni settimana, prima tra quelli liberi.");
            if (p.ReazioneForte && p.ReazioneMisurataAttivista && p.ReazioneMisurataImprenditore && p.ReazioneMisurataBanda)
                righe.Add($"Il rivale reagisce: quando tieni {p.IsolatiPerAnnuncio} isolati mette gli occhi su uno dei tuoi; a {p.IsolatiPerVittoria} difende prima il suo isolato in pericolo, poi prova a toglierti quello dove gli manca meno gente. Se in {p.SettimaneControlloPiano} settimane non convince nessuno, cambia. Il pannello del rivale dice dove.");
            else if (p.ReazioneForte)
                righe.Add($"Il rivale reagisce: quando tieni {p.IsolatiPerAnnuncio} isolati annuncia il tuo più debole; a {p.IsolatiPerVittoria} ci mette tutto il suo tempo e i suoi crediti (la banda uomini e una punizione, l'attivista assemblea, festa o volantini e poi parla). Non riceve niente in regalo: il pannello del rivale dice dove.");
            if (p.RivaleUsaLeNovita)
                righe.Add($"Il rivale usa le stesse cose che usi tu, agli stessi prezzi e con un cantiere alla volta: l'attivista centro sociale, mensa, feste, volantini, un collaboratore, e dove hai dipendenti la sua assemblea fa sindacato (rancore verso di te +{p.RancoreSindacato} a chi partecipa); la banda un covo, una bancarella di copertura, la corruzione della polizia.");
            return righe;
        }
    }
}
