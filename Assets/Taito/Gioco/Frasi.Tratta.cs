using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Un rivale vivo, parte 4: le frasi del trattare (tregua, scambio, lasciare, tradire).</summary>
    public static partial class Frasi
    {
        private static string NomeTratta(TipoAzione tipo) =>
            tipo == TipoAzione.Trattare ? "Trattare" : tipo == TipoAzione.RompereLaTregua ? "Rompere la tregua" : null;

        private static string NomeBreveTratta(TipoAzione tipo) =>
            tipo == TipoAzione.Trattare ? "Tratta" : tipo == TipoAzione.RompereLaTregua ? "Rompi" : null;

        private static string EffettoTratta(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.Trattare:
                    return $"Proponi al rivale una tregua di {Settimane(p.SettimaneTregua)}, uno scambio di isolati o di pagarlo perché lasci un isolato. "
                           + "Prima di proporre vedi se accetterà e perché.";
                case TipoAzione.RompereLaTregua: return "La tregua finisce subito: puoi tornare negli isolati del rivale, e lui nei tuoi.";
                default: return null;
            }
        }

        private static string RischioTratta(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.Trattare:
                    return $"La mezza giornata la spendi anche se rifiuta. Una proposta ogni {Settimane(p.SettimaneTraProposte)}.";
                case TipoAzione.RompereLaTregua:
                    return $"Sostegno -{Numero(p.CaloSostegnoTradimento)} da chi ti segue; per {Settimane(p.SettimaneSenzaTregue)} il rivale non accetta tregue, e si ricorda della promessa rotta.";
                default: return null;
            }
        }

        private static string RifiutoTratta(TipoAzione tipo, MotivoRifiuto motivo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (motivo)
            {
                case MotivoRifiuto.TroppoPresto when tipo == TipoAzione.Trattare:
                    return $"Una proposta ogni {Settimane(p.SettimaneTraProposte)}: la prossima dalla settimana {partita.ProssimaProposta(IdFazione.Giocatore)}.";
                case MotivoRifiuto.NonSiFida:
                    return $"Hai rotto una tregua: fino alla settimana {partita.NienteTregueFinoA} non ne accetta.";
                default: return RifiutoTregua(motivo, p);
            }
        }

        /// <summary>I motivi del trattare senza la partita (anche nella catena generica di <see cref="Rifiuto"/>).</summary>
        private static string RifiutoTregua(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.NonSiFida: return $"Hai rotto una tregua: per {Settimane(p.SettimaneSenzaTregue)} non ne accetta.";
                case MotivoRifiuto.InTregua:
                    return "Siete in tregua: niente azioni negli isolati del rivale, tranne sulle tue attività e sui tuoi dipendenti.";
                case MotivoRifiuto.PromessoDiNonTornare: return "Ha promesso di non tornare in questo isolato.";
                case MotivoRifiuto.NonInTregua: return "Non c'è nessuna tregua da rompere.";
                case MotivoRifiuto.GiaInTregua: return "Siete già in tregua.";
                case MotivoRifiuto.TroppiIsolatiPerTrattare:
                    return $"Niente tregue né scambi quando uno dei due tiene almeno {p.IsolatiMassimiTrattare} isolati.";
                case MotivoRifiuto.FinePartitaVicina: return $"Niente tregue né scambi nelle ultime {Settimane(p.SettimaneFinaliSenzaTrattative)}.";
                case MotivoRifiuto.ScambioNonValido: return "Serve un tuo isolato e uno suo.";
                case MotivoRifiuto.IsolatoDiCasa: return "L'isolato di casa non si scambia.";
                case MotivoRifiuto.ScambioLontano: return "Ognuno dei due isolati deve confinare con un altro isolato di chi lo riceve.";
                case MotivoRifiuto.GiaLasciato: return "Ha già promesso di non tornarci.";
                case MotivoRifiuto.NienteDaLasciare: return "Lì non ha uomini e la sua voce non lo nomina: non c'è niente da lasciare.";
                case MotivoRifiuto.NonHaICrediti: return "Non ha i crediti che chiedi."; // T69
                default: return RifiutoOpera(motivo, p); // parte 6
            }
        }

        private static string MotivoBreveTratta(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.InTregua: return "in tregua";
                case MotivoRifiuto.PromessoDiNonTornare: return "ha promesso: non torna";
                case MotivoRifiuto.NonInTregua: return "nessuna tregua";
                case MotivoRifiuto.GiaInTregua: return "già in tregua";
                case MotivoRifiuto.TroppiIsolatiPerTrattare: return "troppi isolati";
                case MotivoRifiuto.FinePartitaVicina: return "fine vicina";
                case MotivoRifiuto.NonSiFida: return "non si fida";
                case MotivoRifiuto.ScambioNonValido: return "scambio non valido";
                case MotivoRifiuto.IsolatoDiCasa: return "isolato di casa";
                case MotivoRifiuto.ScambioLontano: return "troppo lontani";
                case MotivoRifiuto.GiaLasciato: return "già lasciato";
                case MotivoRifiuto.NienteDaLasciare: return "niente da lasciare";
                case MotivoRifiuto.NonHaICrediti: return "non ha i crediti";
                default: return null;
            }
        }

        private static string CausaTratta(Causa causa) =>
            causa == Simulazione.Causa.Tradimento ? "una tregua rotta" : causa == Simulazione.Causa.Scambio ? "uno scambio di isolati" : null;

        /// <summary>4: i fatti del trattare in una frase.</summary>
        private static string FattoTratta(FattoSituazione f, Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            string lui = Maiuscola(IlRivale(p.Rivale));
            bool tu = f.Fazione == IdFazione.Giocatore;
            switch (f.Tipo)
            {
                case TipoFattoSituazione.TreguaFirmata:
                    return $"Tregua {(tu ? "accettata" : "proposta da lui")} fino alla settimana {f.Quanti}: nessuno agisce negli isolati dell'altro.";
                case TipoFattoSituazione.TreguaFinita:
                    return f.Quanti == 1 ? $"La tregua finisce: uno dei due tiene {p.IsolatiCheChiudonoLaTregua} isolati." : "La tregua è finita.";
                case TipoFattoSituazione.TreguaRotta:
                    return tu
                        ? $"Hai rotto la tregua: sostegno -{Numero(par.CaloSostegnoTradimento)} da chi ti segue; per {Settimane(par.SettimaneSenzaTregue)} non accetta tregue."
                        : $"{lui} ha rotto la tregua: sostegno -{Numero(par.CaloSostegnoTradimento)} da chi lo segue, +{Numero(par.SostegnoTradimentoRivale)} per te negli isolati accanto ai suoi.";
                case TipoFattoSituazione.ScambioFatto:
                    return $"Scambio fatto: l'isolato {f.Isolato} va {AlRivale(p.Rivale)}, l'isolato {f.Quanti} a te. Per {Settimane(par.SettimaneScambioProtetto)} nessuno dei due si perde.";
                case TipoFattoSituazione.IsolatoLasciato:
                    return $"{lui} lascia l'isolato {f.Isolato} per {Crediti(f.Quanti)}: non ci torna fino alla settimana {p.LasciatoFinoA(f.Isolato)}.";
                case TipoFattoSituazione.PropostaRifiutata:
                    return tu
                        ? $"{lui} ha rifiutato la tua proposta: {Minuscola(NomeProposta((TipoProposta)f.Quanti))}."
                        : $"{lui} non può pagare {Crediti(par.CreditiInPiuChiesti)} in più: niente tregua.";
                default: return null;
            }
        }

        private static string AlRivale(TipoRivale r) => r == TipoRivale.BandaDelMercato ? "alla banda" : "al rivale";

        public static string NomeProposta(TipoProposta t)
        {
            switch (t)
            {
                case TipoProposta.Tregua: return "Tregua";
                case TipoProposta.Scambio: return "Scambio di isolati";
                case TipoProposta.Lasciare: return "Lasciare un isolato";
                default: return "";
            }
        }

        /// <summary>4: che cosa fa la proposta, per la finestra Tratta.</summary>
        public static string EffettoProposta(TipoProposta t, Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            switch (t)
            {
                case TipoProposta.Tregua:
                    return $"Per {Settimane(par.SettimaneTregua)} nessuno dei due agisce negli isolati tenuti dall'altro, tranne sulle proprie attività e sui propri dipendenti. "
                           + "Gli uomini lì tornano subito liberi. Negli isolati di nessuno si continua a gareggiare. "
                           + $"Finisce prima se uno dei due arriva a {p.IsolatiCheChiudonoLaTregua} isolati.";
                case TipoProposta.Scambio:
                    return $"Un tuo isolato per uno suo, mai quello di casa; ognuno deve confinare con un altro isolato di chi lo riceve. Chi cede ritira gli uomini e perde {Numero(par.CaloScambio)} di sostegno e di paura tra chi ci abita. "
                           + $"Per {Settimane(par.SettimaneScambioProtetto)} l'isolato ricevuto non si perde: è il tempo per convincere la gente.";
                case TipoProposta.Lasciare:
                    return $"Lo paghi {Crediti(p.PrezzoLasciare)} perché ritiri gli uomini da un isolato tuo o di nessuno e non ci torni per {Settimane(par.SettimaneLasciato)}. "
                           + $"Ogni volta che lo rifai costa {Crediti(par.AumentoLasciare)} in più.";
                default: return "";
            }
        }

        /// <summary>T60: il primo clic su «Proponi» quando la previsione e' 0.</summary>
        public static string ProponiLoStesso(TipoRivale rivale) =>
            $"Rifiuterà di sicuro: {IlRivale(rivale)} non accetta questa proposta. Clicca di nuovo per proporla lo stesso.";

        /// <summary>
        /// T60, nella tregua che propone lui: se ha i 50 crediti che chiedi. Con l'informatore lo sai ("Ha 80 crediti: può
        /// pagarti."); senza, no.
        /// </summary>
        public static string SeHaICrediti(Partita p)
        {
            if (!p.HaUnInformatore) return "Non sai se li ha.";
            int ha = p.Fazione(IdFazione.Rivale).Denaro;
            return ha >= p.Parametri.CreditiInPiuChiesti ? $"Ha {Crediti(ha)}: può pagarti." : $"Ha {Crediti(ha)}: non può pagarti.";
        }

        /// <summary>4b: la risposta prevista in una riga, con le due ragioni che pesano di piu'.</summary>
        public static string Previsione(PrevisioneTrattativa prevista, Partita p, TipoProposta tipo)
        {
            string risposta = prevista.Risposta == RispostaPrevista.Accettera ? "Accetterà."
                : prevista.Risposta == RispostaPrevista.Rifiutera ? "Rifiuterà."
                : $"Incerto: accetta con probabilità {Percento(prevista.Probabilita)}.";
            var ragioni = new List<string>();
            foreach (Ragione r in prevista.Ragioni)
            {
                if (ragioni.Count == 2) break;
                ragioni.Add(RagioneTesto(r, p, tipo));
            }

            return ragioni.Count == 0 ? risposta : $"{risposta} Pesano di più: {string.Join("; ", ragioni)}.";
        }

        private static string RagioneTesto(Ragione r, Partita p, TipoProposta tipo)
        {
            bool si = r.Peso > 0;
            switch (r.Tipo)
            {
                case RagioneTrattativa.Vantaggio: return si ? "sei avanti di isolati, gli conviene fermarsi" : "è avanti lui di isolati";
                case RagioneTrattativa.Piano:
                    if (tipo == TipoProposta.Tregua) return si ? "la sua voce dice che difende un suo isolato" : "la sua voce punta a un tuo isolato";
                    if (tipo == TipoProposta.Scambio) return si ? "gli offri un isolato che la sua voce nomina" : "gli chiedi un isolato che la sua voce nomina";
                    return "la sua voce nomina quell'isolato";
                case RagioneTrattativa.Crediti:
                    return r.Peso <= -2 ? "non ha i crediti che chiedi" : si ? "i crediti che gli dai" : "i crediti che gli chiedi";
                case RagioneTrattativa.Promesse: return $"hai rotto {(p.TregueRotteDaTe == 1 ? "una tregua" : $"{p.TregueRotteDaTe} tregue")}";
                case RagioneTrattativa.Temperamento:
                    bool noto = p.TemperamentoNoto || p.HaUnInformatore;
                    if (!noto) return "il suo temperamento, che ancora non conosci";
                    return p.TemperamentoRivale == Simulazione.Temperamento.Prudente ? "è prudente"
                        : p.TemperamentoRivale == Simulazione.Temperamento.Impulsivo ? "è impulsivo" : "è calcolatore";
                case RagioneTrattativa.Uomini: return "ci ha degli uomini";
                default: return "";
            }
        }

        /// <summary>Correzione 4: che cosa continua da solo durante la tregua, una riga per effetto.</summary>
        public static List<string> EffettiCheContinuano(Partita p)
        {
            var righe = new List<string>();
            foreach (EffettoAutomatico e in p.EffettiCheContinuano())
            {
                bool tuo = e.Di == IdFazione.Giocatore;
                righe.Add(e.Tipo == TipoEffettoAutomatico.CovoFaPaura
                    ? $"{(tuo ? "il tuo covo" : "il suo covo")} nell'isolato {e.Isolato} continua a fare paura nell'isolato {e.Verso}"
                    : $"{(tuo ? "le tue attività" : "le sue attività")} nell'isolato {e.Isolato} continuano a dare lavoro: chi ci lavora conta per {(tuo ? "te" : "lui")}");
            }

            return righe;
        }

        /// <summary>4: la tregua in corso, per il pannello del rivale.</summary>
        public static string TreguaInCorso(Partita p) =>
            !p.InTregua ? null
            : $"Tregua fino alla settimana {p.TreguaFinoA} (proposta da {(p.TreguaPropostaDa == IdFazione.Giocatore ? "te" : "lui")}): restano {Settimane(p.TreguaFinoA - p.SettimanaInCorso + 1)}.";

        /// <summary>4c, con un informatore in tregua: se pensa di romperla.</summary>
        public static string IntenzioneDiTradire(Partita p) =>
            !p.HaUnInformatore || !p.InTregua ? null
            : p.TradimentoAnnunciato ? "Il tuo informatore: romperà la tregua la settimana prossima." : "Il tuo informatore: per ora rispetta la tregua.";

        /// <summary>4: l'esito dell'ultima proposta di questa settimana, o null.</summary>
        public static string UltimaRisposta(Partita p)
        {
            if (p.Trattative.Count == 0) return null;
            Trattativa t = p.Trattative[p.Trattative.Count - 1];
            if (t.Settimana != p.SettimanaInCorso || t.Chi != IdFazione.Giocatore) return null;
            return $"{NomeProposta(t.Tipo)}: {(t.Accettata ? "ha accettato" : "ha rifiutato")}.";
        }

        // ------------------------------------------------------------------ gli eventi

        private static string TitoloTratta(TipoEvento tipo) =>
            tipo == TipoEvento.TreguaDalRivale ? "Il rivale propone una tregua" : tipo == TipoEvento.TreguaRotta ? "Il rivale rompe la tregua" : null;

        private static string DescrizioneTratta(Evento e, Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            string lui = Maiuscola(IlRivale(p.Rivale));
            switch (e.Tipo)
            {
                case TipoEvento.TreguaDalRivale:
                {
                    string effetti = string.Join("; ", EffettiCheContinuano(p));
                    string continua = effetti.Length > 0 ? $" Durante la tregua continua da solo: {effetti}." : " Non c'è niente che continui da solo tra i vostri isolati.";
                    return $"{lui} propone una tregua di {Settimane(par.SettimaneTregua)}. " + EffettoProposta(TipoProposta.Tregua, p) + continua;
                }

                case TipoEvento.TreguaRotta:
                    return $"{lui} ha rotto la tregua: chi lo segue gli dà {Numero(par.CaloSostegnoTradimento)} di sostegno in meno, e negli isolati accanto ai suoi "
                           + $"la gente ti guarda meglio: +{Numero(par.SostegnoTradimentoRivale)} per te. Da adesso può tornare nei tuoi isolati, e tu nei suoi.";
                default: return null;
            }
        }

        private static string NomeSceltaTratta(SceltaEvento s)
        {
            switch (s)
            {
                case SceltaEvento.AccettareLaTregua: return "Accettare";
                case SceltaEvento.ChiedereCinquanta: return "Chiedere 50 crediti in più";
                case SceltaEvento.RifiutareLaTregua: return "Rifiutare";
                case SceltaEvento.PrenderneAtto: return "Prenderne atto";
                default: return null;
            }
        }

        private static string EffettoSceltaTratta(SceltaEvento s, Partita p)
        {
            int fino = p.SettimanaInCorso + p.Parametri.SettimaneTregua - 1;
            switch (s)
            {
                case SceltaEvento.AccettareLaTregua: return $"Tregua fino alla settimana {fino}.";
                case SceltaEvento.ChiedereCinquanta when p.Parametri.ChiedereSoloCreditiCheHa: // T69: spenta se non li ha
                    return $"Ti paga {Crediti(p.Parametri.CreditiInPiuChiesti)} e la tregua comincia, fino alla settimana {fino}.";
                case SceltaEvento.ChiedereCinquanta:
                    return $"Se può permetterselo ti paga {Crediti(p.Parametri.CreditiInPiuChiesti)} e la tregua comincia, fino alla settimana {fino}; se no, niente tregua. {SeHaICrediti(p)}";
                case SceltaEvento.RifiutareLaTregua: return "Niente tregua: si continua come prima.";
                case SceltaEvento.PrenderneAtto: return "Si riprende.";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ la guida

        /// <summary>4: le righe della guida sul trattare, con la regola accesa.</summary>
        public static List<string> GuidaTratta(ParametriSimulazione p, bool senzaScadenza = false)
        {
            var righe = new List<string>();
            if (!p.Trattare) return righe;
            righe.Add($"Trattare (pulsante «Tratta» nel pannello del rivale): mezza giornata, una proposta ogni {Settimane(p.SettimaneTraProposte)}. "
                      + $"Tregua di {Settimane(p.SettimaneTregua)}; scambio di isolati; pagarlo perché lasci un isolato ({Crediti(p.CostoLasciare)}, poi {Crediti(p.AumentoLasciare)} in più ogni volta). A tregua e scambio aggiungi 0, 50, 100 o 200 crediti, dati o chiesti.");
            righe.Add("Prima di proporre vedi se accetterà, se è incerto (con la probabilità) o se rifiuterà, con le due ragioni che pesano di più: chi è avanti, la sua voce, i crediti, le promesse rotte, il temperamento.");
            righe.Add($"Anche lui propone una tregua, al massimo ogni {Settimane(p.SettimaneTraProposteRivale)}. Tutti e due possono romperla: chi la rompe perde {Numero(p.CaloSostegnoTradimento)} di sostegno da chi lo segue. "
                      + (senzaScadenza
                          ? $"Niente tregue né scambi con almeno {p.IsolatiMassimiTrattareSenzaScadenza} isolati; la tregua finisce a {p.IsolatiFineTreguaSenzaScadenza}."
                          : $"Niente tregue né scambi con almeno {p.IsolatiMassimiTrattare} isolati o nelle ultime {Settimane(p.SettimaneFinaliSenzaTrattative)}; la tregua finisce a {p.IsolatiFineTregua}."));
            return righe;
        }
    }
}
