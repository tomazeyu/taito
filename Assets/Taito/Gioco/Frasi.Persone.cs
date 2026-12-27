using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Passo "Quartiere in fermento", parte 3: i caratteri (3a), "perche' non ti segue" (3b), gli incerti (3c).
    /// Solo testi, dai dati veri del nucleo; per gli incerti mai il sostegno esatto verso di te.
    /// </summary>
    public static partial class Frasi
    {
        // --- 3a caratteri ---

        public static string NomeCarattere(Carattere c)
        {
            switch (c)
            {
                case Carattere.Altruista: return "altruista";
                case Carattere.Ambizioso: return "ambizioso";
                case Carattere.Brontolone: return "brontolone";
                case Carattere.Orgoglioso: return "orgoglioso";
                case Carattere.Festaiolo: return "festaiolo";
                case Carattere.Riservato: return "riservato";
                default: return null;
            }
        }

        public static readonly Carattere[] Caratteri =
            { Carattere.Altruista, Carattere.Ambizioso, Carattere.Brontolone, Carattere.Orgoglioso, Carattere.Festaiolo, Carattere.Riservato };

        public static string GuidaCaratteri(ParametriSimulazione p) =>
            $"Caratteri: il {p.PercentualeSenzaCarattere}% delle persone non ne ha uno; gli altri ne hanno uno solo, scritto nella sua scheda con un'icona. "
            + "Vale anche per il rivale.";

        public const string GuidaPercheNonTiSegue =
            "Nella scheda di chi non ti segue: com'è, che cosa ha intorno, che cosa ha da perdere, e le azioni che con lei funzionano meglio adesso. "
            + "Per chi ti segue: perché ti segue e che cosa potrebbe fartela perdere.";

        /// <summary>Una frase: che cosa funziona meglio e che cosa peggio, con i numeri dei parametri.</summary>
        public static string FraseCarattere(Carattere c, ParametriSimulazione p)
        {
            switch (c)
            {
                case Carattere.Altruista:
                    return "Altruista: se aiuti o fai un favore a un suo conoscente lo sente doppio; se intimidisci un suo conoscente, il suo rancore è doppio.";
                case Carattere.Ambizioso:
                    return $"Ambizioso: se lo assumi, sostegno +{p.SostegnoAssuntoAmbizioso:0}; da collaboratore rende la metà in più. Parlargli vale {Volte(p.ParlareAmbizioso)}.";
                case Carattere.Brontolone:
                    return $"Brontolone: merito e richieste esaudite valgono doppio, ma anche le richieste ignorate e il merito negativo. Parlargli vale {Volte(p.ParlareBrontolone)}.";
                case Carattere.Orgoglioso:
                    return $"Orgoglioso: parlargli vale {Volte(p.ParlareOrgoglioso)}; aiuti e favori a metà; se lo intimidisci, paura a metà e rancore doppio.";
                case Carattere.Festaiolo:
                    return $"Festaiolo: assemblee, feste e volantini valgono {Volte(p.RiunioniFestaiolo)}; parlargli vale {Volte(p.ParlareFestaiolo)}.";
                case Carattere.Riservato:
                    return $"Riservato: parlargli vale {Volte(p.ParlareRiservato)}; assemblee, feste e volantini a metà.";
                default: return null;
            }
        }

        private static string Volte(double x) => x == 0.5 ? "la metà" : x == 1.5 ? "una volta e mezza" : $"×{x:0.##}";

        // --- 3c incerti ---

        public const string IncertoTitolo = "Non si sa da che parte sta";

        public static string IncertoSpiegazione(ParametriSimulazione p) =>
            $"Teme il rivale e non dice che cosa pensa di te. Parlale o aiutala: per {p.SettimaneVistoDaVicino} settimane vedrai il numero esatto.";

        public static string SostegnoIncerto(int da, int a) => $"tra {da} e {a}";

        /// <summary>Sotto il mouse: il sostegno come intervallo e la paura del rivale, vera (quella si vede).</summary>
        public static string SostegnoDellIncerto(Partita p, Abitante a)
        {
            (int da, int fino) = p.IntervalloIncerto(a);
            return $"Sostegno {SostegnoIncerto(da, fino)} · {PauraDelRivale(p.Rivale)} {(int)System.Math.Round(a.Paura(IdFazione.Rivale))}";
        }

        public static string VoceIncerti(bool accesa) => accesa ? "Chi ha paura non dice che cosa pensa: sì" : "Chi ha paura non dice che cosa pensa: no";

        public static string IncertiQui(int incerti) => incerti == 1 ? "1 incerto" : $"{incerti} incerti";

        /// <summary>Scheda dell'isolato: fuori dai conti sopra, senza dire da che parte stanno.</summary>
        public static string IncertiNellIsolato(int incerti) =>
            $"In più {IncertiQui(incerti)}: temono il rivale e non dicono da che parte stanno (non contano qui sopra).";

        public const string GuidaIncerti =
            "Incerti: chi teme il rivale almeno 50 non dice che cosa pensa di te. Ha un «?» sopra la testa e appare piegato al rivale; "
            + "il suo sostegno verso di te si vede come un intervallo largo 30, e non conta nei numeri «con te» delle targhe e della scheda. "
            + "Dopo che gli parli o lo aiuti vedi il numero esatto per 4 settimane. Le regole usano sempre il valore vero. Si spegne dal menu.";

        // --- 3b perche' non ti segue ---

        /// <summary>
        /// Le righe della scheda: chi non sta con te ha "Com'è", "Intorno", "Da perdere" e "Con lei funziona"; chi ti segue
        /// "Ti segue perché" e "Potresti perderla". Null se non c'e' niente da dire (rivale fuori scena e nessun dato).
        /// </summary>
        public static List<(string Voce, string Testo)> PercheNonTiSegue(Partita p, Abitante a)
        {
            ParametriSimulazione par = p.Parametri;
            var righe = new List<(string, string)>();
            Posizione vista = p.PosizioneVista(a);
            bool incerto = p.Incerto(a);
            bool lui = p.Fazione(IdFazione.Rivale).InScena;
            string rivale = IlRivale(p.Rivale);

            // Com'e': tratti e carattere.
            var come = new List<string>(Tratti(a, par));
            if (NomeCarattere(a.Carattere) is string carattere) come.Add(carattere);
            righe.Add(("Com'è", come.Count > 0 ? string.Join(", ", come) : "nella media, senza un carattere particolare"));

            if (!incerto && vista.Segue(IdFazione.Giocatore))
            {
                righe.Add(("Ti segue perché", PercheTiSegue(p, a)));
                righe.Add(("Potresti perderla", RischiDiPerderla(p, a, rivale, lui)));
                return righe;
            }

            // Intorno: uomini, conoscenti che seguono qualcuno, qualita' dell'isolato.
            Isolato isolato = p.Quartiere.Isolati[a.Isolato];
            var intorno = new List<string>();
            if (lui && isolato.Uomini(IdFazione.Rivale) > 0) intorno.Add($"{Uomini(isolato.Uomini(IdFazione.Rivale))} {DiChi(p.Rivale)} qui");
            if (isolato.Uomini(IdFazione.Giocatore) > 0)
                intorno.Add(isolato.Uomini(IdFazione.Giocatore) == 1 ? "1 tuo uomo qui" : $"{isolato.Uomini(IdFazione.Giocatore)} tuoi uomini qui");
            IReadOnlyList<int> conoscenti = p.Quartiere.Rete.Conoscenti(a.Id);
            int conTe = conoscenti.Count(id => p.PosizioneVista(p.Quartiere.Abitanti[id]).Segue(IdFazione.Giocatore));
            int conLui = lui ? conoscenti.Count(id => p.PosizioneVista(p.Quartiere.Abitanti[id]).Segue(IdFazione.Rivale)) : 0;
            intorno.Add(conoscenti.Count == 0 ? "non conosce nessuno"
                : $"conosce {(conoscenti.Count == 1 ? "1 persona" : $"{conoscenti.Count} persone")}: {conTe} ti {(conTe == 1 ? "segue" : "seguono")}"
                  + (lui ? $", {conLui} {(conLui == 1 ? "segue" : "seguono")} {rivale}" : ""));
            if (par.QualitaEMerito) intorno.Add($"qualità dell'isolato {QualitaIntera(isolato.Qualita)}");
            righe.Add(("Intorno", string.Join("; ", intorno)));

            // Da perdere: negozio, posto di lavoro, paura.
            var perdere = new List<string>();
            if (p.EGestore(a)) perdere.Add("ha un negozio");
            if (a.LavoraPer == IdFazione.Rivale) perdere.Add($"lavora per {rivale}");
            else if (a.LavoraPer == IdFazione.Giocatore) perdere.Add("lavora per te");
            if (lui && a.Paura(IdFazione.Rivale) >= par.SogliaSiPiega / 2) perdere.Add($"ha paura di {rivale} ({(int)Math.Round(a.Paura(IdFazione.Rivale))})");
            righe.Add(("Da perdere", perdere.Count > 0 ? string.Join("; ", perdere) : "niente di particolare"));

            string funziona = ConLeiFunziona(p, a);
            if (funziona != null) righe.Add(("Con lei funziona", funziona));
            return righe;
        }

        private static string DiChi(TipoRivale rivale) => rivale == TipoRivale.BandaDelMercato ? "della banda" : "dell'attivista rivale";

        /// <summary>Le due cause che le hanno dato piu' sostegno verso di te nelle ultime 8 settimane.</summary>
        private static string PercheTiSegue(Partita p, Abitante a)
        {
            int da = p.SettimanaInCorso - 8;
            var cause = p.Cause.Di(a.Id)
                .Where(v => v.Settimana > da && v.Fazione == IdFazione.Giocatore && v.Grandezza == Simulazione.Grandezza.Sostegno && v.Quantita > 0)
                .GroupBy(v => v.Causa)
                .Select(g => (Causa: g.Key, Somma: g.Sum(v => v.Quantita)))
                .OrderByDescending(x => x.Somma).ThenBy(x => (int)x.Causa)
                .Take(2)
                .Select(x => $"{Causa(x.Causa)} (+{Math.Round(x.Somma):0})")
                .ToList();
            string soglia = $"sostegno {(int)Math.Round(a.Sostegno(IdFazione.Giocatore))}, la soglia è {p.Parametri.SogliaSegue:0}";
            return cause.Count > 0 ? $"{soglia}; di recente: {string.Join(", ", cause)}" : soglia;
        }

        private static string RischiDiPerderla(Partita p, Abitante a, string rivale, bool lui)
        {
            ParametriSimulazione par = p.Parametri;
            Isolato isolato = p.Quartiere.Isolati[a.Isolato];
            var rischi = new List<string>();
            if (a.Sostegno(IdFazione.Giocatore) < par.SogliaSegue + 10) rischi.Add("è appena sopra la soglia");
            if (lui && isolato.Uomini(IdFazione.Rivale) > 0) rischi.Add($"qui ci sono uomini {DiChi(p.Rivale)}: la paura sale");
            if (lui && a.Paura(IdFazione.Rivale) >= par.SogliaSiPiega / 2) rischi.Add($"ha già paura di {rivale}");
            if (a.Rancore(IdFazione.Giocatore) >= 20) rischi.Add($"ha rancore verso di te ({(int)Math.Round(a.Rancore(IdFazione.Giocatore))})");
            if (p.Quartiere.Rete.Conoscenti(a.Id).Count == 0) rischi.Add("nessun conoscente ne parla");
            return rischi.Count > 0 ? string.Join("; ", rischi) : "per ora niente la minaccia";
        }

        /// <summary>Le una o due azioni possibili che le danno di piu', dalle anteprime del nucleo.</summary>
        private static string ConLeiFunziona(Partita p, Abitante a)
        {
            ParametriSimulazione par = p.Parametri;
            var migliori = new List<(string Nome, double Punteggio, double Sostegno)>();
            foreach (VoceAzione voce in ElencoAzioni.PerAbitante(p, a.Id))
            {
                if (!voce.Possibile || voce.Azione.Bersaglio != a.Id || voce.Tipo == TipoAzione.FarIncontrare) continue;
                Anteprima ant = p.Anteprima(voce.Azione);
                if (!ant.Possibile) continue;
                double sostegno = ant.Variazioni.Where(v => v.IdAbitante == a.Id && v.Fazione == IdFazione.Giocatore && v.Grandezza == Simulazione.Grandezza.Sostegno)
                    .Sum(v => v.Quantita);
                double paura = ant.Variazioni.Where(v => v.IdAbitante == a.Id && v.Fazione == IdFazione.Giocatore && v.Grandezza == Simulazione.Grandezza.Paura)
                    .Sum(v => v.Quantita);
                double punteggio = sostegno / par.SogliaSegue + paura / par.SogliaSiPiega;
                if (punteggio > 0) migliori.Add((NomeBreve(voce.Tipo), punteggio, sostegno));
            }

            if (migliori.Count == 0) return null;
            return string.Join(" · ", migliori.OrderByDescending(m => m.Punteggio).ThenBy(m => m.Nome, StringComparer.Ordinal).Take(2)
                .Select(m => m.Sostegno > 0 ? $"{m.Nome} (sostegno +{Math.Round(m.Sostegno):0})" : $"{m.Nome} (paura)"));
        }
    }
}
