using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Passo D, parte 3 (T28): crediti, saldo della settimana, azioni spente con il motivo e il passo per sbloccarle.
    // I numeri vengono sempre dal nucleo (PrevisioneCrediti, CostoDi, Parametri).
    public static partial class Frasi
    {
        /// <summary>"+5", "−5", "+0".</summary>
        public static string Segno(int n) => n < 0 ? $"\u2212{-n}" : $"+{n}";

        public static string Crediti(int n) => n == 1 ? "1 credito" : $"{n} crediti";

        public static string Uomini(int n) => n == 1 ? "1 uomo" : $"{n} uomini";

        public static string Persone(int n) => n == 1 ? "1 persona" : $"{n} persone";

        /// <summary>Nella barra in alto, dopo "Denaro": "10 crediti (+0 a settimana)".</summary>
        public static string DenaroInBarra(PrevisioneCrediti prev) => $"{Crediti(prev.DenaroOra)} ({Segno(prev.Saldo)} a settimana)";

        public static string PizzoDa(int persone) => $"pizzo da {Persone(persone)}";

        public static string StipendiDi(int uomini) => uomini == 1 ? "stipendio di 1 uomo" : $"stipendi di {uomini} uomini";

        /// <summary>Quanti crediti mancano a fine settimana per pagare tutti gli stipendi (0 se bastano).</summary>
        public static int MancanoPerGliStipendi(PrevisioneCrediti prev) =>
            prev.NonPagati <= 0 ? 0 : prev.Uomini * prev.StipendioUomo - (prev.DenaroOra + prev.Entrate);

        /// <summary>L'avviso prima dello scatto, se gli stipendi non bastano (V15: se ne va un uomo).</summary>
        public static string StipendiNonPagabili(PrevisioneCrediti prev) =>
            prev.NonPagati <= 0 ? null
                : $"Stipendi: a fine settimana mancano {Crediti(MancanoPerGliStipendi(prev))}. Un uomo se ne andrà.";

        /// <summary>Il dettaglio al passaggio del mouse su "Denaro".</summary>
        public static string DettaglioCrediti(PrevisioneCrediti prev, IReadOnlyList<Movimento> ultimi, ParametriSimulazione p)
        {
            var righe = new List<string>
            {
                $"Hai {Crediti(prev.DenaroOra)}. Alla fine della settimana:",
                $"Entrate: lavoro {Segno(prev.Lavoro)} · pizzo {Segno(prev.Pizzo)} "
                + (prev.CheSiPiegano == 0 ? "(nessuno lo paga)" : $"({Persone(prev.CheSiPiegano)} che si piegano a te)"),
            };
            if (prev.Uomini == 0) righe.Add("Uscite: nessuna, non hai uomini.");
            else if (prev.NonPagati == 0)
                righe.Add($"Uscite: stipendi {Segno(-prev.Stipendi)} ({Uomini(prev.Uomini)} × {prev.StipendioUomo})");
            else
                righe.Add($"Uscite: stipendi {Segno(-prev.Stipendi)}: ne paghi {prev.Pagati} su {prev.Uomini} ({prev.StipendioUomo} a uomo). "
                          + $"Mancano {Crediti(MancanoPerGliStipendi(prev))}: un uomo se ne andrà.");
            righe.Add($"Saldo: {Segno(prev.Saldo)} a settimana, poi avrai {Crediti(prev.DenaroDopo)}.");

            righe.Add("");
            righe.Add("Ultimi movimenti:");
            if (ultimi.Count == 0) righe.Add("Nessuno, finora.");
            foreach (Movimento m in ultimi) righe.Add($"Settimana {m.Settimana} · {m.Motivo} {Segno(m.Quanto)}");

            righe.Add("");
            righe.Add("Come guadagnare:");
            righe.Add($"Lavoro: {Segno(p.CreditiLavoro)} a settimana, fisso.");
            righe.Add($"Pizzo: {Segno(p.CreditiPizzo)} a settimana per ogni persona che si piega a te in un isolato tuo dove l'hai chiesto. Chi ti segue non paga.");
            return string.Join("\n", righe);
        }

        /// <summary>
        /// Prima di prendere uomini (Reclutare, "Offrire lavoro"): il saldo di adesso e quello dopo, con le formule dello
        /// scatto. <paramref name="rischio"/> e' vero se il saldo arriva a zero o sotto, o se gli stipendi non bastano.
        /// Vuoto se adesso i crediti non bastano: la spesa non si puo' fare, il saldo dopo non avrebbe senso.
        /// </summary>
        public static string SaldoConUominiInPiu(Partita partita, int uomini, int costo, out bool rischio)
        {
            PrevisioneCrediti ora = partita.PrevisioneCrediti(IdFazione.Giocatore);
            rischio = false;
            if (ora.DenaroOra < costo) return "";
            PrevisioneCrediti dopo = partita.PrevisioneCrediti(IdFazione.Giocatore, uomini, -costo);
            string testo = $"Il saldo passa da {Segno(ora.Saldo)} a {Segno(dopo.Saldo)} a settimana.";
            rischio = dopo.Saldo <= 0 || dopo.NonPagati > 0;
            if (dopo.NonPagati > 0) testo += " Non bastano per tutti gli stipendi: un uomo se ne andrà.";
            else if (dopo.Saldo <= 0) testo += " Così i crediti non crescono più.";
            return testo;
        }

        /// <summary>Prima di chiedere il pizzo: quanto renderebbe adesso in questo isolato.</summary>
        public static string PizzoQui(Partita partita, int isolato)
        {
            int crediti = partita.PizzoCheRenderebbe(isolato, IdFazione.Giocatore);
            int persone = crediti / System.Math.Max(1, partita.Parametri.CreditiPizzo);
            return persone == 0
                ? "Qui non si piega nessuno: renderebbe 0 crediti."
                : $"Qui si piega{(persone == 1 ? "" : "no")} a te {Persone(persone)}: renderebbe {Crediti(crediti)} a settimana.";
        }

        /// <summary>Quanti crediti mancano e quando arriveranno con il saldo di adesso; o perche' aspettando non arrivano.</summary>
        public static string CreditiMancanti(Partita partita, int costo)
        {
            PrevisioneCrediti prev = partita.PrevisioneCrediti(IdFazione.Giocatore);
            int mancano = System.Math.Max(1, costo - prev.DenaroOra);
            if (prev.Saldo > 0)
            {
                int settimane = (mancano + prev.Saldo - 1) / prev.Saldo;
                return $"Mancano {Crediti(mancano)}. Con il saldo di adesso ({Segno(prev.Saldo)} a settimana) li avrai {TraSettimane(settimane)}.";
            }

            string consuma = prev.Stipendi == 0 ? "non entra niente"
                : prev.Pagati == 1 ? $"lo stipendio di 1 uomo ({Segno(-prev.Stipendi)}) si mangia le entrate ({Segno(prev.Entrate)})"
                : $"gli stipendi di {prev.Pagati} uomini ({Segno(-prev.Stipendi)}) si mangiano le entrate ({Segno(prev.Entrate)})";
            return $"Mancano {Crediti(mancano)}, e aspettando non arriveranno: il saldo è {Segno(prev.Saldo)} a settimana, perché {consuma}. "
                   + $"Per guadagnare: chiedi il pizzo dove comandi ({Segno(partita.Parametri.CreditiPizzo)} a settimana per ogni persona che si piega a te).";
        }

        /// <summary>Sul pulsante spento: il motivo in poche parole.</summary>
        public static string MotivoBreve(TipoAzione tipo, MotivoRifiuto motivo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (motivo)
            {
                case MotivoRifiuto.Nessuno: return "";
                case MotivoRifiuto.PartitaFinita: return "partita finita";
                case MotivoRifiuto.EventoInAttesa: return "prima l'evento";
                case MotivoRifiuto.FuoriScena: return "fuori scena";
                case MotivoRifiuto.BersaglioNonValido: return "nessun bersaglio";
                case MotivoRifiuto.TempoInsufficiente: return "tempo finito";
                case MotivoRifiuto.DenaroInsufficiente: return $"servono {partita.CostoDi(tipo).Denaro} crediti";
                case MotivoRifiuto.GiaParlatoQuestaSettimana: return "già parlato";
                case MotivoRifiuto.NessunPartecipante: return "non verrebbe nessuno";
                case MotivoRifiuto.NonEUnMilitante: return "serve un militante";
                case MotivoRifiuto.NessunoACuiParlare: return "nessuno a cui parlare";
                case MotivoRifiuto.TestimoneNonValido: return "nessun testimone";
                case MotivoRifiuto.GiaDenunciatoDiRecente: return "denuncia recente";
                case MotivoRifiuto.UominiInsufficienti:
                    return tipo == TipoAzione.Presidiare ? "nessun uomo libero" : $"servono {Uomini(p.UominiPunizione)} lì";
                case MotivoRifiuto.NessunUomoNellIsolato: return "serve 1 uomo lì";
                case MotivoRifiuto.IsolatoDifeso: return "isolato difeso";
                case MotivoRifiuto.IsolatoChiusoDopoRivolta: return "chiuso dalla rivolta";
                case MotivoRifiuto.RitiratoDopoUnoScontro: return "dopo lo scontro";
                case MotivoRifiuto.PresidiSospesi: return "uomini nascosti";
                case MotivoRifiuto.IsolatoNonTuo: return "serve un isolato tuo";
                case MotivoRifiuto.PizzoGiaAttivo: return "già lo pagano";
                case MotivoRifiuto.EventoGiaQuestaSettimana: return "già un evento";
                default: return "non ora";
            }
        }

        /// <summary>Il passo da fare per sbloccare l'azione; vuoto se non c'e' niente da fare.</summary>
        public static string ComeSbloccare(TipoAzione tipo, MotivoRifiuto motivo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            Fazione tu = partita.Fazione(IdFazione.Giocatore);
            switch (motivo)
            {
                case MotivoRifiuto.EventoInAttesa: return "Scegli una risposta nella finestra dell'evento.";
                case MotivoRifiuto.BersaglioNonValido: return "Scegli una persona o un isolato con il bordo giallo.";
                case MotivoRifiuto.TempoInsufficiente:
                    return $"Servono {Costo(partita.CostoDi(tipo).Tempo, 0)}, te ne restano {tu.Tempo}: a fine settimana il tempo torna a {p.TempoSettimanale}.";
                case MotivoRifiuto.GiaParlatoQuestaSettimana: return "Parla con qualcun altro, o riprova la prossima settimana.";
                case MotivoRifiuto.NessunPartecipante: return "Prima fatti conoscere: parla con qualcuno dell'isolato, o chiedi a un militante di parlare ai vicini.";
                case MotivoRifiuto.NonEUnMilitante: return $"Parla con chi ti segue finché arriva a sostegno {Numero(p.SogliaMilitante)}.";
                case MotivoRifiuto.NessunoACuiParlare: return "Scegli un militante con conoscenti che non ti seguono ancora.";
                case MotivoRifiuto.TestimoneNonValido: return "Fai sentire al sicuro chi ti segue: Difesa abbassa la paura del rivale.";
                case MotivoRifiuto.UominiInsufficienti:
                    return tipo == TipoAzione.Presidiare
                        ? $"Recluta ({Crediti(p.CostoUomo)}) o ritira un uomo da un isolato."
                        : $"Porta qui almeno {Uomini(p.UominiPunizione)} con Presidiare.";
                case MotivoRifiuto.NessunUomoNellIsolato: return "Porta qui un uomo con Presidiare.";
                case MotivoRifiuto.IsolatoDifeso: return "Aspetta che finisca la difesa: il riquadro dell'isolato dice per quante settimane.";
                case MotivoRifiuto.IsolatoChiusoDopoRivolta: return "Aspetta che l'isolato si calmi: riapre da solo.";
                case MotivoRifiuto.RitiratoDopoUnoScontro: return "Riprova la prossima settimana.";
                case MotivoRifiuto.PresidiSospesi: return $"Tornano disponibili dalla settimana {tu.PresidiSospesiFinoA + 1}.";
                case MotivoRifiuto.IsolatoNonTuo: return $"Prima prendi l'isolato: almeno il {p.PercentualeConquista}% delle persone con te.";
                case MotivoRifiuto.EventoGiaQuestaSettimana: return "Riprova la prossima settimana.";
                default: return "";
            }
        }
    }
}
