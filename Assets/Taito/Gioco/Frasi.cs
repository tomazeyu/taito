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

        /// <summary>Il nome sui pulsanti della barra delle azioni (T19), come nella bozza.</summary>
        public static string NomeBreve(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.ChiedereAUnMilitante: return "Passaparola";
                case TipoAzione.OrganizzareLaDifesa: return "Difesa";
                case TipoAzione.Denunciare: return "Denunciare";
                case TipoAzione.Reclutare: return "Reclutare";
                case TipoAzione.ChiedereIlPizzo: return "Pizzo";
                case TipoAzione.PunizioneEsemplare: return "Punizione";
                case TipoAzione.ComprareIlSilenzio: return "Silenzio";
                case TipoAzione.FareUnFavore: return "Favore";
                default: return NomeAzione(tipo);
            }
        }

        /// <summary>La riga in alto sulla mappa con un'azione in mano.</summary>
        public static string ComeUsare(TipoAzione tipo)
        {
            if (tipo == TipoAzione.Presidiare)
                return "Presidiare: clicca un isolato con il bordo giallo per mandare 1 uomo libero. Esc per smettere";
            return ElencoAzioni.SuIsolatoDa(tipo)
                ? $"{NomeBreve(tipo)}: clicca un isolato con il bordo giallo. Esc per smettere"
                : $"{NomeBreve(tipo)}: clicca le persone con il bordo giallo. Esc per smettere";
        }

        /// <summary>La riga in alto quando l'azione in mano aspetta: manca tempo, crediti o uomini liberi.</summary>
        public static string InAttesa(TipoAzione tipo, MotivoRifiuto motivo)
        {
            string perche;
            switch (motivo)
            {
                case MotivoRifiuto.TempoInsufficiente: perche = "Tempo finito: riprendi la prossima settimana"; break;
                case MotivoRifiuto.DenaroInsufficiente: perche = "Crediti finiti: riprendi quando ne avrai abbastanza"; break;
                default: perche = "Nessun uomo libero: recluta per continuare"; break;
            }

            return $"{NomeBreve(tipo)} in attesa · {perche}. Esc per smettere";
        }

        /// <summary>Il motivo del rifiuto per un'azione: per il presidio "uomini insufficienti" vuol dire uomini liberi.</summary>
        public static string RifiutoAzione(TipoAzione tipo, MotivoRifiuto motivo, Partita partita) =>
            tipo == TipoAzione.Presidiare && motivo == MotivoRifiuto.UominiInsufficienti
                ? "Nessun uomo libero: prima recluta."
                : Rifiuto(motivo, partita);

        /// <summary>"Sostegno 50 (ti segue a 60)": la grandezza piu' vicina alla sua soglia, nel riquadro della mappa.</summary>
        public static string Soglia(SogliaVicina s, TipoRivale rivale)
        {
            bool tu = s.Fazione == IdFazione.Giocatore;
            bool banda = rivale == TipoRivale.BandaDelMercato;
            bool sostegno = s.Grandezza == Simulazione.Grandezza.Sostegno;
            string nome = sostegno
                ? (tu ? "Sostegno" : banda ? "Sostegno alla banda" : "Sostegno all'attivista rivale")
                : (tu ? "Paura di te" : banda ? "Paura della banda" : "Paura dell'attivista rivale");
            string diventa = sostegno
                ? (tu ? "ti segue" : $"segue {IlRivale(rivale)}")
                : (tu ? "si piega a te" : banda ? "si piega alla banda" : "si piega all'attivista rivale");
            string valore = Numero(System.Math.Round(s.Valore));
            return s.Valore < s.Soglia
                ? $"{nome} {valore} ({diventa} a {Numero(s.Soglia)})"
                : $"{nome} {valore} (sopra {Numero(s.Soglia)}: {diventa})";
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
                case Gioco.MotivoPausa.FineSettimana: return "In pausa: fine settimana";
                default: return "";
            }
        }

        // --- Eventi (§6) ---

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

        /// <summary>Che cosa succede, in due frasi: chi, dove e perche' tocca a te scegliere.</summary>
        public static string DescrizioneEvento(Evento evento, Partita partita, IReadOnlyList<string> nomi)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (evento.Tipo)
            {
                case TipoEvento.PizzoAlNegoziante:
                {
                    string chi = evento.Abitante.HasValue ? Nome(nomi, evento.Abitante.Value) : "un negoziante";
                    return $"La banda chiede il pizzo a {chi}, che ha un negozio nell'isolato {evento.Isolati[0]}. "
                           + "Nel palazzo aspettano di vedere chi si muove.";
                }
                case TipoEvento.Retata:
                    return "La polizia ha cominciato a fare domande sui tuoi uomini. "
                           + $"Il sospetto è a {Numero(System.Math.Round(partita.Fazione(IdFazione.Giocatore).Sospetto))}.";
                case TipoEvento.ChiudeLaFabbrica:
                    return $"Chiude la fabbrica: negli isolati {evento.Isolati[0]} e {evento.Isolati[1]} la ricchezza scende di "
                           + $"{Numero(p.CaloRicchezzaFabbrica)}. Le famiglie aspettano di vedere chi le aiuta.";
                case TipoEvento.AssembleaDelRivale:
                    return $"L'attivista rivale ha convocato un'assemblea nell'isolato {evento.Isolati[0]}, che tieni tu. "
                           + "Ci andranno in molti.";
                default:
                    return "";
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

        /// <summary>Una probabilita' a parole: "una volta su due", "3 volte su 10", "25% delle volte".</summary>
        public static string Probabilita(double quota)
        {
            if (System.Math.Abs(quota - 0.5) < 1e-9) return "una volta su due";
            double decimi = quota * 10;
            if (System.Math.Abs(decimi - System.Math.Round(decimi)) < 1e-9) return $"{Numero(decimi)} volte su 10";
            return $"{Percento(quota)} delle volte";
        }

        /// <summary>"Non sta con nessuno" dentro una frase: "Jole non sta con nessuno".</summary>
        public static string Minuscola(string testo) =>
            string.IsNullOrEmpty(testo) ? testo : char.ToLowerInvariant(testo[0]) + testo.Substring(1);

        private static string Maiuscola(string testo) =>
            testo.Length == 0 ? testo : char.ToUpperInvariant(testo[0]) + testo.Substring(1);

        /// <summary>L'effetto della scelta, con i numeri dei Parametri (variante a, come per le azioni).</summary>
        public static string EffettoScelta(SceltaEvento scelta, ParametriSimulazione p)
        {
            switch (scelta)
            {
                case SceltaEvento.OrganizzareIVicini: return Effetto(TipoAzione.OrganizzareLaDifesa, p);
                case SceltaEvento.PagareTu:
                    return $"Sostegno +{Numero(p.SostegnoNegoziante)} dal negozio, +{Numero(p.SostegnoNegozianteConoscenti)} dai suoi conoscenti.";
                case SceltaEvento.LasciarCorrere: return $"Nell'isolato la paura della banda sale di {Numero(p.PauraLasciarCorrere)} per tutti.";
                case SceltaEvento.FarSparireGliUomini:
                    return $"Tutti i tuoi uomini tornano liberi; per {p.SettimaneSenzaPresidi} settimane niente presidi.";
                case SceltaEvento.ComprareIlSilenzio: return $"Sospetto -{Numero(p.CaloSospettoSilenzio)}.";
                case SceltaEvento.Rischiare:
                    return $"{Maiuscola(Probabilita(p.ProbabilitaRischioRiuscito))} va bene: sospetto -{Numero(p.CaloSospettoRischio)}.";
                case SceltaEvento.AiutareLeFamiglie: return $"Sostegno +{Numero(p.SostegnoFamiglie)} a tutti gli abitanti dei due isolati.";
                case SceltaEvento.OffrireLavoro: return $"Uomini +{p.UominiLavoro}.";
                case SceltaEvento.NonFareNiente: return $"Sostegno a te -{Numero(p.CaloSostegnoFabbrica)} nei due isolati.";
                case SceltaEvento.AndareERibattere:
                    return System.Math.Abs(p.QuotaRibattere - 0.5) < 1e-9
                        ? "L'assemblea del rivale conta la metà."
                        : $"L'assemblea del rivale conta il {Percento(p.QuotaRibattere)}.";
                case SceltaEvento.Screditarlo:
                    return $"Sostegno al rivale -{Numero(p.CaloSostegnoScreditare)} per tutti nell'isolato; l'assemblea conta per intero.";
                case SceltaEvento.LasciarFare: return "L'assemblea del rivale conta per intero.";
                default: return "";
            }
        }

        /// <summary>I rischi della scelta; vuoto se non ce ne sono.</summary>
        public static string RischioScelta(SceltaEvento scelta, ParametriSimulazione p, TipoRivale rivale)
        {
            switch (scelta)
            {
                case SceltaEvento.OrganizzareIVicini: return Rischio(TipoAzione.OrganizzareLaDifesa, p, rivale);
                case SceltaEvento.Rischiare:
                    return $"Altrimenti perdi un uomo e il sospetto sale di {Numero(p.AumentoSospettoRischio)}.";
                case SceltaEvento.OffrireLavoro: return $"Stipendio {p.StipendioUomo} crediti a settimana per uomo.";
                case SceltaEvento.NonFareNiente:
                    return rivale == TipoRivale.BandaDelMercato
                        ? $"Per {p.SettimaneFabbrica} settimane lì la paura della banda pesa {Numero(p.MoltiplicatorePauraFabbrica)} volte."
                        : "";
                case SceltaEvento.Screditarlo:
                    return $"{Maiuscola(Probabilita(p.ProbabilitaScreditoScoperto))} ti scoprono: sostegno a te -{Numero(p.CaloSostegnoScoperto)} nell'isolato.";
                default: return "";
            }
        }

        /// <summary>Perche' una scelta e' spenta: quasi sempre manca tempo o denaro.</summary>
        public static string RifiutoScelta(VoceScelta voce, Fazione tu)
        {
            if (voce.Tempo > tu.Tempo) return $"Servono {Costo(voce.Tempo, 0)}: te ne restano {tu.Tempo}.";
            if (voce.Denaro > tu.Denaro) return $"Servono {voce.Denaro} crediti: ne hai {tu.Denaro}.";
            return "Adesso non si può fare.";
        }

        // --- Reazioni sopra la pedina o il blocco ---

        /// <summary>Una frase breve per la variazione piu' grande su una persona.</summary>
        public static string ReazioneDiUnaPersona(Grandezza grandezza, double quantita)
        {
            bool sale = quantita > 0;
            switch (grandezza)
            {
                case Simulazione.Grandezza.Sostegno: return sale ? "Annuisce." : "Scuote la testa.";
                case Simulazione.Grandezza.Paura: return sale ? "Abbassa lo sguardo." : "Alza la testa.";
                default: return sale ? "Stringe i denti." : "Si calma.";
            }
        }

        /// <summary>Il numero della reazione: "Paura +25"; verso il rivale "Sostegno alla banda -10".</summary>
        public static string NumeroReazione(Grandezza grandezza, IdFazione fazione, double quantita, TipoRivale rivale)
        {
            string quanto = ConSegno(System.Math.Round(quantita));
            if (fazione == IdFazione.Giocatore)
            {
                string nome = grandezza == Simulazione.Grandezza.Sostegno ? "Sostegno" : grandezza == Simulazione.Grandezza.Paura ? "Paura" : "Rancore";
                return $"{nome} {quanto}";
            }

            bool banda = rivale == TipoRivale.BandaDelMercato;
            switch (grandezza)
            {
                case Simulazione.Grandezza.Sostegno: return $"Sostegno {(banda ? "alla banda" : "all'attivista")} {quanto}";
                case Simulazione.Grandezza.Paura: return $"Paura {(banda ? "della banda" : "dell'attivista")} {quanto}";
                default: return $"Rancore verso {(banda ? "la banda" : "l'attivista")} {quanto}";
            }
        }

        // --- Fine partita (§5.1) ---

        public static bool Vinta(EsitoPartita esito) =>
            esito == EsitoPartita.VittoriaPerControllo || esito == EsitoPartita.VittoriaAllaFine;

        /// <summary>Quota di chi sta con te che serve per dire "portavoce" (ti segue) o "padrone" (si piega): 2/3 (T17).</summary>
        public const double QuotaStile = 2.0 / 3.0;

        public enum Stile { Portavoce, Padrone, Misto }

        /// <summary>Come stanno con te: almeno 2/3 ti seguono (portavoce), almeno 2/3 si piegano (padrone), altrimenti misto.</summary>
        public static Stile StileDi(int seguaci, int piegati)
        {
            int con = seguaci + piegati;
            if (con > 0 && seguaci >= QuotaStile * con) return Stile.Portavoce;
            if (con > 0 && piegati >= QuotaStile * con) return Stile.Padrone;
            return Stile.Misto;
        }

        public static (int Seguaci, int Piegati) ConTe(Partita partita)
        {
            int seguaci = 0, piegati = 0;
            foreach (Abitante a in partita.Quartiere.Abitanti)
            {
                Posizione pos = partita.PosizioneDi(a);
                if (pos.Segue(IdFazione.Giocatore)) seguaci++;
                else if (pos.SiPiega(IdFazione.Giocatore)) piegati++;
            }

            return (seguaci, piegati);
        }

        /// <summary>Com'e' finita: per la vittoria dice anche come hai vinto (portavoce o padrone).</summary>
        public static string Esito(Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (partita.Esito)
            {
                case EsitoPartita.VittoriaPerControllo:
                case EsitoPartita.VittoriaAllaFine:
                {
                    (int seguaci, int piegati) = ConTe(partita);
                    switch (StileDi(seguaci, piegati))
                    {
                        case Stile.Portavoce: return "L'assemblea del quartiere ti ha scelto come portavoce. Nessuno ha dovuto minacciare nessuno.";
                        case Stile.Padrone: return "Il quartiere è tuo. Pagano, abbassano gli occhi e non fanno domande.";
                        default: return "Il quartiere è tuo. Qualcuno ti segue, qualcuno ha solo paura di te.";
                    }
                }
                case EsitoPartita.BattutoDalRivale:
                    return partita.Rivale == TipoRivale.BandaDelMercato
                        ? "Adesso il quartiere lo comanda la banda del mercato. Anche chi ti seguiva ha cominciato a pagare."
                        : "Il quartiere ha scelto l'attivista rivale. Alle assemblee il tuo nome non lo fa più nessuno.";
                case EsitoPartita.Arrestato: return "Ti hanno arrestato davanti al bar. Il quartiere ha guardato, poi è tornato al lavoro.";
                case EsitoPartita.RovesciatoDaUnaRivolta: return "Il tuo isolato si è ribellato e ti ha cacciato. Troppa paura, troppo rancore.";
                case EsitoPartita.Abbandonato: return "Nessuno sta più con te. Il quartiere va avanti come se non ci fossi mai stato.";
                case EsitoPartita.SconfittaAllaFine: return "Il tempo è finito e non sei in testa. Il quartiere resta diviso.";
                default: return "";
            }
        }

        /// <summary>Il motivo tecnico della fine, in una riga: come si e' arrivati all'esito.</summary>
        public static string ComeEFinita(Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (partita.Esito)
            {
                case EsitoPartita.VittoriaPerControllo: return $"Hai tenuto {p.IsolatiPerVittoria} isolati per {p.SettimanePerVittoria} settimane di fila.";
                case EsitoPartita.VittoriaAllaFine: return $"Il tempo è finito: hai almeno {p.IsolatiMinimiAllaFine} isolati e più del rivale.";
                case EsitoPartita.BattutoDalRivale: return $"Il rivale ha tenuto {p.IsolatiPerVittoria} isolati per {p.SettimanePerVittoria} settimane di fila.";
                case EsitoPartita.Arrestato: return $"Il sospetto è arrivato a {Numero(p.SospettoArresto)}.";
                case EsitoPartita.RovesciatoDaUnaRivolta: return "Una rivolta nel tuo isolato di partenza.";
                case EsitoPartita.Abbandonato: return $"Per {p.SettimanePerAbbandono} settimane nessuno ti ha seguito né si è piegato a te.";
                case EsitoPartita.SconfittaAllaFine: return $"Il tempo è finito: per vincere servivano almeno {p.IsolatiMinimiAllaFine} isolati e più del rivale.";
                default: return "";
            }
        }

        public static string Bilancio(Partita partita)
        {
            (int seguaci, int piegati) = ConTe(partita);
            return $"Ti seguono {seguaci}, si piegano a te {piegati} · isolati: tu {partita.IsolatiTenuti(IdFazione.Giocatore)}, "
                   + $"rivale {partita.IsolatiTenuti(IdFazione.Rivale)}";
        }

        public const string LegendaBlocchi = "Il blocco prende il colore di chi lo tiene: più scuro se lo tiene con la paura.";
        public const string RivaleFuoriScena = "Ha lasciato il quartiere.";
        public const string NessunaVoce = "Per ora nessuna voce.";
        public const string NienteDiNuovo = "Niente di nuovo nelle ultime settimane.";
        public const string NessunUomoDaPortare = "Non hai uomini da portare qui: prima recluta.";
        public const string SceltaDaFare = "Il tempo è fermo finché non scegli. Intanto puoi guardare abitanti e isolati.";

        /// <summary>Che cosa fare quando non c'e' niente di selezionato: per chi gioca la prima volta.</summary>
        public const string Istruzioni =
            "Scegli un'azione in basso (o con il suo tasto), poi clicca le persone o gli isolati con il bordo giallo. " +
            "L'azione resta in mano finché non premi Esc o il tasto destro.\n" +
            "Clicca una persona o un isolato per vedere chi è e che cosa puoi fare subito.\n\n" +
            "Spazio: pausa · 1 2 3: velocità\nQ E: ruota · rotella o + -: zoom\nTasto destro o WASD: sposta · Home: vista iniziale\n" +
            "Esc: posa l'azione, poi togli la selezione";

        public const string ComeSiGioca = "Come si gioca";
        public const string ColoriDellePedine = "Colori delle pedine";
        public const string FaiSubito = "Fai subito";
        public const string NonOra = "Non ora";
        public const string PausaSettimanale = "Pausa ogni settimana";
    }
}
