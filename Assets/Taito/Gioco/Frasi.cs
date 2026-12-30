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
    public static partial class Frasi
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
            rivale == TipoRivale.BandaDelMercato ? "Banda del mercato" : rivale == TipoRivale.Imprenditore ? "Imprenditore rivale" : "Attivista rivale";

        /// <summary>Nel grafico di fine partita: "banda", "rivale", "imprenditore".</summary>
        public static string NomeBreveRivale(TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato ? "banda" : rivale == TipoRivale.Imprenditore ? "imprenditore" : "rivale";

        /// <summary>Con l'articolo, dentro una frase: "la banda", "l'attivista rivale", "l'imprenditore".</summary>
        public static string IlRivale(TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato ? "la banda" : rivale == TipoRivale.Imprenditore ? "l'imprenditore" : "l'attivista rivale";

        /// <summary>Rivale vivo 5: "alla banda", "all'attivista rivale", "all'imprenditore".</summary>
        public static string AllRivale(TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato ? "alla banda" : rivale == TipoRivale.Imprenditore ? "all'imprenditore" : "all'attivista rivale";

        /// <summary>Rivale vivo 5: "della banda", "dell'attivista rivale", "dell'imprenditore".</summary>
        public static string DelRivale(TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato ? "della banda" : rivale == TipoRivale.Imprenditore ? "dell'imprenditore" : "dell'attivista rivale";

        /// <summary>Rivale vivo 5: "dalla banda", "dall'attivista rivale", "dall'imprenditore".</summary>
        public static string DalRivale(TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato ? "dalla banda" : rivale == TipoRivale.Imprenditore ? "dall'imprenditore" : "dall'attivista rivale";

        public static string Nome(IReadOnlyList<string> nomi, int id) =>
            nomi != null && id >= 0 && id < nomi.Count ? nomi[id] : $"Abitante {id}";

        public static string Posizione(Posizione posizione, TipoRivale rivale)
        {
            bool tu = posizione.Fazione == IdFazione.Giocatore;
            switch (posizione.Tipo)
            {
                case TipoPosizione.Segue: return tu ? "Ti segue" : $"Segue {IlRivale(rivale)}";
                case TipoPosizione.SiPiega: return tu ? "Si piega a te" : $"Si piega {AllRivale(rivale)}";
                case TipoPosizione.Diviso: return "Non sa da che parte stare";
                default: return "Non sta con nessuno";
            }
        }

        /// <summary>La legenda delle persone (T22), nello stesso ordine di <see cref="AspettoPersona.Legenda"/>.</summary>
        public static readonly string[] Legenda =
        {
            "ti segue", "si piega a te: curvo", "segue il rivale", "si piega al rivale: curvo",
            "segue una parte e teme l'altra: bordo di chi teme", "segue o teme tutte e due: metà e metà", "non sta con nessuno"
        };

        public const string LegendaStaccionata = "staccionata: isolato difeso";

        // --- Mappa viva (T23): archi, sede, fumetti ---

        public const string LegendaSede = "bandierina: la sede, da cui partono le azioni";
        public const string LegendaArcoPieno = "nastro pieno: convince, nel colore di chi agisce";
        public const string LegendaArcoTratteggiato = "nastro a schegge: spaventa";
        public const string LegendaPerle = "filo di perle: convince, nel colore di chi agisce";
        public const string LegendaRombi = "filo di rombi: spaventa";
        public const string Animazioni = "Animazioni";

        /// <summary>
        /// Le frasi dei fumetti, senza genere e asciutte: chi convince, chi e' convinto, chi passa la paura ai vicini
        /// (chi e' stato intimidito o punito; dalla sede non parla nessuno), chi ha paura.
        /// </summary>
        public static readonly string[] FumettoConvinceParla = { "Hai sentito?", "Pensaci.", "Ne parliamo?", "Siamo in tanti." };
        public static readonly string[] FumettoConvinceAscolta = { "Ci penso.", "Può darsi.", "Ha senso.", "Vedremo." };
        public static readonly string[] FumettoSpaventaParla = { "Occhio.", "Meglio tacere.", "Non immischiarti.", "Hai visto?" };
        public static readonly string[] FumettoSpaventaAscolta = { "Non voglio guai.", "Va bene, va bene.", "Lasciami stare.", "Ho capito." };

        /// <summary>Una frase per il fumetto: <paramref name="caso"/> e' un generatore solo estetico, mai quello della partita.</summary>
        public static string Fumetto(bool spaventa, bool parla, System.Random caso)
        {
            string[] frasi = spaventa ? parla ? FumettoSpaventaParla : FumettoSpaventaAscolta
                : parla ? FumettoConvinceParla : FumettoConvinceAscolta;
            return frasi[caso.Next(frasi.Length)];
        }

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
                case TipoAzione.TogliereIlPizzo: return "Togliere il pizzo"; // T72
                case TipoAzione.PunizioneEsemplare: return "Punizione esemplare";
                case TipoAzione.ComprareIlSilenzio: return "Comprare il silenzio";
                case TipoAzione.FareUnFavore: return "Fare un favore";
                case TipoAzione.Congedare: return "Congedare un uomo";
                case TipoAzione.ParcoConIVicini: return "Parco con i vicini";
                case TipoAzione.ParcoAPagamento: return "Parco a pagamento";
                default: return NomeCostruire(tipo) ?? tipo.ToString();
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
                case TipoAzione.TogliereIlPizzo: return "Togli il pizzo";
                case TipoAzione.PunizioneEsemplare: return "Punizione";
                case TipoAzione.ComprareIlSilenzio: return "Silenzio";
                case TipoAzione.FareUnFavore: return "Favore";
                case TipoAzione.Congedare: return "Congeda";
                case TipoAzione.ParcoConIVicini: return "Coi vicini"; // T35: nel gruppo Parco della barra
                case TipoAzione.ParcoAPagamento: return "A pagamento";
                default: return NomeBreveFermento(tipo) ?? NomeAzione(tipo);
            }
        }

        /// <summary>
        /// Il nome di un'azione nella guida: prima quello della barra, poi il tasto e, se e' diverso, il nome lungo
        /// ("Passaparola  (V) · Chiedere di parlare ai vicini").
        /// </summary>
        public static string NomeNellaGuida(TipoAzione tipo, string tasto)
        {
            string breve = NomeBreve(tipo), lungo = NomeAzione(tipo);
            // T35: i parchi non hanno tasto.
            if (tasto == null) return breve == lungo ? breve : $"{breve} · {lungo}";
            return breve == lungo ? $"{breve}  ({tasto})" : $"{breve}  ({tasto}) · {lungo}";
        }

        /// <summary>La riga in alto sulla mappa con un'azione in mano.</summary>
        public static string ComeUsare(TipoAzione tipo, bool primaScelta = false)
        {
            if (tipo == TipoAzione.FarIncontrare && primaScelta)
                return "Incontro: ora clicca la seconda persona con il bordo giallo. Esc o di nuovo la prima per cambiarla";
            if (tipo == TipoAzione.Presidiare)
                return "Presidiare: clicca un isolato con il bordo giallo per mandare 1 uomo libero. Esc per smettere";
            if (tipo == TipoAzione.FarIncontrare)
                return "Incontro: clicca la prima persona con il bordo giallo, poi la seconda. Esc per smettere";
            return ElencoAzioni.SuIsolatoDa(tipo)
                ? $"{NomeBreve(tipo)}: clicca un isolato con il bordo giallo. Esc per smettere"
                : $"{NomeBreve(tipo)}: clicca le persone con il bordo giallo. Esc per smettere";
        }

        /// <summary>La riga in alto quando l'azione in mano aspetta: manca tempo, crediti o uomini liberi.</summary>
        public static string InAttesa(TipoAzione tipo, MotivoRifiuto motivo, Partita partita)
        {
            string perche;
            switch (motivo)
            {
                case MotivoRifiuto.TempoInsufficiente: perche = "Tempo finito: riprendi la prossima settimana"; break;
                case MotivoRifiuto.DenaroInsufficiente: perche = CreditiInAttesa(tipo, partita); break;
                default: perche = "Nessun uomo libero: recluta per continuare"; break;
            }

            return $"{NomeBreve(tipo)} in attesa · {perche}. Esc per smettere";
        }

        /// <summary>T28: con saldo zero o negativo "riprendi quando ne avrai abbastanza" era falso.</summary>
        private static string CreditiInAttesa(TipoAzione tipo, Partita partita)
        {
            PrevisioneCrediti prev = partita.PrevisioneCrediti(IdFazione.Giocatore);
            int mancano = System.Math.Max(1, partita.CostoDi(tipo).Denaro - prev.DenaroOra);
            if (prev.Saldo <= 0)
                return $"Mancano {Crediti(mancano)} e il saldo è {Segno(prev.Saldo)} a settimana: aspettando non arriveranno";
            int settimane = (mancano + prev.Saldo - 1) / prev.Saldo;
            return $"Mancano {Crediti(mancano)}: con il saldo di adesso riprende {TraSettimane(settimane)}";
        }

        /// <summary>
        /// Perche' un'azione e' spenta e, se c'e', il passo per sbloccarla (T28). Per il presidio "uomini insufficienti"
        /// vuol dire uomini liberi; per i crediti quanti ne mancano e quando arriveranno.
        /// </summary>
        public static string RifiutoAzione(TipoAzione tipo, MotivoRifiuto motivo, Partita partita)
        {
            if (motivo == MotivoRifiuto.DenaroInsufficiente) return CreditiMancanti(partita, partita.CostoDi(tipo).Denaro);
            string perche = tipo == TipoAzione.Presidiare && motivo == MotivoRifiuto.UominiInsufficienti
                ? "Nessun uomo libero."
                : RifiutoSenzaScadenza(motivo, partita) ?? RifiutoMosseNuove(tipo, motivo, partita) ?? Rifiuto(motivo, partita, tipo); // rivale vivo 2
            string passo = ComeSbloccare(tipo, motivo, partita);
            return passo.Length > 0 ? $"{perche} {passo}" : perche;
        }

        /// <summary>"Sostegno 50 (ti segue a 60)": la grandezza piu' vicina alla sua soglia, nel riquadro della mappa.</summary>
        public static string SostegnoAlRivale(TipoRivale rivale) =>
            "Sostegno " + AllRivale(rivale);

        public static string PauraDelRivale(TipoRivale rivale) =>
            "Paura " + DelRivale(rivale);

        /// <summary>Un valore arrotondato all'intero, senza decimali.</summary>
        public static string Intero(double valore) => ((int)System.Math.Round(valore)).ToString();

        /// <summary>
        /// La riga del riquadro di un isolato, con gli stessi numeri della targa: i divisi a parte (quando ce ne sono)
        /// e non dentro "con nessuno".
        /// </summary>
        public static string Difeso(int settimane, IdFazione chi, TipoRivale rivale)
        {
            string da = chi == IdFazione.Giocatore ? "" : " " + DalRivale(rivale);
            return $"Difeso{da}: ancora {settimane} {(settimane == 1 ? "settimana" : "settimane")}";
        }

        public static string ChiStaConChi(DatiTarga d)
        {
            int nessuno = d.Abitanti - d.ConTe - d.ColRivale - d.Divisi - d.Incerti;
            string divisi = d.Divisi > 0 ? $" · divisi {d.Divisi}" : "";
            string incerti = d.Incerti > 0 ? $" · {IncertiQui(d.Incerti)}" : ""; // fermento 3c
            return $"Con te {d.ConTe} · col rivale {d.ColRivale}{divisi}{incerti} · con nessuno {nessuno}";
        }

        public static string Soglia(SogliaVicina s, TipoRivale rivale)
        {
            bool tu = s.Fazione == IdFazione.Giocatore;
            bool sostegno = s.Grandezza == Simulazione.Grandezza.Sostegno;
            string nome = sostegno
                ? (tu ? "Sostegno" : SostegnoAlRivale(rivale))
                : (tu ? "Paura di te" : PauraDelRivale(rivale));
            string diventa = sostegno
                ? (tu ? "ti segue" : $"segue {IlRivale(rivale)}")
                : (tu ? "si piega a te" : "si piega " + AllRivale(rivale));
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
                    return $"A chi ti sostiene qui (sostegno almeno {Numero(p.SogliaSegue)}, anche i divisi): paura del rivale -{Numero(p.CaloPauraDifesa)}. Coesione +{Numero(p.CoesioneDifesa)}; niente intimidazioni per questa settimana e le {p.SettimaneDifesa} dopo.";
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
                case TipoAzione.TogliereIlPizzo: // T72
                    return EffettoTogliereIlPizzo(p);
                case TipoAzione.PunizioneEsemplare:
                    return $"Paura +{Numero(p.PauraPunizione)} alla persona, +{Numero(p.PauraPunizioneIsolato)} a tutto l'isolato.";
                case TipoAzione.ComprareIlSilenzio:
                    return $"Sospetto -{Numero(p.CaloSospettoSilenzio)}.";
                case TipoAzione.FareUnFavore:
                    return $"Rancore -{Numero(p.CaloRancoreFavore)}; sostegno +{Numero(p.SostegnoFavore)}.";
                case TipoAzione.Congedare:
                    return $"Un uomo libero in meno: da fine settimana non paghi il suo stipendio ({p.StipendioUomo} crediti). Non rende crediti e non passa al rivale.";
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento:
                    return $"Tra {p.SettimaneParco} settimane un parco: ambiente +{Numero(p.AmbienteParco)} qui, +{Numero(p.AmbienteParcoVicino)} negli isolati confinanti.";
                default:
                    return EffettoCostruire(tipo, p);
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
                case TipoAzione.PostoDiPolizia: return RischioPolizia(p, rivale); // T50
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
                    return SospettoDalPizzo(p) + $"Il rancore di chi paga sale verso {Numero(p.FondoRancorePizzo)}, meno se l'isolato è ricco."
                           + (p.PizzoImpoverisce && p.QualitaEMerito ? $" Finché qualcuno paga, la ricchezza dell'isolato va verso un fondo più basso di {Numero(p.CaloRicchezzaPizzo)}: qualità e merito scendono." : "");
                case TipoAzione.PunizioneEsemplare:
                    return $"Rancore +{Numero(p.RancorePunizione)} nell'isolato; sospetto +{Numero(p.SospettoPunizione)}. Contraccolpo se la coesione è almeno {Numero(p.SogliaContraccolpo)}: sostegno +{Numero(p.SostegnoContraccolpo)} a chi ti si oppone.";
                default:
                    return RischioFermento(tipo, p, rivale) ?? "";
            }
        }

        /// <summary>Perche' no, in una frase. Con l'azione (se c'e') il testo che dipende da lei: per esempio "isolato non tuo".</summary>
        public static string Rifiuto(MotivoRifiuto motivo, Partita partita, TipoAzione? tipo = null)
        {
            ParametriSimulazione p = partita.Parametri;
            if (RifiutoSenzaScadenza(motivo, partita) is string senza) return senza; // T71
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
                case MotivoRifiuto.PoliziaProtetta: return RifiutoPoliziaProtetta(partita); // T50
                case MotivoRifiuto.GiaDenunciatoDiRecente:
                    int prossima = partita.Fazione(IdFazione.Giocatore).UltimaDenuncia + p.SettimaneTraDenunce;
                    return $"Una denuncia ogni {p.SettimaneTraDenunce} settimane: la prossima dalla settimana {prossima}.";
                case MotivoRifiuto.UominiInsufficienti: return $"Non hai abbastanza uomini qui (ne servono {p.UominiPunizione} per punire).";
                case MotivoRifiuto.NessunUomoNellIsolato: return "Non hai uomini in questo isolato.";
                case MotivoRifiuto.IsolatoDifeso: return "Qui la gente si è organizzata: per ora non si intimidisce.";
                case MotivoRifiuto.IsolatoChiusoDopoRivolta: return "Dopo la rivolta l'isolato è chiuso ai tuoi uomini.";
                case MotivoRifiuto.RitiratoDopoUnoScontro: return "Dopo lo scontro i tuoi uomini non tornano qui questa settimana.";
                case MotivoRifiuto.PresidiSospesi: return "I tuoi uomini devono restare nascosti, per ora.";
                case MotivoRifiuto.IsolatoNonTuo: return IsolatoNonTuo(tipo);
                case MotivoRifiuto.PizzoGiaAttivo: return "Qui il pizzo è già chiesto.";
                case MotivoRifiuto.NessunPizzo: return "Qui non chiedi il pizzo."; // T72
                case MotivoRifiuto.EventoGiaQuestaSettimana: return "Questa settimana c'è già stato un evento.";
                case MotivoRifiuto.NessunEvento: return "Non c'è nessun evento.";
                case MotivoRifiuto.SceltaNonDisponibile: return "Questa scelta adesso non si può fare.";
                case MotivoRifiuto.ParcoGiaPresente: return "Qui c'è già un parco, o un cantiere.";
                case MotivoRifiuto.SeguaciInsufficienti:
                    return $"Servono almeno {(EdificioDaCostruire(tipo) ? p.SeguaciEdificioVicini : p.SeguaciParcoVicini)} persone dell'isolato che ti seguono.";
                default: return RifiutoCostruire(motivo, p) ?? motivo.ToString();
            }
        }

        // --- Perché è cambiata ---

        public static string Grandezza(Grandezza grandezza, IdFazione fazione, TipoRivale rivale)
        {
            bool tu = fazione == IdFazione.Giocatore;
            string chi = tu ? "te" : IlRivale(rivale);
            switch (grandezza)
            {
                case Simulazione.Grandezza.Sostegno: return tu ? "sostegno a te" : $"sostegno a {chi}";
                case Simulazione.Grandezza.Paura: return tu ? "paura di te" : "paura " + DelRivale(rivale);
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
                case Simulazione.Causa.Merito: return "come va l'isolato";
                case Simulazione.Causa.VoceDelParco: return "la voce di un parco qui vicino";
                default: return CausaCostruire(causa) ?? CausaFermento(causa) ?? causa.ToString();
            }
        }

        // --- Quartiere, rivale, tempo ---

        /// <summary>
        /// La voce sul rivale. Rivale vivo 1d: con due isolati possibili li nomina in ordine di id e non dice quale e' il vero;
        /// con le voci doppie e un isolato solo, dice che e' sicuro.
        /// </summary>
        public static string Voce(Voce voce, TipoRivale rivale)
        {
            IReadOnlyList<int> dove = voce.Possibili;
            bool banda = rivale == TipoRivale.BandaDelMercato;
            bool imprenditore = rivale == TipoRivale.Imprenditore; // rivale vivo 5
            if (dove.Count == 2)
                return banda
                    ? $"Al mercato si dice che la banda punti all'isolato {dove[0]} o all'isolato {dove[1]}: non si sa quale."
                    : imprenditore
                        ? $"Si dice che l'imprenditore cerchi negozi e gente da assumere nell'isolato {dove[0]} o nell'isolato {dove[1]}: non si sa quale."
                        : $"L'attivista rivale sta preparando un'assemblea nell'isolato {dove[0]} o nell'isolato {dove[1]}: non si sa quale.";
            string sicura = voce.Sicura ? " È sicuro: non ha un altro isolato a portata." : "";
            return (banda
                ? $"Al mercato si dice che la banda punti all'isolato {dove[0]}."
                : imprenditore
                    ? $"Si dice che l'imprenditore cerchi negozi e gente da assumere nell'isolato {dove[0]}."
                    : $"L'attivista rivale sta preparando un'assemblea nell'isolato {dove[0]}.") + sicura;
        }

        public static string MotivoPausa(MotivoPausa motivo, int isolati = 5)
        {
            switch (motivo)
            {
                case Gioco.MotivoPausa.Giocatore: return "In pausa";
                case Gioco.MotivoPausa.Evento: return "In pausa: c'è da scegliere";
                case Gioco.MotivoPausa.CinqueIsolati: return $"In pausa: {isolati} isolati";
                case Gioco.MotivoPausa.FinePartita: return "Partita finita";
                case Gioco.MotivoPausa.FineSettimana: return "In pausa: fine settimana";
                case Gioco.MotivoPausa.Guida: return "In pausa: guida aperta";
                default: return "";
            }
        }

        // --- Cronaca (T20) ---

        public static string RivaleArrestato(TipoRivale rivale) =>
            rivale == TipoRivale.BandaDelMercato
                ? "La banda è stata arrestata: perde metà degli uomini."
                : rivale == TipoRivale.Imprenditore
                    ? "L'imprenditore è stato arrestato: per qualche settimana le sue attività vanno avanti da sole, e lui sta fermo."
                    : "L'attivista rivale è stato arrestato: perde metà degli uomini.";

        /// <summary>Le azioni del rivale raggruppate: "La banda ha intimidito 2 persone nell'isolato 4".</summary>
        /// <summary>
        /// Rivale vivo 7: con da dove vengono gli uomini ("dall'isolato 4 all'isolato 5", "uomini nuovi") e il motivo
        /// della mossa ("segue il suo piano").
        /// </summary>
        public static string AzioneDelRivale(TipoAzione tipo, int quanti, int? isolato, TipoRivale rivale, int? da, PercheMossa? perche)
        {
            string frase;
            string chi = Maiuscola(IlRivale(rivale));
            string uomini = quanti == 1 ? "un uomo" : $"{quanti} uomini";
            if (tipo == TipoAzione.Presidiare && isolato.HasValue && da.HasValue)
                frase = da.Value == Azione.NonAssegnati
                    ? $"{chi} ha mandato {(quanti == 1 ? "un uomo nuovo" : $"{quanti} uomini nuovi")} nell'isolato {isolato.Value}."
                    : $"{chi} ha spostato {uomini} dall'isolato {da.Value} all'isolato {isolato.Value}.";
            else
                frase = AzioneDelRivale(tipo, quanti, isolato, rivale);
            return ConIlPerche(frase, perche);
        }

        /// <summary>Rivale vivo 7: "...: segue il suo piano." in fondo alla frase, se c'e' il motivo.</summary>
        public static string ConIlPerche(string frase, PercheMossa? perche) =>
            perche.HasValue ? $"{frase.TrimEnd('.')} ({PercheDellaMossa(perche.Value)})." : frase;

        public static string PercheDellaMossa(PercheMossa perche)
        {
            switch (perche)
            {
                case PercheMossa.Piano: return "segue il suo piano";
                case PercheMossa.Difesa: return "si difende";
                case PercheMossa.Risposta: return "risponde a una tua mossa";
                case PercheMossa.Reazione: return "vuole fermarti prima che tu vinca";
                case PercheMossa.Conti: return "per i suoi conti";
                case PercheMossa.Crescita: return "per crescere";
                default: return "spende i crediti che gli avanzano";
            }
        }

        public static string AzioneDelRivale(TipoAzione tipo, int quanti, int? isolato, TipoRivale rivale)
        {
            string chi = Maiuscola(IlRivale(rivale));
            string dove = isolato.HasValue ? $" nell'isolato {isolato.Value}" : "";
            string persone = quanti == 1 ? "1 persona" : $"{quanti} persone";
            switch (tipo)
            {
                case TipoAzione.Parlare: return $"{chi} ha parlato con {persone}{dove}.";
                case TipoAzione.Assemblea: return quanti == 1 ? $"{chi} ha fatto un'assemblea{dove}." : $"{chi} ha fatto {quanti} assemblee{dove}.";
                case TipoAzione.Aiutare: return $"{chi} ha aiutato {persone}{dove}.";
                case TipoAzione.ChiedereAUnMilitante:
                    return quanti == 1 ? $"{chi} ha mandato un militante a parlare{dove}." : $"{chi} ha mandato {quanti} militanti a parlare{dove}.";
                case TipoAzione.OrganizzareLaDifesa: return $"{chi} ha organizzato la difesa{dove}.";
                case TipoAzione.Denunciare: return $"{chi} ti ha denunciato: il tuo sospetto sale.";
                case TipoAzione.Reclutare: return quanti == 1 ? $"{chi} ha reclutato un uomo." : $"{chi} ha reclutato {quanti} uomini.";
                case TipoAzione.Congedare: return quanti == 1 ? $"{chi} ha congedato un uomo." : $"{chi} ha congedato {quanti} uomini.";
                case TipoAzione.Presidiare:
                    return quanti == 1 ? $"{chi} ha spostato un uomo{dove}." : $"{chi} ha spostato {quanti} uomini{dove}.";
                case TipoAzione.Intimidire: return $"{chi} ha intimidito {persone}{dove}.";
                case TipoAzione.ChiedereIlPizzo: return $"{chi} chiede il pizzo{dove}.";
                case TipoAzione.PunizioneEsemplare: return $"{chi} ha punito {persone}{dove}.";
                case TipoAzione.ComprareIlSilenzio: return $"{chi} ha comprato il silenzio.";
                case TipoAzione.FareUnFavore: return $"{chi} ha fatto un favore a {persone}{dove}.";
                // Rivale vivo 5: le mosse dell'imprenditore (anche la banda apre una copertura).
                case TipoAzione.Assumere: return $"{chi} ha assunto {persone}{dove}.";
                case TipoAzione.IngrandireAttivita:
                    return quanti == 1 ? $"{chi} ha ingrandito un'attività{dove}." : $"{chi} ha ingrandito {quanti} attività{dove}.";
                case TipoAzione.ComprareNegozio:
                    return quanti == 1 ? $"{chi} ha comprato un negozio{dove}." : $"{chi} ha comprato {quanti} negozi{dove}.";
                case TipoAzione.VendereAttivita: return $"{chi} ha venduto un'attività{dove}.";
                case TipoAzione.RisolvereSciopero: return $"{chi} ha chiuso uno sciopero{dove}.";
                case TipoAzione.ChiedereUnPrestito: return $"{chi} ha chiesto un prestito.";
                default: return AzioneDelRivaleCostruire(tipo, chi, dove) ?? $"{chi}: {NomeAzione(tipo)}{dove}.";
            }
        }

        public const string CheCosaESuccesso = "CHE COSA È SUCCESSO";
        public const string NienteAncora = "Ancora niente: i fatti arrivano a fine settimana.";

        // --- Guida del giocatore (T20). I consigli seguono le regole di oggi del nucleo; numeri solo da Parametri. ---

        public static readonly string[] SchedeGuida =
        {
            "Le basi", "Le azioni", "Come si combinano", "Colori e simboli", "Da attivista", "Con gli uomini", "Da imprenditore", // fermento 6
            "Il rivale", "Spiare e trattare", "Contro l'imprenditore" // rivale vivo 7
        };

        public const string TitoloGuida = "Guida";
        public const string ChiudiGuida = "Chiudi (Esc o ?)";

        /// <summary>Una voce della guida per azione: una riga per "Fa", "Conviene", "Non fa".</summary>
        public sealed record VoceGuida(string Fa, string Conviene, string NonFa);

        public static List<string> GuidaBasi(ParametriSimulazione p, bool senzaScadenza = false)
        {
            List<string> basi = GuidaBasiDiPrima(p, senzaScadenza);
            if (senzaScadenza) basi.AddRange(GuidaSenzaScadenza(p)); // T71
            basi.AddRange(GuidaQuartieri(p)); // T62
            basi.AddRange(GuidaPartenze(p)); // T63
            basi.AddRange(GuidaQualita(p));
            basi.AddRange(GuidaCostruireBasi(p, senzaScadenza));
            basi.AddRange(GuidaSeguire); // fermento 6
            basi.AddRange(GuidaRivaleVivo(p, senzaScadenza)); // rivale vivo
            basi.AddRange(GuidaMosseNuove(p)); // rivale vivo 2
            basi.AddRange(GuidaAscoltare(p)); // rivale vivo 3
            basi.AddRange(GuidaTratta(p, senzaScadenza)); // rivale vivo 4
            basi.AddRange(GuidaImprenditore(p)); // rivale vivo 5
            basi.AddRange(GuidaOpera(p, senzaScadenza)); // rivale vivo 6
            basi.AddRange(GuidaAffidare(p, senzaScadenza)); // T61
            return basi;
        }

        /// <summary>T36 nelle basi della guida; con la regola spenta, la frase di prima sui divisi basta.</summary>
        private static string ConChiConvinceDiPiu(ParametriSimulazione p) =>
            p.SiSegueChiConvinceDiPiu
                ? $"Contro l'attivista rivale o l'imprenditore, chi ha sostegno almeno {Numero(p.SogliaSegue)} verso tutti e due segue chi ha almeno {Numero(p.DistanzaPerSeguire)} punti in più; sotto i {Numero(p.DistanzaPerSeguire)} resta diviso. Chi segue una parte e teme l'altra resta diviso."
                : "Chi segue una parte e teme l'altra, o le segue tutte e due, resta diviso.";

        private static List<string> GuidaBasiDiPrima(ParametriSimulazione p, bool senzaScadenza) => new List<string>
        {
            "Ogni persona ha sostegno, paura e rancore verso di te e verso il rivale, da 0 a 100.",
            $"Ti segue con sostegno almeno {Numero(p.SogliaSegue)}. Si piega a te con paura almeno {Numero(p.SogliaSiPiega)}, se non ti segue.",
            "Divisa: sta con te e col rivale insieme, e non conta per nessuno.",
            ConChiConvinceDiPiu(p),
            $"Un isolato lo prendi a fine settimana quando almeno il {Numero(p.PercentualeConquista)}% sta con te; lo perdi sotto il {Numero(p.PercentualePerdita)}%.",
            $"Il sostegno si allarga da solo: chi ha almeno {p.ConoscentiPerContagio} conoscenti che ti seguono ne guadagna ogni settimana (fino a {Numero(senzaScadenza ? p.ContagioMassimoSenzaScadenza : p.ContagioMassimo)}); chi non ne ha nessuno ne perde {Numero(p.CaloSostegno)}.",
            ComeCalaLaPaura(p),
            $"Rivolta: in un isolato tenuto più con la paura che col sostegno, quando più del {Numero(p.PercentualeRivolta)}% ha rancore sopra la propria prudenza. L'isolato si perde, gli uomini se ne vanno e per {p.DurataRivolta} settimane non lo riprendi. Se è il tuo isolato di partenza, hai perso.",
            $"Crediti a fine settimana: lavoro +{p.CreditiLavoro}, pizzo +{p.CreditiPizzo} per ogni persona che si piega a te dove l'hai chiesto, contributi +{p.CreditiContributo} per ogni isolato tuo dove chi ti segue è più di chi si piega a te; poi gli stipendi, {p.StipendioUomo} a uomo. Se non bastano un uomo se ne va: puoi congedarne uno libero prima, con «Congeda» accanto agli uomini.",
            senzaScadenza ? GuidaComeSiVince(p) : $"Vinci con {p.IsolatiPerVittoria} isolati per {p.SettimanePerVittoria} settimane di fila, oppure alla fine con almeno {p.IsolatiMinimiAllaFine} isolati e più del rivale.",
            senzaScadenza ? GuidaComeSiPerde(p) : $"Perdi se il sospetto arriva a {Numero(p.SospettoArresto)}, se c'è una rivolta nel tuo isolato di partenza, se nessuno sta con te per {p.SettimanePerAbbandono} settimane (dalla settimana {p.PrimaSettimanaAbbandono}) o se il rivale tiene {p.IsolatiPerVittoria} isolati per {p.SettimanePerVittoria} settimane."
        };

        public static VoceGuida Guida(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.Parlare:
                    return new VoceGuida(
                        $"Sostegno +{Numero(p.SostegnoParlare)}, meno a chi è difficile da convincere; solo il {Percento(p.QuotaSuGliSchierati)} a chi è schierato col rivale (sostegno o paura verso di lui almeno {Numero(p.SogliaSchierato)}). Una volta a settimana per persona.",
                        $"Su chi è vicino a {Numero(p.SogliaSegue)}, non schierato e facile da convincere.",
                        "Non abbassa paura né rancore; non arriva ai suoi conoscenti.");
                case TipoAzione.Assemblea:
                    return new VoceGuida(
                        $"Chi ti conosce nell'isolato e ha sostegno almeno {Numero(p.SogliaSostegnoAssemblea)} (o è molto socievole) prende +{Numero(p.SostegnoAssemblea)}, più 1 ogni {Numero(p.PartecipantiPerPunto)} partecipanti, fino a +{Numero(p.SostegnoAssembleaMassimo)}. Coesione +{Numero(p.CoesioneAssemblea)}.",
                        $"Dove molti ti conoscono e sono già almeno a {Numero(p.SogliaSostegnoAssemblea)}.",
                        $"Non tocca chi non ti conosce, né chi è sotto {Numero(p.SogliaSostegnoAssemblea)} e non è molto socievole.");
                case TipoAzione.Aiutare:
                    return new VoceGuida(
                        $"Sostegno +{Numero(p.SostegnoAiuto)}, anche a chi è difficile da convincere; +{Numero(p.SostegnoAiutoConoscenti)} ai suoi conoscenti.",
                        "Su chi è difficile da convincere o ha molti conoscenti.",
                        $"Non abbassa la paura; costa {p.CostoAiuto} crediti.");
                case TipoAzione.ChiedereAUnMilitante:
                    return new VoceGuida(
                        $"Un tuo militante (ti segue con sostegno almeno {Numero(p.SogliaMilitante)}) convince fino a {p.VicinDelMilitante} suoi conoscenti che non ti seguono: +{Numero(p.SostegnoMilitante)} a ciascuno.",
                        $"Militanti con conoscenti vicini a {Numero(p.SogliaSegue)}.",
                        "Non tocca chi ti segue già.");
                case TipoAzione.OrganizzareLaDifesa:
                    return new VoceGuida(
                        $"A chi nell'isolato ha sostegno verso di te almeno {Numero(p.SogliaSegue)} (chi ti segue e i divisi) paura del rivale -{Numero(p.CaloPauraDifesa)}; coesione +{Numero(p.CoesioneDifesa)}. Riesce solo se i tuoi militanti nell'isolato (ti seguono con sostegno almeno {Numero(p.SogliaMilitante)}) sono almeno quanti gli uomini del rivale: allora si alza la staccionata, e il rivale non può intimidire né punire lì per questa settimana e le {p.SettimaneDifesa} dopo. La staccionata vuol dire che è riuscita. Se è respinta: niente staccionata e niente protezione, ai militanti sostegno -{Numero(p.PenalitaDifesaRespinta)} e paura +{Numero(p.PenalitaDifesaRespinta)}; la paura cala lo stesso.",
                        $"Dove chi ti sostiene ha paura del rivale vicina a {Numero(p.SogliaSiPiega)} o è diviso, e i tuoi militanti sono almeno quanti gli uomini del rivale.",
                        $"Non tocca chi ha sostegno sotto {Numero(p.SogliaSegue)}; non ferma la paura che cresce ogni settimana finché gli uomini del rivale restano nell'isolato; se è respinta non protegge.");
                case TipoAzione.Denunciare:
                    return new VoceGuida(
                        $"Sospetto del rivale +{Numero(p.SospettoDenuncia)}; a {Numero(p.SospettoArresto)} il rivale è arrestato.",
                        "Quando il sospetto del rivale è già alto.",
                        $"Non cambia nessuna persona; si può una volta ogni {p.SettimaneTraDenunce} settimane.");
                case TipoAzione.Reclutare:
                    return new VoceGuida(
                        "Un uomo libero in più.",
                        $"Quando hai i crediti per lo stipendio: {p.StipendioUomo} a settimana.",
                        "Un uomo libero non fa paura a nessuno finché non presidia un isolato.");
                case TipoAzione.Presidiare:
                    return new VoceGuida(
                        $"Ogni settimana paura a chi vive lì: +{Numero(p.PauraPerUomo)} per uomo, di più per i prudenti e dove la coesione è bassa.",
                        "In isolati poco coesi con persone prudenti.",
                        $"Non dà sostegno; dove non hai uomini la paura cala di {Numero(p.CaloPaura)} a settimana.");
                case TipoAzione.Intimidire:
                    return new VoceGuida(
                        $"Paura +{Numero(p.PauraIntimidazione)} e rancore +{Numero(p.RancoreIntimidazione)} alla persona; paura +{Numero(p.PauraIntimidazioneConoscenti)} e rancore +{Numero(p.RancoreIntimidazioneConoscenti)} ai suoi conoscenti.",
                        $"Su chi ha la paura vicina a {Numero(p.SogliaSiPiega)} e molti conoscenti.",
                        $"Non funziona dove c'è la difesa del rivale; chi ti seguiva perde il {Percento(p.QuotaSostegnoPersa)} del sostegno.");
                case TipoAzione.ChiedereIlPizzo:
                    return new VoceGuida(
                        $"In un tuo isolato, {p.CreditiPizzo} crediti a settimana da ogni persona che si piega a te.",
                        "Dove molti si piegano e l'isolato è ricco: il rancore sale meno.",
                        ("Chi ti segue non paga; la paura non sale. " + SospettoDalPizzo(p) + "Si toglie quando vuoi, dalla scheda dell'isolato.").Replace("  ", " "));
                case TipoAzione.PunizioneEsemplare:
                    return new VoceGuida(
                        $"Paura +{Numero(p.PauraPunizione)} alla persona e +{Numero(p.PauraPunizioneIsolato)} a tutto l'isolato; rancore +{Numero(p.RancorePunizione)} a tutti; sospetto +{Numero(p.SospettoPunizione)}.",
                        $"In isolati con coesione sotto {Numero(p.SogliaContraccolpo)}.",
                        $"Dove la coesione è almeno {Numero(p.SogliaContraccolpo)} non fa paura: tutti danno +{Numero(p.SostegnoContraccolpo)} di sostegno al rivale.");
                case TipoAzione.ComprareIlSilenzio:
                    return new VoceGuida(
                        $"Sospetto -{Numero(p.CaloSospettoSilenzio)}.",
                        $"Quando ti avvicini a {Numero(p.SospettoArresto)}.",
                        "Non tocca nessuna persona.");
                case TipoAzione.FareUnFavore:
                    return new VoceGuida(
                        $"Rancore -{Numero(p.CaloRancoreFavore)} e sostegno +{Numero(p.SostegnoFavore)}.",
                        "Su chi si piega a te con rancore alto: allontana la rivolta.",
                        "Non abbassa la paura; da solo non basta a far seguire.");
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento:
                    return GuidaParco(tipo, p);
                case TipoAzione.Congedare:
                    return new VoceGuida(
                        $"Un uomo libero in meno: da fine settimana non paghi il suo stipendio ({p.StipendioUomo} crediti).",
                        "Quando gli stipendi si mangiano le entrate, o i crediti non bastano per tutti: un uomo non pagato se ne va da solo e può passare al rivale.",
                        "Non rende crediti; un uomo in un isolato va prima ritirato.");
                default:
                    return NomeFermento(tipo) != null ? GuidaFermento(tipo, p, TipoRivale.BandaDelMercato) : GuidaCostruire(tipo, p);
            }
        }

        public static List<string> GuidaCombinazioni(ParametriSimulazione p) => new List<string>
        {
            $"Parlare con una persona finché il sostegno arriva a {Numero(p.SogliaSostegnoAssemblea)}, poi Assemblea: da quel momento partecipa anche questa persona.",
            $"Aiutare chi ha molti conoscenti, poi aspettare: chi ha {p.ConoscentiPerContagio} conoscenti che ti seguono si convince da solo.",
            "Su chi è difficile da convincere, Aiutare rende più di Parlare.",
            $"Difesa prima che la paura dei tuoi arrivi a {Numero(p.SogliaSiPiega)}: restano con te, e per questa settimana e le {p.SettimaneDifesa} dopo niente intimidazioni lì.",
            $"Parlare e poi Difesa per sbloccare i divisi: chi arriva a sostegno {Numero(p.SogliaSegue)} ma ha paura del rivale perde {Numero(p.CaloPauraDifesa)} di paura e, se scende sotto {Numero(p.SogliaSiPiega)}, ti segue.",
            $"Presidiare, poi Pizzo: gli uomini fanno piegare, e chi si piega paga {p.CreditiPizzo} crediti a settimana.",
            "Favore a chi si piega con rancore alto: allontana la rivolta.",
            p.SiSegueChiConvinceDiPiu
                ? $"Contro l'attivista rivale o l'imprenditore, Parlare e Aiutare tolgono a lui il {Percento(p.QuotaIdeeInConcorrenza)} della spinta, anche a chi ti sostiene già al massimo: così i divisi tra voi due passano a chi convince di più."
                : $"Contro l'attivista rivale o l'imprenditore, Parlare e Aiutare tolgono a lui il {Percento(p.QuotaIdeeInConcorrenza)} di quello che danno a te: così si sbloccano i divisi tra voi due."
        };

        /// <param name="legno">Paese di legno: le persone di legno, con l'anello di chi teme e i simboli sopra la testa.</param>
        public static List<string> GuidaSimboli(ParametriSimulazione p, bool legno = false) => new List<string>
        {
            legno
                ? "Persona curva, blu scuro o rosso scuro, a testa bassa: si piega a quella parte, per paura. Dritta: la segue (azzurro o arancio) o non sta con nessuno (bianco con una fascia)."
                : "Persona curva in avanti: si piega a quella parte, per paura. Dritta: la segue, o non sta con nessuno.",
            legno
                ? "Anello sotto la base e mani al viso: segue una parte ma teme l'altra; l'anello è del colore di chi teme."
                : "Bordo colorato: segue una parte ma teme l'altra; il bordo è del colore di chi teme.",
            "Metà e metà: segue tutte e due le parti, oppure le teme tutte e due (e allora è anche curva).",
            $"Staccionata intorno all'isolato: la difesa, nel colore di chi l'ha organizzata. Dura questa settimana e le {p.SettimaneDifesa} dopo; nell'ultima è più bassa e con qualche asse mancante.",
            legno
                ? "Assi tinte d'azzurro o d'arancio: l'isolato lo tiene quella parte (più scure se lo tiene con la paura). Legno chiaro: non lo tiene nessuno. Assi mancanti e grigie: isolato trascurato; fioriere: curato."
                : "Blocco color sabbia: l'isolato non lo tiene nessuno.",
            legno
                ? "Filo tra due persone: chi influenza chi, nel colore di chi agisce. Perle tonde: convince. Rombi: spaventa. Le onde ai piedi segnano chi lo riceve; poi il filo si ritira verso di lui."
                : "Arco tra due persone: chi influenza chi, nel colore di chi agisce. Nastro pieno, che si allarga verso chi riceve: convince. A schegge appuntite: spaventa. Le onde ai piedi segnano chi lo riceve; poi l'arco si ritira verso di lui.",
            "Bandierina sull'angolo di un isolato: la sede. Da lì partono gli archi delle azioni dirette (parlare, aiutare, intimidire, favore, difesa); l'assemblea va dai partecipanti al centro dell'isolato.",
            $"Dopo ogni settimana gli archi arrivano uno dopo l'altro: le azioni del rivale tutte, il passaparola al massimo {CalendarioArchi.ContagiPerSettimana}, prima chi ha cambiato parte. Scorrono anche in pausa.",
            "Linee sottili punteggiate da una persona selezionata o sotto il mouse: i suoi conoscenti. Lì arrivano l'aiuto e l'intimidazione ai conoscenti.",
            "Fumetti: chi parla e chi ascolta. Con «Animazioni» spento archi e fumetti restano fermi e le persone non passeggiano.",
            "Targa dell'isolato: numero; barra da sinistra chi sta con te, da destra chi sta col rivale.",
            $"Parte piena: chi sta con quella parte. Parte chiara: chi non sta con nessuno ma è almeno a metà soglia (sostegno {Numero(p.SogliaSegue / 2)} o paura {Numero(p.SogliaSiPiega / 2)}).",
            $"Tacca sulla barra: il {Numero(p.PercentualeConquista)}% che serve per prendere l'isolato. Bordo della targa: chi lo tiene.",
            "Freccia: quanto è cambiato con l'ultima settimana (con te meno col rivale). Pallino metà e metà: i divisi.",
            "Simboli: uomini tuoi e del rivale, moneta del pizzo, scudo della difesa.",
            $"Arco ai piedi di chi non sta con nessuno: quanto è vicino alla soglia, azzurro verso di te, arancio verso il rivale. Sotto il {Percento(QuotaAnello.Minima)} non c'è.",
            legno
                ? $"Megafono sopra la testa: un tuo militante (ti segue con sostegno almeno {Numero(p.SogliaMilitante)}). Sopra la testa c'è un simbolo solo: la legenda qui sopra dice quale vince."
                : $"Stella: un tuo militante (ti segue con sostegno almeno {Numero(p.SogliaMilitante)}).",
            "Anello o filo giallo: la selezione e i bersagli dell'azione in mano.",
            "Bordo arancio tratteggiato: l'isolato dove si dice che il rivale colpirà (due, se la voce ne nomina due). Bordo azzurro tratteggiato, con un parco in mano: dove potrà arrivare la sua voce.",
            "Viste (linguette sopra la mappa, F2-F8): ognuna risponde a una domanda e ha la sua legenda in basso a sinistra. Influenze: frecce tra gli isolati, alberello sulla targa dove è arrivata la voce di un parco. Legami: cerchio a chi ha già il passaparola verso di te, stella a chi lo porterebbe ad altri. Consenso e Paura: il terreno più scuro dove il valore medio è più alto."
        };

        // --- Eventi (§6) ---

        public static string TitoloEvento(TipoEvento tipo)
        {
            switch (tipo)
            {
                case TipoEvento.PizzoAlNegoziante: return "Il pizzo al negozio";
                case TipoEvento.Retata: return "Retata";
                case TipoEvento.ChiudeLaFabbrica: return "Chiude la fabbrica";
                case TipoEvento.AssembleaDelRivale: return "L'assemblea del rivale";
                default: return TitoloSituazione(tipo) ?? tipo.ToString();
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
                    return DescrizioneSituazione(evento, partita, nomi) ?? "";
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
                default: return NomeScelta(scelta) ?? scelta.ToString();
            }
        }

        /// <summary>Una probabilita' a parole: "una volta su due", "3 volte su 10", "25% delle volte".</summary>
        public static string Probabilita(double quota)
        {
            if (System.Math.Abs(quota - 0.5) < 1e-9) return "una volta su due";
            double decimi = quota * 10;
            if (System.Math.Abs(decimi - 1) < 1e-9) return "una volta su 10";
            if (System.Math.Abs(decimi - System.Math.Round(decimi)) < 1e-9) return $"{Numero(decimi)} volte su 10";
            return $"{Percento(quota)} delle volte";
        }

        /// <summary>"Non sta con nessuno" dentro una frase: "Jole non sta con nessuno".</summary>
        public static string Minuscola(string testo) =>
            string.IsNullOrEmpty(testo) ? testo : char.ToLowerInvariant(testo[0]) + testo.Substring(1);

        public static string Maiuscola(string testo) =>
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

            bool banda = rivale == TipoRivale.BandaDelMercato, imprenditore = rivale == TipoRivale.Imprenditore;
            switch (grandezza)
            {
                case Simulazione.Grandezza.Sostegno: return $"Sostegno {(banda ? "alla banda" : imprenditore ? "all'imprenditore" : "all'attivista")} {quanto}";
                case Simulazione.Grandezza.Paura: return $"Paura {(banda ? "della banda" : imprenditore ? "dell'imprenditore" : "dell'attivista")} {quanto}";
                default: return $"Rancore verso {(banda ? "la banda" : imprenditore ? "l'imprenditore" : "l'attivista")} {quanto}";
            }
        }

        // --- Fine partita (§5.1) ---

        public static string Isolati(int quanti) => quanti == 1 ? "1 isolato" : $"{quanti} isolati";

        private static string IsolatoNonTuo(TipoAzione? tipo)
        {
            switch (tipo)
            {
                case TipoAzione.ChiedereIlPizzo: return "Il pizzo si chiede solo dove comandi tu.";
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento: return "Il parco si fa solo in un isolato tuo.";
                case TipoAzione.CambiareQuota: return "La quota si sceglie solo negli isolati tuoi.";
                default: return EdificioDaCostruire(tipo) ? "Si costruisce solo in un isolato tuo." : "Si può fare solo in un isolato tuo.";
            }
        }

        public static string TraSettimane(int quanti) => quanti == 1 ? "tra 1 settimana" : $"tra {quanti} settimane";

        private static readonly string[] Ordinali =
            { "primo", "secondo", "terzo", "quarto", "quinto", "sesto", "settimo", "ottavo", "nono", "decimo" };

        /// <summary>"il quinto"; oltre il decimo "l'11o".</summary>
        public static string IlNumero(int n) => n >= 1 && n <= Ordinali.Length ? "il " + Ordinali[n - 1] : $"l'{n}\u00ba";

        /// <summary>
        /// Una frase della fine partita su un isolato preso o perso (T27): solo fatti della storia.
        /// "Settimana 41. La banda prende l'isolato 1, il quinto. Ne girava voce dalla settimana 34."
        /// </summary>
        public static string Momento(PassaggioDiMano m, TipoRivale rivale, int settimanePerVittoria)
        {
            bool tu = m.Chi == IdFazione.Giocatore;
            string chi = Maiuscola(IlRivale(rivale));
            string frase;
            if (m.Preso)
            {
                frase = tu ? $"Prendi l'isolato {m.Isolato}, {IlNumero(m.Dopo)}." : $"{chi} prende l'isolato {m.Isolato}, {IlNumero(m.Dopo)}.";
                if (m.ParteIlConto) frase += $" Parte il conto delle {settimanePerVittoria} settimane.";
                if (m.VoceDalla.HasValue) frase += $" Ne girava voce dalla settimana {m.VoceDalla.Value}.";
            }
            else
            {
                string restano = m.Dopo == 0 ? "non ne resta nessuno" : (m.Dopo == 1 ? "ne resta 1" : $"ne restano {m.Dopo}");
                frase = tu ? $"Perdi l'isolato {m.Isolato}: {restano}." : $"{chi} perde l'isolato {m.Isolato}: {restano}.";
                if (m.FermaIlConto) frase += " Il conto si ferma.";
            }

            if (m.Perche.HasValue) frase += $" Soprattutto: {Causa(m.Perche.Value)}."; // fermento 6c
            return $"Settimana {m.Settimana}. {frase}";
        }

        /// <summary>A fine partita, se non hai fatto nessuna delle azioni che convincono.</summary>
        public const string NessunaResa = "Nessuna azione per convincere in questa partita (Parlare, Assemblea, Aiutare, Passaparola).";

        /// <summary>"Parlare: +3,4 a mezza giornata (12 volte)".</summary>
        public static string Resa(Resa r)
        {
            string volte = r.Volte == 1 ? "1 volta" : $"{r.Volte} volte";
            string segno = r.PerMezzaGiornata >= 0 ? "+" : "\u2212";
            return $"{NomeBreve(r.Tipo)}: {segno}{Numero(System.Math.Abs(r.PerMezzaGiornata))} a mezza giornata ({volte})";
        }

        public static bool Vinta(EsitoPartita esito) =>
            esito == EsitoPartita.VittoriaPerControllo || esito == EsitoPartita.VittoriaAllaFine || esito == EsitoPartita.QuartiereConquistato;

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
                case EsitoPartita.QuartiereConquistato: // T71
                {
                    (int seguaci, int piegati) = ConTe(partita);
                    // Fermento 1c: se vinci soprattutto con chi lavora per te, il finale lo racconta.
                    int lavorano = LavoranoPerTe(partita);
                    if (lavorano > 0 && lavorano >= seguaci && lavorano >= piegati) return FinaleChiLavora;
                    if (partita.QuartiereConquistato) return EsitoConquista(StileDi(seguaci, piegati));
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
                        : partita.Rivale == TipoRivale.Imprenditore
                            ? "Il quartiere lavora per l'imprenditore. Anche chi ti seguiva adesso timbra il cartellino da lui."
                            : "Il quartiere ha scelto l'attivista rivale. Alle assemblee il tuo nome non lo fa più nessuno.";
                case EsitoPartita.Arrestato: return "Ti hanno arrestato davanti al bar. Il quartiere ha guardato, poi è tornato al lavoro.";
                case EsitoPartita.RovesciatoDaUnaRivolta: return "Il tuo isolato si è ribellato e ti ha cacciato. Troppa paura, troppo rancore.";
                case EsitoPartita.Abbandonato: return "Nessuno sta più con te. Il quartiere va avanti come se non ci fossi mai stato.";
                case EsitoPartita.SconfittaAllaFine: return "Il tempo è finito e non sei in testa. Il quartiere resta diviso.";
                case EsitoPartita.Bancarotta: return EsitoBancarotta;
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
                case EsitoPartita.QuartiereConquistato: return $"Hai tenuto tutti e {partita.IsolatiDaTenere} gli isolati per {p.SettimanePerVittoria} settimane di fila.";
                case EsitoPartita.VittoriaAllaFine: return $"Il tempo è finito: hai almeno {p.IsolatiMinimiAllaFine} isolati e più del rivale.";
                case EsitoPartita.BattutoDalRivale when partita.Impostazioni.SenzaScadenza: return ComeHaVintoIlRivale(partita);
                case EsitoPartita.BattutoDalRivale: return $"Il rivale ha tenuto {p.IsolatiPerVittoria} isolati per {p.SettimanePerVittoria} settimane di fila.";
                case EsitoPartita.Arrestato: return $"Il sospetto è arrivato a {Numero(p.SospettoArresto)}.";
                case EsitoPartita.RovesciatoDaUnaRivolta: return "Una rivolta nel tuo isolato di partenza.";
                case EsitoPartita.Abbandonato: return $"Per {p.SettimanePerAbbandono} settimane nessuno ti ha seguito né si è piegato a te.";
                case EsitoPartita.SconfittaAllaFine: return $"Il tempo è finito: per vincere servivano almeno {p.IsolatiMinimiAllaFine} isolati e più del rivale.";
                case EsitoPartita.Bancarotta: return ComeBancarotta(p);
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
        public const string ComeSiGiocaTesto =
            "Prima chi, poi che cosa: tieni premuto il tasto sinistro e disegna un contorno per scegliere un gruppo, anche di più isolati " +
            "(con Maiusc aggiungi). Il pannello a destra mostra che cosa puoi fare con chi hai scelto, con costo ed effetto totale; " +
            "un clic o il tasto dell'azione dà l'ordine a tutti. Con niente scelto, «Tutte le azioni» le elenca tutte.\n" +
            "Clicca una persona o un isolato per vedere chi è e che cosa puoi fare subito.";

        /// <summary>T48: i comandi, in una sezione a parte del pannello di destra.</summary>
        public const string Comandi =
            "Spazio: pausa · 1 2 3: velocità\nQ E: ruota · rotella o + -: zoom\nTasto destro o WASD: sposta · Home: vista iniziale\n" +
            "Tasto sinistro tenuto premuto: il lazo · Maiusc+clic: aggiungi o togli · Ctrl+1...5: i gruppi ricordati\n" +
            "Con qualcuno scelto, il tasto dell'azione dà l'ordine (con un isolato scelto, premilo due volte)\n" +
            "Esc: posa l'azione, poi togli la scelta\nF2-F8: le viste della mappa (Potere, Qualità, Influenze, Legami, Consenso, Paura, Soldi)\n" +
            "F9: il bilancio · F10: i grafici · F11 (o Alt+Invio): tutto schermo o finestra\n" +
            "L: apre o chiude questo pannello · F1: la guida";

        public const string Istruzioni = ComeSiGiocaTesto + "\n\n" + Comandi;

        /// <summary>Parte 4: con i lotti, una riga in piu' su come si costruisce.</summary>
        public static string ComeSiGiocaPer(ParametriSimulazione p) =>
            MenuDelLotto.ConLotti(p) ? ComeSiGiocaTesto.Replace("Clicca una persona o un isolato per vedere chi è e che cosa puoi fare subito.",
                p.CaselleEPiccoli
                    ? "Clicca una persona o un isolato per vedere chi è e che cosa puoi fare subito; clicca una casella in fondo a un isolato per costruire o aprire un'attività."
                    : "Clicca una persona o un isolato per vedere chi è e che cosa puoi fare subito; clicca un lotto in fondo a un isolato tuo per costruire.") : ComeSiGiocaTesto;

        /// <summary>T33: la voce del menu di partenza.</summary>
        public static string VoceSchermo(bool tuttoSchermo) => tuttoSchermo ? "Tutto schermo: sì" : "Tutto schermo: no";

        /// <summary>T33: il suggerimento del pulsante nella barra in alto.</summary>
        public static string PulsanteSchermo(bool tuttoSchermo, bool attivo) =>
            !attivo ? "Tutto schermo (F11): solo nel gioco compilato."
            : tuttoSchermo ? "Torna in finestra (F11)" : "Tutto schermo (F11)";

        public const string ComeSiGioca = "Come si gioca";
        public const string TitoloComandi = "Comandi";
        public const string TitoloLegenda = "Legenda";
        public const string ApriLaGuida = "Apri la guida completa (F1)";
        public static string PulsantePannello(bool aperto) => aperto ? "Chiudi il pannello (L): la mappa si allarga" : "Apri il pannello (L): come si gioca, comandi, legenda";
        public const string ColoriDellePedine = "Le persone";
        public const string FaiSubito = "Fai subito";
        public const string NonOra = "Non ora";
        public const string PausaSettimanale = "Pausa ogni settimana";
    }
}
