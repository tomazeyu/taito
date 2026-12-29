using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // T71: le frasi del quartiere senza scadenza. Con una durata nessuna di queste si vede. Numeri solo da Parametri.
    public static partial class Frasi
    {
        private const IdFazione Io = IdFazione.Giocatore, IlSuo = IdFazione.Rivale;

        // ------------------------------------------------------------------ menu

        public static string VoceDurata(int durata) => durata == ImpostazioniPartita.SenzaFine ? "Senza scadenza" : durata.ToString();

        /// <summary>Sotto la durata, nel menu: come si vince.</summary>
        public static string RegolaDurata(int durata, ParametriSimulazione p) => durata == ImpostazioniPartita.SenzaFine
            ? $"Si gioca finché il quartiere non è di qualcuno: vinci con tutti e {Rete.NumeroIsolati} gli isolati per {p.SettimanePerVittoria} settimane di fila. In prova."
            : $"Vinci con {p.IsolatiPerVittoria} isolati per {p.SettimanePerVittoria} settimane di fila, o alla settimana {durata} con almeno {p.IsolatiMinimiAllaFine} isolati e più del rivale.";

        // ------------------------------------------------------------------ in alto, pannello del quartiere

        /// <summary>"27 / 52", oppure "34" senza scadenza.</summary>
        public static string SettimanaInAlto(Partita p) => p.Impostazioni.SenzaScadenza
            ? p.SettimanaInCorso.ToString()
            : $"{System.Math.Min(p.SettimanaInCorso, p.Impostazioni.Durata)} / {p.Impostazioni.Durata}";

        public static string ObiettivoDelQuartiere(Partita p) => p.Impostazioni.SenzaScadenza
            ? $"Obiettivo: tutti e {p.IsolatiDaTenere} gli isolati per {p.Parametri.SettimanePerVittoria} settimane di fila."
            : $"Obiettivo: {p.Parametri.IsolatiPerVittoria} isolati su {Rete.NumeroIsolati} per {p.Parametri.SettimanePerVittoria} settimane di fila.";

        /// <summary>Il premio di un traguardo, in breve.</summary>
        public static string PremioTraguardo(int isolati, ParametriSimulazione p) =>
            isolati == Partita.IsolatiDeiTraguardi[0] ? $"+{Crediti(p.CreditiTraguardo)}"
            : isolati == Partita.IsolatiDeiTraguardi[1] ? $"sospetto -{Numero(p.SospettoTraguardo)}"
            : $"sostegno +{Numero(p.SostegnoTraguardo)} e rancore -{Numero(p.RancoreTraguardo)} a chi abita nei tuoi isolati";

        /// <summary>Sotto le tue caselle: il prossimo traguardo, o che il resto del quartiere si unisce; vuota se non c'e' niente da dire.</summary>
        public static string RigaTraguardo(Partita p)
        {
            if (p.GliIsolatiSiUniscono && p.IsolatiTenuti(IdFazione.Giocatore) == p.Quartiere.Isolati.Count) return "";
            if (p.GliIsolatiSiUniscono) return "Il rivale non c'è più: gli isolati rimasti si uniscono a te, uno a settimana.";
            return p.ProssimoTraguardo is int n ? $"Traguardo a {n} isolati: {PremioTraguardo(n, p.Parametri)}." : "";
        }

        /// <summary>Quanto manca perche' il rivale lasci il quartiere; vuota se non sta per farlo.</summary>
        public static string RigaRivaleAlleStrette(Partita p)
        {
            if (!StaPerLasciare(p)) return "";
            int suoi = p.IsolatiTenuti(IlSuo);
            string ha = suoi == 0 ? "non ha più isolati" : $"ha solo {Isolati(suoi)}";
            return $"{Maiuscola(IlRivale(p.Rivale))} {ha}: se resta così, {TraSettimane(p.Parametri.SettimaneSenzaIsolatiPerLasciare - p.SettimaneRivaleAlleStrette)} lascia il quartiere.";
        }

        public static bool StaPerLasciare(Partita p) =>
            p.Impostazioni.SenzaScadenza && p.Parametri.RivaleLascia && p.Fazione(IlSuo).InScena && p.SettimaneRivaleAlleStrette > 0;

        public static string AvvisoRiorganizzazione(Partita p) =>
            $"La settimana prossima {IlRivale(p.Rivale)} si riorganizza: +{Crediti(p.CreditiDellaRiorganizzazione)}, perché ha meno isolati di te.";

        // ------------------------------------------------------------------ cronaca e cause

        private static string FattoSenzaScadenza(FattoSituazione f, Partita p)
        {
            string lui = Maiuscola(IlRivale(p.Rivale));
            switch (f.Tipo)
            {
                case TipoFattoSituazione.Traguardo: return $"Traguardo: {f.Quanti} isolati. {Maiuscola(PremioTraguardo(f.Quanti, p.Parametri))}.";
                case TipoFattoSituazione.RivaleLasciaIlQuartiere:
                    return f.Quanti == 0 ? $"{lui} non ha più isolati e lascia il quartiere." : $"{lui} lascia il quartiere: {(f.Quanti == 1 ? "il suo isolato resta" : $"i suoi {f.Quanti} isolati restano")} senza nessuno.";
                case TipoFattoSituazione.IsolatoSiUnisce:
                    return $"L'isolato {f.Isolato} si unisce a te: {(f.Quanti == 1 ? "1 persona comincia" : $"{f.Quanti} persone cominciano")} a seguirti.";
                case TipoFattoSituazione.RivaleSiRiorganizza: return $"{lui} si riorganizza: +{Crediti(f.Quanti)}, perché ha meno isolati di te.";
                default: return null;
            }
        }

        private static string CausaSenzaScadenza(Causa causa) =>
            causa == Simulazione.Causa.SiUnisce ? "il quartiere ormai sta con te"
            : causa == Simulazione.Causa.Traguardo ? "un traguardo del quartiere"
            : null;

        /// <summary>Nella scheda dell'isolato, sotto il merito: la gente si abitua. Null se adesso non succede.</summary>
        public static string RigaAbitudine(Partita p, Isolato b) =>
            p.Impostazioni.SenzaScadenza && p.Parametri.LaGenteSiAbitua && b.Merito is double merito && merito >= 0.5
                ? $"il merito cala del {Numero(p.Parametri.QuotaAbitudine * 100)}% a settimana: per tenerlo, migliora ancora"
                : null;

        // ------------------------------------------------------------------ azioni e rifiuti

        /// <summary>L'effetto di un'azione in questa partita: senza scadenza alcuni limiti non ci sono.</summary>
        public static string Effetto(TipoAzione tipo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            if (!partita.Impostazioni.SenzaScadenza) return Effetto(tipo, p);
            switch (tipo)
            {
                case TipoAzione.ChiedereUnPrestito:
                    return $"{Crediti(p.CreditiPrestito)} subito. Banca: {p.RateBanca} rate da {p.RataBanca}. Strozzino: {p.RateStrozzino} rate da {p.RataStrozzino}. Uno per volta.";
                case TipoAzione.Affidare: return EffettoAffidare(p, partita.PersoneDellIncarico);
                default: return Effetto(tipo, p);
            }
        }

        public static string EffettoPrestito(TipoPrestito tipo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            if (!partita.Impostazioni.SenzaScadenza) return EffettoPrestito(tipo, p);
            return tipo == TipoPrestito.Banca
                ? $"{Crediti(p.CreditiPrestito)} subito, poi {p.RateBanca} rate da {p.RataBanca}. Uno per volta."
                : $"{Crediti(p.CreditiPrestito)} subito, poi {p.RateStrozzino} rate da {p.RataStrozzino}: si restituisce prima, ma costa di più. Uno per volta.";
        }

        public static VoceGuida Guida(TipoAzione tipo, Partita partita)
        {
            VoceGuida voce = Guida(tipo, partita.Parametri);
            return partita.Impostazioni.SenzaScadenza && (tipo == TipoAzione.ChiedereUnPrestito || tipo == TipoAzione.Affidare)
                ? voce with { Fa = Effetto(tipo, partita) }
                : voce;
        }

        /// <summary>I rifiuti che con una durata parlano di meta' partita o delle ultime settimane; null: la frase di sempre.</summary>
        private static string RifiutoSenzaScadenza(MotivoRifiuto motivo, Partita partita)
        {
            if (!partita.Impostazioni.SenzaScadenza) return null;
            switch (motivo)
            {
                case MotivoRifiuto.OperaTroppoPresto: return $"L'opera del quartiere si fa dalla settimana {partita.SettimanaDellOpera}.";
                case MotivoRifiuto.PrestitoNonPossibile: return "Un prestito per volta; la banca non presta più a chi ha perso un'attività per i debiti.";
                case MotivoRifiuto.TroppiIsolatiPerTrattare:
                    return $"Niente tregue né scambi quando uno dei due tiene almeno {partita.IsolatiMassimiPerTrattare} isolati.";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ guida

        private static string GuidaComeSiVince(ParametriSimulazione p) =>
            $"Senza scadenza: vinci con tutti e {Rete.NumeroIsolati} gli isolati per {p.SettimanePerVittoria} settimane di fila. Traguardi, una volta sola: "
            + $"a {Partita.IsolatiDeiTraguardi[0]} isolati {PremioTraguardo(Partita.IsolatiDeiTraguardi[0], p)}; a {Partita.IsolatiDeiTraguardi[1]} {PremioTraguardo(Partita.IsolatiDeiTraguardi[1], p)} "
            + $"(i punti che non hai valgono {Crediti(p.CreditiPerPuntoSospetto)} l'uno); a {Partita.IsolatiDeiTraguardi[2]}, {PremioTraguardo(Partita.IsolatiDeiTraguardi[2], p)}.";

        private static string GuidaComeSiPerde(ParametriSimulazione p) =>
            $"Perdi se il sospetto arriva a {Numero(p.SospettoArresto)}, se c'è una rivolta nel tuo isolato di partenza, se nessuno sta con te per {p.SettimanePerAbbandono} settimane (dalla settimana {p.PrimaSettimanaAbbandono}), "
            + $"o se il rivale tiene tutto il quartiere per {p.SettimanePerVittoria} settimane, oppure almeno {p.IsolatiDominio} isolati per {p.SettimaneDominio} settimane mentre tu non ne hai nessuno.";

        private static List<string> GuidaSenzaScadenza(ParametriSimulazione p) => new List<string>
        {
            $"Il rivale lascia il quartiere se resta senza isolati per {p.SettimaneSenzaIsolatiPerLasciare} settimane, o con {p.IsolatiDelRivaleCheLascia} al massimo mentre tu ne hai almeno {p.IsolatiTuoiSeLascia}. Quando non c'è più e hai {p.IsolatiPerUnione} isolati, gli altri si uniscono da soli, uno a settimana.",
            $"Aspettare non conviene: la gente si abitua a un isolato migliorato (il merito cala del {Numero(p.QuotaAbitudine * 100)}% a settimana), e ogni {p.SettimaneTraRiorganizzazioni} settimane il rivale, se ha meno isolati di te, riceve {Crediti(p.CreditiPerIsolatoDiDistacco)} per ogni isolato di distacco. Un avviso lo dice una settimana prima."
        };

        // ------------------------------------------------------------------ fine partita

        public const string TitoloConquista = "Il quartiere è tuo";
        public const string LaCittaTiAspetta = "La città ti aspetta: arriverà presto.";

        private static string EsitoConquista(Stile stile)
        {
            switch (stile)
            {
                case Stile.Portavoce: return "Tutti e nove gli isolati ti hanno scelto come portavoce. Nessuno ha dovuto minacciare nessuno.";
                case Stile.Padrone: return "Tutti e nove gli isolati: pagano, abbassano gli occhi e non fanno domande.";
                default: return "Tutti e nove gli isolati. Qualcuno ti segue, qualcuno ha solo paura di te.";
            }
        }

        private static string ComeHaVintoIlRivale(Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            return partita.IsolatiTenuti(IlSuo) >= partita.IsolatiDaTenere
                ? $"Il rivale ha tenuto tutto il quartiere per {p.SettimanePerVittoria} settimane di fila."
                : $"Il rivale ha tenuto almeno {p.IsolatiDominio} isolati per {p.SettimaneDominio} settimane di fila, e tu nessuno.";
        }

        /// <summary>"Settimana 41 di 52", oppure "Settimana 87" senza scadenza.</summary>
        public static string SettimanaFinale(Partita p) => p.Impostazioni.SenzaScadenza
            ? $"Settimana {p.SettimanaInCorso}"
            : $"Settimana {System.Math.Min(p.SettimanaInCorso, p.Impostazioni.Durata)} di {p.Impostazioni.Durata}";

        // ------------------------------------------------------------------ grafici

        public static string TraguardoSulGrafico(int isolati) => $"Traguardo: {isolati} isolati";
        public const string RivaleViaSulGrafico = "Il rivale lascia il quartiere";
    }
}