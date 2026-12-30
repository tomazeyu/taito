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

        /// <summary>
        /// Nella barra in alto, dopo "Denaro": "10 crediti (+0 a settimana)". Se gli stipendi non bastano per tutti il saldo
        /// non deve sembrare tranquillo (T31): "10 crediti (+0, un uomo se ne va)".
        /// </summary>
        public static string DenaroInBarra(PrevisioneCrediti prev) =>
            prev.NonPagati > 0
                ? $"{Crediti(prev.DenaroOra)} ({Segno(prev.Saldo)}, un uomo se ne va)"
                : $"{Crediti(prev.DenaroOra)} ({Segno(prev.Saldo)} a settimana)";

        public static string ContributiDa(int isolati) => isolati == 1 ? "contributi da 1 isolato" : $"contributi da {isolati} isolati";

        /// <summary>"hai 4 uomini e i crediti bastano per 2"; "hai 2 uomini" se bastano per tutti.</summary>
        public static string UominiEPagati(PrevisioneCrediti prev) =>
            prev.NonPagati <= 0 ? $"hai {Uomini(prev.Uomini)}"
                : prev.Pagati == 0 ? $"hai {Uomini(prev.Uomini)} e i crediti non bastano per nessuno"
                : $"hai {Uomini(prev.Uomini)} e i crediti bastano per {prev.Pagati}";

        public static string PizzoDa(int persone) => $"pizzo da {Persone(persone)}";

        public static string StipendiDi(int uomini) => uomini == 1 ? "stipendio di 1 uomo" : $"stipendi di {uomini} uomini";

        /// <summary>Quanti crediti mancano a fine settimana per pagare tutti gli stipendi (0 se bastano).</summary>
        public static int MancanoPerGliStipendi(PrevisioneCrediti prev) =>
            prev.NonPagati <= 0 ? 0 : prev.Uomini * prev.StipendioUomo - (prev.DenaroOra + prev.Entrate);

        /// <summary>L'avviso prima dello scatto, se gli stipendi non bastano (V15: se ne va un uomo).</summary>
        /// <param name="liberi">Uomini non assegnati: se ce n'e' uno, si puo' congedare prima (T31).</param>
        public static string StipendiNonPagabili(PrevisioneCrediti prev, int liberi = 0) =>
            prev.NonPagati <= 0 ? null
                : $"Stipendi: a fine settimana mancano {Crediti(MancanoPerGliStipendi(prev))}. Un uomo se ne andrà, e può passare al rivale."
                  + (liberi > 0 ? " Puoi congedarne uno tu prima, con «Congeda»." : " Puoi ritirarne uno da un isolato e congedarlo.");

        /// <summary>Il dettaglio al passaggio del mouse su "Denaro".</summary>
        public static string DettaglioCrediti(PrevisioneCrediti prev, IReadOnlyList<Movimento> ultimi, ParametriSimulazione p)
        {
            var righe = new List<string>
            {
                $"Hai {Crediti(prev.DenaroOra)}. Alla fine della settimana:",
                $"Entrate: lavoro {Segno(prev.Lavoro)} · pizzo {Segno(prev.Pizzo)} "
                + (prev.CheSiPiegano == 0 ? "(nessuno lo paga)" : $"({Persone(prev.CheSiPiegano)} che si piegano a te)"),
            };
            if (p.CreditiContributo > 0)
                righe.Add($"Contributi {Segno(prev.Contributi)} "
                          + (prev.IsolatiCheContribuiscono == 0 ? "(nessun isolato tuo dove ti seguono più di quanti si piegano)"
                              : prev.IsolatiCheContribuiscono == 1 ? "(1 isolato tuo dove ti seguono più di quanti si piegano)"
                              : $"({prev.IsolatiCheContribuiscono} isolati tuoi dove ti seguono più di quanti si piegano)"));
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
            if (p.CreditiContributo > 0)
                righe.Add($"Contributi: {Segno(p.CreditiContributo)} a settimana per ogni isolato tuo dove chi ti segue è più di chi si piega a te.");
            if (prev.Uomini > 0 && p.CongedoPossibile)
                righe.Add($"Spendere meno: congeda un uomo libero, {Segno(-prev.StipendioUomo)} di stipendi a settimana.");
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

        /// <summary>
        /// Il pulsante «Congeda» accanto agli uomini (T31): che cosa fa e il saldo di prima e di dopo; spento, perche'
        /// e che cosa fare.
        /// </summary>
        public static string Congedo(Partita partita)
        {
            var azione = Azione.Congedare(IdFazione.Giocatore);
            MotivoRifiuto motivo = partita.PuoFare(azione);
            if (motivo != MotivoRifiuto.Nessuno)
            {
                string passo = ComeSbloccare(TipoAzione.Congedare, motivo, partita);
                return $"{NomeAzione(TipoAzione.Congedare)}. {Rifiuto(motivo, partita)}{(passo.Length > 0 ? " " + passo : "")}";
            }

            PrevisioneCrediti ora = partita.PrevisioneCrediti(IdFazione.Giocatore);
            PrevisioneCrediti dopo = partita.PrevisioneCrediti(IdFazione.Giocatore, -1);
            string saldo = $"Il saldo passa da {Segno(ora.Saldo)} a {Segno(dopo.Saldo)} a settimana.";
            if (ora.NonPagati > 0 && dopo.NonPagati == 0) saldo += " Così gli stipendi bastano per tutti e nessuno se ne va da solo.";
            else if (ora.NonPagati > 0) saldo += " Gli stipendi non bastano ancora per tutti.";
            return $"{NomeAzione(TipoAzione.Congedare)}: {Effetto(TipoAzione.Congedare, partita.Parametri)} {saldo}";
        }

        /// <summary>Nella scheda dell'isolato (T31): i contributi che darebbe a chi lo tiene, o perche' no.</summary>
        public static string ContributiQui(Partita partita, int isolato)
        {
            ParametriSimulazione p = partita.Parametri;
            Isolato i = partita.Quartiere.Isolati[isolato];
            if (i.TenutoDa == null) return $"nessuno: non lo tiene nessuno ({Segno(p.CreditiContributo)} a settimana a chi lo tiene, se chi lo segue è più di chi si piega)";
            IdFazione chi = i.TenutoDa.Value;
            int seguono = 0, siPiegano = 0, incerti = 0;
            foreach (Abitante a in i.Abitanti)
            {
                Posizione posizione = partita.PosizioneDi(a);
                if (partita.Incerto(a)) incerti++; // fermento 3c: fuori dai conti
                else if (posizione.Segue(chi)) seguono++;
                else if (posizione.SiPiega(chi)) siPiegano++;
            }

            bool tu = chi == IdFazione.Giocatore;
            string conta = tu ? $"ti seguono {seguono}, si piegano a te {siPiegano}" : $"lo seguono {seguono}, si piegano {siPiegano}";
            if (incerti > 0) conta += $", più {IncertiQui(incerti)}";
            int crediti = partita.ContributoCheRenderebbe(isolato, chi);
            if (crediti > 0) return $"{Segno(crediti)} a settimana {(tu ? "a te" : "al rivale")} ({conta})";
            return $"nessuno ({conta}: servono più persone che {(tu ? "ti" : "lo")} seguono che persone che si piegano)";
        }

        /// <summary>Prima di chiedere il pizzo: quanto renderebbe adesso in questo isolato.</summary>
        public static string PizzoQui(Partita partita, int isolato)
        {
            int crediti = partita.PizzoCheRenderebbe(isolato, IdFazione.Giocatore);
            int persone = crediti / System.Math.Max(1, partita.Parametri.CreditiPizzo);
            return persone == 0
                ? "Qui non si piega nessuno: renderebbe 0 crediti." + SeNonPagaNessuno(partita)
                : $"Qui si piega{(persone == 1 ? "" : "no")} a te {Persone(persone)}: renderebbe {Crediti(crediti)} a settimana." + SospettoSePagano(partita);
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

            string consuma = prev.Uomini == 0 ? "non entra niente oltre il lavoro"
                : prev.NonPagati > 0 ? $"{UominiEPagati(prev)}: gli stipendi ({Segno(-prev.Stipendi)}) si mangiano tutte le entrate ({Segno(prev.Entrate)}) e un uomo se ne andrà"
                : prev.Uomini == 1 ? $"lo stipendio del tuo uomo ({Segno(-prev.Stipendi)}) si mangia le entrate ({Segno(prev.Entrate)})"
                : $"gli stipendi dei tuoi {prev.Uomini} uomini ({Segno(-prev.Stipendi)}) si mangiano le entrate ({Segno(prev.Entrate)})";
            return $"Mancano {Crediti(mancano)}, e aspettando non arriveranno: il saldo è {Segno(prev.Saldo)} a settimana, perché {consuma}. "
                   + StradePerICrediti(partita, prev);
        }

        /// <summary>
        /// Quando aspettare non basta (T31): le strade vere per avere crediti, solo quelle che adesso servono.
        /// Congedare se hai uomini; i contributi se c'e' un isolato tuo che ancora non li da'; il pizzo se qualcuno si piega a te.
        /// </summary>
        public static string StradePerICrediti(Partita partita, PrevisioneCrediti prev)
        {
            ParametriSimulazione p = partita.Parametri;
            Fazione tu = partita.Fazione(IdFazione.Giocatore);
            var strade = new List<string>();
            if (prev.Uomini > 0 && p.CongedoPossibile)
                strade.Add(tu.UominiNonAssegnati > 0
                    ? $"congeda un uomo libero con «Congeda» ({Segno(p.StipendioUomo)} a settimana di saldo)"
                    : $"ritira un uomo da un isolato e congedalo ({Segno(p.StipendioUomo)} a settimana di saldo)");
            if (p.CreditiContributo > 0)
                strade.Add(prev.IsolatiCheContribuiscono == 0
                    ? $"tieni un isolato dove chi ti segue è più di chi si piega a te ({Segno(p.CreditiContributo)} a settimana ciascuno)"
                    : $"tieni un altro isolato dove chi ti segue è più di chi si piega a te ({Segno(p.CreditiContributo)} a settimana)");
            int pizzo = 0;
            foreach (Isolato isolato in partita.Quartiere.Isolati)
                if (!isolato.PizzoAttivo) pizzo += partita.PizzoCheRenderebbe(isolato.Id, IdFazione.Giocatore);
            if (pizzo > 0) strade.Add($"chiedi il pizzo dove comandi (adesso renderebbe {Crediti(pizzo)} a settimana)");
            if (strade.Count == 0) return "";
            return "Per avere crediti: " + string.Join("; oppure ", strade) + ".";
        }

        /// <summary>Sul pulsante spento: il motivo in poche parole.</summary>
        public static string MotivoBreve(TipoAzione tipo, MotivoRifiuto motivo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            if (motivo == MotivoRifiuto.OperaTroppoPresto && partita.Impostazioni.SenzaScadenza) return $"dalla settimana {partita.SettimanaDellOpera}"; // T71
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
                    return tipo == TipoAzione.Presidiare || tipo == TipoAzione.Congedare ? "nessun uomo libero" : $"servono {Uomini(p.UominiPunizione)} lì";
                case MotivoRifiuto.NessunUomoNellIsolato: return "serve 1 uomo lì";
                case MotivoRifiuto.IsolatoDifeso: return "isolato difeso";
                case MotivoRifiuto.IsolatoChiusoDopoRivolta: return "chiuso dalla rivolta";
                case MotivoRifiuto.RitiratoDopoUnoScontro: return "dopo lo scontro";
                case MotivoRifiuto.PresidiSospesi: return "uomini nascosti";
                case MotivoRifiuto.IsolatoNonTuo: return "serve un isolato tuo";
                case MotivoRifiuto.PizzoGiaAttivo: return "già chiesto";
                case MotivoRifiuto.NessunPizzo: return "nessun pizzo qui"; // T72
                case MotivoRifiuto.EventoGiaQuestaSettimana: return "già un evento";
                case MotivoRifiuto.ParcoGiaPresente: return "parco già fatto";
                case MotivoRifiuto.SeguaciInsufficienti:
                    return $"servono {(EdificioDaCostruire(tipo) ? p.SeguaciEdificioVicini : p.SeguaciParcoVicini)} seguaci";
                default: return MotivoBreveCostruire(motivo) ?? "non ora";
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
                    if (tipo == TipoAzione.Congedare)
                        return partita.UominiTotali(IdFazione.Giocatore) == 0
                            ? "Non hai uomini da congedare."
                            : "Si congeda solo un uomo libero: prima ritiralo da un isolato, nella scheda dell'isolato.";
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
