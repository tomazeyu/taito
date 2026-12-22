using System.Collections.Generic;
using System.Globalization;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Tutti i testi del gioco, in un solo file. Tono asciutto e realistico, frasi senza genere.
    /// I numeri si leggono da <see cref="ParametriSimulazione"/>: se cambia un valore, la frase si aggiorna;
    /// se cambia una formula, va corretta la frase (effetto previsto, variante a: workaround fino all'anteprima esatta).
    /// </summary>
    public static class Frasi
    {
        // --- Numeri ---

        public static string Numero(double x) =>
            x.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');

        public static string Percento(double quota) => Numero(quota * 100) + "%";

        public static string ConSegno(double x) => (x >= 0 ? "+" : "-") + Numero(System.Math.Abs(x));

        public static string Costo(int tempo, int denaro)
        {
            var parti = new List<string>();
            if (tempo == 1) parti.Add("1 mezza giornata");
            else if (tempo > 1) parti.Add($"{tempo} mezze giornate");
            if (denaro > 0) parti.Add($"{denaro} crediti");
            return parti.Count == 0 ? "nessun costo" : string.Join(" · ", parti);
        }

        // --- Fazioni e persone ---

        public static string NomeRivale(TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato ? "Banda del mercato" : "Attivista rivale";

        /// <summary>Con l'articolo, dentro una frase: "la banda", "l'attivista rivale".</summary>
        public static string IlRivale(TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato ? "la banda" : "l'attivista rivale";

        public static string Nome(IReadOnlyList<string> nomi, int id) =>
            nomi != null && id >= 0 && id < nomi.Count ? nomi[id] : $"Abitante {id}";

        public static string Posizione(Posizione posizione, TipoRivale rivale)
        {
            bool tu = posizione.Fazione == IdFazione.Giocatore;
            switch (posizione.Tipo)
            {
                case TipoPosizione.Segue: return tu ? "Ti segue" : $"Segue {IlRivale(rivale)}";
                case TipoPosizione.SiPiega: return tu ? "Si piega a te" : $"Si piega {(rivale == TipoRivale.BandaDelMercato ? "alla banda" : "all'attivista rivale")}";
                case TipoPosizione.Diviso: return "Non sa da che parte stare";
                default: return "Non sta con nessuno";
            }
        }

        /// <summary>La legenda dei colori delle pedine, nello stesso ordine di <see cref="Colori.Legenda"/>.</summary>
        public static readonly string[] Legenda =
        {
            "ti segue", "si piega a te", "segue il rivale", "si piega al rivale", "non sa da che parte stare", "non sta con nessuno"
        };

        /// <summary>Soglia sotto cui un tratto si dice "basso"; quella alta e' SocievolezzaAlta del nucleo.</summary>
        public const int TrattoBasso = 35;

        public static List<string> Tratti(Abitante abitante, ParametriSimulazione p)
        {
            int alto = p.SocievolezzaAlta;
            var tratti = new List<string>();
            Tratto(tratti, abitante.Socievolezza, alto, "socievole", "sta per conto suo");
            Tratto(tratti, abitante.Testardaggine, alto, "difficile da convincere", "facile da convincere");
            Tratto(tratti, abitante.Prudenza, alto, "prudente", "imprudente");
            return tratti;
        }

        private static void Tratto(List<string> tratti, int valore, int alto, string seAlto, string seBasso)
        {
            if (valore >= alto) tratti.Add(seAlto);
            else if (valore <= TrattoBasso) tratti.Add(seBasso);
        }

        // --- Azioni ---

        public static string NomeAzione(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.Parlare: return "Parlare";
                case TipoAzione.Assemblea: return "Assemblea";
                case TipoAzione.Aiutare: return "Aiutare";
                case TipoAzione.ChiedereAUnMilitante: return "Chiedere di parlare ai vicini";
                case TipoAzione.OrganizzareLaDifesa: return "Organizzare la difesa";
                case TipoAzione.Denunciare: return "Denunciare il rivale";
                case TipoAzione.Reclutare: return "Reclutare un uomo";
                case TipoAzione.Presidiare: return "Presidiare";
                case TipoAzione.Intimidire: return "Intimidire";
                case TipoAzione.ChiedereIlPizzo: return "Chiedere il pizzo";
                case TipoAzione.PunizioneEsemplare: return "Punizione esemplare";
                case TipoAzione.ComprareIlSilenzio: return "Comprare il silenzio";
                case TipoAzione.FareUnFavore: return "Fare un favore";
                default: return tipo.ToString();
            }
        }

        /// <summary>L'effetto previsto, con i numeri base di Parametri (§3.2, §3.3).</summary>
        public static string Effetto(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.Parlare:
                    return $"Sostegno fino a +{Numero(p.SostegnoParlare)}, meno se è difficile da convincere; un terzo se sta già col rivale.";
                case TipoAzione.Assemblea:
                    return $"A chi viene: sostegno +{Numero(p.SostegnoAssemblea)}, fino a +{Numero(p.SostegnoAssembleaMassimo)} se vengono in tanti. Coesione +{Numero(p.CoesioneAssemblea)}.";
                case TipoAzione.Aiutare:
                    return $"Sostegno +{Numero(p.SostegnoAiuto)}; ai suoi conoscenti +{Numero(p.SostegnoAiutoConoscenti)}.";
                case TipoAzione.ChiedereAUnMilitante:
                    return $"{p.VicinDelMilitante} suoi conoscenti: sostegno +{Numero(p.SostegnoMilitante)} ciascuno.";
                case TipoAzione.OrganizzareLaDifesa:
                    return $"A chi ti segue qui: paura del rivale -{Numero(p.CaloPauraDifesa)}. Coesione +{Numero(p.CoesioneDifesa)}; niente intimidazioni per {p.SettimaneDifesa} settimane.";
                case TipoAzione.Denunciare:
                    return $"Sospetto del rivale +{Numero(p.SospettoDenuncia)}.";
                case TipoAzione.Reclutare:
                    return "Uomini +1.";
                case TipoAzione.Presidiare:
                    return $"Ogni settimana, a chi vive qui: paura +{Numero(p.PauraPerUomo)} per uomo, meno dove c'è coesione.";
                case TipoAzione.Intimidire:
                    return $"Paura +{Numero(p.PauraIntimidazione)}; ai suoi conoscenti +{Numero(p.PauraIntimidazioneConoscenti)}.";
                case TipoAzione.ChiedereIlPizzo:
                    return $"+{p.CreditiPizzo} crediti a settimana per chi si piega a te. L'isolato è protetto.";
                case TipoAzione.PunizioneEsemplare:
                    return $"Paura +{Numero(p.PauraPunizione)} alla persona, +{Numero(p.PauraPunizioneIsolato)} a tutto l'isolato.";
                case TipoAzione.ComprareIlSilenzio:
                    return $"Sospetto -{Numero(p.CaloSospettoSilenzio)}.";
                case TipoAzione.FareUnFavore:
                    return $"Rancore -{Numero(p.CaloRancoreFavore)}; sostegno +{Numero(p.SostegnoFavore)}.";
                default:
                    return "";
            }
        }

        /// <summary>I rischi principali, con i numeri di Parametri; vuoto se non ce ne sono.</summary>
        /// <param name="rivale">Alcuni rischi vengono solo da un rivale: l'intimidazione dopo l'assemblea solo dalla banda (V53).</param>
        public static string Rischio(TipoAzione tipo, ParametriSimulazione p, TipoRivale rivale)
        {
            switch (tipo)
            {
                case TipoAzione.Assemblea:
                    return rivale == TipoRivale.BandaDelMercato
                        ? "Se la banda ha uomini qui, la settimana dopo intimidisce chi è venuto."
                        : "";
                case TipoAzione.ChiedereAUnMilitante:
                    return $"Se uno dei vicini si piega al rivale, lo riferisce: paura del rivale +{Numero(p.PauraRiferito)} su chi ha parlato.";
                case TipoAzione.OrganizzareLaDifesa:
                    return $"Scontro se il rivale ha qui più uomini dei tuoi militanti: ai militanti sostegno -{Numero(p.PenalitaDifesaRespinta)}, paura +{Numero(p.PenalitaDifesaRespinta)}.";
                case TipoAzione.Denunciare:
                    return $"{Percento(p.ProbabilitaDenunciaScoperta)} che il rivale lo scopra e punisca il testimone.";
                case TipoAzione.Reclutare:
                    return $"Stipendio {p.StipendioUomo} crediti a settimana.";
                case TipoAzione.Presidiare:
                    return $"Sospetto +{Numero(p.SospettoPresidio)} a settimana; il rancore di chi si piega sale verso {Numero(p.FondoRancorePresidio)}. Scontro se ci sono uomini del rivale.";
                case TipoAzione.Intimidire:
                    return $"Rancore +{Numero(p.RancoreIntimidazione)} (+{Numero(p.RancoreIntimidazioneConoscenti)} ai conoscenti); sospetto +{Numero(p.SospettoIntimidazione)}, di più se sei conosciuto. Se ti seguiva, perde il {Percento(p.QuotaSostegnoPersa)} del sostegno.";
                case TipoAzione.ChiedereIlPizzo:
                    return $"Il rancore di chi paga sale verso {Numero(p.FondoRancorePizzo)}, meno se l'isolato è ricco.";
                case TipoAzione.PunizioneEsemplare:
                    return $"Rancore +{Numero(p.RancorePunizione)} nell'isolato; sospetto +{Numero(p.SospettoPunizione)}. Contraccolpo se la coesione è almeno {Numero(p.SogliaContraccolpo)}: sostegno +{Numero(p.SostegnoContraccolpo)} a chi ti si oppone.";
                default:
                    return "";
            }
        }

        public static string Rifiuto(MotivoRifiuto motivo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (motivo)
            {
                case MotivoRifiuto.Nessuno: return "";
                case MotivoRifiuto.PartitaFinita: return "La partita è finita.";
                case MotivoRifiuto.EventoInAttesa: return "Prima scegli che cosa fare per l'evento.";
                case MotivoRifiuto.FuoriScena: return "Non sei più nel quartiere.";
                case MotivoRifiuto.BersaglioNonValido: return "Qui non si può.";
                case MotivoRifiuto.TempoInsufficiente: return "Non hai abbastanza tempo questa settimana.";
                case MotivoRifiuto.DenaroInsufficiente: return "Non hai abbastanza crediti.";
                case MotivoRifiuto.GiaParlatoQuestaSettimana: return "Ci hai già parlato questa settimana. Insistere adesso non aiuta.";
                case MotivoRifiuto.NessunPartecipante: return "Non verrebbe nessuno: qui ti conoscono in pochi.";
                case MotivoRifiuto.NonEUnMilitante: return $"Serve qualcuno che ti segue con sostegno almeno {Numero(p.SogliaMilitante)}.";
                case MotivoRifiuto.NessunoACuiParlare: return "I suoi conoscenti ti seguono già tutti.";
                case MotivoRifiuto.TestimoneNonValido: return $"Serve un testimone che ti segue e ha paura del rivale sotto {Numero(p.SogliaPauraTestimone)}.";
                case MotivoRifiuto.GiaDenunciatoDiRecente:
                    int prossima = partita.Fazione(IdFazione.Giocatore).UltimaDenuncia + p.SettimaneTraDenunce;
                    return $"Una denuncia ogni {p.SettimaneTraDenunce} settimane: la prossima dalla settimana {prossima}.";
                case MotivoRifiuto.UominiInsufficienti: return $"Non hai abbastanza uomini qui (ne servono {p.UominiPunizione} per punire).";
                case MotivoRifiuto.NessunUomoNellIsolato: return "Non hai uomini in questo isolato.";
                case MotivoRifiuto.IsolatoDifeso: return "Qui la gente si è organizzata: per ora non si intimidisce.";
                case MotivoRifiuto.IsolatoChiusoDopoRivolta: return "Dopo la rivolta l'isolato è chiuso ai tuoi uomini.";
                case MotivoRifiuto.RitiratoDopoUnoScontro: return "Dopo lo scontro i tuoi uomini non tornano qui questa settimana.";
                case MotivoRifiuto.PresidiSospesi: return "I tuoi uomini devono restare nascosti, per ora.";
                case MotivoRifiuto.IsolatoNonTuo: return "Il pizzo si chiede solo dove comandi tu.";
                case MotivoRifiuto.PizzoGiaAttivo: return "Qui il pizzo lo pagano già.";
                case MotivoRifiuto.EventoGiaQuestaSettimana: return "Questa settimana c'è già stato un evento.";
                case MotivoRifiuto.NessunEvento: return "Non c'è nessun evento.";
                case MotivoRifiuto.SceltaNonDisponibile: return "Questa scelta adesso non si può fare.";
                default: return motivo.ToString();
            }
        }

        // --- Perché è cambiata ---

        public static string Grandezza(Grandezza grandezza, IdFazione fazione, TipoRivale rivale)
        {
            bool tu = fazione == IdFazione.Giocatore;
            string chi = tu ? "te" : (rivale == TipoRivale.BandaDelMercato ? "la banda" : "l'attivista rivale");
            switch (grandezza)
            {
                case Simulazione.Grandezza.Sostegno: return tu ? "sostegno a te" : $"sostegno a {chi}";
                case Simulazione.Grandezza.Paura: return tu ? "paura di te" : (rivale == TipoRivale.BandaDelMercato ? "paura della banda" : "paura dell'attivista rivale");
                default: return tu ? "rancore verso di te" : $"rancore verso {chi}";
            }
        }

        public static string Causa(Causa causa)
        {
            switch (causa)
            {
                case Simulazione.Causa.Contagio: return "ne parlano i conoscenti";
                case Simulazione.Causa.NessunConoscenteCheSegue: return "nessun conoscente ne parla";
                case Simulazione.Causa.IdeeInConcorrenza: return "idee in concorrenza";
                case Simulazione.Causa.NessunUomoNellIsolato: return "nessun uomo in giro";
                case Simulazione.Causa.Presidio: return "uomini nell'isolato";
                case Simulazione.Causa.Pizzo: return "il pizzo";
                case Simulazione.Causa.RancoreCheSiSmorza: return "il tempo passa";
                case Simulazione.Causa.Rivolta: return "la rivolta";
                case Simulazione.Causa.Parlare: return "una conversazione";
                case Simulazione.Causa.Assemblea: return "un'assemblea";
                case Simulazione.Causa.Aiutare: return "un aiuto";
                case Simulazione.Causa.ChiedereAUnMilitante: return "le parole di un vicino";
                case Simulazione.Causa.OrganizzareLaDifesa: return "la difesa dell'isolato";
                case Simulazione.Causa.Intimidire: return "un'intimidazione";
                case Simulazione.Causa.PunizioneEsemplare: return "una punizione esemplare";
                case Simulazione.Causa.FareUnFavore: return "un favore";
                case Simulazione.Causa.CostoDelControllo: return "il peso del controllo";
                case Simulazione.Causa.Contraccolpo: return "il contraccolpo";
                case Simulazione.Causa.Scontro: return "uno scontro";
                case Simulazione.Causa.PizzoAlNegoziante: return "il pizzo al negozio";
                case Simulazione.Causa.ChiudeLaFabbrica: return "la fabbrica chiusa";
                case Simulazione.Causa.Screditare: return "voci messe in giro";
                default: return causa.ToString();
            }
        }

        // --- Quartiere, rivale, tempo ---

        public static string Voce(Voce voce, TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato
                ? $"Al mercato si dice che la banda punti all'isolato {voce.Isolato}."
                : $"L'attivista rivale sta preparando un'assemblea nell'isolato {voce.Isolato}.";

        public static string MotivoPausa(MotivoPausa motivo)
        {
            switch (motivo)
            {
                case Gioco.MotivoPausa.Giocatore: return "In pausa";
                case Gioco.MotivoPausa.Evento: return "In pausa: c'è da scegliere";
                case Gioco.MotivoPausa.CinqueIsolati: return "In pausa: 5 isolati";
                case Gioco.MotivoPausa.FinePartita: return "Partita finita";
                default: return "";
            }
        }

        // --- Eventi (in 5a solo nomi; le frasi complete arrivano con 5b) ---

        public static string TitoloEvento(TipoEvento tipo)
        {
            switch (tipo)
            {
                case TipoEvento.PizzoAlNegoziante: return "Il pizzo al negozio";
                case TipoEvento.Retata: return "Retata";
                case TipoEvento.ChiudeLaFabbrica: return "Chiude la fabbrica";
                case TipoEvento.AssembleaDelRivale: return "L'assemblea del rivale";
                default: return tipo.ToString();
            }
        }

        public static string Scelta(SceltaEvento scelta)
        {
            switch (scelta)
            {
                case SceltaEvento.OrganizzareIVicini: return "Organizzare i vicini";
                case SceltaEvento.PagareTu: return "Pagare tu";
                case SceltaEvento.LasciarCorrere: return "Lasciar correre";
                case SceltaEvento.FarSparireGliUomini: return "Far sparire gli uomini";
                case SceltaEvento.ComprareIlSilenzio: return "Comprare il silenzio";
                case SceltaEvento.Rischiare: return "Rischiare";
                case SceltaEvento.AiutareLeFamiglie: return "Aiutare le famiglie";
                case SceltaEvento.OffrireLavoro: return "Offrire lavoro";
                case SceltaEvento.NonFareNiente: return "Non fare niente";
                case SceltaEvento.AndareERibattere: return "Andare e ribattere";
                case SceltaEvento.Screditarlo: return "Screditarlo";
                case SceltaEvento.LasciarFare: return "Lasciar fare";
                default: return scelta.ToString();
            }
        }

        // --- Fine partita (le frasi definitive arrivano con 5b) ---

        public static bool Vinta(EsitoPartita esito) =>
            esito == EsitoPartita.VittoriaPerControllo || esito == EsitoPartita.VittoriaAllaFine;

        public static string Esito(Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (partita.Esito)
            {
                case EsitoPartita.VittoriaPerControllo:
                    return $"Il quartiere è tuo: {p.IsolatiPerVittoria} isolati per {p.SettimanePerVittoria} settimane di fila.";
                case EsitoPartita.VittoriaAllaFine: return "Il tempo è finito e sei in testa.";
                case EsitoPartita.BattutoDalRivale: return "Il rivale ha preso il quartiere.";
                case EsitoPartita.Arrestato: return "Ti hanno arrestato.";
                case EsitoPartita.RovesciatoDaUnaRivolta: return "Una rivolta ti ha cacciato dal quartiere.";
                case EsitoPartita.Abbandonato: return "Nessuno sta più con te.";
                case EsitoPartita.SconfittaAllaFine: return "Il tempo è finito e non sei in testa.";
                default: return "";
            }
        }

        public const string LegendaBlocchi = "Il blocco prende il colore di chi lo tiene: più scuro se lo tiene con la paura.";
        public const string RivaleFuoriScena = "Ha lasciato il quartiere.";
        public const string NessunaVoce = "Per ora nessuna voce.";
        public const string NienteDiNuovo = "Niente di nuovo nelle ultime settimane.";
        public const string NessunUomoDaPortare = "Non hai uomini da portare qui: prima recluta.";
        public const string SceltaDaFare = "Il tempo è fermo finché non scegli. Intanto puoi guardare abitanti e isolati.";

        /// <summary>Che cosa fare quando non c'e' niente di selezionato: per chi gioca la prima volta.</summary>
        public const string Istruzioni =
            "Clicca un abitante o un isolato sulla mappa: vedi chi è e che cosa puoi fare.\n\n" +
            "Spazio: pausa · 1 2 3: velocità\nQ E: ruota · rotella o + -: zoom\nTasto destro o WASD: sposta · Home: vista iniziale\nEsc: togli la selezione";
    }
}
